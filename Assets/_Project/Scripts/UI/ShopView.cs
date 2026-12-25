using System;
using System.Collections.Generic;
using ProteinUnderground.Economy;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProteinUnderground.UI
{
    /// <summary>What the shop screen needs to know about the player right now.</summary>
    public struct ShopPurse
    {
        public ItemStack[] Slots;
        /// <summary>What the crew can spend here: dirty cash at a black-market shop, its legal spending power at a legal one.</summary>
        public int Cash;
        /// <summary>A legal shop (the Cashless Wellness Act): NutriPay first, the rest in cash at the surcharge.</summary>
        public bool Legal;
        public int Clean;
        public int Dirty;
        public float Surcharge;
        /// <summary>The shopkeeper won't take this player's cash (too much heat): only NutriPay works.</summary>
        public bool CashRefused;
        public ProductCatalog Catalog;
        public double Now;
        public float SpoilRate;
        public int Usable;
    }

    /// <summary>
    /// The shop screen's elements and basket (0.1.29): a card per product, and a receipt with the total. It only shows things and
    /// reports clicks; <see cref="ShopScreen"/> connects it to the game.
    /// </summary>
    public class ShopView
    {
        const string k_Hidden = "hidden";
        const int k_Columns = 3;
        const float k_CardWidth = 262f, k_CardGap = 14f, k_Receipt = 326f, k_Sides = 62f; // like Shop.uss

        class Card
        {
            public VisualElement Root;
            public Label Stock, Price, Carried, Amount;
            public Button Less, More, Many;
        }

        readonly VisualElement m_Backdrop, m_Panel, m_Portrait, m_Shelves, m_Lines;
        readonly Label m_Name, m_Motto, m_Keeper, m_Line, m_Badge, m_Total, m_Cash, m_CashCaption, m_Room, m_Note;
        readonly Button m_Pay, m_Leave;
        readonly List<Card> m_Cards = new List<Card>();

        IShop m_Shop;
        ShopPurse m_Purse;
        List<ShopItem> m_Items = new List<ShopItem>();
        int[] m_Basket = new int[0];
        bool m_CanPay, m_Pending;

        public event Action<int[]> PayClicked;
        public event Action LeaveClicked;

        public ShopView(VisualElement root)
        {
            m_Backdrop = root.Q("shopBackdrop");
            m_Panel = root.Q("shop");
            m_Portrait = root.Q("shopPortrait");
            m_Shelves = root.Q("shopShelves");
            m_Lines = root.Q("receiptLines");
            m_Name = root.Q<Label>("shopName");
            m_Motto = root.Q<Label>("shopMotto");
            m_Keeper = root.Q<Label>("shopKeeper");
            m_Line = root.Q<Label>("shopLine");
            m_Badge = root.Q<Label>("shopBadge");
            m_Total = root.Q<Label>("receiptTotal");
            m_Cash = root.Q<Label>("receiptCash");
            m_CashCaption = root.Q<Label>("receiptCashCaption");
            m_Room = root.Q<Label>("receiptRoom");
            m_Note = root.Q<Label>("receiptNote");
            m_Pay = root.Q<Button>("shopPay");
            m_Leave = root.Q<Button>("shopLeave");
            m_Pay.clicked += Pay;
            m_Leave.clicked += () => LeaveClicked?.Invoke();

            var awning = root.Q("shopAwning");
            for (var i = 0; i < 18; i++)
            {
                var stripe = new VisualElement { pickingMode = PickingMode.Ignore };
                stripe.AddToClassList("shop-awning__stripe");
                stripe.EnableInClassList("shop-awning__stripe--accent", i % 2 == 0);
                awning.Add(stripe);
            }
        }

        public bool IsShown => m_Shop != null;

        /// <summary>The d-pad's ring round the focused button only helps without a mouse.</summary>
        public void ShowFocus(bool gamepad) => m_Panel.EnableInClassList("shop--pad", gamepad);

        public void Show(IShop shop, ShopPurse purse)
        {
            m_Shop = shop;
            m_Purse = purse;
            m_Pending = false;
            foreach (var theme in new[] { "coop", "farm", "truck", "lab", "boat" })
                m_Panel.EnableInClassList($"shop--{theme}", shop.Theme == theme);
            m_Name.text = shop.ShopName;
            m_Motto.text = shop.Motto;
            m_Keeper.text = shop.Keeper.ToUpperInvariant();
            m_Portrait.Clear();
            var face = ShopArt.ForKeeper(shop.Theme);
            face.AddToClassList("shop-portrait__face");
            m_Portrait.Add(face);

            m_Items = shop.Items();
            m_Basket = new int[m_Items.Count];
            Say(shop.Locked ?? shop.Greeting());
            BuildCards();
            Refresh(purse);
            m_Backdrop.RemoveFromClassList(k_Hidden);
            m_Panel.AddToClassList("shop--in");
        }

        public void Hide()
        {
            m_Shop = null;
            m_Backdrop.AddToClassList(k_Hidden);
            m_Panel.RemoveFromClassList("shop--in");
        }

        public void Say(string line) => m_Line.text = line;

        /// <summary>The host answered: an accepted basket is empty again.</summary>
        public void Resolved(bool bought, string line)
        {
            m_Pending = false;
            if (bought)
                Array.Clear(m_Basket, 0, m_Basket.Length);
            Say(line);
        }

        // ================================================================ the shelves

        void BuildCards()
        {
            m_Shelves.Clear();
            m_Cards.Clear();
            var columns = Mathf.Clamp(m_Items.Count, 2, k_Columns);
            m_Shelves.style.width = columns * (k_CardWidth + k_CardGap);
            m_Panel.style.width = columns * (k_CardWidth + k_CardGap) + k_Receipt + k_Sides; // a set width, or the wrapped text measures wrong
            m_Panel.EnableInClassList("shop--small", m_Items.Count <= k_Columns);
            VisualElement row = null;
            string section = null;
            for (var i = 0; i < m_Items.Count; i++)
            {
                var item = m_Items[i];
                if (row == null || item.Section != section)
                {
                    section = item.Section;
                    m_Shelves.Add(Text(section, "shop-section"));
                    row = Element("shop-row");
                    m_Shelves.Add(row);
                }
                row.Add(BuildCard(i, item));
            }
        }

        VisualElement BuildCard(int index, ShopItem item)
        {
            var card = new Card { Root = Element("card") };
            card.Root.style.width = k_CardWidth;
            var picture = Element("card-picture");
            var art = ShopArt.ForProduct(item.Product);
            art.AddToClassList("card-picture__art");
            picture.Add(art);
            picture.Add(card.Stock = Text(string.Empty, "card-stock"));
            picture.Add(card.Carried = Text(string.Empty, "card-carried"));
            card.Root.Add(picture);

            var body = Element("card-body");
            body.Add(Text(item.Product.DisplayName, "card-name"));
            body.Add(Text(item.Line, "card-line"));
            body.Add(card.Price = Text(string.Empty, "card-price"));
            var steps = Element("card-steps");
            steps.Add(card.Less = Step("−", () => Change(index, -1)));
            steps.Add(card.Amount = Text("0", "card-amount"));
            steps.Add(card.More = Step(item.PackSize > 1 ? $"+{item.PackSize}" : "+", () => Change(index, 1)));
            steps.Add(card.Many = Step(item.PackSize > 1 ? $"+{item.PackSize * 2}" : "+5", () => Change(index, item.PackSize > 1 ? 2 : 5)));
            body.Add(steps);
            card.Root.Add(body);
            m_Cards.Add(card);
            return card.Root;
        }

        static Button Step(string text, Action clicked)
        {
            var button = new Button(clicked) { text = text };
            button.AddToClassList("card-step");
            return button;
        }

        // ================================================================ the basket

        /// <summary>Adds packs to the basket, as far as the stock goes.</summary>
        public void Change(int index, int packs)
        {
            if (m_Shop == null || m_Pending || m_Shop.Locked != null || index < 0 || index >= m_Basket.Length)
                return;
            m_Basket[index] = Mathf.Clamp(m_Basket[index] + packs, 0, m_Items[index].MaxPacks);
            Refresh(m_Purse);
        }

        public void Pay()
        {
            if (!m_CanPay || m_Pending)
                return;
            m_Pending = true;
            PayClicked?.Invoke((int[])m_Basket.Clone());
            Refresh(m_Purse);
        }

        public void Refresh(ShopPurse purse)
        {
            if (m_Shop == null)
                return;
            m_Purse = purse;
            var items = m_Shop.Items();
            if (items.Count != m_Cards.Count)
                return;
            m_Items = items;
            var locked = m_Shop.Locked;
            m_Badge.text = m_Shop.Badge;
            m_Panel.EnableInClassList("shop--locked", locked != null);

            for (var i = 0; i < m_Cards.Count; i++)
            {
                var item = m_Items[i];
                var card = m_Cards[i];
                m_Basket[i] = Mathf.Min(m_Basket[i], item.MaxPacks); // someone else may have bought some
                card.Root.EnableInClassList("card--picked", m_Basket[i] > 0);
                card.Root.EnableInClassList("card--soldout", item.SoldOut);
                card.Stock.text = locked != null ? "LOCKED" : item.SoldOut ? "SOLD OUT" : item.Left >= 0 ? $"{item.Left} left today" : string.Empty;
                card.Stock.EnableInClassList(k_Hidden, card.Stock.text.Length == 0);
                card.Stock.EnableInClassList("card-stock--out", locked != null || item.SoldOut);
                var carried = Carried(item.Product);
                card.Carried.text = $"You have {carried}";
                card.Carried.EnableInClassList(k_Hidden, carried == 0);
                card.Price.text = $"${item.Price}<size=15>  {(item.PackSize > 1 ? $"for {item.PackSize} {item.Product.UnitNamePlural}" : $"per {item.Product.UnitName}")}" +
                                  $"{(item.Raised ? "  ·  decree price!" : string.Empty)}</size>";
                card.Amount.text = (m_Basket[i] * item.PackSize).ToString();
                card.Less.EnableInClassList("card-step--off", m_Basket[i] == 0 || locked != null);
                var full = m_Basket[i] >= item.MaxPacks || locked != null;
                card.More.EnableInClassList("card-step--off", full);
                card.Many.EnableInClassList("card-step--off", full);
            }
            RefreshReceipt(locked);
        }

        void RefreshReceipt(string locked)
        {
            m_Lines.Clear();
            for (var i = 0; i < m_Items.Count; i++)
            {
                if (m_Basket[i] == 0)
                    continue;
                var line = Element("receipt-line");
                line.Add(Text($"{m_Basket[i] * m_Items[i].PackSize}×", "receipt-line__amount"));
                line.Add(Text(m_Items[i].Product.DisplayName, "receipt-line__name"));
                line.Add(Text($"${m_Basket[i] * m_Items[i].Price}", "receipt-line__price"));
                m_Lines.Add(line);
            }
            var empty = m_Lines.childCount == 0;
            if (empty)
                m_Lines.Add(Text("Nothing in it yet.\nThe Ministry approves.", "receipt-empty"));

            var total = ShopRules.Total(m_Items, m_Basket);
            var slots = m_Purse.Slots != null ? (ItemStack[])m_Purse.Slots.Clone() : new ItemStack[0];
            var result = empty ? PurchaseResult.InvalidQuantity
                : ShopRules.TryCheckout(m_Items, m_Basket, slots, m_Purse.Cash, m_Purse.Catalog, m_Purse.Now, m_Purse.SpoilRate, m_Purse.Usable, out _);
            m_Total.text = $"${total}";
            var cashNote = (string)null;
            var refused = (string)null;
            if (m_Purse.Legal)
            {
                // NutriPay first; the rest in cash at the surcharge.
                MoneyRules.TryLegal(empty ? 0 : total, m_Purse.Clean, m_Purse.Dirty, m_Purse.Surcharge, out var pay);
                if (pay.UsedCash && m_Purse.CashRefused)
                    refused = $"Only ${m_Purse.Clean} on NutriPay, and no cash from you today: " + MoneyRules.CashRefusedLine;
                if (m_CashCaption != null) m_CashCaption.text = "NutriPay · cash";
                m_Cash.text = empty ? $"${m_Purse.Clean} · ${m_Purse.Dirty}"
                    : $"${m_Purse.Clean - pay.Clean} · ${Mathf.Max(0, m_Purse.Dirty - pay.Dirty)} after";
                if (pay.UsedCash)
                    cashNote = $"Only ${m_Purse.Clean} on NutriPay: the other ${pay.CashShare} costs ${pay.Dirty} in cash (+{m_Purse.Surcharge * 100f:0}%), and cash gets reported.";
            }
            else
            {
                if (m_CashCaption != null) m_CashCaption.text = "Crew cash";
                m_Cash.text = empty ? $"${m_Purse.Cash}" : $"${m_Purse.Cash}  →  ${m_Purse.Cash - total}";
            }
            m_Cash.EnableInClassList("receipt-bad", total > m_Purse.Cash);
            var usable = m_Purse.Usable >= 0 ? Mathf.Min(m_Purse.Usable, slots.Length) : slots.Length;
            var free = 0;
            for (var i = 0; i < usable; i++)
                free += slots[i].IsEmpty ? 1 : 0;
            m_Room.text = result == PurchaseResult.BackpackFull ? "too full" : $"{free} free {(free == 1 ? "slot" : "slots")}{(empty ? string.Empty : " after")}";
            m_Room.EnableInClassList("receipt-bad", result == PurchaseResult.BackpackFull);

            var warning = empty ? null : m_Shop.Warning(m_Items, m_Basket);
            var problem = locked != null ? "Needs more street rep." : refused != null ? refused : result == PurchaseResult.NotEnoughMoney ? $"You're ${total - m_Purse.Cash} short."
                : result == PurchaseResult.BackpackFull ? "That won't fit in your backpack." : null;
            m_Note.text = problem ?? cashNote ?? warning ?? string.Empty;
            m_Note.EnableInClassList(k_Hidden, m_Note.text.Length == 0);
            m_Note.EnableInClassList("receipt-note--bad", problem != null);

            m_CanPay = locked == null && result == PurchaseResult.Ok;
            m_Pay.text = locked != null ? "LOCKED" : m_Pending ? "COUNTING…" : empty ? "PICK SOMETHING" : $"PAY ${total}";
            m_Pay.EnableInClassList("shop-pay--off", !m_CanPay || m_Pending);
        }

        int Carried(ProductDefinition product)
        {
            if (m_Purse.Slots == null || m_Purse.Catalog == null)
                return 0;
            var index = m_Purse.Catalog.IndexOf(product);
            var units = 0;
            foreach (var stack in m_Purse.Slots)
                if (!stack.IsEmpty && stack.ProductIndex == index)
                    units += stack.Quantity;
            return units;
        }

        static VisualElement Element(string style)
        {
            var element = new VisualElement { pickingMode = PickingMode.Ignore };
            element.AddToClassList(style);
            return element;
        }

        static Label Text(string text, string style)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(style);
            return label;
        }
    }
}
