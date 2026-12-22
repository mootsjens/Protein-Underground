using UnityEngine;

namespace ProteinUnderground.Raids
{
    /// <summary>All tuning and texts for the Ministry's raids on the crew's home (0.1.30).</summary>
    [CreateAssetMenu(menuName = "Protein Underground/Raid Settings", fileName = "RaidSettings")]
    public class RaidSettings : ScriptableObject
    {
        [Header("When the Ministry comes")]
        [Tooltip("Heat (the hottest player's or the district's) from which the Ministry builds a case.")]
        public float HotHeat = 45f;
        [Tooltip("Game hours of that before they come.")]
        [Min(0.1f)] public float HoursToRaid = 3f;
        [Tooltip("What the case loses per game hour while things are quiet.")]
        public float CoolPerHour = 0.25f;
        [Tooltip("However much Nigel writes down, they don't come while the heat is below this.")]
        public float MinimumHeat = 20f;
        [Tooltip("No raids before this day, so a new crew can find its feet.")]
        [Min(1)] public int FirstRaidDay = 3;
        [Tooltip("The next raid comes at least this many days after the last one.")]
        [Min(1)] public int DaysBetweenRaids = 2;
        [Tooltip("Raids start between these hours of the day.")]
        public float FromHour = 8f;
        public float ToHour = 20f;

        [Header("Nosy Nigel (what he writes down, in hours added to the case)")]
        [Tooltip("Per real second the blender runs.")]
        public float NigelNoisePerSecond = 0.02f;
        [Tooltip("The same after curfew.")]
        public float NigelNightNoisePerSecond = 0.06f;
        [Tooltip("Per real second he sees someone outside with unpacked goods.")]
        public float NigelSeesPerSecond = 0.03f;
        public float NigelRange = 6f;
        [Min(0)] public int HushPrice = 20;
        [Tooltip("Added to the price every time he's paid.")]
        [Min(0)] public int HushPriceStep = 10;
        [Min(0)] public int HushPriceMax = 80;
        [Tooltip("Hours he tears out of his notebook when paid.")]
        public float HushHours = 1.5f;

        [Header("The raid (real seconds)")]
        [Min(5f)] public float WarningSeconds = 60f;
        [Tooltip("The squad comes into view this long before the door opens.")]
        [Min(1f)] public float WalkSeconds = 14f;
        [Min(2f)] public float SearchSeconds = 14f;
        [Min(1f)] public float LeaveSeconds = 10f;

        [Header("What they find")]
        [Tooltip("From this many units it's a big find.")]
        [Min(2)] public int BigFindUnits = 9;
        [Tooltip("A blender that's running or not wiped counts as this many units.")]
        [Min(1)] public int BlenderEvidenceUnits = 4;
        [Tooltip("Chance to check the floorboard, per raid it has survived since it was last found. The first time is free.")]
        [Range(0f, 1f)] public float StashChancePerRaid = 0.2f;
        [Range(0f, 1f)] public float StashChanceMax = 0.6f;

        [Header("What it costs")]
        public float SomeFineMultiplier = 1f;
        public float BigFineMultiplier = 1.75f;
        public float SomeHeat = 8f;
        public float BigHeat = 20f;
        [Tooltip("Share of the crew's dirty cash a raid bags when it finds some goods, or a lot (clean NutriPay money is on the record and stays).")]
        [Range(0f, 1f)] public float SomeCashSeized = 0.15f;
        [Range(0f, 1f)] public float BigCashSeized = 0.3f;
        [Tooltip("A clean raid: the district loses this much heat...")]
        public float CleanDistrictRelief = 20f;
        [Tooltip("...and everyone who was home loses this much.")]
        public float CleanPlayerRelief = 20f;

        [Header("Texts ({place} is where the crew lives)")]
        public string MinisterName = "Minister Basil Thyme";
        [Tooltip("Halfway to a raid.")]
        [TextArea] public string[] HintTexts =
        {
            "Citizens of the Burrows. I have a very sensitive nose, and I smell WHEY. I'm narrowing it down. Minister Basil Thyme, Nutrition Enforcement",
            "A concerned resident reports 'grunting' near the lock-ups. I do not tolerate grunting. My clipboard is ready. Minister Basil Thyme",
        };
        public string TipSender = "Big Ron";
        [TextArea] public string[] WarningTexts =
        {
            "KID. Nosy Nigel just phoned the Ministry. Thyme's on his way to {place}. Go go go",
            "Thyme's coming to {place}. One minute. Floorboard, blender, GO. If anyone asks, you're into macrame.",
        };
        [TextArea] public string[] CleanTexts =
        {
            "I found one cushion, one plant and an atmosphere of guilt. You win today. I shall be back, with a bigger magnifying glass.",
            "Nothing. Not a crumb. Nobody is this innocent. I'm writing that down.",
        };
        [TextArea] public string[] SomeTexts =
        {
            "Aha! I knew it. I could smell the amino acids from the street. The rest of it is here somewhere, and so am I.",
            "Contraband, next to the kettle. The KETTLE. I'm not angry, I'm composting.",
        };
        [TextArea] public string[] BigTexts =
        {
            "In thirty years of lentils I have never seen such a hoard. This is going on television. I'm wearing the good hat.",
            "It took two officers to carry it out, and they're not even allowed to have muscles. Magnificent. Disgusting.",
        };

        static RaidSettings s_Fallback;
        public static RaidSettings Fallback => s_Fallback != null ? s_Fallback : s_Fallback = CreateInstance<RaidSettings>();
    }
}
