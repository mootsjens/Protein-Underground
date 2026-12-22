using System;
using System.Globalization;

namespace ProteinUnderground
{
    /// <summary>
    /// The text of the playtest log (plain C#, tested): one line per moment worth telling the designers about,
    /// "real time | game time | what happened". <see cref="PlaytestLogger"/> writes the lines to
    /// playtest_log.txt next to the save, on every player's PC.
    /// </summary>
    public static class PlaytestLog
    {
        public const string FileName = "playtest_log.txt";
        public const string OldFileName = "playtest_log_previous.txt";
        /// <summary>Above this size the log starts over (the old one is kept once as playtest_log_previous.txt).</summary>
        public const long MaxBytes = 1024 * 1024;

        public static string Line(DateTime realTime, string gameTime, string text)
        {
            var clock = realTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            var game = string.IsNullOrEmpty(gameTime) ? "menu" : gameTime;
            return $"{clock} | {game,-13} | {Clean(text)}";
        }

        public static string SessionStart(string version, bool host, string joinCode, int players, string name) =>
            $"=== Session start: {version}, {(host ? "hosting" : "joined")} game {joinCode} as {name}, {players} player(s) ===";

        public static string SessionEnd(string reason) =>
            string.IsNullOrEmpty(reason) ? "=== Session end ===" : $"=== Session end: {reason} ===";

        public static string DaySummary(int day, int earned, int spent, int cashAtEnd, int deals, int missed,
            int spoiled, int arrests, float heatStart, float heatEnd, int newCustomers, bool bySleep) =>
            $"DAY {day} SUMMARY: profit {Money(earned - spent)} (earned ${earned}, spent ${spent}), cash ${cashAtEnd}, " +
            $"deals {deals}, missed {missed}, spoiled {spoiled}, arrests {arrests}, new customers {newCustomers}, " +
            $"district heat {heatStart:0} -> {heatEnd:0}, ended {(bySleep ? "by sleeping" : "at 02:00")}";

        public static string Search(string who, string verdict, int units, int fine) =>
            units > 0 || fine > 0
                ? $"Search: {who} {verdict}, {units} unit(s) taken, fine ${fine}"
                : $"Search: {who} {verdict}";

        public static string Cash(int previous, int current) =>
            $"Cash {Money(current - previous)} -> ${current}";

        public static string Clean(int previous, int current) =>
            $"NutriPay {Money(current - previous)} -> ${current}";

        static string Money(int amount) => amount < 0 ? $"-${-amount}" : $"+${amount}";

        /// <summary>One line per entry: no line breaks or separators from names and game text.</summary>
        public static string Clean(string text) =>
            string.IsNullOrEmpty(text) ? string.Empty : text.Replace('\r', ' ').Replace('\n', ' ').Trim();
    }
}
