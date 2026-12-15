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

        [Header("Day one story: The Kevin Job (0.1.31), by step like the plan")]
        [Tooltip("Game minutes between a step being done and Ron's text about the next one.")]
        [Min(0f)] public float BriefingDelayMinutes = 4f;
        [Tooltip("Ron calls you if an officer comes this close (metres) while you carry goods in the open.")]
        [Min(0f)] public float WalkByRange = 14f;
        [Tooltip("Game minutes after the job is done before Ron points out Nosy Nigel.")]
        [Min(0f)] public float NigelDelayMinutes = 25f;
        public string MinistrySender = "Ministry Alert";
        [TextArea(2, 4)] public string MinistryAlert =
            "MINISTRY OF NUTRITION: Happy Protein Ban Day! One whole year without an illegal omelette. Stay weak. Stay compliant.";
        public string MissionTitle = "THE KEVIN JOB";
        public string[] MissionSteps =
        {
            "Meet me in the yard",
            "Get eggs from Granny Edda",
            "Get silken tofu from Fern",
            "Hide the eggs in the tofu",
            "Put the eggs on Flexlist",
            "Get Kevin his eggs",
            "Pay back my $500",
        };
        [TextArea(2, 5)] public string[] Briefings =
        {
            "Yard behind the lock-up. Now. Got a job for you.",
            "The job: Kevin. Philosophy student, bulking for the beach. It's November. He needs eggs tonight. Granny Edda's expecting you. Say Ron sent you.",
            "You're walking round with eggs. In this town that's a felony. Fern at the Co-op sells silken tofu. Don't buy the whole shop.",
            "Lock-up. Eggs go in the tofu. Gently.",
            "Kevin doesn't text strangers. He checks Flexlist. Put the eggs up.",
            "Kevin's online. When he texts, say yes and be there on time.",
            "Job done. Welcome to the business, partner. Now, about my $500.",
        };
        [TextArea(1, 3)] public string WalkByCall = "BINS. CROUCH. NOW. Green uniform, right by you.";
        [TextArea(1, 3)] public string SearchPassedLine = "See? Nobody looks inside tofu.";
        [TextArea(1, 3)] public string SearchCaughtLine = "They took them. First day's on me: no fine, no cell. Edda's got more. Pack them this time.";
        [Tooltip("Game minutes after a briefing before Ron's side remarks: the bench dare after Edda's, eating an egg after Fern's.")]
        [Min(0f)] public float AsideDelayMinutes = 3f;
        [TextArea(1, 3)] public string DareLine = "Before you go: one set on my bench. Can you even lift a carton?";
        [TextArea(1, 3)] public string RepLine = "Huh. Not bad. Not good either. Go.";
        [TextArea(1, 3)] public string EatLine = "Eat one. (F.) You look like a breadstick.";
        [TextArea(1, 3)] public string AteLine = "Feel that? That's what they banned.";
        [TextArea(1, 3)] public string NigelLine = "Don't look now. Bloke by the lock-up with binoculars. That's Nosy Nigel. He writes things down.";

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
