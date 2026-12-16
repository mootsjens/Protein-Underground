using System;
using ProteinUnderground.Economy;
using UnityEngine;

namespace ProteinUnderground.Powder
{
    /// <summary>Something besides Pump Dust that can go into a batch (0.1.28): one unit per batch. Each has an upside and a catch.</summary>
    [Serializable]
    public class BlendAdditive
    {
        public ProductDefinition Product;
        [Tooltip("The blender's one-line pitch: what it does, and the catch.")]
        public string Line = "";
        [Tooltip("Sold at the Green Leaf Co-op for the product's buy price. Off: it has to be found.")]
        public bool InStore;
        [Tooltip("Added to the batch's grade (1-100).")]
        public int GradeChange;
        [Tooltip("The grade is never lower than this (0: no floor).")]
        [Range(0, 100)] public int MinGrade;
        [Tooltip("Added to what customers pay, in percent.")]
        public int PricePercent;
        [Tooltip("Extra units out of the batch.")]
        [Min(0)] public int ExtraUnits;
        [Tooltip("Multiplies the heat of a deal in these goods.")]
        [Min(0f)] public float HeatMultiplier = 1f;
        [Tooltip("Extra loyalty when a deal goes well.")]
        public int LoyaltyBonus;
        [Tooltip("Multiplies how well packed goods pass a search.")]
        [Range(0f, 1f)] public float SearchFactor = 1f;
        [Tooltip("Hidden anger (0-100) each unit of goods with this in it adds to whoever takes it. Only the aggressive ones.")]
        [Min(0f)] public float AngerPerUnit;
    }

    /// <summary>What the additives in a deal's goods do to it, averaged over the units.</summary>
    public struct AdditiveEffect
    {
        public float PricePercent;
        public float Heat;
        public float Loyalty;
        /// <summary>Hidden anger per unit (steroid-like additives).</summary>
        public float Anger;

        public static AdditiveEffect None => new AdditiveEffect { Heat = 1f };
    }

    /// <summary>
    /// Pure rules for additives (0.1.28). A stack remembers its additive as <see cref="ItemStack.Extra"/>: 0 for none, otherwise the
    /// position in <see cref="BlendSettings.Additives"/> + 1.
    /// </summary>
    public static class AdditiveRules
    {
        public static BlendAdditive Get(int extra, BlendSettings s) =>
            s != null && extra > 0 && extra <= s.Additives.Length ? s.Additives[extra - 1] : null;

        public static string Name(int extra, BlendSettings s) => Get(extra, s)?.Product != null ? Get(extra, s).Product.DisplayName : string.Empty;

        /// <summary>The batch's grade with this additive in it.</summary>
        public static int Grade(int score, int extra, BlendSettings s)
        {
            var a = Get(extra, s);
            return a == null ? score : Mathf.Clamp(Math.Max(score + a.GradeChange, a.MinGrade), 1, 100);
        }

        /// <summary>Takes the additive for a batch (one unit). Nothing to take for none; false when there isn't any.</summary>
        public static bool TryTake(ItemStack[] slots, int extra, ProductCatalog catalog, double now, BlendSettings s)
        {
            if (extra <= 0)
                return true;
            var a = Get(extra, s);
            return a?.Product != null && BlendRules.TryTakeMilk(slots, catalog.IndexOf(a.Product), 1, now);
        }

        /// <summary>The additive in the goods that went out between two snapshots: cinnamon powder makes cinnamon bars.</summary>
        public static int Used(ItemStack[] before, ItemStack[] after)
        {
            foreach (var stack in before)
                if (!stack.IsEmpty && stack.Extra > 0 && Units(before, stack.Extra) > Units(after, stack.Extra))
                    return stack.Extra;
            return 0;
        }

        static int Units(ItemStack[] slots, int extra)
        {
            var sum = 0;
            foreach (var stack in slots)
                if (!stack.IsEmpty && stack.Extra == extra)
                    sum += stack.Quantity;
            return sum;
        }

        /// <summary>The average effect of the units a deal will take, picked the way the deal picks them.</summary>
        public static AdditiveEffect Taken(ItemStack[] slots, int productIndex, int quantity, double now, int wantedDust, BlendSettings s)
        {
            if (slots == null || quantity <= 0)
                return AdditiveEffect.None;
            var work = (ItemStack[])slots.Clone();
            var sum = new AdditiveEffect();
            for (var left = quantity; left > 0;)
            {
                var best = Sales.SalesRules.NextFresh(work, productIndex, now, wantedDust);
                if (best < 0)
                    return AdditiveEffect.None;
                var take = Math.Min(left, work[best].Quantity);
                var a = Get(work[best].Extra, s);
                sum.PricePercent += (a?.PricePercent ?? 0) * take;
                sum.Heat += (a?.HeatMultiplier ?? 1f) * take;
                sum.Loyalty += (a?.LoyaltyBonus ?? 0) * take;
                sum.Anger += (a?.AngerPerUnit ?? 0f) * take;
                work[best].Quantity -= take;
                left -= take;
            }
            sum.PricePercent /= quantity;
            sum.Heat /= quantity;
            sum.Loyalty /= quantity;
            sum.Anger /= quantity;
            return sum;
        }

        /// <summary>A good deal's loyalty with the additive's bonus; a bad deal stays bad.</summary>
        public static int Loyalty(int delta, in AdditiveEffect effect) =>
            delta <= 0 ? delta : delta + (int)Math.Round(effect.Loyalty, MidpointRounding.AwayFromZero);

        /// <summary>Per <see cref="ItemStack.Extra"/>: how well goods with it pass a search.</summary>
        public static float[] SearchFactors(BlendSettings s)
        {
            var factors = new float[(s != null ? s.Additives.Length : 0) + 1];
            factors[0] = 1f;
            for (var i = 1; i < factors.Length; i++)
                factors[i] = s.Additives[i - 1] != null ? s.Additives[i - 1].SearchFactor : 1f;
            return factors;
        }

        // ---------------------------------------------------------------- finding them

        /// <summary>Units in one find: usually one, sometimes two.</summary>
        public static int FindAmount(float roll, BlendSettings s) => roll < s.DoubleFindChance ? 2 : 1;

        /// <summary>The first day there's something in this place again.</summary>
        public static int NextFindDay(int day, BlendSettings s) => day + Math.Max(1, s.FindRefillDays);
    }
}
