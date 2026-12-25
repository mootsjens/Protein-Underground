using System;
using System.Globalization;

namespace ProteinUnderground.Networking
{
    /// <summary>
    /// Command-line options for testing a build without clicking through the menu:
    /// <c>-name Ron</c> sets the player name, <c>-host</c> starts a new game, <c>-join ABC123</c> joins one, and
    /// <c>-profile two</c> signs in as a different anonymous player, so two copies on one PC can join each other.
    /// Development builds also take <c>-services fail</c> or <c>-services hang</c> (no internet) and <c>-patience 2</c> (seconds before a
    /// new game goes ahead offline).
    /// </summary>
    public readonly struct LaunchOptions
    {
        public readonly bool Host;
        public readonly string JoinCode;
        public readonly string Name;
        public readonly string Profile;
        public readonly TestServices Services;
        public readonly float Patience;

        public LaunchOptions(bool host, string joinCode, string name, string profile,
            TestServices services = TestServices.Normal, float patience = HostRules.PatienceSeconds)
        {
            Services = services;
            Patience = patience;
            Host = host;
            JoinCode = joinCode ?? string.Empty;
            Name = name ?? string.Empty;
            Profile = profile ?? string.Empty;
        }

        public bool Join => !Host && JoinCode.Length > 0;

        static LaunchOptions? s_Current;

        /// <summary>The options this process was started with.</summary>
        public static LaunchOptions Current => s_Current ??= Parse(Environment.GetCommandLineArgs());

        public static LaunchOptions Parse(string[] args)
        {
            var host = false;
            string join = null, name = null, profile = null;
            var services = TestServices.Normal;
            var patience = HostRules.PatienceSeconds;
            if (args != null)
            {
                for (var i = 0; i < args.Length; i++)
                {
                    var arg = (args[i] ?? string.Empty).ToLowerInvariant();
                    var next = i + 1 < args.Length && !(args[i + 1] ?? "-").StartsWith("-") ? args[i + 1] : null;
                    switch (arg)
                    {
                        case "-host":
                            host = true;
                            break;
                        case "-join" when next != null:
                            join = next.Trim().ToUpperInvariant();
                            i++;
                            break;
                        case "-name" when next != null:
                            name = next.Trim();
                            i++;
                            break;
                        case "-profile" when next != null:
                            profile = SanitizeProfile(next);
                            i++;
                            break;
                        case "-services" when next != null:
                            if (!Enum.TryParse(next.Trim(), true, out services) || !Enum.IsDefined(typeof(TestServices), services))
                                services = TestServices.Normal;
                            i++;
                            break;
                        case "-patience" when next != null:
                            if (!float.TryParse(next, NumberStyles.Float, CultureInfo.InvariantCulture, out patience) || !(patience > 0f))
                                patience = HostRules.PatienceSeconds;
                            i++;
                            break;
                    }
                }
            }
            return new LaunchOptions(host, join, name, profile, services, patience);
        }

        /// <summary>Authentication profiles allow letters, digits, '-' and '_', up to 30 characters.</summary>
        public static string SanitizeProfile(string value)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;
            var chars = new System.Text.StringBuilder();
            foreach (var c in value)
            {
                if (chars.Length >= 30)
                    break;
                if (char.IsLetterOrDigit(c) && c < 128 || c == '-' || c == '_')
                    chars.Append(c);
            }
            return chars.ToString();
        }
    }
}
