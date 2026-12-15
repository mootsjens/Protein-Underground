using UnityEngine;

namespace ProteinUnderground.Progress
{
    /// <summary>
    /// Day one's story mission, The Kevin Job (0.1.31): Big Ron sends you to get a dozen eggs to Kevin, and each step of the job
    /// teaches one part of the business. Whether a player wants it is their choice in the character creator ("I know the drill"),
    /// remembered on their PC. The host's choice decides the host-side parts: Kevin texts first, and searches go easy on you.
    /// </summary>
    public static class StoryMission
    {
        const string k_SkipKey = "Guide.SkipStory";

        /// <summary>The player chose "I know the drill": no story, Ron's usual welcome and tips instead.</summary>
        public static bool Skipped
        {
            get => PlayerPrefs.GetInt(k_SkipKey, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(k_SkipKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        /// <summary>The story is running in this game, as far as this player's choice goes.</summary>
        public static bool Active
        {
            get
            {
                var progress = ProgressDirector.Instance;
                return progress != null && progress.IsSpawned && GuideRules.StoryActive(progress.Plan, Skipped);
            }
        }
    }
}
