using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Sales;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProteinUnderground.UI
{
    /// <summary>
    /// The handover: your bag on the left, the buyer's on the right. Drag goods across (or click a stack to pass one unit; on a
    /// gamepad, select it) until they have everything agreed, and the sale goes to the host. While this is open the host counts you
    /// as dealing: an officer who sees it gets suspicious fast. Built in code inside the offer panel's document.
    /// </summary>
    public sealed class HandoverView
    {
        const string k_Hidden = "hidden";
        const float k_DragStart = 8f;
        const float k_Reach = 5f;

        readonly object m_Owner;
        readonly VisualElement m_Root, m_Panel, m_Mine, m_Theirs, m_TheirBag;
        readonly Label m_Title, m_Needs, m_Line;
        readonly Button m_Cancel;

        HandoverRequest m_Request;
        HandoverRules m_Rules;
        ItemStack[] m_Bag;

        // Dragging: the slot being dragged, where the press started, and the ghost that follows the pointer.
        int m_DragSlot = -1;
        Vector2 m_PressAt;
        bool m_Dragging;
        Label m_Ghost;

        public bool IsOpen => m_Request != null;

        public HandoverView(VisualElement root, object owner)
        {
            m_Root = root;
            m_Owner = owner;
            m_Panel = new VisualElement();
            m_Panel.AddToClassList("menu-backdrop");
            m_Panel.AddToClassList("offer-backdrop");
            m_Panel.AddToClassList(k_Hidden);
            var box = new VisualElement();
            box.AddToClassList("offer");
            box.AddToClassList("handover");
            m_Panel.Add(box);

            m_Title = new Label();
            m_Title.AddToClassList("offer-title");
            box.Add(m_Title);
            m_Needs = new Label();
            m_Needs.AddToClassList("offer-info");
            box.Add(m_Needs);

            var bags = new VisualElement();
            bags.AddToClassList("handover-bags");
            box.Add(bags);
            m_Mine = Bag(bags, "YOUR BAG  (drag across, or click for one)");
            m_Theirs = Bag(bags, "THEIR BAG  (click to take one back)");
            m_TheirBag = m_Theirs.parent;
            m_TheirBag.AddToClassList("handover-bag--theirs");

            m_Line = new Label();
            m_Line.AddToClassList("offer-info");
            box.Add(m_Line);
            var actions = new VisualElement();
            actions.AddToClassList("offer-row");
            actions.AddToClassList("offer-actions");
            m_Cancel = new Button(Cancel) { text = "NEVER MIND (Esc)" };
            m_Cancel.AddToClassList("game-button");
            m_Cancel.AddToClassList("game-button--secondary");
            actions.Add(m_Cancel);
            box.Add(actions);

            m_Root.Add(m_Panel);
            m_Root.RegisterCallback<PointerMoveEvent>(OnPointerMove);
            m_Root.RegisterCallback<PointerUpEvent>(OnPointerUp);
        }

        static VisualElement Bag(VisualElement parent, string heading)
        {
            var bag = new VisualElement();
            bag.AddToClassList("handover-bag");
            var label = new Label(heading);
            label.AddToClassList("offer-heading");
            bag.Add(label);
            var items = new VisualElement();
            items.AddToClassList("handover-items");
            bag.Add(items);
            parent.Add(bag);
            return items;
        }

        public bool Open(HandoverRequest request)
        {
            var backpack = InventoryContainer.LocalBackpack;
            var director = SalesDirector.Instance;
            if (request == null || backpack == null || director == null || IsOpen || !PanelState.TryOpen(m_Owner))
                return false;
            m_Request = request;
            m_Bag = backpack.Snapshot();
            m_Rules = new HandoverRules(request.Needs, m_Bag.Length);
            m_Title.text = $"HAND IT TO {request.BuyerName.ToUpperInvariant()}";
            m_Line.text = "Quick. Anyone watching?";
            m_Panel.RemoveFromClassList(k_Hidden);
            director.RequestHandover(true);
            Rebuild();
            return true;
        }

        public void Cancel() => Close(false);

        void Close(bool done)
        {
            if (!IsOpen)
                return;
            var request = m_Request;
            m_Request = null;
            m_DragSlot = -1;
            EndDrag();
            m_Panel.AddToClassList(k_Hidden);
            PanelState.Close(m_Owner);
            if (done)
            {
                for (int i = 0; i < m_Bag.Length; i++)
                {
                    if (m_Rules.GivenFrom(i) <= 0) continue;
                    Player.FirstPersonController.Local?.HandOver(m_Bag[i]);
                    break;
                }
                request.Done?.Invoke();
            } // the host ends the handover when it settles the sale
            else
                SalesDirector.Instance?.RequestHandover(false);
        }

        /// <summary>Every frame while open: the buyer walked off, or you did.</summary>
        public void Update()
        {
            if (!IsOpen)
                return;
            var me = Player.FirstPersonController.Local;
            if (me == null || m_Request.Buyer == null || Vector3.Distance(me.transform.position, m_Request.Buyer.transform.position) > k_Reach)
            {
                Close(false);
                PhoneController.Toast("NO SALE", "They walked off. Get closer.", true);
            }
        }

        void Rebuild()
        {
            var state = GameState.Instance;
            if (state == null)
                return;
            var catalog = state.Catalog;
            var now = state.Now;
            m_Mine.Clear();
            m_Theirs.Clear();
            for (var slot = 0; slot < m_Bag.Length; slot++)
            {
                var stack = m_Bag[slot];
                if (stack.IsEmpty)
                    continue;
                var product = catalog.Get(stack.ProductIndex);
                var given = m_Rules.GivenFrom(slot);
                var left = stack.Quantity - given;
                var spoiled = Spoilage.IsSpoiled(stack, now);
                if (left > 0)
                    m_Mine.Add(Item(product, left, spoiled, slot, mine: true));
                if (given > 0)
                    m_Theirs.Add(Item(product, given, false, slot, mine: false));
            }

            var needs = new List<string>();
            foreach (var need in m_Rules.Needs)
            {
                var product = catalog.Get(need.ProductIndex);
                var have = m_Rules.Given(need.ProductIndex, m_Bag);
                var name = product != null ? product.FormatAmount(need.Quantity) : $"{need.Quantity} units";
                needs.Add($"{(have >= need.Quantity ? "✓" : "•")} {name} ({have}/{need.Quantity})");
            }
            m_Needs.text = "They're getting: " + string.Join("   ", needs);
        }

        VisualElement Item(ProductDefinition product, int units, bool spoiled, int slot, bool mine)
        {
            var name = product != null ? (spoiled ? product.SpoiledName : product.SaleName) : "?";
            var item = new Label($"{name}  ×{units}") { focusable = true };
            item.AddToClassList("handover-item");
            if (product != null)
                item.style.borderLeftColor = product.UiColor;
            if (spoiled)
                item.AddToClassList("handover-item--spoiled");
            if (mine)
            {
                item.RegisterCallback<PointerDownEvent>(e =>
                {
                    m_DragSlot = slot;
                    m_PressAt = e.position;
                    m_Dragging = false;
                });
                item.RegisterCallback<NavigationSubmitEvent>(_ => GiveFrom(slot, 1));
            }
            else
            {
                item.RegisterCallback<PointerUpEvent>(_ => TakeBack(slot));
                item.RegisterCallback<NavigationSubmitEvent>(_ => TakeBack(slot));
            }
            return item;
        }

        void OnPointerMove(PointerMoveEvent e)
        {
            if (!IsOpen || m_DragSlot < 0)
                return;
            if (!m_Dragging && Vector2.Distance(m_PressAt, e.position) > k_DragStart)
            {
                m_Dragging = true;
                var product = GameState.Instance != null ? GameState.Instance.Catalog.Get(m_Bag[m_DragSlot].ProductIndex) : null;
                m_Ghost = new Label(product != null ? product.SaleName : "?") { pickingMode = PickingMode.Ignore };
                m_Ghost.AddToClassList("handover-item");
                m_Ghost.AddToClassList("handover-ghost");
                m_Root.Add(m_Ghost);
            }
            if (m_Ghost != null)
            {
                var local = m_Root.WorldToLocal(e.position);
                m_Ghost.style.left = local.x + 6f;
                m_Ghost.style.top = local.y + 6f;
            }
        }

        void OnPointerUp(PointerUpEvent e)
        {
            if (!IsOpen || m_DragSlot < 0)
                return;
            var slot = m_DragSlot;
            var dragged = m_Dragging;
            m_DragSlot = -1;
            EndDrag();
            if (!dragged)
                GiveFrom(slot, 1); // a click passes one unit
            else if (m_TheirBag.worldBound.Contains(e.position))
                GiveFrom(slot, int.MaxValue); // a drag passes the stack, as much of it as they're getting
        }

        void EndDrag()
        {
            m_Dragging = false;
            m_Ghost?.RemoveFromHierarchy();
            m_Ghost = null;
        }

        void GiveFrom(int slot, int units)
        {
            var now = GameState.Instance != null ? GameState.Instance.Now : 0;
            switch (m_Rules.Give(m_Bag, slot, units, now, out _))
            {
                case GiveResult.Given:
                    Audio.GameAudio.PlayLocal(Audio.SoundId.CashOut);
                    m_Line.text = m_Rules.IsComplete(m_Bag) ? "Got it. Pleasure." : "Keep going...";
                    break;
                case GiveResult.NotWanted:
                    m_Line.text = $"\"That's not what we agreed on.\"";
                    break;
                case GiveResult.Enough:
                    m_Line.text = $"\"I've got enough of that, thanks.\"";
                    break;
                default:
                    m_Line.text = Spoilage.IsSpoiled(m_Bag[Mathf.Clamp(slot, 0, m_Bag.Length - 1)], now) ? "\"That's gone off. Not touching it.\"" : string.Empty;
                    break;
            }
            Rebuild();
            if (m_Rules.IsComplete(m_Bag))
                Close(true);
        }

        void TakeBack(int slot)
        {
            if (m_Rules.TakeBack(slot))
            {
                m_Line.text = "\"Changed your mind?\"";
                Rebuild();
            }
        }
    }
}
