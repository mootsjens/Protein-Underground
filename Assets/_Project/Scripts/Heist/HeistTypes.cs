using System;
using System.Collections.Generic;
using ProteinUnderground.Days;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Heist
{
    /// <summary>One shelf spot in the Evidence Room. The number in the list is the spot.</summary>
    [Serializable]
    public struct EvidenceLot : INetworkSerializable, IEquatable<EvidenceLot>
    {
        /// <summary>Whose goods it was: a customer (their index), or one of these.</summary>
        public const int Crew = -1, BigRon = -2;

        public int Product;
        public int Left;
        /// <summary>The number on the label ("Exhibit 14").</summary>
        public int Exhibit;
        public int Line;
        public int Owner;

        public bool IsEmpty => Left <= 0;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Product);
            serializer.SerializeValue(ref Left);
            serializer.SerializeValue(ref Exhibit);
            serializer.SerializeValue(ref Line);
            serializer.SerializeValue(ref Owner);
        }

        public bool Equals(EvidenceLot other) => Product == other.Product && Left == other.Left && Exhibit == other.Exhibit
                                                 && Line == other.Line && Owner == other.Owner;
    }

    /// <summary>A Ministry crate as every PC sees it. Only the host knows exactly what is in it.</summary>
    public struct CrateState : INetworkSerializable, IEquatable<CrateState>
    {
        public const ulong Nobody = ulong.MaxValue;

        public int Id;
        public ulong Holder;
        /// <summary>In someone's arms: 0 is the bottom crate, 1 the one on top.</summary>
        public int Stacked;
        public Vector3 Position;
        public float Yaw;
        public float Kg;
        public int Units;
        /// <summary>It got home once, so it has been counted.</summary>
        public bool Delivered;
        /// <summary>Off the night boat at the Harbour, not out of the Evidence Room.</summary>
        public bool FromBoat;
        /// <summary>From the boat: what the captain still wants for it. Paid when someone first picks it up.</summary>
        public int Price;
        /// <summary>From the boat: the one product in it (catalog index).</summary>
        public int Product;
        /// <summary>From the big delivery at the ration depot: groceries to pack with.</summary>
        public bool FromDepot;

        /// <summary>One kind of goods, and it says so on the crate.</summary>
        public bool Labelled => FromBoat || FromDepot;
        public bool IsHeld => Holder != Nobody;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Id);
            serializer.SerializeValue(ref Holder);
            serializer.SerializeValue(ref Stacked);
            serializer.SerializeValue(ref Position);
            serializer.SerializeValue(ref Yaw);
            serializer.SerializeValue(ref Kg);
            serializer.SerializeValue(ref Units);
            serializer.SerializeValue(ref Delivered);
            serializer.SerializeValue(ref FromBoat);
            serializer.SerializeValue(ref Price);
            serializer.SerializeValue(ref Product);
            serializer.SerializeValue(ref FromDepot);
        }

        public bool Equals(CrateState other) => Id == other.Id && Holder == other.Holder && Stacked == other.Stacked
            && Position == other.Position && Yaw.Equals(other.Yaw) && Kg.Equals(other.Kg) && Units == other.Units && Delivered == other.Delivered
            && FromBoat == other.FromBoat && Price == other.Price && Product == other.Product && FromDepot == other.FromDepot;
    }

    /// <summary>The night boat at the Harbour, on the day it comes.</summary>
    public enum BoatStage
    {
        None,
        /// <summary>The captain has texted; it comes in this evening.</summary>
        Expected,
        /// <summary>At the quay, with its crates on the stones, until the day ends.</summary>
        Moored,
    }

    public enum HeistDoorKind
    {
        /// <summary>From the lobby, with Officer Gary's key.</summary>
        Quiet,
        /// <summary>In the back wall, with a shoulder.</summary>
        Back,
    }

    /// <summary>Goods the law took from the crew, waiting for a shelf.</summary>
    [Serializable]
    public class SeizedGoods
    {
        public int Product;
        public int Units;
    }

    [Serializable]
    public class CrateSave
    {
        public Vector3 Position;
        public float Yaw;
        public bool Delivered;
        /// <summary>Version 36: came off the night boat, and what is still owed for it.</summary>
        public bool FromBoat;
        public int Price;
        /// <summary>Version 40: from the delivery at the ration depot.</summary>
        public bool FromDepot;
        public List<StackSave> Contents = new List<StackSave>();
    }

    [Serializable]
    public class HeistSave
    {
        public bool Open;
        public bool Started;
        /// <summary>The first day Ron can text about it again (0: not planned yet).</summary>
        public int NextDay;
        /// <summary>A bit per <see cref="HeistDoorKind"/> that stands open.</summary>
        public int Doors;
        public int EmptyCrates;
        /// <summary>Full crates that reached home in this job.</summary>
        public int GotHome;
        public List<EvidenceLot> Lots = new List<EvidenceLot>();
        public List<CrateSave> Crates = new List<CrateSave>();
        public List<SeizedGoods> Seized = new List<SeizedGoods>();
        /// <summary>Version 36: the night boat (<see cref="BoatStage"/>), and the first day it can come again (0: not planned yet).</summary>
        public int Boat;
        public int NextBoatDay;
        public int BoatSold, BoatTaken;
        /// <summary>Version 40: the delivery at the ration depot (<see cref="DeliveryStage"/>), the first day the next can come (0: not planned
        /// yet), its crates that got home, whether the shutter was forced tonight, and the clerk (<see cref="ClerkSleep"/>).</summary>
        public int Delivery;
        public int NextDeliveryDay;
        public int DeliveryHome;
        public bool DepotForced;
        public int Clerk;
    }

    public enum HeistAnswer : byte
    {
        Ok,
        TooFar,
        Closed,
        TooHeavy,
        ArmsFull,
        TooWeakForTwo,
        CrateFull,
        NeedCrate,
        NoCrates,
        BackpackFull,
        NoKey,
        DoorHolds,
        VentUsed,
        NobodyInside,
        NotAtHome,
        CantAfford,
        NothingInside,
        Invalid,
    }
}
