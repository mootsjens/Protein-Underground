using System;
using Unity.Netcode;

namespace ProteinUnderground.Economy
{
    /// <summary>
    /// One inventory slot: a stack of a single product. <see cref="SpoilAt"/> is the game time (in days)
    /// at which the stack spoils at the spoil rate of the container it is in now.
    /// </summary>
    public struct ItemStack : INetworkSerializable, IEquatable<ItemStack>
    {
        public int ProductIndex;
        public int Quantity;
        public double SpoilAt;

        public static ItemStack Empty => new ItemStack { ProductIndex = -1, Quantity = 0, SpoilAt = 0 };

        public bool IsEmpty => ProductIndex < 0 || Quantity <= 0;

        public static ItemStack Create(int productIndex, int quantity, double spoilAt) =>
            new ItemStack { ProductIndex = productIndex, Quantity = quantity, SpoilAt = spoilAt };

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref ProductIndex);
            serializer.SerializeValue(ref Quantity);
            serializer.SerializeValue(ref SpoilAt);
        }

        public bool Equals(ItemStack other) =>
            ProductIndex == other.ProductIndex && Quantity == other.Quantity && SpoilAt.Equals(other.SpoilAt);

        public override bool Equals(object obj) => obj is ItemStack other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(ProductIndex, Quantity, SpoilAt);

        public override string ToString() => IsEmpty ? "(empty)" : $"{Quantity}x#{ProductIndex} spoils@{SpoilAt:F3}";
    }
}
