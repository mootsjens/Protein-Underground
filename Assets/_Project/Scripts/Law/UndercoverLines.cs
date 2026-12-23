namespace ProteinUnderground.Law
{
    /// <summary>What strangers say. Real customers sound like people; undercover officers sound like a form being read out.</summary>
    public static class UndercoverLines
    {
        public static readonly string[] Questions =
        {
            "What do you bench?",
            "Who sent you?",
            "What's it for?",
        };

        static readonly string[] s_Opening =
        {
            "Psst. You're the one with the goods, right? I've eaten nothing but soup since March.",
            "Hey. Word is you can get things. Things with... yolk.",
            "Sorry to bother you. My arms are getting shorter. Can you help?",
            "Is it you? Please say it's you. I dreamt about a boiled egg again.",
        };

        static readonly string[] s_OddOpening =
        {
            "Good day, fellow criminal. One illegal protein, please.",
            "Hello. I am a normal citizen. I would like to do a crime with you.",
            "Greetings, bro. Do you have any of the contraband, as defined in section four?",
            "I wish to purchase muscles. Please speak clearly and towards my collar.",
        };

        static readonly string[][] s_Answers =
        {
            new[]
            {
                "Forty. Used to be sixty. Then came the lentils.",
                "The bar. Just the bar. Don't laugh.",
                "My sofa, mostly. It's the only thing they haven't banned.",
            },
            new[]
            {
                "A mate from the gym. Well, from the car park where the gym was.",
                "Nobody. You smell of bacon. It's wonderful.",
                "My gran. She won't say how she knows you.",
            },
            new[]
            {
                "I couldn't open a jar yesterday. My daughter did it. She's four.",
                "My wedding's in June. I'd like to fill the suit.",
                "Breakfast. Remember breakfast?",
            },
        };

        static readonly string[][] s_OddAnswers =
        {
            new[]
            {
                "I bench the usual amount. Of benches.",
                "That is classif... twelve. Twelve bench.",
                "Between one and nine hundred kilograms, like everybody.",
            },
            new[]
            {
                "The, uh, underworld. All of it. They say hi.",
                "My supervi... my super friend. From crime.",
                "Nobody sent me. Nobody at all is sitting in a van.",
            },
            new[]
            {
                "For evid... for eating. With my criminal mouth.",
                "I shall use it for gains, which I know are illegal under the Wellness Act.",
                "It is for the bodybuild. I am going to build one.",
            },
        };

        static readonly string[] s_Gotcha =
        {
            "GOTCHA! Undercover! I've been undercover this WHOLE TIME!",
            "HA! It's me! A POLICEMAN! Nobody move! Especially you!",
            "FREEZE! That was a real egg and this was a fake moustache!",
        };

        static readonly string[] s_Unmasked =
        {
            "What? No! How did you... I mean, what's a policeman? I have to go.",
            "It was the voice, wasn't it? Sergeant said it was the voice.",
            "Abort! ABORT! I'm not talking to you, I'm talking to my collar!",
        };

        static readonly string[] s_Offended =
        {
            "A COP? Me? I cried at a picture of a steak this morning!",
            "I have never been so insulted. I can bench FORTY.",
            "Do I look like I work for those people? Right. I'm off. Hungry.",
        };

        static readonly string[] s_Thanks =
        {
            "You're an angel. A big, sweaty angel.",
            "Keep the change. I'm going to eat this behind a shed.",
            "I can feel it working and I haven't opened it.",
        };

        static readonly string[] s_Refused =
        {
            "Fine. Back to the chickpeas.",
            "No? Okay. I'll just go and look at a photo of a chicken.",
            "Understood. I was never here. Neither were my biceps.",
        };

        public static string Opening(int seed, Clue clues) => Say((clues & Clue.Opening) != 0 ? s_OddOpening : s_Opening, seed, 0);

        public static string Answer(int seed, Clue clues, int question) =>
            Say(((clues & UndercoverRules.OddAnswer(question)) != 0 ? s_OddAnswers : s_Answers)[question], seed, 1 + question);

        public static string Gotcha(int seed) => Say(s_Gotcha, seed, 4);
        public static string Unmasked(int seed) => Say(s_Unmasked, seed, 5);
        public static string Offended(int seed) => Say(s_Offended, seed, 6);
        public static string Thanks(int seed) => Say(s_Thanks, seed, 7);
        public static string Refused(int seed) => Say(s_Refused, seed, 8);

        static string Say(string[] lines, int seed, int topic) => lines[UndercoverRules.Line(seed, topic, lines.Length)];
    }
}
