using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace ProteinUnderground.Law
{
    /// <summary>What the dog looks busy with, worked out on every peer from the synced values.</summary>
    internal enum DogMood { Heel, Scent, Chase, Bark, Eat }

    /// <summary>
    /// The officer's sniffer dog. The host decides who has one (<see cref="HeatDirector"/>) and what it smells: banned goods in a
    /// backpack, packed or not, in every direction and round corners. The animal on the lead is only drawn (<see cref="PoliceDog"/>).
    /// </summary>
    public partial class OfficerNpc
    {
        readonly NetworkVariable<byte> m_Dog = new();        // 0: no dog, otherwise its name + 1
        readonly NetworkVariable<byte> m_Scent = new();      // 0-100, of the player it smells best
        readonly NetworkVariable<ulong> m_ScentOf = new(ulong.MaxValue);
        readonly NetworkVariable<double> m_DogAteAt = new(double.NegativeInfinity);

        readonly Dictionary<ulong, float> m_Scents = new();
        // Players the dog found: the search that follows opens every box.
        readonly HashSet<ulong> m_Sniffed = new();
        static NavMeshPath s_SmellPath;
        PoliceDog m_DogModel;

        public bool HasDog => m_Dog.Value > 0;
        public int DogIndex => m_Dog.Value - 1;
        internal float DogScent => m_Scent.Value / 100f;
        internal ulong DogScentOf => m_ScentOf.Value;
        internal ulong PursuedPlayer => m_Pursued.Value;

        /// <summary>Just had somebody's lunch: not interested in anybody else's.</summary>
        internal bool DogFull => Settings != null && NetworkManager.ServerTime.Time < m_DogAteAt.Value + Settings.DogFullSeconds;

        internal DogMood DogDoes
        {
            get
            {
                if (NetworkManager.ServerTime.Time < m_DogAteAt.Value + DogRules.EatSeconds) return DogMood.Eat;
                if (DogFull) return DogMood.Heel;
                if (Mode == OfficerMode.Search) return DogMood.Bark;
                if (Mode == OfficerMode.Chase && m_Pursued.Value != ulong.MaxValue) return DogMood.Chase;
                return DogScent >= DogRules.Noticed ? DogMood.Scent : DogMood.Heel;
            }
        }

        // ---------------------------------------------------------------- who has a dog (host, called by the HeatDirector)

        /// <summary>Walks the streets, so a dog can walk along. Not the checkpoint, the night guard or the man with the moustache.</summary>
        internal bool WalksDogs => IsServer && IsSpawned && !m_Post && !m_Undercover && !m_NightGuard && !m_Customs && !m_SewerInspector && !GuardsMinistry;
        internal bool CanTakeDog => WalksDogs && !HasDog && Mode == OfficerMode.Patrol;
        internal bool CanReturnDog => HasDog && Mode is OfficerMode.Patrol or OfficerMode.OffDuty && m_Scent.Value == 0;

        /// <summary>Host: nobody would see a dog appear or vanish here.</summary>
        internal bool Unwatched()
        {
            foreach (var player in PlayerHeat.All)
                if (player && player.IsSpawned && FlatDistance(player.transform.position, transform.position) < 60f && ClearViewOf(player))
                    return false;
            return true;
        }

        /// <summary>Host: a dog by its number, or -1 to send it back to the kennel.</summary>
        internal void ServerSetDog(int dog)
        {
            m_Dog.Value = (byte)(dog + 1);
            m_DogAteAt.Value = double.NegativeInfinity;
            ForgetScents();
        }

        // ---------------------------------------------------------------- smelling (host)

        static int BannedUnits(PlayerHeat player)
        {
            var backpack = HeatDirector.FindBackpack(player.NetworkObject);
            var units = backpack != null ? SearchRules.ContrabandUnits(backpack.Snapshot(), HeatDirector.ContrabandMask()) : 0;
            // Fish counts double. Everyone can smell it; the dog can also tell whose it is.
            if (backpack != null && Economy.GameState.Instance != null && Economy.GameState.Instance.Catalog != null)
                foreach (var stack in backpack.Snapshot())
                    if (!stack.IsEmpty && Economy.GameState.Instance.Catalog.Get(stack.ProductIndex)?.Id == "fish")
                        units += stack.Quantity;
            return Heist.HeistDirector.Carrying(player) ? units + 12 : units;
        }

        /// <summary>How far the smell has to travel: straight there, or round the corner. Not through walls.</summary>
        float SmellDistance(PlayerHeat player, float range)
        {
            var position = player.transform.position;
            var straight = Vector3.Distance(transform.position, position);
            if (straight > range || ClearViewOf(player))
                return straight;
            s_SmellPath ??= new NavMeshPath();
            if (!NavMesh.SamplePosition(position, out var end, 1.5f, NavMesh.AllAreas)
                || !NavMesh.CalculatePath(m_Agent.nextPosition, end.position, NavMesh.AllAreas, s_SmellPath)
                || s_SmellPath.status != NavMeshPathStatus.PathComplete)
                return float.PositiveInfinity;
            var length = 0f;
            var corners = s_SmellPath.corners;
            for (var i = 1; i < corners.Length; i++)
                length += Vector3.Distance(corners[i - 1], corners[i]);
            return length;
        }

        float Smells(PlayerHeat player, HeatSettings settings)
        {
            if (!HasDog || DogFull || m_Lure != 0 || !player || !player.IsSpawned || player.IsBusy || DogRules.Masks(player.Hiding)
                || (Days.DayDirector.Instance && (Days.DayDirector.Instance.IsSafe(player.transform.position)
                    || Days.DayDirector.Instance.ServerLetGo(player.OwnerClientId)))
                || FlatDistance(transform.position, player.transform.position) > settings.SmellRange)
                return 0f;
            var units = BannedUnits(player);
            return units > 0 ? DogRules.Smell(units, SmellDistance(player, settings.SmellRange), settings.SmellRange) : 0f;
        }

        /// <summary>Host, on patrol: the dog works. True when it found somebody and the officer is after them.</summary>
        bool Sniff(float dt, HeatDirector director, HeatSettings settings)
        {
            if (!HasDog)
                return false;
            var strongest = 0f;
            PlayerHeat suspect = null;
            foreach (var player in PlayerHeat.All)
            {
                if (!player)
                    continue;
                var id = player.OwnerClientId;
                m_Scents.TryGetValue(id, out var before);
                var smell = OtherPursuer(player) ? 0f : Smells(player, settings);
                var scent = DogRules.StepScent(before, smell, dt, settings);
                m_Scents[id] = scent;
                if (before < DogRules.Noticed && scent >= DogRules.Noticed)
                    director.ServerDogNotice(player, LawNotice.DogScent, DogIndex);
                if (scent <= strongest)
                    continue;
                strongest = scent;
                suspect = player;
            }
            if (strongest < 1f)
            {
                ShowScent(strongest, suspect);
                return false;
            }
            director.ServerDogNotice(suspect, LawNotice.DogFound, DogIndex);
            ForgetScents();
            var hidden = suspect.IsTuckedAway;
            m_Sniffed.Add(suspect.OwnerClientId);
            StartPlayerChase(suspect);
            m_SawHide = hidden; // on a yoga mat: the dog points straight at them
            return true;
        }

        void ShowScent(float scent, PlayerHeat of)
        {
            // In steps of 5, so it isn't sent again for every tiny change.
            var value = (byte)(Mathf.RoundToInt(scent * 20f) * 5);
            if (m_Scent.Value != value)
                m_Scent.Value = value;
            var id = value > 0 && of ? of.OwnerClientId : ulong.MaxValue;
            if (m_ScentOf.Value != id)
                m_ScentOf.Value = id;
        }

        void ForgetScents()
        {
            m_Scents.Clear();
            ShowScent(0f, null);
        }

        /// <summary>Host: how thoroughly he searches this player. With the dog there, or because it found them, he opens the tofu.</summary>
        SearchKind KindOfSearch(PlayerHeat player)
        {
            var id = player.OwnerClientId;
            if (m_Witnessed.Contains(id))
                return SearchKind.Witnessed;
            return m_Sniffed.Contains(id) || (HasDog && !DogFull && BannedUnits(player) > 0) ? SearchKind.Sniffed : SearchKind.Patrol;
        }

        /// <summary>Host: he stopped for food on the ground. The dog has been on lentils since March.</summary>
        void ServerFeedDog()
        {
            if (!HasDog)
                return;
            m_DogAteAt.Value = NetworkManager.ServerTime.Time;
            ForgetScents();
        }

        // ---------------------------------------------------------------- every peer

        void ShowDog()
        {
            if (HasDog && !m_DogModel)
                m_DogModel = PoliceDog.Create(this);
            else if (!HasDog)
                RemoveDogModel();
        }

        void RemoveDogModel()
        {
            if (m_DogModel)
                Destroy(m_DogModel.gameObject);
            m_DogModel = null;
        }
    }
}
