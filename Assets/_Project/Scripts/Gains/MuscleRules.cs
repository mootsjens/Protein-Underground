using System;
using ProteinUnderground.Economy;
using UnityEngine;

namespace ProteinUnderground.Gains
{
    /// <summary>Muscle gain, decay, stages and what they do (pure).</summary>
    public static class MuscleRules
    {
        public static float Clamp(float muscle, MuscleSettings s) => Mathf.Clamp(muscle, 0f, s.MaxMuscle);

        public static float Gain(float muscle, float amount, MuscleSettings s) => Clamp(muscle + Mathf.Max(0f, amount), s);

        public static float Decay(float muscle, double gameHours, MuscleSettings s) =>
            Clamp(muscle - (float)Math.Max(0, gameHours) * s.DecayPerGameHour, s);

        /// <summary>Muscle from training for <paramref name="gameMinutes"/> (a full set gives <see cref="MuscleSettings.GainPerSet"/>).</summary>
        public static float TrainingGain(double gameMinutes, MuscleSettings s) =>
            (float)(Math.Max(0, gameMinutes) / Math.Max(1f, s.SetGameMinutes)) * s.GainPerSet;

        public static float ConsumeGain(ProductDefinition product, MuscleSettings s)
        {
            var gain = s.GainFor(product);
            return gain != null ? gain.Gain : s.DefaultConsumeGain;
        }

        /// <summary>The stage after a change in muscle: up at <see cref="MuscleSettings.TonedAt"/>, down below <see cref="MuscleSettings.NoodleBelow"/>.</summary>
        public static MuscleStage StageFor(MuscleStage current, float muscle, MuscleSettings s)
        {
            if (current == MuscleStage.Noodle)
                return muscle >= s.TonedAt ? MuscleStage.Toned : MuscleStage.Noodle;
            return muscle < s.NoodleBelow ? MuscleStage.Noodle : MuscleStage.Toned;
        }

        public static int BackpackSlots(MuscleStage stage, int baseSlots, MuscleSettings s) =>
            baseSlots + (stage == MuscleStage.Toned ? s.ExtraBackpackSlots : 0);

        public static float SprintMultiplier(MuscleStage stage, MuscleSettings s) => stage == MuscleStage.Toned ? s.SprintMultiplier : 1f;

        public static float SuspicionMultiplier(MuscleStage stage, MuscleSettings s) => stage == MuscleStage.Toned ? s.SuspicionMultiplier : 1f;

        /// <summary>The bigger you are, the faster officers' suspicion turns into them coming for you.</summary>
        public static float SuspicionMultiplier(float muscle, MuscleStage stage, MuscleSettings s) =>
            Mathf.Max(SuspicionMultiplier(stage, s), Mathf.Lerp(1f, s.SuspicionAtMaxMuscle, Physique(muscle, s)));

        public static float Physique(float muscle, MuscleSettings s) => Mathf.InverseLerp(0f, s.MaxMuscle, muscle);

        /// <summary>Extra payment a Toned dealer gets because customers do not haggle with them.</summary>
        public static int DealBonus(int price, MuscleStage stage, MuscleSettings s) =>
            stage == MuscleStage.Toned ? (int)Math.Round(price * s.DealBonus) : 0;

        /// <summary>
        /// The stack to eat or drink: the fresh one that spoils first (disguised or not). -1 if nothing is fresh.
        /// Only contraband is food: <paramref name="contraband"/> (by product index, null: every product) skips empty wrappers.
        /// </summary>
        public static int PickConsumable(ItemStack[] slots, double now, bool[] contraband = null)
        {
            var best = -1;
            for (var i = 0; i < slots.Length; i++)
            {
                var stack = slots[i];
                if (stack.IsEmpty || Spoilage.IsSpoiled(stack, now) || !Law.SearchRules.IsContraband(stack.ProductIndex, contraband))
                    continue;
                if (best < 0 || stack.SpoilAt < slots[best].SpoilAt)
                    best = i;
            }
            return best;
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
