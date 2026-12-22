using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    /// <summary>The host's answer to a player who wants to report a crew member.</summary>
    public enum FriendTipResult : byte
    {
        Posted,
        SwitchedOff,
        TooFar,
        Busy,
        UsedToday,
        InJail,
        /// <summary>Two players share a name. Tips are kept by name, so the Ministry can't tell who is meant.</summary>
        SameName,
        NotFound,
        /// <summary>No photo of them doing something illegal, or it's too old.</summary>
        NoPhoto,
    }

    /// <summary>What happens to a waiting tip about a crew member on this tick.</summary>
    public enum FriendTipStep : byte
    {
        /// <summary>They left or are in a cell, so they couldn't reach the box: the clock starts again when they're back.</summary>
        Hold,
        /// <summary>They're here and don't know yet: warn them and start the clock.</summary>
        Warn,
        Wait,
        Collect,
    }

    /// <summary>How a tip about a crew member ended.</summary>
    public enum FriendTipEnd : byte
    {
        Collected,
        Smashed,
        /// <summary>The last decree went, and the boxes with it.</summary>
        BoxesGone,
        SwitchedOff,
    }

    /// <summary>One player's snitching record, kept by name so it survives a rejoin and a save.</summary>
    [Serializable]
    public class CrewSnitchRecord
    {
        public string Player = string.Empty;
        /// <summary>The last game day they reported a friend (0: never).</summary>
        public int LastTipDay;
        /// <summary>Officers watch them more closely until this game time.</summary>
        public double WatchedUntil;
    }

    /// <summary>Pure rules for reporting a crew member at a snitch box.</summary>
    public static class FriendTipRules
    {
        public static FriendTipResult Check(bool allowed, bool atBox, bool busy, bool usedToday, bool targetFound, bool targetJailed, bool sameName,
            bool hasPhoto)
        {
            if (!allowed) return FriendTipResult.SwitchedOff;
            if (busy) return FriendTipResult.Busy;
            if (!atBox) return FriendTipResult.TooFar;
            if (!targetFound) return FriendTipResult.NotFound;
            if (usedToday) return FriendTipResult.UsedToday;
            if (targetJailed) return FriendTipResult.InJail;
            if (sameName) return FriendTipResult.SameName;
            return hasPhoto ? FriendTipResult.Posted : FriendTipResult.NoPhoto;
        }

        /// <summary>One tip per player per game day.</summary>
        public static bool UsedToday(int lastTipDay, int today) => lastTipDay > 0 && lastTipDay == today;

        public static FriendTipStep Step(bool targetFree, bool warned, double now, double collectAt)
        {
            if (!targetFree) return FriendTipStep.Hold;
            if (!warned) return FriendTipStep.Warn;
            return now >= collectAt ? FriendTipStep.Collect : FriendTipStep.Wait;
        }

        /// <summary>When the Ministry empties the box, counted from the warning.</summary>
        public static double CollectAt(double warnedAt, SnitchSettings s) => warnedAt + s.FriendCollectHours / 24.0;

        /// <summary>Real seconds the named player has.</summary>
        public static int SecondsToReach(SnitchSettings s, float realSecondsPerDay) => Mathf.RoundToInt(s.FriendCollectHours / 24f * realSecondsPerDay);

        /// <summary>Who wrote the notes about this player in this box (each name once). Only they get to read them.</summary>
        public static List<string> AuthorsAbout(IReadOnlyList<SnitchTip> tips, int box, string player)
        {
            var authors = new List<string>();
            foreach (var tip in tips)
            {
                if (tip.Box == box && tip.IsFriendTip && Same(tip.Player, player) && !authors.Exists(a => Same(a, tip.Author)))
                    authors.Add(tip.Author);
            }
            return authors;
        }

        /// <summary>How much more closely officers watch this player.</summary>
        public static float WatchMultiplier(double watchedUntil, double now, SnitchSettings s) => now < watchedUntil ? s.WatchedMultiplier : 1f;

        public static bool Same(string a, string b) => string.Equals(a?.Trim(), b?.Trim(), StringComparison.OrdinalIgnoreCase);
    }
}
