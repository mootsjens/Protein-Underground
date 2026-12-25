using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProteinUnderground.Law
{
    public enum HideKind : byte { None, Bin, Yoga, Pond }

    /// <summary>Why the host said no to a hiding place. Sent as a number: only add to the end.</summary>
    public enum HideRefusal : byte { Taken, TooFar, HandsFull, TooClose, ClassOver, OnBike }

    /// <summary>What an officer makes of food that lands on the ground: didn't notice, isn't falling for it again, or goes to write it up.</summary>
    public enum LureSight : byte { Missed, Wise, Fooled }

    /// <summary>
    /// Hiding from officers (pure). A hiding place is one number: a compost bin, a free mat in the yoga class, or under water in the
    /// duck pond. It only works if the officer chasing you didn't see you go in.
    /// </summary>
    public static class HideRules
    {
        public const int Nowhere = -1, FirstMat = 40, Pond = 100;

        /// <summary>Seconds you can stay under, how fast you get your breath back, and the least you need to go under again.</summary>
        public const float Breath = 9f, BreathBack = 1.5f, BreathToDive = 2f;
        public const float DiveDepth = 0.25f;
        /// <summary>With an officer this close there's no time to climb into anything.</summary>
        public const float NoTimeRange = 2.4f;
        /// <summary>How close an officer has to be to pull you out, and to bump into someone under water.</summary>
        public const float GrabRange = 2.1f, BumpRange = 1.1f;
        /// <summary>Officers who lost you look in a bin this close to where they saw you last.</summary>
        public const float BinCheckRange = 14f, BinKnockSeconds = 1.1f;
        /// <summary>Nobody saw where you went: half the usual heat for running.</summary>
        public const float CleanGetawayHeat = 0.5f;

        public static HideKind KindOf(int place) =>
            place == Pond ? HideKind.Pond : place >= FirstMat && place < Pond ? HideKind.Yoga : place >= 0 && place < FirstMat ? HideKind.Bin : HideKind.None;

        /// <summary>Chance that an officer who lost you opens the nearest bin: hotter players are looked for harder.</summary>
        public static float BinCheckChance(float heat) => Mathf.Lerp(0.3f, 0.7f, heat / 100f);

        public static float StepBreath(float breath, bool under, float seconds) =>
            Mathf.Clamp(breath + (under ? -seconds : seconds * BreathBack), 0f, Breath);

        // ---------------------------------------------------------------- the yoga class

        public const float PoseSeconds = 7f, PoseWindow = 2f, PoseGrace = 0.5f, SettleIn = 2f;
        public const float WobbleSeenRange = 14f;

        static readonly string[] s_Poses = { "Obedient Beanstalk", "Compliant Tree", "Patrolling Officer", "Wilting Lettuce" };
        public static int PoseCount => s_Poses.Length;
        public static string PoseName(long beat) => s_Poses[PoseOf(beat)];

        public static long Beat(double serverTime) => (long)Math.Floor(serverTime / PoseSeconds);
        public static int PoseOf(long beat) => (int)((beat % PoseCount + PoseCount) % PoseCount);
        /// <summary>Seconds since the class changed pose.</summary>
        public static float SincePose(double serverTime) => (float)(serverTime - Beat(serverTime) * (double)PoseSeconds);
        public static bool InTime(float sincePose) => sincePose <= PoseWindow + PoseGrace;
        /// <summary>The last pose you don't have to do yourself when you join: the one going on, or the next if it is about to start.</summary>
        public static long BeatOnJoining(double serverTime) => Beat(serverTime + SettleIn);

        // ---------------------------------------------------------------- food as a distraction

        public const float ThrowSpeed = 11f, ThrowCooldown = 0.8f, ThrowHeat = 2f;
        /// <summary>Officers who can see it land this close can't leave evidence lying around.</summary>
        public const float LureRange = 14f, LurePickUp = 1.5f, LureSeconds = 9f, WriteUpSeconds = 3.5f;
        /// <summary>After writing up one item, an officer isn't fooled again for this long.</summary>
        public const float WiseSeconds = 20f, LureLiesSeconds = 25f;

        /// <summary>Tell the thrower why nothing happened: somebody saw through it, and nobody else went for it.</summary>
        public static bool SawThrough(IEnumerable<LureSight> officers)
        {
            var wise = false;
            foreach (var sight in officers)
            {
                if (sight == LureSight.Fooled)
                    return false;
                wise |= sight == LureSight.Wise;
            }
            return wise;
        }

        // ---------------------------------------------------------------- working together

        public const float BackupAfter = 10f, BackupEvery = 20f, BackupHeat = 35f, BackupRange = 60f;

        /// <summary>Where an officer who isn't the closest one runs to: ahead of the player, further the longer the way.</summary>
        public static Vector3 CutOff(Vector3 player, Vector3 velocity, float distance, float speed)
        {
            velocity.y = 0f;
            return distance < 5f ? player : player + velocity * Mathf.Clamp(distance / Mathf.Max(1f, speed) * 0.7f, 0f, 1.8f);
        }
    }
}
