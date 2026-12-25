namespace ProteinUnderground.UI
{
    /// <summary>What the pause menu says. Pure, so it is tested.</summary>
    public static class MenuRules
    {
        /// <summary>The Ministry's view on people who sit in menus.</summary>
        public static readonly string[] Slogans =
        {
            "A SEATED CITIZEN IS A SAFE CITIZEN.",
            "THE MINISTRY THANKS YOU FOR DOING NOTHING.",
            "EVERY MINUTE IN HERE IS A MINUTE NOT LIFTING.",
            "STAY WEAK. STAY COMPLIANT. STAY IN THIS MENU.",
            "NO GAINS WERE MADE ON THIS SCREEN. WELL DONE.",
        };

        /// <summary>
        /// What happens to the game when you leave now. The same rules as DayDirector.ServerSaveOnLeave: the host's game is saved
        /// except during a raid, and leaving in the middle of a search or a chase counts as being caught.
        /// </summary>
        public static string LeaveText(bool host, int friends, bool raid, bool wanted)
        {
            var text = !host ? "The game goes on without you. Join again with the same name to carry on where you left."
                : raid ? "There's a raid going on, so the game can't be saved now. You'll go back to the last save, before the raid."
                : "Your game is saved first. Continue picks it up right here.";
            if (wanted && !(host && raid))
                text += "\nYou're being searched or chased. Leaving now counts as getting caught.";
            if (host && friends > 0)
                text += friends == 1 ? "\nIt also ends the game for your friend." : $"\nIt also ends the game for your {friends} friends.";
            return text;
        }

        /// <summary>What you lose by leaving when the game can't be saved. <paramref name="lastSaved"/>: null when it never was.</summary>
        public static string UnsavedText(string lastSaved) =>
            "The save file can't be written. A virus scanner or cloud backup may be holding it, or the disk is full."
            + (lastSaved != null ? $"\nIf you leave now, you lose everything since {lastSaved}." : "\nIf you leave now, you lose this whole game.");
    }
}
