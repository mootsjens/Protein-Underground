using System;
using System.Text;
using ProteinUnderground.Economy;
using UnityEngine;

namespace ProteinUnderground.Powder
{
    /// <summary>How one batch went at the blender (from the hands-on job).</summary>
    public struct BlendResult
    {
        /// <summary>How full the jug was (share, 0-1+).</summary>
        public float Fill;
        /// <summary>Seconds the motor ran over the green zone.</summary>
        public float BurnSeconds;
        /// <summary>Seconds early (negative) or late (positive) off the drying lamp.</summary>
        public float DryError;
    }

    /// <summary>Pure rules for homemade powder (0.1.23): the batch, its score, noise, price and the brand name.</summary>
    public static class BlendRules
    {
        public const int MaxNameLength = 22;

        // ---------------------------------------------------------------- the job

        /// <summary>How much milk runs into the jug this frame after holding for <paramref name="heldSeconds"/>.</summary>
        public static float FillStep(float heldSeconds, float deltaTime, BlendSettings s) =>
            Mathf.Max(0f, deltaTime) * (s.FillRate + Mathf.Max(0f, heldSeconds) * s.FillSpeedUp);

        public static float SpeedStep(float speed, bool held, float deltaTime, BlendSettings s) =>
            Mathf.Clamp01(speed + (held ? s.SpinUp : -s.SpinDown) * Mathf.Max(0f, deltaTime));

        /// <summary>The middle of the green zone at this moment: it wanders, so you can't just hold still.</summary>
        public static float ZoneAt(float time, BlendSettings s) =>
            Mathf.Clamp(s.ZoneCentre + Mathf.Sin(time * s.ZoneDriftSpeed * Mathf.PI * 2f) * s.ZoneDrift, s.ZoneHalf, 1f - s.ZoneHalf);

        /// <summary>-1 below the zone, 0 in it, 1 above it.</summary>
        public static int ZoneSide(float speed, float zone, BlendSettings s) =>
            speed < zone - s.ZoneHalf ? -1 : speed > zone + s.ZoneHalf ? 1 : 0;

        public static int Score(in BlendResult r, BlendSettings s)
        {
            var score = 100f;
            score -= Mathf.Max(0f, Mathf.Abs(r.Fill - s.FillTarget) - s.FillTolerance) * 100f * s.PenaltyPerFillPercent;
            score -= Mathf.Max(0f, r.BurnSeconds) * s.PenaltyPerBurnSecond;
            score -= Mathf.Max(0f, Mathf.Abs(r.DryError) - s.DryTolerance) * s.PenaltyPerDrySecond;
            return float.IsNaN(score) ? 1 : Mathf.Clamp(Mathf.RoundToInt(score), 1, 100);
        }

        // ---------------------------------------------------------------- the batch (host)

        public static int Tubs(int score, BlendSettings s) => s.TubsPerBatch + (score >= s.BonusTubScore ? 1 : 0);

        public static int Licence(int feePerUnit, BlendSettings s) => Math.Max(0, feePerUnit) * Math.Max(0, s.LicenceUnits);

        /// <summary>Takes the milk for a batch, soonest to spoil first. Spoiled milk doesn't count. All or nothing.</summary>
        public static bool TryTakeMilk(ItemStack[] slots, int milk, int quantity, double now)
        {
            if (quantity <= 0 || Sales.SalesRules.CountFresh(slots, milk, now) < quantity)
                return false;
            return Sales.SalesRules.TryTakeFresh(slots, milk, quantity, now, Spoilage.NormalRate, 1f, out _);
        }

        /// <summary>Whether the tubs of even a perfect batch fit once its milk is out of the backpack.</summary>
        public static bool WillFit(ItemStack[] slotsWithoutMilk, int powder, double now, ProductCatalog catalog, int usable, BlendSettings s)
        {
            var product = catalog.Get(powder);
            return product != null && InventoryRules.CanAdd(slotsWithoutMilk, powder, s.TubsPerBatch + 1,
                Spoilage.SpoilTimeForNew(now, product.ShelfLifeDays, Spoilage.NormalRate), now, catalog, usable);
        }

        // ---------------------------------------------------------------- recipes (0.1.24)

        /// <summary>Powder, as a recipe: the milk and tubs from the settings, all three steps, and the brand.</summary>
        public static BlendRecipe PowderRecipe(ProductDefinition milk, ProductDefinition powder, BlendSettings s) => new BlendRecipe
        {
            Name = "Powder",
            Product = powder,
            Inputs = new[] { new BlendIngredient { Product = milk, Quantity = s.MilkPerBatch } },
            Yield = s.TubsPerBatch,
            FillLabel = "MILK",
            FillWhat = "milk",
            Dry = true,
            DryLabel = "LAMP",
            DryText = "3/3  DRY: click when it's golden.",
            MinBatchSeconds = s.MinBatchSeconds,
            MixColor = new Color(0.97f, 0.95f, 0.88f),
            DoneColor = new Color(0.96f, 0.8f, 0.42f),
        };

        /// <summary>Units of a batch: the recipe's yield, one more for a really good one.</summary>
        public static int Yield(int score, BlendRecipe r, BlendSettings s) =>
            r == null ? 0 : Math.Max(1, r.Yield) + (score >= s.BonusTubScore ? 1 : 0);

        public static int Steps(BlendRecipe r) => r != null && r.Dry ? 3 : 2;

        /// <summary>Fresh units this ingredient can take from, the stand-in included.</summary>
        public static int Have(ItemStack[] slots, BlendIngredient input, ProductCatalog catalog, double now)
        {
            if (slots == null || input == null || catalog == null)
                return 0;
            var have = input.Product != null ? Sales.SalesRules.CountFresh(slots, catalog.IndexOf(input.Product), now) : 0;
            if (input.Or != null && input.Or != input.Product)
                have += Sales.SalesRules.CountFresh(slots, catalog.IndexOf(input.Or), now);
            return have;
        }

        public static bool HasInputs(ItemStack[] slots, BlendRecipe r, ProductCatalog catalog, double now)
        {
            if (r == null || r.Product == null || r.Inputs == null || r.Inputs.Length == 0)
                return false;
            foreach (var input in r.Inputs)
                if (input == null || Have(slots, input, catalog, now) < Math.Max(1, input.Quantity))
                    return false;
            return true;
        }

        /// <summary>Takes everything a batch needs, soonest to spoil first, the product before its stand-in. Spoiled goods don't
        /// count. All or nothing.</summary>
        public static bool TryTakeInputs(ItemStack[] slots, BlendRecipe r, ProductCatalog catalog, double now)
        {
            if (!HasInputs(slots, r, catalog, now))
                return false;
            var work = (ItemStack[])slots.Clone();
            foreach (var input in r.Inputs)
            {
                var need = Math.Max(1, input.Quantity);
                var main = catalog.IndexOf(input.Product);
                var first = Math.Min(need, Sales.SalesRules.CountFresh(work, main, now));
                if (first > 0 && !TryTakeMilk(work, main, first, now))
                    return false;
                need -= first;
                if (need > 0 && (input.Or == null || !TryTakeMilk(work, catalog.IndexOf(input.Or), need, now)))
                    return false;
            }
            Array.Copy(work, slots, slots.Length);
            return true;
        }

        /// <summary>Units of Pump Dust a batch with this dose takes (0.1.27).</summary>
        public static int DustUnits(int dose, BlendSettings s) =>
            dose <= 0 ? 0 : dose == Sales.DustRules.Pinch ? Math.Max(1, s.PinchUnits) : Math.Max(1, s.ScoopUnits);

        /// <summary>Takes the dust for a dose. Nothing to take for none; false when there isn't enough.</summary>
        public static bool TryTakeDust(ItemStack[] slots, int dose, ProductCatalog catalog, double now, BlendSettings s)
        {
            var units = DustUnits(dose, s);
            return units == 0 || (s.Dust != null && TryTakeMilk(slots, catalog.IndexOf(s.Dust), units, now));
        }

        /// <summary>"4 litres of milk", "1 tub of whey protein (or homemade powder) + 1 dozen eggs".</summary>
        public static string Describe(BlendRecipe r)
        {
            if (r?.Inputs == null)
                return string.Empty;
            var b = new StringBuilder();
            foreach (var input in r.Inputs)
            {
                if (input?.Product == null)
                    continue;
                if (b.Length > 0)
                    b.Append(" + ");
                b.Append(input.Product.FormatAmount(Math.Max(1, input.Quantity)));
                if (input.Or != null)
                    b.Append(" (or ").Append(input.Or.SaleNameInText).Append(')');
            }
            return b.ToString();
        }

        /// <summary>Whether a perfect batch fits once its ingredients are out of the backpack (wrapped, when it's made wrapped).</summary>
        public static bool WillFit(ItemStack[] slotsWithoutInputs, BlendRecipe r, int cover, double now, ProductCatalog catalog, int usable, BlendSettings s,
            int extraUnits = 0, int dust = 0, int extra = 0)
        {
            var index = r != null ? catalog.IndexOf(r.Product) : -1;
            if (index < 0)
                return false;
            var spoilAt = Spoilage.SpoilTimeForNew(now, r.Product.ShelfLifeDays, Spoilage.NormalRate);
            return InventoryRules.TryAdd((ItemStack[])slotsWithoutInputs.Clone(), index, Yield(100, r, s) + extraUnits, spoilAt, now, catalog, cover, usable, 100, 100, dust, extra);
        }

        // ---------------------------------------------------------------- noise

        /// <param name="multiplier">From decrees and street events (0.1.33: quieter in a power cut).</param>
        public static float HearRadius(bool curfew, BlendSettings s, float multiplier = 1f) =>
            s.HearRadius * (curfew ? Mathf.Max(1f, s.CurfewRadiusMultiplier) : 1f) * Mathf.Max(0f, multiplier);

        public static bool Hears(Vector3 officer, Vector3 blender, bool curfew, BlendSettings s, float multiplier = 1f)
        {
            var d = officer - blender;
            d.y = 0f;
            return d.magnitude <= HearRadius(curfew, s, multiplier);
        }

        // ---------------------------------------------------------------- what it's worth

        public static PowderGrade GradeFor(int score, BlendSettings s)
        {
            PowderGrade best = null;
            foreach (var grade in s.Grades)
            {
                if (grade != null && score >= grade.MinScore && (best == null || grade.MinScore > best.MinScore))
                    best = grade;
            }
            return best ?? new PowderGrade();
        }

        /// <summary>Added to the agreed price for the grade and the flavour (negative for gritty powder).</summary>
        public static int PriceChange(int price, int score, PowderFlavour flavour, BlendSettings s, float extraPercent = 0f)
        {
            var percent = GradeFor(score, s).PricePercent + (flavour != null ? flavour.PricePercent : 0) + extraPercent;
            return Math.Max(-price, (int)Math.Round(price * percent / 100.0, MidpointRounding.AwayFromZero));
        }

        /// <summary>The average grade of the units a deal will take, picked as the deal picks them (soonest to spoil first);
        /// 0 when there isn't enough.</summary>
        public static int GradeTaken(ItemStack[] slots, int productIndex, int quantity, double now, int wantedDust = 0)
        {
            if (slots == null || quantity <= 0)
                return 0;
            var work = (ItemStack[])slots.Clone();
            var remaining = quantity;
            var sum = 0.0;
            while (remaining > 0)
            {
                var best = Sales.SalesRules.NextFresh(work, productIndex, now, wantedDust);
                if (best < 0)
                    return 0;
                var take = Math.Min(remaining, work[best].Quantity);
                sum += work[best].Grade * (double)take;
                work[best].Quantity -= take;
                remaining -= take;
            }
            return (int)Math.Round(sum / quantity);
        }

        // ---------------------------------------------------------------- the brand

        /// <summary>A brand name anyone can send: letters, digits and a few signs, single spaces, not too long. No rich text.</summary>
        public static string CleanName(string name, string fallback)
        {
            if (string.IsNullOrWhiteSpace(name))
                return fallback;
            var b = new StringBuilder(MaxNameLength);
            foreach (var c in name.Trim())
            {
                if (b.Length >= MaxNameLength)
                    break;
                if (char.IsWhiteSpace(c))
                {
                    if (b.Length > 0 && b[b.Length - 1] != ' ')
                        b.Append(' ');
                }
                else if (!char.IsSurrogate(c) && (char.IsLetterOrDigit(c) || "'&!-.+%#".IndexOf(c) >= 0))
                    b.Append(c);
            }
            var clean = b.ToString().Trim();
            return clean.Length == 0 ? fallback : clean;
        }

        public static int CleanFlavour(int flavour, BlendSettings s) => flavour >= 0 && flavour < s.Flavours.Length ? flavour : 0;
    }
}
