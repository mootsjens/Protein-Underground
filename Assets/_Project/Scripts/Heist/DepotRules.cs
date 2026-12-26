using System;
using System.Collections.Generic;
using ProteinUnderground.Sales;
using UnityEngine;

namespace ProteinUnderground.Heist
{
    /// <summary>The big delivery at Ration Depot No. 4, on the day it comes.</summary>
    public enum DeliveryStage
    {
        None,
        /// <summary>It comes tonight. Only the queue knows.</summary>
        Planned,
        /// <summary>Big Ron has texted.</summary>
        Announced,
        /// <summary>The depot is shut and the crates stand in the hall, until the day ends.</summary>
        In,
    }

    /// <summary>Clerk Turnip at window one, at night.</summary>
    public enum ClerkSleep
    {
        Asleep,
        /// <summary>He heard something. One more noise and he's up.</summary>
        Stirring,
        /// <summary>Up, and ringing the bell for as long as somebody is there.</summary>
        Awake,
    }

    /// <summary>
    /// The delivery job at the ration depot (pure, testable): when the depot is shut, how often a delivery comes, what is in its crates
    /// and what wakes the clerk.
    /// </summary>
    public static class DepotRules
    {
        /// <summary>Decided in the morning, texted in the afternoon.</summary>
        public const double PlanHour = 7, TextHour = 14;
        /// <summary>The shutter never comes down before this, however early the curfew is: the queue has to get out first.</summary>
        public const double EarliestShut = 19.5;
        /// <summary>The crates come when the shutter is down, and at this hour if somebody still keeps it up.</summary>
        public const double LatestDelivery = 22.5;

        /// <summary>A light crate can be carried briskly with no muscle at all; a heavy one makes a beginner groan.</summary>
        public const float LightKg = 12f, HeavyKg = 20f;
        public const int MostCrates = 8;

        /// <summary>Heat for forcing the shutter and for the bell (whoever did it), and for the district for each crate that gets home.</summary>
        public const float ShutterHeat = 4f, BellHeat = 4f, CrateHomeHeat = 3f;
        public const int CrateHomeReputation = 3;
        /// <summary>Real seconds for the shutter to grind open, and how far away officers hear that and the bell.</summary>
        public const float ShutterSeconds = 5f, NoiseRange = 60f;

        /// <summary>Metres a second that count as running: walking is 4.5, sprinting 7.5.</summary>
        public const float RunningSpeed = 5.8f;
        /// <summary>Real seconds of running before it counts, before a second noise counts, until he sleeps on, and between two rings.</summary>
        public const float RunningSeconds = 0.35f, StirSeconds = 2.5f, CalmSeconds = 20f, RingSeconds = 20f;

        /// <summary>The depot is shut from curfew until it opens in the morning.</summary>
        public static bool IsShut(double hour, double curfewHour) => hour >= Math.Max(curfewHour, EarliestShut) || hour < GossipRules.Opens;

        public static int FirstDay(int today) => today + 2;

        /// <summary>Every four to six days.</summary>
        public static int NextDay(int today, float roll) => today + 4 + Mathf.Min(2, (int)(Mathf.Clamp01(roll) * 3f));

        /// <summary>In the morning of the day it's due, or the first one after that without another big job on.</summary>
        public static bool TimeToPlan(int today, int nextDay, double hour, bool otherJob) =>
            !otherJob && today >= nextDay && hour >= PlanHour && hour < EarliestShut;

        public static int Crates(int crew) => Mathf.Clamp(Mathf.Max(1, crew) * 2 + 1, 3, MostCrates);

        public struct Crate
        {
            public int Product;
            public int Units;
        }

        /// <summary>One kind of grocery in each crate, every kind there is, and light and heavy ones in turn.</summary>
        public static List<Crate> Load(System.Random random, IReadOnlyList<(int product, float unitKg)> groceries, int crew)
        {
            var crates = new List<Crate>();
            if (groceries.Count == 0)
                return crates;
            var first = random.Next(groceries.Count);
            for (var i = 0; i < Crates(crew); i++)
            {
                var (product, kg) = groceries[(first + i) % groceries.Count];
                crates.Add(new Crate { Product = product, Units = Mathf.Max(1, Mathf.FloorToInt((i % 2 == 0 ? LightKg : HeavyKg) / Mathf.Max(0.1f, kg))) });
            }
            return crates;
        }

        /// <summary>What a noise does to him. The first one only counts as a warning, and so does whatever follows right after it.</summary>
        public static ClerkSleep Hear(ClerkSleep clerk, float sinceLastNoise) => clerk switch
        {
            ClerkSleep.Asleep => ClerkSleep.Stirring,
            ClerkSleep.Stirring => sinceLastNoise < StirSeconds ? ClerkSleep.Stirring : ClerkSleep.Awake,
            _ => ClerkSleep.Awake,
        };

        // ---------------------------------------------------------------- what people say

        static readonly string[] k_Tips =
        {
            "The ration depot gets its BIG delivery tonight. {n} crates of tofu, oat milk and kale smoothies. Horrible stuff. PERFECT boxes. Think about it.",
            "Truck's coming to Ration Depot No. 4 tonight. {n} crates. Nobody wants what's IN them. We want what we can HIDE in them.",
            "You're still BUYING your tofu boxes? Like a CITIZEN? {n} crates land at the ration depot tonight. For free. If you're quiet.",
        };

        const string k_How = " After curfew: force the shutter (LOUD: hide until the officers have had their look), then tiptoe in. Clerk Turnip sleeps at his window. Don't run and don't groan, or he rings his bell.";

        public static string Tip(int line, int crates) => k_Tips[Math.Abs(line) % k_Tips.Length].Replace("{n}", crates.ToString()) + k_How;

        public static string Ended(int home, bool bell) =>
            home == 0 ? "The depot has put its crates away. You left them there. ALL that tofu. Next truck in a few days."
            : $"{(home == 1 ? "One crate" : $"{home} crates")} of free boxes. The Ministry blames mice. BIG mice.{(bell ? " And Turnip gets a medal for the bell. Quieter next time." : " Turnip slept through all of it. He's up for promotion.")}";

        public static readonly string[] Snores = { "Zzz...", "Zzz... next...", "Zzz... wrong form...", "Zzz... closed..." };
        public const string Stirs = "Mmh? Number thirteen? ... Zzz.";
        public const string Wakes = "THIEVES! And without a NUMBER!";
    }
}
