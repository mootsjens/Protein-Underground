using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.Player;
using ProteinUnderground.Regime;
using ProteinUnderground.Sales;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ProteinUnderground.UI
{
    /// <summary>
    /// The burner phone: Messages (orders to accept, decline or counter) and Contacts (customers and
    /// loyalty), plus a pop-up for new texts and a small list of today's deals on the HUD.
    /// Display only: answers go to the host as requests.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class PhoneController : MonoBehaviour
    {
        const string k_Hidden = "hidden";
        const float k_NotificationSeconds = 5f;

        enum Tab { Messages, Contacts, Decrees }

        VisualElement m_Hud, m_DealsBox, m_DealsList, m_Notification, m_Panel;
        Label m_NotificationTitle, m_NotificationText, m_PhoneClock;
        Button m_MessagesTab, m_ContactsTab, m_DecreesTab, m_CloseButton;
        ScrollView m_Scroll;

        InputAction m_ToggleAction, m_CloseAction;
        Tab m_Tab = Tab.Messages;
        bool m_Dirty = true;
        float m_NotificationUntil;
        float m_NextRefresh;
        SalesDirector m_Director;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            m_Hud = root.Q("phoneHud");
            m_DealsBox = root.Q("dealsBox");
            m_DealsList = root.Q("dealsList");
            m_Notification = root.Q("notification");
            m_NotificationTitle = root.Q<Label>("notificationTitle");
            m_NotificationText = root.Q<Label>("notificationText");
            m_Panel = root.Q("phonePanel");
            m_PhoneClock = root.Q<Label>("phoneClock");
            m_MessagesTab = root.Q<Button>("messagesTab");
            m_ContactsTab = root.Q<Button>("contactsTab");
            m_DecreesTab = root.Q<Button>("decreesTab");
            m_CloseButton = root.Q<Button>("phoneCloseButton");
            m_Scroll = root.Q<ScrollView>("phoneScroll");

            m_MessagesTab.clicked += ShowMessages;
            m_ContactsTab.clicked += ShowContacts;
            if (m_DecreesTab != null)
                m_DecreesTab.clicked += ShowDecrees;
            RegimeDirector.Changed += MarkDirty;
            m_CloseButton.clicked += Close;
            SalesDirector.MessageReceived += OnMessageReceived;
            SalesDirector.DealResolved += OnDealResolved;

            m_ToggleAction = new InputAction("Phone", InputActionType.Button, "<Keyboard>/tab");
            m_ToggleAction.AddBinding("<Gamepad>/select");
            m_ToggleAction.performed += OnTogglePerformed;
            m_ToggleAction.Enable();
            m_CloseAction = new InputAction("ClosePhone", InputActionType.Button, "<Keyboard>/escape");
            m_CloseAction.AddBinding("<Gamepad>/buttonEast");
            m_CloseAction.performed += OnClosePerformed;
            m_CloseAction.Enable();
        }

        void OnDisable()
        {
            Close();
            m_MessagesTab.clicked -= ShowMessages;
            m_ContactsTab.clicked -= ShowContacts;
            if (m_DecreesTab != null)
                m_DecreesTab.clicked -= ShowDecrees;
            RegimeDirector.Changed -= MarkDirty;
            m_CloseButton.clicked -= Close;
            SalesDirector.MessageReceived -= OnMessageReceived;
            SalesDirector.DealResolved -= OnDealResolved;
            SetDirector(null);
            DisposeAction(ref m_ToggleAction, OnTogglePerformed);
            DisposeAction(ref m_CloseAction, OnClosePerformed);
        }

        static void DisposeAction(ref InputAction action, System.Action<InputAction.CallbackContext> handler)
        {
            if (action == null)
                return;
            action.performed -= handler;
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

        // ---------------------------------------------------------------- local texts (onboarding)

        struct LocalText
        {
            public string Sender;
            public string Text;
            public double Time;
        }

        static readonly System.Collections.Generic.List<LocalText> s_LocalTexts = new System.Collections.Generic.List<LocalText>();
        static readonly System.Collections.Generic.Queue<LocalText> s_PendingNotifications = new System.Collections.Generic.Queue<LocalText>();
        static readonly Color k_LocalTextColor = new Color(0.95f, 0.75f, 0.25f);

        /// <summary>A text that only this player gets (Big Ron's tips). It pops up like any other text.</summary>
        public static void PushLocalText(string sender, string text, double time)
        {
            var message = new LocalText { Sender = sender, Text = text, Time = time };
            s_LocalTexts.Add(message);
            s_PendingNotifications.Enqueue(message);
            Audio.GameAudio.PlayLocal(Audio.SoundId.TextPing);
        }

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
                s_LocalTexts.Clear();
                s_PendingNotifications.Clear();
                return;
            }

            if (s_PendingNotifications.Count > 0 && Time.unscaledTime >= m_NotificationUntil - k_NotificationSeconds + 2.5f)
            {
                var local = s_PendingNotifications.Dequeue();
                ShowNotification($"NEW TEXT · {local.Sender}", local.Text + "   (Tab)", false);
                m_NotificationUntil = Time.unscaledTime + k_NotificationSeconds + 3f; // tips are longer than orders
                m_Dirty = true;
            }
            SetVisible(m_Notification, Time.unscaledTime < m_NotificationUntil);
            if (Time.unscaledTime >= m_NextRefresh)
            {
                m_NextRefresh = Time.unscaledTime + 1f;
                RefreshDeals(director, state);
            }
            if (PanelState.IsOpenBy(this))
            {
                m_PhoneClock.text = SalesText.Clock(state.Now);
                if (m_Dirty)
                    RebuildPanel(director, state);
            }
        }

        // ---------------------------------------------------------------- open / close

        void OnTogglePerformed(InputAction.CallbackContext context)
        {
            if (PanelState.IsOpenBy(this))
            {
                Close();
                return;
            }
            if (m_Director == null || PanelState.IsOpen || !PanelState.TryOpen(this))
                return;
            SetVisible(m_Panel, true);
            m_Dirty = true;
        }

        void OnClosePerformed(InputAction.CallbackContext context)
        {
            if (PanelState.IsOpenBy(this))
                Close();
        }

        void Close()
        {
            SetVisible(m_Panel, false);
            PanelState.Close(this);
        }

        void ShowMessages()
        {
            m_Tab = Tab.Messages;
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

        // ---------------------------------------------------------------- notifications

        void OnMessageReceived(PhoneMessage message)
        {
            var director = SalesDirector.Instance;
            var state = GameState.Instance;
            if (director == null || state == null)
                return;
            var customer = director.Roster.Get(message.CustomerIndex);
            var title = customer != null ? $"NEW TEXT · {customer.DisplayName}" : "NEW TEXT";
            var bad = message.Kind == MessageKind.Missed || message.Kind == MessageKind.Spooked || message.Kind == MessageKind.Ignored;
            ShowNotification(title, SalesText.MessageLine(message, director.Roster, director, state.Catalog) + "   (Tab)", bad);
            m_Dirty = true;
        }

        void OnDealResolved(DealResult result, int payment, int tip)
        {
            if (result == DealResult.Ok)
                ShowNotification("DEAL DONE", tip > 0 ? $"+${payment} dirty cash (incl. ${tip} freshness tip)" : $"+${payment} dirty cash", false);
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

        // ---------------------------------------------------------------- HUD deals list

        void RefreshDeals(SalesDirector director, GameState state)
        {
            m_DealsList.Clear();
            var now = state.Now;
            var any = false;
            for (var i = 0; i < director.OrderCount; i++)
            {
                var order = director.GetOrderAt(i);
                if (order.State != OrderState.Accepted)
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

        // ---------------------------------------------------------------- phone content

        void RebuildPanel(SalesDirector director, GameState state)
        {
            m_Dirty = false;
            m_MessagesTab.EnableInClassList("phone-tab--active", m_Tab == Tab.Messages);
            m_ContactsTab.EnableInClassList("phone-tab--active", m_Tab == Tab.Contacts);
            if (m_DecreesTab != null)
                m_DecreesTab.EnableInClassList("phone-tab--active", m_Tab == Tab.Decrees);
            var scroll = m_Scroll.scrollOffset;
            m_Scroll.Clear();
            if (m_Tab == Tab.Messages)
                BuildMessages(director, state);
            else if (m_Tab == Tab.Contacts)
                BuildContacts(director);
            else
                BuildDecrees(state);
            m_Scroll.scrollOffset = scroll;
        }

        void BuildMessages(SalesDirector director, GameState state)
        {
            if (director.MessageCount == 0 && s_LocalTexts.Count == 0)
            {
                AddEmpty("No texts yet. Your customers are still waking up.");
                return;
            }
            // Newest first, the local tips merged in by time.
            var local = s_LocalTexts.Count - 1;
            for (var i = director.MessageCount - 1; i >= -1; i--)
            {
                var nextTime = i >= 0 ? director.GetMessageAt(i).Time : double.NegativeInfinity;
                while (local >= 0 && s_LocalTexts[local].Time >= nextTime)
                    AddLocalText(s_LocalTexts[local--]);
                if (i < 0)
                    break;
                var message = director.GetMessageAt(i);
                var customer = director.Roster.Get(message.CustomerIndex);
                if (customer == null)
                    continue;

                var box = new VisualElement();
                box.AddToClassList("message");
                box.style.borderLeftColor = customer.Color;
                var head = new VisualElement();
                head.AddToClassList("message-head");
                var name = new Label(customer.DisplayName);
                name.AddToClassList("message-name");
                name.style.color = Color.Lerp(customer.Color, Color.white, 0.35f);
                var time = new Label($"Day {GameClock.DayNumber(message.Time)}, {SalesText.Clock(message.Time)}");
                time.AddToClassList("message-time");
                head.Add(name);
                head.Add(time);
                box.Add(head);
                var text = new Label(SalesText.MessageLine(message, director.Roster, director, state.Catalog));
                text.AddToClassList("message-text");
                box.Add(text);

                if (message.Kind == MessageKind.OrderRequest && director.TryGetOrder(message.OrderId, out var order))
                    AddOrderControls(box, director, order);
                m_Scroll.Add(box);
            }
        }

        void AddLocalText(LocalText message)
        {
            var box = new VisualElement();
            box.AddToClassList("message");
            box.style.borderLeftColor = k_LocalTextColor;
            var head = new VisualElement();
            head.AddToClassList("message-head");
            var name = new Label(message.Sender);
            name.AddToClassList("message-name");
            name.style.color = k_LocalTextColor;
            var time = new Label($"Day {GameClock.DayNumber(message.Time)}, {SalesText.Clock(message.Time)}");
            time.AddToClassList("message-time");
            head.Add(name);
            head.Add(time);
            box.Add(head);
            var text = new Label(message.Text);
            text.AddToClassList("message-text");
            box.Add(text);
            m_Scroll.Add(box);
        }

        void AddOrderControls(VisualElement box, SalesDirector director, Order order)
        {
            var status = new Label();
            status.AddToClassList("order-status");
            switch (order.State)
            {
                case OrderState.Pending:
                    status.text = order.Countered ? $"Offer: ${order.Price}. No more haggling." : $"Offer: ${order.Price}";
                    box.Add(status);
                    var buttons = new VisualElement();
                    buttons.AddToClassList("order-buttons");
                    buttons.Add(OrderButton("ACCEPT", "order-button--accept", () => director.RequestResponse(order.Id, OrderResponse.Accept), true));
                    buttons.Add(OrderButton("+10%", null, () => director.RequestResponse(order.Id, OrderResponse.Counter10), !order.Countered));
                    buttons.Add(OrderButton("+25%", null, () => director.RequestResponse(order.Id, OrderResponse.Counter25), !order.Countered));
                    buttons.Add(OrderButton("DECLINE", "order-button--decline", () => director.RequestResponse(order.Id, OrderResponse.Decline), true));
                    box.Add(buttons);
                    return;
                case OrderState.Accepted:
                    status.text = $"ON · ${order.Price} · {director.SpotName(order)} · {SalesText.Window(order)}";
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
            box.Add(status);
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
                var label = new Label($"Loyalty {state.Loyalty} · {state.Deals} deals");
                label.AddToClassList("loyalty-label");
                row.Add(label);
                box.Add(row);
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
                var bio = new Label("Keep your customers happy and they'll pass your number on.");
                bio.AddToClassList("contact-bio");
                box.Add(bio);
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
            var next = new Label($"Next decree: end of day {regime.NextDecreeDay(day)} (decrees in force: {regime.ActiveCount}/{(regime.Settings != null ? regime.Settings.MaxActive : 3)})");
            next.AddToClassList("message-time");
            m_Scroll.Add(next);
            var decrees = regime.ActiveDecrees();
            if (decrees.Count == 0)
            {
                AddEmpty("No decrees yet. The Chancellor is watching what you do.");
                return;
            }
            var normalCurfew = DayDirector.Instance != null && DayDirector.Instance.Settings != null ? DayDirector.Instance.Settings.CurfewHour : 21f;
            for (var i = decrees.Count - 1; i >= 0; i--)
            {
                var decree = decrees[i];
                var box = new VisualElement();
                box.AddToClassList("contact");
                box.style.borderLeftColor = new Color(0.45f, 0.75f, 0.35f);
                var name = new Label(decree.DisplayName + (i == 0 && decrees.Count >= (regime.Settings != null ? regime.Settings.MaxActive : 3) ? "   (expires next)" : string.Empty));
                name.AddToClassList("contact-name");
                box.Add(name);
                var effects = new Label("· " + string.Join("\n· ", RegimeModifiers.Describe(decree, normalCurfew)));
                effects.AddToClassList("contact-bio");
                box.Add(effects);
                m_Scroll.Add(box);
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
