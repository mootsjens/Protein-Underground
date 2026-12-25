using System.Collections.Generic;

namespace ProteinUnderground.Regime
{
    /// <summary>
    /// Why the Ministry says it enacted a decree: a line in the broadcast and the phone's decree list that names what the
    /// crew did since the last decree. Each decree can set its own lines (<see cref="DecreeDefinition.Reason"/>); when it
    /// doesn't, the built-in line for its Id is used, and failing that a generic one. Pure.
    /// </summary>
    public static class DecreeReasons
    {
        /// <summary>At least this many trigger events before the Ministry blames the crew outright.</summary>
        public const int BlameFrom = 2;

        public const string NoBrand = "a certain protein hooligan";

        /// <summary>Built-in lines by decree Id: (when the crew caused it, when nothing did). {count}, {brand}, {product}.</summary>
        static readonly Dictionary<string, (string blame, string quiet)> s_Lines = new Dictionary<string, (string, string)>
        {
            ["hen_registration"] = (
                "Since my last address, {count} dozen eggs have been sold in the Burrows. Ministry experts have traced the yolk to {brand}.",
                "Hens across the region have been looking smug. The Ministry wants to know why."),
            ["dairy_danger"] = (
                "{count} litres of real milk have changed hands in the Burrows. The Ministry has followed the smell to {brand}.",
                "A cow was seen near the city wall. She looked well fed. Too well fed."),
            ["early_curfew"] = (
                "Citizens were caught enjoying the night {count} times since my last address. The night is not for enjoying. It is for sleeping, and for informing.",
                "The moon has been rising earlier than usual, which the Ministry finds suspicious."),
            ["kale_watch"] = (
                "The Ministry counted {count} suspicious handshakes in the Burrows, each ending in a bulge. We know it is {brand}. We simply cannot prove it. Yet.",
                "Neighbours have been far too friendly lately. Friendliness is how it starts."),
            ["blender_licensing"] = (
                "{count} packs of so-called vegan groceries were found to contain things that were not vegan. Somebody has been blending. Somebody called {brand}.",
                "A blender was heard at three in the morning. It sounded happy."),
            ["smile_mondays"] = (
                "Ministry research shows citizens frown 14 percent more since the protein ban. This has nothing to do with the protein ban.",
                "Ministry research shows citizens frown 14 percent more since the protein ban. This has nothing to do with the protein ban."),
            ["egg_shape_ordinance"] = (
                "{count} dozen eggs were sold right under our noses, some of them disguised as eggs. Thank you, {brand}.",
                "A citizen was seen holding a potato in a way that suggested an egg."),
            ["lentil_levy"] = (
                "{count} vegan products were bought this week for all the wrong reasons. The Ministry can tell. So can the lentils. We are looking at you, {brand}.",
                "The national lentil reserve is running low. Someone has to pay for it, and that someone is you."),
            ["informant_bounty"] = (
                "{count} deals were done in the Burrows since my last address and not one of them was reported. Citizens, this is embarrassing.",
                "Our informants report that they have nothing to report. That has been reported."),
            ["sleeve_mandate"] = (
                "{count} citizens were arrested with forearms far larger than the law allows. Sleeves have been hiding nothing. That ends today.",
                "A citizen rolled up his sleeves in public on Tuesday. Three bystanders fainted."),
            ["powder_registry"] = (
                "{count} tubs of {product} were sold in the Burrows under the name {brand}. Powder is now a controlled substance. All powder.",
                "A flour delivery made a grown man flex. Flour is under review."),
            ["walk_dont_run"] = (
                "Citizens were seen out after curfew {count} times, and every one of them was running. Innocent people stroll. The guilty sprint.",
                "A jogger passed the Ministry this morning looking far too pleased with himself. Pace is a privilege."),
            ["assembly_limit"] = (
                "{count} deals were done in the Burrows since my last address, and none of them were done alone. Somebody is organising. Somebody called {brand}.",
                "Three citizens were seen laughing together outside the bakery. Nobody laughs that hard about bread."),
            ["sniffer_dogs"] = (
                "{count} packs of vegan groceries were found to contain no vegan groceries. Our officers could not tell the difference. We have hired somebody who can.",
                "A tofu box was seen in the Burrows looking unusually delicious."),
        };

        static readonly string[] s_GenericBlame =
        {
            "The Ministry has noticed what {brand} has been up to. It has noticed {count} times.",
            "After {count} incidents involving {brand}, the Ministry has run out of patience and most of its lettuce.",
        };

        static readonly string[] s_GenericQuiet =
        {
            "The Ministry acts for your own good. It always has. It always will.",
            "No reason is needed. Asking for one is noted on your file.",
        };

        /// <summary>The reason line for a decree the Ministry just picked.</summary>
        /// <param name="count">What the decree reacts to since the last decree (units sold, deals, arrests...).</param>
        /// <param name="brand">The crew's brand, or empty if they have none yet.</param>
        /// <param name="product">The trigger product's name, or empty.</param>
        /// <param name="pick">Any number: picks among generic lines, so the same input gives the same line.</param>
        public static string For(DecreeDefinition decree, int count, string brand, string product, int pick = 0)
        {
            var blame = count >= BlameFrom && decree != null && decree.Trigger != DecreeTrigger.None;
            string template = null;
            if (decree != null)
            {
                template = blame ? decree.Reason : decree.QuietReason;
                if (string.IsNullOrWhiteSpace(template) && decree.Id != null && s_Lines.TryGetValue(decree.Id, out var lines))
                    template = blame ? lines.blame : lines.quiet;
            }
            if (string.IsNullOrWhiteSpace(template))
            {
                var pool = blame ? s_GenericBlame : s_GenericQuiet;
                template = pool[(pick % pool.Length + pool.Length) % pool.Length];
            }
            return Fill(template, count, brand, product);
        }

        public static string Fill(string template, int count, string brand, string product) =>
            (template ?? string.Empty)
                .Replace("{count}", count.ToString())
                .Replace("{brand}", string.IsNullOrWhiteSpace(brand) ? NoBrand : brand.Trim())
                .Replace("{product}", string.IsNullOrWhiteSpace(product) ? "protein" : product.Trim().ToLowerInvariant());

        /// <summary>Whether a decree Id has built-in lines (for tests and the setup builder).</summary>
        public static bool HasBuiltIn(string id) => id != null && s_Lines.ContainsKey(id);
    }
}
