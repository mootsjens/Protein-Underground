using UnityEngine;

namespace ProteinUnderground.Runners
{
    /// <summary>
    /// Tuning for hired runners (0.1.9): loyal customers who offer to deliver for the crew. Each customer's own traits
    /// (speed, stealth, honesty, wage) live in their <see cref="Sales.CustomerDefinition"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Protein Underground/Runner Settings", fileName = "RunnerSettings")]
    public class RunnerSettings : ScriptableObject
    {
        [Header("Hiring")]
        [Tooltip("How many runners the crew can employ at each street rank (index = rank: Scrawny, Hustler, Supplier).")]
        public int[] MaxRunnersByRank = { 0, 1, 2, 3, 4, 4 };
        [Tooltip("A known customer offers to run for you once their loyalty reaches this.")]
        [Range(0, 100)] public int OfferLoyalty = 60;
        [Tooltip("The crew's street rank before anyone offers (1 = Hustler).")]
        [Min(0)] public int OfferRank = 1;
        [Tooltip("Loyalty a fired runner loses when they go back to being a customer.")]
        [Min(0)] public int FireLoyaltyLoss = 10;
        [Tooltip("Loyalty a runner loses when they quit over unpaid wages.")]
        [Min(0)] public int QuitLoyaltyLoss = 20;

        [Header("Wages")]
        [Tooltip("Days in a row without a wage before a runner quits.")]
        [Min(1)] public int UnpaidDaysToQuit = 3;
        [Tooltip("Amounts on the wage tin's put-in buttons.")]
        public int[] DepositAmounts = { 20, 50, 100 };

        [Header("Walking")]
        [Tooltip("Walking speed (m/s) of a runner with speed 0.")]
        [Min(0.5f)] public float BaseWalkSpeed = 2.2f;
        [Tooltip("Extra m/s at speed 1.")]
        [Min(0f)] public float SpeedPerTrait = 2f;
        [Tooltip("An accepted order is picked up by a runner on auto this many game hours before its window opens.")]
        [Min(0f)] public float AutoLeadHours = 1.5f;
        [Tooltip("A runner who sees an officer this close may take a detour (more likely with stealth).")]
        [Min(0f)] public float DetourRadius = 14f;
        [Tooltip("Real seconds a detour lasts.")]
        [Min(0f)] public float DetourSeconds = 6f;

        [Header("Officers")]
        [Tooltip("Suspicion speed of a runner with stealth 0 (1 = like a player).")]
        [Min(0f)] public float NoticeAtNoStealth = 1.4f;
        [Tooltip("Suspicion speed of a runner with stealth 1.")]
        [Min(0f)] public float NoticeAtFullStealth = 0.35f;
        [Tooltip("Carrying only packed goods: suspicion builds this much slower than with raw goods.")]
        [Range(0f, 1f)] public float PackedNoticeFactor = 0.35f;
        [Tooltip("Carrying only cash: a wad of notes is a little suspicious too.")]
        [Range(0f, 1f)] public float CashNoticeFactor = 0.15f;
        [Tooltip("Chance that a stopped runner with stealth 1 talks their way out before the search.")]
        [Range(0f, 1f)] public float TalkOutAtFullStealth = 0.45f;
        [Tooltip("District heat when a runner is caught (times the runner's own multiplier).")]
        [Min(0f)] public float CaughtDistrictHeat = 6f;
        [Tooltip("Game hours a caught runner spends in jail.")]
        [Min(0f)] public float JailHours = 24f;
        [Tooltip("Bail for a runner at the jail desk.")]
        [Min(0)] public int Bail = 60;

        [Header("Honesty")]
        [Tooltip("Chance to skim a little of the cash on a delivery for a runner with honesty 0.")]
        [Range(0f, 1f)] public float SkimChanceAtNoHonesty = 0.8f;
        [Tooltip("The most of a delivery's cash a runner skims.")]
        [Range(0f, 1f)] public float SkimMaxShare = 0.25f;

        [Header("Dealers")]
        [Tooltip("How many dealers the crew can have. Each needs a bag in the scene (RunnerDirector).")]
        [Min(0)] public int MaxDealers = 1;
        [Tooltip("The most customers one dealer looks after.")]
        [Range(1, 48)] public int MaxClients = 8;
        [Tooltip("A customer (or runner) offers to deal once their loyalty reaches this.")]
        [Range(0, 100)] public int DealerLoyalty = 80;
        [Tooltip("The crew's street rank before anyone offers to deal (2 = Supplier).")]
        [Min(0)] public int DealerRank = 2;
        [Tooltip("The share of every sale the dealer keeps. They get no wage.")]
        [Range(0f, 1f)] public float DealerCut = 0.2f;
        [Tooltip("Loyalty a runner gains with every delivery, so a runner can earn enough trust to deal.")]
        [Min(0)] public int TrustPerDelivery = 1;
        [Tooltip("They text when this many units or fewer are left.")]
        [Min(0)] public int DealerLowStock = 3;
        [Tooltip("They text once they hold this much of the crew's cash.")]
        [Min(1)] public int DealerCashReminder = 300;
        [Tooltip("Game hours between texts about goods they don't have.")]
        [Min(0f)] public float DealerTextHours = 5f;
        [Tooltip("Real seconds a dealer stands still after you open their bag or move something in it.")]
        [Min(0f)] public float DealerWaitSeconds = 12f;

        [Header("Dealer texts (placeholders: {customer} {amount} {cash})")]
        [TextArea] public string[] DealerOfferLines =
        {
            "I've been thinking. People ask me where I get it. What if the answer was \"me\"? Fill my bag, tell me who to look after, and I'll sell for you.",
            "You're too famous to stand in alleys. I'm not. Give me a bag and a list of names. I'll do the alleys.",
            "I trust you. You trust me. Let's ruin that with business. I'll sell to your customers, you fill the bag.",
        };
        [TextArea] public string[] DealerHiredLines =
        {
            "I'm in. Come and fill my bag, then pick who I look after in your CREW tab. I bought a long coat.",
        };
        [TextArea] public string[] DealerLowLines =
        {
            "Bag's nearly empty, boss. I'm selling air soon, and air is still legal.",
            "Running low. Bring me something. Anything. Not lentils.",
        };
        [TextArea] public string[] DealerMissingLines =
        {
            "{customer} wants {amount}. I've got none of it. I offered a firm handshake. They declined.",
            "{customer} asked for {amount}. I opened the bag, we both looked in, it got awkward.",
        };
        [TextArea] public string[] DealerCashLines =
        {
            "I'm carrying ${cash} of yours. I crackle when I walk. Come and get it.",
        };
        [TextArea] public string[] DealerSkimLines =
        {
            "If it looks a bit short, that's... coat expenses.",
        };

        [Header("Texts (placeholders: {amount} {customer} {spot} {cash} {wage} {name} {officer})")]
        [TextArea] public string[] HiredLines =
        {
            "Deal. I'll hang around the lock-up. Fill the wage tin, boss.",
        };
        [TextArea] public string[] PickupLines =
        {
            "Picked up {amount}. Heading to {customer}.",
            "Got {amount} from the fridge. On my way to {spot}.",
        };
        [TextArea] public string[] NoStockLines =
        {
            "Fridge doesn't have {amount} I'm allowed to take. Can't do {customer}'s order.",
        };
        [TextArea] public string[] DetourLines =
        {
            "{officer} nearby. Taking the long way.",
            "Green uniform ahead. Pretending to tie my shoe.",
        };
        [TextArea] public string[] HandoverLines =
        {
            "Handed {customer} the goods. Heading back with ${cash}.",
        };
        [TextArea] public string[] DoneLines =
        {
            "Done. ${cash} in the cash drop.",
        };
        [TextArea] public string[] SkimmedDoneLines =
        {
            "Done. ${cash} in the cash drop... most of it.",
            "Done. ${cash} in the drop. Prices are up, you know how it is.",
        };
        [TextArea] public string[] CancelledLines =
        {
            "{customer}'s deal is off. Bringing the stock back.",
        };
        [TextArea] public string[] TalkedOutLines =
        {
            "{officer} stopped me. Told him I'm collecting for the kale charity. He let me go.",
        };
        [TextArea] public string[] CaughtLines =
        {
            "Busted. {officer} took everything. I'm in a cell. Bail's ${wage} at the jail desk.",
        };
        [TextArea] public string[] CashTakenLines =
        {
            "{officer} took the cash as 'undeclared lentil money'. Sorry boss.",
        };
        [TextArea] public string[] UnpaidLines =
        {
            "No wage in the tin, no work. I'm staying home today.",
            "The tin's empty. I have bills. Kale bills.",
        };
        [TextArea] public string[] QuitLines =
        {
            "Three days without pay. I quit. Don't text me. Unless it's an order.",
        };
        [TextArea] public string[] FiredLines =
        {
            "Fine. I'll go back to buying. Hope you miss me.",
        };
        [TextArea] public string[] BailedLines =
        {
            "Out. Thanks for the bail. Back at the lock-up.",
        };
    }
}
