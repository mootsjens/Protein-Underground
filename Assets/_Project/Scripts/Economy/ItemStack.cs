using System;
using Unity.Netcode;

namespace ProteinUnderground.Economy
{
    /// <summary>
    /// One inventory slot: a stack of a single product. <see cref="SpoilAt"/> is the game time (in days)
    /// at which the stack spoils at the spoil rate of the container it is in now. <see cref="Cover"/> is the
    /// disguise the stack is packed in (0 = none, otherwise the cover's index + 1).
    /// </summary>
    public struct ItemStack : INetworkSerializable, IEquatable<ItemStack>
    {
        public int ProductIndex;
        public int Quantity;
        public double SpoilAt;
        public int Cover;

        public static ItemStack Empty => new ItemStack { ProductIndex = -1, Quantity = 0, SpoilAt = 0, Cover = 0 };

        public bool IsEmpty => ProductIndex < 0 || Quantity <= 0;
        public bool IsDisguised => Cover > 0;
        public int CoverIndex => Cover - 1;

        public static ItemStack Create(int productIndex, int quantity, double spoilAt, int cover = 0) =>
            new ItemStack { ProductIndex = productIndex, Quantity = quantity, SpoilAt = spoilAt, Cover = cover };

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref ProductIndex);
            serializer.SerializeValue(ref Quantity);
            serializer.SerializeValue(ref SpoilAt);
            serializer.SerializeValue(ref Cover);
        }

        public bool Equals(ItemStack other) =>
            ProductIndex == other.ProductIndex && Quantity == other.Quantity && SpoilAt.Equals(other.SpoilAt) && Cover == other.Cover;

        public override bool Equals(object obj) => obj is ItemStack other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(ProductIndex, Quantity, SpoilAt, Cover);

        public override string ToString() =>
            IsEmpty ? "(empty)" : $"{Quantity}x#{ProductIndex} spoils@{SpoilAt:F3}{(IsDisguised ? $" in cover {CoverIndex}" : string.Empty)}";
    }
}
