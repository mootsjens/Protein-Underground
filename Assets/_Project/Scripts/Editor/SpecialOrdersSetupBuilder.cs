using System.Collections.Generic;
using ProteinUnderground.Sales;
using UnityEditor;
using UnityEngine;

namespace ProteinUnderground.Editor
{
    /// <summary>
    /// Special orders: gives every customer their own texts for them. The tuning lives in SalesSettings, whose defaults are right,
    /// and the scene doesn't change.
    /// </summary>
    public static class SpecialOrdersSetupBuilder
    {
        static readonly Dictionary<string, string[]> k_Lines = new Dictionary<string, string[]>
        {
            ["Brock"] = new[]
            {
                "BRO. Leg day. The REAL one this time. I need {amount}. {spot}, {time}. ${price}, plus ${bonus} if you're on time. My legs are scared.",
                "Bro I challenged the whole gym. {amount}. ${price} + ${bonus} if it's on time. {spot}, {time}. Do NOT let me lose to Chad.",
            },
            ["Dolores"] = new[]
            {
                "Double shift at the kale plant. The whole line wants in. {amount}, ${price}. {spot}, {time}. ${bonus} more if I'm not left standing there.",
                "It's the plant's Kale Appreciation Day. I can't do it on kale. {amount}. {spot}, {time}. ${price}, and ${bonus} if you're punctual.",
            },
            ["Gary"] = new[]
            {
                "Hypothetically. The station has a secret brunch. Hypothetically {amount}. ${price}, ${bonus} extra for punctuality. {spot}, {time}. Burn your phone.",
                "Annual fitness test coming up. I cannot pass it on celery. {amount}, ${price}. {spot}, {time}. On time is worth ${bonus}. This is not entrapment.",
            },
            ["Kevin"] = new[]
            {
                "ok so i told a girl i lift. she's coming over. {amount}?? ${price} and ${bonus} extra if ur on time. {spot}, {time}. pls",
                "philosophy society is debating if gains are real. i'm bringing evidence. {amount}, ${price} + ${bonus} on time. {spot}, {time}",
            },
            ["Mildred"] = new[]
            {
                "Hello dear. The aqua-aerobics finals! The girls need {amount}. ${price}, and ${bonus} for being punctual. {spot}, {time}. We intend to crush them.",
                "Mildred here. Bridge night has become arm-wrestling night. {amount} please, ${price}. {spot}, {time}. ${bonus} extra if I'm not kept waiting, dear.",
            },
            ["Priya"] = new[]
            {
                "Secret race. Rooftops. I need {amount}. ${price}. {spot}, {time}. I'm never late, so ${bonus} if you aren't either.",
                "'Special collection: {amount}. ${price}. Pick-up at {spot}, {time}. Early return bonus: ${bonus}.' You know what it means.",
            },
            ["Serenity"] = new[]
            {
                "My advanced class has asked what is inside the singing bowl. We shall need {amount}. ${price}. {spot}, {time}. Punctuality is karma: ${bonus}.",
                "I am hosting a silent retreat. Nobody will hear the shakers. {amount}, ${price}. {spot}, {time}. The universe adds ${bonus} if you flow on time.",
            },
            ["Terry"] = new[]
            {
                "It's Terry! Sorry! It's the cup final! Against the vegan academy! {amount}? ${price}? {spot}, {time}? ${bonus} more if you're on time! Sorry!",
                "The under-9s lost 14-0. They need {amount}. ${price}. {spot}, {time}. I'll add ${bonus} if you're on time. They're very small. Please.",
            },
        };

        [MenuItem("Protein Underground/Set Up Special Orders", priority = 40)]
        public static void SetupMenu() => Debug.Log(Setup());

        /// <summary>For batch mode (-executeMethod).</summary>
        public static void SetupBatch()
        {
            var result = Setup();
            Debug.Log(result);
            if (result.Contains("failed"))
                EditorApplication.Exit(1);
        }

        public static string Setup()
        {
            var done = 0;
            foreach (var pair in k_Lines)
            {
                var customer = AssetDatabase.LoadAssetAtPath<CustomerDefinition>($"Assets/_Project/Data/Customers/{pair.Key}.asset");
                if (customer == null)
                    return $"Special orders failed: no customer {pair.Key}.";
                customer.SpecialLines = pair.Value;
                EditorUtility.SetDirty(customer);
                done++;
            }
            AssetDatabase.SaveAssets();
            return $"Special orders: {done} customers have their own texts.";
        }
    }
}
