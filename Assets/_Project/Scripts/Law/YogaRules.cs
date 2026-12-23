using System;
using ProteinUnderground.Days;
using ProteinUnderground.Economy;
using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.Law
{
    /// <summary>
    /// When Mandatory Mindfulness is on (pure): a weekly timetable, and no class in the rain. The same on every PC.
    /// People walk in with their mat before it starts and carry it home afterwards. Everything is in game hours, so it follows the
    /// clock when the crew sleeps.
    /// </summary>
    public static class YogaRules
    {
        public const double Length = 1;
        /// <summary>Before the class people come in, after it they leave: this long at most.</summary>
        public const double Walking = 0.95;
        /// <summary>Hours to unroll or roll up a mat, and between one person and the next.</summary>
        public const double Unroll = 0.06, Apart = 0.05;
        /// <summary>Metres they walk in a game hour (1.6 m/s on the normal clock).</summary>
        public const float Pace = 80f;

        // Monday first. A second class on the same day has to leave time for everybody to walk home and come back.
        static readonly int[][] s_Week =
        {
            new[] { 16 }, new[] { 12, 18 }, new[] { 10 }, new[] { 9, 17 }, new[] { 15 }, new[] { 11, 16 }, new[] { 13 },
        };

        /// <summary>The hours at which the classes of a calendar day start, rain or shine.</summary>
        public static int[] StartsOn(int day) => s_Week[GameClock.WeekdayIndex(day)];

        /// <summary>Called off when it rains while people would be on their way or on their mats. The weather follows the clock too,
        /// so it's the same on every PC.</summary>
        public static bool IsCancelled(int day, int start)
        {
            var last = Weather.Period(day + (start + Length) / 24.0 - 1e-6);
            for (var period = Weather.Period(day + (start - Walking) / 24.0); period <= last; period++)
                if (Weather.Forecast(period) is WeatherKind.Drizzle or WeatherKind.Rain or WeatherKind.Thunderstorm)
                    return true;
            return false;
        }

        /// <summary>Hours since the class started: negative while people come in, more than <see cref="Length"/> while they leave.</summary>
        public static bool TryGetClass(double now, out double hours)
        {
            var hour = DayRules.HourOfDay(now);
            var today = (int)Math.Floor(now);
            foreach (var start in StartsOn(today))
            {
                hours = hour - start;
                if (hours >= -Walking && hours < Length + Walking && !IsCancelled(today, start))
                    return true;
            }
            hours = 0;
            return false;
        }

        public static bool IsOn(double now) => TryGetClass(now, out var hours) && hours >= 0 && hours < Length;

        /// <summary>When the next class that isn't rained off starts, in game days.</summary>
        public static double NextStart(double now)
        {
            for (var day = (int)Math.Floor(now); ; day++)
                foreach (var start in StartsOn(day))
                    if (day + start / 24.0 > now && !IsCancelled(day, start))
                        return day + start / 24.0;
        }

        /// <summary>The week on the sign, a line for every day, such as "Tuesday 12-13 and 18-19".</summary>
        public static string[] Timetable()
        {
            var lines = new string[7];
            for (var day = 0; day < lines.Length; day++)
                lines[day] = $"{GameClock.Weekday(day)} {string.Join(" and ", Array.ConvertAll(StartsOn(day), Hours))}";
            return lines;
        }

        static string Hours(int start) => $"{start}-{start + (int)Length}";

        /// <summary>The bottom line of the sign: which of today's classes are called off, or null when they all go on.</summary>
        public static string RainNotice(int day)
        {
            var off = Array.FindAll(StartsOn(day), start => IsCancelled(day, start));
            return off.Length == 0 ? null
                : off.Length == StartsOn(day).Length ? "TODAY CANCELLED: RAIN" : $"{Hours(off[0])} CANCELLED: RAIN";
        }

        /// <summary>How far somebody still has to walk to their mat (0: there), and how far it is rolled out (0 to 1).</summary>
        /// <param name="order">0 comes first and leaves last.</param>
        public static void Attendee(double hours, int order, int people, out float metresAway, out float rolledOut)
        {
            var ready = -Apart * (people - 1 - order);
            var arrives = ready - Unroll;
            var packs = Length + Apart * (people - 1 - order);
            var leaves = packs + Unroll;
            metresAway = hours < arrives ? (float)(arrives - hours) * Pace : hours > leaves ? (float)(hours - leaves) * Pace : 0f;
            rolledOut = hours < Length ? Mathf.Clamp01((float)((hours - arrives) / Unroll)) : Mathf.Clamp01((float)((leaves - hours) / Unroll));
        }

        /// <summary>The longest walk everybody still finishes in time.</summary>
        public static float LongestWalk(int people) => (float)(Walking - Unroll - Apart * (people - 1)) * Pace;
    }
}
