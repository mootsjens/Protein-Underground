using System;
using ProteinUnderground.Economy;
using UnityEngine;

namespace ProteinUnderground.Gains
{
    /// <summary>How the night went, and what would have made it better.</summary>
    public enum NightVerdict : byte
    {
        DayOff,
        Perfect,
        TrainMore,
        EatMore,
    }

    /// <summary>Muscle gain, decay, stages and what they do (pure).</summary>
    public static class MuscleRules
    {
        /// <summary>The most muscle anyone can have: the maximum, plus what steroids add on top.</summary>
        public static float Limit(MuscleSettings s) => s.MaxMuscle + Mathf.Max(0f, s.JuicedExtraMuscle);

        public static float Clamp(float muscle, MuscleSettings s) => Mathf.Clamp(muscle, 0f, Limit(s));

        /// <summary>Growing overnight: up to the maximum, never past it (and never down from juiced muscle).</summary>
        public static float Gain(float muscle, float amount, MuscleSettings s) => Gain(muscle, amount, s, false);

        /// <summary>With <paramref name="breaksCap"/> (steroids) the gain can go past the maximum, up to <see cref="Limit"/>.</summary>
        public static float Gain(float muscle, float amount, MuscleSettings s, bool breaksCap)
        {
            muscle = Clamp(muscle, s);
            var cap = breaksCap ? Limit(s) : s.MaxMuscle;
            if (amount <= 0f || muscle >= cap)
                return muscle;
            return Mathf.Min(cap, muscle + amount);
        }

        /// <summary>Muscle fades every hour; the juiced part above the maximum fades <see cref="MuscleSettings.JuicedDecayMultiplier"/> times faster.</summary>
        public static float Decay(float muscle, double gameHours, MuscleSettings s)
        {
            muscle = Clamp(muscle, s);
            var hours = (float)Math.Max(0, gameHours);
            var fast = s.DecayPerGameHour * Mathf.Max(1f, s.JuicedDecayMultiplier);
            if (muscle > s.MaxMuscle && fast > 0f)
            {
                var toMax = (muscle - s.MaxMuscle) / fast;
                if (hours <= toMax)
                    return muscle - hours * fast;
                hours -= toMax;
                muscle = s.MaxMuscle;
            }
            return Clamp(muscle - hours * s.DecayPerGameHour, s);
        }

        /// <summary>How far past the maximum someone is: 0 at or below it, 1 at the juiced limit. For the "too big" look.</summary>
        public static float Overgrowth(float muscle, MuscleSettings s) =>
            s.JuicedExtraMuscle <= 0f ? 0f : Mathf.Clamp01((muscle - s.MaxMuscle) / s.JuicedExtraMuscle);

        /// <summary>Whether someone is past the normal maximum.</summary>
        public static bool IsJuiced(float muscle, MuscleSettings s) => muscle > s.MaxMuscle + 0.001f;

        /// <summary>Training from <paramref name="gameMinutes"/> (a full set gives <see cref="MuscleSettings.GainPerSet"/>).</summary>
        public static float TrainingGain(double gameMinutes, MuscleSettings s) =>
            (float)(Math.Max(0, gameMinutes) / Math.Max(1f, s.SetGameMinutes)) * s.GainPerSet;

        /// <summary>Training from <paramref name="gameMinutes"/> on the crate gym: no skill needed, so it counts for less.</summary>
        public static float GarageTraining(double gameMinutes, MuscleSettings s) => TrainingGain(gameMinutes, s) * s.GarageSetShare;

        /// <summary>Muscle straight away from one dose (steroids).</summary>
        public static float DoseGain(ProductDefinition product, MuscleSettings s)
        {
            var gain = s.GainFor(product);
            return gain != null ? gain.Gain : 0f;
        }

        /// <summary>Protein in one unit: what it does for a customer, it does for you.</summary>
        public static float Protein(ProductDefinition product, MuscleSettings s) =>
            product != null && product.BuyerMuscle > 0f ? product.BuyerMuscle : s.DefaultConsumeGain;

        // ---------------------------------------------------------------- growing overnight

        /// <summary>The most one night can add, and so the most training and protein that count in a day. Beginners grow fastest.</summary>
        public static float NightLimit(float muscle, MuscleSettings s) =>
            Mathf.Lerp(s.NightLimitAtStart, s.NightLimitAtMax, Physique(muscle, s));

        /// <summary>Today's training or protein after some more of it: what is over the limit does nothing.</summary>
        public static float AddToday(float today, float amount, float muscle, MuscleSettings s) =>
            Mathf.Max(today, Mathf.Min(NightLimit(muscle, s), today + Mathf.Max(0f, amount)));

        /// <summary>Whether today's training or protein is complete (the limit moves a hair as muscle fades).</summary>
        public static bool IsComplete(float today, float muscle, MuscleSettings s) => today >= NightLimit(muscle, s) - 0.25f;

        /// <summary>Muscle the coming night will add: training needs protein and protein needs training.</summary>
        public static float NightGrowth(float muscle, float trained, float protein, MuscleSettings s) =>
            Mathf.Max(0f, Mathf.Min(Mathf.Min(trained, protein), NightLimit(muscle, s)));

        public static NightVerdict Verdict(float muscle, float trained, float protein, MuscleSettings s)
        {
            if (trained <= 0f && protein <= 0f)
                return NightVerdict.DayOff;
            if (IsComplete(trained, muscle, s) && IsComplete(protein, muscle, s))
                return NightVerdict.Perfect;
            return trained < protein ? NightVerdict.TrainMore : NightVerdict.EatMore;
        }

        // ---------------------------------------------------------------- stages and perks

        /// <summary>The muscle a stage starts at.</summary>
        public static float StartOf(MuscleStage stage, MuscleSettings s) => stage switch
        {
            MuscleStage.Wiry => s.WiryAt, MuscleStage.Toned => s.TonedAt, MuscleStage.Buff => s.BuffAt, MuscleStage.Unit => s.MaxMuscle, _ => 0f
        };

        /// <summary>The stage after a change in muscle: up at its mark, down only <see cref="MuscleSettings.StageSlack"/> below it.</summary>
        public static MuscleStage StageFor(MuscleStage current, float muscle, MuscleSettings s)
        {
            for (var stage = MuscleStage.Unit; stage > MuscleStage.Noodle; stage--)
            {
                var start = StartOf(stage, s);
                if (muscle >= (stage <= current ? start - s.StageSlack : start))
                    return stage;
            }
            return MuscleStage.Noodle;
        }

        public static string StageName(MuscleStage stage) => stage switch
        {
            MuscleStage.Wiry => "WIRY", MuscleStage.Toned => "TONED", MuscleStage.Buff => "BUFF", MuscleStage.Unit => "ABSOLUTE UNIT", _ => "NOODLE"
        };

        /// <summary>What reaching a stage gives you, for the HUD.</summary>
        public static string Perk(MuscleStage stage, MuscleSettings s) => stage switch
        {
            MuscleStage.Wiry => $"You sprint {Mathf.RoundToInt((s.SprintMultiplier - 1f) * 100f)}% faster.",
            MuscleStage.Toned => $"+{s.ExtraBackpackSlots} backpack slots, and customers pay {Mathf.RoundToInt(s.DealBonus * 100f)}% extra.",
            MuscleStage.Buff => $"People report you {Mathf.RoundToInt(s.FewerReports * 100f)}% less often. They'd have to say it to your chest.",
            MuscleStage.Unit => $"Customers pay {Mathf.RoundToInt(s.UnitDealBonus * 100f)}% extra. Nobody haggles with a wardrobe.",
            _ => string.Empty
        };

        public static int BackpackSlots(MuscleStage stage, int baseSlots, MuscleSettings s) =>
            baseSlots + (stage >= MuscleStage.Toned ? s.ExtraBackpackSlots : 0);

        public static float SprintMultiplier(MuscleStage stage, MuscleSettings s) => stage >= MuscleStage.Wiry ? s.SprintMultiplier : 1f;

        public static float SuspicionMultiplier(MuscleStage stage, MuscleSettings s) => stage >= MuscleStage.Toned ? s.SuspicionMultiplier : 1f;

        /// <summary>The bigger you are, the faster officers' suspicion turns into them coming for you.</summary>
        public static float SuspicionMultiplier(float muscle, MuscleStage stage, MuscleSettings s) =>
            Mathf.Max(Mathf.Max(SuspicionMultiplier(stage, s), Mathf.Lerp(1f, s.SuspicionAtMaxMuscle, Physique(muscle, s))),
                IsJuiced(muscle, s) ? Mathf.Lerp(s.SuspicionAtMaxMuscle, Mathf.Max(s.SuspicionAtMaxMuscle, s.SuspicionAtJuicedLimit), Overgrowth(muscle, s)) : 1f);

        public static float Physique(float muscle, MuscleSettings s) => Mathf.InverseLerp(0f, s.MaxMuscle, muscle);

        /// <summary>Extra payment for a Toned dealer or bigger, because customers do not haggle with them.</summary>
        public static int DealBonus(int price, MuscleStage stage, MuscleSettings s) =>
            stage >= MuscleStage.Unit ? (int)Math.Round(price * s.UnitDealBonus)
            : stage >= MuscleStage.Toned ? (int)Math.Round(price * s.DealBonus) : 0;

        /// <summary>How much less likely people are to report an offer from someone this size (0 = as usual).</summary>
        public static float Intimidation(MuscleStage stage, MuscleSettings s) => stage >= MuscleStage.Buff ? s.FewerReports : 0f;

        /// <summary>
        /// The stack to eat or drink: the fresh one that spoils first (disguised or not). -1 if nothing is fresh.
        /// Only contraband is food: <paramref name="contraband"/> (by product index, null: every product) skips empty wrappers.
        /// </summary>
        public static int PickConsumable(ItemStack[] slots, double now, bool[] contraband = null) => PickConsumable(slots, now, contraband, null, false);

        /// <summary>
        /// What F takes. Steroids (<paramref name="breaksCap"/>) are kept for when they're needed: F eats normal product first
        /// (soonest to spoil), and only reaches for a dose when there's nothing else. An Absolute Unit who has had today's protein
        /// (<paramref name="atMax"/>), for whom food does nothing more, takes a dose first.
        /// </summary>
        public static int PickConsumable(ItemStack[] slots, double now, bool[] contraband, bool[] breaksCap, bool atMax)
        {
            var best = -1;
            var bestJuice = -1;
            for (var i = 0; i < slots.Length; i++)
            {
                var stack = slots[i];
                if (stack.IsEmpty || Spoilage.IsSpoiled(stack, now) || !Law.SearchRules.IsContraband(stack.ProductIndex, contraband))
                    continue;
                var juice = breaksCap != null && stack.ProductIndex >= 0 && stack.ProductIndex < breaksCap.Length && breaksCap[stack.ProductIndex];
                if (juice)
                {
                    if (bestJuice < 0 || stack.SpoilAt < slots[bestJuice].SpoilAt)
                        bestJuice = i;
                }
                else if (best < 0 || stack.SpoilAt < slots[best].SpoilAt)
                    best = i;
            }
            if (atMax)
                return bestJuice >= 0 ? bestJuice : best;
            return best >= 0 ? best : bestJuice;
        }

        /// <summary>Takes one unit from a slot. Returns the product eaten, or -1.</summary>
        public static int TakeOne(ItemStack[] slots, int index)
        {
            if (index < 0 || index >= slots.Length || slots[index].IsEmpty)
                return -1;
            var product = slots[index].ProductIndex;
            var stack = slots[index];
            stack.Quantity--;
            slots[index] = stack.Quantity > 0 ? stack : ItemStack.Empty;
            return product;
        }
    }
}
