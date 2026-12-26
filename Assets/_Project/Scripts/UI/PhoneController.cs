using System.Collections;
using System.Collections.Generic;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Player;
using ProteinUnderground.Progress;
using ProteinUnderground.Regime;
using ProteinUnderground.Sales;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ProteinUnderground.UI
{
    /// <summary>
    /// The burner phone. Texts (conversations grouped by person, like a real phone, with order cards inside the thread),
    /// Map (the town from above, your crew and the meeting spots of accepted orders), Contacts and Decrees. Plus the HUD
    /// bits: the pop-up for new texts, today's deals, the unread count and the waypoint marker. Display only: answers go to
    /// the host as requests.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public partial class PhoneController : MonoBehaviour
    {
        const string k_Hidden = "hidden";
        const float k_NotificationSeconds = 5f;
        const float k_MapHeight = 470f;
        static readonly Color k_LocalTextColor = new Color(0.95f, 0.75f, 0.25f);

        enum Tab { Home, Messages, Map, Contacts, Decrees, Rank, Crew, Shop, Web }

        [Tooltip("The area the map tab shows.")]
        [SerializeField] MapSettings m_MapSettings;
        [Tooltip("A tall marker in the world, moved to the waypoint (optional).")]
        [SerializeField] GameObject m_Beacon;

        VisualElement m_Hud, m_DealsBox, m_DealsList, m_Notification, m_Panel, m_WaypointMarker;
        Label m_NotificationTitle, m_NotificationText, m_PhoneClock, m_PhoneHint, m_WaypointLabel;
        // 0.1.20: a home screen of apps instead of tabs; an app has a back arrow in the top left.
        Button m_AppBack, m_CloseButton;
        VisualElement m_AppBar;
        Label m_AppTitle;
        ScrollView m_Scroll;

        InputAction m_ToggleAction, m_MapAction, m_CloseAction;
        Tab m_Tab = Tab.Home;
        string m_OpenThread;
        string m_PlanReturnThread;
        PlanStep m_PlanWaypointStep;
        bool m_Dirty = true;
        bool m_ScrollToEnd;
        float m_NotificationUntil;
        float m_NextRefresh;
        SalesDirector m_Director;

        // Live map markers (moved every frame while the map is open).
        VisualElement m_MapFrame, m_MeMarker, m_MapViewport;
        Label m_MapZoomLabel;
        // 0.1.21: zoom and pan, kept while the phone is open. Focus is the map point (0..1) in the middle of the view.
        static readonly float[] k_ZoomLevels = { 1f, 1.5f, 2f, 3f, 4f };
        int m_MapZoomLevel;
        Vector2 m_MapFocus = new Vector2(0.5f, 0.5f);
        bool m_MapDragging;
        Vector2 m_MapDragStart, m_MapDragFocus;
        float MapZoom => k_ZoomLevels[Mathf.Clamp(m_MapZoomLevel, 0, k_ZoomLevels.Length - 1)];
        readonly List<(VisualElement marker, PlayerHeat player)> m_FriendMarkers = new List<(VisualElement, PlayerHeat)>();
        readonly List<(VisualElement marker, int customer)> m_RunnerMarkers = new List<(VisualElement, int)>();

        static PhoneController s_Instance;

        void OnEnable()
        {
            s_Instance = this;
            var root = GetComponent<UIDocument>().rootVisualElement;
            m_Hud = root.Q("phoneHud");
            m_DealsBox = root.Q("dealsBox");
            m_DealsList = root.Q("dealsList");
            m_Notification = root.Q("notification");
            m_NotificationTitle = root.Q<Label>("notificationTitle");
            m_NotificationText = root.Q<Label>("notificationText");
            m_PhoneHint = root.Q<Label>("phoneHint");
            m_WaypointMarker = root.Q("waypointMarker");
            m_WaypointLabel = root.Q<Label>("waypointLabel");
            m_Panel = root.Q("phonePanel");
            m_PhoneClock = root.Q<Label>("phoneClock");
            m_AppBar = root.Q("appBar");
            m_AppBack = root.Q<Button>("appBack");
            m_AppTitle = root.Q<Label>("appTitle");
            m_CloseButton = root.Q<Button>("phoneCloseButton");
            m_Scroll = root.Q<ScrollView>("phoneScroll");

            BuildCamera(root);
            m_AppBack.clicked += GoBack;
            RegimeDirector.Changed += MarkDirty;
            RegimeDirector.RepealAnswered += OnRepealAnswered;
            RegimeDirector.PayOffAnswered += OnPayOffAnswered;
            SalesDirector.ListingAnswered += OnListingAnswered;
            Runners.RunnerDirector.Changed += MarkDirty;
            Powder.BlendDirector.Changed += MarkDirty;
            m_CloseButton.clicked += Close;
            SalesDirector.MessageReceived += OnMessageReceived;
            SalesDirector.DealResolved += OnDealResolved;

            m_ToggleAction = KeyBinds.Button("Phone", GameKey.Phone);
            m_ToggleAction.AddBinding("<Gamepad>/select");
            m_ToggleAction.performed += OnTogglePerformed;
            m_ToggleAction.Enable();
            m_MapAction = KeyBinds.Button("PhoneMap", GameKey.Map);
            m_MapAction.performed += OnMapPerformed;
            m_MapAction.Enable();
            m_CloseAction = new InputAction("ClosePhone", InputActionType.Button, "<Keyboard>/escape");
            m_CloseAction.AddBinding("<Gamepad>/buttonEast");
            m_CloseAction.performed += OnClosePerformed;
            m_CloseAction.Enable();
        }

        /// <summary>Takes the map's picture while the main menu is up, so that opening the map later costs nothing.</summary>
        IEnumerator Start()
        {
            yield return null; // the town builds itself in the first frame
            yield return null;
            if (m_MapSettings != null && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                PhoneMap.Get(m_MapSettings);
        }

        void OnDisable()
        {
            Close();
            DisposeCamera();
            m_AppBack.clicked -= GoBack;
            RegimeDirector.Changed -= MarkDirty;
            RegimeDirector.RepealAnswered -= OnRepealAnswered;
            RegimeDirector.PayOffAnswered -= OnPayOffAnswered;
            SalesDirector.ListingAnswered -= OnListingAnswered;
            Runners.RunnerDirector.Changed -= MarkDirty;
            Powder.BlendDirector.Changed -= MarkDirty;
            m_CloseButton.clicked -= Close;
            SalesDirector.MessageReceived -= OnMessageReceived;
            SalesDirector.DealResolved -= OnDealResolved;
            SetDirector(null);
            DisposeAction(ref m_ToggleAction, OnTogglePerformed);
            DisposeAction(ref m_MapAction, OnMapPerformed);
            DisposeAction(ref m_CloseAction, OnClosePerformed);
            if (s_Instance == this)
                s_Instance = null;
        }

        static void DisposeAction(ref InputAction action, System.Action<InputAction.CallbackContext> handler)
        {
            if (action == null)
                return;
            action.performed -= handler;
            KeyBinds.Forget(action);
            action.Disable();
            action.Dispose();
            action = null;
        }

        void SetDirector(SalesDirector director)
        {
            if (m_Director == director)
                return;
            if (m_Director != null)
                m_Director.Changed -= MarkDirty;
            m_Director = director;
            if (m_Director != null)
                m_Director.Changed += MarkDirty;
            m_Dirty = true;
        }

        void MarkDirty() => m_Dirty = true;

        // ---------------------------------------------------------------- local texts (Big Ron) and read state

        struct LocalText
        {
            public string Sender;
            public string Text;
            public double Time;
        }

        static readonly List<LocalText> s_LocalTexts = new List<LocalText>();
        static readonly Queue<LocalText> s_PendingNotifications = new Queue<LocalText>();
        static readonly Dictionary<string, double> s_LastRead = new Dictionary<string, double>();
        static readonly HashSet<int> s_Reminded = new HashSet<int>();

        /// <summary>A text that only this player gets (Big Ron's tips). It pops up like any other text.</summary>
        public static void PushLocalText(string sender, string text, double time)
        {
            var message = new LocalText { Sender = sender, Text = text, Time = time };
            s_LocalTexts.Add(message);
            s_PendingNotifications.Enqueue(message);
            Audio.GameAudio.PlayLocal(Audio.SoundId.TextPing);
        }

        /// <summary>Texts from a local sender (Big Ron) this player hasn't read yet.</summary>
        public static int UnreadFrom(string sender)
        {
            var read = s_LastRead.TryGetValue(LocalKey(sender), out var t) ? t : double.NegativeInfinity;
            var n = 0;
            foreach (var text in s_LocalTexts)
            {
                if (text.Sender == sender && text.Time > read)
                    n++;
            }
            return n;
        }

        /// <summary>Redraws the phone (Ron's Plan changed).</summary>
        public static void Refresh()
        {
            if (s_Instance != null)
                s_Instance.m_Dirty = true;
        }

        /// <summary>Shows a pop-up on the HUD (used by the offer panel for answers).</summary>
        public static void Toast(string title, string text, bool bad)
        {
            if (s_Instance != null)
                s_Instance.ShowNotification(title, text, bad);
        }

        static string CustomerKey(int index) => "c" + index;
        static string LocalKey(string sender) => "l" + sender;

        // ---------------------------------------------------------------- update

        void Update()
        {
            var state = GameState.Instance;
            var director = SalesDirector.Instance;
            var inGame = FirstPersonController.Local != null && state != null && state.IsSpawned && director != null && director.IsSpawned;
            SetDirector(inGame ? director : null);
            SetVisible(m_Hud, inGame);
            if (!inGame)
            {
                if (PanelState.IsOpenBy(this))
                    Close();
                ClearCamera();
                s_LocalTexts.Clear();
                s_PendingNotifications.Clear();
                s_LastRead.Clear();
                s_Reminded.Clear();
                s_AskDrafts.Clear();
                Waypoint.Clear();
                m_PlanWaypointStep = PlanStep.None;
                UpdateBeacon();
                return;
            }

            if (s_PendingNotifications.Count > 0 && Time.unscaledTime >= m_NotificationUntil - k_NotificationSeconds + 2.5f)
            {
                var local = s_PendingNotifications.Dequeue();
                var unread = UnreadIn(LocalKey(local.Sender), director);
                ShowNotification(NotificationTitle(local.Sender, unread), local.Text, false);
                m_NotificationUntil = Time.unscaledTime + k_NotificationSeconds + 3f; // tips are longer than orders
                m_Dirty = true;
            }
            SetVisible(m_Notification, Time.unscaledTime < m_NotificationUntil);
            if (Time.unscaledTime >= m_NextRefresh)
            {
                m_NextRefresh = Time.unscaledTime + 1f;
                RefreshDeals(director, state);
                RemindUnanswered(director, state);
                RefreshHint(director, state);
            }
            UpdateWaypoint(director);
            UpdateCamera(director);
            if (PanelState.IsOpenBy(this))
            {
                m_PhoneClock.text = SalesText.Clock(state.Now);
                if (m_Tab == Tab.Home && m_Scroll.Q<Label>("homeClock") is Label homeClock)
                {
                    homeClock.text = m_PhoneClock.text;
                    int period = World.Weather.Period(state.Now);
                    if (period != m_ForecastPeriod && m_Forecast != null)
                        m_Forecast.text = World.Weather.Outlook(m_ForecastPeriod = period);
                }
                if (m_Dirty && !Typing)
                    RebuildPanel(director, state);
                if (m_Tab == Tab.Map)
                    UpdateLiveMarkers();
            }
        }

        // ---------------------------------------------------------------- open / close

        /// <summary>Writing in a text field (the brand name, 0.1.23): the phone's keys wait, and the page isn't redrawn under you.</summary>
        bool Typing
        {
            get
            {
                var focused = m_Panel?.focusController?.focusedElement as VisualElement;
                return focused != null && focused.panel != null && m_Panel.Contains(focused)
                       && (focused is TextField || focused.GetFirstAncestorOfType<TextField>() != null);
            }
        }

        void OnTogglePerformed(InputAction.CallbackContext context)
        {
            if (PanelState.IsOpenBy(this) && Typing)
                return;
            if (PanelState.IsOpenBy(this))
            {
                Close();
                return;
            }
            // The phone wakes on its home screen.
            TryOpenOn(Tab.Home);
        }

        /// <summary>M (0.1.22): straight to the map. From another app it switches to the map; on the map it puts the phone away.</summary>
        void OnMapPerformed(InputAction.CallbackContext context)
        {
            if (PanelState.IsOpenBy(this) && Typing)
                return;
            if (!PanelState.IsOpenBy(this))
                TryOpenOn(Tab.Map);
            else if (m_Tab == Tab.Map)
                Close();
            else
                ShowMap();
        }

        void TryOpenOn(Tab tab)
        {
            CloseCamera();
            if (m_Director == null || PanelState.IsOpen || !PanelState.TryOpen(this))
                return;
            m_CloseButton.text = $"PUT AWAY ({KeyBinds.Label(GameKey.Phone)} / Esc)";
            SetVisible(m_Panel, true);
            m_Tab = tab;
            m_OpenThread = null;
            m_PlanReturnThread = null;
            m_Dirty = true;
        }

        /// <summary>The back arrow (and Esc): out of a conversation, then out of the app to the home screen.</summary>
        void GoBack()
        {
            if (m_PlanReturnThread != null)
            {
                OpenThread(m_PlanReturnThread);
                m_PlanReturnThread = null;
            }
            else if (m_Tab == Tab.Messages && m_OpenThread != null)
                m_OpenThread = null;
            else
                m_Tab = Tab.Home;
            m_Dirty = true;
        }

        void OnClosePerformed(InputAction.CallbackContext context)
        {
            if (!PanelState.IsOpenBy(this))
                return;
            if (Typing)
            {
                (m_Panel.focusController.focusedElement as VisualElement)?.Blur();
                return;
            }
            // Back out of a conversation, then the app, like a phone's back button; close from the home screen.
            if (m_Tab != Tab.Home)
            {
                GoBack();
                return;
            }
            Close();
        }

        void Close()
        {
            SetVisible(m_Panel, false);
            PanelState.Close(this);
        }

        void ShowMessages()
        {
            m_OpenThread = null;
            m_Tab = Tab.Messages;
            m_Dirty = true;
        }

        void ShowMap()
        {
            m_Tab = Tab.Map;
            m_Dirty = true;
        }

        void ShowContacts()
        {
            m_Tab = Tab.Contacts;
            m_Dirty = true;
        }

        void ShowDecrees()
        {
            m_Tab = Tab.Decrees;
            m_Dirty = true;
        }

        void ShowRank()
        {
            m_Tab = Tab.Rank;
            m_Dirty = true;
        }

        void ShowShop()
        {
            m_Tab = Tab.Shop;
            m_Dirty = true;
        }

        void ShowWeb()
        {
            m_Tab = Tab.Web;
            m_Dirty = true;
        }

        void OnListingAnswered(int productIndex, bool listed)
        {
            var product = GameState.Instance != null ? GameState.Instance.Catalog.Get(productIndex) : null;
            if (product == null)
                return;
            Toast("Flexlist", listed
                ? $"{product.SaleName} is up."
                : $"{product.SaleName} taken down.", false);
            m_Dirty = true;
        }

        void ShowCrew()
        {
            m_Tab = Tab.Crew;
            m_Dirty = true;
        }

        void OpenThread(string key)
        {
            m_Tab = Tab.Messages;
            m_OpenThread = key;
            m_ScrollToEnd = true;
            m_Dirty = true;
        }

        // ---------------------------------------------------------------- notifications

        static string NotificationTitle(string sender, int unread) =>
            unread > 1 ? $"NEW TEXT · {sender} ({unread} unread)" : $"NEW TEXT · {sender}";

        void OnMessageReceived(PhoneMessage message)
        {
            var director = SalesDirector.Instance;
            var state = GameState.Instance;
            if (director == null || state == null)
                return;
            var customer = director.Roster.Get(message.CustomerIndex);
            var name = customer != null ? customer.DisplayName : "Unknown";
            var bad = message.Kind == MessageKind.Missed || message.Kind == MessageKind.Spooked || message.Kind == MessageKind.Ignored
                || message.Kind == MessageKind.CounterWalkedAway || message.Kind == MessageKind.DustTooWeak || message.Kind == MessageKind.DustCraving;
            ShowNotification(NotificationTitle(name, UnreadIn(CustomerKey(message.CustomerIndex), director)),
                SalesText.MessageLine(message, director.Roster, director, state.Catalog), bad);
            m_Dirty = true;
        }

        void OnDealResolved(DealResult result, int payment, int tip)
        {
            if (result == DealResult.Ok)
                ShowNotification("DEAL DONE", tip > 0 ? $"+${payment} dirty cash (+${tip} tip)" : $"+${payment} dirty cash", false);
            else
                ShowNotification("NO DEAL", SalesText.DealResultLine(result), true);
        }

        void ShowNotification(string title, string text, bool bad)
        {
            m_NotificationTitle.text = title;
            m_NotificationText.text = text;
            m_Notification.EnableInClassList("notification--bad", bad);
            m_NotificationUntil = Time.unscaledTime + k_NotificationSeconds;
        }

        void RemindUnanswered(SalesDirector director, GameState state)
        {
            for (var i = 0; i < director.OrderCount; i++)
            {
                var order = director.GetOrderAt(i);
                if (s_Reminded.Contains(order.Id) || !SalesRules.NeedsReminder(order, state.Now, director.Settings))
                    continue;
                s_Reminded.Add(order.Id);
                var customer = director.Roster.Get(order.CustomerIndex);
                ShowNotification($"STILL WAITING · {customer?.DisplayName}",
                    $"{customer?.DisplayName} wants an answer about {SalesText.Amount(order, state.Catalog)}.", true);
                Audio.GameAudio.PlayLocal(Audio.SoundId.TextPing);
            }
        }

        void RefreshHint(SalesDirector director, GameState state)
        {
            if (m_PhoneHint == null)
                return;
            var threads = BuildThreads(director, out _, out _);
            var unread = PhoneThreads.TotalUnread(threads);
            var pending = 0;
            for (var i = 0; i < director.OrderCount; i++)
            {
                if (director.GetOrderAt(i).State == OrderState.Pending)
                    pending++;
            }
            var text = unread > 0 ? $"{unread} unread" : string.Empty;
            if (pending > 0)
                text += (text.Length > 0 ? "  ·  " : string.Empty) + (pending == 1 ? "1 order to answer" : $"{pending} orders to answer");
            m_PhoneHint.text = text;
            m_PhoneHint.EnableInClassList("phone-hint--alert", pending > 0);
        }

        // ---------------------------------------------------------------- HUD deals list

        void RefreshDeals(SalesDirector director, GameState state)
        {
            m_DealsList.Clear();
            var now = state.Now;
            var any = false;
            for (var i = 0; i < director.OrderCount; i++)
            {
                var order = director.GetOrderAt(i);
                if (order.State != OrderState.Accepted || Runners.RunnerDirector.IsDealerOrder(order.Id))
                    continue;
                var customer = director.Roster.Get(order.CustomerIndex);
                var row = new Label($"{customer?.DisplayName} · {SalesText.Amount(order, state.Catalog)} · {director.SpotName(order)} · {SalesText.Window(order)}")
                {
                    pickingMode = PickingMode.Ignore,
                };
                row.AddToClassList("deal-row");
                row.EnableInClassList("deal-row--now", now >= order.WindowStart);
                m_DealsList.Add(row);
                any = true;
            }
            SetVisible(m_DealsBox, any);
        }

        // ---------------------------------------------------------------- waypoint

        void SetWaypoint(SalesDirector director, Order order)
        {
            if (Waypoint.Active && Waypoint.OrderId == order.Id)
            {
                Waypoint.Clear();
            }
            else
            {
                var customer = director.Roster.Get(order.CustomerIndex);
                Waypoint.Set(director.SpotPosition(order), $"{customer?.DisplayName} · {director.SpotName(order)}", order.Id);
            }
            m_Dirty = true;
        }

        void ShowOrderOnMap(SalesDirector director, Order order)
        {
            if (!Waypoint.Active || Waypoint.OrderId != order.Id)
                SetWaypoint(director, order);
            ShowMapAt(director.SpotPosition(order));
        }

        void ShowMapAt(Vector3 position)
        {
            if (m_MapSettings != null)
                FocusMap(PhoneMap.ToMap(position, m_MapSettings), 2);
            m_Scroll.scrollOffset = Vector2.zero;
            ShowMap();
        }

        void UpdateWaypoint(SalesDirector director)
        {
            if (m_PlanWaypointStep != PlanStep.None && ProgressDirector.Instance is ProgressDirector progress
                && progress.IsSpawned && GuideRules.IsDone(progress.Plan, m_PlanWaypointStep))
            {
                if (Waypoint.Active && Waypoint.OrderId == 0)
                    Waypoint.Clear();
                m_PlanWaypointStep = PlanStep.None;
                m_Dirty = true;
            }

            if (m_PlanWaypointStep == PlanStep.Pack && Waypoint.Active && Waypoint.OrderId == 0 &&
                (Waypoint.Label == "BENCH DELIVERY" || Waypoint.Label == "WORKBENCH"))
            {
                var packLabel = PlanPlace(PlanStep.Pack);
                if (packLabel != null && TryFindPlanPlace(packLabel,out var destination) &&
                    (Waypoint.Label != packLabel || (Waypoint.Position-destination).sqrMagnitude > .01f))
                {
                    Waypoint.Set(destination,packLabel,0);
                    m_Dirty = true;
                }
            }

            // The waypoint goes away with its order.
            if (Waypoint.Active && Waypoint.OrderId > 0
                && (!director.TryGetOrder(Waypoint.OrderId, out var order) || order.State != OrderState.Accepted))
            {
                Waypoint.Clear();
                m_Dirty = true;
            }
            UpdateBeacon();

            var camera = Camera.main;
            var panel = m_WaypointMarker?.panel;
            if (!Waypoint.Active || camera == null || panel == null || FirstPersonController.Local == null)
            {
                SetVisible(m_WaypointMarker, false);
                return;
            }
            var target = Waypoint.Position + Vector3.up * 2.2f;
            var screen = camera.WorldToScreenPoint(target);
            var behind = screen.z < 0f;
            if (behind)
                screen = new Vector3(Screen.width - screen.x, Screen.height - screen.y, 0f); // mirror so it points the right way
            const float margin = 40f;
            var clamped = behind || screen.x < margin || screen.x > Screen.width - margin || screen.y < margin || screen.y > Screen.height - margin;
            if (clamped)
            {
                var centre = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
                var dir = new Vector2(screen.x, screen.y) - centre;
                if (behind && dir.y > 0f)
                    dir.y = -dir.y; // behind you: show it at the bottom edge
                if (dir.sqrMagnitude < 1f)
                    dir = Vector2.down;
                var scale = Mathf.Min((centre.x - margin) / Mathf.Max(1f, Mathf.Abs(dir.x)), (centre.y - margin) / Mathf.Max(1f, Mathf.Abs(dir.y)));
                var edge = centre + dir * scale;
                screen = new Vector3(edge.x, edge.y, 0f);
            }
            var local = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screen.x, Screen.height - screen.y));
            // Keep the whole label on screen: the label is centred on the marker, so stay half its width from the edges.
            var half = Mathf.Max(80f, m_WaypointLabel.resolvedStyle.width * 0.5f) + 8f;
            var panelWidth = panel.visualTree.layout.width;
            if (panelWidth > half * 2f)
                local.x = Mathf.Clamp(local.x, half, panelWidth - half);
            m_WaypointMarker.style.left = local.x;
            m_WaypointMarker.style.top = local.y;
            var distance = Vector3.Distance(FirstPersonController.Local.transform.position, Waypoint.Position);
            m_WaypointLabel.text = $"{Waypoint.Label} · {distance:0} m";
            SetVisible(m_WaypointMarker, true);
        }

        void UpdateBeacon()
        {
            if (m_Beacon == null)
                return;
            if (m_Beacon.activeSelf != Waypoint.Active)
                m_Beacon.SetActive(Waypoint.Active);
            if (Waypoint.Active)
                m_Beacon.transform.position = Waypoint.Position;
        }

        // ---------------------------------------------------------------- phone content

        void RebuildPanel(SalesDirector director, GameState state)
        {
            m_Dirty = false;
            var focused = m_Panel.focusController?.focusedElement as Button;
            var focusedText = focused?.text;
            var focusedName = focused?.name;
            SetVisible(m_AppBar, m_Tab != Tab.Home);
            m_AppTitle.text = AppName(m_Tab);
            m_Scroll.EnableInClassList("phone-scroll--home", m_Tab == Tab.Home);
            m_Scroll.EnableInClassList("phone-scroll--web", m_Tab == Tab.Web);
            var scroll = m_Scroll.scrollOffset;
            m_Scroll.Clear();
            m_MapFrame = null;
            m_MapViewport = null;
            m_MapZoomLabel = null;
            m_MeMarker = null;
            m_FriendMarkers.Clear();
            m_RunnerMarkers.Clear();
            switch (m_Tab)
            {
                case Tab.Home:
                    BuildHome(director, state);
                    break;
                case Tab.Messages:
                    if (m_OpenThread != null)
                        BuildThread(director, state, m_OpenThread);
                    else
                        BuildThreadList(director, state);
                    break;
                case Tab.Map:
                    BuildMap(director, state);
                    break;
                case Tab.Contacts:
                    BuildContacts(director);
                    break;
                case Tab.Rank:
                    BuildRank(state);
                    break;
                case Tab.Crew:
                    BuildCrew(director, state);
                    break;
                case Tab.Shop:
                    BuildShop(state);
                    break;
                case Tab.Web:
                    BuildWeb(director, state);
                    break;
                default:
                    BuildDecrees(state);
                    break;
            }
            if (m_ScrollToEnd)
            {
                m_ScrollToEnd = false;
                m_Scroll.schedule.Execute(() => m_Scroll.scrollOffset = new Vector2(0f, float.MaxValue)).StartingIn(30);
            }
            else
            {
                m_Scroll.scrollOffset = scroll;
            }
            RestoreFocus(focusedText, focusedName);
        }

        /// <summary>
        /// Gamepads need something focused to move from. Rebuilding drops the focused button, so focus the button with the
        /// same text again (the same row or card), or else the first button on the screen.
        /// </summary>
        void RestoreFocus(string focusedText, string focusedName)
        {
            m_Scroll.schedule.Execute(() =>
            {
                if (!PanelState.IsOpenBy(this))
                    return;
                var current = m_Panel.focusController?.focusedElement as VisualElement;
                if (current != null && current.panel != null && m_Panel.Contains(current))
                    return;
                Button first = null, same = null;
                m_Scroll.Query<Button>().ForEach(b =>
                {
                    if (!b.enabledInHierarchy)
                        return;
                    first ??= b;
                    if (same == null && focusedText != null && b.text == focusedText
                        && (string.IsNullOrEmpty(focusedName) || b.name == focusedName)) // every price has the same steps
                        same = b;
                });
                (same ?? first ?? m_AppBack)?.Focus();
            }).StartingIn(20);
        }


        // ---------------------------------------------------------------- texts: grouping

        List<PhoneThread> BuildThreads(SalesDirector director, out List<string> keys, out List<double> times)
        {
            keys = new List<string>();
            times = new List<double>();
            for (var i = 0; i < director.MessageCount; i++)
            {
                var message = director.GetMessageAt(i);
                keys.Add(CustomerKey(message.CustomerIndex));
                times.Add(message.Time);
            }
            foreach (var local in s_LocalTexts)
            {
                keys.Add(LocalKey(local.Sender));
                times.Add(local.Time);
            }
            return PhoneThreads.Group(keys, times, s_LastRead);
        }

        int UnreadIn(string key, SalesDirector director)
        {
            foreach (var thread in BuildThreads(director, out _, out _))
            {
                if (thread.Key == key)
                    return thread.Unread;
            }
            return 0;
        }

        (string name, Color color) Sender(string key, SalesDirector director)
        {
            if (key.StartsWith("l"))
                return (key.Substring(1), k_LocalTextColor);
            var customer = int.TryParse(key.Substring(1), out var index) ? director.Roster.Get(index) : null;
            return customer != null ? (customer.DisplayName, customer.Color) : ("Unknown", Color.gray);
        }

        string TextOf(int item, SalesDirector director, GameState state) =>
            item < director.MessageCount
                ? SalesText.MessageLine(director.GetMessageAt(item), director.Roster, director, state.Catalog)
                : s_LocalTexts[item - director.MessageCount].Text;

        static string Stamp(double time, double now) =>
            GameClock.DayNumber(time) == GameClock.DayNumber(now) ? SalesText.Clock(time) : $"Day {GameClock.DayNumber(time)}";

        void BuildThreadList(SalesDirector director, GameState state)
        {
            var threads = BuildThreads(director, out _, out var times);
            var hints = BigRonHints.Instance;
            if (hints != null && hints.HasPlan)
            {
                var ron = LocalKey(hints.Sender);
                if (!threads.Exists(t => t.Key == ron))
                    threads.Add(new PhoneThread { Key = ron });
            }
            if (threads.Count == 0)
            {
                AddEmpty("No texts yet. Your customers are still waking up.");
                return;
            }
            foreach (var thread in threads)
            {
                var (name, color) = Sender(thread.Key, director);
                var key = thread.Key;
                var row = new Button(() => OpenThread(key));
                row.AddToClassList("thread-row");
                row.EnableInClassList("thread-row--unread", thread.Unread > 0);
                var avatar = new Label(name.Length > 0 ? name.Substring(0, 1).ToUpperInvariant() : "?");
                avatar.AddToClassList("thread-avatar");
                avatar.style.backgroundColor = color;
                row.Add(avatar);
                var body = new VisualElement();
                body.AddToClassList("thread-body");
                var top = new VisualElement();
                top.AddToClassList("thread-top");
                var nameLabel = new Label(name);
                nameLabel.AddToClassList("thread-name");
                nameLabel.style.color = Color.Lerp(color, Color.white, 0.35f);
                top.Add(nameLabel);
                if (thread.LastItem >= 0)
                {
                    var time = new Label(Stamp(thread.LastTime, state.Now));
                    time.AddToClassList("thread-time");
                    top.Add(time);
                }
                body.Add(top);
                var preview = new Label(thread.LastItem < 0 ? "Ron's Plan"
                    : PhoneThreads.Preview(TextOf(thread.LastItem, director, state)) + PendingNote(thread, director));
                preview.AddToClassList("thread-preview");
                body.Add(preview);
                row.Add(body);
                if (thread.Unread > 0)
                {
                    var badge = new Label(thread.Unread.ToString());
                    badge.AddToClassList("unread-badge");
                    row.Add(badge);
                }
                m_Scroll.Add(row);
            }
        }

        string PendingNote(PhoneThread thread, SalesDirector director)
        {
            if (!thread.Key.StartsWith("c") || !int.TryParse(thread.Key.Substring(1), out var index))
                return string.Empty;
            for (var i = 0; i < director.OrderCount; i++)
            {
                var order = director.GetOrderAt(i);
                if (order.CustomerIndex == index && order.State == OrderState.Pending)
                    return "  · needs an answer";
            }
            return string.Empty;
        }

        void BuildThread(SalesDirector director, GameState state, string key)
        {
            var threads = BuildThreads(director, out _, out var times);
            var thread = threads.Find(t => t.Key == key);
            var (name, color) = Sender(key, director);

            var header = new VisualElement();
            header.AddToClassList("thread-header");
            var title = new Label(name);
            title.AddToClassList("thread-title");
            title.style.color = Color.Lerp(color, Color.white, 0.35f);
            header.Add(title);
            m_Scroll.Add(header);

            var hints = BigRonHints.Instance;
            var isRon = hints != null && key == LocalKey(hints.Sender);
            if (thread != null)
                AddThreadMessages(thread, director, state, times);
            else if (!isRon || !hints.HasPlan)
                AddEmpty("Nothing here yet.");

            // Big Ron's chat ends with Ron's Plan, even if his welcome texts haven't arrived.
            if (isRon)
            {
                var plan = hints.BuildPlanCard(step => PlanAction(step, director, state, key));
                if (plan != null)
                    m_Scroll.Add(plan);
            }
        }

        void AddThreadMessages(PhoneThread thread, SalesDirector director, GameState state, List<double> times)
        {
            foreach (var item in thread.Items)
            {
                var bubble = new VisualElement();
                bubble.AddToClassList("bubble");
                var text = new Label(TextOf(item, director, state));
                text.AddToClassList("bubble-text");
                bubble.Add(text);
                if (item < director.MessageCount)
                {
                    var message = director.GetMessageAt(item);
                    if (message.Kind == MessageKind.OrderRequest && director.TryGetOrder(message.OrderId, out var order))
                        AddOrderCard(bubble, director, order);
                    else if (message.Kind == MessageKind.Spooked && director.TryGetOrder(message.OrderId, out var spooked) && spooked.State == OrderState.Accepted)
                        AddOrderCard(bubble, director, spooked);
                    else if (message.Kind == MessageKind.DealerOffer)
                        AddDealerOffer(bubble, message.CustomerIndex);
                    else if (message.Kind == MessageKind.RunnerOffer)
                        AddRunnerOfferCard(bubble, message.CustomerIndex);
                }
                var time = new Label($"Day {GameClock.DayNumber(times[item])}, {SalesText.Clock(times[item])}");
                time.AddToClassList("bubble-time");
                bubble.Add(time);
                m_Scroll.Add(bubble);
            }
            // Reading the thread clears its badge.
            s_LastRead[thread.Key] = thread.LastTime;
        }

        (string label, System.Action open) PlanAction(PlanStep step, SalesDirector director, GameState state, string ronThread)
        {
            var (label, open) = step switch
            {
                PlanStep.Pack when NeedsBench => ("Claim Ron's free workbench", (System.Action)(() =>
                {
                    Close();
                    ProgressUIController.OpenBoard();
                })),
                PlanStep.ListGoods => ("Open Flexlist", (System.Action)ShowWeb),
                PlanStep.Sell => FirstSaleAction(director, state),
                _ when PlanPlace(step) != null => PlanMapAction(step, PlanPlace(step)),
                _ => ("Open Texts", (System.Action)ShowMessages),
            };
            return (label, () =>
            {
                m_PlanReturnThread = ronThread;
                m_Scroll.scrollOffset = Vector2.zero;
                open();
            });
        }

        (string label, System.Action open) PlanMapAction(PlanStep step, string label) =>
            ($"Show on map · {label}", () =>
            {
                if (TryFindPlanPlace(label, out var position))
                    ShowPlanWaypoint(step, position, label);
                else
                    ShowMap();
            });

        /// <summary>Where a step of Ron's Plan happens, by its map pin (or the workbench itself).</summary>
        static bool TryFindPlanPlace(string label, out Vector3 position)
        {
            var shelf = Bench.BenchShelf.Instance;
            if (label == "BENCH DELIVERY" && Base.FurnitureDirector.Instance)
            {
                position = Base.FurnitureDirector.Instance.DeliveryPosition(1);
                return true;
            }
            if (label == "WORKBENCH" && shelf != null)
            {
                position = shelf.transform.position;
                return true;
            }
            foreach (var pin in MapPin.All)
            {
                if (pin.Label == label)
                {
                    position = pin.transform.position;
                    return true;
                }
            }
            position = default;
            return false;
        }

        /// <summary>The place of a step of Ron's Plan that happens somewhere on the map; null for the phone's own steps.</summary>
        static bool NeedsBench => !Base.FurnitureDirector.Owned(Base.HideoutRules.BenchUpgrade);

        static string PlanPlace(PlanStep step) => step switch
        {
            PlanStep.MeetRon => "BIG RON",
            PlanStep.BuyGoods => "EDDA'S FARM",
            PlanStep.GetPackaging => "CO-OP",
            PlanStep.Pack when NeedsBench => null,
            PlanStep.Pack when Base.FurnitureDirector.Instance && !Base.FurnitureDirector.Instance.IsPlaced(1) => "BENCH DELIVERY",
            PlanStep.Pack => Bench.BenchShelf.Instance != null ? "WORKBENCH" : "LOCK-UP",
            PlanStep.PayRon => "LOCK-UP",
            _ => null,
        };

        /// <summary>
        /// The Kevin Job (0.1.31): Ron points the way to the next step himself. Sets the waypoint without opening the phone, unless
        /// the player is already following an order.
        /// </summary>
        public static void GuideTo(PlanStep step)
        {
            var label = PlanPlace(step);
            if (s_Instance == null || label == null || (Waypoint.Active && Waypoint.OrderId > 0) || !TryFindPlanPlace(label, out var position))
                return;
            s_Instance.m_PlanWaypointStep = step;
            Waypoint.Set(position, label, 0);
        }

        void ShowPlanWaypoint(PlanStep step, Vector3 position, string label)
        {
            m_PlanWaypointStep = step;
            Waypoint.Set(position, label, 0);
            ShowMapAt(position);
        }

        (string label, System.Action open) FirstSaleAction(SalesDirector director, GameState state)
        {
            var order = FirstSaleOrder(director, state.Now);
            if (order.Id > 0)
            {
                var customer = director.Roster.Get(order.CustomerIndex)?.DisplayName ?? "Customer";
                if (order.State == OrderState.Accepted)
                    return ($"Show meetup on map · {customer} · {SalesText.Window(order)}", () => ShowOrderOnMap(director, order));
                return ($"Open order from {customer} · {SalesText.Amount(order, state.Catalog)}",
                    () => OpenThread(CustomerKey(order.CustomerIndex)));
            }
            if (!director.SellableProducts().Exists(director.IsListed))
                return ("Open Flexlist", ShowWeb);
            return ("Open Texts", ShowMessages);
        }

        static Order FirstSaleOrder(SalesDirector director, double now)
        {
            var best = default(Order);
            var bestPriority = -1;
            var stock = InventoryContainer.LocalBackpack?.Snapshot();
            var runners = Runners.RunnerDirector.Instance;
            for (var i = 0; i < director.OrderCount; i++)
            {
                var order = director.GetOrderAt(i);
                if (!order.IsOpen || SalesRules.Expire(ref order, now, director.Settings)
                    || (runners != null && runners.RunnerOnOrder(order.Id) >= 0))
                    continue;

                // First prefer orders the player can fill, then ones already accepted.
                var canFill = stock != null && SalesRules.CountFresh(stock, order.ProductIndex, now) >= order.Quantity
                    && PeptideRules.HasVials(order, stock, director.PeptideIndex, now);
                var priority = (canFill ? 2 : 0) + (order.State == OrderState.Accepted ? 1 : 0);
                if (priority > bestPriority || (priority == bestPriority && order.WindowEnd < best.WindowEnd))
                {
                    best = order;
                    bestPriority = priority;
                }
            }
            return best;
        }

        void AddOrderCard(VisualElement bubble, SalesDirector director, Order order)
        {
            var card = new VisualElement();
            card.AddToClassList("order-card");
            var status = new Label();
            status.AddToClassList("order-status");
            card.Add(status);
            if (order.Dust > 0 && order.IsOpen)
            {
                var pink = new Label($"Wants Pump Dust in it: {DustRules.DoseName(order.Dust)}{(order.Dust == DustRules.Pinch ? " or more" : string.Empty)}");
                pink.style.color = new Color(1f, 0.5f, 0.8f);
                pink.style.whiteSpace = WhiteSpace.Normal;
                card.Add(pink);
            }
            if (order.HasPeptides && order.IsOpen)
            {
                var catalog = GameState.Instance != null ? GameState.Instance.Catalog : null;
                var have = InventoryContainer.LocalBackpack != null && catalog != null
                    ? SalesRules.CountFresh(InventoryContainer.LocalBackpack.Snapshot(), director.PeptideIndex, GameState.Instance.Now) : 0;
                var vials = new Label($"+ {PeptideRules.Amount(director.Peptides, order.Peptides)}: ${order.PeptidePrice} on top. Bring both."
                    + (have < order.Peptides ? $" (you carry {have})" : string.Empty));
                vials.style.color = new Color(0.45f, 0.85f, 1f);
                vials.style.whiteSpace = WhiteSpace.Normal;
                card.Add(vials);
            }
            switch (order.State)
            {
                case OrderState.Pending:
                    status.text = order.IsSpecial
                        ? $"SPECIAL ORDER · ${order.Price} + ${order.Bonus} if on time · answer by {SalesText.Clock(order.CreatedAt + SalesRules.Hours(director.Settings.SpecialResponseHours))}"
                        : order.Countered ? $"Offer: ${order.Price}. No more haggling." : $"Offer: ${order.Price}";
                    var buttons = new VisualElement();
                    buttons.AddToClassList("order-buttons");
                    buttons.Add(OrderButton("ACCEPT", "order-button--accept", () => director.RequestResponse(order.Id, OrderResponse.Accept), true));
                    buttons.Add(OrderButton("DECLINE", "order-button--decline", () => director.RequestResponse(order.Id, OrderResponse.Decline), true));
                    card.Add(buttons);
                    if (!order.IsSpecial && !order.Countered)
                        AddAskRow(card, director, order);
                    break;
                case OrderState.Accepted:
                    var destination = director.SpotName(order);
                    var incentive = order.IsDelivery
                        ? $" + ${SalesRules.DeliveryTip(order, destination)} on time · Ring bell"
                        : order.IsSpecial ? $" + ${order.Bonus} if on time" : string.Empty;
                    status.text = $"ON · ${order.TotalPrice}{incentive} · {destination} · {SalesText.Window(order)}";
                    var row = new VisualElement();
                    row.AddToClassList("order-buttons");
                    var active = Waypoint.Active && Waypoint.OrderId == order.Id;
                    row.Add(OrderButton(active ? "WAYPOINT SET" : "SHOW ON MAP", "order-button--map",
                        () => ShowOrderOnMap(director, order), true));
                    AddRunnerButton(row, order);
                    card.Add(row);
                    break;
                case OrderState.Completed:
                    status.text = "DONE";
                    status.AddToClassList("order-status--done");
                    break;
                case OrderState.Declined:
                    status.text = "Declined";
                    status.AddToClassList("order-status--bad");
                    break;
                case OrderState.Ignored:
                    status.text = "No answer in time";
                    status.AddToClassList("order-status--bad");
                    break;
                case OrderState.Missed:
                    status.text = "Missed";
                    status.AddToClassList("order-status--bad");
                    break;
            }
            bubble.Add(card);
        }

        // What this player is about to ask per order, so a redraw doesn't lose it.
        static readonly Dictionary<int, int> s_AskDrafts = new Dictionary<int, int>();

        /// <summary>Name your own price for an order (0.1.26): type it or step it, see how they might take it, and ask.</summary>
        static void AddAskRow(VisualElement card, SalesDirector director, Order order)
        {
            var asked = s_AskDrafts.TryGetValue(order.Id, out var draft) ? draft : order.Price;
            var hint = new Label();
            hint.AddToClassList("order-status");
            var ask = OrderButton(string.Empty, null, () => director.RequestCounter(order.Id, asked), true);
            void Show(int price)
            {
                asked = price;
                s_AskDrafts[order.Id] = price;
                ask.text = $"ASK ${price}";
                ask.SetEnabled(price > order.Price);
                var chance = director.CounterChance(order, price);
                hint.text = price <= order.Price ? string.Empty
                    : chance >= 0.65f ? $"${price}: good chance they'll pay it."
                    : chance >= 0.3f ? $"${price}: could go either way."
                    : chance > 0f ? $"${price}: a long shot."
                    : $"${price}: way too much. They'll walk away.";
            }
            var row = PriceRow(asked, order.Price, Show, "order-button", $"ask{order.Id}");
            row.Add(ask);
            card.Add(hint);
            card.Add(row);
            Show(asked);
        }

        /// <summary>-5, -1, a number to type in, +1 and +5. <paramref name="changed"/> hears every new price.</summary>
        static VisualElement PriceRow(int price, int min, System.Action<int> changed, string buttonClass, string key, bool whenDone = false)
        {
            var row = new VisualElement();
            row.AddToClassList("price-row");
            var field = new TextField { value = price.ToString(), maxLength = 5, isDelayed = whenDone };
            field.AddToClassList("price-field");
            int Value() => int.TryParse(field.value, out var v) ? Mathf.Max(min, v) : price;
            field.RegisterValueChangedCallback(_ => changed(Value()));
            void Step(int by)
            {
                var button = new Button(() => field.value = Mathf.Max(min, Value() + by).ToString()) { text = by > 0 ? $"+{by}" : by.ToString(), name = $"{key}{by}" };
                button.AddToClassList(buttonClass);
                button.AddToClassList("price-step");
                row.Add(button);
            }
            Step(-5);
            Step(-1);
            row.Add(field);
            Step(1);
            Step(5);
            return row;
        }

        static Button OrderButton(string text, string extraClass, System.Action onClick, bool enabled)
        {
            var button = new Button(onClick) { text = text };
            button.AddToClassList("order-button");
            if (extraClass != null)
                button.AddToClassList(extraClass);
            button.SetEnabled(enabled);
            return button;
        }

        // ---------------------------------------------------------------- map

        void BuildMap(SalesDirector director, GameState state)
        {
            if (m_MapSettings == null)
            {
                AddEmpty("No map on this phone. (Run the 0.1.6 setup.)");
                return;
            }
            var s = m_MapSettings;
            var viewport = new VisualElement();
            viewport.AddToClassList("map-frame");
            viewport.style.height = k_MapHeight;
            viewport.style.width = k_MapHeight * s.Size.x / s.Size.y;
            var frame = new VisualElement { pickingMode = PickingMode.Ignore };
            frame.AddToClassList("map-zoom");
            viewport.Add(frame);
            var image = new Image { image = PhoneMap.Get(s), scaleMode = ScaleMode.StretchToFill, pickingMode = PickingMode.Ignore };
            image.AddToClassList("map-image");
            frame.Add(image);
            m_Scroll.Add(viewport);
            m_MapFrame = frame;
            m_MapViewport = viewport;
            viewport.RegisterCallback<WheelEvent>(OnMapWheel);
            viewport.RegisterCallback<PointerDownEvent>(OnMapPointerDown);
            viewport.RegisterCallback<PointerMoveEvent>(OnMapPointerMove);
            viewport.RegisterCallback<PointerUpEvent>(OnMapPointerUp);

            var zoomRow = new VisualElement();
            zoomRow.AddToClassList("map-zoom-row");
            zoomRow.Add(MapButton("-", () => SetMapZoom(m_MapZoomLevel - 1, null)));
            m_MapZoomLabel = new Label();
            m_MapZoomLabel.AddToClassList("map-zoom-label");
            zoomRow.Add(m_MapZoomLabel);
            zoomRow.Add(MapButton("+", () => SetMapZoom(m_MapZoomLevel + 1, null)));
            zoomRow.Add(MapButton("ME", CentreMapOnMe, "map-zoom-button--wide"));
            zoomRow.Add(MapButton("WHOLE MAP", () => { m_MapZoomLevel = 0; m_MapFocus = new Vector2(0.5f, 0.5f); ApplyMapView(); }, "map-zoom-button--wide"));
            m_Scroll.Add(zoomRow);

            var planWaypoint = Waypoint.Active && Waypoint.OrderId == 0;
            var matchedPin = false;
            foreach (var pin in MapPin.All)
            {
                var selected = planWaypoint && Waypoint.Label == pin.Label;
                matchedPin |= selected;
                AddPin(frame, PhoneMap.ToMap(pin.transform.position, s), pin.Label, pin.Color, selected ? "map-pin--waypoint" : null, null);
            }
            if (planWaypoint && !matchedPin)
                AddPin(frame, PhoneMap.ToMap(Waypoint.Position, s), Waypoint.Label, k_LocalTextColor, "map-pin--waypoint", null);

            var anyOrders = false;
            for (var i = 0; i < director.OrderCount; i++)
            {
                var order = director.GetOrderAt(i);
                if (order.State != OrderState.Accepted || Runners.RunnerDirector.IsDealerOrder(order.Id))
                    continue;
                anyOrders = true;
                var customer = director.Roster.Get(order.CustomerIndex);
                var waypoint = Waypoint.Active && Waypoint.OrderId == order.Id;
                AddPerson(frame, PhoneMap.ToMap(director.SpotPosition(order), s), customer,
                    $"{customer?.DisplayName} · {SalesText.Clock(order.WindowStart)}", waypoint);
            }

            // You and your crew (moved every frame by UpdateLiveMarkers). Officers are not on the map.
            foreach (var player in PlayerHeat.All)
            {
                if (player == null || player.IsOwner)
                    continue;
                var marker = AddPin(frame, PhoneMap.ToMap(player.transform.position, s), player.DisplayName, new Color(0.47f, 0.9f, 0.55f), "map-pin--friend", null);
                m_FriendMarkers.Add((marker, player));
            }
            // Hired runners (0.1.9): small orange squares.
            var runners = Runners.RunnerDirector.Instance;
            if (runners != null && runners.IsSpawned)
            {
                for (var i = 0; i < runners.Count; i++)
                {
                    var c = runners.Get(i).CustomerIndex;
                    var npc = CustomerNpc.Find(c);
                    if (npc == null)
                        continue;
                    var marker = AddPin(frame, PhoneMap.ToMap(npc.transform.position, s), Runners.RunnerDirector.Name(c), new Color(1f, 0.59f, 0.27f),
                        "map-pin--runner", null);
                    m_RunnerMarkers.Add((marker, c));
                }
            }
            m_MeMarker = new VisualElement { pickingMode = PickingMode.Ignore };
            m_MeMarker.AddToClassList("map-pin");
            m_MeMarker.AddToClassList("map-pin--me");
            var nose = new VisualElement { pickingMode = PickingMode.Ignore };
            nose.AddToClassList("map-nose");
            m_MeMarker.Add(nose);
            frame.Add(m_MeMarker);
            UpdateLiveMarkers();
            ApplyMapView();

            // Accepted orders: pick one to set a waypoint.
            if (anyOrders)
            {
                for (var i = 0; i < director.OrderCount; i++)
                {
                    var order = director.GetOrderAt(i);
                    if (order.State != OrderState.Accepted || Runners.RunnerDirector.IsDealerOrder(order.Id))
                        continue;
                    var customer = director.Roster.Get(order.CustomerIndex);
                    var active = Waypoint.Active && Waypoint.OrderId == order.Id;
                    var captured = order;
                    var row = new Button(() =>
                    {
                        SetWaypoint(director, captured);
                        FocusMap(PhoneMap.ToMap(director.SpotPosition(captured), m_MapSettings), 2);
                    })
                    {
                        text = $"{(active ? "> " : string.Empty)}{customer?.DisplayName} · {SalesText.Amount(order, state.Catalog)} · {director.SpotName(order)} · {SalesText.Window(order)}",
                    };
                    row.AddToClassList("map-row");
                    row.EnableInClassList("map-row--active", active);
                    m_Scroll.Add(row);
                }
            }
        }

        /// <summary>A customer waiting at a meetup: a little person in their colour with a name tag (0.1.21).</summary>
        static void AddPerson(VisualElement frame, Vector2 map, CustomerDefinition customer, string label, bool waypoint)
        {
            var person = new VisualElement { pickingMode = PickingMode.Ignore };
            person.AddToClassList("map-person");
            person.EnableInClassList("map-person--waypoint", waypoint);
            Place(person, map);
            var color = customer != null ? customer.Color : new Color(0.98f, 0.84f, 0.27f);
            var head = new VisualElement { pickingMode = PickingMode.Ignore };
            head.AddToClassList("map-person-head");
            head.style.backgroundColor = Color.Lerp(color, Color.white, 0.25f);
            person.Add(head);
            var body = new VisualElement { pickingMode = PickingMode.Ignore };
            body.AddToClassList("map-person-body");
            body.style.backgroundColor = color;
            person.Add(body);
            var text = new Label(label) { pickingMode = PickingMode.Ignore };
            text.AddToClassList("map-label");
            text.AddToClassList("map-label--meeting");
            if (map.x > 0.55f)
                text.AddToClassList("map-label--left");
            person.Add(text);
            frame.Add(person);
        }

        static Button MapButton(string text, System.Action onClick, string extraClass = null)
        {
            var button = new Button(onClick) { text = text };
            button.AddToClassList("map-zoom-button");
            if (extraClass != null)
                button.AddToClassList(extraClass);
            return button;
        }

        Vector2 MapViewSize => m_MapSettings == null ? Vector2.one
            : new Vector2(k_MapHeight * m_MapSettings.Size.x / m_MapSettings.Size.y, k_MapHeight);

        /// <summary>Sizes and moves the zoomed map so the focus sits in the middle, never past the edges.</summary>
        void ApplyMapView()
        {
            if (m_MapFrame == null)
                return;
            var view = MapViewSize;
            var zoom = MapZoom;
            var size = view * zoom;
            // Keep the focus where the view can reach it.
            var half = new Vector2(0.5f / zoom, 0.5f / zoom);
            m_MapFocus = new Vector2(Mathf.Clamp(m_MapFocus.x, half.x, 1f - half.x), Mathf.Clamp(m_MapFocus.y, half.y, 1f - half.y));
            m_MapFrame.style.width = size.x;
            m_MapFrame.style.height = size.y;
            m_MapFrame.style.left = view.x * 0.5f - m_MapFocus.x * size.x;
            m_MapFrame.style.top = view.y * 0.5f - m_MapFocus.y * size.y;
            if (m_MapZoomLabel != null)
                m_MapZoomLabel.text = $"{zoom:0.#}x";
        }

        /// <summary>Zooms in or out, keeping the map point under the cursor (or the middle) where it is.</summary>
        void SetMapZoom(int level, Vector2? anchorInView)
        {
            level = Mathf.Clamp(level, 0, k_ZoomLevels.Length - 1);
            if (level == m_MapZoomLevel)
                return;
            var view = MapViewSize;
            var oldZoom = MapZoom;
            var anchor = anchorInView ?? view * 0.5f;
            // The map point under the anchor before zooming...
            var offset = new Vector2(anchor.x / view.x - 0.5f, anchor.y / view.y - 0.5f);
            var point = m_MapFocus + offset / oldZoom;
            m_MapZoomLevel = level;
            // ...stays under it afterwards.
            m_MapFocus = point - offset / MapZoom;
            ApplyMapView();
        }

        void FocusMap(Vector2 map, int level)
        {
            m_MapZoomLevel = Mathf.Max(m_MapZoomLevel, level);
            m_MapFocus = map;
            ApplyMapView();
        }

        void CentreMapOnMe()
        {
            var me = FirstPersonController.Local;
            if (me == null || m_MapSettings == null)
                return;
            FocusMap(PhoneMap.ToMap(me.transform.position, m_MapSettings), 2);
        }

        void OnMapWheel(WheelEvent e)
        {
            SetMapZoom(m_MapZoomLevel + (e.delta.y < 0f ? 1 : -1), e.localMousePosition);
            e.StopPropagation(); // don't scroll the phone
        }

        void OnMapPointerDown(PointerDownEvent e)
        {
            if (m_MapViewport == null || MapZoom <= 1f)
                return;
            m_MapDragging = true;
            m_MapDragStart = e.position;
            m_MapDragFocus = m_MapFocus;
            m_MapViewport.CapturePointer(e.pointerId);
        }

        void OnMapPointerMove(PointerMoveEvent e)
        {
            if (!m_MapDragging)
                return;
            var delta = (Vector2)e.position - m_MapDragStart;
            var size = MapViewSize * MapZoom;
            m_MapFocus = m_MapDragFocus - new Vector2(delta.x / size.x, delta.y / size.y);
            ApplyMapView();
        }

        void OnMapPointerUp(PointerUpEvent e)
        {
            if (!m_MapDragging)
                return;
            m_MapDragging = false;
            m_MapViewport?.ReleasePointer(e.pointerId);
        }

        VisualElement AddPin(VisualElement frame, Vector2 map, string label, Color color, string pinClass, string labelClass)
        {
            var pin = new VisualElement { pickingMode = PickingMode.Ignore };
            pin.AddToClassList("map-pin");
            if (pinClass != null)
                pin.AddToClassList(pinClass);
            pin.style.backgroundColor = color;
            Place(pin, map);
            frame.Add(pin);
            if (!string.IsNullOrEmpty(label))
            {
                var text = new Label(label) { pickingMode = PickingMode.Ignore };
                text.AddToClassList("map-label");
                if (labelClass != null)
                    text.AddToClassList(labelClass);
                pin.Add(text);
                // Labels on the right half go to the left of the pin so the frame edge does not cut them off.
                if (map.x > 0.55f)
                    text.AddToClassList("map-label--left");
                text.style.top = 4;
            }
            return pin;
        }

        static void Place(VisualElement element, Vector2 map)
        {
            element.style.left = Length.Percent(Mathf.Clamp01(map.x) * 100f);
            element.style.top = Length.Percent(Mathf.Clamp01(map.y) * 100f);
        }

        void UpdateLiveMarkers()
        {
            if (m_MapFrame == null || m_MapSettings == null)
                return;
            var me = FirstPersonController.Local;
            if (m_MeMarker != null && me != null)
            {
                Place(m_MeMarker, PhoneMap.ToMap(me.transform.position, m_MapSettings));
                m_MeMarker.style.rotate = new Rotate(me.transform.eulerAngles.y);
            }
            foreach (var (marker, player) in m_FriendMarkers)
            {
                if (player != null)
                    Place(marker, PhoneMap.ToMap(player.transform.position, m_MapSettings));
            }
            foreach (var (marker, customer) in m_RunnerMarkers)
            {
                var npc = CustomerNpc.Find(customer);
                if (npc != null)
                    Place(marker, PhoneMap.ToMap(npc.transform.position, m_MapSettings));
            }
        }

        // ---------------------------------------------------------------- contacts and decrees

        void BuildContacts(SalesDirector director)
        {
            var unknown = 0;
            for (var i = 0; i < director.Roster.Count; i++)
            {
                var customer = director.Roster.Get(i);
                var state = director.GetCustomerState(i);
                if (customer == null)
                    continue;
                if (!state.Known)
                {
                    unknown++;
                    continue;
                }
                var box = new VisualElement();
                box.AddToClassList("contact");
                box.style.borderLeftColor = customer.Color;
                var name = new Label(customer.DisplayName);
                name.AddToClassList("contact-name");
                box.Add(name);
                var bio = new Label(customer.Bio);
                bio.AddToClassList("contact-bio");
                box.Add(bio);
                var row = new VisualElement();
                row.AddToClassList("loyalty-row");
                var bar = new VisualElement();
                bar.AddToClassList("loyalty-bar");
                var fill = new VisualElement();
                fill.AddToClassList("loyalty-fill");
                fill.style.width = Length.Percent(Mathf.Clamp(state.Loyalty, 0, SalesRules.MaxLoyalty));
                bar.Add(fill);
                row.Add(bar);
                // 0.1.34: how far into their story you are.
                var beats = customer.ArcLines != null ? customer.ArcLines.Length : 0;
                var story = beats > 0 ? $" · story {Mathf.Min(state.Arc, beats)}/{beats}" : string.Empty;
                // Loyal enough for the next part, but the story waits until they've grown on your stuff.
                if (beats > 0 && GameState.Instance != null && ArcRules.WaitingToGrow(state.Loyalty, state.Arc, director.Settings.ArcThresholds, beats,
                        director.GrowthAt(i, GameState.Instance.Now), director.Settings.ArcMuscle))
                    story += " (needs to grow)";
                var label = new Label($"Loyalty {state.Loyalty} · {state.Deals} deals{story}");
                label.AddToClassList("loyalty-label");
                row.Add(label);
                box.Add(row);
                var dealer = Runners.RunnerDirector.Instance != null ? Runners.RunnerDirector.Instance.DealerOf(i) : -1;
                if (dealer >= 0)
                {
                    var buysFrom = new Label($"Buys from {Runners.RunnerDirector.Name(dealer)}, your dealer");
                    buysFrom.AddToClassList("contact-bio");
                    box.Add(buysFrom);
                }
                // For Protein Liberation Day they all have to be, so by then it says who isn't.
                var jacked = ArcRules.IsJacked(state);
                if (jacked || World.LiberationDirector.TableOut)
                {
                    var muscle = GameState.Instance != null ? Mathf.FloorToInt(director.GrowthAt(i, GameState.Instance.Now)) : 0;
                    var eats = Runners.RunnerDirector.IsEmployed(i) ? ". Eats one of every delivery" : string.Empty;
                    var size = new Label(jacked ? "Jacked, thanks to you" : $"Not jacked yet: {Mathf.Min(muscle, (int)ArcRules.JackedMuscle)} of {ArcRules.JackedMuscle:0} muscle{eats}");
                    size.AddToClassList("contact-bio");
                    size.style.color = jacked ? new Color(0.5f, 0.9f, 0.45f) : new Color(1f, 0.75f, 0.35f);
                    box.Add(size);
                }
                var memory = director.MemoryOf(i);
                if (memory.Last != Encounter.None && GameState.Instance)
                {
                    var note = new Label(SalesDirector.MemoryLine(memory, GameState.Instance));
                    note.AddToClassList("contact-bio");
                    box.Add(note);
                }
                var wants = director.WantedDust(i);
                if (wants > 0)
                {
                    var hooked = new Label(state.Craving ? $"PANICKING: needs the pink one, {DustRules.DoseName(wants)}" : $"Hooked on the pink one: {DustRules.DoseName(wants)}");
                    hooked.AddToClassList("contact-bio");
                    hooked.style.color = new Color(1f, 0.5f, 0.8f);
                    box.Add(hooked);
                }
                var index = i;
                var open = new Button(() => OpenThread(CustomerKey(index))) { text = "TEXTS" };
                open.AddToClassList("order-button");
                open.style.marginTop = 6;
                box.Add(open);
                m_Scroll.Add(box);
            }
            if (unknown > 0)
            {
                var box = new VisualElement();
                box.AddToClassList("contact");
                box.AddToClassList("contact--unknown");
                var name = new Label($"{unknown} more out there…");
                name.AddToClassList("contact-name");
                box.Add(name);
                m_Scroll.Add(box);
            }
        }

        void BuildRank(GameState state)
        {
            var progress = Progress.ProgressDirector.Instance;
            if (progress == null || !progress.IsSpawned || progress.Settings == null)
            {
                AddEmpty("Nobody on the street knows your name yet.");
                return;
            }
            var box = new VisualElement();
            box.AddToClassList("contact");
            box.style.borderLeftColor = new Color(1f, 0.84f, 0.43f);
            var text = new Label(ProgressUIController.RankTabText(progress, state));
            text.AddToClassList("contact-bio");
            text.enableRichText = true;
            box.Add(text);
            m_Scroll.Add(box);
        }

        // ---------------------------------------------------------------- the catalogue (0.1.17)

        void BuildShop(GameState state)
        {
            var progress = Progress.ProgressDirector.Instance;
            if (progress == null || !progress.IsSpawned || progress.Settings == null)
            {
                AddEmpty("No signal. Try again in a minute.");
                return;
            }
            var box = new VisualElement();
            box.AddToClassList("contact");
            box.style.borderLeftColor = new Color(0.95f, 0.6f, 0.25f);
            var text = new Label($"<b>BOLT & BRICK HARDWARE</b>\nNo questions. Some answers.\n\nNutriPay: ${state.Clean}  ·  cash: ${state.Cash} (cash costs {state.CashSurcharge * 100f:0}% more)");
            text.AddToClassList("contact-bio");
            text.enableRichText = true;
            box.Add(text);
            var open = new Button(() =>
            {
                Close();
                ProgressUIController.OpenBoard();
            }) { text = "OPEN THE CATALOGUE" };
            open.AddToClassList("order-button");
            box.Add(open);
            m_Scroll.Add(box);
        }

        // ---------------------------------------------------------------- the home screen (0.1.20)

        static string AppName(Tab tab)
        {
            switch (tab)
            {
                case Tab.Messages: return "Texts";
                case Tab.Map: return "Map";
                case Tab.Contacts: return "Contacts";
                case Tab.Decrees: return "Decrees";
                case Tab.Rank: return "Rank";
                case Tab.Crew: return "Crew";
                case Tab.Shop: return "Bolt & Brick";
                case Tab.Web: return "Onion Browser";
                default: return string.Empty;
            }
        }

        Label m_Forecast;
        int m_ForecastPeriod;

        void BuildHome(SalesDirector director, GameState state)
        {
            var clock = new Label(SalesText.Clock(state.Now)) { name = "homeClock" };
            clock.AddToClassList("home-clock");
            m_Scroll.Add(clock);
            var day = new Label($"Day {state.Day}  ·  ${state.Cash} cash, ${state.Clean} NutriPay");
            day.AddToClassList("home-date");
            m_Scroll.Add(day);
            day.style.marginBottom = 3;
            m_ForecastPeriod = World.Weather.Period(state.Now);
            m_Forecast = new Label(World.Weather.Outlook(m_ForecastPeriod));
            m_Forecast.AddToClassList("home-date");
            m_Forecast.style.marginBottom = 10;
            m_Scroll.Add(m_Forecast);

            var unread = PhoneThreads.TotalUnread(BuildThreads(director, out _, out _));
            var pending = 0;
            for (var i = 0; i < director.OrderCount; i++)
            {
                if (director.GetOrderAt(i).State == OrderState.Pending)
                    pending++;
            }

            var grid = new VisualElement();
            grid.AddToClassList("home-grid");
            AddApp(grid, "Texts", "TXT", new Color(0.35f, 0.75f, 0.3f), unread + pending, ShowMessages);
            AddApp(grid, "Camera", "CAM", new Color(0.2f, 0.65f, 0.65f), 0, OpenCamera);
            AddApp(grid, "Map", "MAP", new Color(0.25f, 0.55f, 0.9f), 0, ShowMap);
            AddApp(grid, "Contacts", "PPL", new Color(0.95f, 0.6f, 0.2f), 0, ShowContacts);
            AddApp(grid, "Decrees", "LAW", new Color(0.85f, 0.25f, 0.25f), 0, ShowDecrees);
            AddApp(grid, "Rank", "REP", new Color(0.9f, 0.75f, 0.15f), 0, ShowRank);
            AddApp(grid, "Crew", "CRW", new Color(0.6f, 0.35f, 0.85f), 0, ShowCrew);
            AddApp(grid, "Bolt & Brick", "B&B", new Color(0.6f, 0.4f, 0.25f), 0, ShowShop);
            AddApp(grid, "Onion Browser", "WWW", new Color(0.3f, 0.2f, 0.4f), 0, ShowWeb);
            m_Scroll.Add(grid);
        }

        static void AddApp(VisualElement grid, string name, string glyph, Color color, int badge, System.Action open)
        {
            var app = new Button(open);
            app.AddToClassList("home-app");
            var icon = new VisualElement();
            icon.AddToClassList("home-icon");
            icon.style.backgroundColor = color;
            var mark = new Label(glyph);
            mark.AddToClassList("home-glyph");
            icon.Add(mark);
            if (badge > 0)
            {
                var dot = new Label(badge > 9 ? "9+" : badge.ToString());
                dot.AddToClassList("home-badge");
                icon.Add(dot);
            }
            app.Add(icon);
            var label = new Label(name);
            label.AddToClassList("home-app-name");
            app.Add(label);
            grid.Add(app);
        }

        // ---------------------------------------------------------------- Flexlist, the not-at-all-illegal website (0.1.19)

        static Label WebText(VisualElement parent, string text, string cls)
        {
            var label = new Label(text) { enableRichText = true };
            foreach (var c in cls.Split(' '))
                label.AddToClassList(c);
            parent.Add(label);
            return label;
        }

        void BuildWeb(SalesDirector director, GameState state)
        {
            // The browser: an address bar over a page.
            var bar = new VisualElement();
            bar.AddToClassList("web-bar");
            WebText(bar, "<", "web-bar-nav");
            WebText(bar, ">", "web-bar-nav");
            var address = new VisualElement();
            address.AddToClassList("web-address");
            WebText(address, "<color=#7FD08A>onion</color>  flexlist7gx3kq2v.onion<color=#8A8F86>/listings</color>", "web-address-text");
            bar.Add(address);
            m_Scroll.Add(bar);

            var page = new VisualElement();
            page.AddToClassList("web-page");
            m_Scroll.Add(page);
            if (director == null || !director.IsSpawned || state == null)
            {
                WebText(page, "<b>This site can't be reached</b>\nTry again in a minute.", "web-p");
                return;
            }

            var banner = new VisualElement();
            banner.AddToClassList("web-banner");
            WebText(banner, "<b>FLEXLIST</b>", "web-logo");
            WebText(banner, "Definitely a gardening forum", "web-tagline");
            page.Add(banner);
            var nav = new VisualElement();
            nav.AddToClassList("web-nav");
            WebText(nav, "<u>Listings</u>", "web-nav-link web-nav-link--on");
            WebText(nav, "<u>Forum</u>", "web-nav-link");
            WebText(nav, "<u>Tomato tips</u>", "web-nav-link");
            WebText(nav, "<u>Log out</u>", "web-nav-link");
            page.Add(nav);

            WebText(page, "<b>Your listings</b>", "web-h1");
            var trend = Days.DayDirector.Trend;
            if (trend != null && trend.Product != null)
                WebText(page, $"<b>Trending today:</b> {trend.Product.SaleName}, {trend.Short}.", "web-p");
            if (Progress.ProgressDirector.Has(Progress.UpgradeEffect.Blender))
                BuildBrand(page);

            foreach (var index in director.SellableProducts())
            {
                var product = state.Catalog.Get(index);
                if (product == null)
                    continue;
                var listed = director.IsListed(index);
                var available = Progress.ProgressDirector.IsProductAvailable(product);
                var addOn = PeptideRules.IsAddOn(product);
                var wanting = addOn ? director.KnownPeptideBuyers() : director.KnownCustomersWanting(index);

                var card = new VisualElement();
                card.AddToClassList("web-listing");
                var thumb = new VisualElement();
                thumb.AddToClassList("web-thumb");
                thumb.style.backgroundColor = !available ? new Color(0.7f, 0.7f, 0.7f) : listed ? new Color(0.55f, 0.8f, 0.45f) : new Color(0.85f, 0.82f, 0.7f);
                WebText(thumb, product.SaleName.Substring(0, 1), "web-thumb-text");
                card.Add(thumb);
                var body = new VisualElement();
                body.AddToClassList("web-listing-body");
                WebText(body, $"<u>{product.SaleName}</u>", "web-listing-title");
                var homemade = Powder.BlendDirector.IsHomemade(product);
                if (homemade && available)
                {
                    var flavour = Powder.BlendDirector.Instance.Flavour;
                    thumb.style.backgroundColor = flavour.Color;
                    WebText(body, $"<i>{flavour.Name}. {flavour.Tagline}</i>", "web-listing-meta");
                }
                var today = SalesDirector.NormalPrice(product);
                var price = director.ListPrice(index);
                var hot = trend != null && trend.Product == product ? $"  ·  <b>{trend.Short}</b>" : string.Empty;
                WebText(body, $"<b>${price}</b> / {product.UnitName}{(price != today ? $" (normally ${today})" : string.Empty)}{hot}  ·  {wanting} buyer{(wanting == 1 ? "" : "s")} you know", "web-listing-meta");
                if (addOn)
                    WebText(body, "<i>Nobody buys these alone: customers add vials to a protein order.</i>", "web-listing-meta");
                WebText(body, !available ? Progress.ProgressDirector.NeedsBlender(product) ? "<color=#A03030>Locked: needs the blender.</color>"
                    : addOn ? $"<color=#A03030>Locked: needs rank {Progress.ProgressDirector.PeptidesRankName}.</color>"
                    : Progress.ProgressDirector.NeedsHarbour(product) ? "<color=#A03030>Locked: only comes in at the Harbour. The way there is still bricked up.</color>"
                    : World.MinistryDirector.IsSteak(product) ? "<color=#A03030>Nobody asks for it now. When steak turns up in town, they will.</color>"
                    : Progress.ProgressDirector.NeedsLab(product) ? "<color=#A03030>Locked: needs a lab table. Somebody must know about this stuff.</color>"
                    : "<color=#A03030>Locked</color>"
                    : listed ? "<color=#2E8B3E><b>LIVE</b></color>"
                    : "<color=#7A7A7A>Not listed</color>", "web-listing-meta");
                var i = index;
                if (available)
                {
                    var chance = director.ListBuyChance(index);
                    WebText(body, price < today ? "A bargain"
                        : chance >= 1f ? "Normal price"
                        : chance >= 0.65f ? "A bit pricey"
                        : chance >= 0.3f ? "Pricey"
                        : chance > 0f ? "Very pricey"
                        : "<color=#A03030>Nobody will ever pay this.</color>", "web-listing-meta");
                    var prices = PriceRow(price, 1, p => director.RequestListPrice(i, p), "web-button", $"list{i}", true);
                    if (director.CustomPrice(index) > 0)
                    {
                        var normal = new Button(() => director.RequestListPrice(i, 0)) { text = "Normal" };
                        normal.AddToClassList("web-button");
                        normal.AddToClassList("price-step");
                        prices.Add(normal);
                    }
                    body.Add(prices);
                }
                var button = new Button(() => director.RequestSetListed(i, !listed)) { text = listed ? "Take down" : "List it" };
                button.AddToClassList("web-button");
                if (listed)
                    button.AddToClassList("web-button--off");
                button.SetEnabled(available || listed);
                body.Add(button);
                card.Add(body);
                page.Add(card);
            }

            WebText(page, "(c) Flexlist. All listings are vegetables. Any resemblance to protein is a coincidence.", "web-footer");
        }

        // ---------------------------------------------------------------- the crew's own powder brand (0.1.23)

        string m_BrandDraft;

        /// <summary>Name your powder and pick its flavour. Anyone in the crew can; the host cleans the name up and syncs it.</summary>
        void BuildBrand(VisualElement page)
        {
            var director = Powder.BlendDirector.Instance;
            if (director == null || !director.IsSpawned || director.Settings == null)
                return;
            var card = new VisualElement();
            card.AddToClassList("web-brand");
            WebText(card, "<b>Your brand</b>", "web-listing-title");
            var field = new TextField { value = m_BrandDraft ?? director.Brand, maxLength = Powder.BlendRules.MaxNameLength };
            field.AddToClassList("web-field");
            field.RegisterValueChangedCallback(e => m_BrandDraft = e.newValue);
            card.Add(field);
            void Save(int flavour)
            {
                director.RequestBrand(m_BrandDraft ?? director.Brand, flavour);
                m_BrandDraft = null;
                MarkDirty();
            }
            var flavours = new VisualElement();
            flavours.AddToClassList("web-flavours");
            for (var i = 0; i < director.Settings.Flavours.Length; i++)
            {
                var flavour = director.Settings.Flavours[i];
                var index = i;
                var button = new Button(() => Save(index)) { text = flavour.Name };
                button.AddToClassList("web-flavour");
                button.style.borderLeftColor = flavour.Color;
                button.EnableInClassList("web-flavour--on", i == director.FlavourIndex);
                flavours.Add(button);
            }
            card.Add(flavours);
            var now = director.Flavour;
            var price = now.PricePercent == 0 ? "normal price" : $"{(now.PricePercent > 0 ? "+" : "")}{now.PricePercent}% price";
            var smell = now.HeatMultiplier > 1.01f ? "smells, so more heat" : now.HeatMultiplier < 0.99f ? "half the heat" : "normal heat";
            WebText(card, $"{now.Name}: {price}, {smell}.", "web-listing-meta");
            var save = new Button(() => Save(director.FlavourIndex)) { text = "Print the labels" };
            save.AddToClassList("web-button");
            card.Add(save);
            page.Add(card);
        }

        // ---------------------------------------------------------------- runners (0.1.9)

        static string HireLabel(Runners.RunnerDirector runners, int fee)
        {
            if (runners.RunnerCount >= runners.MaxRunners)
                return runners.MaxRunners <= 0 ? "NEEDS A HIGHER RANK" : "CREW FULL";
            return fee > 0 ? $"HIRE (${fee})" : "HIRE";
        }

        void AddRunnerOfferCard(VisualElement bubble, int customerIndex)
        {
            var runners = Runners.RunnerDirector.Instance;
            var customer = Runners.RunnerDirector.Customer(customerIndex);
            if (runners == null || !runners.IsSpawned || customer == null)
                return;
            var card = new VisualElement();
            card.AddToClassList("order-card");
            var status = new Label();
            status.AddToClassList("order-status");
            card.Add(status);
            if (Runners.RunnerDirector.IsEmployed(customerIndex))
            {
                status.text = "WORKS FOR YOU";
                status.AddToClassList("order-status--done");
            }
            else if (!runners.HasOffered(customerIndex))
            {
                status.text = "Offer withdrawn";
                status.AddToClassList("order-status--bad");
            }
            else
            {
                status.text = $"{Runners.RunnerText.Traits(customer)}\n{customer.RunnerQuirk}\nRunners: {runners.RunnerCount}/{runners.MaxRunners}";
                var row = new VisualElement();
                row.AddToClassList("order-buttons");
                var fee = customer.RunnerSigningFee;
                row.Add(OrderButton(HireLabel(runners, fee), "order-button--accept", () => runners.RequestHire(customerIndex),
                    runners.RunnerCount < runners.MaxRunners));
                card.Add(row);
            }
            bubble.Add(card);
        }

        static void AddRunnerButton(VisualElement row, Order order)
        {
            var runners = Runners.RunnerDirector.Instance;
            if (runners == null || !runners.IsSpawned || runners.Count == 0)
                return;
            var on = runners.RunnerOnOrder(order.Id);
            if (on >= 0)
            {
                row.Add(OrderButton($"RUNNER: {Runners.RunnerDirector.Name(runners.Get(on).CustomerIndex)}", null, null, false));
                return;
            }
            row.Add(OrderButton("SEND RUNNER", "order-button--accept", () => runners.RequestSend(order.Id), runners.FreeRunner() >= 0));
        }

        void BuildCrew(SalesDirector director, GameState state)
        {
            var runners = Runners.RunnerDirector.Instance;
            if (runners == null || !runners.IsSpawned || runners.Settings == null)
            {
                AddEmpty("No crew yet. Just you and your conscience.");
                return;
            }
            var header = new Label($"Runners: {runners.RunnerCount}/{runners.MaxRunners}  ·  wage tin: ${runners.Tin}  ·  tomorrow's wages: ${runners.TomorrowsWages()}");
            header.AddToClassList("message-time");
            m_Scroll.Add(header);
            BuildDealers(runners, director, state);
            var packed = new Button(() => runners.RequestPackedOnly(!runners.PackedOnly))
            {
                text = runners.PackedOnly ? "RUNNERS TAKE: PACKED GOODS ONLY" : "RUNNERS TAKE: ANYTHING (RISKY)",
            };
            packed.AddToClassList("map-row");
            m_Scroll.Add(packed);

            for (var i = 0; i < runners.Count; i++)
            {
                var r = runners.Get(i);
                var customer = Runners.RunnerDirector.Customer(r.CustomerIndex);
                if (customer == null || r.IsDealer)
                    continue;
                var c = r.CustomerIndex;
                var box = new VisualElement();
                box.AddToClassList("contact");
                box.style.borderLeftColor = customer.Color;
                var name = new Label($"{customer.DisplayName}  ·  ${customer.RunnerWage} a day");
                name.AddToClassList("contact-name");
                box.Add(name);
                var bio = new Label($"{Runners.RunnerText.Traits(customer)}\n{customer.RunnerQuirk}\nNow: {Runners.RunnerText.Status(r)}");
                bio.AddToClassList("contact-bio");
                box.Add(bio);
                var buttons = new VisualElement();
                buttons.AddToClassList("crew-buttons");
                buttons.Add(OrderButton(r.Auto ? "AUTO: ON" : "AUTO: OFF", null, () => runners.RequestAuto(c, !r.Auto), true));
                if (r.OnJob)
                    buttons.Add(OrderButton("CALL BACK", null, () => runners.RequestCallBack(c), true));
                buttons.Add(OrderButton("FIRE", "order-button--decline", () => runners.RequestFire(c), true));
                box.Add(buttons);
                m_Scroll.Add(box);
            }

            // Offers not taken up yet.
            for (var c = 0; c < director.Roster.Count; c++)
            {
                if (!runners.HasOffered(c) || Runners.RunnerDirector.IsEmployed(c))
                    continue;
                var customer = director.Roster.Get(c);
                var index = c;
                var box = new VisualElement();
                box.AddToClassList("contact");
                box.style.borderLeftColor = new Color(0.6f, 0.6f, 0.6f);
                var name = new Label($"{customer.DisplayName} wants to run for you  ·  ${customer.RunnerWage} a day");
                name.AddToClassList("contact-name");
                box.Add(name);
                var bio = new Label($"{Runners.RunnerText.Traits(customer)}\n{customer.RunnerQuirk}");
                bio.AddToClassList("contact-bio");
                box.Add(bio);
                var buttons = new VisualElement();
                buttons.AddToClassList("crew-buttons");
                var fee = customer.RunnerSigningFee;
                buttons.Add(OrderButton(HireLabel(runners, fee), "order-button--accept", () => runners.RequestHire(index),
                    runners.RunnerCount < runners.MaxRunners));
                box.Add(buttons);
                m_Scroll.Add(box);
            }
        }

        void BuildDecrees(GameState state)
        {
            var regime = RegimeDirector.Instance;
            if (regime == null || !regime.IsSpawned)
            {
                AddEmpty("No signal from the Ministry.");
                return;
            }
            var day = GameClock.DayNumber(state.Now);
            var next = new Label($"Next decree: end of day {regime.NextDecreeDay(day)}");
            next.AddToClassList("message-time");
            m_Scroll.Add(next);
            if (regime.Resistance > 0)
            {
                var grip = new Label($"Regime's grip: {Mathf.RoundToInt(regime.Grip * 100f)}%  ·  Resistance {regime.Resistance}");
                grip.AddToClassList("message-time");
                m_Scroll.Add(grip);
            }
            var decrees = regime.ActiveDecrees();
            if (decrees.Count == 0)
            {
                AddEmpty("No decrees yet.");
                return;
            }
            var normalCurfew = DayDirector.Instance != null && DayDirector.Instance.Settings != null ? DayDirector.Instance.Settings.CurfewHour : 21f;
            // Clerk Parsnip (0.1.33): from Supplier, one decree's paperwork can go missing, once per decree.
            var s = regime.Settings;
            var canBribe = s != null && ProgressDirector.HasRank(s.RepealRank);
            if (canBribe && regime.RepealUsed)
            {
                var busy = new Label($"{s.ClerkName} won't take another envelope until the next decree.");
                busy.AddToClassList("message-time");
                m_Scroll.Add(busy);
            }
            for (var i = decrees.Count - 1; i >= 0; i--)
            {
                var decree = decrees[i];
                var box = new VisualElement();
                box.AddToClassList("contact");
                box.style.borderLeftColor = new Color(0.45f, 0.75f, 0.35f);
                var endsAfter = regime.EndsAfterDay(decree);
                var until = endsAfter > 0 ? $"   (ends after day {endsAfter})" : string.Empty;
                var name = new Label(decree.DisplayName + (endsAfter > 0 ? until : i == 0 && decrees.Count >= (regime.Settings != null ? regime.Settings.MaxActive : 3) ? "   (expires next)" : string.Empty));
                name.AddToClassList("contact-name");
                box.Add(name);
                var reason = regime.ReasonFor(decree);
                if (!string.IsNullOrWhiteSpace(reason))
                {
                    var why = new Label($"“{reason}”");
                    why.AddToClassList("contact-bio");
                    why.style.unityFontStyleAndWeight = FontStyle.Italic;
                    why.style.whiteSpace = WhiteSpace.Normal;
                    box.Add(why);
                }
                var effects = new Label("· " + string.Join("\n· ", RegimeModifiers.Describe(decree, normalCurfew)));
                effects.AddToClassList("contact-bio");
                box.Add(effects);
                var plan = regime.PlanFor(decree);
                var fight = new Label("Fight back: " + RepealRules.Describe(plan, regime.RepealProgress(decree)));
                fight.AddToClassList("contact-bio");
                fight.style.whiteSpace = WhiteSpace.Normal;
                fight.style.color = new Color(1f, 0.8f, 0.35f);
                box.Add(fight);
                var decreeIndex = s != null ? s.Decrees.IndexOf(decree) : -1;
                var payOff = plan.Fightable && plan.Task == RepealTask.Bribe;
                if (payOff)
                    box.Add(OrderButton($"Envelope for {plan.Official} · ${plan.Cost}", null, () => regime.RequestPayOff(decreeIndex), state.Cash >= plan.Cost));
                if (canBribe && !regime.RepealUsed && !payOff)
                {
                    var index = s.Decrees.IndexOf(decree);
                    box.Add(OrderButton($"Envelope for {s.ClerkName} · ${s.RepealCost}", null, () => regime.RequestRepeal(index), state.Cash >= s.RepealCost));
                }
                m_Scroll.Add(box);
            }
        }

        static void OnPayOffAnswered(PayOffResult result)
        {
            switch (result)
            {
                case PayOffResult.TooPoor: Toast("Envelope", "The crew can't afford that envelope.", true); break;
                case PayOffResult.Busy: Toast("Envelope", "Not now. You're a little busy with the law.", true); break;
                case PayOffResult.NotActive: Toast("Envelope", "That decree is already gone.", true); break;
                case PayOffResult.NotABribe: Toast("Envelope", "Nobody takes envelopes for that one.", true); break;
            }
        }

        static void OnRepealAnswered(RepealResult result)
        {
            var clerk = RegimeDirector.Instance != null && RegimeDirector.Instance.Settings != null ? RegimeDirector.Instance.Settings.ClerkName : "The clerk";
            switch (result)
            {
                case RepealResult.TooPoor: Toast(clerk, "That envelope looks thin.", true); break;
                case RepealResult.AlreadyUsed: Toast(clerk, "Not until the next decree.", true); break;
                case RepealResult.RankTooLow: Toast(clerk, "Who are you?", true); break;
                case RepealResult.NotActive: Toast(clerk, "That one's already gone.", true); break;
            }
        }

        void AddEmpty(string text)
        {
            var label = new Label(text);
            label.AddToClassList("empty-label");
            m_Scroll.Add(label);
        }

        static void SetVisible(VisualElement element, bool visible)
        {
            if (element != null)
                element.EnableInClassList(k_Hidden, !visible);
        }
    }
}
