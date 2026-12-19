using System;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    public enum Encounter : byte
    {
        None, Wave, Insult, StreetSale, GreedySale, Annoyed, Reported, OnTime, Delivery, Late, Missed
    }

    /// <summary>One bounded record per buyer. Dates are absolute game days, including time spent asleep.</summary>
    [Serializable]
    public struct NpcMemory : INetworkSerializable, IEquatable<NpcMemory>
    {
        public int Buyer;
        public float Regard;
        public Encounter Last;
        public double When;
        public double WaveAgain, InsultAgain, UpsetUntil;
        public int Purchases;
        public int LastProduct;
        public Encounter LastDeal;
        public double DealTime;

        // Goodwill lasts longer than a grudge. Evaluate on demand so no daily network tick is needed.
        public float Score(double now)
        {
            float idle = (float)Math.Max(0, now - When - 1);
            return Mathf.MoveTowards(Regard, 0, idle * (Regard < 0 ? 8 : 2));
        }

        public bool Upset(double now) => now < UpsetUntil || Score(now) <= -12;
        public bool Friendly(double now) => !Upset(now) && Score(now) >= 15;

        public string Standing(double now)
        {
            if (Upset(now)) return "Upset";
            float score = Score(now);
            if (score >= 40) return "Trusted";
            if (score >= 15) return "Friendly";
            if (score <= -4) return "Wary";
            return score > 0 ? "Familiar" : "Neutral";
        }

        public float TradeModifier(double now) => Upset(now) ? -.20f : Mathf.Clamp(Score(now) * .003f, -.12f, .15f);

        public bool Remember(Encounter what, double now, int product = -1)
        {
            if (what == Encounter.None || now < When) return false;
            if (what == Encounter.Wave)
            {
                // Return the animation every time, but a wave cannot erase a fresh insult.
                if (now < WaveAgain || now < UpsetUntil) return false;
                WaveAgain = now + 1;
            }
            if (what == Encounter.Insult)
            {
                if (now < InsultAgain) return false;
                InsultAgain = now + 1.0 / 24;
                UpsetUntil = now + 4.0 / 24;
            }
            int change = what switch
            {
                Encounter.Wave => 4,
                Encounter.Insult => -18,
                Encounter.StreetSale => 7,
                Encounter.GreedySale => -3,
                Encounter.Annoyed => -6,
                Encounter.Reported => -10,
                Encounter.OnTime => 12,
                Encounter.Delivery => 15,
                Encounter.Late => -7,
                Encounter.Missed => -20,
                _ => 0
            };
            if (what is Encounter.StreetSale or Encounter.GreedySale or Encounter.Delivery or Encounter.OnTime or Encounter.Late)
            {
                Purchases++;
                LastProduct = product;
            }
            if (what is not (Encounter.Wave or Encounter.Insult))
            {
                LastDeal = what;
                DealTime = now;
            }
            Regard = Mathf.Clamp(Score(now) + change, -50, 50);
            When = now;
            Last = what;
            return true;
        }

        public string Greeting(double now, string product = null)
        {
            if (now < UpsetUntil) return "Keep that finger to yourself.";
            if (now - When > 3) return "Been a while. What's new?";
            // A passing hello doesn't erase the reason someone is wary of you.
            var recall = Last == Encounter.Wave && now - DealTime < 2 && LastDeal != Encounter.None
                ? LastDeal : Last;
            return recall switch
            {
                Encounter.Insult => "I remember that gesture.",
                Encounter.Missed => "I waited for you. Where were you?",
                Encounter.Late => "Got a watch this time?",
                Encounter.Delivery => "Thanks for bringing that right to my door.",
                Encounter.OnTime => "Right on time last time. I like that.",
                Encounter.GreedySale => "That last one cost me a fortune.",
                Encounter.Reported => "I already told the officers about you.",
                Encounter.Annoyed => "Please tell me it's a better offer this time.",
                Encounter.StreetSale when !string.IsNullOrEmpty(product) => $"Got any more {product} like last time?",
                Encounter.StreetSale when Purchases > 1 => "My regular supplier! What've you got?",
                Encounter.StreetSale => "Hey, I bought from you before!",
                Encounter.Wave when Upset(now) => "A wave's a start, I guess.",
                Encounter.Wave => "Hey, you were the one who waved!",
                _ => ""
            };
        }

        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
        {
            s.SerializeValue(ref Buyer);
            s.SerializeValue(ref Regard);
            s.SerializeValue(ref Last);
            s.SerializeValue(ref When);
            s.SerializeValue(ref WaveAgain);
            s.SerializeValue(ref InsultAgain);
            s.SerializeValue(ref UpsetUntil);
            s.SerializeValue(ref Purchases);
            s.SerializeValue(ref LastProduct);
            s.SerializeValue(ref LastDeal);
            s.SerializeValue(ref DealTime);
        }

        public bool Equals(NpcMemory other) => Buyer == other.Buyer && Regard.Equals(other.Regard)
            && Last == other.Last && When.Equals(other.When) && WaveAgain.Equals(other.WaveAgain)
            && InsultAgain.Equals(other.InsultAgain) && UpsetUntil.Equals(other.UpsetUntil) && Purchases == other.Purchases
            && LastProduct == other.LastProduct && LastDeal == other.LastDeal && DealTime.Equals(other.DealTime);
    }
}
