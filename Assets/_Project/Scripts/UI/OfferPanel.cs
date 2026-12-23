using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Sales;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ProteinUnderground.UI
{
    /// <summary>
    /// The street offer (0.1.6): walk up to anyone, press E, pick what, how many and the price (cheap, fair or greedy).
    /// The host decides the answer; this panel only sends the request and shows the reply as a pop-up.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class OfferPanel : MonoBehaviour
    {
        const string k_Hidden = "hidden";

        VisualElement m_Panel, m_Products, m_Prices;
        Label m_Title, m_Quantity, m_Info, m_Greeting;
        Button m_Less, m_More, m_Send, m_Cancel;
        InputAction m_CloseAction;

        IOfferTarget m_Target;
        string m_TargetName = string.Empty;
        readonly List<int> m_ProductChoices = new List<int>();
        readonly Dictionary<int, int> m_Have = new Dictionary<int, int>();
        int m_Product = -1;
        int m_Amount = 1;
        PriceTier m_Tier = PriceTier.Fair;
        // Peptides never go alone: they're a toggle on top of the protein you offer.
        int m_Peptides;
        int m_PeptidesHave;
        // Every sale ends with dragging the goods into the buyer's bag.
        HandoverView m_Handover;
        // Reporting a crew member at a snitch box shares this document and its look.
        SnitchReportView m_Report;
        // So does talking to a stranger.
        StrangerView m_Stranger;

        void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            m_Panel = root.Q("offerPanel");
            if (m_Panel == null)
                return;
            m_Products = root.Q("offerProducts");
            m_Prices = root.Q("offerPrices");
            m_Title = root.Q<Label>("offerTitle");
            m_Greeting = root.Q<Label>("offerGreeting");
            m_Quantity = root.Q<Label>("offerQuantity");
            m_Info = root.Q<Label>("offerInfo");
            m_Less = root.Q<Button>("offerLess");
            m_More = root.Q<Button>("offerMore");
            m_Send = root.Q<Button>("offerSend");
            m_Cancel = root.Q<Button>("offerCancel");
            m_Less.clicked += Less;
            m_More.clicked += More;
            m_Send.clicked += Send;
            m_Cancel.clicked += Close;
            StreetOffer.OpenRequested += Open;
            StreetOffer.HandoverRequested += OpenHandover;
            SalesDirector.OfferResolved += OnOfferResolved;
            m_Handover ??= new HandoverView(root, this);
            m_Report ??= new SnitchReportView(root);
            m_Stranger ??= new StrangerView(root);
            m_Stranger.Listen(true);
            SnitchBox.ReportRequested += m_Report.Open;
            m_CloseAction = new InputAction("CloseOffer", InputActionType.Button, "<Keyboard>/escape");
            m_CloseAction.AddBinding("<Gamepad>/buttonEast");
            m_CloseAction.performed += OnClosePerformed;
            m_CloseAction.Enable();
        }

        void OnDisable()
        {
            if (m_Panel == null)
                return;
            Close();
            m_Less.clicked -= Less;
            m_More.clicked -= More;
            m_Send.clicked -= Send;
            m_Cancel.clicked -= Close;
            StreetOffer.OpenRequested -= Open;
            StreetOffer.HandoverRequested -= OpenHandover;
            SalesDirector.OfferResolved -= OnOfferResolved;
            m_Handover?.Cancel();
            m_Stranger?.Listen(false);
            if (m_Report != null)
            {
                SnitchBox.ReportRequested -= m_Report.Open;
                m_Report.Close();
            }
            if (m_CloseAction != null)
            {
                m_CloseAction.performed -= OnClosePerformed;
                m_CloseAction.Disable();
                m_CloseAction.Dispose();
                m_CloseAction = null;
            }
        }

        void OnClosePerformed(InputAction.CallbackContext context)
        {
            if (m_Handover != null && m_Handover.IsOpen)
                m_Handover.Cancel();
            else if (m_Report != null && m_Report.IsOpen)
                m_Report.Close();
            else if (m_Stranger != null && m_Stranger.IsOpen)
                m_Stranger.Close();
            else if (PanelState.IsOpenBy(this))
                Close();
        }

        void OpenHandover(HandoverRequest request) => m_Handover?.Open(request);

        void Update()
        {
            m_Report?.Update();
            m_Stranger?.Update();
            if (m_Handover != null && m_Handover.IsOpen)
            {
                m_Handover.Update();
                return;
            }
            // Walked away, got searched, or the target is gone: put it away.
            if (!PanelState.IsOpenBy(this))
                return;
            var me = Player.FirstPersonController.Local;
            if (m_Target == null || m_Target.NetworkObject == null || me == null
                || Vector3.Distance(me.transform.position, m_Target.NetworkObject.transform.position) > 5f)
                Close();
        }

        void Open(IOfferTarget target)
        {
            var director = SalesDirector.Instance;
            var state = GameState.Instance;
            var backpack = InventoryContainer.LocalBackpack;
            if (target == null || director == null || director.StreetSettings == null || state == null || backpack == null || PanelState.IsOpen)
                return;

            m_ProductChoices.Clear();
            m_Have.Clear();
            var slots = backpack.Snapshot();
            var peptides = director.Peptides;
            m_PeptidesHave = peptides != null && Progress.ProgressDirector.IsProductAvailable(peptides)
                ? Mathf.Min(director.Settings.MaxPeptideVials, SalesRules.CountFresh(slots, director.PeptideIndex, state.Now))
                : 0;
            m_Peptides = Mathf.Min(m_Peptides, m_PeptidesHave);
            for (var p = 0; p < state.Catalog.Count; p++)
            {
                var product = state.Catalog.Get(p);
                if (product == null || product.BaseSellPrice <= 0 || PeptideRules.IsAddOn(product))
                    continue; // empty wrappers and the like; peptides go on top of protein, below
                var have = SalesRules.CountFresh(slots, p, state.Now);
                if (have <= 0)
                    continue;
                m_ProductChoices.Add(p);
                m_Have[p] = have;
            }
            if (m_ProductChoices.Count == 0)
            {
                PhoneController.Toast(target.OfferName, m_PeptidesHave > 0
                    ? "Just peptides? Nobody buys those alone. Bring some protein to go with them." : "Nothing to sell.", true);
                return;
            }
            if (!PanelState.TryOpen(this))
                return;
            m_Target = target;
            m_TargetName = target.OfferName;
            if (!m_ProductChoices.Contains(m_Product))
                m_Product = m_ProductChoices[0];
            m_Amount = Mathf.Clamp(m_Amount, 1, MaxAmount(director));
            m_Tier = PriceTier.Fair;
            m_Title.text = $"OFFER {m_TargetName.ToUpperInvariant()} SOMETHING";
            if (m_Greeting != null)
            {
                var memory = SalesDirector.BuyerKey(target) is int key ? director.MemoryOf(key) : default;
                m_Greeting.EnableInClassList(k_Hidden, memory.Last == Encounter.None);
                m_Greeting.text = SalesDirector.MemoryLine(memory, state);
            }
            m_Panel.RemoveFromClassList(k_Hidden);
            Rebuild();
            m_Send.schedule.Execute(() => m_Send.Focus()).StartingIn(20);
        }

        void Close()
        {
            m_Panel?.AddToClassList(k_Hidden);
            PanelState.Close(this);
        }

        int MaxAmount(SalesDirector director) =>
            Mathf.Max(1, Mathf.Min(director.StreetSettings.MaxQuantity, m_Have.TryGetValue(m_Product, out var have) ? have : 1));

        void Less()
        {
            m_Amount = Mathf.Max(1, m_Amount - 1);
            Rebuild();
        }

        void More()
        {
            var director = SalesDirector.Instance;
            if (director == null)
                return;
            m_Amount = Mathf.Min(MaxAmount(director), m_Amount + 1);
            Rebuild();
        }

        void Rebuild()
        {
            var director = SalesDirector.Instance;
            var state = GameState.Instance;
            if (director == null || state == null)
                return;
            var settings = director.StreetSettings;
            m_Amount = Mathf.Clamp(m_Amount, 1, MaxAmount(director));
            // Rebuilding the choice buttons drops gamepad focus: remember which row and position had it.
            var focused = m_Panel.focusController?.focusedElement as VisualElement;
            var focusRow = focused != null && focused.parent == m_Products ? m_Products : focused != null && focused.parent == m_Prices ? m_Prices : null;
            var focusIndex = focusRow != null ? focusRow.IndexOf(focused) : -1;

            m_Products.Clear();
            foreach (var p in m_ProductChoices)
            {
                var product = state.Catalog.Get(p);
                var index = p;
                var button = new Button(() => { m_Product = index; Rebuild(); }) { text = $"{product.SaleName} ({m_Have[p]})" };
                button.AddToClassList("offer-choice");
                button.EnableInClassList("offer-choice--on", p == m_Product);
                m_Products.Add(button);
            }
            var selected = state.Catalog.Get(m_Product);
            var withPeptides = m_PeptidesHave > 0 && PeptideRules.CanCarryAddOn(selected);
            if (!withPeptides)
                m_Peptides = 0;
            if (withPeptides)
            {
                var vials = new Button(() => { m_Peptides = m_Peptides >= m_PeptidesHave ? 0 : m_Peptides + 1; Rebuild(); })
                {
                    text = m_Peptides > 0 ? $"+ {m_Peptides} PEPTIDES" : "+ PEPTIDES?",
                };
                vials.AddToClassList("offer-choice");
                vials.EnableInClassList("offer-choice--on", m_Peptides > 0);
                m_Products.Add(vials);
            }
            m_Quantity.text = m_Amount.ToString();

            m_Prices.Clear();
            foreach (var tier in new[] { PriceTier.Cheap, PriceTier.Fair, PriceTier.Greedy })
            {
                var total = DemandRules.Apply(StreetSaleRules.TotalPrice(selected, tier, m_Amount, settings), Days.DayDirector.PriceFactor(selected))
                    + PeptideTotal(director, tier);
                var captured = tier;
                var button = new Button(() => { m_Tier = captured; Rebuild(); }) { text = $"{tier.ToString().ToUpperInvariant()} ${total}" };
                button.AddToClassList("offer-choice");
                button.EnableInClassList("offer-choice--on", tier == m_Tier);
                m_Prices.Add(button);
            }
            var price = DemandRules.Apply(StreetSaleRules.TotalPrice(selected, m_Tier, m_Amount, settings), Days.DayDirector.PriceFactor(selected))
                + PeptideTotal(director, m_Tier);
            var trend = Days.DayDirector.Trend;
            var mood = trend != null && trend.Product == selected ? $" ({trend.Short})" : string.Empty;
            var extra = m_Peptides > 0 ? $" + {PeptideRules.Amount(director.Peptides, m_Peptides)}" : string.Empty;
            m_Info.text = $"{selected.FormatAmount(m_Amount)}{extra} for ${price}{mood}";
            if (focusRow != null && focusRow.childCount > 0)
                focusRow[Mathf.Clamp(focusIndex, 0, focusRow.childCount - 1)].Focus();
        }

        void Send()
        {
            var director = SalesDirector.Instance;
            if (director == null || m_Target == null || m_Product < 0)
                return;
            // They haven't said yes yet: you hold the goods out, and they decide once they have them in hand.
            var target = m_Target;
            int product = m_Product, amount = m_Amount, peptides = m_Peptides;
            var tier = m_Tier;
            var request = new HandoverRequest
            {
                BuyerName = m_TargetName,
                Buyer = target.NetworkObject,
                Done = () => SalesDirector.Instance?.RequestOffer(target, product, amount, tier, peptides),
            };
            request.Needs.Add(new HandoverNeed(product, amount));
            if (peptides > 0)
                request.Needs.Add(new HandoverNeed(director.PeptideIndex, peptides));
            Close();
            m_Handover?.Open(request);
        }

        int PeptideTotal(SalesDirector director, PriceTier tier) => m_Peptides <= 0 || director.Peptides == null ? 0
            : DemandRules.Apply(StreetSaleRules.TotalPrice(director.Peptides, tier, m_Peptides, director.StreetSettings),
                Days.DayDirector.PriceFactor(director.Peptides));

        void OnOfferResolved(OfferOutcome outcome, int payment, int line, bool liked)
        {
            var director = SalesDirector.Instance;
            var settings = director != null ? director.StreetSettings : null;
            var lines = settings != null ? StreetSaleRules.LinesFor(outcome, settings) : null;
            var said = lines != null && line >= 0 && line < lines.Length ? $"\"{lines[line]}\"" : string.Empty;
            var hint = !liked && outcome != OfferOutcome.Bought && settings != null && settings.DislikedHints.Length > 0
                ? " " + settings.DislikedHints[0]
                : string.Empty;
            switch (outcome)
            {
                case OfferOutcome.Bought:
                    PhoneController.Toast($"SOLD · {m_TargetName}", $"{said}  +${payment} dirty cash", false);
                    break;
                case OfferOutcome.DeclinedPolitely:
                    PhoneController.Toast($"NO SALE · {m_TargetName}", said + hint, false);
                    break;
                case OfferOutcome.DeclinedAnnoyed:
                    PhoneController.Toast($"ANNOYED · {m_TargetName}", said + hint, true);
                    Audio.GameAudio.PlayLocal(Audio.SoundId.DealFailed);
                    break;
                case OfferOutcome.Reported:
                    PhoneController.Toast($"REPORTED · {m_TargetName}", said + " They're pulling out their phone. Get out of the picture!", true);
                    Audio.GameAudio.PlayLocal(Audio.SoundId.DealFailed);
                    break;
                case OfferOutcome.OfficerSearch:
                    PhoneController.Toast($"WRONG PERSON · {m_TargetName}", said, true);
                    break;
                case OfferOutcome.NotNow:
                    PhoneController.Toast(m_TargetName, said, false);
                    break;
                case OfferOutcome.MissingStock:
                    PhoneController.Toast("NO SALE", "You don't have that many any more.", true);
                    break;
                case OfferOutcome.TooFar:
                    PhoneController.Toast("NO SALE", "They walked off. Get closer.", true);
                    break;
                default:
                    PhoneController.Toast("NO SALE", "That didn't work.", true);
                    break;
            }
        }
    }
}
