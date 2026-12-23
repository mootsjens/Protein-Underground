using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Interaction;
using ProteinUnderground.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ProteinUnderground.UI
{
    /// <summary>
    /// In-game HUD (clock, team cash, backpack bar, interact prompt) and
    /// the backpack/storage transfer panel (shops have their own screen, <see cref="ShopScreen"/>). Display only: every change is a
    /// request to the host.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class GameplayUIController : MonoBehaviour
    {
        const string k_Hidden = "hidden";
        const string k_Spoiled = "slot--spoiled";
        const string k_Disguised = "slot--disguised";
        const string k_Over = "slot--over";
        const string k_Risky = "slot--risky";
        const float k_ToastSeconds = 4f;

        /// <summary>True while a gameplay panel is open, or on the frame one was closed with Escape.</summary>
        public static bool BlocksPause => PanelState.BlocksPause;

        EmoteWheel m_Emotes;
        VisualElement m_Hud, m_BackpackBar, m_StoragePanel, m_StorageLeft, m_StorageRight;
        Label m_Clock, m_Cash, m_Clean, m_Prompt, m_Toast, m_StorageMessage, m_StorageRightTitle;
        Button m_StorageClose;

        readonly List<VisualElement> m_MiniSlots = new List<VisualElement>();
        readonly List<Button> m_LeftButtons = new List<Button>();
        readonly List<Button> m_RightButtons = new List<Button>();

        InventoryContainer m_Storage;
        InputAction m_CloseAction;
        float m_ToastUntil;
        int m_LastDay = -1;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            m_Hud = root.Q("gameplayHud");
            m_Emotes = new EmoteWheel();
            root.Add(m_Emotes);
            m_BackpackBar = root.Q("backpackBar");
            m_Clock = root.Q<Label>("clockLabel");
            m_Cash = root.Q<Label>("cashLabel");
            m_Clean = root.Q<Label>("cleanLabel");
            m_Prompt = root.Q<Label>("promptLabel");
            m_Toast = root.Q<Label>("toastLabel");

            m_StoragePanel = root.Q("storagePanel");
            m_StorageLeft = root.Q("storageLeft");
            m_StorageRight = root.Q("storageRight");
            m_StorageRightTitle = root.Q<Label>("storageRightTitle");
            m_StorageMessage = root.Q<Label>("storageMessage");
            m_StorageClose = root.Q<Button>("storageCloseButton");

            m_StorageClose.clicked += ClosePanels;
            StorageInteractable.OpenRequested += OpenStorage;

            m_CloseAction = new InputAction("ClosePanel", InputActionType.Button, "<Keyboard>/escape");
            m_CloseAction.AddBinding("<Gamepad>/buttonEast");
            m_CloseAction.performed += OnClosePerformed;
            m_CloseAction.Enable();
        }

        void OnDisable()
        {
            m_Emotes.Close();
            m_Emotes.RemoveFromHierarchy();
            ClosePanels();
            m_StorageClose.clicked -= ClosePanels;
            StorageInteractable.OpenRequested -= OpenStorage;
            if (m_CloseAction != null)
            {
                m_CloseAction.performed -= OnClosePerformed;
                m_CloseAction.Disable();
                m_CloseAction.Dispose();
                m_CloseAction = null;
            }
        }

        void Update()
        {
            var state = GameState.Instance;
            var inGame = FirstPersonController.Local != null && state != null && state.IsSpawned;
            SetVisible(m_Hud, inGame);
            m_Emotes.Tick(inGame ? FirstPersonController.Local : null);
            if (!inGame)
            {
                if (PanelState.IsOpenBy(this))
                    ClosePanels();
                m_LastDay = -1;
                return;
            }

            // The officers are going through it: the lid's shut until they've left (0.1.30).
            if (m_Storage != null && Raids.RaidDirector.Blocks(m_Storage))
                ClosePanels();

            var now = state.Now;
            m_Clock.text = $"{GameClock.Weekday((int)System.Math.Floor(now))}  ·  {GameClock.Format(now)}";
            m_Cash.text = $"${state.Cash}";
            if (m_Clean != null)
                m_Clean.text = $"${state.Clean}";

            var day = state.Day;
            if (m_LastDay > 0 && day != m_LastDay)
                ShowToast($"Day {day}. Remember: STAY WEAK. STAY COMPLIANT.");
            m_LastDay = day;

            var prompt = PanelState.IsOpen ? string.Empty : PlayerInteractor.CurrentPrompt;
            m_Prompt.text = prompt;
            SetVisible(m_Prompt, !string.IsNullOrEmpty(prompt));
            SetVisible(m_Toast, Time.unscaledTime < m_ToastUntil);

            RefreshBackpackBar(state, now);

            if (m_Storage != null)
            {
                // A dealer can be stopped, or walk off, with the bag.
                if (!m_Storage.IsSpawned || InventoryContainer.LocalBackpack == null || m_Storage.Kind == ContainerKind.Dealer
                    && (!Runners.RunnerDirector.BagOpen(m_Storage)
                        || Vector3.Distance(m_Storage.transform.position, InventoryContainer.LocalBackpack.transform.position) > 5f))
                    ClosePanels();
                else
                    RefreshStorage(state, now);
            }
        }

        // ---------- HUD ----------

        void RefreshBackpackBar(GameState state, double now)
        {
            var backpack = InventoryContainer.LocalBackpack;
            var capacity = backpack != null ? backpack.Capacity : 0;
            var usable = backpack != null ? backpack.UsableSlots : 0;
            while (m_MiniSlots.Count < capacity)
            {
                var slot = new VisualElement { pickingMode = PickingMode.Ignore };
                slot.AddToClassList("mini-slot");
                slot.Add(new Label { name = "name", pickingMode = PickingMode.Ignore });
                slot.Q<Label>("name").AddToClassList("mini-slot__name");
                slot.Add(new Label { name = "qty", pickingMode = PickingMode.Ignore });
                slot.Q<Label>("qty").AddToClassList("mini-slot__qty");
                slot.Add(new Label { name = "tag", pickingMode = PickingMode.Ignore });
                slot.Q<Label>("tag").AddToClassList("mini-slot__tag");
                m_BackpackBar.Add(slot);
                m_MiniSlots.Add(slot);
            }
            for (var i = 0; i < m_MiniSlots.Count; i++)
            {
                var slot = m_MiniSlots[i];
                slot.EnableInClassList("mini-slot--held", FirstPersonController.Local && FirstPersonController.Local.HeldSlot == i);
                var stack = i < capacity ? backpack.Get(i) : ItemStack.Empty;
                // Locked slots (the extra ones a Toned player gets) only show while something is still in them.
                var locked = i >= usable;
                SetVisible(slot, i < capacity && (!locked || !stack.IsEmpty));
                if (i >= capacity)
                    continue;
                slot.EnableInClassList(k_Over, locked && !stack.IsEmpty);
                var product = stack.IsEmpty ? null : state.Catalog.Get(stack.ProductIndex);
                var spoiled = Spoilage.IsSpoiled(stack, now);
                var cover = product != null ? CoverOf(stack) : null;
                slot.EnableInClassList(k_Spoiled, spoiled);
                slot.EnableInClassList(k_Disguised, cover != null);
                var wrapperOf = product != null ? WrapperCover(product) : null;
                var risky = product != null && !spoiled && cover == null && product.IsContraband;
                slot.EnableInClassList(k_Risky, risky);
                slot.Q<Label>("name").text = product == null ? string.Empty : spoiled ? "Spoiled" : cover != null ? cover.Short : wrapperOf != null ? wrapperOf.Short
                    : Powder.BlendDirector.IsHomemade(product) ? "Powder" : product.DisplayName; // a brand is too long for the slot
                slot.Q<Label>("tag").text = product == null || spoiled ? string.Empty
                    : cover != null ? $"({(Powder.BlendDirector.IsHomemade(product) ? "powder" : product.DisplayName.ToLowerInvariant())}) {stack.PackQuality}"
                    : wrapperOf != null ? (product == wrapperOf.StoreWrapper ? (wrapperOf.NeedsPouring ? "rinsed" : "store") : "empty")
                    : ToPour(product) != null ? "pour out"
                    : risky ? "RISKY" : string.Empty;
                slot.Q<Label>("qty").text = product == null ? string.Empty : stack.Quantity.ToString();
                slot.style.borderBottomColor = product != null && !spoiled ? product.UiColor : new StyleColor(StyleKeyword.Null);
            }
        }

        void ShowToast(string text)
        {
            m_Toast.text = text;
            m_ToastUntil = Time.unscaledTime + k_ToastSeconds;
        }

        // ---------- storage ----------

        void OpenStorage(InventoryContainer container)
        {
            if (PanelState.IsOpen || container == null || InventoryContainer.LocalBackpack == null)
                return;
            if (Raids.RaidDirector.Blocks(container))
            {
                var law = FindAnyObjectByType<LawHudController>();
                if (law != null)
                    law.Push("\"Hands where I can see them!\" Not while they're searching.", true);
                return;
            }
            m_Storage = container;
            m_StorageRightTitle.text = container.DisplayName.ToUpperInvariant();
            m_StorageMessage.text = string.Empty;
            if (container.Kind == ContainerKind.Stash && container.TryGetComponent<Raids.HideoutStash>(out var stash))
                m_StorageMessage.text = stash.Hint(Raids.RaidDirector.Instance != null ? Raids.RaidDirector.Instance.Settings : Raids.RaidSettings.Fallback);
            if (container.Kind == ContainerKind.Dealer)
                m_StorageMessage.text = "They sell whatever you put in here, packed or not. Packed is safer.";
            m_StorageLeft.Clear();
            m_StorageRight.Clear();
            m_LeftButtons.Clear();
            m_RightButtons.Clear();
            SetPanelOpen(m_StoragePanel);
        }

        void RefreshStorage(GameState state, double now)
        {
            var backpack = InventoryContainer.LocalBackpack;
            EnsureSlotButtons(m_StorageLeft, m_LeftButtons, backpack.Capacity, true);
            EnsureSlotButtons(m_StorageRight, m_RightButtons, m_Storage.Capacity, false);
            var usable = backpack.UsableSlots;
            for (var i = 0; i < m_LeftButtons.Count; i++)
            {
                var button = m_LeftButtons[i];
                var stack = backpack.Get(i);
                ApplySlot(button, stack, backpack.SpoilRate, state, now);
                var locked = i >= usable;
                button.EnableInClassList(k_Over, locked && !stack.IsEmpty);
                SetVisible(button, !locked || !stack.IsEmpty);
                if (locked && !stack.IsEmpty)
                    button.text += "\nNO ROOM";
            }
            for (var i = 0; i < m_RightButtons.Count; i++)
                ApplySlot(m_RightButtons[i], m_Storage.Get(i), m_Storage.SpoilRate, state, now);
        }

        void EnsureSlotButtons(VisualElement parent, List<Button> buttons, int count, bool fromBackpack)
        {
            if (buttons.Count == count)
                return;
            parent.Clear();
            buttons.Clear();
            for (var i = 0; i < count; i++)
            {
                var index = i;
                var button = new Button(() => OnSlotClicked(fromBackpack, index));
                button.AddToClassList("store-slot");
                parent.Add(button);
                buttons.Add(button);
            }
        }

        static void ApplySlot(Button button, ItemStack stack, float rate, GameState state, double now)
        {
            var product = stack.IsEmpty ? null : state.Catalog.Get(stack.ProductIndex);
            var spoiled = Spoilage.IsSpoiled(stack, now);
            button.EnableInClassList("store-slot--empty", product == null);
            button.EnableInClassList(k_Spoiled, spoiled);
            button.EnableInClassList(k_Disguised, false);
            button.EnableInClassList(k_Risky, false);
            if (product == null)
            {
                button.text = "empty";
                button.style.borderLeftColor = new StyleColor(StyleKeyword.Null);
                return;
            }
            var units = product.FormatQuantity(stack.Quantity);
            if (spoiled)
            {
                button.text = $"{product.SpoiledName}\n{units}";
                button.style.borderLeftColor = new StyleColor(StyleKeyword.Null);
                return;
            }
            var realDaysLeft = stack.SpoilAt - now;
            var cover = CoverOf(stack);
            button.EnableInClassList(k_Disguised, cover != null);
            var wrapperOf = WrapperCover(product);
            if (wrapperOf != null)
            {
                var forWhat = wrapperOf.Product != null ? wrapperOf.Product.DisplayName.ToLowerInvariant() : "goods";
                var bonus = Law.DisguiseDirector.Instance != null ? Law.DisguiseDirector.Instance.StorePackBonus : 0;
                button.text = product == wrapperOf.StoreWrapper
                    ? $"{product.DisplayName}\n{units}"
                    : $"Empty {wrapperOf.PluralName}\n{units}";
                button.style.borderLeftColor = product.UiColor;
                return;
            }
            if (ToPour(product) != null)
            {
                button.text = $"{product.DisplayName}\n{units}";
                button.style.borderLeftColor = product.UiColor;
                return;
            }
            var risky = cover == null && product.IsContraband;
            button.EnableInClassList(k_Risky, risky);
            var name = cover != null ? $"{cover.DisplayName} ({product.SaleName})" : product.SaleName;
            var note = cover != null ? $"\npacked: {PackGrade(stack.PackQuality)}" : risky ? "\nNOT PACKED" : string.Empty;
            var powder = Powder.BlendDirector.IsMade(product) && Powder.BlendDirector.Instance.Settings != null
                ? $"{Powder.BlendRules.GradeFor(stack.Grade, Powder.BlendDirector.Instance.Settings).Name.ToLowerInvariant()} ({stack.Grade}/100){(stack.Dust > 0 ? $"\nPINK: {Sales.DustRules.DoseName(stack.Dust)}" : string.Empty)}{(stack.Extra > 0 ? $"\nwith {Powder.AdditiveRules.Name(stack.Extra, Powder.BlendDirector.Instance.Settings)}" : string.Empty)}" : null;
            button.text = $"{name}\n{units}\n{powder ?? $"spoils in {FormatDuration(realDaysLeft)}"}{note}";
            button.style.borderLeftColor = product.UiColor;
        }

        static string PackGrade(int quality)
        {
            var settings = Law.DisguiseDirector.Instance != null ? Law.DisguiseDirector.Instance.PackingSettings : null;
            return settings != null ? $"{Law.PackingRules.GradeFor(quality, settings).Name} ({quality}/100)" : $"{quality}/100";
        }

        static Law.CoverDefinition CoverOf(ItemStack stack)
        {
            var disguises = Law.DisguiseDirector.Instance;
            return stack.IsDisguised && disguises != null ? disguises.GetCover(stack.CoverIndex) : null;
        }

        /// <summary>The cover whose empty wrapper this product is (tofu boxes, oat-milk cartons), or null.</summary>
        static Law.CoverDefinition WrapperCover(ProductDefinition product) =>
            Law.DisguiseDirector.Instance != null ? Law.DisguiseDirector.Instance.CoverOfWrapper(product) : null;

        /// <summary>The cover whose grocery this is, while it still has to be poured out (oat milk), or null.</summary>
        static Law.CoverDefinition ToPour(ProductDefinition product) =>
            Law.DisguiseDirector.Instance != null ? Law.DisguiseDirector.Instance.CoverToPour(product) : null;

        /// <summary>Game time left, in days and hours.</summary>
        static string FormatDuration(double days)
        {
            var hours = (int)System.Math.Ceiling(days * 24);
            return hours >= 24 ? $"{hours / 24}d {hours % 24}h" : $"{hours}h";
        }

        void OnSlotClicked(bool fromBackpack, int index)
        {
            var backpack = InventoryContainer.LocalBackpack;
            var state = GameState.Instance;
            if (backpack == null || m_Storage == null || state == null)
                return;
            var source = fromBackpack ? backpack : m_Storage;
            var target = fromBackpack ? m_Storage : backpack;
            var stack = source.Get(index);
            if (stack.IsEmpty)
                return;
            if (Spoilage.IsSpoiled(stack, state.Now))
            {
                source.RequestDiscard(index);
                m_StorageMessage.text = "Into the bin. The regime would be proud.";
                return;
            }
            if (!target.Accepts(stack))
            {
                var refused = state.Catalog.Get(stack.ProductIndex);
                m_StorageMessage.text = ToPour(refused) != null
                    ? $"Pour the {refused.DisplayName.ToLowerInvariant()} out at a sink first."
                    : $"Only packaging goes on the {target.DisplayName.ToLowerInvariant()}.";
                return;
            }
            var probe = target.Snapshot();
            var spoilAt = Spoilage.Rebase(stack.SpoilAt, state.Now, source.SpoilRate, target.SpoilRate);
            if (!InventoryRules.CanAdd(probe, stack.ProductIndex, stack.Quantity, spoilAt, state.Now, state.Catalog, target.UsableSlots))
            {
                m_StorageMessage.text = $"No room in the {target.DisplayName.ToLowerInvariant()}.";
                return;
            }
            source.RequestMoveTo(index, target);
        }

        // ---------- panels ----------

        void SetPanelOpen(VisualElement panel)
        {
            PanelState.TryOpen(this);
            SetVisible(panel, true);
        }

        void ClosePanels()
        {
            m_Storage = null;
            SetVisible(m_StoragePanel, false);
            PanelState.Close(this);
        }

        void OnClosePerformed(InputAction.CallbackContext context)
        {
            if (PanelState.IsOpenBy(this))
                ClosePanels();
        }

        static void SetVisible(VisualElement element, bool visible)
        {
            if (element != null)
                element.EnableInClassList(k_Hidden, !visible);
        }
    }
}
