using System;
using System.Collections.Generic;
using ProteinUnderground.Sales;

namespace ProteinUnderground.Progress
{
    /// <summary>What a Kingpin and a Liberator can spend their money on: the numbers that aren't in the catalogue, and the words (pure).</summary>
    public static class LateGameRules
    {
        /// <summary>With a friend at the Ministry, some of the paperwork about your deals gets lost.</summary>
        public const float FriendDistrictHeat = .75f;

        /// <summary>Resistance from a day of Radio Gains: as much as one crew poster.</summary>
        public const int RadioResistance = 1;
        /// <summary>Radio Gains texts the crew once in this many days.</summary>
        public const int RadioTextDays = 3;

        /// <summary>How far away people notice the statue, and the seconds until somebody does again.</summary>
        public const float StatueRange = 14f, StatueMinSeconds = 18f, StatueMaxSeconds = 40f;

        /// <summary>Open orders the phone holds: Radio Gains makes room for the orders it brings in.</summary>
        public static int OpenOrders(int most, float orderFactor) => (int)Math.Ceiling(most * Math.Max(1f, orderFactor) - .001f);

        public static bool RadioTexts(int endedDay) => endedDay % RadioTextDays == 0;

        /// <summary>What everybody hears when the crew buys it. An empty sender: nothing to say.</summary>
        public static (string sender, string text) Announcement(UpgradeEffect effect, string brand) => effect switch
        {
            UpgradeEffect.CargoBikes => ("Bolt & Brick",
                "Five cargo bikes, as ordered. They go faster downhill. They go faster uphill too, if your lot eat their own product."),
            UpgradeEffect.MinistryFriend => ("A friend",
                "You don't know me. I work on the third floor, next to the good printer. When they plan a raid I'll cough twice as early. Burn this phone. Not really, phones are expensive."),
            UpgradeEffect.PirateRadio => (RadioStation,
                "This is RADIO GAINS, live from a shed we will not describe! All protein, no lentils. The first song goes out to a Mister Thyme. It's called 'Lift, You Coward'."),
            UpgradeEffect.CrewStatue => ("Parks Department",
                $"Citizens. A bronze statue of {(string.IsNullOrWhiteSpace(brand) ? "an unknown person" : $"\"{brand}\"")} has appeared on Willow Green. Nobody saw it being delivered. It weighs four tonnes, and its owners can have it moved with one phone call. Please stop saluting it."),
            UpgradeEffect.ShakeFountain => ("Minister Thyme",
                "Citizens. The Maple Heights fountain has turned pink and tastes of strawberry. I am told. This is a plumbing matter. Do NOT bring a cup. Do NOT bring a bucket. Put the bucket down, Undersecretary."),
            _ => (null, null)
        };

        public const string RadioStation = "Radio Gains";

        public static string RadioLine(int index) => Pick(s_Radio, index);

        static readonly string[] s_Radio =
        {
            "RADIO GAINS, 98.6 on your dial! Today's weather: cloudy, with a chance of chicken.",
            "RADIO GAINS! A listener asks if tofu counts. We're sending somebody round to give you a hug.",
            "This is RADIO GAINS. The Ministry says we don't exist. Hello to the four officers looking for us with a ladder.",
            "RADIO GAINS traffic news: long queue at the kale counter. Nobody in it. It's just there for show.",
            "RADIO GAINS! It's time for 'Guess that Meat'. Last week's winner has asked us not to say her name. Well done, Judge.",
        };

        /// <summary>The Ministry's own screens can't stop talking about what isn't there.</summary>
        public static void AddSlogans(List<string> to, bool radio, bool statue, bool fountain)
        {
            if (radio)
                to.Add("THERE IS NO RADIO.\nDO NOT TUNE TO 98.6!");
            if (statue)
                to.Add("DO NOT FLEX BACK\nAT THE STATUE!");
            if (fountain)
                to.Add("THE FOUNTAIN IS\nNOT A BEVERAGE!");
        }

        // ---------------------------------------------------------------- the statue

        /// <summary>The name on the plinth, in letters that fit.</summary>
        public static string StatueName(string brand) => string.IsNullOrWhiteSpace(brand) ? "THE CREW" : brand.Trim().ToUpperInvariant();

        /// <summary>The size of those letters: long names get smaller ones.</summary>
        public static float StatueLetters(string name) => Math.Min(.028f, .25f / Math.Max(1, (name ?? string.Empty).Length));

        /// <summary>True believers are appalled. The rest stares, claps or flexes back, but nobody shows off with an officer near.</summary>
        public static DealMood StatueMood(bool believer, bool officerNear, float roll) =>
            believer ? DealMood.Appalled : officerNear || roll < .4f ? DealMood.Gawp : roll < .7f ? DealMood.Flex : DealMood.Clap;

        public static string StatueLine(DealMood mood, int index) => Pick(mood switch
        {
            DealMood.Appalled => s_StatueAppalled, DealMood.Flex => s_StatueFlex, DealMood.Clap => s_StatueClap, _ => s_StatueGawp
        }, index);

        static readonly string[] s_StatueAppalled =
        {
            "It's not even wearing a vest!", "Somebody knit it a jumper!", "Think of the chickens!", "I'm writing to the Ministry. Again."
        };
        static readonly string[] s_StatueGawp =
        {
            "It's looking at my lunch.", "Is that life-size?", "Its arms have arms.", "My nephew looks like that. From very far away."
        };
        static readonly string[] s_StatueFlex = { "Who wore it better?", "Same pose. Same guy.", "We could be brothers!", "Any day now. Any day." };
        static readonly string[] s_StatueClap = { "Now THAT is culture!", "Finally, some art!", "They got the calves right!", "I'd pay to polish that." };

        static string Pick(string[] lines, int index) => lines[(int)((uint)index % (uint)lines.Length)];
    }
}
