using System;
using System.Collections.Generic;

namespace ProteinUnderground.Sales
{
    /// <summary>What a tip in the ration queue is about. Each kind is heard at most once a day.</summary>
    public enum TipKind : byte { Inspector, Notebook, Trend, Event, Buyer, Loyal, Delivery }

    /// <summary>What the host knows and the queue might say. Empty or negative: nothing to tell.</summary>
    public struct GossipFacts
    {
        public bool InspectorToday;
        /// <summary>How full Nosy Nigel's notebook is, 0 to 1.</summary>
        public float Notebook;
        /// <summary>What everybody will want tomorrow, and tomorrow's street event.</summary>
        public string Trend, Event;
        /// <summary>A neighbour who buys, and what they like.</summary>
        public string Buyer, BuyerLikes;
        /// <summary>A neighbour who runs to the Ministry.</summary>
        public string Loyal;
        /// <summary>The depot gets its big delivery tonight.</summary>
        public bool DeliveryTonight;
    }

    /// <summary>
    /// The queue at the ration depot (pure, testable). Everything said here is true: stand in line, listen, and you know something
    /// the crew can use. After a few of those a day they only talk about their knees.
    /// </summary>
    public static class GossipRules
    {
        public const int TipsPerDay = 3;
        public const double Opens = 8, Closes = 19;
        /// <summary>Real seconds in line before the first tip, and between two.</summary>
        public const float FirstTipSeconds = 8f, TipGapSeconds = 14f;
        /// <summary>Real seconds in line before the clerk will serve you, and how long you may step out.</summary>
        public const float ServeSeconds = 20f, GraceSeconds = 4f;
        public const int RationUnits = 3;

        public static bool IsOpen(double hour) => hour >= Opens && hour < Closes;

        /// <summary>Kinds there is something to say about and nobody has said yet today (<paramref name="heard"/> has a bit per kind).</summary>
        public static List<TipKind> Available(in GossipFacts facts, int heard)
        {
            var kinds = new List<TipKind>();
            foreach (TipKind kind in Enum.GetValues(typeof(TipKind)))
                if ((heard & 1 << (int)kind) == 0 && Has(facts, kind))
                    kinds.Add(kind);
            return kinds;
        }

        static bool Has(in GossipFacts f, TipKind kind) => kind switch
        {
            TipKind.Inspector => f.InspectorToday,
            TipKind.Notebook => f.Notebook >= 0f,
            TipKind.Trend => !string.IsNullOrEmpty(f.Trend),
            TipKind.Event => !string.IsNullOrEmpty(f.Event),
            TipKind.Buyer => !string.IsNullOrEmpty(f.Buyer) && !string.IsNullOrEmpty(f.BuyerLikes),
            TipKind.Delivery => f.DeliveryTonight,
            _ => !string.IsNullOrEmpty(f.Loyal),
        };

        /// <summary>What to tell next. The inspector can't wait; the rest comes in any order.</summary>
        public static TipKind Pick(List<TipKind> available, Random random) =>
            available.Contains(TipKind.Inspector) ? TipKind.Inspector : available[random.Next(available.Count)];

        public static int Count(int heard)
        {
            var count = 0;
            for (; heard != 0; heard &= heard - 1)
                count++;
            return count;
        }

        /// <summary>What somebody in line says. Short enough for a bubble.</summary>
        public static string Line(TipKind kind, in GossipFacts f) => kind switch
        {
            TipKind.Inspector => "Don't have lunch at Dot's today. The Ministry booked a table for one o'clock.",
            TipKind.Notebook => f.Notebook >= .75f ? "Nigel's notebook is nearly full. He's bought a second pencil. Somebody's getting raided."
                : f.Notebook >= .35f ? "Nigel's halfway through his notebook. He's started underlining things."
                : "Nigel's got nothing in that notebook. Yesterday he drew a duck.",
            TipKind.Trend => $"My sister says the whole town will want {f.Trend} tomorrow. Not me, officer.",
            TipKind.Event => $"It's {f.Event} tomorrow. I've been told to look forward to it.",
            TipKind.Buyer => $"{f.Buyer} dreams about {f.BuyerLikes}. Out loud. With the window open.",
            TipKind.Delivery => "Big delivery here tonight. They leave it in the hall. Turnip guards it. He sleeps like a marrow.",
            _ => $"Say nothing near {f.Loyal}. Has the Ministry on speed dial.",
        };

        /// <summary>The same as a note on the phone.</summary>
        public static string Note(TipKind kind, in GossipFacts f) => kind switch
        {
            TipKind.Inspector => "An inspector has lunch at Dot's Diner today at 13:00. Get any eggs out from under the counter before then.",
            TipKind.Notebook => f.Notebook >= .75f ? "Nosy Nigel's notebook is nearly full. Expect a raid soon."
                : f.Notebook >= .35f ? "Nosy Nigel's notebook is filling up. Keep the heat down to avoid a raid."
                : "Nosy Nigel's notebook is almost empty. No raid soon.",
            TipKind.Trend => $"Tomorrow everybody wants {f.Trend}. Stock up today.",
            TipKind.Event => $"Tomorrow: {f.Event}.",
            TipKind.Buyer => $"{f.Buyer} likes {f.BuyerLikes} and isn't fond of the Ministry. Worth an offer.",
            TipKind.Delivery => "Ration Depot No. 4 gets a big delivery tonight. After curfew the crates stand in the hall, next to a sleeping clerk.",
            _ => $"{f.Loyal} is loyal to the Ministry and may report you. Don't offer them anything.",
        };
    }
}
