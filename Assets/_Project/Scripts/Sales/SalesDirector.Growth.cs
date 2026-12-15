using System;
using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Gains;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    // One record per buyer. Replicate purchases, then evaluate them against the shared game clock.
    [Serializable]
    public struct BuyerGrowth : INetworkSerializable, IEquatable<BuyerGrowth>
    {
        public int Buyer;
        public float Earned;
        public float Target;
        public double Since;

        // Customer indices are non-negative. Citizens occupy a separate range starting at -1.
        public static int CitizenKey(int index) => ~index;

        public float At(double now) =>
            Mathf.Min(Target, Earned + (float)Math.Max(0, now - Since) * 24f * 2f);

        public void Purchase(double now, float gain)
        {
            if (gain <= 0) return;
            Earned = At(now);
            Since = now;
            Target = Mathf.Min(100, Target + gain);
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
            growth.Purchase(now, 4f * quantity * perUnit);
            if (index < 0) m_Growth.Add(growth);
            else m_Growth[index] = growth;
        }

        public void ServerCaptureGrowth(Days.SaveData data)
        {
            foreach (var growth in m_Growth) data.BuyerGrowth.Add(growth);
        }

        public void ServerLoadGrowth(List<BuyerGrowth> records)
        {
            m_Growth.Clear();
            if (records == null) return;
            foreach (var growth in records) m_Growth.Add(growth);
        }
    }
}
