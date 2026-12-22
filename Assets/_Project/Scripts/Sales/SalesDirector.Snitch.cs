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

        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
        {
            s.SerializeValue(ref Citizen);
            s.SerializeValue(ref Door);
            s.SerializeValue(ref Outward);
            s.SerializeValue(ref BribedUntil);
            s.SerializeValue(ref LightOn);
        }

        public bool Equals(WardenState other) => Citizen == other.Citizen && Door == other.Door && Outward == other.Outward
            && BribedUntil.Equals(other.BribedUntil) && LightOn == other.LightOn;
    }

    /// <summary>
    /// Snitch boxes and block wardens. While any decree is in force, yellow Ministry boxes stand beside shop doors. Citizens
    /// who dislike the crew walk to one and post a tip, which the Ministry collects a couple of hours later (heat). Players can
    /// talk them out of it on the way, or smash the box first (risky in an officer's sight). Block wardens, the most loyal
    /// citizen on a few streets, watch from their window while their light is on and post tips about any deal they see.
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
                loyalty.Add(m_Citizens.Get(i).RegimeLoyalty);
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
            if (Time.unscaledTime < m_NextSnitchCheck)
                return;
            m_NextSnitchCheck = Time.unscaledTime + Snitch.CheckSeconds;
            if (m_Wardens.Count == 0)
                ServerChooseWardens(); // once the citizens have found their homes
            ServerCitizensConsiderTips(now);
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

        void ServerCitizensConsiderTips(double now)
        {
            if (!m_Citizens || !DecreesActive)
                return;
            var up = new List<bool>();
            for (var i = 0; i < m_Boxes.Count; i++)
                up.Add(BoxUp(i));
            if (!up.Contains(true))
                return;
            var s = Snitch;
            foreach (var npc in CitizenNpc.All)
            {
                if (npc == null || !npc.IsSpawned || npc.AtDoor || npc.Snitching)
                    continue;
                var profile = m_Citizens.Get(npc.CitizenIndex);
                if (profile == null)
                    continue;
                var memory = MemoryOf(BuyerGrowth.CitizenKey(npc.CitizenIndex));
                var seen = NearestSeenPlayer(npc.transform.position + Vector3.up * 1.55f, s.NoticeRange);
                m_NextTipAt.TryGetValue(BuyerGrowth.CitizenKey(npc.CitizenIndex), out var next);
                if (!SnitchRules.WantsToTip(memory.Upset(now), memory.Score(now), profile.RegimeLoyalty, seen != null, now, next,
                        UnityEngine.Random.value, s))
                    continue;
                var box = SnitchRules.NearestBox(m_BoxSites, up, npc.transform.position);
                if (box < 0 || !npc.ServerStartSnitch(box, m_BoxSites[box].Position, seen.DisplayName))
                    continue;
                m_NextTipAt[BuyerGrowth.CitizenKey(npc.CitizenIndex)] = now + s.TipCooldownDays;
            }
        }

        static PlayerHeat NearestSeenPlayer(Vector3 eye, float range)
        {
            PlayerHeat best = null;
            var bestDistance = range * range;
            foreach (var player in PlayerHeat.All)
            {
                if (player == null || !player.IsSpawned || player.IsBusy)
                    continue;
                var target = player.transform.position + Vector3.up * 1.2f;
                var d = (target - eye).sqrMagnitude;
                if (d > bestDistance)
                    continue;
                if (Physics.Linecast(eye, target, out var hit, ~0, QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(player.transform.root))
                    continue;
                best = player;
                bestDistance = d;
            }
            return best;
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

        /// <summary>Host: a citizen reached the box. False if the box is down (they give up).</summary>
        internal bool ServerPostTip(int box, string player, bool warden, bool customer = false)
        {
            if (!BoxUp(box) || GameState.Instance == null)
                return false;
            m_Tips.Add(new SnitchTip { Box = box, Player = player, CollectAt = SnitchRules.CollectAt(GameState.Instance.Now, Snitch), Heat = Snitch.TipHeat, Warden = warden, Customer = customer });
            ServerCountTips();
            return true;
        }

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

        /// <summary>Host, after any deal: a block warden with their light on and a view of it reports it.</summary>
        void CheckWardens(ulong sender, Vector3 position)
        {
            var player = HeatDirector.FindPlayer(sender);
            var state = GameState.Instance;
            if (player == null || state == null || m_Wardens.Count == 0)
                return;
            var target = position + Vector3.up * 1.25f;
            for (var i = 0; i < m_Wardens.Count; i++)
            {
                var w = m_Wardens[i];
                if (!w.LightOn)
                    continue;
                var friendly = MemoryOf(BuyerGrowth.CitizenKey(w.Citizen)).Friendly(state.Now);
                if (SnitchRules.LooksAway(friendly, w.BribedUntil, state.Now))
                    continue;
                var window = w.Door + Vector3.up * 2.6f + w.Outward * 0.4f;
                var delta = target - window;
                if (delta.sqrMagnitude > Snitch.WardenRange * Snitch.WardenRange || Vector3.Dot(delta, w.Outward) < 0f)
                    continue;
                if (Physics.Linecast(window, target, out var hit, ~0, QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(player.transform.root))
                    continue;
                ServerRemember(BuyerGrowth.CitizenKey(w.Citizen), Encounter.Reported);
                var up = new List<bool>();
                for (var b = 0; b < m_Boxes.Count; b++)
                    up.Add(BoxUp(b));
                var box = SnitchRules.NearestBox(m_BoxSites, up, w.Door);
                if (box < 0 || !ServerPostTip(box, player.DisplayName, true))
                    m_Tips.Add(new SnitchTip { Box = -1, Player = player.DisplayName, CollectAt = SnitchRules.CollectAt(state.Now, Snitch), Heat = Snitch.TipHeat, Warden = true });
                WardenSawRpc(m_Citizens.Get(w.Citizen)?.DisplayName ?? "The block warden", box, RpcTarget.Single(sender, RpcTargetUse.Temp));
                return;
            }
        }

        /// <summary>Host, after any deal: customers who dislike the crew and saw it (not the buyer) go and post a tip.</summary>
        void CheckWitnesses(ulong sender, Vector3 position, int buyerCustomer)
        {
            var player = HeatDirector.FindPlayer(sender);
            var state = GameState.Instance;
            if (player == null || state == null || m_BoxSites == null || !DecreesActive)
                return;
            var up = new List<bool>();
            for (var b = 0; b < m_Boxes.Count; b++)
                up.Add(BoxUp(b));
            if (!up.Contains(true))
                return;
            var s = Snitch;
            var target = position + Vector3.up * 1.25f;
            foreach (var npc in new List<CustomerNpc>(CustomerNpc.All))
            {
                if (npc == null || !npc.ServerFreeToSnitch)
                    continue;
                var eye = npc.transform.position + Vector3.up * 1.6f;
                var saw = (target - eye).sqrMagnitude <= s.WitnessRange * s.WitnessRange
                    && (!Physics.Linecast(eye, target, out var hit, ~0, QueryTriggerInteraction.Ignore) || hit.transform.IsChildOf(player.transform.root));
                var key = npc.CustomerIndex;
                var memory = MemoryOf(key);
                m_NextTipAt.TryGetValue(key, out var next);
                if (!SnitchRules.WitnessTips(memory.Upset(state.Now), memory.Score(state.Now), saw, key == buyerCustomer, true, state.Now, next,
                        UnityEngine.Random.value, s))
                    continue;
                var box = SnitchRules.NearestBox(m_BoxSites, up, npc.transform.position);
                if (box < 0 || !npc.ServerStartSnitch(box, m_BoxSites[box].Position, player.DisplayName))
                    continue;
                m_NextTipAt[key] = state.Now + s.TipCooldownDays;
                Debug.Log($"[Snitch] {npc.OfferName} saw {player.DisplayName} deal and is off to snitch box {box}.");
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
            citizen.ServerStopSnitch(player.transform.position);
            // They didn't enjoy being stopped, but there's no tip.
            ServerRemember(citizen.SnitchBuyerKey, Encounter.Annoyed);
            TipStoppedRpc(citizen.OfferName, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        // ---------------------------------------------------------------- answers (local)

        [Rpc(SendTo.SpecifiedInParams)]
        void TipCollectedRpc(bool warden, bool customer, int heat, RpcParams rpcParams) =>
            UI.PhoneController.Toast("Snitch box emptied",
                $"{(warden ? "A block warden's" : customer ? "One of your own customers'" : "A citizen's")} tip about you reached the Ministry. Heat +{heat}.", true);

        [Rpc(SendTo.SpecifiedInParams)]
        void WardenSawRpc(string warden, int box, RpcParams rpcParams) =>
            UI.PhoneController.Toast("Block warden", box >= 0
                ? $"{warden} saw that deal from the window and is filling in a tip for the snitch box. Smash it before the Ministry empties it."
                : $"{warden} saw that deal from the window and phoned it in.", true);

        [Rpc(SendTo.SpecifiedInParams)]
        void SmashedRpc(int box, int lost, bool seen, RpcParams rpcParams) =>
            UI.PhoneController.Toast("Snitch box smashed",
                (lost > 0 ? $"{lost} tip{(lost > 1 ? "s" : "")} about the crew went into the gutter. " : "It was empty. Satisfying anyway. ")
                + (seen ? $"An officer saw you! Heat +{Mathf.RoundToInt(Snitch.SmashSeenHeat)}." : "Nobody saw. The Ministry will put up a new one tomorrow."), seen);

        [Rpc(SendTo.Everyone)]
        void BoxSmashSoundRpc(Vector3 at) => Audio.GameAudio.Instance?.PlayAt(Audio.SoundId.Knock, at);

        [Rpc(SendTo.SpecifiedInParams)]
        void BribeAnswerRpc(bool paid, RpcParams rpcParams) =>
            UI.PhoneController.Toast("Block warden", paid
                ? $"You slip ${Snitch.BribeCost} under the door. The curtains close for {Snitch.BribeDays:0.#} days."
                : $"The crew can't spare ${Snitch.BribeCost} for an envelope.", !paid);

        [Rpc(SendTo.SpecifiedInParams)]
        void TipStoppedRpc(string citizen, RpcParams rpcParams) =>
            UI.PhoneController.Toast("Tip stopped", $"You talked {citizen} out of posting that tip. They're not happy about it.", false);

        // ---------------------------------------------------------------- save

        internal void ServerCaptureSnitch(Days.SaveData data)
        {
            data.SnitchTips = new List<SnitchTip>(m_Tips);
            ServerCaptureFriendTips(data);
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
