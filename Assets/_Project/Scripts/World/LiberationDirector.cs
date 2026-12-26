using System.Collections.Generic;
using ProteinUnderground.Audio;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.Gains;
using ProteinUnderground.Law;
using ProteinUnderground.Player;
using ProteinUnderground.Progress;
using ProteinUnderground.UI;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.World
{
    /// <summary>
    /// Protein Liberation Day, host-owned: the food on the long table in Maple Square, the notice that picks the day, and the march to the
    /// Ministry. The clock stands still at noon while it lasts, and there are no orders, raids or arrests. The people are the town's own
    /// customers and citizens (see the Crowd part), so the crowd is as big as the crew made it. The rules are in <see cref="LiberationRules"/>.
    /// </summary>
    public partial class LiberationDirector : NetworkBehaviour
    {
        const float k_Tick = .1f;
        const string k_Ron = "Big Ron";

        readonly NetworkVariable<LiberationStage> m_Stage = new();
        readonly NetworkVariable<double> m_Noon = new();
        readonly NetworkVariable<bool> m_Marched = new();
        readonly NetworkVariable<int> m_Crowd = new(), m_Town = new(), m_Left = new();
        readonly NetworkVariable<bool> m_DogLeft = new();
        NetworkList<int> m_Table;

        float m_NextTick;

        public static LiberationDirector Instance { get; private set; }
        static bool Ready => Instance != null && Instance.IsSpawned && GameState.Instance != null;

        public static LiberationStage Stage => Ready ? Instance.m_Stage.Value : LiberationStage.None;
        /// <summary>It's happening right now: the clock stands still and the law has other things on its mind.</summary>
        public static bool OnTheDay => Stage >= LiberationStage.March;
        /// <summary>The long table is out, from the moment the crew can get into the Ministry Quarter.</summary>
        public static bool TableOut => Ready && ProgressDirector.MinistryOpen;
        public static int Portions => Ready ? Instance.m_Table.Count : 0;
        public static int Portion(int i) => Ready && i < Instance.m_Table.Count ? Instance.m_Table[i] : -1;
        public static bool Fed => Portions >= LiberationRules.Portions;
        public static bool GoalsDone
        {
            get
            {
                var (jacked, regulars) = Sales.SalesDirector.Jacked;
                return LiberationRules.Ready(MinistryDirector.Told, MinistryDirector.SteakHome, Portions, jacked, regulars);
            }
        }
        /// <summary>The noon on the notice is today's.</summary>
        public static bool IsToday => Stage == LiberationStage.Posted && System.Math.Floor(GameState.Instance.Now) >= System.Math.Floor(Instance.m_Noon.Value);
        public static string Banner => Ready ? LiberationRules.Banner(Stage, IsToday, Instance.m_Crowd.Value, Instance.m_Town.Value, Instance.m_Left.Value, Instance.m_DogLeft.Value) : null;
        public static string Story => LiberationRules.Story(Stage, Ready && Instance.m_Marched.Value);

        void Awake()
        {
            Instance = this;
            m_Table = new NetworkList<int>();
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (IsServer)
                ServerForget();
        }

        public override void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            base.OnDestroy();
        }

        // ================================================================ the long table

        static bool IsFood(int product)
        {
            var goods = GameState.Instance.Catalog.Get(product);
            return goods != null && LiberationRules.IsFood(goods.Id, goods.IsContraband);
        }

        /// <summary>The cheapest food in a backpack, so nobody gives away a steak by accident. -1 when there is none.</summary>
        internal static int FoodIn(ItemStack[] slots)
        {
            var now = GameState.Instance.Now;
            var found = -1;
            var price = int.MaxValue;
            for (var i = 0; i < slots.Length; i++)
            {
                if (slots[i].IsEmpty || Spoilage.IsSpoiled(slots[i], now) || !IsFood(slots[i].ProductIndex))
                    continue;
                var costs = (int)GameState.Instance.Catalog.Get(slots[i].ProductIndex).BaseSellPrice;
                if (costs >= price)
                    continue;
                price = costs;
                found = i;
            }
            return found;
        }

        /// <summary>What the local player would hand over: "4 eggs", or null.</summary>
        internal static string LocalFood(int most)
        {
            var player = PlayerHeat.Local;
            var backpack = Ready && player != null ? HeatDirector.FindBackpack(player.NetworkObject) : null;
            if (backpack == null)
                return null;
            var slots = backpack.Snapshot();
            var i = FoodIn(slots);
            return i < 0 ? null : GameState.Instance.Catalog.Get(slots[i].ProductIndex).FormatAmount(Mathf.Min(most, slots[i].Quantity));
        }

        /// <summary>Host: takes food out of a player's backpack. Returns how much, and what.</summary>
        static int ServerTake(PlayerHeat player, int most, out int product)
        {
            product = -1;
            var backpack = HeatDirector.FindBackpack(player.NetworkObject);
            if (backpack == null || most <= 0)
                return 0;
            var slots = backpack.Snapshot();
            var i = FoodIn(slots);
            if (i < 0)
                return 0;
            product = slots[i].ProductIndex;
            var taken = Mathf.Min(most, slots[i].Quantity);
            slots[i].Quantity -= taken;
            if (slots[i].Quantity <= 0)
                slots[i] = ItemStack.Empty;
            backpack.ServerApply(slots);
            return taken;
        }

        public void RequestPutDown() => PutDownRpc();
        public void RequestNotice() => NoticeRpc();
        public void RequestFeed(OfficerNpc officer) => FeedRpc(officer.NetworkObjectId);

        PlayerHeat AtTheTable(ulong sender)
        {
            var player = HeatDirector.FindPlayer(sender);
            return player != null && !player.IsBusy && TableOut
                && InteractionRules.IsClientInRange(NetworkManager, sender, LiberationTable.Place) ? player : null;
        }

        [Rpc(SendTo.Server)]
        void PutDownRpc(RpcParams rpcParams = default)
        {
            var player = AtTheTable(rpcParams.Receive.SenderClientId);
            if (player == null || Fed)
                return;
            var taken = ServerTake(player, LiberationRules.Portions - m_Table.Count, out var product);
            for (var i = 0; i < taken; i++)
                m_Table.Add(product);
            if (taken > 0)
                PutDownDoneRpc(player.DisplayName, product, taken, m_Table.Count);
        }

        [Rpc(SendTo.Everyone)]
        void PutDownDoneRpc(Unity.Collections.FixedString64Bytes who, int product, int amount, int total)
        {
            GameAudio.Instance?.PlayAt(SoundId.PackTape, LiberationTable.Place + Vector3.up);
            var goods = GameState.Instance != null ? GameState.Instance.Catalog.Get(product) : null;
            if (goods != null)
                PhoneController.Toast(total >= LiberationRules.Portions ? "The table is full" : "On the table",
                    $"{who}: {goods.FormatAmount(amount)}. {total} of {LiberationRules.Portions} portions.", false);
            PhoneController.Refresh();
        }

        [Rpc(SendTo.Server)]
        void NoticeRpc(RpcParams rpcParams = default)
        {
            var player = AtTheTable(rpcParams.Receive.SenderClientId);
            if (player == null || m_Stage.Value != LiberationStage.None || !GoalsDone)
                return;
            m_Noon.Value = LiberationRules.NoonTomorrow(GameState.Instance.Now);
            m_Stage.Value = LiberationStage.Posted;
            NailedRpc(player.DisplayName);
        }

        [Rpc(SendTo.Everyone)]
        void NailedRpc(Unity.Collections.FixedString64Bytes who)
        {
            GameAudio.Instance?.PlayAt(SoundId.Knock, LiberationTable.Place + Vector3.up);
            PhoneController.Toast("PROTEIN LIBERATION DAY", $"{who} nailed up the notice. Tomorrow at noon, in Maple Square.", false);
            if (GameState.Instance != null)
                PhoneController.PushLocalText(k_Ron, "It's up. The whole street has read it. Twice. Tomorrow, noon, by the fountain. Eat something first.", GameState.Instance.Now);
            PhoneController.Refresh();
        }

        // ================================================================ the day (host)

        void Update()
        {
            if (!Ready || !IsServer || Time.time < m_NextTick)
                return;
            m_NextTick = Time.time + k_Tick;
            if (m_Stage.Value == LiberationStage.Posted)
            {
                if (GameState.Instance.Now >= m_Noon.Value && ServerCalm())
                    ServerBegin();
                return;
            }
            if (!OnTheDay)
                return;
            ServerWatchFlexing();
            ServerMoveCrowd();
            if (m_Stage.Value == LiberationStage.March && m_Left.Value == 0 && !m_DogLeft.Value)
                ServerOpenTheGate();
            else if (m_Stage.Value == LiberationStage.Square)
                ServerRunSquare();
        }

        /// <summary>Nobody is being searched or raided: that is finished first.</summary>
        static bool ServerCalm()
        {
            if (Raids.RaidDirector.IsActive)
                return false;
            var here = false;
            foreach (var player in PlayerHeat.All)
            {
                if (player == null || !player.IsSpawned)
                    continue;
                here = true;
                if (player.IsSearched)
                    return false;
            }
            return here;
        }

        void ServerBegin()
        {
            GameState.Instance.ServerStopClock(true);
            HeatDirector.Instance.ServerAmnesty();
            Sales.SalesDirector.Instance.ServerPumpUp();
            m_Stage.Value = LiberationStage.March;
            ServerGatherTown();
            ServerFormLine();
            BeganRpc();
        }

        [Rpc(SendTo.Everyone)]
        void BeganRpc()
        {
            GameAudio.PlayLocal(SoundId.TvJingle);
            PhoneController.Toast("PROTEIN LIBERATION DAY", "It's noon. Flex by the houses and people come out. Then walk them west, to the Ministry's gate.", false);
            if (GameState.Instance != null)
                PhoneController.PushLocalText(k_Ron, "Noon. I've stopped the town clock with a dumbbell, so take your time. "
                    + "They're all behind their curtains, waiting for somebody to go first. Go first.", GameState.Instance.Now);
            PhoneController.Refresh();
        }

        // Host: who was flexing the last time, and when their next flex counts.
        readonly Dictionary<ulong, (FlexPose pose, float next)> m_Flexing = new();

        void ServerWatchFlexing()
        {
            foreach (var player in PlayerHeat.All)
            {
                if (player == null || !player.IsSpawned || player.IsBusy || !player.TryGetComponent<PlayerIdentity>(out var identity))
                    continue;
                var id = player.OwnerClientId;
                m_Flexing.TryGetValue(id, out var was);
                var pose = identity.Pose;
                if (pose == was.pose)
                    continue;
                var counts = pose is FlexPose.DoubleBiceps or FlexPose.LatSpread or FlexPose.Archer && Time.time >= was.next;
                m_Flexing[id] = (pose, counts ? Time.time + LiberationRules.FlexRest : was.next);
                if (counts)
                    ServerFlexed(player);
            }
        }

        void ServerFlexed(PlayerHeat player)
        {
            FlexedRpc(player.transform.position);
            if (m_Stage.Value != LiberationStage.March)
                return;
            // At the officers when they're close, and otherwise at the houses.
            if (ServerPressLine(player.transform.position, LiberationRules.FlexPower(m_Crowd.Value, m_Town.Value)))
                return;
            var muscle = PlayerMuscle.Find(player.OwnerClientId);
            ServerCallPeople(player.transform.position, LiberationRules.Called(muscle != null ? muscle.Muscle : 0f, m_People.Count - m_Crowd.Value));
        }

        void ServerOpenTheGate()
        {
            m_Stage.Value = LiberationStage.Square;
            m_SquareSince = Time.time;
            m_PartySince = 0f;
            m_NextWalk = 0f;
            foreach (var person in m_People)
                person.Arrived = false; // that was behind the leader, not on the square
            OpenedRpc();
        }

        [Rpc(SendTo.Everyone)]
        void OpenedRpc()
        {
            GameAudio.PlayLocal(SoundId.CashIn);
            PhoneController.Toast("THE GATE IS YOURS", "There's nobody left to stop you. Onto the Minister's square!", false);
        }

        float m_SquareSince, m_PartySince, m_NextWave;

        void ServerRunSquare()
        {
            // The rest of the town heard it too.
            if (m_Crowd.Value < m_People.Count && Lead(out var lead))
                ServerCallPeople(lead, 1);
            if (m_PartySince <= 0f)
            {
                if (Time.time - m_SquareSince < 60f && !(m_Crowd.Value == m_People.Count && ServerArrived() >= .8f))
                    return;
                m_PartySince = Time.time;
            }
            if (Time.time >= m_NextWave)
            {
                m_NextWave = Time.time + 3.4f;
                FlexedRpc(Ministry.StatuePoint + Vector3.right * 9f);
            }
            if (Time.time - m_PartySince > 14f)
                ServerFinish(true);
        }

        /// <summary>Host: the clock runs again and everybody goes back to their day.</summary>
        void ServerFinish(bool marched)
        {
            m_Stage.Value = LiberationStage.None;
            m_Flexing.Clear();
            ServerSendHome();
            GameState.Instance.ServerStopClock(false);
            if (!marched)
                return;
            m_Marched.Value = true;
            FinishedRpc();
        }

        // Until the rest of the ending is built, he stays behind his curtains and the crew can march again.
        [Rpc(SendTo.Everyone)]
        void FinishedRpc()
        {
            BroadcastController.ShowSpecial("NOBODY IS OUTSIDE", "Citizens. I have looked through the gap in my curtains and there is nobody on my square. "
                + "Nobody is flexing. It is very loud, for nobody. I shall stay in here until nobody goes home.", "PLEASE STOP NOT BEING THERE!");
            if (GameState.Instance != null)
                PhoneController.PushLocalText(k_Ron, "The whole town, kid. On HIS grass. He won't come out today, but he counted. "
                    + "When you want to go again, nail up a new notice. The table's still set.", GameState.Instance.Now);
            PhoneController.Refresh();
        }

        /// <summary>Host: the day is cut short (only the development menu can do that). It starts again at the next noon.</summary>
        public void ServerOnDayEnding()
        {
            if (!IsServer || !OnTheDay)
                return;
            ServerFinish(false);
            m_Noon.Value = LiberationRules.NoonTomorrow(GameState.Instance.Now);
            m_Stage.Value = LiberationStage.Posted;
        }

        // ================================================================ saves and the development menu

        void ServerForget()
        {
            m_Stage.Value = LiberationStage.None;
            m_Marched.Value = false;
            m_Crowd.Value = m_Town.Value = m_Left.Value = 0;
            m_DogLeft.Value = false;
            m_Table.Clear();
            m_People.Clear();
            m_Officers.Clear();
            m_Flexing.Clear();
        }

        /// <summary>A game saved during the march starts it again from noon.</summary>
        public void ServerCapture(SaveData data)
        {
            var save = data.Liberation = new LiberationSave { Posted = m_Stage.Value != LiberationStage.None, Noon = m_Noon.Value, Marched = m_Marched.Value };
            foreach (var product in m_Table)
                save.Table.Add(product);
        }

        public void ServerLoad(SaveData data)
        {
            if (!IsServer || data == null)
                return;
            ServerForget();
            var save = data.Liberation ?? new LiberationSave();
            if (save.Table != null)
                foreach (var product in save.Table)
                    if (m_Table.Count < LiberationRules.Portions)
                        m_Table.Add(product);
            m_Marched.Value = save.Marched;
            m_Noon.Value = save.Noon;
            m_Stage.Value = save.Posted ? LiberationStage.Posted : LiberationStage.None;
        }

        /// <summary>Host: all the goals of the last chapter, straight away.</summary>
        public void ServerDebugGoals()
        {
            if (!IsServer)
                return;
            ProgressDirector.Instance.ServerDebugOpenMinistry();
            MinistryDirector.Instance.ServerDebugStory();
            Sales.SalesDirector.Instance.ServerDebugJackEverybody();
            var catalog = GameState.Instance.Catalog;
            for (var i = 0; m_Table.Count < LiberationRules.Portions && i < 400; i++)
                if (IsFood(i % catalog.Products.Count))
                    m_Table.Add(i % catalog.Products.Count);
        }

        /// <summary>Host: it's noon on the day.</summary>
        public void ServerDebugBegin()
        {
            if (!IsServer || OnTheDay)
                return;
            ServerDebugGoals();
            var now = GameState.Instance.Now;
            m_Noon.Value = System.Math.Max(now, System.Math.Floor(now) + .5); // in the afternoon, it's noon a bit later
            GameState.Instance.AdvanceTime(m_Noon.Value - now);
            m_Stage.Value = LiberationStage.Posted;
        }

        /// <summary>Host: the whole town comes out at once, to see what a full crowd costs.</summary>
        public void ServerDebugEverybody(PlayerHeat player)
        {
            if (IsServer && OnTheDay && player != null)
                ServerCallPeople(player.transform.position, m_People.Count);
        }

        /// <summary>Host: the next one in the line gives in.</summary>
        public void ServerDebugNextOfficer()
        {
            if (IsServer && Stage == LiberationStage.March)
                ServerPressLine(LiberationRules.Gate, LiberationRules.Resolve);
        }
    }
}
