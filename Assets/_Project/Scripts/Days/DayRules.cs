using System;
using System.Collections.Generic;
using ProteinUnderground.Economy;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Days
{
    /// <summary>
    /// The day structure on the game clock (pure). A game day runs from wake-up (07:00) until the day
    /// ends after midnight (02:00), so 01:00 on calendar day 2 still belongs to game day 1.
    /// </summary>
    public static class DayRules
    {
        /// <summary>Times a hair under a whole hour (from day + hour / 24 rounding) count as that hour.</summary>
        const double k_Epsilon = 1e-9;

        public static double HourOfDay(double now)
        {
            var t = now + k_Epsilon;
            return (t - Math.Floor(t)) * 24.0;
        }

        /// <summary>The game day (1, 2, ...) a moment belongs to.</summary>
        public static int GameDay(double now, DaySettings s) => (int)Math.Floor(now - s.DayEndHour / 24.0 + k_Epsilon) + 1;

        /// <summary>When game day <paramref name="gameDay"/> ends (after midnight).</summary>
        public static double EndOfDay(int gameDay, DaySettings s) => gameDay + s.DayEndHour / 24.0;

        /// <summary>Whether the clock ends the day now. A search is always finished first. So is a chase, but not for ever.</summary>
        public static bool TimeIsUp(double now, int gameDay, bool searched, bool chased, DaySettings s) =>
            now >= EndOfDay(gameDay, s) + (chased ? s.ChaseOvertimeHours / 24.0 : 0) && !searched;

        /// <summary>The time to save. A chase can run past the end of the day, and loaded after that it would count as the next one.</summary>
        public static double SaveTime(double now, int gameDay, DaySettings s) => Math.Min(now, EndOfDay(gameDay, s) - 1 / 1440.0);

        /// <summary>Wake-up on the morning after game day <paramref name="gameDay"/>.</summary>
        public static double NextWake(int gameDay, DaySettings s) => gameDay + s.WakeHour / 24.0;

        public static bool IsCurfew(double now, DaySettings s) => IsCurfew(now, s, s.CurfewHour);

        /// <summary>Curfew with another start hour (a decree can bring it forward).</summary>
        public static bool IsCurfew(double now, DaySettings s, float curfewHour) => IsBetween(HourOfDay(now), curfewHour, s.WakeHour);

        public static bool CanSleep(double now, DaySettings s) => IsBetween(HourOfDay(now), s.SleepFromHour, s.WakeHour);

        /// <summary>Whether an hour is in [from, to), wrapping past midnight when from &gt; to.</summary>
        public static bool IsBetween(double hour, float from, float to) =>
            from <= to ? hour >= from && hour < to : hour >= from || hour < to;

        public static bool IsSafe(Vector3 position, DaySettings s) =>
            s.Garage.Contains(position + Vector3.up * 0.5f) || s.Jail.Contains(position + Vector3.up * 0.5f);

        /// <summary>
        /// Everyone who is free (not in jail) is in the garage and in bed. Jailed players do not hold up the
        /// night, but at least one player must be free and in bed.
        /// </summary>
        public static bool EveryoneInBed(int freePlayers, int freePlayersInBedInGarage) =>
            freePlayers > 0 && freePlayersInBedInGarage >= freePlayers;

        /// <summary>Units in these slots whose spoil time falls in (from, to]: what went off during that time.</summary>
        public static int CountSpoiledBetween(ItemStack[] slots, double from, double to)
        {
            var units = 0;
            foreach (var stack in slots)
            {
                if (!stack.IsEmpty && stack.SpoilAt > from && stack.SpoilAt <= to)
                    units += stack.Quantity;
            }
            return units;
        }
    }

    /// <summary>What one day amounted to, sent to every player at the end of the day.</summary>
    public struct DaySummary : INetworkSerializable, IEquatable<DaySummary>
    {
        public int Day;
        public bool EndedBySleep;
        public int Earned;
        public int Spent;
        public int CashAtEnd;
        public int GymDues;
        public int Deals;
        public int Missed;
        public int Spoiled;
        public float DistrictHeatStart;
        public float DistrictHeatEnd;
        public int LoyaltyChange;
        public int NewCustomers;
        public int Arrests;
        // 0.1.8: reputation and Big Ron's loan.
        public int ReputationStart;
        public int ReputationEnd;
        public int RankStart;
        public int RankEnd;
        public int LoanOwed;
        public int LoanDueDay;
        public int LoanInterest;
        /// <summary>How many crew members had a tip about a friend read by the Ministry.</summary>
        public int ModelCitizens;

        public int Profit => Earned - Spent;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Day);
            serializer.SerializeValue(ref EndedBySleep);
            serializer.SerializeValue(ref Earned);
            serializer.SerializeValue(ref Spent);
            serializer.SerializeValue(ref CashAtEnd);
            serializer.SerializeValue(ref GymDues);
            serializer.SerializeValue(ref Deals);
            serializer.SerializeValue(ref Missed);
            serializer.SerializeValue(ref Spoiled);
            serializer.SerializeValue(ref DistrictHeatStart);
            serializer.SerializeValue(ref DistrictHeatEnd);
            serializer.SerializeValue(ref LoyaltyChange);
            serializer.SerializeValue(ref NewCustomers);
            serializer.SerializeValue(ref Arrests);
            serializer.SerializeValue(ref ReputationStart);
            serializer.SerializeValue(ref ReputationEnd);
            serializer.SerializeValue(ref RankStart);
            serializer.SerializeValue(ref RankEnd);
            serializer.SerializeValue(ref LoanOwed);
            serializer.SerializeValue(ref LoanDueDay);
            serializer.SerializeValue(ref LoanInterest);
            serializer.SerializeValue(ref ModelCitizens);
        }

        public bool Equals(DaySummary o) =>
            Day == o.Day && EndedBySleep == o.EndedBySleep && Earned == o.Earned && Spent == o.Spent && CashAtEnd == o.CashAtEnd && GymDues == o.GymDues
            && Deals == o.Deals && Missed == o.Missed && Spoiled == o.Spoiled && DistrictHeatStart.Equals(o.DistrictHeatStart)
            && DistrictHeatEnd.Equals(o.DistrictHeatEnd) && LoyaltyChange == o.LoyaltyChange && NewCustomers == o.NewCustomers
            && Arrests == o.Arrests && ReputationStart == o.ReputationStart && ReputationEnd == o.ReputationEnd && RankStart == o.RankStart && RankEnd == o.RankEnd && LoanOwed == o.LoanOwed
            && LoanDueDay == o.LoanDueDay && LoanInterest == o.LoanInterest && ModelCitizens == o.ModelCitizens;

        public override bool Equals(object obj) => obj is DaySummary o && Equals(o);
        public override int GetHashCode() => HashCode.Combine(Day, Earned, Spent, Deals, Missed, Spoiled, Arrests);
    }

    /// <summary>
    /// The host's running tally for the current day (pure). Opened with the morning's numbers, fed by
    /// events during the day, closed into a <see cref="DaySummary"/> at night.
    /// </summary>
    public class DayLedger
    {
        public int Day { get; private set; }
        public double StartedAt { get; private set; }
        public int Earned { get; private set; }
        public int Spent { get; private set; }
        public int Deals { get; private set; }
        public int Missed { get; private set; }
        public int Arrests { get; private set; }
        readonly HashSet<string> m_ModelCitizens = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        float m_DistrictHeatStart;
        int m_LoyaltyStart;
        int m_KnownStart;

        public void Open(int day, double now, float districtHeat, int loyaltySum, int knownCustomers)
        {
            Day = day;
            StartedAt = now;
            m_DistrictHeatStart = districtHeat;
            m_LoyaltyStart = loyaltySum;
            m_KnownStart = knownCustomers;
            Earned = Spent = Deals = Missed = Arrests = 0;
            m_ModelCitizens.Clear();
        }

        /// <summary>Any change in team cash: income is earned, anything taken (purchases, fines, bail) is spent.</summary>
        public void RecordCash(int delta)
        {
            if (delta > 0)
                Earned += delta;
            else
                Spent -= delta;
        }

        public void RecordDeal() => Deals++;
        public void RecordMissed() => Missed++;
        public void RecordArrest() => Arrests++;
        /// <summary>The Ministry read this player's tip about a friend. Only the number is ever shown.</summary>
        public void RecordModelCitizen(string player) => m_ModelCitizens.Add(player);

        public DaySummary Close(bool endedBySleep, int cashAtEnd, float districtHeat, int loyaltySum, int knownCustomers, int spoiledUnits) =>
            new DaySummary
            {
                Day = Day,
                EndedBySleep = endedBySleep,
                Earned = Earned,
                Spent = Spent,
                CashAtEnd = cashAtEnd,
                Deals = Deals,
                Missed = Missed,
                Spoiled = Math.Max(0, spoiledUnits),
                DistrictHeatStart = m_DistrictHeatStart,
                DistrictHeatEnd = districtHeat,
                // New customers arrive with loyalty 0, so the sum change is only from existing customers.
                LoyaltyChange = loyaltySum - m_LoyaltyStart,
                NewCustomers = Math.Max(0, knownCustomers - m_KnownStart),
                Arrests = Arrests,
                ModelCitizens = m_ModelCitizens.Count,
            };
    }
}
