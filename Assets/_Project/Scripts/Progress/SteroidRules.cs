using System;

namespace ProteinUnderground.Progress
{
    /// <summary>How far the crew is into the steroids story. Saved; only ever moves forward.</summary>
    public enum SteroidStep : byte
    {
        /// <summary>Nobody has found the old book yet.</summary>
        None,
        /// <summary>Someone read "Mighty Men of the Old Days" in Maple Heights.</summary>
        ReadBook,
        /// <summary>Big Ron explained what steroids were and sent the crew to the chemist.</summary>
        AskedRon,
    }

    public enum CookResult : byte
    {
        Ok,
        NoLab,
        NoWhey,
        NoSyringes,
        BagFull,
        TooFar,
        /// <summary>Hands shaking with rage: no fiddly chemistry.</summary>
        TooAngry,
    }

    /// <summary>What the crew has now, as far as the steroids story cares.</summary>
    public struct SteroidProgress
    {
        public bool LoanPaid;
        public int Rank;
        public bool OwnsGarage;
        public bool OwnsBlender;
        public bool HasBrand;
        public bool MapleHeightsOpen;
    }

    /// <summary>The steroids story and the lab (pure).</summary>
    public static class SteroidRules
    {
        /// <summary>The book turns up once the first two chapters are done (THE LOCK-UP and THE GARAGE), which also opens
        /// Maple Heights, where it is.</summary>
        public static bool BookAvailable(in SteroidProgress p, int supplierRank) =>
            p.MapleHeightsOpen && p.LoanPaid && p.OwnsGarage && p.OwnsBlender && p.HasBrand && p.Rank >= supplierRank;

        /// <summary>The next step after something happened, or the same step when it doesn't move the story on.</summary>
        public static SteroidStep AfterReading(SteroidStep step, bool available) =>
            step == SteroidStep.None && available ? SteroidStep.ReadBook : step;

        public static SteroidStep AfterAskingRon(SteroidStep step) =>
            step == SteroidStep.ReadBook ? SteroidStep.AskedRon : step;

        /// <summary>The chemist only deals with someone Ron sent.</summary>
        public static bool ChemistDeals(SteroidStep step) => step >= SteroidStep.AskedRon;

        /// <summary>One batch at the lab: a tub of whey and some syringes make a few doses.</summary>
        public static CookResult CanCook(bool ownsLab, int whey, int syringes, int wheyPerBatch, int syringesPerBatch)
        {
            if (!ownsLab)
                return CookResult.NoLab;
            if (whey < Math.Max(1, wheyPerBatch))
                return CookResult.NoWhey;
            if (syringes < Math.Max(1, syringesPerBatch))
                return CookResult.NoSyringes;
            return CookResult.Ok;
        }

        public static SteroidStep Clean(int saved) =>
            saved <= 0 ? SteroidStep.None : saved >= (int)SteroidStep.AskedRon ? SteroidStep.AskedRon : (SteroidStep)saved;
    }
}
