using System;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using UnityEngine;

namespace ProteinUnderground.Raids
{
    public enum RaidPhase : byte
    {
        None,
        /// <summary>The tip came in: hide everything.</summary>
        Warning,
        /// <summary>They're inside.</summary>
        Search,
        Leaving,
    }

    public enum RaidVerdict : byte
    {
        Clean,
        Some,
        Big,
    }

    /// <summary>When a raid comes, what it finds and what that costs (pure; the host decides with these).</summary>
    public static class RaidRules
    {
        /// <summary>The Ministry's case against the crew, in hours: it grows while it's hot and shrinks while it's quiet.</summary>
        public static float StepCase(float hoursOnFile, float heat, double gameHours, RaidSettings s)
        {
            if (gameHours <= 0)
                return Mathf.Clamp(hoursOnFile, 0f, s.HoursToRaid);
            // A night passes in one step; nobody builds a whole case in their sleep.
            var change = heat >= s.HotHeat ? (float)Math.Min(gameHours, 1.0) : -(float)gameHours * s.CoolPerHour;
            return Mathf.Clamp(hoursOnFile + change, 0f, s.HoursToRaid);
        }

        /// <summary>What Nigel writes down in this many real seconds.</summary>
        public static float NigelNotes(bool blenderRunning, bool afterCurfew, bool seesGoods, float seconds, RaidSettings s)
        {
            var noise = !blenderRunning ? 0f : afterCurfew ? s.NigelNightNoisePerSecond : s.NigelNoisePerSecond;
            return Mathf.Max(0f, seconds) * (noise + (seesGoods ? s.NigelSeesPerSecond : 0f));
        }

        /// <summary>The first day a raid can come.</summary>
        public static bool DayAllowed(int day, int nextRaidDay, RaidSettings s) => day >= Math.Max(s.FirstRaidDay, nextRaidDay);

        public static bool ShouldRaid(float hoursOnFile, float heat, int day, int nextRaidDay, double hourOfDay, RaidSettings s) =>
            hoursOnFile >= s.HoursToRaid - 0.0001f && heat >= s.MinimumHeat && DayAllowed(day, nextRaidDay, s)
            && hourOfDay >= s.FromHour && hourOfDay < s.ToHour;

        /// <summary>Which of the crew's places they pick: the more there is to find, the likelier. Weights of 0 are never picked; -1 when all are.</summary>
        public static int PickPlace(int[] weights, float roll)
        {
            var total = 0;
            foreach (var w in weights)
                total += Math.Max(0, w);
            var at = Mathf.Clamp01(roll) * total;
            var last = -1;
            for (var i = 0; i < weights.Length; i++)
            {
                if (weights[i] <= 0)
                    continue;
                last = i;
                at -= weights[i];
                if (at < 0f)
                    return i;
            }
            return last;
        }

        public static int NextRaidDay(int day, RaidSettings s) => day + Math.Max(1, s.DaysBetweenRaids);

        public static int HushPrice(int timesPaid, RaidSettings s) =>
            Math.Min(s.HushPriceMax, s.HushPrice + Math.Max(0, timesPaid) * s.HushPriceStep);

        public static float AfterHush(float hoursOnFile, RaidSettings s) => Mathf.Max(0f, hoursOnFile - s.HushHours);

        /// <summary>The chance that they lift the floorboard: never the first time, then more every time it's been used.</summary>
        public static float StashChance(int raidsSurvived, RaidSettings s) =>
            Mathf.Clamp(Math.Max(0, raidsSurvived) * s.StashChancePerRaid, 0f, s.StashChanceMax);

        /// <summary>Every banned unit in here, packed or not.</summary>
        public static int ContrabandUnits(ItemStack[] slots, bool[] contraband)
        {
            var units = 0;
            foreach (var stack in slots)
            {
                if (!stack.IsEmpty && SearchRules.IsContraband(stack.ProductIndex, contraband))
                    units += stack.Quantity;
            }
            return units;
        }

        public static RaidVerdict Judge(int unitsFound, bool blender, RaidSettings s)
        {
            var total = Math.Max(0, unitsFound) + (blender ? s.BlenderEvidenceUnits : 0);
            return total <= 0 ? RaidVerdict.Clean : total >= s.BigFindUnits ? RaidVerdict.Big : RaidVerdict.Some;
        }

        public static int Fine(RaidVerdict verdict, int cash, HeatSettings heat, float regimeMultiplier, RaidSettings s) =>
            verdict == RaidVerdict.Clean ? 0
                : SearchRules.Fine(cash, heat, regimeMultiplier * (verdict == RaidVerdict.Big ? s.BigFineMultiplier : s.SomeFineMultiplier));

        /// <summary>A big find: whoever had the most on them goes with the officers. -1 when nobody had anything.</summary>
        public static int WhoIsArrested(RaidVerdict verdict, int[] unitsOnPlayer)
        {
            if (verdict != RaidVerdict.Big)
                return -1;
            var worst = -1;
            for (var i = 0; i < unitsOnPlayer.Length; i++)
            {
                if (unitsOnPlayer[i] > 0 && (worst < 0 || unitsOnPlayer[i] > unitsOnPlayer[worst]))
                    worst = i;
            }
            return worst;
        }

        /// <summary>"0:47".</summary>
        public static string Countdown(double seconds)
        {
            var left = Math.Max(0, (int)Math.Ceiling(seconds - 1e-6));
            return $"{left / 60}:{left % 60:00}";
        }
    }
}
