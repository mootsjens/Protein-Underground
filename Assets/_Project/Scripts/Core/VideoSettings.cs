using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProteinUnderground
{
    /// <summary>
    /// The player's picture settings, kept in PlayerPrefs on this PC and applied when the game starts: full screen or a
    /// window, its size, V-Sync, a frame limit and the graphics quality. Only what the player picks is kept, so a new monitor
    /// gets its own size. Does nothing in the Editor, where it would change the project's own settings.
    /// </summary>
    public static class VideoSettings
    {
        const string k_Prefix = "ProteinUnderground.Video.";
        const string k_Windowed = k_Prefix + "Windowed", k_Width = k_Prefix + "Width", k_Height = k_Prefix + "Height";
        const string k_VSync = k_Prefix + "VSync", k_FrameLimit = k_Prefix + "FrameLimit", k_Quality = k_Prefix + "Quality";

        public const int Unlimited = 0;
        public static readonly int[] FrameLimits = { 60, 120, 144, Unlimited };
        /// <summary>The smallest size the menus are made for, and the first size of a window.</summary>
        public static readonly Vector2Int Smallest = new(1280, 720);

        /// <summary>Names of the quality levels in the project settings, low to high. "PC" is the full picture.</summary>
        static readonly string[] s_Levels = { "PC Low", "PC Medium", "PC" };
        static readonly string[] s_QualityNames = { "Low", "Medium", "High" };
        public static int Qualities => s_Levels.Length;

        static bool Runs => !Application.isEditor && !Application.isBatchMode;

        public static bool VSync
        {
            get => PlayerPrefs.GetInt(k_VSync, 1) != 0;
            set => Keep(k_VSync, value ? 1 : 0);
        }

        /// <summary>Frames per second, or <see cref="Unlimited"/>. V-Sync already sets the pace, so it only counts without.</summary>
        public static int FrameLimit
        {
            get => PlayerPrefs.GetInt(k_FrameLimit, Unlimited);
            set => Keep(k_FrameLimit, value);
        }

        /// <summary>0 (low) to 2 (high).</summary>
        public static int Quality
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(k_Quality, s_Levels.Length - 1), 0, s_Levels.Length - 1);
            set => Keep(k_Quality, value);
        }

        public static string QualityName(int quality) => s_QualityNames[quality];
        public static string LevelName(int quality) => s_Levels[quality];

        static void Keep(string key, int value)
        {
            PlayerPrefs.SetInt(key, value);
            PlayerPrefs.Save();
            ApplyPicture();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void ApplyAtStart()
        {
            if (!Runs)
                return;
            ApplyPicture();
            // -screen-width and the like win for this run: that is how two copies share one screen.
            if (!SetsScreen(Environment.GetCommandLineArgs()))
                ApplyScreen(PlayerPrefs.GetInt(k_Windowed, 0) != 0,
                    new Vector2Int(PlayerPrefs.GetInt(k_Width, 0), PlayerPrefs.GetInt(k_Height, 0)));
        }

        static void ApplyPicture()
        {
            if (!Runs)
                return;
            var level = Array.IndexOf(QualitySettings.names, s_Levels[Quality]);
            if (level >= 0 && level != QualitySettings.GetQualityLevel())
                QualitySettings.SetQualityLevel(level, true);
            // After the level, which brings its own V-Sync.
            QualitySettings.vSyncCount = VSync ? 1 : 0;
            Application.targetFrameRate = FrameLimit == Unlimited ? -1 : FrameLimit;
        }

        // ---------------------------------------------------------------- the screen

        /// <summary>As it is now: Alt+Enter, a dragged window or the command line may have changed it.</summary>
        public static bool Windowed => Screen.fullScreenMode == FullScreenMode.Windowed;
        public static Vector2Int Size => new(Screen.width, Screen.height);

        /// <summary>The full size of the monitor the game is on.</summary>
        public static Vector2Int Native
        {
            get
            {
                var monitor = Screen.mainWindowDisplayInfo;
                return monitor.width > 0 ? new Vector2Int(monitor.width, monitor.height)
                    : new Vector2Int(Display.main.systemWidth, Display.main.systemHeight);
            }
        }

        public static void SetScreen(bool windowed, Vector2Int size)
        {
            // Full size is kept as "whatever the monitor has".
            var full = !windowed && size == Native;
            PlayerPrefs.SetInt(k_Windowed, windowed ? 1 : 0);
            PlayerPrefs.SetInt(k_Width, full ? 0 : size.x);
            PlayerPrefs.SetInt(k_Height, full ? 0 : size.y);
            PlayerPrefs.Save();
            if (Runs)
                ApplyScreen(windowed, size);
        }

        static void ApplyScreen(bool windowed, Vector2Int size)
        {
            size = Fit(size, Native, windowed);
            if (windowed != Windowed || size != Size)
                Screen.SetResolution(size.x, size.y, windowed ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow);
        }

        /// <summary>The kept size if this monitor can show it, otherwise the default for a window or the full screen.</summary>
        public static Vector2Int Fit(Vector2Int size, Vector2Int native, bool windowed)
        {
            var fits = size.x > 0 && size.y > 0 && size.x <= native.x && size.y <= native.y;
            return fits ? size : windowed ? Vector2Int.Min(Smallest, native) : native;
        }

        /// <summary>Sizes to choose from, small to large. A window must leave room for its own edges.</summary>
        public static List<Vector2Int> Sizes(IEnumerable<Vector2Int> monitor, Vector2Int native, bool windowed)
        {
            var sizes = new List<Vector2Int>();
            foreach (var size in monitor)
            {
                var fits = windowed ? size.x < native.x && size.y < native.y : size.x <= native.x && size.y <= native.y;
                if (fits && size.x >= Smallest.x && size.y >= Smallest.y && !sizes.Contains(size))
                    sizes.Add(size);
            }
            var standard = Fit(Vector2Int.zero, native, windowed);
            if (!sizes.Contains(standard))
                sizes.Add(standard);
            sizes.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            return sizes;
        }

        public static List<Vector2Int> Sizes(bool windowed)
        {
            var monitor = new List<Vector2Int>();
            foreach (var resolution in Screen.resolutions) // one for every refresh rate
                monitor.Add(new Vector2Int(resolution.width, resolution.height));
            return Sizes(monitor, Native, windowed);
        }

        /// <summary>The next size up or down, round at the ends. Also from a size that isn't in the list, like a dragged window.</summary>
        public static Vector2Int Step(IReadOnlyList<Vector2Int> sizes, Vector2Int now, int step)
        {
            for (var i = 0; i < sizes.Count; i++)
            {
                if (sizes[i] == now)
                    return sizes[Wrap(i + step, sizes.Count)];
                if (sizes[i].x > now.x || sizes[i].x == now.x && sizes[i].y > now.y)
                    return sizes[Wrap(step > 0 ? i : i - 1, sizes.Count)];
            }
            return sizes[step > 0 ? 0 : sizes.Count - 1];
        }

        public static int Wrap(int index, int count) => (index % count + count) % count;

        /// <summary>Whether Unity's own options on the command line already say how big the picture is.</summary>
        public static bool SetsScreen(string[] args)
        {
            foreach (var arg in args)
                if (arg.StartsWith("-screen-width", StringComparison.OrdinalIgnoreCase)
                    || arg.StartsWith("-screen-height", StringComparison.OrdinalIgnoreCase)
                    || arg.StartsWith("-screen-fullscreen", StringComparison.OrdinalIgnoreCase)
                    || arg.StartsWith("-window-mode", StringComparison.OrdinalIgnoreCase)
                    || arg.StartsWith("-popupwindow", StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }
    }
}
