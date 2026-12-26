using System;
using System.Collections.Generic;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.Interaction;
using ProteinUnderground.Law;
using ProteinUnderground.World;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace ProteinUnderground.Sales
{
    public enum StrangerPhase : byte
    {
        /// <summary>Nobody is there.</summary>
        Away,
        SteppingOut,
        /// <summary>Walking up to a player.</summary>
        Coming,
        /// <summary>Next to them, waiting for an answer.</summary>
        Waiting,
        /// <summary>The trap has closed: shouting about it before the chase.</summary>
        Gotcha,
        Leaving,
        /// <summary>Unmasked, and running.</summary>
        Fleeing,
        SteppingIn,
    }

    public enum StrangerReply : byte { Opening, Sold, Gotcha, Unmasked, Offended, Refused, NoStock, TooFar }

    /// <summary>One stranger: what they want and what is odd about them. Whether they are an officer stays with the host.</summary>
    public struct StrangerVisit : INetworkSerializable, IEquatable<StrangerVisit>
    {
        public int Seed;
        public Clue Clues;
        public ulong Player;
        public int Product;
        public int Quantity;
        public int Price;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Seed);
            serializer.SerializeValue(ref Clues);
            serializer.SerializeValue(ref Player);
            serializer.SerializeValue(ref Product);
            serializer.SerializeValue(ref Quantity);
            serializer.SerializeValue(ref Price);
        }

        public bool Equals(StrangerVisit o) => Seed == o.Seed && Clues == o.Clues && Player == o.Player && Product == o.Product
                                               && Quantity == o.Quantity && Price == o.Price;
        public override bool Equals(object obj) => obj is StrangerVisit o && Equals(o);
        public override int GetHashCode() => Seed;
    }

    /// <summary>
    /// A stranger who walks up to a player and asks to buy: a real customer, or an undercover officer
    /// (<see cref="UndercoverRules"/>). The same body is a new person every time. The host decides everything; players look, ask
    /// (<see cref="UI.StrangerView"/>) and then sell, call the bluff or send them away.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class StrangerNpc : NetworkBehaviour, IInteractable
    {
        const float k_ThinkSeconds = 0.25f, k_WalkSpeed = 2f, k_FleeSpeed = 4.8f, k_StepSpeed = 1.1f;
        const float k_NearestDoor = 14f, k_FarthestDoor = 55f, k_CrackleEvery = 6.5f, k_TagDistance = 7f;
        const string k_TipKey = "Guide.Strangers";

        [SerializeField] TextMesh m_NameTag;

        // The look is applied when the visit changes and the body shown when the phase does, so the visit comes first.
        readonly NetworkVariable<StrangerVisit> m_Visit = new();
        readonly NetworkVariable<StrangerPhase> m_Phase = new();

        NavMeshAgent m_Agent;
        ModularNpc m_Body;
        bool m_Shown = true;
        float m_NextCrackle;

        // Host only.
        bool m_Officer;
        bool m_Greeted;
        double m_NextVisitAt = double.NaN;
        double m_LastNow;
        float m_NextThink, m_PhaseEnds, m_WalkEnds;
        int m_Door;
        Vector3 m_StepFrom;
        float m_Step;
        ulong m_Talker; // whoever spoke to them last: they stay with that player for a while
        float m_TalkUntil;

        public static StrangerNpc Instance { get; private set; }

        public StrangerVisit Visit => m_Visit.Value;
        public StrangerPhase Phase => m_Phase.Value;
        public bool Talkable => IsSpawned && !World.LiberationDirector.OnTheDay && Phase is StrangerPhase.Coming or StrangerPhase.Waiting;
        /// <summary>The trap has just closed on this player; the chase starts in a moment.</summary>
        public bool Closing(ulong client) => IsSpawned && Phase == StrangerPhase.Gotcha && Visit.Player == client;

        /// <summary>The player who asked for something, with the host's answer and the money.</summary>
        public static event Action<StrangerReply, int> Replied;

        void Awake()
        {
            m_Agent = GetComponent<NavMeshAgent>();
            m_Body = GetComponent<ModularNpc>();
        }

        // Behind the main menu there is nobody on the street either.
        void Start()
        {
            if (!IsSpawned)
                Show(false, true);
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            m_Visit.OnValueChanged += OnVisitChanged;
            m_Phase.OnValueChanged += OnPhaseChanged;
            m_Agent.enabled = false;
            m_NextVisitAt = double.NaN;
            if (IsServer)
                m_Phase.Value = StrangerPhase.Away;
            Dress(m_Visit.Value);
            Show(Phase != StrangerPhase.Away);
        }

        public override void OnNetworkDespawn()
        {
            m_Visit.OnValueChanged -= OnVisitChanged;
            m_Phase.OnValueChanged -= OnPhaseChanged;
            Show(false);
            if (Instance == this)
                Instance = null;
        }

        // ---------------------------------------------------------------- every peer

        void OnVisitChanged(StrangerVisit before, StrangerVisit now) => Dress(now);

        void OnPhaseChanged(StrangerPhase before, StrangerPhase now)
        {
            Show(now != StrangerPhase.Away);
            if (now == StrangerPhase.Gotcha)
            {
                var officer = OfficerNpc.Undercover;
                if (officer)
                    officer.WearFace(Look(Visit.Seed, Visit.Clues, out var height), height);
                Audio.GameAudio.Instance?.PlayAt(Audio.SoundId.Whistle, transform.position);
            }
            if (m_NameTag != null)
                m_NameTag.text = now == StrangerPhase.Gotcha ? "UNDERCOVER!" : "A stranger";
        }

        void Dress(StrangerVisit visit)
        {
            if (!m_Body || visit.Seed == 0)
                return;
            var look = Look(visit.Seed, visit.Clues, out var height);
            m_Body.height = height;
            m_Body.muscle = 6 + visit.Seed % 28; // nobody who needs protein this badly is big
            m_Body.Disguise(look, visit.Clues);
            if (Phase == StrangerPhase.Away)
                Show(false, true); // a new body, not on the street yet
        }

        /// <summary>A new face for every visit, the same on every PC. Nothing here says who is an officer, apart from the clues.</summary>
        public static NpcAppearance Look(int seed, Clue clues, out float height)
        {
            var random = new System.Random(seed);
            T Any<T>(params T[] options) => options[random.Next(options.Length)];
            Color Hex(int rgb) => new((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f);

            var look = NpcAppearance.Default;
            look.skin = (NpcAppearance.Skin)random.Next(4);
            look.eyes = (NpcAppearance.Eyes)random.Next(4);
            look.hair = Any(NpcAppearance.Hair.SideSweep, NpcAppearance.Hair.Curls, NpcAppearance.Hair.TopKnot, NpcAppearance.Hair.Bald,
                NpcAppearance.Hair.SlickBack, NpcAppearance.Hair.Bob);
            look.hairColour = Hex(Any(0x30180F, 0x15110F, 0x8A4A25, 0xD9A850, 0xB8B4AC));
            look.facialHair = Any(NpcAppearance.Beard.CleanShaven, NpcAppearance.Beard.CleanShaven, NpcAppearance.Beard.Moustache,
                NpcAppearance.Beard.Goatee, NpcAppearance.Beard.FullBeard);
            look.clothes = Any(NpcAppearance.Outfit.Tee, NpcAppearance.Outfit.Hoodie, NpcAppearance.Outfit.Stripes,
                NpcAppearance.Outfit.Polo, NpcAppearance.Outfit.Cardigan);
            look.shirt = Hex(Any(0xE0A03A, 0xC8604A, 0x7FA8C8, 0xB98AC4, 0xE8D9A8, 0x7DB07A));
            look.trousers = Hex(Any(0x9A8A6A, 0x7C8FA3, 0xA9A18F, 0x8C6A4E)); // light, so black boots stand out
            look.accent = Hex(Any(0x8E3B46, 0x3E6B63, 0xF2B632));
            look.hat = Any(NpcAppearance.Hat.None, NpcAppearance.Hat.None, NpcAppearance.Hat.Beanie, NpcAppearance.Hat.FlatCap,
                NpcAppearance.Hat.Bucket);
            look.glasses = Any(NpcAppearance.Eyewear.None, NpcAppearance.Eyewear.None, NpcAppearance.Eyewear.Shades,
                NpcAppearance.Eyewear.RoundGlasses);
            look.badge = (clues & Clue.Badge) != 0 ? NpcAppearance.Badge.Star : NpcAppearance.Badge.None;
            if ((clues & Clue.Moustache) != 0)
                look.facialHair = NpcAppearance.Beard.CleanShaven;
            height = 0.94f + 0.14f * (float)random.NextDouble();
            return look;
        }

        void Show(bool show, bool again = false)
        {
            if (m_Shown == show && !again)
                return;
            m_Shown = show;
            foreach (Transform child in transform)
                child.gameObject.SetActive(show);
            if (TryGetComponent<Collider>(out var body))
                body.enabled = show;
        }

        void Update()
        {
            if (!IsSpawned)
                return;
            if (m_Shown)
            {
                if (m_Body)
                    m_Body.SlipMoustache();
                var camera = Camera.main;
                if (m_NameTag != null)
                    m_NameTag.gameObject.SetActive(camera != null
                        && (camera.transform.position - transform.position).sqrMagnitude < k_TagDistance * k_TagDistance);
                if ((Visit.Clues & Clue.Radio) != 0 && Talkable && Time.time >= m_NextCrackle)
                {
                    m_NextCrackle = Time.time + k_CrackleEvery;
                    Audio.GameAudio.Instance?.PlayAt(Audio.SoundId.RadioCrackle, transform.position + Vector3.up * 1.2f);
                }
            }
            if (IsServer)
                ServerUpdate();
        }

        // ---------------------------------------------------------------- interaction (local)

        public bool CanInteract => Talkable;
        public string InteractionText => "Talk to the stranger";
        public void Interact() => UI.StrangerView.Open(this);

        /// <summary>Local: they wait a bit longer while somebody is talking to them.</summary>
        public void RequestTalk() => TalkRpc();
        /// <summary>Local: the goods are across.</summary>
        public void RequestSell() => SellRpc();
        /// <summary>Local: "You're a cop!"</summary>
        public void RequestAccuse() => AccuseRpc();
        public void RequestRefuse() => RefuseRpc();

        // ---------------------------------------------------------------- requests (host)

        bool ServerCanAnswer(ulong sender, out PlayerHeat player)
        {
            player = HeatDirector.FindPlayer(sender);
            return Talkable && player != null && !player.IsBusy
                   && Vector3.Distance(player.transform.position, transform.position) <= UndercoverRules.Reach;
        }

        [Rpc(SendTo.Server)]
        void TalkRpc(RpcParams rpcParams = default)
        {
            if (!ServerCanAnswer(rpcParams.Receive.SenderClientId, out var player))
                return;
            if (Phase != StrangerPhase.Waiting)
                ServerWait(player);
            m_Talker = rpcParams.Receive.SenderClientId;
            m_TalkUntil = Time.time + UndercoverRules.TalkSeconds;
            m_PhaseEnds = Mathf.Max(m_PhaseEnds, m_TalkUntil);
            Face(player.transform.position);
        }

        [Rpc(SendTo.Server)]
        void SellRpc(RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var sales = SalesDirector.Instance;
            if (sales == null)
                return;
            if (!ServerCanAnswer(sender, out var player))
            {
                sales.ServerStrangerDealOff(sender);
                Tell(sender, StrangerReply.TooFar);
                return;
            }
            if (!sales.ServerStrangerDeal(player, Visit, m_Officer, out var paid))
            {
                Tell(sender, StrangerReply.NoStock);
                return;
            }
            Face(player.transform.position);
            if (!m_Officer)
            {
                Tell(sender, StrangerReply.Sold, paid);
                sales.ServerReactToSale(this, null, Visit.Product, true); // on the way out
                ServerLeave(StrangerPhase.Leaving);
                return;
            }
            var visit = m_Visit.Value;
            visit.Player = sender; // whoever sold is the one he is after
            m_Visit.Value = visit;
            Stand();
            m_Phase.Value = StrangerPhase.Gotcha;
            m_PhaseEnds = Time.time + UndercoverRules.GotchaSeconds;
            Tell(sender, StrangerReply.Gotcha);
        }

        [Rpc(SendTo.Server)]
        void AccuseRpc(RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            if (!ServerCanAnswer(sender, out var player))
                return;
            if (m_Officer)
            {
                var dropped = Mathf.Max(1, Mathf.RoundToInt(Visit.Price * UndercoverRules.DroppedShare));
                GameState.Instance.AddCash(dropped);
                player.ServerSetHeat(player.Heat - UndercoverRules.UnmaskedRelief);
                Progress.ProgressDirector.Instance?.ServerAddReputation(UndercoverRules.UnmaskedReputation);
                Tell(sender, StrangerReply.Unmasked, dropped);
                ServerLeave(StrangerPhase.Fleeing);
                return;
            }
            HeatDirector.Instance?.ServerAddHeat(player, UndercoverRules.OffendedHeat); // they make a scene
            Tell(sender, StrangerReply.Offended);
            ServerLeave(StrangerPhase.Leaving);
        }

        [Rpc(SendTo.Server)]
        void RefuseRpc(RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            if (!ServerCanAnswer(sender, out _))
                return;
            Tell(sender, StrangerReply.Refused);
            ServerLeave(StrangerPhase.Leaving);
        }

        void Tell(ulong client, StrangerReply reply, int money = 0) =>
            ReplyRpc(reply, money, Visit.Seed, Visit.Clues, RpcTarget.Single(client, RpcTargetUse.Temp));

        [Rpc(SendTo.SpecifiedInParams)]
        void ReplyRpc(StrangerReply reply, int money, int seed, Clue clues, RpcParams rpcParams)
        {
            Replied?.Invoke(reply, money);
            string Said(string line) => $"\"{line}\"";
            switch (reply)
            {
                case StrangerReply.Opening:
                    UI.PhoneController.Toast("A STRANGER", Said(UndercoverLines.Opening(seed, clues)), false);
                    TipOnce();
                    break;
                case StrangerReply.Sold:
                    UI.PhoneController.Toast("SOLD · A real customer", $"{Said(UndercoverLines.Thanks(seed))}  +${money} dirty cash", false);
                    break;
                case StrangerReply.Gotcha:
                    UI.PhoneController.Toast("UNDERCOVER OFFICER · RUN!", $"{Said(UndercoverLines.Gotcha(seed))} He's keeping the goods.", true);
                    Audio.GameAudio.PlayLocal(Audio.SoundId.OfficerHalt);
                    break;
                case StrangerReply.Unmasked:
                    UI.PhoneController.Toast("UNMASKED!", $"{Said(UndercoverLines.Unmasked(seed))} He dropped ${money} of Ministry money. "
                        + "Your heat goes down.", false);
                    Audio.GameAudio.PlayLocal(Audio.SoundId.SearchClean);
                    break;
                case StrangerReply.Offended:
                    UI.PhoneController.Toast("NOT A COP", $"{Said(UndercoverLines.Offended(seed))} People are staring.", true);
                    Audio.GameAudio.PlayLocal(Audio.SoundId.DealFailed);
                    break;
                case StrangerReply.Refused:
                    UI.PhoneController.Toast("A STRANGER", Said(UndercoverLines.Refused(seed)), false);
                    break;
                case StrangerReply.NoStock:
                    UI.PhoneController.Toast("NO SALE", "You can't sell them that right now.", true);
                    break;
                default:
                    UI.PhoneController.Toast("NO SALE", "They walked off. Get closer.", true);
                    break;
            }
        }

        /// <summary>Local: Big Ron explains strangers the first time one asks this player for something.</summary>
        static void TipOnce()
        {
            if (PlayerPrefs.GetInt(k_TipKey, 0) == 1 || GameState.Instance == null)
                return;
            PlayerPrefs.SetInt(k_TipKey, 1);
            UI.PhoneController.PushLocalText("Big Ron", "New face asking for goods? Careful. The Ministry sends cops in disguise now. Look them over: "
                + "moustache, boots, radio. Then ask two questions. ONE odd thing means nothing, people are odd. TWO odd things is a cop.",
                GameState.Instance.Now);
        }

        // ---------------------------------------------------------------- the visit (host)

        void ServerUpdate()
        {
            if (Phase is StrangerPhase.SteppingOut or StrangerPhase.SteppingIn)
            {
                ServerStep();
                return;
            }
            if (World.LiberationDirector.OnTheDay)
                return; // even he is watching
            if (Time.time < m_NextThink)
                return;
            m_NextThink = Time.time + k_ThinkSeconds;
            var state = GameState.Instance;
            if (state == null || !state.IsSpawned)
                return;
            switch (Phase)
            {
                case StrangerPhase.Away:
                    ServerSchedule(state.Now);
                    break;
                case StrangerPhase.Coming:
                case StrangerPhase.Waiting:
                    ServerCourt();
                    break;
                case StrangerPhase.Gotcha:
                    if (Time.time >= m_PhaseEnds)
                        ServerSpring();
                    break;
                default:
                    if (Time.time >= m_WalkEnds)
                        ServerGone();
                    else if (!m_Agent.pathPending && (!m_Agent.hasPath || m_Agent.remainingDistance < 0.5f))
                        ServerStepInside();
                    break;
            }
        }

        static bool Curfew => DayDirector.Instance != null && DayDirector.Instance.IsCurfewNow;

        void ServerSchedule(double now)
        {
            // A new game, or a save from another time.
            if (double.IsNaN(m_NextVisitAt) || now < m_LastNow || now - m_LastNow > 0.5)
                m_NextVisitAt = now + SalesRules.Hours(1.5f + Random.value);
            m_LastNow = now;
            if (now < m_NextVisitAt)
                return;
            m_NextThink = Time.time + 5f; // not a good moment: look again soon
            var days = DayDirector.Instance;
            if (GameClock.DayNumber(now) < UndercoverRules.FirstDay || Progress.StoryMission.Active || days == null || days.IsCurfewNow
                || SalesRules.HourOfDay(now) > days.CurfewHour - 1.5f)
                return;
            var people = new List<PlayerHeat>();
            foreach (var player in PlayerHeat.All)
                if (ServerWorthAsking(player))
                    people.Add(player);
            if (people.Count > 0)
            {
                var chosen = people[Random.Range(0, people.Count)];
                ServerVisit(chosen, Random.value < UndercoverRules.CopChance(chosen.Heat));
            }
        }

        static bool ServerWorthAsking(PlayerHeat player)
        {
            if (player == null || !player.IsSpawned || player.IsBusy || player.IsHidden || Heist.HeistDirector.Carrying(player)
                || SalesDirector.IsHandingOver(player.OwnerClientId)
                || (DayDirector.Instance != null && DayDirector.Instance.IsSafe(player.transform.position)))
                return false;
            foreach (var officer in OfficerNpc.All)
                if (officer != null && officer.Pursuing(player.OwnerClientId))
                    return false;
            return true;
        }

        /// <summary>Host: somebody sets off for this player. False when they have nothing to sell, or nobody can get to them.</summary>
        internal bool ServerVisit(PlayerHeat player, bool officer)
        {
            if (!IsServer || Phase != StrangerPhase.Away || player == null)
                return false;
            var undercover = OfficerNpc.Undercover;
            if (undercover == null || !undercover.ReadyForDisguise)
                return false; // still walking back from the last one
            if (!SalesDirector.ServerStrangerWants(player, out var product, out var quantity, out var price) || !ServerFindDoor(player, out m_Door))
                return false;

            var state = GameState.Instance;
            m_Officer = officer;
            m_Greeted = false;
            m_Talker = player.OwnerClientId;
            m_TalkUntil = 0f;
            m_NextVisitAt = state.Now + SalesRules.Hours(UndercoverRules.NextVisitHours(Random.value));
            m_Visit.Value = new StrangerVisit
            {
                Seed = Random.Range(1, int.MaxValue),
                Clues = UndercoverRules.Roll(officer, UndercoverRules.Clumsy(GameClock.DayNumber(state.Now)), () => Random.value),
                Player = player.OwnerClientId,
                Product = product,
                Quantity = quantity,
                Price = price,
            };
            var door = CitizenNpc.Entrances()[m_Door];
            var outward = Vector3.ProjectOnPlane(door.Street - door.Inside, Vector3.up);
            m_Agent.enabled = false;
            GetComponent<NetworkTransform>().Teleport(door.Inside, Quaternion.LookRotation(outward), transform.localScale);
            m_StepFrom = door.Inside;
            m_Step = -0.4f; // everyone has the new place before the door opens
            m_Phase.Value = StrangerPhase.SteppingOut;
            return true;
        }

        /// <summary>A door around the corner, not right in front of anybody.</summary>
        static bool ServerFindDoor(PlayerHeat player, out int door)
        {
            door = -1;
            var doors = CitizenNpc.Entrances();
            var near = new List<int>();
            for (var i = 0; i < doors.Count; i++)
            {
                var distance = Vector3.Distance(doors[i].Street, player.transform.position);
                if (distance < k_NearestDoor || distance > k_FarthestDoor)
                    continue;
                var clear = true;
                foreach (var other in PlayerHeat.All)
                    if (other != null && Vector3.Distance(other.transform.position, doors[i].Street) < k_NearestDoor)
                        clear = false;
                if (clear)
                    near.Add(i);
            }
            if (!NavMesh.SamplePosition(player.transform.position, out var there, 2f, NavMesh.AllAreas))
                return false;
            var path = new NavMeshPath();
            for (var tries = 0; tries < 6 && near.Count > 0; tries++)
            {
                var pick = Random.Range(0, near.Count);
                if (NavMesh.CalculatePath(doors[near[pick]].Street, there.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete)
                {
                    door = near[pick];
                    return true;
                }
                near.RemoveAt(pick);
            }
            return false;
        }

        // The doorway is off the navmesh: walk the last metre by hand.
        void ServerStep()
        {
            var door = CitizenNpc.Entrances()[m_Door];
            var goal = Phase == StrangerPhase.SteppingOut ? door.Street : door.Inside;
            var way = goal - m_StepFrom;
            m_Step += Time.deltaTime * k_StepSpeed;
            var t = way.magnitude < 0.01f ? 1f : Mathf.Clamp01(m_Step / way.magnitude);
            transform.position = Vector3.Lerp(m_StepFrom, goal, t);
            way.y = 0f;
            if (way.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(way), 540f * Time.deltaTime);
            if (t < 1f)
                return;
            if (Phase == StrangerPhase.SteppingIn)
            {
                ServerGone();
                return;
            }
            m_Agent.enabled = true;
            m_Agent.Warp(door.Street);
            m_Agent.isStopped = false;
            m_Agent.speed = k_WalkSpeed;
            m_WalkEnds = Time.time + UndercoverRules.WalkSeconds;
            m_Phase.Value = StrangerPhase.Coming;
        }

        /// <summary>Walking up to the player, and hanging around for an answer.</summary>
        void ServerCourt()
        {
            var player = HeatDirector.FindPlayer(Visit.Player);
            var talking = SalesDirector.IsHandingOver(m_Talker);
            if (Curfew || !ServerWorthAskingStill(player) || (Phase == StrangerPhase.Coming && Time.time >= m_WalkEnds)
                || (Phase == StrangerPhase.Waiting && Time.time >= m_PhaseEnds && !talking))
            {
                ServerLeave(StrangerPhase.Leaving);
                return;
            }
            var distance = Vector3.Distance(player.transform.position, transform.position);
            if (Phase == StrangerPhase.Waiting)
            {
                // A friend can do the talking.
                var talker = Time.time < m_TalkUntil || talking ? HeatDirector.FindPlayer(m_Talker) : null;
                if (talker != null && Vector3.Distance(talker.transform.position, transform.position) <= UndercoverRules.FollowAt)
                {
                    Face(talker.transform.position);
                    return;
                }
                if (distance <= UndercoverRules.FollowAt)
                {
                    Face(player.transform.position);
                    return;
                }
                m_WalkEnds = Mathf.Max(m_WalkEnds, Time.time + 15f);
                m_Phase.Value = StrangerPhase.Coming;
            }
            if (distance <= UndercoverRules.StopAt)
            {
                ServerWait(player);
                return;
            }
            if (NavMesh.SamplePosition(player.transform.position, out var hit, 2f, NavMesh.AllAreas))
                m_Agent.SetDestination(hit.position);
        }

        // At home nobody can be arrested, so nobody follows you in there either.
        static bool ServerWorthAskingStill(PlayerHeat player) => player != null && player.IsSpawned && !player.IsBusy && !player.IsHidden
            && !(DayDirector.Instance != null && DayDirector.Instance.IsSafe(player.transform.position));

        void ServerWait(PlayerHeat player)
        {
            Stand();
            Face(player.transform.position);
            m_Phase.Value = StrangerPhase.Waiting;
            m_PhaseEnds = Mathf.Max(m_PhaseEnds, Time.time + UndercoverRules.WaitSeconds);
            if (m_Greeted)
                return;
            m_Greeted = true;
            Tell(Visit.Player, StrangerReply.Opening);
        }

        void ServerLeave(StrangerPhase how)
        {
            var doors = CitizenNpc.Entrances();
            var best = float.MaxValue;
            var player = HeatDirector.FindPlayer(Visit.Player);
            for (var i = 0; i < doors.Count; i++)
            {
                var distance = Vector3.Distance(doors[i].Street, transform.position);
                // Not the door next to the player: they'd vanish in front of them.
                if (player != null && Vector3.Distance(doors[i].Street, player.transform.position) < 9f)
                    distance += 40f;
                if (distance >= best)
                    continue;
                best = distance;
                m_Door = i;
            }
            m_PhaseEnds = 0f;
            m_WalkEnds = Time.time + UndercoverRules.WalkSeconds;
            m_Phase.Value = how;
            if (!m_Agent.isOnNavMesh)
            {
                ServerGone();
                return;
            }
            m_Agent.isStopped = false;
            m_Agent.speed = how == StrangerPhase.Fleeing ? k_FleeSpeed : k_WalkSpeed * 0.8f;
            m_Agent.SetDestination(doors[m_Door].Street);
        }

        void ServerStepInside()
        {
            m_Agent.ResetPath();
            if (Vector3.Distance(transform.position, CitizenNpc.Entrances()[m_Door].Street) > 1.5f)
            {
                m_Agent.SetDestination(CitizenNpc.Entrances()[m_Door].Street); // pushed off the path; gone at the latest when the time is up
                return;
            }
            m_Agent.enabled = false;
            m_StepFrom = transform.position;
            m_Step = 0f;
            m_Phase.Value = StrangerPhase.SteppingIn;
        }

        /// <summary>The coat comes off: a real officer stands where the stranger stood.</summary>
        void ServerSpring()
        {
            var player = HeatDirector.FindPlayer(Visit.Player);
            var officer = OfficerNpc.Undercover;
            if (player != null && officer != null)
                officer.ServerSpringTrap(player, transform.position, transform.rotation);
            ServerGone();
        }

        void ServerGone()
        {
            m_PhaseEnds = 0f;
            if (m_Agent.enabled && m_Agent.isOnNavMesh)
                m_Agent.ResetPath();
            m_Agent.enabled = false;
            m_Phase.Value = StrangerPhase.Away;
        }

        void Stand()
        {
            if (m_Agent.enabled && m_Agent.isOnNavMesh)
                m_Agent.ResetPath();
        }

        void Face(Vector3 point)
        {
            var way = Vector3.ProjectOnPlane(point - transform.position, Vector3.up);
            if (way.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(way);
        }
    }
}
