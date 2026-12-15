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
            "Officers take anything that isn't packed. Disguise it first.",
            "No packaging? Green Leaf Co-op. Legal as lettuce.",
            "Oat milk goes down the sink, rookie. Keep the carton.",
            "Packaging goes on the shelf under your workbench.",
            "Neat work. Now list it on Flexlist.",
            "Order in. Accept it and be there on time. Haggle if you're brave.",
            "Your heat's climbing. Lie low, and try the fence gap on the east side.",
            "Curfew's at 21:00. Be home in bed, or explain yourself to the Ministry.",
            "They got you. Sit tight.",
            "That's the whole business, partner. You don't need me holding your hand. I'll text when the Chancellor gets creative.",
            "First sale! Keep it up and Dmitri the trucker will text you.",
            "You're a Hustler now. Your best customers will offer to run deliveries.",
            "Quiet afternoon? Hit the crate gym at home.",
        };

        [Header("Ron's Plan, by step")]
        public string PlanTitle = "RON'S PLAN";
        public string[] PlanSteps =
        {
            "Come and see me for a loan",
            "Buy eggs or milk from Granny Edda",
            "Buy packaging at the Co-op",
            "Pack your goods at the workbench",
            "List it on Flexlist",
            "Make your first deal",
            "Pay back my $500",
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
