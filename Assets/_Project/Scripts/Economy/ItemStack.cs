using System;
using Unity.Netcode;

namespace ProteinUnderground.Economy
{
    /// <summary>
    /// One inventory slot: a stack of a single product. <see cref="SpoilAt"/> is the game time (in days)
    /// at which the stack spoils at the spoil rate of the container it is in now. <see cref="Cover"/> is the
    /// disguise the stack is packed in (0 = none, otherwise the cover's index + 1). <see cref="Quality"/> is how
    /// well it was packed at the bench (1-100; 0 = packed before 0.1.4, treated as <see cref="LegacyQuality"/>).
    /// <see cref="Grade"/> is how good the goods themselves are (homemade powder, 0.1.23: 1-100; 0 for everything else).
    /// <see cref="Dust"/> is the Pump Dust in it (0.1.27: 0 none, 1 a pinch, 2 a scoop); stacks with another dose never merge.
    /// <see cref="Extra"/> is another additive in it (0.1.28: 0 none, otherwise its position in the blend settings + 1); same rule.
    /// </summary>
    public struct ItemStack : INetworkSerializable, IEquatable<ItemStack>
    {
        /// <summary>The packing quality assumed for wrapped stacks that have no score.</summary>
        public const int LegacyQuality = 70;

        public int ProductIndex;
        public int Quantity;
        public double SpoilAt;
        public int Cover;
        public int Quality;
        public int Grade;
        public int Dust;
        public int Extra;

        public static ItemStack Empty => new ItemStack { ProductIndex = -1, Quantity = 0, SpoilAt = 0, Cover = 0, Quality = 0, Grade = 0, Dust = 0, Extra = 0 };

        public bool IsEmpty => ProductIndex < 0 || Quantity <= 0;
        public bool IsDisguised => Cover > 0;
        public int CoverIndex => Cover - 1;
        public int PackQuality => Quality > 0 ? Quality : LegacyQuality;

        public static ItemStack Create(int productIndex, int quantity, double spoilAt, int cover = 0, int quality = 0, int grade = 0, int dust = 0, int extra = 0) =>
            new ItemStack { ProductIndex = productIndex, Quantity = quantity, SpoilAt = spoilAt, Cover = cover, Quality = cover > 0 ? quality : 0, Grade = grade, Dust = dust, Extra = extra };

        /// <summary>Quality of <paramref name="a"/> units at <paramref name="qa"/> merged with <paramref name="b"/> units at <paramref name="qb"/>.</summary>
        public static int MergeQuality(int qa, int a, int qb, int b)
        {
            if (qa <= 0 && qb <= 0)
                return 0;
            qa = qa > 0 ? qa : LegacyQuality;
            qb = qb > 0 ? qb : LegacyQuality;
            var total = Math.Max(1, a + b);
            return (int)Math.Round((qa * (double)a + qb * (double)b) / total);
        }

        /// <summary>The average grade per unit of two merged piles.</summary>
        public static int MergeGrade(int ga, int a, int gb, int b) =>
            ga <= 0 ? gb : gb <= 0 ? ga : (int)Math.Round((ga * (double)a + gb * (double)b) / Math.Max(1, a + b));

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref ProductIndex);
            serializer.SerializeValue(ref Quantity);
            serializer.SerializeValue(ref SpoilAt);
            serializer.SerializeValue(ref Cover);
            serializer.SerializeValue(ref Quality);
            serializer.SerializeValue(ref Grade);
            serializer.SerializeValue(ref Dust);
            serializer.SerializeValue(ref Extra);
        }

        public bool Equals(ItemStack other) =>
            ProductIndex == other.ProductIndex && Quantity == other.Quantity && SpoilAt.Equals(other.SpoilAt) && Cover == other.Cover
            && Quality == other.Quality && Grade == other.Grade && Dust == other.Dust && Extra == other.Extra;

        public override bool Equals(object obj) => obj is ItemStack other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(ProductIndex, Quantity, SpoilAt, Cover, Quality, HashCode.Combine(Grade, Dust, Extra));

        public override string ToString() =>
            IsEmpty ? "(empty)" : $"{Quantity}x#{ProductIndex} spoils@{SpoilAt:F3}{(IsDisguised ? $" in cover {CoverIndex} q{Quality}" : string.Empty)}";
    }
}
