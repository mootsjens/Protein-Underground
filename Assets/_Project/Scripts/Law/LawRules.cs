using System;
using ProteinUnderground.Economy;
using UnityEngine;

namespace ProteinUnderground.Law
{
    /// <summary>Personal and district heat (pure).</summary>
    public static class HeatRules
    {
        public const float MaxHeat = 100f;

        public static float Clamp(float heat) => Mathf.Clamp(heat, 0f, MaxHeat);

        public static float Add(float heat, float amount) => Clamp(heat + amount);

        /// <summary>The part of a personal heat gain that also heats up the district.</summary>
        public static float DistrictGain(float personalGain, HeatSettings s) => Mathf.Max(0f, personalGain) * s.DistrictShare;

        public static float Decay(float heat, double gameHours, float perHour) =>
            Clamp(heat - (float)Math.Max(0, gameHours) * perHour);

        /// <summary>Officers notice faster as the district heats up: 1 at heat 0, the settings' multiplier at heat 100.</summary>
        public static float NoticeMultiplier(float districtHeat, HeatSettings s) =>
            1f + (s.DistrictNoticeMultiplier - 1f) * Clamp(districtHeat) / MaxHeat;

        /// <summary>How far an officer notices a player with this much personal heat: further the hotter they are.</summary>
        public static float VisionRangeFor(float playerHeat, HeatSettings s) =>
            s.VisionRange * (1f + Mathf.Max(0f, s.HeatVisionBonus) * Clamp(playerHeat) / MaxHeat);

        public static bool ReserveOfficerOnDuty(float districtHeat, HeatSettings s) => districtHeat >= s.ExtraOfficerHeat;

        /// <summary>Officer suspicion of one player (0-1) after <paramref name="seconds"/>.</summary>
        public static float StepSuspicion(float suspicion, bool seesContraband, float seconds, float noticeMultiplier, HeatSettings s)
        {
            var change = seesContraband ? s.SuspicionPerSecond * noticeMultiplier : -s.SuspicionDecayPerSecond;
            return Mathf.Clamp01(suspicion + change * seconds);
        }

        /// <summary>Only officers in front of the player can be the intended recipient.</summary>
        public static bool GestureDirectedAt(Vector3 player, Vector3 forward, Vector3 officer)
        {
            var direction = Vector3.ProjectOnPlane(officer - player, Vector3.up);
            var facing = Vector3.ProjectOnPlane(forward, Vector3.up);
            return Vector3.Dot(facing.normalized, direction.normalized) >= Mathf.Cos(40f * Mathf.Deg2Rad);
        }

        /// <summary>Whether a point is inside a vision cone (range and full angle in degrees), ignoring walls.</summary>
        public static bool InVisionCone(Vector3 eye, Vector3 forward, Vector3 target, float range, float angle)
        {
            var offset = target - eye;
            if (offset.sqrMagnitude > range * range)
                return false;
            var flat = new Vector3(offset.x, 0f, offset.z);
            var look = new Vector3(forward.x, 0f, forward.z);
            if (flat.sqrMagnitude < 0.01f)
                return true;
            return Vector3.Angle(look, flat) <= angle * 0.5f;
        }
    }

    /// <summary>Covers: packing stacks, the Ministry's flags and how well a cover protects (pure).</summary>
    public static class DisguiseRules
    {
        public const float MaxFlag = 100f;

        public static float EffectiveProtection(CoverDefinition cover, float flag) =>
            cover == null ? 0f : EffectiveProtection(cover.Protection, cover.FlaggedProtectionLoss, flag);

        public static float EffectiveProtection(float protection, float flaggedLoss, float flag) =>
            Mathf.Clamp01(protection * (1f - flaggedLoss * Mathf.Clamp(flag, 0f, MaxFlag) / MaxFlag));

        public static float AddUses(float flag, int uses, float flagPerUse) => Mathf.Clamp(flag + uses * flagPerUse, 0f, MaxFlag);

        public static float Decay(float flag, double gameDays, float perDay) =>
            Mathf.Clamp(flag - (float)Math.Max(0, gameDays) * perDay, 0f, MaxFlag);

        public static bool CrossedWarning(float before, float after, float warningLevel) => before < warningLevel && after >= warningLevel;

        /// <summary>The cover that disguises a product, or -1. <paramref name="coverProduct"/> holds each cover's product index.</summary>
        public static int CoverFor(int productIndex, int[] coverProduct)
        {
            if (productIndex < 0)
                return -1;
            for (var c = 0; c < coverProduct.Length; c++)
            {
                if (coverProduct[c] == productIndex)
                    return c;
            }
            return -1;
        }

        /// <summary>What a bundle of empty wrappers costs at this price per wrapper (whole dollars, rounded).</summary>
        public static int BundleCost(float unitPrice, int bundleSize) =>
            Mathf.Max(0, Mathf.RoundToInt(unitPrice * Mathf.Max(0, bundleSize)));

        /// <summary>Empty wrappers of one product in the backpack (all stacks together).</summary>
        public static int CountUnits(ItemStack[] slots, int productIndex)
        {
            var units = 0;
            if (productIndex < 0)
                return 0;
            foreach (var stack in slots)
            {
                if (!stack.IsEmpty && stack.ProductIndex == productIndex)
                    units += stack.Quantity;
            }
            return units;
        }

        /// <summary>Why a stack can or can't be wrapped right now.</summary>
        public enum WrapCheck : byte
        {
            Ok,
            Nothing,
            AlreadyWrapped,
            Spoiled,
            NoCover,
            NeedWrappers,
        }

        /// <summary>
        /// Whether the stack in <paramref name="slot"/> can be packed: fresh, not packed yet, a cover exists for
        /// its product and there is at least one empty wrapper of that cover (one per unit packed): in the backpack, or in
        /// <paramref name="wrapperSlots"/> when given (the garage bench packs from the bench shelf, 0.1.10).
        /// <paramref name="wrapperProduct"/> holds each cover's wrapper product index; <paramref name="storeWrapperProduct"/> (when
        /// given) each cover's store-bought packaging (a rinsed carton, a block of silken tofu), which works too (0.1.11).
        /// </summary>
        public static WrapCheck CheckWrap(ItemStack[] slots, int slot, int[] coverProduct, int[] wrapperProduct, double now, out int coverIndex,
            ItemStack[] wrapperSlots = null, int[] storeWrapperProduct = null)
        {
            coverIndex = -1;
            if (slot < 0 || slot >= slots.Length || slots[slot].IsEmpty)
                return WrapCheck.Nothing;
            var stack = slots[slot];
            if (stack.IsDisguised)
                return WrapCheck.AlreadyWrapped;
            if (Spoilage.IsSpoiled(stack, now))
                return WrapCheck.Spoiled;
            coverIndex = CoverFor(stack.ProductIndex, coverProduct);
            if (coverIndex < 0 || coverIndex >= wrapperProduct.Length
                || (wrapperProduct[coverIndex] < 0 && StoreWrapperOf(coverIndex, storeWrapperProduct) < 0))
                return WrapCheck.NoCover;
            return PackagingUnits(wrapperSlots ?? slots, coverIndex, wrapperProduct, storeWrapperProduct) >= 1 ? WrapCheck.Ok : WrapCheck.NeedWrappers;
        }

        /// <summary>Units of a cover's packaging, crate wrappers and store-bought packaging together.</summary>
        public static int PackagingUnits(ItemStack[] slots, int coverIndex, int[] wrapperProduct, int[] storeWrapperProduct)
        {
            var units = coverIndex >= 0 && coverIndex < wrapperProduct.Length ? CountUnits(slots, wrapperProduct[coverIndex]) : 0;
            var store = StoreWrapperOf(coverIndex, storeWrapperProduct);
            if (store >= 0 && (coverIndex >= wrapperProduct.Length || store != wrapperProduct[coverIndex]))
                units += CountUnits(slots, store);
            return units;
        }

        /// <summary>A cover's store-bought packaging product, or -1.</summary>
        public static int StoreWrapperOf(int coverIndex, int[] storeWrapperProduct) =>
            storeWrapperProduct != null && coverIndex >= 0 && coverIndex < storeWrapperProduct.Length ? storeWrapperProduct[coverIndex] : -1;

        /// <summary>Whether the next unit of this cover is packed in store-bought packaging: it is used first, when there is any.</summary>
        public static bool UsesStorePackaging(ItemStack[] wrapperSource, int coverIndex, int[] storeWrapperProduct) =>
            wrapperSource != null && CountUnits(wrapperSource, StoreWrapperOf(coverIndex, storeWrapperProduct)) >= 1;

        /// <summary>The first stack that could be packed right now, or -1.</summary>
        public static int NextWrappable(ItemStack[] slots, int[] coverProduct, int[] wrapperProduct, double now, ItemStack[] wrapperSlots = null,
            int[] storeWrapperProduct = null)
        {
            for (var i = 0; i < slots.Length; i++)
            {
                if (CheckWrap(slots, i, coverProduct, wrapperProduct, now, out _, wrapperSlots, storeWrapperProduct) == WrapCheck.Ok)
                    return i;
            }
            return -1;
        }

    }

    public enum SearchKind : byte
    {
        Patrol,
        Checkpoint,
        /// <summary>The officer watched you hand goods over: anything illegal on you, packed or not, and you go to jail.</summary>
        Witnessed,
        /// <summary>A sniffer dog is involved: every box gets opened, whatever it says on the outside.</summary>
        Sniffed,
    }

    public enum SearchVerdict : byte
    {
        WavedThrough,
        Clean,
        Caught,
        Arrested,
    }

    public struct SearchOutcome
    {
        public bool Caught;
        public int StacksFound;
        public int UnitsFound;
    }

    /// <summary>
    /// Checkpoint chance, what a search finds, fines and arrests (pure). <c>contraband</c> masks say which
    /// products are banned, by catalog index; null means every product is (empty wrappers are not).
    /// </summary>
    public static class SearchRules
    {
        public static bool IsContraband(int productIndex, bool[] contraband) =>
            contraband == null || productIndex < 0 || productIndex >= contraband.Length || contraband[productIndex];

        /// <summary>A stack an officer would take: banned and not wrapped.</summary>
        public static bool IsExposed(ItemStack stack, bool[] contraband = null) =>
            !stack.IsEmpty && !stack.IsDisguised && IsContraband(stack.ProductIndex, contraband);

        public static int UndisguisedUnits(ItemStack[] slots, bool[] contraband = null)
        {
            var units = 0;
            foreach (var stack in slots)
            {
                if (IsExposed(stack, contraband))
                    units += stack.Quantity;
            }
            return units;
        }

        public static bool CarriesUndisguised(ItemStack[] slots, bool[] contraband = null) => UndisguisedUnits(slots, contraband) > 0;

        /// <summary>The Kevin Job (0.1.31): packed goods and nothing in the open, so the day-one checkpoint check shows packing works.</summary>
        public static bool StoryCheckpoint(ItemStack[] slots, bool[] contraband = null)
        {
            var packed = false;
            foreach (var stack in slots)
            {
                if (IsExposed(stack, contraband))
                    return false;
                if (!stack.IsEmpty && stack.IsDisguised && IsContraband(stack.ProductIndex, contraband))
                    packed = true;
            }
            return packed;
        }

        /// <summary>Harmless units (empty wrappers) in the backpack.</summary>
        public static int LooseWrapperUnits(ItemStack[] slots, bool[] contraband)
        {
            var units = 0;
            foreach (var stack in slots)
            {
                if (!stack.IsEmpty && !IsContraband(stack.ProductIndex, contraband))
                    units += stack.Quantity;
            }
            return units;
        }

        /// <summary>Whether a searching officer remarks on the pile of empty wrappers (and adds a little heat).</summary>
        public static bool TooManyWrappers(ItemStack[] slots, bool[] contraband, HeatSettings s) =>
            contraband != null && LooseWrapperUnits(slots, contraband) >= s.LooseWrapperThreshold;

        /// <summary>Chance (0-1) that the checkpoint officer searches a player walking through the gate.</summary>
        /// <param name="protection">Effective protection of each cover right now (index = cover index).</param>
        /// <param name="productMultiplier">Decree search multiplier per product index (null: none).</param>
        public static float CheckpointChance(float heat, ItemStack[] slots, float[] protection, HeatSettings s, float[] productMultiplier = null,
            bool[] contraband = null)
        {
            var chance = s.CheckpointBaseChance + HeatRules.Clamp(heat) * s.CheckpointChancePerHeat;
            foreach (var stack in slots)
            {
                if (stack.IsEmpty || !IsContraband(stack.ProductIndex, contraband))
                    continue;
                var m = productMultiplier != null && stack.ProductIndex < productMultiplier.Length ? productMultiplier[stack.ProductIndex] : 1f;
                if (!stack.IsDisguised)
                {
                    chance += stack.Quantity * s.CheckpointChancePerUnit * m;
                    continue;
                }
                var p = PackingRules.QualityProtection(stack.CoverIndex < protection.Length ? protection[stack.CoverIndex] : 0f, stack.PackQuality, s);
                chance += stack.Quantity * s.CheckpointChancePerDisguisedUnit * (1f - p) * m;
            }
            return Mathf.Clamp(chance, 0f, s.CheckpointMaxChance);
        }

        /// <summary>
        /// A search: unwrapped contraband is always found; a wrapped stack is missed when its roll is below
        /// the cover's protection. Harmless items (empty wrappers) are left alone. Found stacks are confiscated.
        /// With <paramref name="s"/>, the packing quality of each stack raises or lowers that protection.
        /// </summary>
        /// <param name="roll">Returns a number in [0, 1) for each disguised stack.</param>
        /// <param name="extraFactor">Per additive in the goods (0.1.28): multiplies the protection, because some of them glow.</param>
        public static SearchOutcome Search(ItemStack[] slots, float[] protection, Func<float> roll, bool[] contraband = null, HeatSettings s = null,
            float[] extraFactor = null)
        {
            var outcome = new SearchOutcome();
            for (var i = 0; i < slots.Length; i++)
            {
                var stack = slots[i];
                if (stack.IsEmpty || !IsContraband(stack.ProductIndex, contraband))
                    continue;
                if (stack.IsDisguised)
                {
                    var p = PackingRules.QualityProtection(stack.CoverIndex < protection.Length ? protection[stack.CoverIndex] : 0f, stack.PackQuality, s);
                    if (extraFactor != null && stack.Extra > 0 && stack.Extra < extraFactor.Length)
                        p *= extraFactor[stack.Extra];
                    if (roll() < p)
                        continue;
                }
                outcome.StacksFound++;
                outcome.UnitsFound += stack.Quantity;
                slots[i] = ItemStack.Empty;
            }
            outcome.Caught = outcome.StacksFound > 0;
            return outcome;
        }

        /// <summary>Contraband units on someone, packed or not: what an officer who saw the deal finds.</summary>
        public static int ContrabandUnits(ItemStack[] slots, bool[] contraband = null)
        {
            var units = 0;
            foreach (var stack in slots)
            {
                if (!stack.IsEmpty && IsContraband(stack.ProductIndex, contraband))
                    units += stack.Quantity;
            }
            return units;
        }

        /// <summary>Removes everything (on arrest), wrappers too. Returns the contraband units taken.</summary>
        public static int ConfiscateAll(ItemStack[] slots, bool[] contraband = null)
        {
            var units = 0;
            for (var i = 0; i < slots.Length; i++)
            {
                if (slots[i].IsEmpty)
                    continue;
                if (IsContraband(slots[i].ProductIndex, contraband))
                    units += slots[i].Quantity;
                slots[i] = ItemStack.Empty;
            }
            return units;
        }

        /// <summary>A share of the team's cash, at least the minimum, never more than the team has.</summary>
        /// <param name="multiplier">From decrees (friendlier officers fine less).</param>
        public static int Fine(int cash, HeatSettings s, float multiplier = 1f)
        {
            if (cash <= 0)
                return 0;
            var fine = Math.Max(s.MinimumFine, (int)Math.Floor(cash * (double)s.FineShare));
            fine = (int)Math.Round(fine * Math.Max(0f, multiplier));
            return Math.Min(cash, fine);
        }

        public static bool ShouldArrest(float heatWhenCaught, HeatSettings s) => heatWhenCaught >= s.ArrestHeat;

        public static string Pick(string[] lines, int index) =>
            lines == null || lines.Length == 0 ? string.Empty : lines[((index % lines.Length) + lines.Length) % lines.Length];
    }

    public enum BailResult : byte
    {
        Ok,
        NotJailed,
        OwnBail,
        NotEnoughCash,
        TooFar,
    }

    /// <summary>Jail time, release and bail (pure).</summary>
    public static class JailRules
    {
        public static double ReleaseTime(double now, HeatSettings s) => now + Math.Max(0f, s.JailHours) / 24.0;

        public static bool ShouldRelease(double now, double releaseAt) => now >= releaseAt;

        public static float HeatAfterRelease(float heat, HeatSettings s) => HeatRules.Clamp(heat * s.ReleaseHeatFactor);

        public static BailResult CheckBail(ulong payer, ulong prisoner, bool prisonerJailed, bool payerAtDesk, int cash, HeatSettings s)
        {
            if (!prisonerJailed)
                return BailResult.NotJailed;
            if (payer == prisoner)
                return BailResult.OwnBail;
            if (!payerAtDesk)
                return BailResult.TooFar;
            return cash < s.Bail ? BailResult.NotEnoughCash : BailResult.Ok;
        }

        /// <summary>"2h 15m" of game time left.</summary>
        public static string FormatTimeLeft(double days)
        {
            var minutes = (int)Math.Ceiling(Math.Max(0, days) * 24 * 60 - 1e-6);
            return minutes >= 60 ? $"{minutes / 60}h {minutes % 60:00}m" : $"{minutes}m";
        }
    }
}
