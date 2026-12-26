using System;
using Unity.Netcode;

namespace ProteinUnderground.Economy
{
    /// <summary>What is under Dot's counter, what is in her tin, and what she knows about today's visitor. Synced and saved as one.</summary>
    [Serializable]
    public struct DinerState : INetworkSerializable, IEquatable<DinerState>
    {
        public int Dozens;
        public double SpoilAt;
        public double NextSaleAt;
        /// <summary>The crew's money from eggs sold, waiting to be picked up.</summary>
        public int Tin;
        /// <summary>The last day it was decided whether an inspector comes, and the last day one did (or will).</summary>
        public int RolledDay, InspectionDay;
        public bool Warned, Visited;
        /// <summary>The day the Ministry shut her for (0: never).</summary>
        public int ClosedDay;
        /// <summary>Dot has introduced herself.</summary>
        public bool Met;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Dozens);
            serializer.SerializeValue(ref SpoilAt);
            serializer.SerializeValue(ref NextSaleAt);
            serializer.SerializeValue(ref Tin);
            serializer.SerializeValue(ref RolledDay);
            serializer.SerializeValue(ref InspectionDay);
            serializer.SerializeValue(ref Warned);
            serializer.SerializeValue(ref Visited);
            serializer.SerializeValue(ref ClosedDay);
            serializer.SerializeValue(ref Met);
        }

        public bool Equals(DinerState o) => Dozens == o.Dozens && SpoilAt.Equals(o.SpoilAt) && NextSaleAt.Equals(o.NextSaleAt) && Tin == o.Tin
            && RolledDay == o.RolledDay && InspectionDay == o.InspectionDay && Warned == o.Warned && Visited == o.Visited
            && ClosedDay == o.ClosedDay && Met == o.Met;
    }

    public enum DinerAction : byte { None, Give, TakeBack, Collect }

    public enum DinerAnswer : byte { Given, TakenBack, Collected, NoEggs, Full, Closed, NoRoom, TooFar, Invalid }

    /// <summary>
    /// Dot's Diner (pure, testable). Eggs under the counter go out as "chickpea surprise", a dozen at a time while she is open. That
    /// pays less than selling them yourself, but it takes no work. Some days the Ministry has lunch there: whatever is still under
    /// the counter then is gone, and so is the rest of Dot's day.
    /// </summary>
    public static class DinerRules
    {
        public const int Price = 10, Capacity = 6;
        public const double Opens = 8, Closes = 20, HoursPerDozen = 1.5;
        /// <summary>Dot texts at eleven, the inspector sits down at one.</summary>
        public const double WarnHour = 11, VisitHour = 13;
        public const int FirstInspectionDay = 3;
        public const float SeizedHeat = 12f;

        const double k_Epsilon = 1e-9;

        static double Hour(double now) => (now + k_Epsilon - Math.Floor(now + k_Epsilon)) * 24.0;
        static int Day(double now) => GameClock.DayNumber(now + k_Epsilon);

        public static bool IsOpen(in DinerState s, double now) => Hour(now) >= Opens && Hour(now) < Closes && s.ClosedDay != Day(now);

        /// <summary>This moment, or the next one at which she is open.</summary>
        public static double NextOpen(in DinerState s, double now)
        {
            if (Hour(now) >= Closes || s.ClosedDay == Day(now))
                return Math.Floor(now + k_Epsilon) + 1 + Opens / 24.0;
            return Hour(now) < Opens ? Math.Floor(now + k_Epsilon) + Opens / 24.0 : now;
        }

        /// <summary>The Ministry's table is booked for today, Dot has said so, and he hasn't been yet.</summary>
        public static bool ExpectsInspector(in DinerState s, double now) => s.InspectionDay == Day(now) && s.Warned && !s.Visited;

        /// <summary>What E does. With an inspector on the way it only gets the eggs out.</summary>
        public static DinerAction MainAction(in DinerState s, int carried, double now)
        {
            var closed = s.ClosedDay == Day(now);
            if (carried > 0 && s.Dozens < Capacity && !closed && !ExpectsInspector(s, now))
                return DinerAction.Give;
            return s.Dozens > 0 ? DinerAction.TakeBack : DinerAction.None;
        }

        public static void AddEggs(ref DinerState s, int dozens, double spoilAt, double now)
        {
            if (dozens <= 0)
                return;
            if (s.Dozens == 0)
            {
                s.NextSaleAt = NextOpen(s, now + HoursPerDozen / 24.0);
                s.SpoilAt = spoilAt;
            }
            // One pile: it keeps as long as the oldest egg in it.
            s.SpoilAt = Math.Min(s.SpoilAt, spoilAt);
            s.Dozens += dozens;
        }

        /// <summary>Everything sold up to now, also after the clock has jumped a night. Returns the dozens.</summary>
        public static int Sell(ref DinerState s, double now, int price)
        {
            var sold = 0;
            while (s.Dozens > 0 && now + k_Epsilon >= s.NextSaleAt && s.NextSaleAt < s.SpoilAt)
            {
                // Shut since: the hungry come back tomorrow.
                if (!IsOpen(s, s.NextSaleAt))
                {
                    s.NextSaleAt = NextOpen(s, s.NextSaleAt);
                    continue;
                }
                s.Dozens--;
                s.Tin += price;
                sold++;
                s.NextSaleAt = NextOpen(s, s.NextSaleAt + HoursPerDozen / 24.0);
            }
            return sold;
        }

        /// <summary>Whether an inspector lunches here today: likelier the hotter the district, and never two days running.</summary>
        public static bool Inspects(int day, int lastInspection, float districtHeat, float roll) =>
            day >= FirstInspectionDay && (lastInspection <= 0 || day - lastInspection > 1)
            && roll < 0.15f + 0.35f * Math.Clamp(districtHeat / 100f, 0f, 1f);

        /// <summary>He lifts the counter. Returns the dozens he finds; if there are any, Dot is shut until tomorrow.</summary>
        public static int Visit(ref DinerState s, double now)
        {
            var found = s.Dozens;
            s.Visited = true;
            if (found <= 0)
                return 0;
            s.Dozens = 0;
            s.ClosedDay = Day(now);
            return found;
        }

        /// <summary>Fresh dozens in these slots.</summary>
        public static int FreshEggs(ItemStack[] slots, int eggs, double now)
        {
            var units = 0;
            foreach (var stack in slots)
                if (!stack.IsEmpty && stack.ProductIndex == eggs && stack.SpoilAt > now)
                    units += stack.Quantity;
            return units;
        }

        /// <summary>Takes up to <paramref name="most"/> fresh dozens out, loose ones before packed ones. Returns how many.</summary>
        public static int TakeEggs(ItemStack[] slots, int eggs, int most, double now, out double spoilAt)
        {
            spoilAt = double.MaxValue;
            var taken = 0;
            foreach (var packed in new[] { false, true })
            {
                for (var i = 0; i < slots.Length && taken < most; i++)
                {
                    var stack = slots[i];
                    if (stack.IsEmpty || stack.ProductIndex != eggs || stack.SpoilAt <= now || stack.IsDisguised != packed)
                        continue;
                    var units = Math.Min(stack.Quantity, most - taken);
                    taken += units;
                    spoilAt = Math.Min(spoilAt, stack.SpoilAt);
                    stack.Quantity -= units;
                    slots[i] = stack.Quantity > 0 ? stack : ItemStack.Empty;
                }
            }
            return taken;
        }
    }
}
