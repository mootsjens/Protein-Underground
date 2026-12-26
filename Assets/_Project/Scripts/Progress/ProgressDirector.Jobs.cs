using ProteinUnderground.Regime;
using ProteinUnderground.Runners;
using Unity.Netcode;

namespace ProteinUnderground.Progress
{
    /// <summary>The job that comes with every rank: which ones are finished, and what happens when one is. The rules are in
    /// <see cref="RankJobRules"/>, the jobs themselves in <see cref="ProgressSettings.Ranks"/>.</summary>
    public partial class ProgressDirector
    {
        // A bit per rank. Host writes, saved.
        readonly NetworkVariable<int> m_Jobs = new NetworkVariable<int>();
        // Host: the rank Ron has already said is waiting for its job.
        int m_NudgedRank;

        /// <summary>The finished jobs, a bit per rank.</summary>
        public int Jobs => m_Jobs.Value;

        /// <summary>The reputation for the next rank is there, and only its job isn't.</summary>
        public bool WaitsForJob => m_Settings != null && RankJobRules.WaitsForJob(m_Reputation.Value, m_Jobs.Value, m_Settings.Ranks);

        public bool JobDone(int rank) => m_Settings != null && RankJobRules.IsDone(rank, m_Jobs.Value, m_Settings.Ranks);

        /// <summary>A rank's job in one line, with how far the crew is. Empty for a rank without one.</summary>
        public string JobLine(int rank) =>
            m_Settings != null ? RankJobRules.Line(rank, m_Jobs.Value, ReadJobProgress(), m_Settings.Ranks) : string.Empty;

        RankJobProgress ReadJobProgress()
        {
            var regime = RegimeDirector.Instance;
            var runners = RunnerDirector.Instance;
            return new RankJobProgress
            {
                Posters = RegimeDirector.CrewPosterCount,
                LoanPaid = m_LoanPaidOff.Value,
                Runners = runners != null && runners.IsSpawned ? runners.Count : 0,
                Resistance = regime != null && regime.IsSpawned ? regime.Resistance : 0,
            };
        }

        /// <summary>Host, now and then: jobs that are finished by what the crew has now.</summary>
        void ServerCheckJobs() => ServerSetJobs(RankJobRules.Collect(m_Jobs.Value, ReadJobProgress(), m_Settings.Ranks));

        /// <summary>Host: the crew just did this.</summary>
        void ServerFinishJob(RankJobKind kind) => ServerSetJobs(RankJobRules.Finish(m_Jobs.Value, kind, m_Settings.Ranks));

        void ServerSetJobs(int jobs)
        {
            var fresh = jobs & ~m_Jobs.Value;
            if (fresh == 0)
                return;
            var before = Rank;
            m_Jobs.Value = jobs;
            var after = Rank;
            for (var i = after + 1; i < m_Settings.Ranks.Count; i++)
            {
                // The rank itself says it for the others.
                if ((fresh & (1 << i)) != 0 && !string.IsNullOrEmpty(m_Settings.Ranks[i].JobDoneText))
                    CrewTextRpc("Big Ron", m_Settings.Ranks[i].JobDoneText);
            }
            ServerRankMoved(before, after);
        }

        /// <summary>Host: Ron says once that a rank is only waiting for its job.</summary>
        void ServerNudge()
        {
            var next = Rank + 1;
            if (!WaitsForJob || m_NudgedRank >= next)
                return;
            m_NudgedRank = next;
            if (!string.IsNullOrEmpty(m_Settings.Ranks[next].JobNudge))
                CrewTextRpc("Big Ron", m_Settings.Ranks[next].JobNudge);
        }

        void ServerLoadJobs(int version, int jobs)
        {
            m_Jobs.Value = RankJobRules.Migrate(version, jobs, m_Reputation.Value, m_Settings.Ranks);
            m_NudgedRank = WaitsForJob ? Rank + 1 : 0;
        }

        // ---------------------------------------------------------------- development builds

        /// <summary>Host: the reputation for the next rank, without its job.</summary>
        public void ServerDebugNextReputation()
        {
            var next = Rank + 1;
            if (IsServer && next < m_Settings.Ranks.Count)
                ServerAddReputation(System.Math.Max(0, m_Settings.Ranks[next].Threshold - m_Reputation.Value));
        }

        /// <summary>Host: the next rank's job, without its reputation.</summary>
        public void ServerDebugNextJob()
        {
            var next = Rank + 1;
            if (IsServer && RankJobRules.HasJob(next, m_Settings.Ranks))
                ServerSetJobs(m_Jobs.Value | 1 << next);
        }
    }
}
