using System;
using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using UnityEngine;

namespace ProteinUnderground.Regime
{
    /// <summary>What the team has been up to since the last decree (host only; saved with the game).</summary>
    [Serializable]
    public class TeamActivity
    {
        public List<int> UnitsSold = new List<int>();
        public int CoversPacked;
        public int CurfewBreaks;
        public int Deals;
        public int Arrests;

        public int Sold(int productIndex) => productIndex >= 0 && productIndex < UnitsSold.Count ? UnitsSold[productIndex] : 0;

        public void RecordSale(int productIndex, int units)
        {
            if (productIndex < 0 || units <= 0)
                return;
            while (UnitsSold.Count <= productIndex)
                UnitsSold.Add(0);
            UnitsSold[productIndex] += units;
            Deals++;
        }

        public void Clear()
        {
            UnitsSold.Clear();
            CoversPacked = CurfewBreaks = Deals = Arrests = 0;
        }

        public TeamActivity Copy() => new TeamActivity
        {
            UnitsSold = new List<int>(UnitsSold),
            CoversPacked = CoversPacked,
            CurfewBreaks = CurfewBreaks,
            Deals = Deals,
            Arrests = Arrests,
        };
    }

    /// <summary>Picking and enacting decrees (pure).</summary>
    public static class RegimeRules
    {
        /// <summary>Whether a new decree comes at the end of this day.</summary>
        public static bool IsDecreeDay(int endedDay, int everyDays) => everyDays > 0 && endedDay > 0 && endedDay % everyDays == 0;

        /// <summary>The last day a decree enacted on the morning of <paramref name="firstDay"/> is in force (0: no end).</summary>
        public static int EndsAfterDay(int firstDay, int durationDays) => durationDays > 0 ? firstDay + durationDays - 1 : 0;

        /// <summary>Whether a decree with that last day runs out at the end of <paramref name="endedDay"/>.</summary>
        public static bool RunsOut(int endsAfterDay, int endedDay) => endsAfterDay > 0 && endedDay >= endsAfterDay;

        public static int TriggerCount(DecreeDefinition decree, TeamActivity activity, ProductCatalog catalog)
        {
            if (decree == null || activity == null)
                return 0;
            switch (decree.Trigger)
            {
                case DecreeTrigger.ProductSold:
                    return catalog != null && decree.TriggerProduct != null ? activity.Sold(catalog.IndexOf(decree.TriggerProduct)) : 0;
                case DecreeTrigger.CoversPacked: return activity.CoversPacked;
                case DecreeTrigger.CurfewBreaks: return activity.CurfewBreaks;
                case DecreeTrigger.DealsDone: return activity.Deals;
                case DecreeTrigger.Arrests: return activity.Arrests;
                default: return 0;
            }
        }

        /// <summary>How likely the Ministry is to pick this decree: its base weight plus its reaction to the team.</summary>
        public static float Weight(DecreeDefinition decree, TeamActivity activity, ProductCatalog catalog) =>
            decree == null ? 0f : Mathf.Max(0f, decree.BaseWeight + decree.WeightPerTriggerEvent * TriggerCount(decree, activity, catalog));

        /// <summary>Whether a decree may be picked now: not active already and not the one picked last time.</summary>
        public static bool IsEligible(int index, IReadOnlyList<int> active, int lastPicked) =>
            index != lastPicked && (active == null || !Contains(active, index));

        /// <summary>
        /// Picks a decree by weight among the eligible ones. <paramref name="roll"/> is in [0, 1).
        /// Returns -1 when none can be picked.
        /// </summary>
        public static int Pick(IReadOnlyList<DecreeDefinition> decrees, IReadOnlyList<int> active, int lastPicked,
            TeamActivity activity, ProductCatalog catalog, float roll)
        {
            if (decrees == null)
                return -1;
            var total = 0f;
            var fallback = -1;
            for (var i = 0; i < decrees.Count; i++)
            {
                if (decrees[i] == null || !IsEligible(i, active, lastPicked))
                    continue;
                total += Weight(decrees[i], activity, catalog);
                fallback = i;
            }
            if (fallback < 0)
                return -1;
            if (total <= 0f)
                return fallback;
            var target = Mathf.Clamp01(roll) * total;
            for (var i = 0; i < decrees.Count; i++)
            {
                if (decrees[i] == null || !IsEligible(i, active, lastPicked))
                    continue;
                var weight = Weight(decrees[i], activity, catalog);
                if (target < weight)
                    return i;
                target -= weight;
            }
            return fallback;
        }

        /// <summary>
        /// The active list after enacting a decree (oldest first): the new one goes last and the oldest ones
        /// expire past <paramref name="maxActive"/>. Returns the expired indices.
        /// </summary>
        public static List<int> Enact(List<int> active, int decree, int maxActive)
        {
            var expired = new List<int>();
            if (decree < 0 || active.Contains(decree))
                return expired;
            active.Add(decree);
            while (active.Count > Math.Max(1, maxActive))
            {
                expired.Add(active[0]);
                active.RemoveAt(0);
            }
            return expired;
        }

        static bool Contains(IReadOnlyList<int> list, int value)
        {
            for (var i = 0; i < list.Count; i++)
            {
                if (list[i] == value)
                    return true;
            }
            return false;
        }

        /// <summary>Whether Clerk Parsnip will lose a decree's paperwork (0.1.33): once per decree, for a price, from a rank.</summary>
        public static RepealResult CheckRepeal(bool usedSinceLastDecree, int rank, int minRank, bool isActive, int cash, int cost)
        {
            if (rank < minRank)
                return RepealResult.RankTooLow;
            if (!isActive)
                return RepealResult.NotActive;
            if (usedSinceLastDecree)
                return RepealResult.AlreadyUsed;
            if (cash < cost)
                return RepealResult.TooPoor;
            return RepealResult.Ok;
        }

        // ---------------------------------------------------------------- propaganda

        /// <summary>
        /// The slogans on display right now, most urgent first: events (arrests, heat), then active decrees, then
        /// the regular ones (topped up to <see cref="RegimeSettings.MinSlogans"/>).
        /// </summary>
        public static List<string> Slogans(RegimeSettings s, IEnumerable<DecreeDefinition> active, int recentArrests, float districtHeat)
        {
            var list = new List<string>();
            if (s == null)
                return list;
            if (recentArrests >= s.ArrestSloganThreshold)
                list.AddRange(s.ArrestSlogans);
            if (districtHeat >= s.HeatSloganThreshold)
                list.AddRange(s.HeatSlogans);
            if (active != null)
            {
                foreach (var decree in active)
                {
                    if (decree != null && !string.IsNullOrEmpty(decree.PosterSlogan))
                        list.Add(decree.PosterSlogan);
                }
            }
            if (list.Count == 0)
            {
                list.AddRange(s.DefaultSlogans);
                return list;
            }
            // Top up with the regular slogans, so one decree does not take over every billboard.
            for (var i = 0; list.Count < Math.Max(1, s.MinSlogans) && i < s.DefaultSlogans.Length; i++)
                list.Add(s.DefaultSlogans[i]);
            return list;
        }

        /// <summary>
        /// Which slogan a display shows: they rotate on the shared game clock, so every player sees the same thing,
        /// and each display starts at a different one.
        /// </summary>
        public static string SloganFor(IReadOnlyList<string> slogans, int displaySlot, double now, float minutesPerSlogan)
        {
            if (slogans == null || slogans.Count == 0)
                return string.Empty;
            var step = (long)Math.Floor(Math.Max(0, now) * 24 * 60 / Math.Max(1f, minutesPerSlogan));
            var index = (int)((step + Math.Max(0, displaySlot)) % slogans.Count);
            return slogans[index];
        }
    }

    /// <summary>The combined effect of every active decree, worked out on each peer from the synced list.</summary>
    public enum RepealResult : byte
    {
        Ok,
        RankTooLow,
        NotActive,
        AlreadyUsed,
        TooPoor,
    }

    public class RegimeModifiers
    {
        public static readonly RegimeModifiers None = new RegimeModifiers(null);

        readonly List<DecreeDefinition> m_Decrees = new List<DecreeDefinition>();

        public RegimeModifiers(IEnumerable<DecreeDefinition> decrees)
        {
            if (decrees == null)
                return;
            foreach (var decree in decrees)
            {
                if (decree != null)
                    m_Decrees.Add(decree);
            }
        }

        public IReadOnlyList<DecreeDefinition> Decrees => m_Decrees;

        public float PriceMultiplier(ProductDefinition product)
        {
            var m = 1f;
            foreach (var d in m_Decrees)
            foreach (var e in d.ProductEffects)
            {
                if (e.Product == product)
                    m *= e.BuyPriceMultiplier;
            }
            return m;
        }

        public int DailyLimitChange(ProductDefinition product)
        {
            var change = 0;
            foreach (var d in m_Decrees)
            foreach (var e in d.ProductEffects)
            {
                if (e.Product == product)
                    change += e.DailyLimitChange;
            }
            return change;
        }

        public float SearchMultiplier(ProductDefinition product)
        {
            var m = 1f;
            foreach (var d in m_Decrees)
            foreach (var e in d.ProductEffects)
            {
                if (e.Product == product)
                    m *= e.SearchMultiplier;
            }
            return m;
        }

        public float FlagMultiplier(CoverDefinition cover)
        {
            var m = 1f;
            foreach (var d in m_Decrees)
            foreach (var e in d.CoverEffects)
            {
                if (e.Cover == cover)
                    m *= e.FlagPerUseMultiplier;
            }
            return m;
        }

        public float CoverPriceMultiplier(CoverDefinition cover)
        {
            var m = 1f;
            foreach (var d in m_Decrees)
            foreach (var e in d.CoverEffects)
            {
                if (e.Cover == cover)
                    m *= e.PriceMultiplier;
            }
            return m;
        }

        /// <summary>The earliest curfew hour any active decree sets, or <paramref name="normal"/>.</summary>
        public float CurfewHour(float normal)
        {
            var hour = normal;
            foreach (var d in m_Decrees)
            {
                if (d.CurfewHour >= 0f && d.CurfewHour < hour)
                    hour = d.CurfewHour;
            }
            return hour;
        }

        /// <summary>Whether running and cycling in public are against the law (the Walk, Don't Run Act).</summary>
        public bool NoRunning
        {
            get
            {
                foreach (var d in m_Decrees)
                {
                    if (d.NoRunning)
                        return true;
                }
                return false;
            }
        }

        /// <summary>The strictest assembly limit in force (most players allowed together), or 0 when there is none.</summary>
        public int AssemblyLimit
        {
            get
            {
                var limit = 0;
                foreach (var d in m_Decrees)
                {
                    if (d.AssemblyLimit > 0 && (limit == 0 || d.AssemblyLimit < limit))
                        limit = d.AssemblyLimit;
                }
                return limit;
            }
        }

        public int ExtraOfficers
        {
            get
            {
                var n = 0;
                foreach (var d in m_Decrees)
                    n += d.ExtraOfficers;
                return n;
            }
        }

        /// <summary>Officers with a sniffer dog because of decrees.</summary>
        public int PoliceDogs
        {
            get
            {
                var n = 0;
                foreach (var d in m_Decrees)
                    n += d.PoliceDogs;
                return n;
            }
        }

        public float SuspicionMultiplier
        {
            get
            {
                var m = 1f;
                foreach (var d in m_Decrees)
                    m *= d.SuspicionMultiplier;
                return m;
            }
        }

        public float FineMultiplier
        {
            get
            {
                var m = 1f;
                foreach (var d in m_Decrees)
                    m *= d.FineMultiplier;
                return m;
            }
        }

        /// <summary>How far the blender carries (0.1.33: a power cut).</summary>
        public float NoiseMultiplier
        {
            get
            {
                var m = 1f;
                foreach (var d in m_Decrees)
                    m *= d.NoiseMultiplier;
                return m;
            }
        }

        /// <summary>Chance a customer who'd order actually texts (0.1.33: a rival crew).</summary>
        public float OrderChanceMultiplier
        {
            get
            {
                var m = 1f;
                foreach (var d in m_Decrees)
                    m *= d.OrderChanceMultiplier;
                return m;
            }
        }

        public int PackFeePerStack
        {
            get
            {
                var fee = 0;
                foreach (var d in m_Decrees)
                    fee += d.PackFeePerStack;
                return fee;
            }
        }

        /// <summary>Per-product search multipliers by catalog index (for <see cref="SearchRules"/>).</summary>
        public float[] SearchMultipliers(ProductCatalog catalog)
        {
            var count = catalog != null ? catalog.Count : 0;
            var result = new float[count];
            for (var i = 0; i < count; i++)
                result[i] = SearchMultiplier(catalog.Get(i));
            return result;
        }

        /// <summary>The strongest search multiplier among the undisguised stacks (what an officer sees).</summary>
        public float VisibleSearchMultiplier(ItemStack[] slots, ProductCatalog catalog)
        {
            var m = 1f;
            var any = false;
            foreach (var stack in slots)
            {
                if (stack.IsEmpty || stack.IsDisguised)
                    continue;
                var value = SearchMultiplier(catalog != null ? catalog.Get(stack.ProductIndex) : null);
                m = any ? Mathf.Max(m, value) : value;
                any = true;
            }
            return any ? m : 1f;
        }

        public static int ScaledPrice(int price, float multiplier) => Math.Max(0, (int)Math.Ceiling(price * multiplier - 1e-4));

        /// <summary>One short line per effect, for the phone.</summary>
        public static List<string> Describe(DecreeDefinition d, float normalCurfew)
        {
            var lines = new List<string>();
            if (d == null)
                return lines;
            foreach (var e in d.ProductEffects)
            {
                var name = e.Product != null ? e.Product.DisplayName : "?";
                if (!Mathf.Approximately(e.BuyPriceMultiplier, 1f))
                    lines.Add($"{name} cost {Percent(e.BuyPriceMultiplier)} at Edda's");
                if (e.DailyLimitChange != 0)
                    lines.Add($"Edda sells {Math.Abs(e.DailyLimitChange)} {(e.DailyLimitChange > 0 ? "more" : "fewer")} {name.ToLowerInvariant()} a day");
                if (!Mathf.Approximately(e.SearchMultiplier, 1f))
                    lines.Add($"{name}: officers {(e.SearchMultiplier > 1f ? "search harder" : "look away")} ({Percent(e.SearchMultiplier)})");
            }
            foreach (var e in d.CoverEffects)
            {
                var name = e.Cover != null ? e.Cover.PluralName : "covers";
                if (!Mathf.Approximately(e.FlagPerUseMultiplier, 1f))
                    lines.Add($"{Capital(name)} get flagged {Percent(e.FlagPerUseMultiplier)} faster");
                if (!Mathf.Approximately(e.PriceMultiplier, 1f))
                    lines.Add($"{Capital(name)} cost {Percent(e.PriceMultiplier)}");
            }
            if (d.CurfewHour >= 0f && d.CurfewHour < normalCurfew)
                lines.Add($"Curfew at {Mathf.FloorToInt(d.CurfewHour):00}:{Mathf.RoundToInt((d.CurfewHour % 1f) * 60):00}");
            if (d.ExtraOfficers > 0)
                lines.Add($"+{d.ExtraOfficers} officer{(d.ExtraOfficers > 1 ? "s" : "")} on patrol");
            if (d.PoliceDogs > 0)
                lines.Add($"{d.PoliceDogs} sniffer dog{(d.PoliceDogs > 1 ? "s" : "")} on patrol: packaging doesn't fool them");
            if (!Mathf.Approximately(d.SuspicionMultiplier, 1f))
                lines.Add(d.SuspicionMultiplier < 1f ? "Officers are friendlier (slower to suspect)" : "Officers are jumpier");
            if (!Mathf.Approximately(d.FineMultiplier, 1f))
                lines.Add($"Fines {Percent(d.FineMultiplier)}");
            if (d.PackFeePerStack > 0)
                lines.Add($"Packing costs ${d.PackFeePerStack} per stack (blender licence)");
            if (!Mathf.Approximately(d.NoiseMultiplier, 1f))
                lines.Add(d.NoiseMultiplier < 1f ? "The blender is hard to hear" : "The blender carries further");
            if (!Mathf.Approximately(d.OrderChanceMultiplier, 1f))
                lines.Add(d.OrderChanceMultiplier < 1f ? $"Fewer orders ({Percent(d.OrderChanceMultiplier)})" : $"More orders ({Percent(d.OrderChanceMultiplier)})");
            if (d.NoRunning)
                lines.Add("No running or cycling in public: officers who see it add heat");
            if (d.AssemblyLimit > 0)
                lines.Add($"No more than {d.AssemblyLimit} people together in public");
            if (d.DurationDays > 0)
                lines.Add($"Lasts {d.DurationDays} day{(d.DurationDays > 1 ? "s" : "")}");
            if (lines.Count == 0)
                lines.Add("No effect whatsoever. Smile anyway.");
            return lines;
        }

        static string Percent(float multiplier)
        {
            var p = Mathf.RoundToInt((multiplier - 1f) * 100f);
            return p >= 0 ? $"+{p}%" : $"{p}%";
        }

        static string Capital(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);
    }
}
