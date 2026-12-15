using System;
using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Gains;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    /// <summary>How fast buyers grow from your product and how fast it fades once they run out.</summary>
    public readonly struct BuyerGrowthRates
    {
        public readonly float PerHour;
        public readonly float GraceHours;
        public readonly float ShrinkPerHour;

        public BuyerGrowthRates(float perHour, float graceHours, float shrinkPerHour)
        {
            PerHour = Mathf.Max(0.01f, perHour);
            GraceHours = Mathf.Max(0f, graceHours);
            ShrinkPerHour = Mathf.Max(0f, shrinkPerHour);
        }

        public static readonly BuyerGrowthRates Default = new BuyerGrowthRates(2f, 24f, 0.5f);

        /// <summary>The scene's muscle tuning, or the defaults when there is none (tests, editor previews).</summary>
        public static BuyerGrowthRates Current
        {
            get
            {
                var s = MuscleConfig.Settings;
                return s == null ? Default : new BuyerGrowthRates(s.BuyerGrowthPerHour, s.BuyerShrinkGraceHours, s.BuyerShrinkPerHour);
            }
        }
    }

    // One record per buyer. Replicate purchases, then evaluate them against the shared game clock.
    // A purchase raises Target; the buyer grows towards it, keeps it for a grace period, then shrinks back to 0.
    [Serializable]
    public struct BuyerGrowth : INetworkSerializable, IEquatable<BuyerGrowth>
    {
        public const float Max = 100f;

        public int Buyer;
        public float Earned;
        public float Target;
        public double Since;

        // Customer indices are non-negative. Citizens occupy a separate range starting at -1.
        public static int CitizenKey(int index) => ~index;

        public bool IsCustomer => Buyer >= 0;

        double GrowHours(in BuyerGrowthRates r) => Math.Max(0f, Target - Earned) / r.PerHour;

        /// <summary>Game time (days) at which the buyer starts to lose what you sold them.</summary>
        public double ShrinkStartsAt(in BuyerGrowthRates r) => Since + (GrowHours(r) + r.GraceHours) / 24d;

        public float At(double now) => At(now, BuyerGrowthRates.Current);

        public float At(double now, in BuyerGrowthRates r)
        {
            double hours = Math.Max(0, now - Since) * 24d;
            double grow = GrowHours(r);
            if (hours <= grow)
                return Mathf.Min(Max, Earned + (float)hours * r.PerHour);
            float peak = Mathf.Min(Max, Mathf.Max(Earned, Target));
            double idle = hours - grow - r.GraceHours;
            return idle <= 0 ? peak : Mathf.Max(0f, peak - (float)idle * r.ShrinkPerHour);
        }

        /// <summary>Growth still to come from earlier purchases.</summary>
        public float Pending(double now, in BuyerGrowthRates r) =>
            (now - Since) * 24d < GrowHours(r) ? Mathf.Max(0f, Target - At(now, r)) : 0f;

        public void Purchase(double now, float gain) => Purchase(now, gain, BuyerGrowthRates.Current);

        public void Purchase(double now, float gain, in BuyerGrowthRates r)
        {
            if (gain <= 0) return;
            float current = At(now, r);
            float pending = Pending(now, r);
            Earned = current;
            Since = now;
            Target = Mathf.Min(Max, current + pending + gain);
        }

        /// <summary>Officers took their supply and put them on a celery plan: lose a share and start fading at once.</summary>
        public void Questioned(double now, float shareLost, in BuyerGrowthRates r)
        {
            float kept = At(now, r) * (1f - Mathf.Clamp01(shareLost));
            Earned = Target = kept;
            Since = now - r.GraceHours / 24d;
        }

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Buyer);
            serializer.SerializeValue(ref Earned);
            serializer.SerializeValue(ref Target);
            serializer.SerializeValue(ref Since);
        }

        public bool Equals(BuyerGrowth other) => Buyer == other.Buyer && Earned == other.Earned
            && Target == other.Target && Since == other.Since;
    }

    /// <summary>Muscle economy: what big buyers cost you in heat. Pure, so it can be tested.</summary>
    public static class BuyerGrowthRules
    {
        static float Over(float bonus, float threshold) =>
            threshold >= BuyerGrowth.Max ? 0f : Mathf.Clamp01((bonus - threshold) / (BuyerGrowth.Max - threshold));

        /// <summary>District heat per game hour from one buyer with this much muscle from your product.</summary>
        public static float ConspicuousHeatPerHour(float bonus, Law.HeatSettings s) =>
            s == null ? 0f : Over(bonus, s.ConspicuousBonus) * s.ConspicuousHeatPerHour;

        /// <summary>Chance that a buyer is stopped and questioned over <paramref name="hours"/> game hours.</summary>
        public static float QuestionChance(float bonus, double hours, Law.HeatSettings s)
        {
            if (s == null || hours <= 0) return 0f;
            float perHour = Over(bonus, s.QuestionBonus) * s.QuestionChancePerHour;
            return perHour <= 0 ? 0f : 1f - Mathf.Pow(1f - perHour, (float)hours);
        }
    }

    public partial class SalesDirector
    {
        NetworkList<BuyerGrowth> m_Growth;

        int GrowthIndex(int buyer)
        {
            for (int i = 0; i < m_Growth.Count; i++)
                if (m_Growth[i].Buyer == buyer) return i;
            return -1;
        }

        public float GrowthAt(int buyer, double now)
        {
            int index = GrowthIndex(buyer);
            return index < 0 ? 0 : m_Growth[index].At(now);
        }

        void ServerFeedBuyer(int customer, ProductDefinition product, int quantity, double now, CitizenNpc citizen = null)
        {
            if (product == null || !product.IsContraband || quantity <= 0 || (customer < 0 && !citizen)) return;
            int buyer = citizen ? BuyerGrowth.CitizenKey(citizen.CitizenIndex) : customer;
            int index = GrowthIndex(buyer);
            var growth = index < 0 ? new BuyerGrowth { Buyer = buyer } : m_Growth[index];
            var tuning = MuscleConfig.Settings;
            float perUnit = tuning?.GainFor(product)?.Gain ?? tuning?.DefaultConsumeGain ?? 1f;
            growth.Purchase(now, 4f * quantity * perUnit, BuyerGrowthRates.Current);
            if (index < 0) m_Growth.Add(growth);
            else m_Growth[index] = growth;
        }

        // Longest catch-up per tick, so sleeping through the night cannot roll a week of questioning at once.
        const double k_MaxGrowthTickHours = 12;
        double m_LastGrowthTick = double.NaN;

        /// <summary>Big buyers heat up the district, the biggest get questioned, and fading customers text you.</summary>
        void ServerTickGrowth(double now)
        {
            if (double.IsNaN(m_LastGrowthTick) || now < m_LastGrowthTick)
            {
                m_LastGrowthTick = now;
                return;
            }
            double hours = (now - m_LastGrowthTick) * 24d;
            if (hours < 0.25) return; // a quarter of a game hour between checks is plenty
            double previous = m_LastGrowthTick;
            m_LastGrowthTick = now;
            hours = Math.Min(hours, k_MaxGrowthTickHours);

            var rates = BuyerGrowthRates.Current;
            var law = Law.HeatDirector.Instance;
            var heat = law != null ? law.Settings : null;
            float districtHeat = 0f;
            for (int i = 0; i < m_Growth.Count; i++)
            {
                var growth = m_Growth[i];
                float bonus = growth.At(now, rates);
                districtHeat += BuyerGrowthRules.ConspicuousHeatPerHour(bonus, heat) * (float)hours;

                if (UnityEngine.Random.value < BuyerGrowthRules.QuestionChance(bonus, hours, heat))
                {
                    growth.Questioned(now, heat.QuestionBonusLost, rates);
                    m_Growth[i] = growth;
                    districtHeat += heat.QuestionHeat;
                    if (growth.IsCustomer && growth.Buyer < m_CustomerStates.Count)
                        ServerAddMessage(growth.Buyer, MessageKind.Questioned, 0, 0);
                    continue;
                }

                double shrink = growth.ShrinkStartsAt(rates);
                if (growth.IsCustomer && growth.Buyer < m_CustomerStates.Count && rates.ShrinkPerHour > 0
                    && previous < shrink && now >= shrink && bonus >= 5f)
                    ServerAddMessage(growth.Buyer, MessageKind.Shrinking, 0, 0);
            }
            if (districtHeat > 0f && law != null)
                law.ServerAddDistrictHeat(districtHeat);
        }

        public void ServerCaptureGrowth(Days.SaveData data)
        {
            foreach (var growth in m_Growth) data.BuyerGrowth.Add(growth);
        }

        public void ServerLoadGrowth(List<BuyerGrowth> records)
        {
            m_Growth.Clear();
            m_LastGrowthTick = double.NaN;
            if (records == null) return;
            foreach (var growth in records) m_Growth.Add(growth);
        }
    }
}
