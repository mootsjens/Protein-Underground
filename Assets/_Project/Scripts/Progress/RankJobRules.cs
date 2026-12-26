using System;
using System.Collections.Generic;

namespace ProteinUnderground.Progress
{
    /// <summary>The one thing a crew has to do for a rank, besides getting its name around.</summary>
    public enum RankJobKind : byte
    {
        None,
        /// <summary>Paste crew posters over the Ministry's billboards.</summary>
        PastePoster,
        /// <summary>Pay back all of Big Ron's loan.</summary>
        PayRon,
        /// <summary>Have this many people working for the crew at once.</summary>
        HireRunners,
        /// <summary>Bring home crates from the Evidence Room or the night boat.</summary>
        CrateHome,
        /// <summary>Reach this much resistance, which loosens the regime's grip.</summary>
        LoosenGrip,
    }

    /// <summary>What the crew has now, as far as the jobs care. Crates aren't in it: they count at the moment they get home.</summary>
    public struct RankJobProgress
    {
        public int Posters;
        public bool LoanPaid;
        public int Runners;
        public int Resistance;
    }

    /// <summary>
    /// A rank takes reputation and one job (pure). A finished job stays finished (a bit per rank, saved), whatever happens to the runner
    /// or the poster afterwards, and can be done long before the reputation is there. Ranks still go in order.
    /// </summary>
    public static class RankJobRules
    {
        /// <summary>The first save version that knows about jobs.</summary>
        public const int FirstVersion = 42;

        public static bool HasJob(int rank, IReadOnlyList<RankDefinition> ranks) =>
            ranks != null && rank > 0 && rank < ranks.Count && ranks[rank] != null && ranks[rank].Job != RankJobKind.None;

        /// <summary>Whether nothing but reputation stands between the crew and this rank.</summary>
        public static bool IsDone(int rank, int jobs, IReadOnlyList<RankDefinition> ranks) => !HasJob(rank, ranks) || (jobs & (1 << rank)) != 0;

        /// <summary>The highest rank with the reputation and the job done, for it and every rank below it.</summary>
        public static int RankFor(int reputation, int jobs, IReadOnlyList<RankDefinition> ranks)
        {
            var most = ProgressRules.RankFor(reputation, ranks);
            var rank = 0;
            while (rank < most && IsDone(rank + 1, jobs, ranks))
                rank++;
            return rank;
        }

        /// <summary>The reputation for the next rank is there, and only its job isn't.</summary>
        public static bool WaitsForJob(int reputation, int jobs, IReadOnlyList<RankDefinition> ranks) =>
            RankFor(reputation, jobs, ranks) < ProgressRules.RankFor(reputation, ranks);

        /// <summary>How far a job is, up to its goal.</summary>
        public static int Count(RankDefinition rank, in RankJobProgress p)
        {
            var count = rank.Job switch
            {
                RankJobKind.PastePoster => p.Posters,
                RankJobKind.PayRon => p.LoanPaid ? Goal(rank) : 0,
                RankJobKind.HireRunners => p.Runners,
                RankJobKind.LoosenGrip => p.Resistance,
                _ => 0,
            };
            return Math.Max(0, Math.Min(count, Goal(rank)));
        }

        public static int Goal(RankDefinition rank) => Math.Max(1, rank.JobGoal);

        /// <summary>The finished jobs, with the ones that are finished by now added.</summary>
        public static int Collect(int jobs, in RankJobProgress p, IReadOnlyList<RankDefinition> ranks)
        {
            for (var i = 1; ranks != null && i < ranks.Count; i++)
            {
                if (HasJob(i, ranks) && Count(ranks[i], p) >= Goal(ranks[i]))
                    jobs |= 1 << i;
            }
            return jobs;
        }

        /// <summary>The finished jobs, with every one of this kind added (for things that happen, rather than things a crew has).</summary>
        public static int Finish(int jobs, RankJobKind kind, IReadOnlyList<RankDefinition> ranks)
        {
            for (var i = 1; ranks != null && i < ranks.Count; i++)
            {
                if (HasJob(i, ranks) && ranks[i].Job == kind)
                    jobs |= 1 << i;
            }
            return jobs;
        }

        /// <summary>A save from before the jobs keeps the rank its reputation had earned.</summary>
        public static int Migrate(int version, int jobs, int reputation, IReadOnlyList<RankDefinition> ranks)
        {
            if (version >= FirstVersion)
                return jobs;
            jobs = 0;
            for (var i = ProgressRules.RankFor(reputation, ranks); i > 0; i--)
                jobs |= 1 << i;
            return jobs;
        }

        /// <summary>The job in one line, with how far it is when there is something to count.</summary>
        public static string Line(int rank, int jobs, in RankJobProgress p, IReadOnlyList<RankDefinition> ranks)
        {
            if (!HasJob(rank, ranks))
                return string.Empty;
            var job = ranks[rank];
            if (IsDone(rank, jobs, ranks))
                return "✓ " + job.JobText;
            return Goal(job) > 1 ? $"{job.JobText} ({Count(job, p)}/{Goal(job)})" : job.JobText;
        }
    }
}
