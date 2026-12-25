using System;
using System.Collections.Generic;
using ProteinUnderground.Economy;
using UnityEngine;

namespace ProteinUnderground.World
{
    /// <summary>The Sewers without the scenery: how deep the water is, when it floods, which grates are open and what the water takes
    /// (pure). The water follows the weather, so nothing about it has to be saved or sent.</summary>
    public static class SewerRules
    {
        /// <summary>Hustler: the crew finds the first grate.</summary>
        public const int Rank = 1;
        /// <summary>World heights: the walkway along the wall and the bottom of the channel in the middle.</summary>
        public const float Ledge = -8f, Bottom = -8.35f;
        /// <summary>Water in the channel (metres): in dry weather, when it gets worrying, when nobody can climb down, and when it takes you.</summary>
        public const float DryWater = .12f, Rising = .4f, TooDeep = .8f, Flood = 1f;
        /// <summary>How deep you have to stand in a flood to be washed away. The floor of the pump room is higher.</summary>
        public const float SweptAt = .6f;
        const float k_StormWater = 1.3f, k_DrainHours = 2.5f;
        const int k_Samples = 10;

        public const float ShiftFrom = 8f, ShiftTo = 22f;
        /// <summary>The inspector leaves somebody he just searched alone for this long (real seconds).</summary>
        public const float PapersSeconds = 45f;
        /// <summary>How far splashing carries.</summary>
        public const float SplashRange = 14f;

        public static bool Below(Vector3 position) => position.y < -3f;

        // ---------------------------------------------------------------- water

        /// <summary>How deep the water in the channel is: the rain of the last few hours. Drizzle hardly counts.</summary>
        public static float Water(double days)
        {
            var rain = 0f;
            for (var i = 0; i < k_Samples; i++)
                rain += Weather.At(days - i * k_DrainHours / 24.0 / k_Samples).Rain;
            return WaterFor(rain / k_Samples);
        }

        public static float WaterFor(float rain) => DryWater + (k_StormWater - DryWater) * Mathf.Pow(Mathf.Clamp01(rain), 2.6f);

        /// <summary>A burst main (development menu): up in half an hour, gone after three.</summary>
        public static float Burst(double hoursSince) => hoursSince < 0 || hoursSince > 3 ? 0f
            : k_StormWater * Mathf.Min(Mathf.InverseLerp(0f, .5f, (float)hoursSince), Mathf.InverseLerp(3f, 1.5f, (float)hoursSince));

        public static float Depth(Vector3 feet, float water) => Below(feet) ? Mathf.Max(0f, Bottom + water - feet.y) : 0f;

        public static bool Sweeps(Vector3 feet, float water) => water >= Flood && Depth(feet, water) >= SweptAt;

        public static string Describe(float water) => water >= TooDeep ? "The water is roaring down there"
            : water >= Rising ? "The water is knee-deep" : "The water is ankle-deep";

        /// <summary>Hours until the next flood, 0 while there is one, or -1 if there is none within a day.</summary>
        public static double HoursToFlood(double days)
        {
            for (var i = 0; i <= 48; i++)
                if (Water(days + i / 48.0) >= Flood)
                    return i * .5;
            return -1;
        }

        // ---------------------------------------------------------------- grates and the inspector

        public static bool IsOpen(int mask, int grate) => grate >= 0 && (mask & 1 << grate) != 0;
        public static int Open(int mask, int grate) => mask | 1 << grate;
        /// <summary>Only grates that exist, and always the first one.</summary>
        public static int Clean(int mask) => mask & (1 << Sewers.Grates.Length) - 1 | 1;

        public static bool InspectorOnShift(double hour, float water) => hour >= ShiftFrom && hour < ShiftTo && water < TooDeep;

        // ---------------------------------------------------------------- what the water gives and takes

        public static bool StrainerFull(int today, int emptiedOn) => today > emptiedOn;
        /// <summary>Tubs of whey that somebody flushed when the Ministry knocked.</summary>
        public static int Tubs(int day) => 1 + (day & 1);

        /// <summary>A quarter of everything in the backpack, rounded up, from the last slots first. Returns how many units are gone.</summary>
        public static int WashAway(ItemStack[] slots)
        {
            var units = 0;
            foreach (var slot in slots)
                if (!slot.IsEmpty)
                    units += slot.Quantity;
            var lost = (units + 3) / 4;
            var left = lost;
            for (var i = slots.Length - 1; i >= 0 && left > 0; i--)
            {
                if (slots[i].IsEmpty)
                    continue;
                var taken = Math.Min(left, slots[i].Quantity);
                left -= taken;
                slots[i].Quantity -= taken;
                if (slots[i].Quantity <= 0)
                    slots[i] = ItemStack.Empty;
            }
            return lost;
        }

        // ---------------------------------------------------------------- the way

        /// <summary>The nearest grates through the opening from <paramref name="node"/> to <paramref name="next"/>, for the signs.</summary>
        public static List<int> Leads(int node, int next, int most = 2)
        {
            var found = new List<int>();
            var distance = new Dictionary<int, float> { [node] = 0f, [next] = (Sewers.Nodes[node] - Sewers.Nodes[next]).magnitude };
            var open = new List<int> { next };
            while (open.Count > 0 && found.Count < most)
            {
                open.Sort((a, b) => distance[a].CompareTo(distance[b]));
                var at = open[0];
                open.RemoveAt(0);
                var grate = Array.FindIndex(Sewers.Grates, g => g.Node == at);
                if (grate >= 0)
                    found.Add(grate);
                foreach (var (a, b) in Sewers.Tunnels)
                {
                    var to = a == at ? b : b == at ? a : -1;
                    if (to < 0)
                        continue;
                    var far = distance[at] + (Sewers.Nodes[at] - Sewers.Nodes[to]).magnitude;
                    if (distance.TryGetValue(to, out var known) && known <= far)
                        continue;
                    distance[to] = far;
                    if (!open.Contains(to))
                        open.Add(to);
                }
            }
            return found;
        }
    }
}
