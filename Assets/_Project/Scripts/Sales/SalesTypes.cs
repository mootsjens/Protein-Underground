using System;
using Unity.Netcode;

namespace ProteinUnderground.Sales
{
    public enum OrderState : byte
    {
        Pending,
        Accepted,
        Completed,
        Declined,
        Ignored,
        Missed,
    }

    public enum OrderResponse : byte
    {
        Accept,
        Decline,
    }

    public enum DealResult : byte
    {
        Ok,
        NoSuchOrder,
        NotAccepted,
        TooEarly,
        TooLate,
        WrongPlace,
        CustomerNotThere,
        MissingStock,
        SpoiledStock,
        /// <summary>The dealer is too angry to deal with someone this calm (steroids).</summary>
        TooAngry,
    }

    public enum MessageKind : byte
    {
        OrderRequest,
        CounterAccepted,
        CounterRefused,
        DealDone,
        DealLate,
        Missed,
        Ignored,
        Referral,
        Spooked,
        /// <summary>0.1.6: a customer you sold to on the street kept your number.</summary>
        StreetContact,
        /// <summary>0.1.6: a citizen you sold to passed your number on. Value: the citizen index.</summary>
        StreetReferral,
        /// <summary>0.1.9: a loyal customer offers to run deliveries for the crew. Value: the signing fee.</summary>
        RunnerOffer,
        /// <summary>0.1.26: you asked far too much and they left. Value: what you asked.</summary>
        CounterWalkedAway,
        /// <summary>0.1.27, Pump Dust: hooked, needs a scoop now, the last one was too weak, panicking without it, over it.</summary>
        DustHooked,
        DustWantsScoop,
        DustTooWeak,
        DustCraving,
        DustOverIt,
        /// <summary>Muscle economy: their gains from your product have started to fade.</summary>
        Shrinking,
        /// <summary>Muscle economy: officers stopped them over their suspicious size.</summary>
        Questioned,
        /// <summary>0.1.34: the next beat of a regular's story. Value: the beat (0, 1, 2); the last one comes with a gift.</summary>
        ArcBeat,
        /// <summary>A regular has grown noticeably on your product and life is reacting. Value: the size step (0, 1, 2).</summary>
        SizeBeat,
        /// <summary>Steroids: they kicked off in the street. Value: what they went for (<see cref="RageTarget"/>).</summary>
        Rage,
        /// <summary>A customer who trusts you completely offers to sell for the crew.</summary>
        DealerOffer,
    }

    /// <summary>A customer order. Synced in a NetworkList; the host is the only writer.</summary>
    public struct Order : INetworkSerializable, IEquatable<Order>
    {
        public int Id;
        public int CustomerIndex;
        public int ProductIndex;
        public int Quantity;
        public int Price;
        /// <summary>-2 = home delivery, -1 = street hangout, otherwise a scene meeting spot index.</summary>
        public int SpotIndex;
        public const int DeliverySpot = -2;
        public bool IsDelivery => SpotIndex == DeliverySpot;
        public double CreatedAt;
        public double WindowStart;
        public double WindowEnd;
        public OrderState State;
        public bool Countered;
        /// <summary>Paid on top of the price when a special order is on time; 0 for an ordinary order.</summary>
        public int Bonus;
        /// <summary>The Pump Dust they ask for (0.1.27): 0 don't care, 1 at least a pinch, 2 a scoop.</summary>
        public int Dust;
        /// <summary>Vials of peptides on top of the protein, and what they pay for them (0: none). Peptides never come alone.</summary>
        public int Peptides;
        public int PeptidePrice;

        public bool IsSpecial => Bonus > 0;
        public bool IsOpen => State == OrderState.Pending || State == OrderState.Accepted;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Id);
            serializer.SerializeValue(ref CustomerIndex);
            serializer.SerializeValue(ref ProductIndex);
            serializer.SerializeValue(ref Quantity);
            serializer.SerializeValue(ref Price);
            serializer.SerializeValue(ref SpotIndex);
            serializer.SerializeValue(ref CreatedAt);
            serializer.SerializeValue(ref WindowStart);
            serializer.SerializeValue(ref WindowEnd);
            serializer.SerializeValue(ref State);
            serializer.SerializeValue(ref Countered);
            serializer.SerializeValue(ref Bonus);
            serializer.SerializeValue(ref Dust);
            serializer.SerializeValue(ref Peptides);
            serializer.SerializeValue(ref PeptidePrice);
        }

        public bool HasPeptides => Peptides > 0;
        /// <summary>Everything the customer pays before tips and bonuses: the protein and any peptides.</summary>
        public int TotalPrice => Price + PeptidePrice;

        public bool Equals(Order o) =>
            Id == o.Id && CustomerIndex == o.CustomerIndex && ProductIndex == o.ProductIndex && Quantity == o.Quantity
            && Price == o.Price && SpotIndex == o.SpotIndex && CreatedAt.Equals(o.CreatedAt) && WindowStart.Equals(o.WindowStart)
            && WindowEnd.Equals(o.WindowEnd) && State == o.State && Countered == o.Countered && Bonus == o.Bonus && Dust == o.Dust
            && Peptides == o.Peptides && PeptidePrice == o.PeptidePrice;

        public override bool Equals(object obj) => obj is Order o && Equals(o);
        public override int GetHashCode() => Id;
        public override string ToString() => $"#{Id} c{CustomerIndex} {Quantity}x#{ProductIndex} ${Price} spot{SpotIndex} {State}{(Peptides > 0 ? $" +{Peptides}pep ${PeptidePrice}" : "")}";
    }

    /// <summary>What the team knows about one customer. Index matches the roster.</summary>
    public struct CustomerState : INetworkSerializable, IEquatable<CustomerState>
    {
        public bool Known;
        public int Loyalty;
        public int Deals;
        /// <summary>Bit i set = referral i of this customer has been given.</summary>
        public int ReferralsGiven;
        public int GymMembership;
        /// <summary>The last game day they trained at the crew's gym (0: never).</summary>
        public int LastWorkout;
        /// <summary>How hooked on Pump Dust they are (0.1.27, 0-100).</summary>
        public int Hook;
        /// <summary>Game time when the next craving starts, or the hook fades a step further.</summary>
        public double CraveAt;
        public bool Craving;
        /// <summary>Beats of their story told so far (0.1.34, 0-3).</summary>
        public int Arc;
        /// <summary>Size texts sent so far (0-3): how big they've got on your product, as the world sees it.</summary>
        public int Size;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Known);
            serializer.SerializeValue(ref Loyalty);
            serializer.SerializeValue(ref Deals);
            serializer.SerializeValue(ref ReferralsGiven);
            serializer.SerializeValue(ref GymMembership);
            serializer.SerializeValue(ref LastWorkout);
            serializer.SerializeValue(ref Hook);
            serializer.SerializeValue(ref CraveAt);
            serializer.SerializeValue(ref Craving);
            serializer.SerializeValue(ref Arc);
            serializer.SerializeValue(ref Size);
        }

        public bool Equals(CustomerState o) => Known == o.Known && Loyalty == o.Loyalty && Deals == o.Deals && ReferralsGiven == o.ReferralsGiven
            && Hook == o.Hook && CraveAt.Equals(o.CraveAt) && Craving == o.Craving && Arc == o.Arc && Size == o.Size && GymMembership == o.GymMembership && LastWorkout == o.LastWorkout;
        public override bool Equals(object obj) => obj is CustomerState o && Equals(o);
        public override int GetHashCode() => HashCode.Combine(Known, Loyalty, Deals, ReferralsGiven, Hook, CraveAt, Craving);
    }

    /// <summary>A phone text. Only facts are synced; each client writes the words from the customer data.</summary>
    public struct PhoneMessage : INetworkSerializable, IEquatable<PhoneMessage>
    {
        public int CustomerIndex;
        public MessageKind Kind;
        public int OrderId;
        public double Time;
        /// <summary>Extra number: the tip for DealDone, the referrer's index for Referral.</summary>
        public int Value;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref CustomerIndex);
            serializer.SerializeValue(ref Kind);
            serializer.SerializeValue(ref OrderId);
            serializer.SerializeValue(ref Time);
            serializer.SerializeValue(ref Value);
        }

        public bool Equals(PhoneMessage o) =>
            CustomerIndex == o.CustomerIndex && Kind == o.Kind && OrderId == o.OrderId && Time.Equals(o.Time) && Value == o.Value;
        public override bool Equals(object obj) => obj is PhoneMessage o && Equals(o);
        public override int GetHashCode() => HashCode.Combine(CustomerIndex, Kind, OrderId, Time);
    }
}
