using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Gains;
using ProteinUnderground.Law;
using ProteinUnderground.Raids;
using ProteinUnderground.Regime;
using ProteinUnderground.World;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    /// <summary>
    /// Street chatter. The host decides who says what (<see cref="StreetTalk"/>) and sends each line to everyone near enough to read it;
    /// <see cref="UI.SpeechBubbles"/> draws it. Nothing here is saved, and no rule depends on it.
    /// </summary>
    public partial class SalesDirector
    {
        const float k_ChatterTick = .4f;
        const float k_Earshot = 24f;    // metres from a player: further away nobody could read it
        const float k_Readable = 16f;   // remarks come from people this near: a bubble is gone at 18 m
        const float k_Passing = 4.5f;   // to say something to somebody in passing
        const float k_RemarkGap = 3.5f; // real seconds between remarks anywhere in town, at least
        const double k_NewsDays = 1.0;

        sealed class Gossip
        {
            public ModularNpc First, Second; // First says the even lines
            public CitizenNpc Holds;         // the pair that stopped for it, or null in passing
            public CitizenNpc HoldsWith;
            public string[] Lines;
            public int Next;
            public float NextAt;
        }

        readonly List<Gossip> m_Gossips = new();
        readonly List<string> m_RecentTalk = new();
        readonly List<(TownNews what, string about, double when)> m_News = new();
        readonly Dictionary<ModularNpc, float> m_QuietUntil = new();
        readonly Dictionary<ModularNpc, float> m_SpeaksUntil = new();
        readonly List<ModularNpc> m_Talkers = new();
        System.Random m_TalkRandom = new();
        float m_NextChatter, m_NextRemark, m_LastArrest = -100f;
        bool m_WasChase;

        void SpawnChatter()
        {
            m_Gossips.Clear();
            m_RecentTalk.Clear();
            m_News.Clear();
            m_QuietUntil.Clear();
            m_SpeaksUntil.Clear();
            m_WasChase = false;
            if (!IsServer)
                return;
            HeatDirector.ServerArrested += OnTownArrest;
            RaidDirector.Reported += OnTownRaid;
            ServerRageStarted += OnTownRage;
            RegimeDirector.BroadcastReceived += OnTownDecree;
        }

        void DespawnChatter()
        {
            HeatDirector.ServerArrested -= OnTownArrest;
            RaidDirector.Reported -= OnTownRaid;
            ServerRageStarted -= OnTownRage;
            RegimeDirector.BroadcastReceived -= OnTownDecree;
            m_Gossips.Clear();
            m_News.Clear();
            m_QuietUntil.Clear();
            m_SpeaksUntil.Clear();
        }

        // ---------------------------------------------------------------- news

        void OnTownArrest(ulong player)
        {
            m_LastArrest = Time.time;
            ServerNews(TownNews.Arrest);
        }

        void OnTownRaid(RaidReport report) => ServerNews(report.Verdict == RaidVerdict.Clean ? TownNews.RaidClean : TownNews.RaidFound);
        void OnTownRage(int customer, RageTarget target) => ServerNews(TownNews.Rage, StreetTalk.ShortName(m_Roster.Get(customer)?.DisplayName));

        void OnTownDecree(int decree)
        {
            var definition = RegimeDirector.Instance != null ? RegimeDirector.Instance.GetDecree(decree) : null;
            if (definition != null)
                ServerNews(TownNews.Decree, definition.DisplayName);
        }

        /// <summary>Host: something the street will talk about until tomorrow. The newest of each kind replaces the last one.</summary>
        internal void ServerNews(TownNews what, string about = null)
        {
            if (!IsServer || GameState.Instance == null)
                return;
            m_News.RemoveAll(n => n.what == what);
            m_News.Add((what, about, GameState.Instance.Now));
        }

        // A chase that ends without an arrest is a good story.
        void ServerWatchChases()
        {
            var chase = false;
            foreach (var officer in OfficerNpc.All)
                chase |= officer != null && officer.IsSpawned && officer.Mode == OfficerMode.Chase;
            if (m_WasChase && !chase && Time.time - m_LastArrest > 6f)
                ServerNews(TownNews.Escape);
            m_WasChase = chase;
        }

        // ---------------------------------------------------------------- two people stop to talk

        /// <summary>Host: give these two something to say. Returns how long they'll need, in seconds.</summary>
        internal float ServerStartGossip(CitizenNpc a, CitizenNpc b)
        {
            const float quiet = 6f;
            // Nobody around to read it: they just nod at each other.
            if (!a.Voice || !b.Voice || !InEarshot(a.transform.position))
                return quiet;
            var lines = StreetTalk.Gossip(TopicFor(a.Voice, b.Voice), m_TalkRandom, m_RecentTalk, out var swap);
            var gossip = new Gossip { First = swap ? b.Voice : a.Voice, Second = swap ? a.Voice : b.Voice, Holds = a, HoldsWith = b, Lines = lines, NextAt = Mathf.Max(Time.time + .7f, SpeaksUntil(a.Voice), SpeaksUntil(b.Voice)) };
            m_Gossips.Add(gossip);
            return gossip.NextAt - Time.time + StreetTalk.SecondsFor(lines) + .8f;
        }

        StreetTalk.Topic TopicFor(ModularNpc a, ModularNpc b)
        {
            var now = GameState.Instance.Now;
            m_News.RemoveAll(n => now - n.when > k_NewsDays || n.when > now);
            var topic = new StreetTalk.Topic
            {
                FirstSize = SizeOf(a), SecondSize = SizeOf(b), FirstBelieves = Believes(a), SecondBelieves = Believes(b), Raining = ModularNpc.Raining,
            };
            if (m_News.Count > 0)
            {
                var news = m_News[m_TalkRandom.Next(m_News.Count)];
                topic.News = news.what;
                topic.NewsAbout = news.about;
            }
            if (m_Citizens && m_Citizens.Count > 0)
            {
                var i = m_TalkRandom.Next(m_Citizens.Count);
                var neighbour = m_Citizens.Get(i);
                if (!neighbour.AlwaysSnitches && neighbour.Area == TownArea.Burrows && a != CitizenNpc.Find(i)?.Voice && b != CitizenNpc.Find(i)?.Voice)
                {
                    topic.Neighbour = StreetTalk.ShortName(neighbour.DisplayName);
                    topic.NeighbourShops = CitizenRoutine.StartOf(i, false, Duty.Shop);
                }
            }
            return topic;
        }

        internal static bool Believes(ModularNpc npc) => npc.TryGetComponent<CitizenNpc>(out var citizen) && citizen.AlwaysSnitches;

        static string NameOf(ModularNpc npc) =>
            StreetTalk.ShortName(npc.TryGetComponent<IOfferTarget>(out var target) ? target.OfferName : null);

        SizeStage SizeOf(ModularNpc npc)
        {
            var key = npc.TryGetComponent<IOfferTarget>(out var target) ? BuyerKey(target) : null;
            return key.HasValue ? StreetTalk.StageOf(GrowthAt(key.Value, GameState.Instance.Now)) : SizeStage.Usual;
        }

        // ---------------------------------------------------------------- every tick

        void ServerChatterTick()
        {
            if (Time.time < m_NextChatter)
                return;
            m_NextChatter = Time.time + k_ChatterTick;
            ServerWatchChases();
            for (var i = m_Gossips.Count - 1; i >= 0; i--)
                if (!ServerNextLine(m_Gossips[i]))
                    m_Gossips.RemoveAt(i);
            if (Time.time < m_NextRemark || m_Gossips.Count > 3)
                return;
            m_NextRemark = Time.time + (ServerRemark() ? k_RemarkGap + (float)m_TalkRandom.NextDouble() * 3f : .8f);
        }

        /// <summary>Host: the next line, when it's time. False once the talk is over, or somebody walked off.</summary>
        bool ServerNextLine(Gossip gossip)
        {
            if (!CanTalk(gossip.First) || !CanTalk(gossip.Second))
                return false;
            if (gossip.Holds ? !gossip.Holds.ServerChattingWith(gossip.HoldsWith)
                : (gossip.First.transform.position - gossip.Second.transform.position).sqrMagnitude > 100f)
                return false;
            // One at a time: either of them may still be muttering something from before.
            if (Time.time < Mathf.Max(gossip.NextAt, SpeaksUntil(gossip.First), SpeaksUntil(gossip.Second)))
                return true;
            if (gossip.Next >= gossip.Lines.Length)
                return false;
            var first = gossip.Next % 2 == 0;
            var line = gossip.Lines[gossip.Next++].Replace("{you}", NameOf(first ? gossip.Second : gossip.First));
            ServerSay(first ? gossip.First : gossip.Second, line);
            gossip.NextAt = Time.time + StreetTalk.SecondsFor(line) + StreetTalk.Breath;
            return true;
        }

        /// <summary>Host: somebody near a player says something to a passer-by, to the player or to themselves.</summary>
        bool ServerRemark()
        {
            m_Talkers.Clear();
            foreach (var citizen in CitizenNpc.All)
                Consider(citizen ? citizen.Voice : null);
            for (var i = 0; i < m_CustomerStates.Count; i++)
            {
                var customer = CustomerNpc.Find(i);
                Consider(customer ? customer.Voice : null);
            }
            while (m_Talkers.Count > 0)
            {
                var pick = m_TalkRandom.Next(m_Talkers.Count);
                var speaker = m_Talkers[pick];
                m_Talkers.RemoveAt(pick);
                if (!ServerRemark(speaker))
                    continue;
                m_QuietUntil[speaker] = Time.time + 10f + (float)m_TalkRandom.NextDouble() * 10f;
                return true;
            }
            return false;
        }

        void Consider(ModularNpc npc)
        {
            if (npc && CanTalk(npc) && !InGossip(npc) && (!m_QuietUntil.TryGetValue(npc, out var until) || Time.time >= until) && InEarshot(npc.transform.position, k_Readable))
                m_Talkers.Add(npc);
        }

        bool ServerRemark(ModularNpc speaker)
        {
            var at = speaker.transform.position;
            var believer = Believes(speaker);
            // Muscle first: nobody walks past that without a word.
            foreach (var client in NetworkManager.ConnectedClientsList)
            {
                var player = client.PlayerObject;
                var settings = MuscleConfig.Settings;
                if (!player || !settings || !player.TryGetComponent<PlayerMuscle>(out var body) || HeatDirector.FindPlayer(client.ClientId)?.IsBusy == true
                    || (player.transform.position - at).sqrMagnitude > k_Passing * k_Passing || m_TalkRandom.NextDouble() > .6
                    || !InSight(at, player.transform))
                    continue;
                var lines = StreetTalk.PlayerLines(MuscleRules.Physique(body.Muscle, settings), believer);
                if (lines == null)
                    continue;
                ServerSay(speaker, StreetTalk.Pick(lines, m_TalkRandom, m_RecentTalk));
                return true;
            }
            var bench = speaker.TryGetComponent<CitizenNpc>(out var citizen) && citizen.OnBench ? citizen.BenchNeighbour : null;
            if (bench && bench.Voice && CanTalk(bench.Voice) && !InGossip(bench.Voice))
            {
                m_Gossips.Add(Between(speaker, bench.Voice, StreetTalk.Gossip(TopicFor(speaker, bench.Voice), m_TalkRandom, m_RecentTalk, out var turned), turned));
                return true;
            }
            var near = NearestTalker(speaker);
            if (near)
            {
                var size = SizeOf(near);
                if (size != SizeStage.Usual && m_TalkRandom.NextDouble() < .75)
                {
                    m_Gossips.Add(Between(speaker, near, StreetTalk.Pick(StreetTalk.SizeLines(size, believer), m_TalkRandom, m_RecentTalk), false));
                    return true;
                }
                if (m_TalkRandom.NextDouble() < .65)
                {
                    m_Gossips.Add(Between(speaker, near, StreetTalk.Gossip(TopicFor(speaker, near), m_TalkRandom, m_RecentTalk, out var swap), swap));
                    return true;
                }
            }
            // Talking to yourself is less common.
            if (m_TalkRandom.NextDouble() > .5)
                return false;
            ServerSay(speaker, StreetTalk.Pick(MutterFor(citizen), m_TalkRandom, m_RecentTalk));
            return true;
        }

        static string[] MutterFor(CitizenNpc citizen) =>
            !citizen ? StreetTalk.Alone
            : citizen.ServerInQueue ? StreetTalk.Queue
            : citizen.OnBench ? StreetTalk.Lunch
            : citizen.ServerDuty == Duty.Work ? StreetTalk.ToWork
            : citizen.ServerDuty == Duty.Home ? StreetTalk.Homeward
            : StreetTalk.Alone;

        static Gossip Between(ModularNpc a, ModularNpc b, string[] lines, bool swap) =>
            new() { First = swap ? b : a, Second = swap ? a : b, Lines = lines, NextAt = 0f };

        ModularNpc NearestTalker(ModularNpc speaker)
        {
            ModularNpc best = null;
            var bestDistance = k_Passing * k_Passing;
            void Try(ModularNpc other)
            {
                if (!other || other == speaker || !CanTalk(other) || InGossip(other))
                    return;
                var distance = (other.transform.position - speaker.transform.position).sqrMagnitude;
                if (distance >= bestDistance || !InSight(speaker.transform.position, other.transform))
                    return;
                bestDistance = distance;
                best = other;
            }
            foreach (var citizen in CitizenNpc.All)
                Try(citizen ? citizen.Voice : null);
            for (var i = 0; i < m_CustomerStates.Count; i++)
            {
                var customer = CustomerNpc.Find(i);
                Try(customer ? customer.Voice : null);
            }
            return best;
        }

        bool InGossip(ModularNpc npc) => m_Gossips.Exists(g => g.First == npc || g.Second == npc);

        static bool CanTalk(ModularNpc npc) => npc && npc.isActiveAndEnabled
            && (npc.TryGetComponent<CitizenNpc>(out var citizen) ? citizen.ServerCanTalk : npc.TryGetComponent<CustomerNpc>(out var customer) && customer.ServerCanTalk);

        bool InEarshot(Vector3 at, float range = k_Earshot)
        {
            foreach (var client in NetworkManager.ConnectedClientsList)
                if (client.PlayerObject && (client.PlayerObject.transform.position - at).sqrMagnitude < range * range)
                    return true;
            return false;
        }

        static bool InSight(Vector3 from, Transform to) =>
            !Physics.Linecast(from + Vector3.up * 1.5f, to.position + Vector3.up * 1.4f, out var hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            || hit.transform.IsChildOf(to) || hit.transform.GetComponentInParent<ModularNpc>();

        void ServerSay(ModularNpc speaker, string line)
        {
            if (!speaker.TryGetComponent<NetworkObject>(out var body) || !body.IsSpawned)
                return;
            m_SpeaksUntil[speaker] = Time.time + StreetTalk.SecondsFor(line);
            SayRpc(body.NetworkObjectId, line);
        }

        /// <summary>Host: this one has something to say, unless they're busy or halfway through a sentence.</summary>
        internal bool ServerSpeak(ModularNpc speaker, string line)
        {
            if (!CanTalk(speaker) || Time.time < SpeaksUntil(speaker))
                return false;
            m_Gossips.RemoveAll(g => g.First == speaker || g.Second == speaker);
            ServerSay(speaker, line);
            m_QuietUntil[speaker] = Time.time + 10f;
            return true;
        }

        float SpeaksUntil(ModularNpc npc) => m_SpeaksUntil.TryGetValue(npc, out var until) ? until : 0f;

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        void SayRpc(ulong speaker, string line)
        {
            if (NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(speaker, out var body) && body.TryGetComponent<ModularNpc>(out var npc))
                UI.SpeechBubbles.Say(npc, line, StreetTalk.SecondsFor(line));
        }

        // ---------------------------------------------------------------- development builds

        /// <summary>Host: bring two citizens in front of the player and let them talk. With <paramref name="big"/>, one of them grows first.</summary>
        public void ServerTestChatter(bool big)
        {
            var me = PlayerHeat.Local;
            var state = GameState.Instance;
            if (!IsServer || me == null || state == null)
                return;
            CitizenNpc first = null;
            foreach (var citizen in CitizenNpc.All)
            {
                if (!citizen || citizen.AlwaysSnitches || !citizen.ServerFreeToFilm || citizen.Partner)
                    continue;
                var side = me.transform.right * (first ? 1.1f : -1.1f);
                if (!citizen.ServerDebugBring(me.transform.position + me.transform.forward * 4f + side, me.transform.position))
                    continue;
                if (!first)
                {
                    first = citizen;
                    continue;
                }
                if (big)
                    ServerTestGrow(BuyerGrowth.CitizenKey(citizen.CitizenIndex), state.Now);
                CitizenNpc.ServerChat(first, citizen);
                return;
            }
            UI.PhoneController.Toast("Street", "Everyone's indoors or busy, or there's no pavement in front of you.", true);
        }

        // Firm, then big, then huge, then more than the Ministry can measure.
        void ServerTestGrow(int buyer, double now)
        {
            var index = GrowthIndex(buyer);
            var growth = index < 0 ? new BuyerGrowth { Buyer = buyer } : m_Growth[index];
            var firm = StreetTalk.StageOf(growth.At(now)) != SizeStage.Usual;
            growth.Purchase(now, new BuyerDose(firm ? 30f : 15f, 48f, .4f, true));
            growth.Earned = growth.Target; // no waiting
            if (index < 0) m_Growth.Add(growth);
            else m_Growth[index] = growth;
        }
    }
}
