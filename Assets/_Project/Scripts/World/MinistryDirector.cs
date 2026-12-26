using ProteinUnderground.Audio;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.Gains;
using ProteinUnderground.Heist;
using ProteinUnderground.Law;
using ProteinUnderground.Player;
using ProteinUnderground.Progress;
using ProteinUnderground.Regime;
using ProteinUnderground.UI;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.World
{
    /// <summary>
    /// The Ministry Quarter, host-owned: which locks are open tonight, who has Clerk Parsnip's key, who is on television, and when the
    /// Minister's desk, the crew's file and the freezer are worth another visit. The place itself is generated (<see cref="Ministry"/>)
    /// and the rules are in <see cref="MinistryRules"/>.
    /// </summary>
    public class MinistryDirector : NetworkBehaviour
    {
        const float k_Tick = .2f;

        readonly NetworkVariable<int> m_Doors = new();
        readonly NetworkVariable<bool> m_Key = new();
        readonly NetworkVariable<int> m_NextAir = new(), m_NextDesk = new(), m_NextFile = new();
        // On air right now: what is being said, and since when (server time).
        readonly NetworkVariable<int> m_Live = new();
        readonly NetworkVariable<double> m_LiveSince = new();
        // On every screen afterwards: what was said, and until when (game time).
        readonly NetworkVariable<int> m_Message = new();
        readonly NetworkVariable<double> m_MessageUntil = new();
        readonly NetworkVariable<bool> m_SawSteak = new();
        readonly NetworkVariable<double> m_SteakUntil = new();
        readonly NetworkVariable<bool> m_Told = new();

        // Host only.
        int m_NextSteak;
        ulong m_Speaker;
        bool m_Alarm;
        float m_NextTick;

        CrewMessage m_Shown;

        public static MinistryDirector Instance { get; private set; }
        static bool Ready => Instance != null && Instance.IsSpawned && GameState.Instance != null;
        static bool Curfew => DayDirector.Instance != null && DayDirector.Instance.IsCurfewNow;
        static int Today => DayDirector.Instance != null ? DayDirector.Instance.Day : GameState.Instance.Day;

        /// <summary>The guards inside, and the one round the studio, only work nights.</summary>
        public static bool NightShift => Ready && ProgressDirector.MinistryOpen && Curfew;
        public static bool AfterHours => Curfew;
        public static bool DoorOpen(MinistryDoorKind door) => Ready && MinistryRules.IsOpen(Instance.m_Doors.Value, door, Curfew);
        public static bool HasKey => Ready && Instance.m_Key.Value;
        public static bool SawTheSteak => Ready && Instance.m_SawSteak.Value;
        /// <summary>The crew has told the town the truth on the air, at least once.</summary>
        public static bool Told => Ready && Instance.m_Told.Value;
        /// <summary>A crate of his steak has made it home, at least once.</summary>
        public static bool SteakHome => Ready && Instance.m_SteakUntil.Value > 0;
        /// <summary>Somebody is talking into the microphone right now.</summary>
        public static bool IsLive => Ready && Instance.m_Live.Value != 0;
        public static float LiveSeconds => IsLive ? (float)(Instance.NetworkManager.ServerTime.Time - Instance.m_LiveSince.Value) : 0f;
        public static bool AirReady => Ready && Today >= Instance.m_NextAir.Value;
        public static bool DeskReady => Ready && Today >= Instance.m_NextDesk.Value;
        public static bool FileReady => Ready && Today >= Instance.m_NextFile.Value;

        /// <summary>The crew's message on the town's screens, or none. The Ministry's films wait until it's over.</summary>
        public static CrewMessage OnScreens => Ready && GameState.Instance.Now < Instance.m_MessageUntil.Value ? (CrewMessage)Instance.m_Message.Value : CrewMessage.None;
        public static bool ScreensTaken => IsLive || OnScreens != CrewMessage.None;
        /// <summary>For one display; empty while somebody is still talking.</summary>
        public static string Slogan(int slot) => OnScreens != CrewMessage.None ? MinistryRules.Slogan(OnScreens, SawTheSteak, slot) : "PLEASE\nSTAND BY";

        /// <summary>Steak got home not long ago, so people ask for it.</summary>
        public static bool SteakInTown => Ready && GameState.Instance.Now < Instance.m_SteakUntil.Value;
        public static bool IsSteak(ProductDefinition product) => product != null && product.Id == "steak";

        void Awake() => Instance = this;
        public override void OnNetworkSpawn() => Instance = this;

        public override void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            base.OnDestroy();
        }

        // ================================================================ requests

        public void RequestDoor(MinistryDoorKind door) => DoorRpc(door);
        public void RequestKey() => KeyRpc();
        public void RequestAir(CrewMessage message) => AirRpc(message);
        public void RequestDesk() => DeskRpc();
        public void RequestFile() => FileRpc();

        PlayerHeat Free(ulong sender)
        {
            var player = HeatDirector.FindPlayer(sender);
            return player == null || player.IsBusy || player.IsHidden || !ProgressDirector.MinistryOpen
                || (player.TryGetComponent<FirstPersonController>(out var body) && body.Riding) ? null : player;
        }

        void Answer(ulong client, MinistryAnswer answer)
        {
            if (answer != MinistryAnswer.Ok && answer != MinistryAnswer.Invalid)
                AnswerRpc(answer, RpcTarget.Single(client, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.Server)]
        void DoorRpc(MinistryDoorKind door, RpcParams rpcParams = default) =>
            Answer(rpcParams.Receive.SenderClientId, ServerDoor(rpcParams.Receive.SenderClientId, door));

        MinistryAnswer ServerDoor(ulong sender, MinistryDoorKind door)
        {
            var player = Free(sender);
            if (player == null || !System.Enum.IsDefined(typeof(MinistryDoorKind), door))
                return MinistryAnswer.Invalid;
            var at = Ministry.DoorPoint(door);
            if (!InteractionRules.IsClientInRange(NetworkManager, sender, at))
                return MinistryAnswer.TooFar;
            if (DoorOpen(door))
                return MinistryAnswer.Ok;
            var muscle = PlayerMuscle.Find(sender);
            var answer = MinistryRules.Try(door, Curfew, Ministry.IsInside(door, player.transform.position), m_Key.Value,
                muscle != null ? muscle.Muscle : 0f, out var loud);
            if (answer != MinistryAnswer.Ok)
                return answer;
            m_Doors.Value |= 1 << (int)door;
            if (loud)
            {
                HeatDirector.Instance.ServerAddHeat(player, MinistryRules.DoorHeat);
                foreach (var officer in OfficerNpc.All)
                    if (officer != null && Vector3.Distance(officer.transform.position, at) < MinistryRules.DoorNoise)
                        officer.ServerInvestigate(at);
            }
            OpenedRpc(at, loud);
            if (door == MinistryDoorKind.Bookcase)
                ServerFindFreezer();
            return MinistryAnswer.Ok;
        }

        void ServerFindFreezer()
        {
            var first = !m_SawSteak.Value;
            m_SawSteak.Value = true;
            var crates = 0;
            if (Today >= m_NextSteak && HeistDirector.Instance != null)
                crates = HeistDirector.Instance.ServerStockFreezer(MinistryRules.Crates(PlayerHeat.All.Count));
            if (crates > 0)
                m_NextSteak = Today + MinistryRules.SteakRest;
            FreezerRpc(crates, first);
        }

        [Rpc(SendTo.Server)]
        void KeyRpc(RpcParams rpcParams = default) => Answer(rpcParams.Receive.SenderClientId, ServerKey(rpcParams.Receive.SenderClientId));

        MinistryAnswer ServerKey(ulong sender)
        {
            var player = Free(sender);
            if (player == null)
                return MinistryAnswer.Invalid;
            if (!InteractionRules.IsClientInRange(NetworkManager, sender, Ministry.ParsnipPoint))
                return MinistryAnswer.TooFar;
            if (m_Key.Value)
                return MinistryAnswer.KeySold;
            if (Curfew)
                return MinistryAnswer.KeyClosed;
            if (!GameState.Instance.TrySpend(MinistryRules.KeyPrice))
                return MinistryAnswer.CantAfford;
            m_Key.Value = true;
            KeyBoughtRpc(player.DisplayName);
            return MinistryAnswer.Ok;
        }

        [Rpc(SendTo.Server)]
        void DeskRpc(RpcParams rpcParams = default) => Answer(rpcParams.Receive.SenderClientId, ServerDesk(rpcParams.Receive.SenderClientId));

        /// <summary>A form, a stamp, a signature that looks like a sprig: the newest decree is gone.</summary>
        MinistryAnswer ServerDesk(ulong sender)
        {
            if (Free(sender) == null || !Curfew || RegimeDirector.Instance == null)
                return MinistryAnswer.Invalid;
            if (!InteractionRules.IsClientInRange(NetworkManager, sender, Ministry.DeskPoint))
                return MinistryAnswer.TooFar;
            if (!DeskReady)
                return MinistryAnswer.DeskRest;
            if (!RegimeDirector.Instance.ServerRepealNewest())
                return MinistryAnswer.DeskEmpty;
            m_NextDesk.Value = Today + MinistryRules.DeskRest;
            DoneRpc("Stamped", "REPEALED, in triplicate. By the time he finds out, it will be a tradition.");
            return MinistryAnswer.Ok;
        }

        [Rpc(SendTo.Server)]
        void FileRpc(RpcParams rpcParams = default) => Answer(rpcParams.Receive.SenderClientId, ServerFile(rpcParams.Receive.SenderClientId));

        MinistryAnswer ServerFile(ulong sender)
        {
            if (Free(sender) == null || !Curfew)
                return MinistryAnswer.Invalid;
            if (!InteractionRules.IsClientInRange(NetworkManager, sender, Ministry.FilePoint))
                return MinistryAnswer.TooFar;
            if (!FileReady)
                return MinistryAnswer.FileRest;
            HeatDirector.Instance.ServerCoolDistrict(HeatDirector.Instance.DistrictHeat);
            if (Raids.RaidDirector.Instance != null)
                Raids.RaidDirector.Instance.ServerLoseCase();
            m_NextFile.Value = Today + MinistryRules.FileRest;
            DoneRpc("Your file is confetti", "No heat in the district, no case for a raid. They'll have to start again from \"big arms, suspicious\".");
            return MinistryAnswer.Ok;
        }

        // ================================================================ on air

        [Rpc(SendTo.Server)]
        void AirRpc(CrewMessage message, RpcParams rpcParams = default) =>
            Answer(rpcParams.Receive.SenderClientId, ServerAir(rpcParams.Receive.SenderClientId, message));

        MinistryAnswer ServerAir(ulong sender, CrewMessage message)
        {
            var player = Free(sender);
            if (player == null || !Curfew || message is not (CrewMessage.Truth or CrewMessage.Advert))
                return MinistryAnswer.Invalid;
            if (IsLive)
                return MinistryAnswer.Live;
            if (!AirReady)
                return MinistryAnswer.AirRest;
            if (!InteractionRules.IsClientInRange(NetworkManager, sender, Ministry.MicPoint) || !Ministry.InStudio(player.transform.position))
                return MinistryAnswer.TooFar;
            if (HeistDirector.Carrying(player))
                return MinistryAnswer.HandsFull;
            m_Speaker = sender;
            m_Alarm = false;
            m_LiveSince.Value = NetworkManager.ServerTime.Time;
            m_Live.Value = (int)message;
            LiveRpc(player.DisplayName);
            return MinistryAnswer.Ok;
        }

        void ServerRunShow()
        {
            if (m_Live.Value == 0)
                return;
            var player = HeatDirector.FindPlayer(m_Speaker);
            var away = player == null || player.IsBusy || !Curfew ? float.PositiveInfinity
                : Vector2.Distance(new Vector2(player.transform.position.x, player.transform.position.z), new Vector2(Ministry.MicPoint.x, Ministry.MicPoint.z));
            if (away > MinistryRules.MicReach)
            {
                m_Live.Value = 0;
                Answer(m_Speaker, MinistryAnswer.DeadAir);
                return;
            }
            var seconds = LiveSeconds;
            if (!m_Alarm && seconds >= MinistryRules.AlarmSeconds)
            {
                // Somebody at the Ministry owns a television.
                m_Alarm = true;
                foreach (var officer in OfficerNpc.All)
                    if (officer != null && officer.GuardsMinistry && Vector3.Distance(officer.transform.position, Ministry.MicPoint) < MinistryRules.AlarmRange)
                        officer.ServerInvestigate(Ministry.MicPoint);
                AlarmRpc();
            }
            if (seconds < MinistryRules.AirSeconds)
                return;
            var message = (CrewMessage)m_Live.Value;
            m_Live.Value = 0;
            m_Message.Value = (int)message;
            m_MessageUntil.Value = GameState.Instance.Now + MinistryRules.MessageDays;
            m_NextAir.Value = Today + MinistryRules.AirRest;
            HeatDirector.Instance.ServerAddDistrictHeat(MinistryRules.AirHeat);
            if (ProgressDirector.Instance != null)
                ProgressDirector.Instance.ServerAddReputation(MinistryRules.Reputation(message, m_SawSteak.Value));
            if (message == CrewMessage.Truth)
                m_Told.Value = true;
            if (message == CrewMessage.Truth && RegimeDirector.Instance != null)
                RegimeDirector.Instance.ServerHeardOnAir(MinistryRules.Resistance(message, m_SawSteak.Value));
            AiredRpc(message, m_SawSteak.Value);
        }

        void Update()
        {
            // Everywhere: an advert works like a decree for a day, so the regime counts again when one starts or ends.
            var shown = OnScreens;
            if (shown != m_Shown && RegimeDirector.Instance != null && RegimeDirector.Instance.IsSpawned)
            {
                m_Shown = shown;
                RegimeDirector.Instance.CountAgain();
            }
            if (!Ready || !IsServer || Time.time < m_NextTick)
                return;
            m_NextTick = Time.time + k_Tick;
            ServerRunShow();
        }

        // ================================================================ host: the rest of the game calls these

        /// <summary>Host: the first time a crate of steak is put down at home.</summary>
        public static void ServerSteakHome()
        {
            if (Ready && Instance.IsServer)
                Instance.m_SteakUntil.Value = GameState.Instance.Now + MinistryRules.SteakTalkDays;
        }

        /// <summary>Host: the day ends. New locks, and the night guards are back where they belong.</summary>
        public void ServerOnDayEnding()
        {
            if (!IsServer)
                return;
            m_Doors.Value = 0;
            m_Key.Value = false;
            m_Live.Value = 0;
            foreach (var officer in OfficerNpc.All)
                if (officer != null && officer.GuardsMinistry && officer.WorksNights)
                    officer.ServerReturnToStation();
        }

        // ================================================================ what everyone sees

        [Rpc(SendTo.SpecifiedInParams)]
        void AnswerRpc(MinistryAnswer answer, RpcParams rpcParams)
        {
            var (title, text) = answer switch
            {
                MinistryAnswer.TooFar => ("Too far", "Get closer."),
                MinistryAnswer.Closed => Curfew ? ("Locked", "Shut for the night. There's a back door in the yard.")
                    : ("Staff only", "Full of people with stamps. Come back after curfew."),
                MinistryAnswer.NoHandle => ("Fire exit", "No handle on this side. Fires only go one way."),
                MinistryAnswer.DoorHolds => ("Ow", $"Ministry oak. You need {MinistryRules.DoorMuscle:0} muscle, or Clerk Parsnip's key."),
                MinistryAnswer.KeySold => ("You have it already", "\"I only had the one,\" whispers the window."),
                MinistryAnswer.KeyClosed => ("Closed", "Clerk Parsnip goes home at curfew. He's very strict about that."),
                MinistryAnswer.CantAfford => ("Not enough cash", $"Clerk Parsnip wants ${MinistryRules.KeyPrice}. He has a pension to think of."),
                MinistryAnswer.HandsFull => ("Hands full", "Put the crate down first. This is television."),
                MinistryAnswer.Live => ("Quiet on set", "Somebody is on air already."),
                MinistryAnswer.DeadAir => ("Dead air", "You left the microphone. The town watched an empty chair."),
                MinistryAnswer.AirRest => ("No signal", "They've unplugged everything after last time. Give it a few days."),
                MinistryAnswer.DeskEmpty => ("An empty desk", "No decree to stamp. He's been thinking all day, says his diary."),
                MinistryAnswer.DeskRest => ("The ink is dry", "They've locked up the stamps after last time. Give it a few days."),
                MinistryAnswer.FileRest => ("An empty folder", "Your new file is still thin. It isn't worth the paper cut."),
                _ => ("Hm", "That didn't work."),
            };
            GameAudio.PlayLocal(SoundId.DealFailed);
            PhoneController.Toast(title, text, true);
        }

        [Rpc(SendTo.Everyone)]
        void OpenedRpc(Vector3 at, bool loud)
        {
            GameAudio.Instance?.PlayAt(SoundId.Knock, at + Vector3.up);
            if (!loud)
                return;
            GameAudio.Instance?.PlayAt(SoundId.Whistle, at + Vector3.up);
            if (PlayerHeat.Local != null && Vector3.Distance(PlayerHeat.Local.transform.position, at) < 12f)
                PhoneController.Toast("CRACK!", "The whole Ministry heard that. Guards are coming to look.", true);
        }

        [Rpc(SendTo.Everyone)]
        void KeyBoughtRpc(Unity.Collections.FixedString64Bytes who)
        {
            GameAudio.PlayLocal(SoundId.CashOut);
            PhoneController.Toast("Clerk Parsnip's key", $"{who} got it. It opens the back door, the studio and the Minister's office, until the locks are changed in the morning.", false);
        }

        [Rpc(SendTo.Everyone)]
        void FreezerRpc(int crates, bool first)
        {
            GameAudio.PlayLocal(crates > 0 ? SoundId.CashIn : SoundId.DealFailed);
            PhoneController.Toast(crates > 0 ? "STEAK." : "Only frost",
                crates > 0 ? $"A whole freezer of it, behind \"1001 Salads\". {crates} crates." : "He's had a big week. The next delivery is in a few days.", crates <= 0);
            if (first && GameState.Instance != null)
                PhoneController.PushLocalText("Big Ron", "He has WHAT behind his bookcase?? Kid. I've eaten lentils for that man. "
                    + "Take the steak home. ALL of it. And then get on his television and tell people.", GameState.Instance.Now);
        }

        [Rpc(SendTo.Everyone)]
        void DoneRpc(string title, string text)
        {
            GameAudio.PlayLocal(SoundId.PackTape);
            PhoneController.Toast(title, text, false);
        }

        [Rpc(SendTo.Everyone)]
        void LiveRpc(Unity.Collections.FixedString64Bytes who)
        {
            GameAudio.PlayLocal(SoundId.TvJingle);
            PhoneController.Toast("ON AIR", $"{who} is on every screen in town. Stay by the microphone for {MinistryRules.AirSeconds:0} seconds.", false);
        }

        [Rpc(SendTo.Everyone)]
        void AlarmRpc()
        {
            GameAudio.Instance?.PlayAt(SoundId.Whistle, Ministry.MicPoint + Vector3.up);
            if (PlayerHeat.Local != null && Ministry.InStudio(PlayerHeat.Local.transform.position))
                PhoneController.Toast("They're watching too", "The guards are on their way to the studio. There's a fire exit on your left, next to the stage.", true);
        }

        [Rpc(SendTo.Everyone)]
        void AiredRpc(CrewMessage message, bool steak)
        {
            GameAudio.PlayLocal(SoundId.CashIn);
            PhoneController.Toast("That's a wrap", message == CrewMessage.Advert
                ? "The whole town saw your advert. Expect more orders for a day. Now run."
                : "The whole town heard you. Every decree is a lot shakier. Now run.", false);
            if (GameState.Instance == null)
                return;
            var name = RegimeDirector.Instance != null && RegimeDirector.Instance.Settings != null ? RegimeDirector.Instance.Settings.MinisterName : "Minister Thyme";
            PhoneController.PushLocalText(name, message == CrewMessage.Advert
                ? "Citizens. What you just saw was a technical fault with excellent prices. Please forget the prices."
                : steak ? "Citizens. The word \"steak\" was a technical fault. I don't know what a steak is. I have never had one with pepper sauce."
                : "Citizens. What you just heard was a technical fault. It had arms. Please return to your lentils.", GameState.Instance.Now);
        }

        // ================================================================ saves and the development menu

        public void ServerCapture(SaveData data) => data.Ministry = new MinistrySave
        {
            Doors = m_Doors.Value, Key = m_Key.Value, NextAir = m_NextAir.Value, NextDesk = m_NextDesk.Value, NextFile = m_NextFile.Value,
            NextSteak = m_NextSteak, Message = m_Message.Value, MessageUntil = m_MessageUntil.Value, SawSteak = m_SawSteak.Value, SteakUntil = m_SteakUntil.Value,
            Told = m_Told.Value,
        };

        public void ServerLoad(SaveData data)
        {
            if (!IsServer || data == null)
                return;
            var save = data.Ministry ?? new MinistrySave();
            m_Doors.Value = save.Doors;
            m_Key.Value = save.Key;
            m_NextAir.Value = save.NextAir;
            m_NextDesk.Value = save.NextDesk;
            m_NextFile.Value = save.NextFile;
            m_NextSteak = save.NextSteak;
            m_Live.Value = 0;
            m_Message.Value = save.Message;
            m_MessageUntil.Value = save.MessageUntil;
            m_SawSteak.Value = save.SawSteak;
            m_SteakUntil.Value = save.SteakUntil;
            m_Told.Value = save.Told || save.Message == (int)CrewMessage.Truth; // saves before version 43 only knew the last message
        }

        /// <summary>Host: the gate opens, and everybody forgets about last time.</summary>
        public void ServerDebugReset()
        {
            if (!IsServer)
                return;
            ProgressDirector.Instance.ServerDebugOpenMinistry();
            m_NextAir.Value = m_NextDesk.Value = m_NextFile.Value = m_NextSteak = 0;
            m_MessageUntil.Value = 0;
            m_Doors.Value = 0;
        }

        public void ServerDebugGo(PlayerHeat player, Vector3 to, float yaw)
        {
            if (IsServer && player != null)
                player.TeleportRpc(to, yaw);
        }

        /// <summary>Host: the crew has been on television and has steak at home, as far as the story knows.</summary>
        public void ServerDebugStory()
        {
            if (!IsServer)
                return;
            m_SawSteak.Value = m_Told.Value = true;
            if (m_SteakUntil.Value <= 0)
                m_SteakUntil.Value = GameState.Instance.Now;
        }

        public void ServerDebugKey()
        {
            if (IsServer)
                m_Key.Value = true;
        }
    }

    [System.Serializable]
    public class MinistrySave
    {
        /// <summary>A bit per <see cref="MinistryDoorKind"/> that was opened tonight.</summary>
        public int Doors;
        public bool Key;
        /// <summary>The first day each job can be done again.</summary>
        public int NextAir, NextDesk, NextFile, NextSteak;
        /// <summary>The <see cref="CrewMessage"/> on the screens, and until when.</summary>
        public int Message;
        public double MessageUntil;
        public bool SawSteak;
        public double SteakUntil;
        /// <summary>Version 43: the truth has been on the air.</summary>
        public bool Told;
    }
}
