using System;

namespace ProteinUnderground.Law
{
    /// <summary>What gives a stranger away. The first four can be seen, the others heard.</summary>
    [Flags]
    public enum Clue : byte
    {
        None = 0,
        /// <summary>A moustache that is coming off.</summary>
        Moustache = 1,
        /// <summary>Big black police boots.</summary>
        Boots = 2,
        /// <summary>A police radio on the chest. It crackles.</summary>
        Radio = 4,
        /// <summary>Forgot to take the badge off.</summary>
        Badge = 8,
        /// <summary>Asks for it like nobody ever asks for it.</summary>
        Opening = 16,
        /// <summary>An odd answer to question 0, 1 or 2 (<see cref="UndercoverRules.OddAnswer"/>).</summary>
        Answer0 = 32,
        Answer1 = 64,
        Answer2 = 128,
    }

    /// <summary>
    /// Undercover officers, pure. A stranger asks to buy: a real customer or an officer. One rule makes it a fair guess: a real
    /// customer has one odd thing about them at the most, and an officer always shows at least two to anyone who looks at them
    /// and asks both questions.
    /// </summary>
    public static class UndercoverRules
    {
        /// <summary>Questions there are, and how many of them a stranger puts up with from each player.</summary>
        public const int Questions = 3, Patience = 2;

        /// <summary>Strangers turn up from this day on, and until this day the officers among them are bad at it.</summary>
        public const int FirstDay = 2, LastClumsyDay = 4;

        /// <summary>Paid on top of the ordinary street price, by both kinds: too good is not a clue.</summary>
        public const float Generous = 1.35f;
        public const int MostUnits = 3;
        /// <summary>Chance that a real customer has one odd thing about them.</summary>
        public const float QuirkChance = 0.5f;

        /// <summary>Real seconds: shouting before he runs, waiting for you to talk, extra while you are talking, giving up on the walk.</summary>
        public const float GotchaSeconds = 2f, WaitSeconds = 40f, TalkSeconds = 40f, WalkSeconds = 75f;
        /// <summary>Metres: where they stop, and how far you can walk before they come after you.</summary>
        public const float StopAt = 2.3f, FollowAt = 5f, Reach = 4.5f;

        public const float StingHeat = 15f, UnmaskedRelief = 10f, OffendedHeat = 4f;
        public const int UnmaskedReputation = 2;
        /// <summary>The share of the price he drops, in Ministry money, when he runs from you.</summary>
        public const float DroppedShare = 0.5f;
        public const float ContactChance = 0.4f;

        const Clue k_Seen = Clue.Moustache | Clue.Boots | Clue.Radio | Clue.Badge;
        static readonly Clue[] s_Disguises = { Clue.Moustache, Clue.Boots, Clue.Radio };
        static readonly Clue[] s_Quirks =
            { Clue.Moustache, Clue.Boots, Clue.Radio, Clue.Opening, Clue.Answer0, Clue.Answer1, Clue.Answer2 };

        public static Clue OddAnswer(int question) => (Clue)((int)Clue.Answer0 << question);
        public static Clue Seen(Clue clues) => clues & k_Seen;

        public static int Count(Clue clues)
        {
            var count = 0;
            for (var bits = (int)clues; bits != 0; bits &= bits - 1)
                count++;
            return count;
        }

        /// <summary>The Ministry sends more of them after a dealer it has heard of.</summary>
        public static float CopChance(float heat) => 0.4f + 0.25f * Clamp01(heat / 100f);

        /// <summary>Game hours until the next stranger.</summary>
        public static float NextVisitHours(float roll) => 3.5f + 3f * Clamp01(roll);

        public static bool Clumsy(int day) => day <= LastClumsyDay;

        /// <summary>What is odd about this one. <paramref name="roll"/> gives 0-1.</summary>
        public static Clue Roll(bool officer, bool clumsy, Func<float> roll)
        {
            if (!officer)
                return roll() < QuirkChance ? s_Quirks[Pick(roll(), s_Quirks.Length)] : Clue.None;

            var first = Pick(roll(), s_Disguises.Length);
            var clues = s_Disguises[first];
            if (clumsy)
            {
                // Everything goes wrong: two things to see, and not one normal sentence.
                clues |= roll() < 0.4f ? Clue.Badge : s_Disguises[(first + 1) % s_Disguises.Length];
                return clues | Clue.Opening | Clue.Answer0 | Clue.Answer1 | Clue.Answer2;
            }
            if (roll() < 0.4f)
                clues |= Clue.Opening;
            // One good answer at the most, so whoever asks two questions hears at least one bad one.
            var rehearsed = Pick(roll(), Questions + 1);
            for (var q = 0; q < Questions; q++)
                if (q != rehearsed)
                    clues |= OddAnswer(q);
            return clues;
        }

        /// <summary>Which line of a list this stranger uses. The same on every PC.</summary>
        public static int Line(int seed, int topic, int count) =>
            count <= 0 ? -1 : (int)((uint)(seed * 486187739 + topic * 16777619) % (uint)count);

        public static int Price(int streetPrice) => Math.Max(1, (int)Math.Round(streetPrice * Generous, MidpointRounding.AwayFromZero));

        static int Pick(float roll, int count) => Math.Min(count - 1, (int)(Clamp01(roll) * count));
        static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
