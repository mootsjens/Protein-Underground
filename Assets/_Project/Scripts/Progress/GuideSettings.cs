using UnityEngine;

namespace ProteinUnderground.Progress
{
    /// <summary>
    /// Big Ron as the guide (0.1.13): his teaching texts (sent once each, when they become useful), the lines of Ron's Plan in
    /// his phone chat, and what he says once the crew knows the business. {decree}, {rank} and {name} are filled in.
    /// </summary>
    [CreateAssetMenu(menuName = "Protein Underground/Guide Settings", fileName = "GuideSettings")]
    public class GuideSettings : ScriptableObject
    {
        [Header("Pacing")]
        [Tooltip("While a text from Ron is unread, the next one waits this many game minutes at most.")]
        [Min(0f)] public float PatienceMinutes = 45f;
        [Tooltip("Game minutes between two comments from Ron (decrees, ranks, district heat).")]
        [Min(0f)] public float CommentGapMinutes = 90f;
        [Tooltip("District heat that gets a comment from Ron (at most once a day).")]
        [Range(0f, 100f)] public float DistrictHeatComment = 60f;

        [Header("Teaching texts, by GuideTip")]
        [TextArea(2, 4)] public string[] Tips =
        {
            "Officers take anything that isn't packed. Get it disguised before you pass a checkpoint.",
            "No packaging? Green Leaf Co-op on Main Street. Silken tofu for eggs, oat milk for milk. Legal as lettuce.",
            "Oat milk goes down the sink, rookie: the one in the lock-up, or Edda's kitchen. Keep the carton.",
            "Packaging goes on the shelf under your workbench; the bench packs from there. Edda's kitchen packs with what you carry.",
            "Neat work. List what you packed on Flexlist so customers know to text you. My plan takes you straight there.",
            "Order in. Accept it, be there in the time window, press E on them. Haggle if you're brave.",
            "Your heat's climbing. Officers search hot faces. Keep everything packed, lie low, and use the fence gap on the east side instead of the checkpoint.",
            "Curfew's at 21:00. Be in bed at home (the lock-up, or the garage once it's yours) by then, or explain yourself to the Ministry.",
            "They got you. Sit tight, or have the crew pay bail at the jail desk.",
            "That's the whole business, partner. You don't need me holding your hand. I'll text when the Chancellor gets creative.",
            "First sale! Every deal builds your name: on time and neatly packed counts extra. Get known and Dmitri the trucker will text you.",
            "You're a Hustler now. Customers who really like you will offer to run deliveries. Hire them from their text; pay them from the wage tin.",
            "Quiet afternoon? The crate gym at home makes you Toned: a bigger backpack, but more suspicious shoulders.",
        };

        [Header("Ron's Plan, by step")]
        public string PlanTitle = "RON'S PLAN";
        public string[] PlanSteps =
        {
            "Come and see me for a loan (behind the lock-up, off Cross Street)",
            "Buy eggs or milk from Granny Edda (south, through the checkpoint)",
            "Buy silken tofu for eggs or oat milk for milk at the Co-op",
            "Pour out oat milk at the sink first. Stock the shelf under the workbench, then use the bench to pack",
            "List what you packed on Flexlist so buyers can text you",
            "Accept an order you can fill. Bring the goods and talk to the buyer during the meetup window",
            "Pay back my $500 (envelope in the lock-up)",
        };
        public string PlanDoneLine = "Plan done. You're in business.";

        [Header("Comments, once the plan is done")]
        [TextArea(1, 3)] public string[] DecreeLines =
        {
            "New decree: {decree}. Kale's scared of you. Take it as a compliment.",
            "{decree}? She's making it up as she goes. So are we. Adapt.",
            "Saw the TV. {decree}. Prices move, the business doesn't.",
        };
        [TextArea(1, 3)] public string[] RankLines =
        {
            "{rank}! I always said you had the shoulders for this.",
            "Word on the street says {rank}. Don't let it go to your head. Let it go to your biceps.",
        };
        [TextArea(1, 3)] public string[] DistrictHeatLines =
        {
            "The whole Burrows is crawling with green uniforms. Quiet day, maybe?",
            "District heat's through the roof. Sell small, pack neat, sleep early.",
        };
    }
}
