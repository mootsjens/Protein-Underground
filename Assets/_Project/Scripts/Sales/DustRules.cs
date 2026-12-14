using System;
using ProteinUnderground.Economy;

namespace ProteinUnderground.Sales
{
    /// <summary>What a delivery, or going without one, did to a customer's taste for Pump Dust.</summary>
    public enum DustEffect : byte
    {
        None,
        /// <summary>They got what they wanted.</summary>
        Enjoyed,
        /// <summary>From now on they ask for the pink one.</summary>
        Hooked,
        /// <summary>A pinch won't do any more.</summary>
        WantsScoop,
        /// <summary>Less than they need: it doesn't count.</summary>
        TooWeak,
        /// <summary>Too long without: they panic.</summary>
        Craving,
        /// <summary>Gone without for so long that they're over it.</summary>
        OverIt,
    }

    /// <summary>
    /// Pump Dust (0.1.27): a silly glowing pink powder that goes into a batch as a pinch (1) or a scoop (2). Pure rules for the dose
    /// in the goods, and for each customer's hook (0-100): tolerance, cravings and what being hooked is worth.
    /// </summary>
    public static class DustRules
    {
        public const int Pinch = 1, Scoop = 2, MaxHook = 100;

        public static int CleanDose(int dose) => Math.Max(0, Math.Min(Scoop, dose));

        public static string DoseName(int dose) => dose <= 0 ? "none" : dose == Pinch ? "a pinch" : "a scoop";

        // ---------------------------------------------------------------- the goods

        /// <summary>How well a stack suits a customer, lower is better: the dose they want, then stronger, then weaker. Someone who
        /// wants nothing special gets the clean goods first, so dust isn't given away by accident.</summary>
        public static int Rank(int dose, int wanted) => dose >= wanted ? dose - wanted : 3 + wanted - dose;

        /// <summary>The average dose of the units a deal will take; 0 when there isn't enough.</summary>
        public static int DoseTaken(ItemStack[] slots, int productIndex, int quantity, double now, int wanted)
        {
            if (slots == null || quantity <= 0)
                return 0;
            var work = (ItemStack[])slots.Clone();
            var sum = 0;
            for (var left = quantity; left > 0;)
            {
                var best = SalesRules.NextFresh(work, productIndex, now, wanted);
                if (best < 0)
                    return 0;
                var take = Math.Min(left, work[best].Quantity);
                sum += work[best].Dust * take;
                work[best].Quantity -= take;
                left -= take;
            }
            return CleanDose((int)Math.Round(sum / (double)quantity, MidpointRounding.AwayFromZero));
        }

        /// <summary>The strongest dose among the units that went out between two snapshots: pink powder makes pink bars.</summary>
        public static int StrongestUsed(ItemStack[] before, ItemStack[] after)
        {
            for (var dose = Scoop; dose > 0; dose--)
                if (Units(before, dose) > Units(after, dose))
                    return dose;
            return 0;
        }

        static int Units(ItemStack[] slots, int dose)
        {
            var sum = 0;
            foreach (var stack in slots)
                if (!stack.IsEmpty && stack.Dust == dose)
                    sum += stack.Quantity;
            return sum;
        }

        // ---------------------------------------------------------------- the customer

        /// <summary>The dose this customer needs: 0 not hooked, 1 a pinch, 2 only a scoop will do.</summary>
        public static int Wanted(int hook, SalesSettings s) => hook < s.HookedAt ? 0 : hook < s.ScoopAt ? Pinch : Scoop;

        /// <summary>0-1: how strongly the hook pulls; 0 until they're hooked.</summary>
        public static float Pull(int hook, SalesSettings s) => hook < s.HookedAt ? 0f : Math.Min(1f, hook / (float)MaxHook);

        /// <summary>A hooked customer minds a high price less. No chance stays no chance: far too much never sells.</summary>
        public static float Eager(float chance, int hook, SalesSettings s) =>
            chance <= 0f ? 0f : chance >= 1f ? 1f : (float)Math.Pow(chance, 1f - Pull(hook, s) * s.HookPriceEase);

        /// <summary>How many times as often a hooked customer orders.</summary>
        public static float OrderRate(int hook, SalesSettings s) => 1f + Pull(hook, s) * s.HookOrderBonus;

        /// <summary>They love the dust, not you: good deals build less loyalty with a hooked customer.</summary>
        public static int Loyalty(int delta, int hook, SalesSettings s) =>
            delta <= 0 || Wanted(hook, s) == 0 ? delta : Math.Max(1, (int)Math.Round(delta * s.HookLoyaltyShare, MidpointRounding.AwayFromZero));

        /// <summary>A customer got goods with this dose. Enough settles them and pulls them in deeper; a pinch never takes anyone
        /// past the point where they need a scoop.</summary>
        public static DustEffect Deliver(ref CustomerState c, int dose, double now, SalesSettings s)
        {
            var wanted = Wanted(c.Hook, s);
            if (dose < wanted)
                return DustEffect.TooWeak;
            if (dose <= 0)
                return DustEffect.None;
            var most = dose >= Scoop ? MaxHook : Math.Min(MaxHook, s.ScoopAt);
            c.Hook = Math.Max(c.Hook, Math.Min(most, c.Hook + (dose >= Scoop ? s.HookPerScoop : s.HookPerPinch)));
            c.CraveAt = now + s.CravingDays;
            c.Craving = false;
            var wants = Wanted(c.Hook, s);
            return wants <= wanted ? DustEffect.Enjoyed : wanted == 0 ? DustEffect.Hooked : DustEffect.WantsScoop;
        }

        /// <summary>Time passing: too long without brings a craving, and after that the hook fades a bit every day.</summary>
        public static DustEffect Wait(ref CustomerState c, double now, SalesSettings s)
        {
            if (c.Hook <= 0 || now < c.CraveAt)
                return DustEffect.None;
            if (LetDown(ref c, now, s))
                return DustEffect.Craving;
            var hooked = Wanted(c.Hook, s) > 0;
            c.Hook = Math.Max(0, c.Hook - Math.Max(1, s.HookFadePerDay));
            c.CraveAt = now + 1.0;
            if (!hooked || Wanted(c.Hook, s) > 0)
                return DustEffect.None;
            c.Craving = false;
            return DustEffect.OverIt;
        }

        /// <summary>Sets off a hooked customer's craving (they waited too long, or nobody came). False when they aren't hooked or are
        /// in one already.</summary>
        public static bool LetDown(ref CustomerState c, double now, SalesSettings s)
        {
            if (c.Craving || Wanted(c.Hook, s) == 0)
                return false;
            c.Craving = true;
            c.CraveAt = now + 1.0;
            return true;
        }
    }
}
