using System;
using System.Collections.Generic;
using ProteinUnderground.Economy;

namespace ProteinUnderground.Progress
{
    public enum UpgradeResult : byte
    {
        Ok,
        Unknown,
        AlreadyOwned,
        RankTooLow,
        LoanNotPaid,
        NotEnoughMoney,
        /// <summary>Another catalogue entry comes first (the blender needs the garage).</summary>
        NeedsOther,
    }

    /// <summary>What happens to the loan when a day ends.</summary>
    public struct DeadlineResult
    {
        public bool Missed;
        public int Owed;
        public int DueDay;
        public int Interest;
    }

    /// <summary>Reputation, ranks, Big Ron's loan, upgrades and dust (pure, so every rule is testable).</summary>
    public static class ProgressRules
    {
        public const int MapleHeightsRank = 2;
        public static bool OpensMapleHeights(int rank, bool previouslyUnlocked) =>
            previouslyUnlocked || rank >= MapleHeightsRank;

        public const int CrownParkRank = 4;
        public static bool OpensCrownPark(int rank, bool previouslyUnlocked) =>
            previouslyUnlocked || rank >= CrownParkRank;

        /// <summary>Distributor: Dmitri clears the old rail tunnel to the Harbour.</summary>
        public const int HarbourRank = 3;
        public static bool OpensHarbour(int rank, bool previouslyUnlocked) =>
            previouslyUnlocked || rank >= HarbourRank;

        /// <summary>Liberator: somebody at the Ministry leaves the gate open.</summary>
        public const int MinistryRank = 5;
        public static bool OpensMinistry(int rank, bool previouslyUnlocked) =>
            previouslyUnlocked || rank >= MinistryRank;

        // ---------------------------------------------------------------- ranks

        /// <summary>Index of the highest rank whose threshold the reputation has reached (0 when there are no ranks).</summary>
        public static int RankFor(int reputation, IReadOnlyList<RankDefinition> ranks)
        {
            var rank = 0;
            if (ranks == null)
                return 0;
            for (var i = 0; i < ranks.Count; i++)
            {
                if (ranks[i] != null && reputation >= ranks[i].Threshold)
                    rank = i;
            }
            return rank;
        }

        /// <summary>Reputation needed for the next rank, or -1 at the top rank.</summary>
        public static int NextThreshold(int reputation, IReadOnlyList<RankDefinition> ranks) => ThresholdAfter(RankFor(reputation, ranks), ranks);

        /// <summary>Reputation needed for the rank after this one, or -1 at the top rank.</summary>
        public static int ThresholdAfter(int rank, IReadOnlyList<RankDefinition> ranks)
        {
            return ranks != null && rank + 1 < ranks.Count ? ranks[rank + 1].Threshold : -1;
        }

        /// <summary>How far through the current rank (0-1); 1 at the top rank.</summary>
        public static float RankProgress(int reputation, IReadOnlyList<RankDefinition> ranks) => ProgressFrom(RankFor(reputation, ranks), reputation, ranks);

        /// <summary>How far the reputation is from this rank to the next (0-1); 1 when it's there and only the job isn't.</summary>
        public static float ProgressFrom(int rank, int reputation, IReadOnlyList<RankDefinition> ranks)
        {
            var next = ThresholdAfter(rank, ranks);
            if (next < 0)
                return 1f;
            var from = ranks[rank].Threshold;
            if (next <= from)
                return 1f;
            var t = (reputation - from) / (float)(next - from);
            return t < 0f ? 0f : t > 1f ? 1f : t;
        }

        public static string RankName(int rank, IReadOnlyList<RankDefinition> ranks) =>
            ranks != null && rank >= 0 && rank < ranks.Count && ranks[rank] != null ? ranks[rank].Name : "Nobody";

        // ---------------------------------------------------------------- reputation

        /// <summary>Reputation for a completed order.</summary>
        /// <param name="packedQuality">The worst packing quality among the units handed over; 0 when any was unpacked.</param>
        /// <param name="paid">Dollars paid for all of it: a bigger order gets talked about more, and twice as much once you're a Kingpin.</param>
        public static int DealReputation(bool late, int packedQuality, int loyaltyDelta, int paid, int rank, ProgressSettings s)
        {
            var gain = s.DealReputation;
            if (!late)
                gain += s.OnTimeReputation;
            if (packedQuality >= s.WellPackedQuality && packedQuality > 0)
                gain += s.WellPackedReputation;
            if (loyaltyDelta > 0)
                gain += s.HappyCustomerReputation;
            return gain + SizeReputation(paid, s.MostSizeReputation, s) * (rank >= s.DoubleSizeRank ? 2 : 1);
        }

        /// <summary>Reputation for a sale to somebody on the street.</summary>
        public static int StreetReputation(int paid, ProgressSettings s) => s.StreetSaleReputation + SizeReputation(paid, s.MostStreetSizeReputation, s);

        /// <summary>The part that follows the money: one for every full so many dollars, up to a limit.</summary>
        static int SizeReputation(int paid, int most, ProgressSettings s) =>
            Math.Min(Math.Max(0, most), Math.Max(0, paid) / Math.Max(1, s.DollarsPerReputation));

        /// <summary>Reputation after a change; never below 0.</summary>
        public static int AddReputation(int reputation, int delta)
        {
            var value = (long)reputation + delta;
            return value < 0 ? 0 : value > int.MaxValue ? int.MaxValue : (int)value;
        }

        /// <summary>
        /// The worst packing quality among the units a deal will take, picked the way the deal picks them (soonest to spoil
        /// first). 0 when any of them is unpacked; -1 when there is not enough fresh stock.
        /// </summary>
        public static int PackedQuality(ItemStack[] slots, int productIndex, int quantity, double now, int wantedDust = 0)
        {
            if (slots == null || quantity <= 0)
                return -1;
            var work = (ItemStack[])slots.Clone();
            var worst = 100;
            var remaining = quantity;
            while (remaining > 0)
            {
                var best = Sales.SalesRules.NextFresh(work, productIndex, now, wantedDust);
                if (best < 0)
                    return -1;
                var take = Math.Min(remaining, work[best].Quantity);
                var quality = slots[best].Cover > 0 ? slots[best].Quality : 0;
                worst = Math.Min(worst, quality);
                work[best].Quantity -= take;
                remaining -= take;
            }
            return worst;
        }

        // ---------------------------------------------------------------- Big Ron's loan

        /// <summary>How much of a payment goes through: never more than is owed or than the team has.</summary>
        public static int LoanPayment(int owed, int cash, int requested)
        {
            var amount = Math.Min(Math.Min(owed, cash), requested);
            return amount > 0 ? amount : 0;
        }

        /// <summary>Called when day <paramref name="endedDay"/> ends. A missed deadline adds interest and moves the deadline.</summary>
        /// <summary>What meeting Big Ron gives the crew (0.1.18): cash in hand, what they owe and the day it's due.</summary>
        public struct LoanTerms
        {
            public int Cash;
            public int Owed;
            public int DueDay;
        }

        /// <summary>Before the crew has borrowed anything: only call them broke when they are (cash and NutriPay together).</summary>
        public static string NoLoanText(int money) =>
            money > 0 ? "Big Ron offers a loan." : "No money. See Big Ron for a loan.";

        /// <summary>The loan taken on <paramref name="today"/>: due at the end of the LoanDueDay-th day, counting today.</summary>
        public static LoanTerms TakeLoan(int today, ProgressSettings s) => new LoanTerms
        {
            Cash = Math.Max(0, s.LoanCash),
            Owed = Math.Max(0, s.LoanAmount),
            DueDay = Math.Max(1, today) + Math.Max(1, s.LoanDueDay) - 1,
        };

        public static DeadlineResult CheckDeadline(int endedDay, int owed, int dueDay, ProgressSettings s)
        {
            var result = new DeadlineResult { Owed = owed, DueDay = dueDay };
            if (owed <= 0 || endedDay < dueDay)
                return result;
            result.Missed = true;
            result.Interest = Math.Max(1, (int)Math.Ceiling(owed * s.LateInterestPercent / 100f));
            result.Owed = owed + result.Interest;
            result.DueDay = endedDay + Math.Max(1, s.ExtensionDays);
            return result;
        }

        /// <summary>Days left to pay, counting today (0 = it was due on a day that has ended).</summary>
        public static int DaysLeft(int today, int dueDay) => Math.Max(0, dueDay - today + 1);

        public static string GuiltTrip(ProgressSettings s, int missedCount, int owed, int dueDay)
        {
            var lines = s.GuiltTrips;
            var text = lines != null && lines.Length > 0
                ? lines[Math.Max(0, missedCount - 1) % lines.Length]
                : "You missed the deadline, kid. I'm adding interest. Day {day}, ${owed}.";
            return text.Replace("{owed}", owed.ToString()).Replace("{day}", dueDay.ToString());
        }

        // ---------------------------------------------------------------- upgrades

        public static bool Owns(int mask, int index) => index >= 0 && index < 31 && (mask & (1 << index)) != 0;

        public static int WithUpgrade(int mask, int index) => index >= 0 && index < 31 ? mask | (1 << index) : mask;

        /// <summary>As <see cref="CanBuy(IReadOnlyList{UpgradeDefinition}, int, int, int, bool, int)"/>, with what the crew can spend on
        /// this upgrade: its dirty cash for a black-market one, its legal spending power for the rest.</summary>
        public static UpgradeResult CanBuy(IReadOnlyList<UpgradeDefinition> upgrades, int index, int ownedMask, int rank,
            bool loanPaid, Economy.GameState state) =>
            CanBuy(upgrades, index, ownedMask, rank, loanPaid, state == null ? 0
                : IsBlackMarket(upgrades, index) ? state.Cash : state.LegalPower);

        public static bool IsBlackMarket(IReadOnlyList<UpgradeDefinition> upgrades, int index) =>
            upgrades != null && index >= 0 && index < upgrades.Count && upgrades[index] != null && upgrades[index].BlackMarket;

        public static UpgradeResult CanBuy(IReadOnlyList<UpgradeDefinition> upgrades, int index, int ownedMask, int rank,
            bool loanPaid, int cash)
        {
            if (upgrades == null || index < 0 || index >= upgrades.Count || index >= 31 || upgrades[index] == null)
                return UpgradeResult.Unknown;
            var upgrade = upgrades[index];
            if (upgrade.SoldElsewhere)
                return UpgradeResult.Unknown; // the chemist sells it, not the catalogue
            if (Owns(ownedMask, index))
                return UpgradeResult.AlreadyOwned;
            if (upgrade.RequiresLoanPaid && !loanPaid)
                return UpgradeResult.LoanNotPaid;
            if (rank < upgrade.RequiredRank)
                return UpgradeResult.RankTooLow;
            if (upgrade.Requires != null && !Owns(ownedMask, IndexOf(upgrades, upgrade.Requires)))
                return UpgradeResult.NeedsOther;
            if (cash < upgrade.Cost)
                return UpgradeResult.NotEnoughMoney;
            return UpgradeResult.Ok;
        }

        static int IndexOf(IReadOnlyList<UpgradeDefinition> upgrades, UpgradeDefinition upgrade)
        {
            for (var i = 0; i < upgrades.Count; i++)
                if (upgrades[i] == upgrade)
                    return i;
            return -1;
        }

        /// <summary>True when an owned upgrade has this effect.</summary>
        public static bool Has(int mask, IReadOnlyList<UpgradeDefinition> upgrades, UpgradeEffect effect) =>
            Total(mask, upgrades, effect, out _) > 0;

        /// <summary>Fridge spoil rate after owned fridge upgrades.</summary>
        public static float FridgeRate(float baseRate, int mask, IReadOnlyList<UpgradeDefinition> upgrades)
        {
            var rate = baseRate;
            if (upgrades == null)
                return rate;
            for (var i = 0; i < upgrades.Count; i++)
            {
                if (upgrades[i] != null && upgrades[i].Effect == UpgradeEffect.Fridge && Owns(mask, i))
                    rate *= Math.Max(0f, upgrades[i].Value);
            }
            return rate;
        }

        /// <summary>Extra backpack slots from owned upgrades.</summary>
        public static int ExtraBackpackSlots(int mask, IReadOnlyList<UpgradeDefinition> upgrades)
        {
            Total(mask, upgrades, UpgradeEffect.Backpack, out var value);
            return (int)Math.Round(value);
        }

        /// <summary>What an effect multiplies by: the Value of the owned upgrade, or 1 without it.</summary>
        public static float Factor(int mask, IReadOnlyList<UpgradeDefinition> upgrades, UpgradeEffect effect) =>
            Total(mask, upgrades, effect, out var value) > 0 ? value : 1f;

        static int Total(int mask, IReadOnlyList<UpgradeDefinition> upgrades, UpgradeEffect effect, out float value)
        {
            var count = 0;
            value = 0f;
            if (upgrades == null)
                return 0;
            for (var i = 0; i < upgrades.Count; i++)
            {
                if (upgrades[i] != null && upgrades[i].Effect == effect && Owns(mask, i))
                {
                    count++;
                    value += upgrades[i].Value;
                }
            }
            return count;
        }

        /// <summary>The forged permit works on the first checkpoint search of each day.</summary>
        public static bool PermitReady(bool owned, int permitUsedDay, int today) => owned && permitUsedDay != today;

        // ---------------------------------------------------------------- dust

        public static bool MakesDusty(float spilledGrams, ProgressSettings s) => spilledGrams >= s.DustSpillGrams && spilledGrams > 0f;

        public static double DustUntil(double now, ProgressSettings s) => now + s.DustHours / 24.0;

        public static bool IsDusty(double now, double dustyUntil) => now < dustyUntil;

        // ---------------------------------------------------------------- saves

        /// <summary>Fills in the loan for a save from before 0.1.8: the full loan, due no sooner than a few days from now.</summary>
        public static void MigrateLoan(int saveVersion, int dayOfSave, ProgressSettings s, ref int owed, ref int dueDay)
        {
            if (saveVersion >= 3)
                return;
            owed = s.LoanAmount;
            dueDay = Math.Max(s.LoanDueDay, dayOfSave + s.MigratedDaysToPay - 1);
        }
    }
}
