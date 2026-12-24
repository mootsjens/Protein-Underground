using System;

namespace ProteinUnderground.Sales
{
    /// <summary>What a buyer does with their body once you've put something in their hand (or tried to).</summary>
    public enum DealMood : byte { None, Sniff, Flex, Stash, LookAround, Unimpressed, Refuse, Clap, Gawp, Appalled }

    /// <summary>Which reaction, how long and which words. Only for show: no price, loyalty or heat depends on it.</summary>
    public static class DealReactions
    {
        /// <summary>The buyer waits for the goods to leave your hand.</summary>
        public const float Delay = .4f;

        /// <param name="pleased">They got what they asked for, on time.</param>
        /// <param name="watched">An officer is close enough to make anybody nervous.</param>
        /// <param name="size">The buyer's muscle: 0 for none, 1 for as big as protein gets them.</param>
        /// <param name="last">The previous reaction anywhere, so two sales in a row look different.</param>
        public static DealMood Pick(bool pleased, bool watched, float size, float roll, DealMood last)
        {
            if (!pleased)
                return DealMood.Unimpressed;
            Span<(DealMood mood, float weight)> choices = stackalloc[]
            {
                (DealMood.Sniff, watched ? 0f : 1f),
                (DealMood.Flex, watched ? 0f : .45f + 1.5f * Math.Clamp(size, 0f, 1f)),
                (DealMood.Stash, 1f),
                (DealMood.LookAround, watched ? 1.5f : .7f),
            };
            var total = 0f;
            foreach (ref var choice in choices)
            {
                if (choice.mood == last) choice.weight = 0f;
                total += choice.weight;
            }
            var at = Math.Clamp(roll, 0f, 1f) * total;
            var picked = DealMood.Stash;
            foreach (var choice in choices)
            {
                if (choice.weight <= 0f) continue;
                picked = choice.mood;
                at -= choice.weight;
                if (at < 0f) break;
            }
            return picked;
        }

        public static float Seconds(DealMood mood) => mood switch
        {
            DealMood.Sniff => 2.8f, DealMood.Flex => 2.9f, DealMood.Stash => 2.5f, DealMood.LookAround => 2.9f,
            DealMood.Unimpressed => 2.7f, DealMood.Refuse => 1.7f,
            DealMood.Clap => 3.6f, DealMood.Gawp => 3.4f, DealMood.Appalled => 3f, _ => 0f
        };

        /// <summary>When they open their mouth, in seconds from the start.</summary>
        public static float SpeaksAt(DealMood mood) => mood switch
        {
            DealMood.Sniff => 1.55f, DealMood.Flex => .8f, DealMood.Stash => .7f, DealMood.LookAround => .5f, DealMood.Unimpressed => 1.2f,
            DealMood.Clap => .5f, DealMood.Gawp => .7f, DealMood.Appalled => .3f, _ => .1f
        };

        /// <summary>Until when the goods are in their hand. By then they are inside the jacket, with time left for the arm to come down.</summary>
        public static float HoldsUntil(DealMood mood) => mood switch
        {
            DealMood.Sniff => 2.55f, DealMood.Flex => .41f, DealMood.Stash => 2.3f, DealMood.LookAround => 2.7f, DealMood.Unimpressed => 2.5f, _ => 0f
        };

        public static string[] Lines(DealMood mood) => mood switch
        {
            DealMood.Sniff => s_Sniff, DealMood.Flex => s_Flex, DealMood.Stash => s_Stash, DealMood.LookAround => s_Look,
            DealMood.Unimpressed => s_Unimpressed, DealMood.Refuse => s_Refuse,
            DealMood.Clap => s_Clap, DealMood.Gawp => s_Gawp, DealMood.Appalled => s_Appalled, _ => Array.Empty<string>()
        };

        public static string Line(DealMood mood, int index)
        {
            var lines = Lines(mood);
            return lines.Length == 0 ? string.Empty : lines[(int)((uint)index % (uint)lines.Length)];
        }

        static readonly string[] s_Sniff =
        {
            "Mmm. Forbidden.", "Is that... FLAVOUR?", "Oh, that's the stuff.", "I'd forgotten that smell.", "Smells like 24 grams.", "I'm not crying."
        };
        static readonly string[] s_Flex =
        {
            "It's working already!", "GAINS!", "Feel that. Go on.", "Hello, old friend.", "Suns out!", "Tell nobody. Tell everybody."
        };
        static readonly string[] s_Stash =
        {
            "What? It's a kale bar.", "You saw nothing.", "This is a turnip.", "Pleasure. Goodbye.", "It's for my grandmother.", "My jacket was always this shape."
        };
        static readonly string[] s_Look =
        {
            "Did that pigeon see us?", "Act natural.", "Keep your voice down!", "Are we being watched?", "Lovely weather, stranger!", "That bush moved."
        };
        static readonly string[] s_Unimpressed =
        {
            "Hmm. I've had better.", "This is what I waited for?", "Is it meant to smell like that?", "My lentils had more bite.", "I'm telling Kevin."
        };
        // The street when the crew goes up a rank and a player flexes (CelebrationRules).
        static readonly string[] s_Clap =
        {
            "Look at those ARMS!", "That's my supplier!", "Encore!", "Somebody feed that hero!", "I'd vote for that back!", "Do the other one!", "Bravo! BRAVO!"
        };
        static readonly string[] s_Gawp =
        {
            "Is that... legal?", "I've dropped my turnip.", "Were those always there?", "It has its own shadow.", "I thought those were extinct.", "Don't point. Just look."
        };
        static readonly string[] s_Appalled =
        {
            "Cover yourself!", "Think of the lentils!", "Those are UNLICENSED!", "My eyes! My organic eyes!", "This is a kale zone!"
        };
        // Heard, not read: the refusal itself is already on the screen.
        static readonly string[] s_Refuse = { "Oh no, no, no.", "Hmm. No.", "Not for me!", "Absolutely not!" };
    }
}
