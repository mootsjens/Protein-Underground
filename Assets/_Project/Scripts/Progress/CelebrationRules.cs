using ProteinUnderground.Sales;
using UnityEngine;

namespace ProteinUnderground.Progress
{
    /// <summary>How the moment after a rank-up goes: when the camera cuts, where it stands and who does what in the crowd.</summary>
    public static class CelebrationRules
    {
        /// <summary>Your own fists first, then you from the front, then the crowd from over your shoulder.</summary>
        public const float FrontAt = .45f, CrowdAt = 2.5f, Seconds = 4.8f;
        /// <summary>A busy player still gets their moment when they're free within this time.</summary>
        public const float Patience = 60f;
        /// <summary>Stand still this long before it starts, so it never takes the controls from anybody.</summary>
        public const float StandStill = .35f;
        public const float CrowdRange = 14f;
        public const int MostWatchers = 10, MostSpeakers = 3;
        /// <summary>Any closer and the picture is all shirt.</summary>
        public const float NearestCamera = 1.4f;

        /// <summary>Aim this far above the player for the crowd shot, or the banner covers the faces behind them.</summary>
        public const float BannerRoom = .55f;

        /// <summary>True believers are appalled. With an officer about, nobody dares to clap.</summary>
        public static DealMood Reaction(bool believer, bool officerNear, float roll) =>
            believer ? DealMood.Appalled : officerNear || roll > .68f ? DealMood.Gawp : DealMood.Clap;

        /// <summary>Seconds before this watcher notices. The nearest is number 0.</summary>
        public static float NoticesAfter(int watcher) => .15f + .11f * watcher;

        /// <summary>How good a camera spot is, or below zero when it's no use.</summary>
        /// <param name="room">Metres of free space in that direction.</param>
        /// <param name="wanted">Metres the shot would like.</param>
        /// <param name="off">Degrees away from the ideal angle.</param>
        /// <param name="watchers">People in the picture.</param>
        public static float Score(float room, float wanted, float off, int watchers, float crowdWeight) =>
            room < NearestCamera ? -1f : 2f * Mathf.Clamp01(room / wanted) + crowdWeight * Mathf.Min(watchers, 5) + (180f - Mathf.Abs(off)) / 180f;
    }
}
