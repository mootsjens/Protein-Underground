using System.Collections.Generic;

namespace ProteinUnderground.Regime
{
    /// <summary>How the crew can force a decree out early. <see cref="Auto"/> uses the built-in task for the decree's Id.</summary>
    public enum RepealTask : byte
    {
        Auto,
        /// <summary>Can't be fought (only Clerk Parsnip's envelope works).</summary>
        None,
        /// <summary>Paste crew posters over the Ministry's billboards.</summary>
        Posters,
        /// <summary>Win the street over: good deals with citizens and customers.</summary>
        WinOver,
        /// <summary>Pay off the official in charge.</summary>
        Bribe,
        /// <summary>Smash snitch boxes.</summary>
        SnitchBoxes,
    }

    /// <summary>A decree's repeal task, worked out from its own fields or the built-in table.</summary>
    public readonly struct RepealPlan
    {
        public readonly RepealTask Task;
        public readonly int Goal;
        public readonly int Cost;
        public readonly string Official;
        public readonly string Broadcast;

        public RepealPlan(RepealTask task, int goal, int cost, string official, string broadcast)
        {
            Task = task;
            Goal = goal;
            Cost = cost;
            Official = official;
            Broadcast = broadcast;
        }

        public bool Fightable => (Task is RepealTask.Posters or RepealTask.WinOver or RepealTask.Bribe or RepealTask.SnitchBoxes) && Goal > 0;
    }

    /// <summary>Fighting back against decrees, and the regime's grip on the town (pure).</summary>
    public static class RepealRules
    {
        /// <summary>Resistance for forcing a decree out, and for each act of resistance (a poster, a smashed box).</summary>
        public const int RepealResistance = 3;
        public const int ActResistance = 1;

        /// <summary>Built-in tasks by decree Id: (task, goal, bribe cost, official, what the Ministry says when it gives in).</summary>
        static readonly Dictionary<string, RepealPlan> s_Plans = new Dictionary<string, RepealPlan>
        {
            ["hen_registration"] = new RepealPlan(RepealTask.WinOver, 6, 0, null,
                "After careful review, hens are once again free to lay without a licence. The Ministry was never against hens. Hens were against the Ministry."),
            ["dairy_danger"] = new RepealPlan(RepealTask.Bribe, 1, 250, "Dairy Inspector Curdle",
                "Following an inspection, milk has been found to be mostly harmless. The inspector has bought a new car. These facts are unrelated."),
            ["early_curfew"] = new RepealPlan(RepealTask.Posters, 2, 0, null,
                "Curfew returns to its usual hour. The Ministry's sign painters could not keep up, and frankly, neither could the moon."),
            ["kale_watch"] = new RepealPlan(RepealTask.WinOver, 5, 0, null,
                "Neighbourhood Kale Watch is disbanded. The neighbours have been watching each other, and they like what they see. The Ministry finds this disturbing."),
            ["blender_licensing"] = new RepealPlan(RepealTask.Bribe, 1, 200, "Licensing Clerk Mulch",
                "Blender licences are abolished, effective immediately. The licensing office has been converted into a smoothie bar. Not by us."),
            ["smile_mondays"] = new RepealPlan(RepealTask.Posters, 1, 0, null,
                "Mandatory Smiling is suspended. Someone drew moustaches on the smile posters, and citizens were smiling for the wrong reasons."),
            ["egg_shape_ordinance"] = new RepealPlan(RepealTask.Posters, 2, 0, null,
                "Oval objects may once again be held in public. The Ministry has inspected Officer Turnip's head and found nothing."),
            ["lentil_levy"] = new RepealPlan(RepealTask.WinOver, 6, 0, null,
                "The Lentil Levy is lifted. Citizens have found other ways to be happy, which the Ministry will be looking into."),
            ["informant_bounty"] = new RepealPlan(RepealTask.SnitchBoxes, 3, 0, null,
                "The Informant Bounty is cancelled. Too many boxes were smashed, and the remaining lentils have been eaten by the officers."),
            ["sleeve_mandate"] = new RepealPlan(RepealTask.Bribe, 1, 300, "the Tailors' Guild",
                "Sleeves are optional once more. The Tailors' Guild has generously advised the Ministry that arms are, after all, arms."),
            ["powder_registry"] = new RepealPlan(RepealTask.Posters, 3, 0, null,
                "The Powder Registry is closed. Officers will no longer taste suspicious bags. Three of them have asked for the bags back."),
            ["walk_dont_run"] = new RepealPlan(RepealTask.WinOver, 4, 0, null,
                "You may run again. The Ministry tried walking everywhere and it took far too long."),
            ["assembly_limit"] = new RepealPlan(RepealTask.Posters, 2, 0, null,
                "You may gather in groups of any size again. Please gather near a Ministry poster, if you can find one that hasn't been pasted over."),
            ["sniffer_dogs"] = new RepealPlan(RepealTask.Bribe, 1, 275, "Kennel Master Fennel",
                "The Canine Nutrition Unit has been retired. The dogs were found to have opinions about lentils, and the Ministry does not employ opinions."),
        };

        const string k_GenericBroadcast = "After much reflection, the Ministry has decided to repeal the {decree}. This was the Ministry's idea. Nobody forced anything.";

        /// <summary>The decree's own repeal fields win; <see cref="RepealTask.Auto"/> takes the built-in plan for its Id.</summary>
        public static RepealPlan PlanFor(DecreeDefinition decree)
        {
            if (decree == null)
                return new RepealPlan(RepealTask.None, 0, 0, null, null);
            s_Plans.TryGetValue(decree.Id ?? string.Empty, out var builtIn);
            var task = decree.RepealTask != RepealTask.Auto ? decree.RepealTask : builtIn.Task == RepealTask.Auto ? RepealTask.None : builtIn.Task;
            var goal = decree.RepealGoal > 0 ? decree.RepealGoal : builtIn.Task == task && builtIn.Goal > 0 ? builtIn.Goal : 2;
            if (task == RepealTask.Bribe)
                goal = 1;
            var cost = decree.RepealCost > 0 ? decree.RepealCost : builtIn.Cost > 0 ? builtIn.Cost : 250;
            var official = !string.IsNullOrWhiteSpace(decree.RepealOfficial) ? decree.RepealOfficial : builtIn.Official ?? "the official in charge";
            var broadcast = !string.IsNullOrWhiteSpace(decree.RepealBroadcast) ? decree.RepealBroadcast : builtIn.Broadcast ?? k_GenericBroadcast;
            return new RepealPlan(task, goal, cost, official, broadcast.Replace("{decree}", decree.DisplayName));
        }

        public static bool HasBuiltIn(string id) => id != null && s_Plans.ContainsKey(id);

        /// <summary>Progress after one act; capped at the goal.</summary>
        public static int Advance(int progress, RepealPlan plan, RepealTask act, int amount = 1) =>
            plan.Fightable && plan.Task == act ? System.Math.Min(plan.Goal, progress + amount) : progress;

        public static bool Done(int progress, RepealPlan plan) => plan.Fightable && progress >= plan.Goal;

        /// <summary>What to do, for the phone: "Paste crew posters over 2 billboards (1/2)".</summary>
        public static string Describe(RepealPlan plan, int progress)
        {
            var left = $"({System.Math.Min(progress, plan.Goal)}/{plan.Goal})";
            switch (plan.Task)
            {
                case RepealTask.Posters: return $"Paste crew posters over {plan.Goal} Ministry billboard{(plan.Goal > 1 ? "s" : "")} {left}";
                case RepealTask.WinOver: return $"Win the street over: {plan.Goal} good deal{(plan.Goal > 1 ? "s" : "")} with locals (not greedy) {left}";
                case RepealTask.Bribe: return $"Pay off {plan.Official}: ${plan.Cost}";
                case RepealTask.SnitchBoxes: return $"Smash {plan.Goal} snitch box{(plan.Goal > 1 ? "es" : "")} {left}";
                default: return "This one can't be fought. Only an envelope will do.";
            }
        }

        /// <summary>How tightly the regime holds the town, 0..1: each point of resistance loosens it a little.</summary>
        public static float Grip(int resistance) => resistance <= 0 ? 1f : 30f / (30f + resistance);

        /// <summary>On a decree day, whether the weakened Ministry fails to agree on a new decree at all.</summary>
        public static bool Stalls(int resistance, float roll) => roll > Grip(resistance);
    }
}
