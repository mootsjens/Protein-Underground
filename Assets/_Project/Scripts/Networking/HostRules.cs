namespace ProteinUnderground.Networking
{
    /// <summary>What to do next while a new game waits for the online services.</summary>
    public enum HostStep
    {
        Wait,
        /// <summary>There is a session: friends can join by code.</summary>
        Online,
        /// <summary>Nothing has started yet: host on this PC only.</summary>
        Offline,
        /// <summary>The world had already started for the online game: stop it, load the scene again, then host on this PC only.</summary>
        OfflineInNewScene,
    }

    /// <summary>What the online services do in a development build (<c>-services</c>), to test playing without internet.</summary>
    public enum TestServices
    {
        Normal,
        /// <summary>Signing in fails at once, like a PC without internet.</summary>
        Fail,
        /// <summary>Signing in never answers.</summary>
        Hang,
    }

    /// <summary>When a game goes ahead without the online services, and what the player reads about it. Pure, so it is tested.</summary>
    public static class HostRules
    {
        /// <summary>How long a new game waits for the online services.</summary>
        public const float PatienceSeconds = 8f;
        /// <summary>The world is already starting over Relay when time is up: it is nearly there, so it gets this much longer.</summary>
        public const float StartedExtraSeconds = 7f;

        public const string OfflineCode = "OFFLINE";
        public const string OfflineLine = "Friends can't join this game.";
        public const string JoinNeedsInternet = "Could not join: the online services don't answer. Joining a friend needs internet. You can still play alone.";

        /// <summary>After a crash the host types their own old code: that world stopped with their game.</summary>
        public const string YouHosted = "you hosted this game, so it stopped with yours. Press CONTINUE to play on from your last save.";

        /// <summary>
        /// Whether the host may let go of another player because this one is the same person, back after a crash. Never by name:
        /// two friends can share one. The host itself always stays, and offline nobody has an account.
        /// </summary>
        public static bool IsOldSelf(string account, string otherAccount, bool otherIsHost) =>
            !otherIsHost && !string.IsNullOrEmpty(account) && account == otherAccount;

        public static HostStep Next(bool answered, bool hasSession, bool worldStarted, float waited, float patience = PatienceSeconds)
        {
            if (answered && hasSession)
                return HostStep.Online;
            var limit = worldStarted ? patience + StartedExtraSeconds : patience;
            if (!answered && waited < limit)
                return HostStep.Wait;
            return worldStarted ? HostStep.OfflineInNewScene : HostStep.Offline;
        }

        public static string HudCode(bool offline, string code) => offline ? OfflineCode : $"CODE: {code}";

        public static string HudPlayers(bool offline, int players, int most) => offline ? OfflineLine : $"Players: {players}/{most}";

        public static string PauseCode(bool offline, bool host, string code) =>
            offline ? $"{OfflineCode}: {char.ToLowerInvariant(OfflineLine[0])}{OfflineLine.Substring(1)}"
            : host ? $"Your join code: {code}" : $"Join code: {code}";
    }
}
