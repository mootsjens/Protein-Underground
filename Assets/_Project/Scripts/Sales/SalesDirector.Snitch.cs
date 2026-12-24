using System;
using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    /// <summary>A snitch box as every peer sees it: smashed until when, and how many tips wait inside.</summary>
    public struct SnitchBoxState : INetworkSerializable, IEquatable<SnitchBoxState>
    {
        public double DownUntil;
        public int Tips;

        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
        {
            s.SerializeValue(ref DownUntil);
            s.SerializeValue(ref Tips);
        }

        public bool Equals(SnitchBoxState other) => DownUntil.Equals(other.DownUntil) && Tips == other.Tips;
    }

    /// <summary>A block warden: which citizen, their front door, whether their light is on, and whether they've been paid off.</summary>
    public struct WardenState : INetworkSerializable, IEquatable<WardenState>
    {
        public int Citizen;
        public Vector3 Door;
        public Vector3 Outward;
        public double BribedUntil;
        public bool LightOn;
        /// <summary>Who their phone is pointed at from the window (see <see cref="SnitchShot.Synced"/>; 0: nobody).</summary>
        public ulong Filming;

        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
        {
            s.SerializeValue(ref Citizen);
            s.SerializeValue(ref Door);
            s.SerializeValue(ref Outward);
            s.SerializeValue(ref BribedUntil);
            s.SerializeValue(ref LightOn);
            s.SerializeValue(ref Filming);
        }

        public bool Equals(WardenState other) => Citizen == other.Citizen && Door == other.Door && Outward == other.Outward
            && BribedUntil.Equals(other.BribedUntil) && LightOn == other.LightOn && Filming == other.Filming;
    }

    /// <summary>
    /// Snitch boxes and block wardens. While any decree is in force, yellow Ministry boxes stand beside shop doors. Citizens
    /// who dislike the crew photograph them at something illegal (see the Photos part) and walk the picture to one, which the
    /// Ministry empties a couple of hours later (heat). Players can talk them out of it on the way, or smash the box first
    /// (risky in an officer's sight). Block wardens, the most loyal citizen on a few streets, watch from their window while
    /// their light is on and photograph anything illegal they see.
    /// Win them over, slip an envelope under their door, or wait until their light goes out.
    /// </summary>
    public partial class SalesDirector
    {
        NetworkList<SnitchBoxState> m_Boxes;
        NetworkList<WardenState> m_Wardens;
        readonly List<SnitchTip> m_Tips = new();            // host
        readonly Dictionary<int, double> m_NextTipAt = new(); // host: NpcMemory key (customer index or citizen key) -> game time
        List<BoxSite> m_BoxSites;
        readonly List<SnitchBox> m_BoxFixtures = new();
        readonly List<WardenFlag> m_FlagFixtures = new();
        float m_NextSnitchCheck;

        public SnitchSettings Snitch => m_StreetSettings != null && m_StreetSettings.Snitch != null ? m_StreetSettings.Snitch : s_DefaultSnitch;
        static readonly SnitchSettings s_DefaultSnitch = new();

        static bool DecreesActive => Regime.RegimeDirector.Modifiers.Decrees.Count > 0;

        public bool BoxUp(int box) =>
            box >= 0 && box < m_Boxes.Count && GameState.Instance != null
            && SnitchRules.BoxUp(DecreesActive, m_Boxes[box].DownUntil, GameState.Instance.Now);

        public int TipsIn(int box) => box >= 0 && box < m_Boxes.Count ? m_Boxes[box].Tips : 0;

        internal BoxSite BoxSiteAt(int box) => m_BoxSites[box];

        public int WardenIndexOf(int citizen)
        {
            for (var i = 0; i < m_Wardens.Count; i++)
            {
                if (m_Wardens[i].Citizen == citizen)
                    return i;
            }
            return -1;
        }

        public int WardenCount => m_Wardens != null ? m_Wardens.Count : 0;

        internal WardenState WardenAt(int index) => m_Wardens[index];

        void CreateSnitchLists()
        {
            m_Boxes = new NetworkList<SnitchBoxState>();
            m_Wardens = new NetworkList<WardenState>();
        }

        // ---------------------------------------------------------------- every peer: fixtures

        void SpawnSnitchFixtures()
        {
            m_BoxSites = SnitchRules.ChooseBoxSites(World.Doorway.All(), Snitch.Boxes, Snitch.BoxSpacing);
            for (var i = 0; i < m_BoxSites.Count; i++)
                m_BoxFixtures.Add(SnitchBox.Install(this, i, m_BoxSites[i]));
            m_Wardens.OnListChanged += OnWardensChanged;
            RebuildFlags();
            if (!IsServer)
                return;
            m_Boxes.Clear();
            foreach (var _ in m_BoxSites)
                m_Boxes.Add(default);
        }

        void ClearSnitchFixtures()
        {
            if (m_Wardens != null)
                m_Wardens.OnListChanged -= OnWardensChanged;
            foreach (var box in m_BoxFixtures)
                if (box) Destroy(box.gameObject);
            m_BoxFixtures.Clear();
            foreach (var flag in m_FlagFixtures)
                if (flag) Destroy(flag.gameObject);
            m_FlagFixtures.Clear();
        }

        void OnWardensChanged(NetworkListEvent<WardenState> e)
        {
            if (e.Type == NetworkListEvent<WardenState>.EventType.Value && e.Index < m_FlagFixtures.Count && m_FlagFixtures[e.Index])
                return; // a light or a bribe: the flag reads it each frame
            RebuildFlags();
        }

        void RebuildFlags()
        {
            foreach (var flag in m_FlagFixtures)
                if (flag) Destroy(flag.gameObject);
            m_FlagFixtures.Clear();
            for (var i = 0; i < m_Wardens.Count; i++)
                m_FlagFixtures.Add(WardenFlag.Install(this, i, m_Wardens[i]));
        }

        // ---------------------------------------------------------------- host

        /// <summary>Host, once the citizens are out: the most loyal citizen on a few streets becomes a block warden.</summary>
        void ServerChooseWardens()
        {
            if (!m_Citizens)
                return;
            var loyalty = new List<float>();
            var homes = new List<Vector3?>();
            var doors = new List<(Vector3 door, Vector3 outward)>();
            for (var i = 0; i < m_Citizens.Count; i++)
            {
                var profile = m_Citizens.Get(i);
                loyalty.Add(profile.AlwaysSnitches ? -1f : profile.RegimeLoyalty); // true believers patrol the streets instead
                var npc = CitizenNpc.Find(i);
                if (npc != null && npc.ServerHomeDoor(out var door, out var outward))
                {
                    homes.Add(door);
                    doors.Add((door, outward));
                }
                else
                {
                    homes.Add(null);
                    doors.Add(default);
                }
            }
            var chosen = SnitchRules.ChooseWardens(loyalty, homes, Snitch.Wardens, Snitch.WardenMinLoyalty, Snitch.WardenSpacing);
            var bribes = new Dictionary<int, double>();
            if (m_LoadedBribes != null)
                foreach (var bribe in m_LoadedBribes) bribes[bribe.Citizen] = bribe.Until;
            foreach (var w in m_Wardens)
                bribes[w.Citizen] = Math.Max(w.BribedUntil, bribes.TryGetValue(w.Citizen, out var saved) ? saved : 0);
            m_Wardens.Clear();
            foreach (var i in chosen)
            {
                bribes.TryGetValue(i, out var bribed);
                m_Wardens.Add(new WardenState { Citizen = i, Door = doors[i].door, Outward = doors[i].outward, BribedUntil = bribed });
            }
        }

        void ServerSnitchTick(double now)
        {
            if (!IsServer || m_BoxSites == null)
                return;
            ServerCollectTips(now);
            ServerUpdateLights(now);
            ServerWatchTick(now);
            if (Time.unscaledTime < m_NextSnitchCheck)
                return;
            m_NextSnitchCheck = Time.unscaledTime + Snitch.CheckSeconds;
            if (m_Wardens.Count == 0)
                ServerChooseWardens(); // once the citizens have found their homes
        }

        void ServerCollectTips(double now)
        {
            for (var i = m_Tips.Count - 1; i >= 0; i--)
            {
                var tip = m_Tips[i];
                if (tip.IsFriendTip)
                {
                    ServerFriendTipTick(i, now);
                    continue;
                }
                if (now < tip.CollectAt)
                    continue;
                var player = PlayerNamed(tip.Player);
                if (player == null)
                    continue; // they're away: the Ministry waits for them
                m_Tips.RemoveAt(i);
                ServerCountTips();
                var law = HeatDirector.Instance;
                if (law != null)
                    law.ServerAddHeat(player, tip.Heat);
                ServerShowPhoto(player, tip, $"Exhibit A: {PhotoRules.Describe(tip.Act)}");
                TipCollectedRpc(tip.Warden, tip.Customer, Mathf.RoundToInt(tip.Heat), RpcTarget.Single(player.OwnerClientId, RpcTargetUse.Temp));
            }
        }

        void ServerUpdateLights(double now)
        {
            var hour = (float)((now - Math.Floor(now)) * 24.0);
            for (var i = 0; i < m_Wardens.Count; i++)
            {
                var w = m_Wardens[i];
                var npc = CitizenNpc.Find(w.Citizen);
                var on = SnitchRules.LightOn(npc != null && npc.ServerAtHome, hour, Snitch);
                if (on == w.LightOn)
                    continue;
                w.LightOn = on;
                m_Wardens[i] = w;
            }
        }

        static PlayerHeat PlayerNamed(string name)
        {
            if (string.IsNullOrEmpty(name))
                return null;
            foreach (var player in PlayerHeat.All)
            {
                if (player != null && player.IsSpawned && string.Equals(player.DisplayName, name, StringComparison.OrdinalIgnoreCase))
                    return player;
            }
            return null;
        }

        /// <summary>Host: a photo goes into a box. False if the box is down (they give up).</summary>
        internal bool ServerPostTip(int box, SnitchPhoto photo, bool warden, bool customer = false)
        {
            if (!BoxUp(box) || GameState.Instance == null)
                return false;
            m_Tips.Add(TipWith(photo, box, SnitchRules.CollectAt(GameState.Instance.Now, Snitch), warden, customer));
            ServerCountTips();
            return true;
        }

        static SnitchTip TipWith(SnitchPhoto photo, int box, double collectAt, bool warden, bool customer) => new()
        {
            Box = box, Player = photo.Player, CollectAt = collectAt, Heat = photo.Heat, Warden = warden, Customer = customer,
            Act = photo.Act, By = photo.By, Picture = photo.Picture,
        };

        void ServerCountTips()
        {
            for (var b = 0; b < m_Boxes.Count; b++)
            {
                var count = 0;
                foreach (var tip in m_Tips)
                    if (tip.Box == b) count++;
                if (m_Boxes[b].Tips == count)
                    continue;
                var state = m_Boxes[b];
                state.Tips = count;
                m_Boxes[b] = state;
            }
        }

        // ---------------------------------------------------------------- requests

        internal void RequestSmash(int box) => SmashRpc(box);

        [Rpc(SendTo.Server)]
        void SmashRpc(int box, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var player = HeatDirector.FindPlayer(sender);
            var state = GameState.Instance;
            if (player == null || player.IsBusy || state == null || !BoxUp(box)
                || (player.transform.position - m_BoxSites[box].Position).sqrMagnitude > Snitch.Reach * Snitch.Reach * 4f)
                return;
            ServerReadFriendTips(box, player);
            ServerSpillPhotos(box, player);
            ServerMarkAct(sender, IllegalAct.Smashing);
            var lost = SnitchRules.DropTipsIn(m_Tips, box);
            var b = m_Boxes[box];
            b.DownUntil = state.Now + Snitch.SmashedDays;
            b.Tips = 0;
            m_Boxes[box] = b;
            var seen = false;
            foreach (var officer in OfficerNpc.All)
            {
                if (officer != null && officer.IsSpawned && officer.ServerSees(player))
                {
                    seen = true;
                    officer.ServerAddSuspicion(sender, 0.6f);
                    break;
                }
            }
            if (seen && HeatDirector.Instance != null)
                HeatDirector.Instance.ServerAddHeat(player, Snitch.SmashSeenHeat);
            Regime.RegimeDirector.Instance?.ServerResistanceAct(Regime.RepealTask.SnitchBoxes);
            ServerNews(TownNews.BoxSmashed);
            SmashedRpc(box, lost, seen, RpcTarget.Single(sender, RpcTargetUse.Temp));
            BoxSmashSoundRpc(m_BoxSites[box].Position);
        }

        internal void RequestBribe(int warden) => BribeRpc(warden);

        [Rpc(SendTo.Server)]
        void BribeRpc(int warden, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var player = HeatDirector.FindPlayer(sender);
            var state = GameState.Instance;
            if (player == null || player.IsBusy || state == null || warden < 0 || warden >= m_Wardens.Count)
                return;
            var w = m_Wardens[warden];
            if ((player.transform.position - w.Door).sqrMagnitude > Snitch.Reach * Snitch.Reach * 4f)
                return;
            if (!state.TrySpend(Snitch.BribeCost))
            {
                BribeAnswerRpc(false, RpcTarget.Single(sender, RpcTargetUse.Temp));
                return;
            }
            w.BribedUntil = Math.Max(w.BribedUntil, state.Now) + Snitch.BribeDays;
            m_Wardens[warden] = w;
            BribeAnswerRpc(true, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        internal void RequestStopTip(ISnitch snitch) => StopTipRpc(snitch.NetworkObject);

        [Rpc(SendTo.Server)]
        void StopTipRpc(NetworkObjectReference target, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var player = HeatDirector.FindPlayer(sender);
            if (player == null || player.IsBusy || !target.TryGet(out var obj) || !obj.TryGetComponent<ISnitch>(out var citizen)
                || !citizen.Snitching || (player.transform.position - citizen.transform.position).sqrMagnitude > Snitch.Reach * Snitch.Reach)
                return;
            if (citizen is CitizenNpc { AlwaysSnitches: true })
            {
                TipRefusedRpc(citizen.OfferName, RpcTarget.Single(sender, RpcTargetUse.Temp));
                return;
            }
            citizen.ServerStopSnitch(player.transform.position);
            // They didn't enjoy being stopped, but there's no tip.
            ServerRemember(citizen.SnitchBuyerKey, Encounter.Annoyed);
            TipStoppedRpc(citizen.OfferName, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        // ---------------------------------------------------------------- answers (local)

        [Rpc(SendTo.SpecifiedInParams)]
        void TipCollectedRpc(bool warden, bool customer, int heat, RpcParams rpcParams) =>
            UI.PhoneController.Toast("Snitch box emptied",
                $"{(warden ? "A block warden's" : customer ? "One of your own customers'" : "A citizen's")} photo of you reached the Ministry. Heat +{heat}.", true);

        [Rpc(SendTo.SpecifiedInParams)]
        void WardenSawRpc(string warden, int box, IllegalAct act, RpcParams rpcParams) =>
            UI.PhoneController.Toast("Block warden", box >= 0
                ? $"Click! {warden} has a photo of you {PhotoRules.Describe(act)}, and it's in the nearest snitch box. Smash it before the Ministry empties it."
                : $"Click! {warden} has a photo of you {PhotoRules.Describe(act)} and is sending it to the Ministry.", true);

        [Rpc(SendTo.SpecifiedInParams)]
        void SmashedRpc(int box, int lost, bool seen, RpcParams rpcParams) =>
            UI.PhoneController.Toast("Snitch box smashed",
                (lost > 0 ? $"{lost} photo{(lost > 1 ? "s" : "")} of the crew fell out, and went into the gutter. " : "It was empty. Satisfying anyway. ")
                + (seen ? $"An officer saw you! Heat +{Mathf.RoundToInt(Snitch.SmashSeenHeat)}." : "Nobody saw. The Ministry will put up a new one tomorrow."), seen);

        [Rpc(SendTo.Everyone)]
        void BoxSmashSoundRpc(Vector3 at) => Audio.GameAudio.Instance?.PlayAt(Audio.SoundId.BoxSmash, at);

        [Rpc(SendTo.SpecifiedInParams)]
        void BribeAnswerRpc(bool paid, RpcParams rpcParams) =>
            UI.PhoneController.Toast("Block warden", paid
                ? $"You slip ${Snitch.BribeCost} under the door. The curtains close for {Snitch.BribeDays:0.#} days."
                : $"The crew can't spare ${Snitch.BribeCost} for an envelope.", !paid);

        [Rpc(SendTo.SpecifiedInParams)]
        void TipStoppedRpc(string citizen, RpcParams rpcParams) =>
            UI.PhoneController.Toast("Photo deleted", $"You talked {citizen} out of posting that photo. They're not happy about it.", false);

        [Rpc(SendTo.SpecifiedInParams)]
        void TipRefusedRpc(string citizen, RpcParams rpcParams) =>
            UI.PhoneController.Toast("Not a chance", $"{citizen} covers both ears and hums at you. There's no reasoning with this one: smash the box instead.", true);

        // ---------------------------------------------------------------- save

        internal void ServerCaptureSnitch(Days.SaveData data)
        {
            data.SnitchTips = new List<SnitchTip>(m_Tips);
            ServerCaptureFriendTips(data);
            ServerCapturePhotos(data);
            data.SnitchBoxesDownUntil = new List<double>();
            foreach (var b in m_Boxes)
                data.SnitchBoxesDownUntil.Add(b.DownUntil);
            data.WardenBribes = new List<Days.WardenBribeSave>();
            foreach (var w in m_Wardens)
            {
                if (w.BribedUntil > 0)
                    data.WardenBribes.Add(new Days.WardenBribeSave { Citizen = w.Citizen, Until = w.BribedUntil });
            }
        }

        internal void ServerLoadSnitch(Days.SaveData data)
        {
            m_Tips.Clear();
            m_NextTipAt.Clear();
            if (data.SnitchTips != null)
                m_Tips.AddRange(data.SnitchTips);
            ServerLoadFriendTips(data);
            ServerLoadPhotos(data);
            for (var i = 0; i < m_Boxes.Count; i++)
            {
                var b = m_Boxes[i];
                b.DownUntil = data.SnitchBoxesDownUntil != null && i < data.SnitchBoxesDownUntil.Count ? data.SnitchBoxesDownUntil[i] : 0;
                m_Boxes[i] = b;
            }
            ServerCountTips();
            for (var i = 0; i < m_Wardens.Count; i++)
            {
                var w = m_Wardens[i];
                w.BribedUntil = 0;
                if (data.WardenBribes != null)
                {
                    foreach (var bribe in data.WardenBribes)
                        if (bribe.Citizen == w.Citizen) w.BribedUntil = bribe.Until;
                }
                m_Wardens[i] = w;
            }
            m_LoadedBribes = data.WardenBribes; // wardens may be chosen after the load
        }

        List<Days.WardenBribeSave> m_LoadedBribes;

        void ServerResetSnitch()
        {
            m_Tips.Clear();
            m_NextTipAt.Clear();
            m_LoadedBribes = null;
            ServerResetFriendTips();
            ServerResetPhotos();
            s_HandingOver.Clear();
            if (m_Boxes == null)
                return;
            for (var i = 0; i < m_Boxes.Count; i++)
                m_Boxes[i] = default;
            for (var i = 0; i < m_Wardens.Count; i++)
            {
                var w = m_Wardens[i];
                w.BribedUntil = 0;
                m_Wardens[i] = w;
            }
        }
    }
}
