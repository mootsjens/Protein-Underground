using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using ProteinUnderground.UI;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace ProteinUnderground.Editor
{
    /// <summary>
    /// Milestone 8: the playtest build. "Set Up Playtest" runs the milestone 7 setup, adds Big Ron's first-morning
    /// tips and sets the version. "Build Playtest (Windows)" builds with the Windows Playtest build profile to
    /// Builds/Windows/ and zips it as Builds/ProteinUnderground-[version]-win64.zip. Builds/ is gitignored.
    /// </summary>
    public static class PlaytestBuilder
    {
        public const string Version = "0.1.30-greybox";
        const string k_ProfilePath = "Assets/Settings/Build Profiles/Windows Playtest.asset";
        const string k_WindowsPlatformGuid = "4e3c793746204150860bf175a9a41a05";
        const string k_BuildInfoFolder = "Assets/_Project/Resources";
        const string k_BuildInfoPath = k_BuildInfoFolder + "/" + BuildInfo.ResourceName + ".txt";
        const string k_ExeName = "ProteinUnderground.exe";

        static string ProjectRoot => Path.GetDirectoryName(Application.dataPath);
        public static string BuildFolder => Path.Combine(ProjectRoot, "Builds", "Windows");
        public static string ZipPath => Path.Combine(ProjectRoot, "Builds", $"ProteinUnderground-{Version}-win64.zip");

        [MenuItem("Protein Underground/Set Up Playtest (Milestone 8)", priority = 7)]
        public static void SetupMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            Debug.Log(Setup());
        }

        public static string Setup()
        {
            var regimeReport = RegimeSetupBuilder.Setup();

            PlayerSettings.bundleVersion = Version;
            PlayerSettings.productName = "Protein Underground";
            // A window that fills the screen, not exclusive full screen: easy to alt-tab. Players pick theirs in the pause
            // menu (VideoSettings); the size below is for windowed copies side by side.
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.usePlayerLog = true;

            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != GreyboxBuilder.ScenePath)
                scene = EditorSceneManager.OpenScene(GreyboxBuilder.ScenePath, OpenSceneMode.Single);
            var old = GameObject.Find("Onboarding");
            if (old != null)
                UnityEngine.Object.DestroyImmediate(old);
            new GameObject("Onboarding").AddComponent<BigRonHints>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"{regimeReport} Playtest set up: version {Version}, Big Ron's first-morning tips.";
        }

        [MenuItem("Protein Underground/Build Playtest (Windows)", priority = 30)]
        public static void BuildMenu() => Debug.Log(Build());

        /// <summary>Builds and zips the Windows playtest. Returns a one-line report.</summary>
        public static string Build()
        {
            var profile = LoadOrCreateProfile();
            if (profile == null)
                return "Build failed: no Windows build profile.";
            WriteBuildInfo();

            if (Directory.Exists(BuildFolder))
                Directory.Delete(BuildFolder, true);
            Directory.CreateDirectory(BuildFolder);
            var options = new BuildPlayerWithProfileOptions
            {
                buildProfile = profile,
                locationPathName = Path.Combine(BuildFolder, k_ExeName),
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            if (summary.result != BuildResult.Succeeded)
                return $"Build failed: {summary.result}, {summary.totalErrors} errors.";

            // Unity's own debug-symbol folder is not needed by playtesters.
            foreach (var dir in Directory.GetDirectories(BuildFolder, "*DontShip*"))
                Directory.Delete(dir, true);
            if (File.Exists(ZipPath))
                File.Delete(ZipPath);
            ZipFile.CreateFromDirectory(BuildFolder, ZipPath, System.IO.Compression.CompressionLevel.Optimal, false);
            var zipMb = new FileInfo(ZipPath).Length / (1024.0 * 1024.0);
            return $"Build succeeded in {summary.totalTime.TotalSeconds:0}s ({summary.totalSize / (1024.0 * 1024.0):0.0} MB). " +
                   $"Zip: {ZipPath} ({zipMb:0.0} MB). Version {BuildInfo.Label.Replace("dev", ReadBuildInfo())}.";
        }

        static BuildProfile LoadOrCreateProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<BuildProfile>(k_ProfilePath);
            if (profile != null)
                return profile;
            BuildProfile.CreateBuildProfile(new GUID(k_WindowsPlatformGuid), "Windows Playtest", null);
            AssetDatabase.Refresh();
            return AssetDatabase.LoadAssetAtPath<BuildProfile>(k_ProfilePath);
        }

        /// <summary>The short commit hash for the menu's version label (gitignored; "+changes" when the tree is dirty).</summary>
        static void WriteBuildInfo()
        {
            var hash = Git("rev-parse --short HEAD");
            if (!string.IsNullOrEmpty(hash) && !string.IsNullOrEmpty(Git("status --porcelain --untracked-files=no")))
                hash += "+changes";
            if (!AssetDatabase.IsValidFolder(k_BuildInfoFolder))
                AssetDatabase.CreateFolder("Assets/_Project", "Resources");
            File.WriteAllText(Path.Combine(ProjectRoot, k_BuildInfoPath), hash ?? string.Empty);
            AssetDatabase.ImportAsset(k_BuildInfoPath, ImportAssetOptions.ForceUpdate);
        }

        static string ReadBuildInfo()
        {
            var path = Path.Combine(ProjectRoot, k_BuildInfoPath);
            return File.Exists(path) ? File.ReadAllText(path).Trim() : string.Empty;
        }

        static string Git(string arguments)
        {
            try
            {
                var start = new ProcessStartInfo("git", arguments)
                {
                    WorkingDirectory = ProjectRoot,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                };
                using var process = Process.Start(start);
                var output = process.StandardOutput.ReadToEnd().Trim();
                process.WaitForExit(5000);
                return process.ExitCode == 0 ? output : null;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Could not read the commit hash: {e.Message}");
                return null;
            }
        }
    }
}
