using ProteinUnderground.Economy;
using ProteinUnderground.Sales;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProteinUnderground.Player
{
    public partial class FirstPersonController
    {
        internal int HeldSlot { get; private set; } = -1;
        internal float ReachUntil { get; private set; }
        internal float HandOverUntil { get; private set; }
        internal float CashUntil { get; private set; }
        string m_OfferedItem, m_ConsumedItem;
        internal float EatUntil { get; private set; }

        void OnConsume(Gains.MuscleAnswer answer, int product, float gain)
        {
            if (answer is not (Gains.MuscleAnswer.Ate or Gains.MuscleAnswer.BecameJuiced) || !GameState.Instance) return;
            m_ConsumedItem = GameState.Instance.Catalog.Get(product)?.Id;
            EatUntil = Time.time + .85f;
        }

        void BindHandActions()
        {
            HeldSlot = -1;
            Gains.PlayerMuscle.Answered += OnConsume;
            SalesDirector.DealResolved += OnHandSale;
            SalesDirector.OfferResolved += OnHandOffer;
        }

        void UnbindHandActions()
        {
            Gains.PlayerMuscle.Answered -= OnConsume;
            SalesDirector.DealResolved -= OnHandSale;
            SalesDirector.OfferResolved -= OnHandOffer;
        }

        internal void ReachOut() => ReachUntil = Time.time + .46f;

        internal void HandOver(ItemStack stack)
        {
            m_OfferedItem = ItemId(stack);
            HandOverUntil = Time.time + .63f;
            CashUntil = 0;
        }

        void OnHandSale(DealResult result, int payment, int tip) => FinishSale(result == DealResult.Ok && payment > 0);
        void OnHandOffer(OfferOutcome result, int payment, int line, bool liked) => FinishSale(result == OfferOutcome.Bought && payment > 0);

        void FinishSale(bool paid)
        {
            if (paid) CashUntil = Mathf.Max(Time.time, HandOverUntil) + .94f;
            else HandOverUntil = CashUntil = 0;
        }

        static string ItemId(ItemStack stack)
        {
            if (stack.IsEmpty || !GameState.Instance) return null;
            if (stack.IsDisguised && Law.DisguiseDirector.Instance)
                return Law.DisguiseDirector.Instance.GetCover(stack.CoverIndex)?.Id ?? "box";
            return GameState.Instance.Catalog.Get(stack.ProductIndex)?.Id;
        }

        internal string HeldItem()
        {
            if (Time.time < HandOverUntil) return m_OfferedItem;
            if (Time.time < CashUntil) return "cash";
            if (Time.time < EatUntil) return m_ConsumedItem;
            var bag = InventoryContainer.LocalBackpack;
            return HeldSlot >= 0 && bag ? ItemId(bag.Get(HeldSlot)) : null;
        }

        void UpdateHeldSlot(bool blocked)
        {
            var bag = InventoryContainer.LocalBackpack;
            if (!bag || (HeldSlot >= 0 && bag.Get(HeldSlot).IsEmpty)) HeldSlot = -1;
            if (!bag || blocked || UI.PanelState.IsOpen || Base.FurnitureMover.Active || Emoting) return;
            var keys = Keyboard.current;
            if (keys != null)
            {
                if (keys.digit0Key.wasPressedThisFrame) HeldSlot = -1;
                for (int i = 0; i < Mathf.Min(bag.Capacity, 9); i++)
                    if (keys[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame)
                        HeldSlot = HeldSlot == i || bag.Get(i).IsEmpty ? -1 : i;
            }
            float scroll = Mouse.current?.scroll.ReadValue().y ?? 0;
            if (scroll == 0) return;
            // Empty hands are a stop between the last and first occupied slots.
            int count = bag.Capacity + 1;
            for (int i = 0; i < count; i++)
            {
                HeldSlot = (HeldSlot + 1 + (scroll < 0 ? 1 : -1) + count) % count - 1;
                if (HeldSlot < 0 || !bag.Get(HeldSlot).IsEmpty) break;
            }
        }
    }
}
