using System;
using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Sales;
using UnityEngine;

namespace ProteinUnderground.Runners
{
    public enum HireResult : byte
    {
        Ok,
        Unknown,
        NotOffered,
        AlreadyHired,
        RankTooLow,
        CrewFull,
        NotEnoughMoney,
    }

    /// <summary>What a runner is doing. Synced; the host is the only writer.</summary>
    public enum RunnerStatus : byte
    {
        /// <summary>Waiting at the garage for a job.</summary>
        Idle,
        ToFridge,
        ToCustomer,
        /// <summary>At the meeting spot, waiting for the window or the customer.</summary>
        Waiting,
        Returning,
        /// <summary>Stopped by an officer.</summary>
        Searched,
        Jailed,
        /// <summary>Not paid today: stays home.</summary>
        OffDuty,
    }

    /// <summary>One runner's wage day.</summary>
    public struct WageOutcome
    {
        public bool Paid;
        public bool Quits;
        public int UnpaidDays;
    }

    /// <summary>What a runner carries that officers care about.</summary>
    public enum RunnerCarry : byte
    {
        Nothing,
        Cash,
        Packed,
        Raw,
    }

    /// <summary>How a search of a stopped runner ends.</summary>
    public enum RunnerSearchResult : byte
    {
        TalkedOut,
        Clean,
        CashTaken,
        Caught,
    }

    /// <summary>Pure rules for hired runners (0.1.9).</summary>
    public static class RunnerRules
    {
        /// <summary>Officers key suspicion by client id; runners use ids far above any real client.</summary>
        public const ulong SuspicionKeyBase = 1UL << 40;

        public static ulong SuspicionKey(int customerIndex) => SuspicionKeyBase + (ulong)Math.Max(0, customerIndex);
        public static bool IsRunnerKey(ulong key) => key >= SuspicionKeyBase;
        public static int CustomerFromKey(ulong key) => (int)(key - SuspicionKeyBase);

        // ---------------------------------------------------------------- hiring

        public static int MaxRunners(int rank, RunnerSettings s)
        {
            if (s == null || s.MaxRunnersByRank == null || s.MaxRunnersByRank.Length == 0 || rank < 0)
                return 0;
            return Math.Max(0, s.MaxRunnersByRank[Math.Min(rank, s.MaxRunnersByRank.Length - 1)]);
        }

        /// <summary>Whether a known customer offers to run: loyal enough, the crew has the rank, and they have not offered yet.</summary>
        public static bool ShouldOffer(CustomerDefinition customer, bool known, int loyalty, int rank, bool alreadyOffered, bool employed,
            RunnerSettings s) =>
            customer != null && customer.CanRun && known && !alreadyOffered && !employed && s != null
            && loyalty >= s.OfferLoyalty && rank >= s.OfferRank;

        /// <summary>The checks for hiring, in the order a player should hear about them.</summary>
        public static HireResult CanHire(CustomerDefinition customer, bool offered, bool employed, int employedCount, int rank, int cash,
            RunnerSettings s)
        {
            if (customer == null || s == null || !customer.CanRun)
                return HireResult.Unknown;
            if (employed)
                return HireResult.AlreadyHired;
            if (!offered)
                return HireResult.NotOffered;
            var max = MaxRunners(rank, s);
            if (max <= 0)
                return HireResult.RankTooLow;
            if (employedCount >= max)
                return HireResult.CrewFull;
            if (cash < customer.RunnerSigningFee)
                return HireResult.NotEnoughMoney;
            return HireResult.Ok;
        }

        public static long WithBit(long mask, int index) => index is >= 0 and < 63 ? mask | (1L << index) : mask;
        public static long WithoutBit(long mask, int index) => index is >= 0 and < 63 ? mask & ~(1L << index) : mask;
        public static bool HasBit(long mask, int index) => index is >= 0 and < 63 && (mask & (1L << index)) != 0;

        // ---------------------------------------------------------------- wages

        /// <summary>
        /// One morning's wage for one runner, from the tin. Paid: the tin pays and the unpaid streak resets.
        /// Not paid: they stay home, and after <see cref="RunnerSettings.UnpaidDaysToQuit"/> days in a row they quit.
        /// </summary>
        public static WageOutcome PayWage(ref int tin, int wage, int unpaidDays, RunnerSettings s)
        {
            wage = Math.Max(0, wage);
            if (tin >= wage)
            {
                tin -= wage;
                return new WageOutcome { Paid = true, UnpaidDays = 0 };
            }
            var unpaid = unpaidDays + 1;
            return new WageOutcome { Paid = false, UnpaidDays = unpaid, Quits = unpaid >= Math.Max(1, s.UnpaidDaysToQuit) };
        }

        /// <summary>Tomorrow's wages: what the tin needs to hold so nobody stays home.</summary>
        public static int TotalWages(IEnumerable<int> wages)
        {
            var total = 0;
            foreach (var wage in wages)
                total += Math.Max(0, wage);
            return total;
        }

        // ---------------------------------------------------------------- moving

        /// <param name="wheels">What the cargo bikes make of it, 1 without them.</param>
        public static float WalkSpeed(float speedTrait, RunnerSettings s, float wheels = 1f) =>
            (s.BaseWalkSpeed + Mathf.Clamp01(speedTrait) * s.SpeedPerTrait) * wheels;

        /// <summary>An order a runner on auto picks up: accepted, not someone else's job, and its window opens soon (or is open).</summary>
        public static bool AutoTakes(in Order order, double now, bool claimed, RunnerSettings s) =>
            order.State == OrderState.Accepted && !claimed && now >= order.WindowStart - SalesRules.Hours(s.AutoLeadHours)
            && now <= order.WindowEnd;

        /// <summary>Chance a runner takes a detour on seeing an officer nearby.</summary>
        public static float DetourChance(float stealth) => 0.25f + 0.75f * Mathf.Clamp01(stealth);

        // ---------------------------------------------------------------- stock

        /// <summary>
        /// Takes the units for an order from the fridge into the runner's hands: packed stacks first, then (unless only
        /// packed goods are allowed) raw ones, soonest-to-spoil first. Spoil times move from the fridge's rate to normal.
        /// All or nothing: on false nothing changes.
        /// </summary>
        public static bool TryTakeForOrder(ItemStack[] fridge, int productIndex, int quantity, double now, bool packedOnly,
            float fridgeRate, out ItemStack[] carried, int wantedDust = 0)
        {
            carried = Array.Empty<ItemStack>();
            if (quantity <= 0)
                return false;
            var available = 0;
            foreach (var stack in fridge)
            {
                if (Usable(stack, productIndex, now, packedOnly))
                    available += stack.Quantity;
            }
            if (available < quantity)
                return false;

            var taken = new List<ItemStack>();
            var remaining = quantity;
            while (remaining > 0)
            {
                var best = -1;
                for (var i = 0; i < fridge.Length; i++)
                {
                    if (!Usable(fridge[i], productIndex, now, packedOnly))
                        continue;
                    if (best < 0 || Better(fridge[i], fridge[best], wantedDust))
                        best = i;
                }
                var take = Math.Min(remaining, fridge[best].Quantity);
                var piece = fridge[best];
                piece.Quantity = take;
                piece.SpoilAt = Spoilage.Rebase(piece.SpoilAt, now, fridgeRate, Spoilage.NormalRate);
                taken.Add(piece);
                fridge[best].Quantity -= take;
                if (fridge[best].Quantity <= 0)
                    fridge[best] = ItemStack.Empty;
                remaining -= take;
            }
            carried = taken.ToArray();
            return true;
        }

        /// <summary>
        /// Takes everything an order needs: the protein and, when the order has them, the peptides that go with it. All or nothing:
        /// a runner never leaves with protein but no vials.
        /// </summary>
        public static bool TryTakeForOrder(ItemStack[] fridge, in Order order, int peptideIndex, double now, bool packedOnly,
            float fridgeRate, out ItemStack[] carried)
        {
            carried = Array.Empty<ItemStack>();
            var copy = (ItemStack[])fridge.Clone();
            if (!TryTakeForOrder(copy, order.ProductIndex, order.Quantity, now, packedOnly, fridgeRate, out var protein, order.Dust))
                return false;
            var vials = Array.Empty<ItemStack>();
            if (order.Peptides > 0 && (peptideIndex < 0
                    || !TryTakeForOrder(copy, peptideIndex, order.Peptides, now, packedOnly, fridgeRate, out vials)))
                return false;
            Array.Copy(copy, fridge, fridge.Length);
            carried = new ItemStack[protein.Length + vials.Length];
            protein.CopyTo(carried, 0);
            vials.CopyTo(carried, protein.Length);
            return true;
        }

        static bool Usable(in ItemStack stack, int productIndex, double now, bool packedOnly) =>
            !stack.IsEmpty && stack.ProductIndex == productIndex && !Spoilage.IsSpoiled(stack, now) && (!packedOnly || stack.IsDisguised);

        // Packed before raw; then the dose the customer wants; then the one that spoils first.
        static bool Better(in ItemStack a, in ItemStack b, int wantedDust)
        {
            if (a.IsDisguised != b.IsDisguised)
                return a.IsDisguised;
            var rank = DustRules.Rank(a.Dust, wantedDust) - DustRules.Rank(b.Dust, wantedDust);
            return rank != 0 ? rank < 0 : a.SpoilAt < b.SpoilAt;
        }

        /// <summary>Puts what a runner carried back in the fridge. Returns the units that did not fit (lost).</summary>
        public static int ReturnToFridge(ItemStack[] fridge, ItemStack[] carried, double now, float fridgeRate, ProductCatalog catalog)
        {
            var lost = 0;
            foreach (var stack in carried)
            {
                if (stack.IsEmpty)
                    continue;
                var spoilAt = Spoilage.Rebase(stack.SpoilAt, now, Spoilage.NormalRate, fridgeRate);
                if (!InventoryRules.TryAdd(fridge, stack.ProductIndex, stack.Quantity, spoilAt, now, catalog, stack.Cover, -1, stack.Quality, stack.Grade, stack.Dust, stack.Extra))
                    lost += stack.Quantity;
            }
            return lost;
        }

        // ---------------------------------------------------------------- officers

        public static RunnerCarry Carry(ItemStack[] carried, int cash, bool[] contraband)
        {
            if (carried != null && SearchRules.CarriesUndisguised(carried, contraband))
                return RunnerCarry.Raw;
            if (carried != null)
            {
                foreach (var stack in carried)
                {
                    if (!stack.IsEmpty && SearchRules.IsContraband(stack.ProductIndex, contraband))
                        return RunnerCarry.Packed;
                }
            }
            return cash > 0 ? RunnerCarry.Cash : RunnerCarry.Nothing;
        }

        /// <summary>How fast an officer who sees the runner gets suspicious (0: not at all).</summary>
        public static float NoticeMultiplier(RunnerCarry carry, float stealth, float personal, RunnerSettings s)
        {
            var factor = carry switch
            {
                RunnerCarry.Raw => 1f,
                RunnerCarry.Packed => s.PackedNoticeFactor,
                RunnerCarry.Cash => s.CashNoticeFactor,
                _ => 0f,
            };
            return factor * Mathf.Lerp(s.NoticeAtNoStealth, s.NoticeAtFullStealth, Mathf.Clamp01(stealth)) * Mathf.Max(0f, personal);
        }

        /// <summary>
        /// A stopped runner: they may talk their way out first (stealth); otherwise the search works like a player's,
        /// and anything found is taken. Caught with goods: jail. Only cash on them: the cash goes, they walk.
        /// </summary>
        public static RunnerSearchResult Search(ItemStack[] carried, int cash, float stealth, float[] protection, Func<float> roll,
            bool[] contraband, HeatSettings heat, RunnerSettings s, float[] extraFactor = null)
        {
            if (roll() < Mathf.Clamp01(stealth) * s.TalkOutAtFullStealth)
                return RunnerSearchResult.TalkedOut;
            if (carried != null && carried.Length > 0)
            {
                var outcome = SearchRules.Search(carried, protection, roll, contraband, heat, extraFactor);
                if (outcome.Caught)
                    return RunnerSearchResult.Caught;
            }
            return cash > 0 ? RunnerSearchResult.CashTaken : RunnerSearchResult.Clean;
        }

        public static float CaughtHeat(float personalMultiplier, RunnerSettings s) => s.CaughtDistrictHeat * Mathf.Max(0f, personalMultiplier);

        public static double JailUntil(double now, RunnerSettings s) => now + Math.Max(0f, s.JailHours) / 24.0;

        // ---------------------------------------------------------------- honesty

        /// <summary>The cash a runner keeps for themself from a delivery (0 for an honest one most days).</summary>
        public static int Skim(int cash, float honesty, float chanceRoll, float amountRoll, RunnerSettings s)
        {
            if (cash <= 0 || chanceRoll >= (1f - Mathf.Clamp01(honesty)) * s.SkimChanceAtNoHonesty)
                return 0;
            var share = s.SkimMaxShare * (0.4f + 0.6f * Mathf.Clamp01(amountRoll));
            return Math.Min(cash, Math.Max(1, (int)Math.Round(cash * share)));
        }

        // ---------------------------------------------------------------- texts

        public static string Line(string[] lines, int pick, string name = "", string customer = "", string amount = "",
            string spot = "", int cash = 0, int wage = 0, string officer = "")
        {
            if (lines == null || lines.Length == 0)
                return string.Empty;
            var line = lines[Math.Abs(pick) % lines.Length] ?? string.Empty;
            return line.Replace("{name}", name).Replace("{customer}", customer).Replace("{amount}", amount)
                .Replace("{spot}", spot).Replace("{cash}", cash.ToString())
                .Replace("{wage}", wage.ToString()).Replace("{officer}", string.IsNullOrEmpty(officer) ? "An officer" : officer);
        }

        // ---------------------------------------------------------------- saves

        /// <summary>Saves before version 4 had no runners: the wage tin starts empty and runners take packed goods only.</summary>
        public static void Migrate(int saveVersion, ref bool packedOnly, ref int tin)
        {
            if (saveVersion >= 4)
                return;
            packedOnly = true;
            tin = 0;
        }
    }
}
