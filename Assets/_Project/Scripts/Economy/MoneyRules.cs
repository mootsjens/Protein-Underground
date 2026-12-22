using System;

namespace ProteinUnderground.Economy
{
    /// <summary>How a legal price is met: clean NutriPay money first, then dirty cash at a surcharge.</summary>
    public struct LegalPayment
    {
        public int Clean;
        public int Dirty;
        /// <summary>The part of the price that was paid in cash (before the surcharge).</summary>
        public int CashShare;
        public bool UsedCash => Dirty > 0;
    }

    /// <summary>
    /// The Cashless Wellness Act (pure, testable). The crew has two balances: dirty cash from deals, which black-market people take,
    /// and clean NutriPay money, which legal shops, property, licences and the Ministry take. Legal shops still take cash, at a
    /// surcharge and with a little heat, so a crew without clean money is never stuck.
    /// </summary>
    public enum LegalPayResult { Ok, NotEnough, CashRefused }

    public static class MoneyRules
    {
        /// <summary>A legal shopkeeper takes cash only from someone without the cops on their back.</summary>
        public static bool TakesCash(float payerHeat, float refusedHeat) => payerHeat < refusedHeat;

        /// <summary>What the shopkeeper says when they won't take the cash.</summary>
        public const string CashRefusedLine = "\"I can't take the chance. You've got the cops on your back.\"";

        /// <summary>What it takes in dirty cash to cover this much of a legal price.</summary>
        public static int CashFor(int price, float surcharge) =>
            price <= 0 ? 0 : (int)Math.Ceiling(price * (1.0 + Math.Max(0f, surcharge)) - 1e-6);

        /// <summary>The most a crew can pay at a legal shop: all its clean money and its cash after the surcharge.</summary>
        public static int LegalPower(int clean, int dirty, float surcharge) =>
            Math.Max(0, clean) + (int)Math.Floor(Math.Max(0, dirty) / (1.0 + Math.Max(0f, surcharge)) + 1e-6);

        /// <summary>As <see cref="LegalPower(int, int, float)"/>, for a payer the shopkeeper may refuse cash from.</summary>
        public static int LegalPower(int clean, int dirty, float surcharge, bool takesCash) =>
            takesCash ? LegalPower(clean, dirty, surcharge) : Math.Max(0, clean);

        /// <summary>Clean money first, the rest in cash at the surcharge. False when even that isn't enough.</summary>
        public static bool TryLegal(int price, int clean, int dirty, float surcharge, out LegalPayment payment)
        {
            payment = default;
            if (price < 0)
                return false;
            payment.Clean = Math.Min(Math.Max(0, clean), price);
            payment.CashShare = price - payment.Clean;
            payment.Dirty = CashFor(payment.CashShare, surcharge);
            return payment.Dirty <= Math.Max(0, dirty);
        }

        /// <summary>The Ministry takes fines and bail from the clean money first, then from the cash, at face value.
        /// It never takes more than there is.</summary>
        public static LegalPayment Official(int amount, int clean, int dirty)
        {
            var payment = new LegalPayment();
            if (amount <= 0)
                return payment;
            payment.Clean = Math.Min(Math.Max(0, clean), amount);
            payment.Dirty = Math.Min(Math.Max(0, dirty), amount - payment.Clean);
            payment.CashShare = payment.Dirty;
            return payment;
        }

        /// <summary>Personal heat for paying a legal shop in cash: something for it at all, more for big wads.</summary>
        public static float CashHeat(int dirtyPaid, float baseHeat) =>
            dirtyPaid <= 0 ? 0f : Math.Max(0f, baseHeat) + dirtyPaid / 50f;

        /// <summary>How Big Ron's loan splits into clean and dirty money.</summary>
        public static (int clean, int dirty) SplitLoan(int cash, float cleanShare)
        {
            if (cash <= 0)
                return (0, 0);
            var clean = (int)Math.Round(cash * Math.Clamp(cleanShare, 0f, 1f));
            return (clean, cash - clean);
        }

        /// <summary>The share of the crew's dirty cash a raid takes when it finds something.</summary>
        public static int Seized(int dirty, float share) => dirty <= 0 ? 0 : (int)Math.Floor(dirty * Math.Clamp(share, 0f, 1f));
    }
}
