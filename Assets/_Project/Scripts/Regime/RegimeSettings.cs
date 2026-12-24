using System.Collections.Generic;
using UnityEngine;

namespace ProteinUnderground.Regime
{
    /// <summary>The decree list and timing, Minister Thyme's broadcast and the propaganda slogans.</summary>
    [CreateAssetMenu(menuName = "Protein Underground/Regime Settings", fileName = "RegimeSettings")]
    public class RegimeSettings : ScriptableObject
    {
        [Header("Decrees")]
        public List<DecreeDefinition> Decrees = new List<DecreeDefinition>();
        [Tooltip("A new decree at the end of every Nth day.")]
        [Min(1)] public int DecreeEveryDays = 3;
        [Tooltip("At most this many decrees are active; the oldest expires when a new one comes.")]
        [Min(1)] public int MaxActive = 3;

        [Header("Street events (0.1.33)")]
        [Tooltip("Only add at the end: today's event is synced by position.")]
        public List<StreetEvent> StreetEvents = new List<StreetEvent>();
        [Tooltip("Chance of an event on a day.")]
        [Range(0f, 1f)] public float EventChance = 0.55f;
        [Tooltip("No events before this day (day one is the Kevin Job).")]
        [Min(1)] public int EventFirstDay = 2;
        [Tooltip("Who texts the morning news.")]
        public string EventSender = "Burrows Residents";

        [Header("Fighting a decree (0.1.33)")]
        [Tooltip("Clerk Parsnip loses a decree's paperwork from this rank (index into the progress settings' ranks).")]
        [Min(0)] public int RepealRank = 2;
        [Tooltip("The envelope, from crew cash.")]
        [Min(0)] public int RepealCost = 300;
        public string ClerkName = "Clerk Parsnip";
        [Tooltip("The clerk's text to everyone. {decree} = its name.")]
        [TextArea(2, 4)] public string RepealText = "Envelope received. The {decree} paperwork has been... misplaced. Don't write again until the next decree.";

        [Header("Broadcast")]
        [Tooltip("The one in charge. The same name as in the raid settings, so his texts share one chat.")]
        public string MinisterName = "Minister Basil Thyme";
        public string BroadcastHeader = "MINISTRY OF NUTRITION · EMERGENCY BROADCAST";
        public string DismissText = "UNDERSTOOD, MINISTER";
        [Tooltip("Said before every decree.")]
        public string[] Openings =
        {
            "Good morning, citizens. Please put down your eggs.",
            "Citizens! I come to you from my lettuce-lined office.",
            "Attention, Burrows. This broadcast is gluten-free and mandatory.",
            "Citizens! I speak to you today from a proper chair.",
        };
        [Tooltip("Said after every decree.")]
        public string[] Closings =
        {
            "Stay weak. Stay compliant. Kale be with you.",
            "Remember: a hungry citizen is a peaceful citizen.",
            "This message was brought to you by fibre.",
        };

        [Header("Propaganda")]
        [Tooltip("Shown when nothing special is going on.")]
        public string[] DefaultSlogans =
        {
            "MEAT IS DEFEAT!",
            "STAY WEAK.\nSTAY COMPLIANT.",
            "REAL CITIZENS\nEAT THEIR GREENS!",
            "ONE SCOOP TOO MANY\nIS ONE SCOOP TOO FAR!",
            "PROTEIN BUILDS\nREBELLION!",
        };
        [Tooltip("When the team got arrested at least this often since yesterday's morning.")]
        [Min(1)] public int ArrestSloganThreshold = 2;
        public string[] ArrestSlogans =
        {
            "REPORT YOUR NEIGHBOUR.\nTHEY'D REPORT YOU.",
            "ANOTHER SMUGGLER\nCOMPOSTED. GOOD JOB!",
        };
        [Tooltip("When district heat is at least this.")]
        [Range(0f, 100f)] public float HeatSloganThreshold = 50f;
        public string[] HeatSlogans =
        {
            "REPORT THE\nSMOOTHIE MAN!",
            "SEEN A BICEP?\nCALL THE MINISTRY.",
        };
        [Tooltip("The rotation is topped up with regular slogans to at least this many, so a single decree does not take over every billboard.")]
        [Min(1)] public int MinSlogans = 4;
        [Tooltip("Game minutes each slogan stays up before the next one.")]
        [Min(1f)] public float SloganGameMinutes = 10f;

        [Header("Crew posters: the crew pastes over the regime's billboards")]
        [Tooltip("What printing one poster costs, from crew cash.")]
        [Min(0)] public int PosterCost = 10;
        [Tooltip("Player heat for pasting one up; an officer who sees it comes straight over.")]
        [Min(0f)] public float PasteHeat = 8f;
        [Tooltip("Reputation for each poster pasted.")]
        [Min(0)] public int PasteReputation = 3;
        [Tooltip("District heat per game hour from each crew poster that is up.")]
        [Min(0f)] public float PosterHeatPerHour = 0.4f;
        [Tooltip("Each crew poster up makes passers-by this much less loyal to the regime (less likely to report you).")]
        [Range(0f, 1f)] public float PosterLoyaltyDrop = 0.12f;
        [Tooltip("Never less loyal than this share of normal, however many posters are up.")]
        [Range(0f, 1f)] public float PosterLoyaltyFloor = 0.4f;
        [Tooltip("Game hours before the Ministry's painters cover a poster: somewhere between these. Faster when the district is hot.")]
        [Min(0.5f)] public float PaintMinHours = 10f;
        [Min(0.5f)] public float PaintMaxHours = 30f;
        [Tooltip("At 100 district heat the painters come this much sooner (0.5 = in half the time).")]
        [Range(0f, 0.9f)] public float PaintHeatHaste = 0.5f;
        public string[] CrewSlogans =
        {
            "PROTEIN BUILDS\nREBELLION!",
            "EAT THE EGG.\nBE THE EGG.",
            "THEY CAN'T BAN\nBICEPS",
            "DO YOU EVEN LIFT,\nMINISTER?",
            "GAINS ARE A\nHUMAN RIGHT",
        };
        public string[] PaintedOverTexts =
        {
            "Ministry Painting Dept.: your poster at {place} has been corrected. It now says EAT YOUR GREENS. You're welcome.",
            "Ministry Painting Dept.: unauthorised enthusiasm removed from {place}. Three coats of beige. Do not try again.",
            "Ministry Painting Dept.: {place} is clean again. The painter needed a lie down. He'd read the poster.",
        };
    }
}
