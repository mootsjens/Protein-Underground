using UnityEngine;

namespace ProteinUnderground
{
    /// <summary>
    /// The version shown on the main menu: the player version (Project Settings) plus the short commit hash the
    /// playtest build script writes to Resources/build_info.txt. In the Editor there is no hash, so it shows "dev".
    /// </summary>
    public static class BuildInfo
    {
        public const string ResourceName = "build_info";

        static string s_Label;

        // Enter Play Mode without a domain reload keeps statics: work the label out again each time.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCache() => s_Label = null;

        public static string Commit
        {
            get
            {
                var asset = Resources.Load<TextAsset>(ResourceName);
                return asset != null ? asset.text.Trim() : string.Empty;
            }
        }

        public static string Label
        {
            get
            {
                if (s_Label != null)
                    return s_Label;
                var commit = Application.isEditor ? "dev" : Commit;
                s_Label = string.IsNullOrEmpty(commit) ? $"v{Application.version}" : $"v{Application.version} ({commit})";
                return s_Label;
            }
        }
    }
}
