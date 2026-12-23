using System;
using ProteinUnderground.Days;
using UnityEngine;

namespace ProteinUnderground.Law
{
    /// <summary>
    /// When Mandatory Mindfulness is on (pure): one or two classes a day at times that differ from day to day, the same on every PC.
    /// People walk in with their mat before it starts and carry it home afterwards. Everything is in game hours, so it follows the
    /// clock when the crew sleeps.
    /// </summary>
    public static class YogaRules
    {
        public const double Length = 2.5;
        /// <summary>Before the class people come in, after it they leave: this long at most.</summary>
        public const double Walking = 0.95;
        /// <summary>Hours to unroll or roll up a mat, and between one person and the next.</summary>
        public const double Unroll = 0.06, Apart = 0.05;
        /// <summary>Metres they walk in a game hour (1.6 m/s on the normal clock).</summary>
        public const float Pace = 80f;

        static uint Roll(int day, uint salt)
        {
            unchecked
            {
                var x = (uint)day * 2654435761u + salt * 40503u;
                x = (x ^ x >> 15) * 2246822519u;
                x = (x ^ x >> 13) * 3266489917u;
                return x ^ x >> 16;
            }
        }

        /// <summary>The hours at which the classes of a calendar day start.</summary>
        public static double[] StartsOn(int day)
        {
            var morning = 8.5 + 0.5 * (Roll(day, 1) % 4);
            var afternoon = 14.5 + 0.5 * (Roll(day, 2) % 5);
            return (Roll(day, 3) % 3) switch
            {
                0 => new[] { morning },
                1 => new[] { afternoon },
                _ => new[] { morning, afternoon },
            };
        }

        /// <summary>Hours since the class started: negative while people come in, more than <see cref="Length"/> while they leave.</summary>
        public static bool TryGetClass(double now, out double hours)
        {
            var hour = DayRules.HourOfDay(now);
            foreach (var start in StartsOn((int)Math.Floor(now)))
            {
                hours = hour - start;
                if (hours >= -Walking && hours < Length + Walking)
                    return true;
            }
            hours = 0;
            return false;
        }

        public static bool IsOn(double now) => TryGetClass(now, out var hours) && hours >= 0 && hours < Length;

        /// <summary>When the next class starts, in game days.</summary>
        public static double NextStart(double now)
        {
            for (var day = (int)Math.Floor(now); ; day++)
                foreach (var start in StartsOn(day))
                    if (day + start / 24.0 > now)
                        return day + start / 24.0;
        }

        public static string Times(int day)
        {
            var starts = StartsOn(day);
            var text = Format(starts[0]);
            for (var i = 1; i < starts.Length; i++)
                text += " & " + Format(starts[i]);
            return text;
        }

        static string Format(double hour) => $"{(int)hour}:{(int)Math.Round(hour % 1 * 60):00}";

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
