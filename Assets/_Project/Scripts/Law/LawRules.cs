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

        public static bool ReserveOfficerOnDuty(float districtHeat, HeatSettings s) => districtHeat >= s.ExtraOfficerHeat;

        /// <summary>Officer suspicion of one player (0-1) after <paramref name="seconds"/>.</summary>
        public static float StepSuspicion(float suspicion, bool seesContraband, float seconds, float noticeMultiplier, HeatSettings s)
        {
            var change = seesContraband ? s.SuspicionPerSecond * noticeMultiplier : -s.SuspicionDecayPerSecond;
            return Mathf.Clamp01(suspicion + change * seconds);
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
        /// Whether the stack in <paramref name="slot"/> can be wrapped: fresh, not wrapped yet, a cover exists for
        /// its product and the backpack holds one empty wrapper of that cover per unit.
        /// <paramref name="wrapperProduct"/> holds each cover's wrapper product index.
        /// </summary>
        public static WrapCheck CheckWrap(ItemStack[] slots, int slot, int[] coverProduct, int[] wrapperProduct, double now, out int coverIndex)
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
            if (coverIndex < 0 || coverIndex >= wrapperProduct.Length || wrapperProduct[coverIndex] < 0)
                return WrapCheck.NoCover;
            return CountUnits(slots, wrapperProduct[coverIndex]) >= stack.Quantity ? WrapCheck.Ok : WrapCheck.NeedWrappers;
        }

        /// <summary>The first stack that could be wrapped right now, or -1.</summary>
        public static int NextWrappable(ItemStack[] slots, int[] coverProduct, int[] wrapperProduct, double now)
        {
            for (var i = 0; i < slots.Length; i++)
            {
                if (CheckWrap(slots, i, coverProduct, wrapperProduct, now, out _) == WrapCheck.Ok)
                    return i;
            }
            return -1;
        }

        /// <summary>
        /// Wraps the stack in <paramref name="slot"/>: uses one empty wrapper per unit (taken from the smallest
        /// wrapper stacks first) and marks the stack as disguised. Returns false and changes nothing if it can't.
        /// </summary>
        public static bool TryWrap(ItemStack[] slots, int slot, int[] coverProduct, int[] wrapperProduct, double now, out int coverIndex)
        {
            if (CheckWrap(slots, slot, coverProduct, wrapperProduct, now, out coverIndex) != WrapCheck.Ok)
                return false;
            var wrapper = wrapperProduct[coverIndex];
            var needed = slots[slot].Quantity;
            while (needed > 0)
            {
                var smallest = -1;
                for (var i = 0; i < slots.Length; i++)
                {
                    if (!slots[i].IsEmpty && slots[i].ProductIndex == wrapper && (smallest < 0 || slots[i].Quantity < slots[smallest].Quantity))
                        smallest = i;
                }
                var take = Math.Min(needed, slots[smallest].Quantity);
                var from = slots[smallest];
                from.Quantity -= take;
                slots[smallest] = from.Quantity > 0 ? from : ItemStack.Empty;
                needed -= take;
            }
            var stack = slots[slot];
            stack.Cover = coverIndex + 1;
            slots[slot] = stack;
            return true;
        }

        /// <summary>
        /// The garage workbench: wraps every stack it can with the backpack's own empty wrappers.
        /// Returns how many stacks went into each cover.
        /// </summary>
        public static int[] Pack(ItemStack[] slots, int[] coverProduct, int[] wrapperProduct, double now)
        {
            var uses = new int[coverProduct.Length];
            for (var i = 0; i < slots.Length; i++)
            {
                if (TryWrap(slots, i, coverProduct, wrapperProduct, now, out var cover))
                    uses[cover]++;
            }
            return uses;
        }

        /// <summary>How many stacks a pack at the workbench would wrap right now.</summary>
        public static int CountPackable(ItemStack[] slots, int[] coverProduct, int[] wrapperProduct, double now)
        {
            var copy = (ItemStack[])slots.Clone();
            var total = 0;
            foreach (var used in Pack(copy, coverProduct, wrapperProduct, now))
                total += used;
            return total;
        }

        /// <summary>Real seconds to wrap a stack by hand.</summary>
        public static float WrapSeconds(int quantity, HeatSettings s) => Math.Max(1, quantity) * s.WrapSecondsPerUnit;
    }

    public enum SearchKind : byte
    {
        Patrol,
        Checkpoint,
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
                var p = stack.CoverIndex < protection.Length ? protection[stack.CoverIndex] : 0f;
                chance += stack.Quantity * s.CheckpointChancePerDisguisedUnit * (1f - p) * m;
            }
            return Mathf.Clamp(chance, 0f, s.CheckpointMaxChance);
        }

        /// <summary>
        /// A search: unwrapped contraband is always found; a wrapped stack is missed when its roll is below
        /// the cover's protection. Harmless items (empty wrappers) are left alone. Found stacks are confiscated.
        /// </summary>
        /// <param name="roll">Returns a number in [0, 1) for each disguised stack.</param>
        public static SearchOutcome Search(ItemStack[] slots, float[] protection, Func<float> roll, bool[] contraband = null)
        {
            var outcome = new SearchOutcome();
            for (var i = 0; i < slots.Length; i++)
            {
                var stack = slots[i];
                if (stack.IsEmpty || !IsContraband(stack.ProductIndex, contraband))
                    continue;
                if (stack.IsDisguised)
                {
                    var p = stack.CoverIndex < protection.Length ? protection[stack.CoverIndex] : 0f;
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
