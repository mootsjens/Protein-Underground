using System;
using ProteinUnderground.Economy;
using UnityEngine;

namespace ProteinUnderground.Law
{
    /// <summary>Which packing minigame a cover uses.</summary>
    public enum PackStyle : byte
    {
        /// <summary>Pour into a carton, fold the top, seal it, stamp it (milk into oat-milk cartons).</summary>
        Carton,
        /// <summary>Nest the eggs, cover them with tofu, cling film, label (eggs into tofu boxes).</summary>
        Box,
        /// <summary>Scoop powder onto a scale, pour it into a bag, heat-seal it, label it (whey into kale smoothie bags).</summary>
        Powder,
    }

    public enum PackResult : byte
    {
        Ok,
        NotAtBench,
        NoProduct,
        AlreadyWrapped,
        Spoiled,
        NoWrapper,
        TooFast,
        NoRoom,
        /// <summary>The unit was ruined (too many cracked eggs) and thrown away.</summary>
        Ruined,
    }

    /// <summary>How a carton of milk was packed (from the minigame).</summary>
    public struct MilkPack
    {
        /// <summary>How full the carton ended up (0-1).</summary>
        public float Fill;
        /// <summary>Milk spilled on the bench (in cartons, 0-1+).</summary>
        public float Spilled;
        /// <summary>The gable top was folded before both side flaps.</summary>
        public bool Crooked;
        /// <summary>Share of the top seal pressed down (0-1).</summary>
        public float SealCoverage;
        /// <summary>How crooked the stamp was (0 = straight, 1 = worst); negative when skipped.</summary>
        public float StampError;
    }

    /// <summary>How a dozen eggs was packed (from the minigame).</summary>
    public struct EggPack
    {
        public int Cracked;
        public int UnwipedDrips;
        /// <summary>Cups scooped right through the silken tofu (store-bought tofu only, 0.1.11).</summary>
        public int TornCups;
        /// <summary>How crooked the label was (0 = straight, 1 = worst).</summary>
        public float LabelError;
    }

    /// <summary>How a bag of powder was packed (from the minigame).</summary>
    public struct PowderPack
    {
        /// <summary>Grams that ended up in the bag.</summary>
        public float Grams;
        /// <summary>Grams spilled on the bench and on you.</summary>
        public float Spilled;
        /// <summary>Share of the top heat-sealed (0-1).</summary>
        public float SealCoverage;
        /// <summary>How crooked the label was (0 = straight, 1 = worst).</summary>
        public float LabelError;
    }

    /// <summary>Scores, grades, practice and the host's checks for packing at the workbench (pure).</summary>
    public static class PackingRules
    {
        public enum Surface { Standard, Rickety, Reinforced }

        // The two spots on Ron's bench share the upgrade. Barn and folding tables retain their own tuning.
        public static Surface SurfaceFor(int furnitureId, bool upgraded) =>
            furnitureId != 1 ? Surface.Standard : upgraded ? Surface.Reinforced : Surface.Rickety;

        public static float Precision(Surface surface, float practice) => practice * (surface switch
        {
            Surface.Rickety => .74f,
            Surface.Reinforced => 1.25f,
            _ => 1f
        });

        // Smooth, repeatable movement in metres. Applying pressure excites the loose frame.
        public static Vector2 BenchDrift(Surface surface, float seconds, float pressure)
        {
            if (surface != Surface.Rickety) return Vector2.zero;
            float gain = .45f + .55f * Mathf.Clamp01(pressure);
            return new Vector2(.012f * Mathf.Sin(5.4f*seconds) + .004f * Mathf.Sin(11.1f*seconds),
                .006f * Mathf.Sin(7.3f*seconds)) * gain;
        }

        public static float AlignmentTime(Surface surface, float elapsed) =>
            elapsed * (surface == Surface.Rickety ? 1.28f : surface == Surface.Reinforced ? .72f : 1f);

        // Scale the margin above a complete scoop, never the completion point itself.
        public static float TearLimit(float threshold, float precision) =>
            precision < 1f ? 1f + (threshold - 1f) * precision : threshold * precision;

        public static int MilkScore(in MilkPack p, PackingSettings s, float precision = 1f)
        {
            var score = (float)s.MilkBaseScore;
            var fillError = Mathf.Max(0f, Mathf.Abs(p.Fill - s.TargetFill) - s.FillTolerance * precision);
            score -= fillError * 100f * s.FillPenaltyPerPercent;
            score -= Mathf.Max(0f, p.Spilled) * 100f * s.SpillPenaltyPerPercent;
            if (p.Crooked)
                score -= s.CrookedPenalty;
            score -= (1f - Mathf.Clamp01(p.SealCoverage)) * s.SealPenalty;
            if (p.StampError >= 0f)
                score += (1f - Mathf.Clamp01(p.StampError)) * s.StampBonus;
            return Clamp(score);
        }

        public static int EggScore(in EggPack p, PackingSettings s)
        {
            var score = (float)s.EggBaseScore;
            score -= Mathf.Max(0, p.Cracked) * s.CrackPenalty;
            score -= Mathf.Max(0, p.UnwipedDrips) * s.DripPenalty;
            score -= Mathf.Max(0, p.TornCups) * s.TornCupPenalty;
            score -= Mathf.Clamp01(p.LabelError) * s.LabelPenalty;
            return Clamp(score);
        }

        public static int PowderScore(in PowderPack p, PackingSettings s, float precision = 1f)
        {
            var score = (float)s.PowderBaseScore;
            var off = Mathf.Max(0f, Mathf.Abs(p.Grams - s.TargetGrams) - s.GramsTolerance * precision);
            score -= off * s.PenaltyPerGramOff;
            score -= Mathf.Max(0f, p.Spilled) * s.PenaltyPerGramSpilled;
            score -= (1f - Mathf.Clamp01(p.SealCoverage)) * s.PowderSealPenalty;
            score -= Mathf.Clamp01(p.LabelError) * s.PowderLabelPenalty;
            return Clamp(score);
        }

        static int Clamp(float score) => Mathf.Clamp(Mathf.RoundToInt(score), 1, 100);

        public static bool IsRuined(int cracked, PackingSettings s) => cracked >= s.RuinCracks;

        public static PackingSettings.Grade GradeFor(int score, PackingSettings s)
        {
            PackingSettings.Grade best = default;
            var found = false;
            foreach (var grade in s.Grades)
            {
                if (score >= grade.MinScore && (!found || grade.MinScore > best.MinScore))
                {
                    best = grade;
                    found = true;
                }
            }
            return found ? best : new PackingSettings.Grade { Name = "?", Line = string.Empty };
        }

        /// <summary>Timings and tolerances get this much looser once a player has practised a kind of packing.</summary>
        public static float PracticeScale(int unitsPacked, PackingSettings s) =>
            unitsPacked >= s.PracticeUnits ? 1f + s.PracticeLoosen : 1f;

        /// <summary>The stamp or label wobbles back and forth; returns its angle in degrees right now.</summary>
        public static float WobbleAngle(float time, PackingSettings s) =>
            Mathf.Sin(time * s.WobbleSpeed * Mathf.PI * 2f) * s.WobbleDegrees;

        /// <summary>How crooked a stamp or label pressed at this angle is (0-1).</summary>
        public static float WobbleError(float angle, PackingSettings s) =>
            s.WobbleDegrees <= 0f ? 0f : Mathf.Clamp01(Mathf.Abs(angle) / s.WobbleDegrees);

        /// <summary>
        /// Leaving the packing view puts the player back exactly where they stood at the bench, unless something
        /// moved them far away meanwhile on purpose (jail, the end of the day): then they stay there.
        /// </summary>
        public static bool ShouldRestorePose(Vector3 saved, Vector3 current, float maxDrift) =>
            (current - saved).sqrMagnitude <= maxDrift * maxDrift;

        /// <summary>How well a packed stack fools a search: poor packing is found more often, great packing a little less.</summary>
        public static float QualityProtection(float protection, int quality, HeatSettings s)
        {
            if (s == null)
                return protection;
            if (quality < s.LowPackQuality)
                return Mathf.Clamp01(protection * s.LowPackProtectionFactor);
            if (quality >= s.HighPackQuality)
                return Mathf.Clamp01(protection + s.HighPackProtectionBonus);
            return Mathf.Clamp01(protection);
        }

        /// <summary>
        /// The host's check of one packed unit: the player is at the bench, the slot still holds fresh, unwrapped
        /// goods of the cover's product, there is an empty wrapper for it, and it didn't take impossibly little time.
        /// </summary>
        public static PackResult Validate(ItemStack[] slots, int slot, int coverIndex, int[] coverProduct, int[] wrapperProduct,
            bool atBench, float secondsTaken, float minSeconds, double now, ItemStack[] wrapperSlots = null, int[] storeWrapperProduct = null)
        {
            if (!atBench)
                return PackResult.NotAtBench;
            if (coverIndex < 0 || coverIndex >= coverProduct.Length || slot < 0 || slot >= slots.Length || slots[slot].IsEmpty
                || slots[slot].ProductIndex != coverProduct[coverIndex])
                return PackResult.NoProduct;
            if (slots[slot].IsDisguised)
                return PackResult.AlreadyWrapped;
            if (Spoilage.IsSpoiled(slots[slot], now))
                return PackResult.Spoiled;
            if (coverIndex >= wrapperProduct.Length
                || DisguiseRules.PackagingUnits(wrapperSlots ?? slots, coverIndex, wrapperProduct, storeWrapperProduct) < 1)
                return PackResult.NoWrapper;
            if (secondsTaken < minSeconds)
                return PackResult.TooFast;
            return PackResult.Ok;
        }

        /// <summary>
        /// Packs one unit from <paramref name="slot"/>: uses one empty wrapper and puts the unit back as a packed
        /// stack with this quality (merging with packed units of the same cover). A ruined unit is thrown away and
        /// keeps its wrapper. Changes nothing unless the result is <see cref="PackResult.Ok"/> or <see cref="PackResult.Ruined"/>.
        /// With <paramref name="wrapperSlots"/> (the bench shelf at the garage bench, 0.1.10) the wrapper comes from there
        /// instead of from <paramref name="slots"/>. Store-bought packaging (<paramref name="storeWrapperProduct"/>, 0.1.11) is used
        /// first when there is any, and adds <paramref name="storeBonus"/> to the quality: real tofu on top fools more officers.
        /// </summary>
        public static PackResult Apply(ItemStack[] slots, int slot, int coverIndex, int wrapperProduct, int quality, bool ruined,
            double now, ProductCatalog catalog, int usable = -1, ItemStack[] wrapperSlots = null, int storeWrapperProduct = -1, int storeBonus = 0)
        {
            var work = (ItemStack[])slots.Clone();
            var wrapperWork = wrapperSlots != null ? (ItemStack[])wrapperSlots.Clone() : work;
            var unit = work[slot];
            unit.Quantity = 1;
            var rest = work[slot];
            rest.Quantity -= 1;
            work[slot] = rest.Quantity > 0 ? rest : ItemStack.Empty;
            if (ruined)
            {
                Array.Copy(work, slots, slots.Length);
                return PackResult.Ruined;
            }
            if (storeWrapperProduct >= 0 && TakeOne(wrapperWork, storeWrapperProduct))
                quality += Mathf.Max(0, storeBonus);
            else if (!TakeOne(wrapperWork, wrapperProduct))
                return PackResult.NoWrapper;
            if (!InventoryRules.TryAdd(work, unit.ProductIndex, 1, unit.SpoilAt, now, catalog, coverIndex + 1, usable, Mathf.Clamp(quality, 1, 100), unit.Grade, unit.Dust, unit.Extra))
                return PackResult.NoRoom;
            Array.Copy(work, slots, slots.Length);
            if (wrapperSlots != null)
                Array.Copy(wrapperWork, wrapperSlots, wrapperSlots.Length);
            return PackResult.Ok;
        }

        /// <summary>Removes one unit of a product, from its smallest stack (to free a slot sooner).</summary>
        static bool TakeOne(ItemStack[] slots, int productIndex)
        {
            var smallest = -1;
            for (var i = 0; i < slots.Length; i++)
            {
                if (!slots[i].IsEmpty && slots[i].ProductIndex == productIndex && (smallest < 0 || slots[i].Quantity < slots[smallest].Quantity))
                    smallest = i;
            }
            if (smallest < 0)
                return false;
            var stack = slots[smallest];
            stack.Quantity -= 1;
            slots[smallest] = stack.Quantity > 0 ? stack : ItemStack.Empty;
            return true;
        }
    }
}
