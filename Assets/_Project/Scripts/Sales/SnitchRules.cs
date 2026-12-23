using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    /// <summary>Snitch boxes and block wardens. Defaults live here, so settings assets made before them still work.</summary>
    [Serializable]
    public class SnitchSettings
    {
        [Header("Snitch boxes")]
        [Tooltip("Yellow Ministry boxes beside shop doors, put up while any decree is in force.")]
        [Min(0)] public int Boxes = 6;
        [Tooltip("Boxes are at least this far apart (metres).")]
        [Min(0f)] public float BoxSpacing = 22f;
        [Tooltip("Real seconds before the same person has another think about reporting what they see.")]
        [Min(1f)] public float CheckSeconds = 6f;
        [Tooltip("A citizen who dislikes the crew notices a player doing something illegal this close (metres).")]
        [Min(1f)] public float NoticeRange = 14f;
        [Tooltip("Chance per check that a citizen who dislikes the crew, and sees a player doing something illegal, takes out their phone, times their regime loyalty (doubled when upset; halved when the player only holds protein).")]
        [Range(0f, 1f)] public float TipChance = 0.5f;
        [Tooltip("Game days a citizen waits before posting another tip.")]
        [Min(0f)] public float TipCooldownDays = 1f;
        [Tooltip("Game hours after a tip is posted before the Ministry empties the box and acts on it. Smash the box first and the tip is lost.")]
        [Min(0f)] public float CollectHours = 2f;
        [Tooltip("Heat for each tip the Ministry acts on.")]
        [Min(0f)] public float TipHeat = 12f;
        [Tooltip("Game days a smashed box stays down.")]
        [Min(0f)] public float SmashedDays = 1f;
        [Tooltip("Heat for smashing a box where an officer can see it.")]
        [Min(0f)] public float SmashSeenHeat = 18f;
        [Tooltip("Reach for smashing a box or stopping a citizen (metres).")]
        [Min(1f)] public float Reach = 3.5f;

        [Header("Photos: no picture, no tip")]
        [Tooltip("Real seconds an NPC holds their phone up before the picture is taken. The player's time to get out of sight or put the goods away.")]
        [Min(0.5f)] public float PhotoSeconds = 2.6f;
        [Tooltip("Real seconds the player can be out of view before the NPC gives up on the picture.")]
        [Min(0f)] public float PhotoGraceSeconds = 0.7f;
        [Tooltip("The farthest a phone can make out what somebody is doing (metres).")]
        [Min(1f)] public float PhotoRange = 24f;
        [Tooltip("Game hours before somebody whose picture failed tries again.")]
        [Min(0f)] public float MissedPhotoHours = 0.5f;
        [Tooltip("Game hours before a block warden takes another picture.")]
        [Min(0f)] public float WardenPhotoHours = 2f;
        [Tooltip("Real seconds after a sale, a smashed box or a poster during which a photo still catches the player at it. Keep it above the photo time.")]
        [Min(0f)] public float RedHandedSeconds = 4.5f;
        [Tooltip("Game days a player's photo of a crew member is good for.")]
        [Min(0f)] public float PhotoDays = 1f;

        [Header("Customers who see something")]
        [Tooltip("A customer who is wary of or upset with the crew and sees a player do something illegal this close (metres) may photograph it.")]
        [Min(1f)] public float WitnessRange = 16f;
        [Tooltip("Chance they do, per check (halved when the player only holds protein).")]
        [Range(0f, 1f)] public float WitnessTipChance = 0.8f;

        [Header("True believers (CitizenProfile.AlwaysSnitches)")]
        [Tooltip("They notice anything illegal this close (metres).")]
        [Min(1f)] public float BelieverRange = 16f;
        [Tooltip("Game hours after a finished photo before they can take the next one, so one mistake isn't reported ten times over.")]
        [Min(0f)] public float BelieverPhotoHours = 0.5f;

        [Header("Block wardens")]
        [Tooltip("The most loyal citizens, one per street, become block wardens.")]
        [Min(0)] public int Wardens = 3;
        [Tooltip("Only citizens at least this loyal to the regime become wardens.")]
        [Range(0f, 1f)] public float WardenMinLoyalty = 0.5f;
        [Tooltip("Wardens live at least this far apart (metres).")]
        [Min(0f)] public float WardenSpacing = 30f;
        [Tooltip("While at home with the light on, a warden sees anything illegal this close to their door (metres) that they have a clear view of.")]
        [Min(1f)] public float WardenRange = 22f;
        [Tooltip("The warden's light is on from this hour...")]
        [Range(0f, 24f)] public float LightOnHour = 6f;
        [Tooltip("...until this hour (wardens go to bed late).")]
        [Range(0f, 24f)] public float LightOffHour = 23.5f;
        [Tooltip("Envelope under the warden's door: they look away for a while.")]
        [Min(0)] public int BribeCost = 150;
        [Min(0f)] public float BribeDays = 2f;

        [Header("Reporting a crew member (co-op)")]
        [Tooltip("Heat the named player gets when the Ministry reads the tip. Keep it above the relief, so snitching never lowers the crew's total heat.")]
        [Min(0f)] public float FriendHeat = 35f;
        [Tooltip("Heat the snitch loses when the Ministry reads the tip.")]
        [Min(0f)] public float FriendRelief = 20f;
        [Tooltip("Game hours the named player has to smash the box after their warning (1.2 is about a real minute).")]
        [Min(0f)] public float FriendCollectHours = 1.2f;
        [Tooltip("Game days officers watch the named player more closely.")]
        [Min(0f)] public float WatchedDays = 1f;
        [Tooltip("While watched: how much faster officers get suspicious, and how much likelier a checkpoint search is.")]
        [Min(1f)] public float WatchedMultiplier = 1.5f;
    }

    /// <summary>A tip waiting in a snitch box (or phoned in by a warden when no box is up) for the Ministry to collect.</summary>
    [Serializable]
    public struct SnitchTip
    {
        /// <summary>Which box it was posted in; -1 when phoned straight in (can't be stopped by smashing).</summary>
        public int Box;
        /// <summary>The player it's about (display name, so it survives a rejoin).</summary>
        public string Player;
        public double CollectAt;
        public float Heat;
        /// <summary>Whether a block warden posted it (for the message).</summary>
        public bool Warden;
        /// <summary>Whether one of the crew's own customers posted it (for the message).</summary>
        public bool Customer;
        /// <summary>The crew member who posted it (display name); empty for a tip from the townspeople.</summary>
        public string Author;
        /// <summary>What the photo in it shows. None for a tip from before there were photos.</summary>
        public IllegalAct Act;
        /// <summary>The townsperson who took it (display name).</summary>
        public string By;
        /// <summary>The photo itself (<see cref="SnitchPhoto.Picture"/>).</summary>
        public string Picture;
        /// <summary>A crew member's tip: the named player has had their warning. Not saved, so they get a fresh one after a load.</summary>
        [NonSerialized] public bool Warned;

        public bool IsFriendTip => !string.IsNullOrEmpty(Author);
    }

    public readonly struct BoxSite
    {
        public readonly Vector3 Position;
        public readonly Vector3 Forward;

        public BoxSite(Vector3 position, Vector3 forward)
        {
            Position = position;
            Forward = forward;
        }
    }

    /// <summary>Pure rules for snitch boxes and block wardens.</summary>
    public static class SnitchRules
    {
        /// <summary>Boxes go beside shop and workshop doors (not homes), spread out. The doors come sorted, so every peer
        /// picks the same sites.</summary>
        public static List<BoxSite> ChooseBoxSites(IReadOnlyList<World.Doorway> doors, int count, float spacing)
        {
            var sites = new List<BoxSite>();
            if (doors == null)
                return sites;
            // Start from the middle of town and work outwards, so a small count still covers the centre.
            var order = new List<int>();
            for (var i = 0; i < doors.Count; i++)
            {
                if (!doors[i].Home)
                    order.Add(i);
            }
            order.Sort((a, b) => Flat(doors[a].Position).sqrMagnitude.CompareTo(Flat(doors[b].Position).sqrMagnitude));
            foreach (var i in order)
            {
                if (sites.Count >= count)
                    break;
                var door = doors[i];
                var side = Vector3.Cross(Vector3.up, door.Outward).normalized;
                var spot = door.Position + door.Outward * 1.1f + side * 1.5f;
                var free = true;
                foreach (var site in sites)
                {
                    if (Flat(site.Position - spot).sqrMagnitude < spacing * spacing)
                    {
                        free = false;
                        break;
                    }
                }
                if (free)
                    sites.Add(new BoxSite(spot, door.Outward));
            }
            return sites;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        /// <summary>A box is up while a decree is in force and it isn't smashed.</summary>
        public static bool BoxUp(bool decreesActive, double downUntil, double now) => decreesActive && now >= downUntil;

        /// <summary>Whether a citizen sets off to post a tip about the crew.</summary>
        public static bool WantsToTip(bool upset, float score, float loyalty, bool sawPlayer, double now, double nextTipAt, float roll, SnitchSettings s)
        {
            if (!sawPlayer || now < nextTipAt || s == null)
                return false;
            if (!upset && score > -4f) // only the wary and the upset
                return false;
            var chance = s.TipChance * Mathf.Clamp01(loyalty) * (upset ? 2f : 1f);
            return roll < chance;
        }

        static readonly string[] s_Filming =
        {
            "THAT HAD A MOTHER!", "I'M FILMING! I'M SHAKING!", "THIS IS NOT PLANT-BASED!",
            "MY CRYSTALS KNEW IT!", "EXPLAIN THIS TO A CHICKPEA!", "I CAN SMELL THE WHEY!",
        };
        static readonly string[] s_Posting =
        {
            "The box shall hear of this!", "Reporting is self-care!", "For the lentils!",
            "The Ministry will be so proud!", "Snitching is composting for society!", "Namaste. You're finished.",
        };

        /// <summary>What a true believer shouts while taking the photo, and on the way to the box.</summary>
        public static string Outrage(int citizen, bool filming)
        {
            var lines = filming ? s_Filming : s_Posting;
            return lines[(citizen % lines.Length + lines.Length) % lines.Length];
        }

        /// <summary>Whether a customer who saw a deal goes to post a tip: only if they dislike the crew, it wasn't their own deal,
        /// nothing more important is on (a meeting, a runner job, a rage) and they haven't posted one lately.</summary>
        public static bool WitnessTips(bool upset, float score, bool sawDeal, bool theirDeal, bool free, double now, double nextTipAt, float roll, SnitchSettings s)
        {
            if (!sawDeal || theirDeal || !free || now < nextTipAt || s == null)
                return false;
            if (!upset && score > -4f) // only the wary and the upset
                return false;
            return roll < s.WitnessTipChance;
        }

        /// <summary>The nearest box that's up, or -1.</summary>
        public static int NearestBox(IReadOnlyList<BoxSite> sites, IReadOnlyList<bool> up, Vector3 from)
        {
            var best = -1;
            var bestDistance = float.PositiveInfinity;
            for (var i = 0; i < sites.Count; i++)
            {
                if (!up[i])
                    continue;
                var d = Flat(sites[i].Position - from).sqrMagnitude;
                if (d < bestDistance)
                {
                    best = i;
                    bestDistance = d;
                }
            }
            return best;
        }

        /// <summary>The most loyal citizens with a home, living at least <paramref name="spacing"/> apart (one per street).</summary>
        public static List<int> ChooseWardens(IReadOnlyList<float> loyalty, IReadOnlyList<Vector3?> homes, int count, float minLoyalty, float spacing)
        {
            var order = new List<int>();
            for (var i = 0; i < loyalty.Count && i < homes.Count; i++)
            {
                if (homes[i].HasValue && loyalty[i] >= minLoyalty)
                    order.Add(i);
            }
            order.Sort((a, b) => loyalty[b] != loyalty[a] ? loyalty[b].CompareTo(loyalty[a]) : a.CompareTo(b));
            var chosen = new List<int>();
            foreach (var i in order)
            {
                if (chosen.Count >= count)
                    break;
                var free = true;
                foreach (var c in chosen)
                {
                    if (Flat(homes[c].Value - homes[i].Value).sqrMagnitude < spacing * spacing)
                    {
                        free = false;
                        break;
                    }
                }
                if (free)
                    chosen.Add(i);
            }
            return chosen;
        }

        /// <summary>The warden's light is on: they're home and awake.</summary>
        public static bool LightOn(bool atHome, float hour, SnitchSettings s) =>
            atHome && s != null && (s.LightOnHour <= s.LightOffHour
                ? hour >= s.LightOnHour && hour < s.LightOffHour
                : hour >= s.LightOnHour || hour < s.LightOffHour);

        /// <summary>A warden who likes the crew, or has been paid, looks away.</summary>
        public static bool LooksAway(bool friendly, double bribedUntil, double now) => friendly || now < bribedUntil;

        /// <summary>When a tip will be collected.</summary>
        public static double CollectAt(double postedAt, SnitchSettings s) => postedAt + (s != null ? s.CollectHours : 2f) / 24.0;

        /// <summary>Smashing a box loses every tip in it that the Ministry hasn't collected yet.</summary>
        public static int DropTipsIn(List<SnitchTip> tips, int box)
        {
            if (tips == null || box < 0)
                return 0;
            return tips.RemoveAll(t => t.Box == box);
        }
    }
}
