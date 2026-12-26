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
            "Claim your free workbench at Bolt & Brick on your phone. Once it is set up, put packaging on its shelf.",
            "Neat work. Now list it on Flexlist.",
            "Order in. Accept it and be there on time. Haggle if you're brave.",
            "Your heat's climbing. Lie low, and try the fence gap on the east side.",
            "Curfew's at 21:00. Be home in bed, or explain yourself to the Ministry.",
            "They got you. Sit tight.",
            "That's the whole business, partner. You don't need me holding your hand. I'll text when the Minister gets creative.",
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
            "I covered a workbench at Bolt & Brick. Claim it on your phone, pick it up outside the lock-up and place it inside. Tofu on the shelf, eggs inside the tofu. Gently.",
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
        [TextArea(1, 3)] public string AteLine = "Feel that? That's what they banned. Train, eat, sleep. You grow at night.";
        [TextArea(1, 3)] public string NigelLine = "Don't look now. Bloke by the lock-up with binoculars. That's Nosy Nigel. He writes things down.";

        [Header("Story chapters (0.1.32), after the first sale")]
        [Tooltip("Game minutes between Ron's end-of-chapter text and his start-of-chapter text.")]
        [Min(0f)] public float ChapterGapMinutes = 20f;
        public ChapterDefinition[] Chapters =
        {
            new ChapterDefinition
            {
                Title = "THE LOCK-UP",
                Goals = new[]
                {
                    new ChapterGoal { Kind = ChapterGoalKind.PayRon, Text = "Pay back my $500" },
                    new ChapterGoal { Kind = ChapterGoalKind.RankJob, Value = 1, Text = "Paste our poster over a billboard" },
                    new ChapterGoal { Kind = ChapterGoalKind.ReachRank, Value = 1, Text = "Become a Hustler" },
                    new ChapterGoal { Kind = ChapterGoalKind.OwnUpgrade, UpgradeId = "garage", Text = "Buy the big garage" },
                },
                Outro = "A garage. A name on the street. And a Minister who's heard it. Turn on the telly.",
                BroadcastTitle = "A WORD ABOUT GAINS",
                BroadcastText = "Citizens. A so-called Protein Pimpernel has been seen in the Burrows. If your neighbour looks rested, strong or happy, call the Ministry. Happiness is not a crime. Yet.",
                BroadcastSlogan = "STAY WEAK. STAY COMPLIANT.",
            },
            new ChapterDefinition
            {
                Title = "THE GARAGE",
                Intro = "Garage is yours. Now make something nobody else has.",
                Goals = new[]
                {
                    new ChapterGoal { Kind = ChapterGoalKind.OwnUpgrade, UpgradeId = "blender", Text = "Get a blender in the garage" },
                    new ChapterGoal { Kind = ChapterGoalKind.LaunchBrand, Text = "Name your own brand on Flexlist" },
                    new ChapterGoal { Kind = ChapterGoalKind.ReachRank, Value = 2, Text = "Become a Supplier" },
                },
                Outro = "Supplier. Your brand's the talk of gyms that don't exist any more. He's on again.",
                BroadcastTitle = "CONTAMINATED POWDER",
                BroadcastText = "Illegal powder sold as {brand} has been found in a school locker. Ministry tests show it is delicious. That is the problem. Report all deliciousness.",
                BroadcastSlogan = "ONE SCOOP TOO MANY IS ONE SCOOP TOO FAR!",
            },
            new ChapterDefinition
            {
                Title = "THE NETWORK",
                Intro = "You can't carry a town on your own back. Hire people. Pay them. Mostly.",
                Goals = new[]
                {
                    new ChapterGoal { Kind = ChapterGoalKind.HireRunners, Value = 2, Text = "Have two runners working for you" },
                    new ChapterGoal { Kind = ChapterGoalKind.ReachRank, Value = 3, Text = "Become a Distributor" },
                    new ChapterGoal { Kind = ChapterGoalKind.RankJob, Value = 4, Text = "Bring home a crate: Evidence Room or night boat" },
                    new ChapterGoal { Kind = ChapterGoalKind.ReachRank, Value = 4, Text = "Become a Kingpin" },
                },
                Outro = "Kingpin. Thyme's got your face on his dartboard. That's how you know it's working.",
                BroadcastTitle = "OPERATION LETTUCE CURTAIN",
                BroadcastText = "From today the Ministry watches every street, every fridge and every suspiciously large forearm. The Protein Pimpernel will be found. Have a nice day.",
                BroadcastSlogan = "MEAT IS DEFEAT!",
            },
            new ChapterDefinition
            {
                Title = "THE RESISTANCE",
                Intro = "The town's listening now. Let's give them something to hear.",
                Goals = new[]
                {
                    new ChapterGoal { Kind = ChapterGoalKind.RankJob, Value = 5, Text = "Get Thyme's grip down to half" },
                    new ChapterGoal { Kind = ChapterGoalKind.ReachRank, Value = 5, Text = "Become a Liberator" },
                },
                Outro = "Liberator. The whole town knows your name, and half of it can bench Thyme. Get ready, partner.",
                BroadcastTitle = "A PERFECTLY NORMAL ANNOUNCEMENT",
                BroadcastText = "The Ministry is aware of rumours about a so-called Protein Liberation Day. There is no such day. Please stop flexing at the cameras.",
                BroadcastSlogan = "REAL CITIZENS EAT THEIR GREENS!",
            },
            new ChapterDefinition
            {
                Title = "PROTEIN LIBERATION DAY",
                Intro = "His gate's open and he's behind it. We don't sneak in this time. We bring the whole town, and they'd better be big. Tell them, show them, feed them, grow them.",
                Goals = new[]
                {
                    new ChapterGoal { Kind = ChapterGoalKind.TellTheTown, Text = "Tell the town the truth, on his own television" },
                    new ChapterGoal { Kind = ChapterGoalKind.FindTheProof, Text = "Get a crate home from the freezer behind his bookcase" },
                    new ChapterGoal { Kind = ChapterGoalKind.FeedTheCrowd, Text = "Put 20 portions on the long table in Maple Square" },
                    new ChapterGoal { Kind = ChapterGoalKind.JackTheRegulars, Text = "Get every customer in town jacked" },
                },
                Outro = "They've heard it, they've seen it, there's dinner, and nobody fits through a door. Nail a notice to that table. You pick the day, partner. It starts at noon the day after.",
            },
        };

        [Header("Comments, once the plan is done")]
        [TextArea(1, 3)] public string[] DecreeLines =
        {
            "New decree: {decree}. Thyme's scared of you. Take it as a compliment.",
            "{decree}? He's making it up as he goes. So are we. Adapt.",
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
