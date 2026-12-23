using System;
using System.Linq;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Player;
using ProteinUnderground.Sales;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProteinUnderground.UI
{
    /// <summary>
    /// Talking to a stranger who wants to buy: look at them (the panel sits on the left, they stand on the right), ask two of the
    /// three questions, then sell, call them a cop or send them away. Built in code inside the offer panel's document.
    /// </summary>
    public sealed class StrangerView
    {
        const string k_Hidden = "hidden";

        static event Action<StrangerNpc> OpenRequested;

        /// <summary>Local: start talking to them.</summary>
        public static void Open(StrangerNpc stranger) => OpenRequested?.Invoke(stranger);

        readonly VisualElement m_Panel, m_Questions;
        readonly Label m_Said, m_Wants, m_Hint;
        readonly Button m_Sell;
        StrangerNpc m_Stranger;
        // What this player has asked this stranger. Survives closing the panel.
        int m_Seed, m_Asked;
        string m_Talk = string.Empty;

        public bool IsOpen => PanelState.IsOpenBy(this);

        public StrangerView(VisualElement root)
        {
            m_Panel = new VisualElement();
            m_Panel.AddToClassList("menu-backdrop");
            m_Panel.AddToClassList("offer-backdrop");
            m_Panel.AddToClassList(k_Hidden);
            // On the left and see-through: you need to see their boots.
            m_Panel.style.alignItems = Align.FlexStart;
            m_Panel.style.paddingLeft = 48f;
            m_Panel.style.backgroundColor = Color.clear;
            var box = new VisualElement();
            box.AddToClassList("offer");
            m_Panel.Add(box);
            box.Add(Text("A STRANGER", "offer-title"));
            m_Said = Text(string.Empty, "offer-greeting");
            box.Add(m_Said);
            m_Wants = Text(string.Empty, "offer-info");
            box.Add(m_Wants);
            box.Add(Text("ASK THEM SOMETHING", "offer-heading"));
            m_Questions = Row(box);
            m_Hint = Text(string.Empty, "offer-info");
            box.Add(m_Hint);
            var actions = Row(box);
            actions.AddToClassList("offer-actions");
            m_Sell = Action(actions, "SELL", false, Sell);
            Action(actions, "YOU'RE A COP!", true, Accuse);
            Action(actions, "NOT TODAY", true, Refuse);
            root.Add(m_Panel);
        }

        static Label Text(string text, string cls)
        {
            var label = new Label(text);
            label.AddToClassList(cls);
            return label;
        }

        static VisualElement Row(VisualElement parent)
        {
            var row = new VisualElement();
            row.AddToClassList("offer-row");
            parent.Add(row);
            return row;
        }

        static Button Action(VisualElement parent, string text, bool secondary, Action clicked)
        {
            var button = new Button(clicked) { text = text };
            button.AddToClassList("game-button");
            button.AddToClassList("offer-cancel");
            if (secondary)
                button.AddToClassList("game-button--secondary");
            // One line of three, level and apart.
            button.style.fontSize = 19f;
            button.style.marginTop = 10f;
            button.style.marginLeft = parent.childCount > 0 ? 8f : 0f;
            parent.Add(button);
            return button;
        }

        public void Listen(bool on)
        {
            OpenRequested -= Show;
            if (on)
                OpenRequested += Show;
            else
                Close();
        }

        void Show(StrangerNpc stranger)
        {
            if (stranger == null || !stranger.Talkable || PanelState.IsOpen || !PanelState.TryOpen(this))
                return;
            m_Stranger = stranger;
            var visit = stranger.Visit;
            if (m_Seed != visit.Seed)
            {
                m_Seed = visit.Seed;
                m_Asked = 0;
                m_Talk = $"“{UndercoverLines.Opening(visit.Seed, visit.Clues)}”";
            }
            stranger.RequestTalk();
            m_Panel.RemoveFromClassList(k_Hidden);
            Rebuild();
            m_Sell.schedule.Execute(() => (m_Questions.Children().FirstOrDefault(q => q.focusable && q.enabledSelf) ?? m_Sell).Focus()).StartingIn(20);
        }

        void Rebuild()
        {
            var state = GameState.Instance;
            var visit = m_Stranger.Visit;
            var product = state != null ? state.Catalog.Get(visit.Product) : null;
            m_Said.text = m_Talk;
            m_Wants.text = product != null ? $"Wants {product.FormatAmount(visit.Quantity)} for ${visit.Price}, cash." : string.Empty;
            var left = UndercoverRules.Patience - UndercoverRules.Count((Clue)m_Asked);
            m_Hint.text = (left > 0 ? $"They'll put up with {left} more question{(left == 1 ? "" : "s")}. " : "They're getting impatient. Decide. ")
                + "One odd thing means nothing. Two, and it's a cop.";
            m_Questions.Clear();
            for (var q = 0; q < UndercoverRules.Questions; q++)
            {
                var question = q;
                var asked = (m_Asked & 1 << q) != 0;
                var button = new Button(() => Ask(question)) { text = UndercoverLines.Questions[q] };
                button.AddToClassList("offer-choice");
                button.EnableInClassList("offer-choice--on", asked);
                // Asked is not greyed out: that is green on green, and nobody could read it.
                button.SetEnabled(asked || left > 0);
                if (asked)
                {
                    button.focusable = false;
                    button.pickingMode = PickingMode.Ignore;
                }
                m_Questions.Add(button);
            }
        }

        void Ask(int question)
        {
            if (m_Stranger == null || (m_Asked & 1 << question) != 0
                || UndercoverRules.Count((Clue)m_Asked) >= UndercoverRules.Patience)
                return;
            m_Asked |= 1 << question;
            var visit = m_Stranger.Visit;
            m_Talk += $"\n\n{UndercoverLines.Questions[question]}\n“{UndercoverLines.Answer(visit.Seed, visit.Clues, question)}”";
            m_Stranger.RequestTalk();
            Rebuild();
            m_Sell.Focus();
        }

        void Sell()
        {
            var stranger = m_Stranger;
            if (stranger == null)
                return;
            var visit = stranger.Visit;
            Close();
            var state = GameState.Instance;
            var bag = InventoryContainer.LocalBackpack;
            if (state == null || bag == null || SalesRules.CountFresh(bag.Snapshot(), visit.Product, state.Now) < visit.Quantity)
            {
                PhoneController.Toast("NO SALE", "You don't have that many any more.", true);
                return;
            }
            var request = new HandoverRequest
            {
                BuyerName = "the stranger",
                Buyer = stranger.NetworkObject,
                Done = () =>
                {
                    if (stranger != null && stranger.IsSpawned)
                        stranger.RequestSell();
                },
            };
            request.Needs.Add(new HandoverNeed(visit.Product, visit.Quantity));
            StreetOffer.Handover(request);
        }

        void Accuse()
        {
            var stranger = m_Stranger;
            Close();
            if (stranger != null)
                stranger.RequestAccuse();
        }

        void Refuse()
        {
            var stranger = m_Stranger;
            Close();
            if (stranger != null)
                stranger.RequestRefuse();
        }

        public void Close()
        {
            if (!IsOpen)
                return;
            m_Stranger = null;
            m_Panel.AddToClassList(k_Hidden);
            PanelState.Close(this);
        }

        /// <summary>Every frame: look at them, and put it away when either of you has gone.</summary>
        public void Update()
        {
            if (!IsOpen)
                return;
            var me = FirstPersonController.Local;
            if (m_Stranger == null || !m_Stranger.Talkable || m_Stranger.Visit.Seed != m_Seed || me == null
                || PlayerHeat.Local == null || PlayerHeat.Local.IsBusy
                || Vector3.Distance(me.transform.position, m_Stranger.transform.position) > UndercoverRules.Reach)
            {
                Close();
                return;
            }
            // Look a little to the left of them, so they stand clear of the panel, and low enough to see the boots.
            var to = m_Stranger.transform.position - me.transform.position;
            var side = Vector3.Cross(Vector3.up, to).normalized;
            me.FaceTowards(m_Stranger.transform.position + Vector3.up * 1.05f - side * 0.6f, 6f * Time.deltaTime);
        }
    }
}
