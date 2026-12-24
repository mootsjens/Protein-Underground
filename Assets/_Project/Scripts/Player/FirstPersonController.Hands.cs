using ProteinUnderground.Economy;
using ProteinUnderground.Sales;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProteinUnderground.Player
{
    public partial class FirstPersonController
    {
        internal int HeldSlot { get; private set; } = -1;
        // Visual only. Positive values identify products, negative values identify
        // the visible disguise. Never send the contents of a covered package here.
        const int Cash = int.MinValue, Phone = int.MinValue + 1;
        readonly NetworkVariable<int> m_HandVisual = new(0, NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner);
        internal float HandOverUntil { get; private set; }
        internal float CashUntil { get; private set; }
        int m_OfferedItem, m_ConsumedItem;
        internal float EatUntil { get; private set; }

        void OnConsume(Gains.MuscleAnswer answer, int product, float gain)
        {
            if (answer is not (Gains.MuscleAnswer.Ate or Gains.MuscleAnswer.BecameJuiced) || !GameState.Instance) return;
            m_ConsumedItem = product + 1;
            EatUntil = Time.time + .85f;
            if (m_BiteAt <= 0) m_BiteAt = Time.time + BiteDelay; // hammering the key must not keep pushing the bite back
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

        internal void HandOver(ItemStack stack)
        {
            m_OfferedItem = Visual(stack);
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

        static int Visual(ItemStack stack) => stack.IsEmpty ? 0 :
            stack.IsDisguised ? -stack.Cover : stack.ProductIndex + 1;

        int CurrentVisual()
        {
            if (Riding || TrainingLocked || SearchLocked || KnockedDown || HandsFull || TuckedAway || UnderWater) return 0;
            if (UI.PhoneController.CameraUp) return Phone;
            if (Time.time < HandOverUntil) return m_OfferedItem;
            if (Time.time < CashUntil) return Cash;
            if (Time.time < EatUntil) return m_ConsumedItem;
            var bag = InventoryContainer.LocalBackpack;
            return HeldSlot >= 0 && bag ? Visual(bag.Get(HeldSlot)) : 0;
        }

        /// <summary>Every peer: the catalog index of undisguised goods in this player's hand, or -1.</summary>
        internal int HeldProduct => m_HandVisual.Value > 0 ? m_HandVisual.Value - 1 : -1;

        internal string HeldItem()
        {
            int visual = m_HandVisual.Value;
            if (visual == 0) return null;
            if (visual == Cash) return "cash";
            if (visual == Phone) return HandProp.Phone;
            if (visual < 0) return Law.DisguiseDirector.Instance?.GetCover(-visual-1)?.Id ?? "box";
            return GameState.Instance?.Catalog.Get(visual-1)?.Id;
        }

        void UpdateHeldSlot(bool blocked)
        {
            var bag = InventoryContainer.LocalBackpack;
            if (!bag || (HeldSlot >= 0 && bag.Get(HeldSlot).IsEmpty)) HeldSlot = -1;
            if (!bag || blocked || UI.PanelState.IsOpen || Base.FurnitureMover.Active || Emoting || UI.PhoneController.CameraUp) return;
            var keys = Keyboard.current;
            if (keys != null)
            {
                if (keys.digit0Key.wasPressedThisFrame) HeldSlot = -1;
                for (int i = 0; i < Mathf.Min(bag.Capacity, 9); i++)
                    if (keys[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame)
                        HeldSlot = HeldSlot == i || bag.Get(i).IsEmpty ? -1 : i;
            }
            if (keys?.gKey.wasPressedThisFrame == true || Gamepad.current?.rightShoulder.wasPressedThisFrame == true) ThrowHeld(bag);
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
