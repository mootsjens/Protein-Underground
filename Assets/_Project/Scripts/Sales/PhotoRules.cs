using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    /// <summary>What a player can be caught doing in a photo. Saved as a number: only add to the end.</summary>
    public enum IllegalAct : byte
    {
        None,
        /// <summary>Protein in their hand that isn't disguised.</summary>
        Carrying,
        Selling,
        /// <summary>Wrapping goods in a disguise.</summary>
        Packing,
        /// <summary>Making powder in the blender.</summary>
        Blending,
        /// <summary>Making steroids at the lab table.</summary>
        Cooking,
        /// <summary>Smashing a snitch box.</summary>
        Smashing,
        /// <summary>Pasting a crew poster over the Ministry's.</summary>
        Pasting,
        /// <summary>Outside after curfew. Only counts in a crew member's photo: the officers already deal with it.</summary>
        Curfew,
        /// <summary>Taking eggs from the ducks in the park, who work for the Ministry.</summary>
        RobbingNest,
        /// <summary>Carrying a crate out of the Ministry's Evidence Room.</summary>
        StolenEvidence,
    }

    /// <summary>What an NPC does with the photo once it's taken.</summary>
    public enum PhotoUse : byte
    {
        /// <summary>Walk it to a snitch box; with no box up it's no use to them.</summary>
        Box,
        /// <summary>Walk it to a snitch box, or send it straight to the Ministry when there isn't one.</summary>
        BoxOrSend,
        /// <summary>Show it to the nearest officer.</summary>
        Officer,
    }

    public enum AimStep : byte { Aiming, Taken, Missed }

    /// <summary>Where an NPC's finished photo went (for the message).</summary>
    public enum PhotoFate : byte
    {
        Box, Officer, Ministry,
        /// <summary>On its way to a box with a true believer, who can't be talked out of it.</summary>
        BoxForSure,
    }

    /// <summary>The host's answer to a player who took a photo of a crew member.</summary>
    public enum PhotoResult : byte
    {
        Kept,
        SwitchedOff,
        Busy,
        NotFound,
        /// <summary>Too far away, behind something, or not in front of the camera.</summary>
        OutOfSight,
        /// <summary>A fine picture of somebody doing nothing wrong.</summary>
        Innocent,
    }

    /// <summary>A finished photo: who is in it, doing what, who took it, and the picture itself (a JPEG as base64, so it fits in a
    /// save; empty when the host has no graphics).</summary>
    [Serializable]
    public struct SnitchPhoto
    {
        public string Player;
        public IllegalAct Act;
        public string By;
        public string Picture;
        /// <summary>Heat when the Ministry sees it.</summary>
        public float Heat;
    }

    /// <summary>A photo of one crew member on another's phone. Kept by name so it survives a rejoin and a save.</summary>
    [Serializable]
    public class CrewPhoto
    {
        public string Author = string.Empty;
        public string Subject = string.Empty;
        public IllegalAct Act;
        public double TakenAt;
        public string Picture = string.Empty;
    }

    /// <summary>Pure rules for photos as evidence.</summary>
    public static class PhotoRules
    {
        /// <summary>The largest picture the host accepts from a player (bytes).</summary>
        public const int MaxBytes = 48 * 1024;

        /// <summary>How likely an act is to make somebody reach for their phone, against the full chance.</summary>
        public static float Interest(IllegalAct act) => act switch
        {
            IllegalAct.None or IllegalAct.Curfew => 0f,
            IllegalAct.Carrying => 0.5f,
            _ => 1f,
        };

        /// <summary>One think while a phone is up. The act has to stay in view until the picture is taken; losing it for
        /// longer than the grace time ruins the shot.</summary>
        public static AimStep Aim(ref float aimed, ref float lost, bool inView, float seconds, SnitchSettings s)
        {
            if (!inView)
            {
                lost += seconds;
                return lost > s.PhotoGraceSeconds ? AimStep.Missed : AimStep.Aiming;
            }
            lost = 0f;
            aimed += seconds;
            return aimed >= s.PhotoSeconds ? AimStep.Taken : AimStep.Aiming;
        }

        /// <summary>Whether a player's photo is still fresh enough for the Ministry.</summary>
        public static bool Fresh(CrewPhoto photo, double now, SnitchSettings s) => photo != null && now - photo.TakenAt < s.PhotoDays;

        /// <summary>Keeps one photo per photographer and subject (the newest), and throws out old ones.</summary>
        public static void Keep(List<CrewPhoto> photos, CrewPhoto photo, double now, SnitchSettings s)
        {
            photos.RemoveAll(p => p == null || !Fresh(p, now, s)
                || FriendTipRules.Same(p.Author, photo.Author) && FriendTipRules.Same(p.Subject, photo.Subject));
            photos.Add(photo);
        }

        public static CrewPhoto Find(List<CrewPhoto> photos, string author, string subject, double now, SnitchSettings s) =>
            photos.Find(p => Fresh(p, now, s) && FriendTipRules.Same(p.Author, author) && FriendTipRules.Same(p.Subject, subject));

        /// <summary>A picture sent by a player: a JPEG of a sensible size, or nothing at all.</summary>
        public static bool Acceptable(byte[] jpeg) =>
            jpeg == null || jpeg.Length == 0 || jpeg.Length <= MaxBytes && jpeg.Length > 3 && jpeg[0] == 0xFF && jpeg[1] == 0xD8;

        public static string Pack(byte[] jpeg) => jpeg == null || jpeg.Length == 0 ? string.Empty : Convert.ToBase64String(jpeg);

        public static byte[] Unpack(string picture)
        {
            if (string.IsNullOrEmpty(picture))
                return Array.Empty<byte>();
            try
            {
                return Convert.FromBase64String(picture);
            }
            catch (FormatException)
            {
                return Array.Empty<byte>(); // a hand-edited save
            }
        }

        /// <summary>"selling protein", to go after a name.</summary>
        public static string Describe(IllegalAct act) => act switch
        {
            IllegalAct.Carrying => "holding protein",
            IllegalAct.Selling => "selling protein",
            IllegalAct.Packing => "disguising protein",
            IllegalAct.Blending => "making powder",
            IllegalAct.Cooking => "cooking steroids",
            IllegalAct.Smashing => "smashing a snitch box",
            IllegalAct.Pasting => "pasting up posters",
            IllegalAct.Curfew => "out after curfew",
            IllegalAct.RobbingNest => "stealing eggs from a state duck",
            IllegalAct.StolenEvidence => "walking off with the Ministry's evidence",
            _ => "up to something", // a tip from before there were photos
        };

        /// <summary>The camera's vertical field of view that fits a standing person at this distance.</summary>
        public static float Zoom(float distance) => Mathf.Clamp(2f * Mathf.Atan(1.35f / Mathf.Max(0.5f, distance)) * Mathf.Rad2Deg, 9f, 65f);
    }
}
