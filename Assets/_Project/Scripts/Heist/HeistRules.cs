using System;
using System.Collections.Generic;
using ProteinUnderground.Economy;
using UnityEngine;

namespace ProteinUnderground.Heist
{
    /// <summary>
    /// The Evidence Room job (pure, testable): how much someone can carry and how slowly they walk with it, what is on the shelves,
    /// and how often the job comes round.
    /// </summary>
    public static class HeistRules
    {
        // ---------------------------------------------------------------- crates

        public const float FullCrateKg = 40f;
        public const int CratesPerPlayer = 2;
        /// <summary>Muscle for a second crate in your arms, and for shouldering the back door open.</summary>
        public const float SecondCrateMuscle = 50f, BackDoorMuscle = 40f;
        /// <summary>Loyalty Officer Gary needs before he leaves his key under the doormat.</summary>
        public const int GaryLoyalty = 25;
        /// <summary>The slowest walk, as a share of normal walking speed: about 0.7 metres a second.</summary>
        public const float SlowestPace = 0.15f;
        const float k_HandfulKg = 8f;

        /// <summary>
        /// The most someone can carry. No muscle: a bit over half a crate. The normal maximum: exactly two full crates, at a crawl.
        /// Only steroids make two full crates easier than that.
        /// </summary>
        public static float CarryLimit(float muscle) => 24f + 0.56f * Mathf.Max(0f, muscle);

        /// <summary>Walking speed with this much in your arms (1: normal). Easy up to a quarter of your limit, a crawl at the limit.</summary>
        public static float Pace(float kg, float limit)
        {
            var load = limit <= 0f ? 1f : Mathf.Clamp01(kg / limit);
            var strain = Mathf.Clamp01((load - 0.25f) / 0.75f);
            return Mathf.Lerp(0.95f, SlowestPace, Mathf.Pow(strain, 1.3f));
        }

        /// <summary>
        /// How far away officers hear someone groaning under their crates while they walk: not at all with a load they can manage,
        /// across a couple of streets at their limit. Standing still is silent.
        /// </summary>
        public static float GroanRange(float pace) => 45f * Mathf.InverseLerp(0.45f, SlowestPace, pace);

        /// <summary>Real seconds during which a crate you put down still counts as yours: dropping it in front of an officer doesn't help.</summary>
        public const float StillYoursSeconds = 10f;

        /// <summary>Whether an officer who stops <paramref name="player"/> takes this crate: it's in their arms, or it was a moment ago.</summary>
        public static bool CaughtWith(CrateState crate, ulong player, ulong lastHolder, float secondsSincePutDown, bool atHome) =>
            crate.Holder == player || (!crate.IsHeld && !atHome && lastHolder == player && secondsSincePutDown < StillYoursSeconds);

        public static string PaceWord(float pace) =>
            pace > 0.8f ? "light" : pace > 0.55f ? "heavy" : pace > 0.3f ? "very heavy" : "you can barely move";

        /// <summary>Whether someone can lift another crate of <paramref name="kg"/> with <paramref name="held"/> crates in their arms.</summary>
        public static HeistAnswer CanLift(float muscle, int held, float carriedKg, float kg)
        {
            if (held >= CratesPerPlayer)
                return HeistAnswer.ArmsFull;
            if (held > 0 && muscle < SecondCrateMuscle)
                return HeistAnswer.TooWeakForTwo;
            return carriedKg + kg > CarryLimit(muscle) + 0.01f ? HeistAnswer.TooHeavy : HeistAnswer.Ok;
        }

        /// <summary>What one unit weighs in its Ministry packaging.</summary>
        public static float UnitKg(string id, int price) => id switch
        {
            "whey" => 5f,
            "homemade_powder" => 4f,
            "fish" => 2f,
            "steak" => 3f,
            "eggs" => 1.5f,
            "milk" => 1.5f,
            "protein_bars" => 2f,
            "protein_shake" => 2f,
            "silken_tofu" or "oat_milk" or "kale_smoothie" => 0.5f,
            "peptides" => 1f,
            "steroids" => 1f,
            _ => Mathf.Clamp(price / 9f, 1f, 5f),
        };

        /// <summary>Units in one grab, before anything else limits it.</summary>
        public static int Handful(float unitKg) => Mathf.Max(1, Mathf.FloorToInt(k_HandfulKg / Mathf.Max(0.1f, unitKg)));

        /// <summary>Units that go from a shelf into a crate: a handful, what is left, what fits in the crate and what you can still carry.</summary>
        public static int Grab(float unitKg, int left, float crateKg, float carriedKg, float limit)
        {
            var room = Mathf.Min(FullCrateKg - crateKg, limit - carriedKg);
            return Mathf.Max(0, Mathf.Min(Mathf.Min(left, Handful(unitKg)), Mathf.FloorToInt((room + 0.01f) / Mathf.Max(0.1f, unitKg))));
        }

        // ---------------------------------------------------------------- how often

        /// <summary>The first tip comes the day after the crew becomes a Supplier; after a job it takes six to nine days.</summary>
        public static int FirstDay(int today) => today + 1;

        public static int NextDay(int today, float roll) => today + 6 + Mathf.Min(3, (int)(Mathf.Clamp01(roll) * 4f));

        // ---------------------------------------------------------------- what the Ministry has of the crew's

        const int k_MostSeized = 40;

        /// <summary>Remembers contraband that was in <paramref name="before"/> and isn't in <paramref name="after"/>.</summary>
        public static void Record(List<SeizedGoods> seized, ItemStack[] before, ItemStack[] after, bool[] contraband)
        {
            if (before == null)
                return;
            var taken = new Dictionary<int, int>();
            foreach (var stack in before)
                if (!stack.IsEmpty && (contraband == null || (stack.ProductIndex < contraband.Length && contraband[stack.ProductIndex])))
                {
                    taken.TryGetValue(stack.ProductIndex, out var units);
                    taken[stack.ProductIndex] = units + stack.Quantity;
                }
            if (after != null)
                foreach (var stack in after)
                    if (!stack.IsEmpty && taken.ContainsKey(stack.ProductIndex))
                        taken[stack.ProductIndex] -= stack.Quantity;
            foreach (var entry in taken)
                Record(seized, entry.Key, entry.Value);
        }

        public static void Record(List<SeizedGoods> seized, int product, int units)
        {
            if (units <= 0)
                return;
            var known = seized.Find(s => s.Product == product);
            if (known == null)
                seized.Add(known = new SeizedGoods { Product = product });
            known.Units = Mathf.Min(k_MostSeized, known.Units + units);
        }

        // ---------------------------------------------------------------- the shelves

        public const int Spots = 12;
        /// <summary>Big Ron has his own rack, against the back wall.</summary>
        public const int RonSpotFrom = 6, RonSpots = 4;
        const int k_MostCrewSpots = 5;

        public struct Goods
        {
            public int Product;
            public float UnitKg;
            public int Price;
            /// <summary>Can turn up in other people's exhibits (the crew's own homemade powder can't).</summary>
            public bool Common;
        }

        /// <summary>
        /// Fills the shelves for a crew of this size: enough for two full crates each and some to choose from. What the law really took
        /// from the crew comes first (and leaves <paramref name="seized"/>), Big Ron always has his rack, townspeople fill the rest.
        /// </summary>
        public static List<EvidenceLot> Stock(System.Random random, IReadOnlyList<Goods> goods, List<SeizedGoods> seized, int crew, int customers)
        {
            var lots = new List<EvidenceLot>();
            for (var i = 0; i < Spots; i++)
                lots.Add(new EvidenceLot { Product = -1 });
            var common = new List<Goods>();
            foreach (var g in goods)
                if (g.Common)
                    common.Add(g);
            if (common.Count == 0)
                return lots;
            crew = Mathf.Max(1, crew);
            var kg = crew * CratesPerPlayer * FullCrateKg * 1.5f / Spots;
            var worth = 90 + 60 * crew;
            var exhibit = random.Next(10, 40);

            int Units(Goods g) => Mathf.Clamp(Mathf.CeilToInt(kg / g.UnitKg), 1, Mathf.Max(1, worth / Mathf.Max(1, g.Price)));
            // The expensive goods are light, so they don't fill a crate. Keep them rare.
            Goods Any() => common[Mathf.Min(random.Next(common.Count), random.Next(common.Count))];
            void Put(int spot, Goods g, int units, int owner)
            {
                exhibit += random.Next(1, 9);
                lots[spot] = new EvidenceLot { Product = g.Product, Left = units, Owner = owner, Exhibit = exhibit, Line = random.Next(1000) };
            }

            common.Sort((a, b) => a.Price != b.Price ? a.Price.CompareTo(b.Price) : a.Product.CompareTo(b.Product));
            // Ron: always four exhibits, and more in each than anyone else has.
            for (var i = 0; i < RonSpots; i++)
            {
                var g = i < common.Count ? common[i] : Any();
                Put(RonSpotFrom + i, g, Mathf.CeilToInt(Units(g) * 1.25f), EvidenceLot.BigRon);
            }

            var spots = new List<int>();
            for (var i = 0; i < Spots; i++)
                if (i < RonSpotFrom || i >= RonSpotFrom + RonSpots)
                    spots.Add(i);

            seized.Sort((a, b) => b.Units.CompareTo(a.Units));
            var used = 0;
            foreach (var pile in seized)
            {
                if (used >= k_MostCrewSpots)
                    break;
                foreach (var g in goods)
                {
                    if (g.Product != pile.Product || pile.Units <= 0)
                        continue;
                    var units = Mathf.Min(pile.Units, Units(g) * 2);
                    pile.Units -= units;
                    Put(spots[used++], g, units, EvidenceLot.Crew);
                    break;
                }
            }
            seized.RemoveAll(s => s.Units <= 0);
            for (var i = used; i < spots.Count; i++)
            {
                var g = Any();
                Put(spots[i], g, Units(g), random.Next(Mathf.Max(1, customers)));
            }
            return lots;
        }

        // ---------------------------------------------------------------- the labels

        static readonly string[] k_Crew =
        {
            "{goods}, seized from your crew. The form says \"nice try\"",
            "{goods}. Yours. An officer has written \"mine now\" on it",
            "{goods}, from your backpack. Under \"excuse given\" it says \"it's for my cat\"",
            "{goods}, taken from your crew and photographed forty times",
        };

        static readonly string[] k_Ron =
        {
            "{goods}, Big Ron's. Marked \"for personal use\"",
            "{goods}, Big Ron's emergency supply. The emergency was a Tuesday",
            "{goods}, found under Big Ron's other goods",
            "{goods}, Big Ron's. It took three officers and a van",
            "{goods}, from inside Big Ron's jacket. He said he was just \"built like that\"",
            "{goods}, Big Ron's breakfast. Seized mid-bite",
        };

        static readonly string[] k_Town =
        {
            "{goods}, suspiciously large. Property of {who}",
            "{goods}, found in {who}'s pram. There was no baby",
            "{goods}, taken from {who}, who was holding it \"for a friend\"",
            "{goods}, dug out of {who}'s garden gnome",
            "{goods}, from {who}. Hidden in a book called 100 Ways With Kale",
            "{goods}, handed in by {who}'s neighbour. And by {who}'s other neighbour",
            "{goods}, taken from {who} at the cinema. The film was about lettuce",
            "{goods}, {who}'s. The dog was in on it",
        };

        public static string Label(EvidenceLot lot, string goods, string who)
        {
            var lines = lot.Owner == EvidenceLot.BigRon ? k_Ron : lot.Owner == EvidenceLot.Crew ? k_Crew : k_Town;
            return $"Exhibit {lot.Exhibit}: " + lines[Math.Abs(lot.Line) % lines.Length].Replace("{goods}", goods).Replace("{who}", who);
        }

        static readonly string[] k_Tips =
        {
            "Detention Wing. There's an EVIDENCE ROOM in the back. Everything they ever took is on shelves in there. YOUR stuff. MY stuff. Mostly my stuff. Go after curfew.",
            "Ministry's evidence room is full again. I can hear my whey crying from here. After curfew. Bring strong arms.",
            "They're burning the evidence next week. Unless somebody BORROWS it first. Detention Wing, after curfew. You didn't hear it from me. I'm whispering this text.",
        };

        const string k_Ways = " Three ways in: Officer Gary's key if he likes you, a shoulder through the back door, or get arrested and use the vent in the cell.";

        public static string Tip(int line) => k_Tips[Math.Abs(line) % k_Tips.Length] + k_Ways;
    }
}
