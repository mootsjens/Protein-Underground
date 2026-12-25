using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProteinUnderground.Heist
{
    /// <summary>
    /// The night boat at the Harbour (pure, testable): how often it comes, what is in its crates and what they cost, and how long
    /// customs needs to take one.
    /// </summary>
    public static class HarbourRules
    {
        /// <summary>The captain texts from this hour, and doesn't bother any more after the boat should have been in.</summary>
        public const double TextHour = 13, DockHour = 19;
        /// <summary>District heat for each boat crate that reaches home. Less than evidence: nobody has counted these.</summary>
        public const float CrateHomeHeat = 4f;
        /// <summary>What the crew pays, as a share of the normal price from a seller.</summary>
        public const float BulkPrice = 0.7f;
        public const int MostCrates = 8;
        /// <summary>A light crate fits in anybody's arms (24 kg with no muscle at all); a heavy one needs some gym.</summary>
        public const float LightKg = 21f, HeavyKg = 34f;

        /// <summary>Real seconds a customs officer needs beside a crate, and between two crates. How close is beside.</summary>
        public const float SeizeSeconds = 7f, RestSeconds = 15f, SeizeReach = 3.2f;

        public static int FirstDay(int today) => today + 1;

        /// <summary>Every three to five days.</summary>
        public static int NextDay(int today, float roll) => today + 3 + Mathf.Min(2, (int)(Mathf.Clamp01(roll) * 3f));

        /// <summary>In the afternoon, early enough to be ready for it.</summary>
        public static bool TimeToText(int today, int nextDay, double hour) => today >= nextDay && hour >= TextHour && hour < DockHour;

        /// <summary>In from seven in the evening until the day ends, also after midnight.</summary>
        public static bool TimeToDock(double hour) => hour >= DockHour || hour < 6;

        public static int Crates(int crew) => Mathf.Clamp(Mathf.Max(1, crew) * 2 + 1, 3, MostCrates);

        public struct Goods
        {
            public int Product;
            public float UnitKg;
            /// <summary>What a seller asks for one.</summary>
            public int Price;
            public bool Fish;
        }

        public struct Crate
        {
            public int Product;
            public int Units;
            public int Price;
        }

        /// <summary>Whether something comes by boat: bulky, and for sale somewhere. Vials and homemade goods don't.</summary>
        public static bool Ships(float unitKg, int buyPrice, bool contraband) => contraband && buyPrice > 0 && unitKg >= 1.5f;

        /// <summary>
        /// The crates on the quay. The first is always fish (it's a fishing boat, after all) and so is about half of the rest. Light and
        /// heavy ones take turns, so there is something for every pair of arms.
        /// </summary>
        public static List<Crate> Load(System.Random random, IReadOnlyList<Goods> goods, int crew)
        {
            var crates = new List<Crate>();
            var fish = new List<Goods>();
            var other = new List<Goods>();
            foreach (var g in goods)
                (g.Fish ? fish : other).Add(g);
            if (fish.Count == 0 && other.Count == 0)
                return crates;
            for (var i = 0; i < Crates(crew); i++)
            {
                var wantFish = i == 0 || random.NextDouble() < 0.5;
                var from = other.Count == 0 || (wantFish && fish.Count > 0) ? fish : other;
                var g = from[random.Next(from.Count)];
                var kg = i % 2 == 0 ? LightKg : HeavyKg;
                var units = Mathf.Max(1, Mathf.FloorToInt(kg / Mathf.Max(0.1f, g.UnitKg)));
                crates.Add(new Crate { Product = g.Product, Units = units, Price = Mathf.Max(1, Mathf.RoundToInt(units * g.Price * BulkPrice)) });
            }
            return crates;
        }

        // ---------------------------------------------------------------- the captain's texts

        static readonly string[] k_Coming =
        {
            "Boat's in tonight, seven o'clock. {n} crates and not a vegetable in them. Bring cash and arms.",
            "Evening tide, seven o'clock, {n} crates. If anyone asks, it's a cruise.",
            "My cousin docks at seven with {n} crates. He says it's all legal. He is not a truthful man.",
        };

        const string k_Customs = " Clear the quay before curfew. After that customs wakes up and takes whatever is still standing there.";

        public static string Coming(int line, int crates) => k_Coming[Math.Abs(line) % k_Coming.Length].Replace("{n}", crates.ToString()) + k_Customs;

        /// <summary>Afterwards. <paramref name="sold"/> and <paramref name="taken"/> are crates paid for, and crates customs took.</summary>
        public static string Goodbye(int sold, int taken) =>
            sold == 0 ? "Nobody came?? My cousin stood on that quay with his crates like a man at a bus stop. He'll be back in a few days. He forgives. I don't."
            : taken > 0 ? $"Boat's gone. You bought {Count(sold)}, customs took {Count(taken)}. The officer had a big dinner, I think. Next boat in a few days."
            : $"Boat's gone, quay's clean, {Count(sold)} sold. Pleasure doing crimes with you. Next boat in a few days.";

        static string Count(int crates) => crates == 1 ? "one crate" : $"{crates} crates";
    }
}
