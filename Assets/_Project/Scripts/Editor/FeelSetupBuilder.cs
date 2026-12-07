using System;
using System.IO;
using ProteinUnderground.Audio;
using ProteinUnderground.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace ProteinUnderground.Editor
{
    /// <summary>
    /// Milestone 9 "Feel and feedback": runs the playtest setup, synthesises every sound to a .wav
    /// (Assets/_Project/Audio/Generated), fills the sound bank, and adds the game audio, the juice UI, gamepad
    /// focus, the playtest log and the Ministry TV jingle to the scene. If the GameMixer asset exists (it has to
    /// be made by hand in the Audio Mixer window; see docs/AUDIO_CREDITS.md), its groups are wired in too.
    /// </summary>
    public static class FeelSetupBuilder
    {
        public const string AudioFolder = "Assets/_Project/Audio";
        public const string GeneratedFolder = AudioFolder + "/Generated";
        public const string MixerPath = AudioFolder + "/GameMixer.mixer";
        const string k_DataFolder = "Assets/_Project/Data";
        const string k_BankPath = k_DataFolder + "/Audio/SoundBank.asset";
        const string k_PanelSettingsPath = "Assets/_Project/UI/GamePanelSettings.asset";
        const string k_JuiceUxmlPath = "Assets/_Project/UI/Juice.uxml";
        const string k_Root = "FeelAndFeedback";

        [MenuItem("Protein Underground/Set Up Feel and Feedback (Milestone 9)", priority = 8)]
        public static void SetupMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            Debug.Log(Setup());
        }

        public static string Setup()
        {
            var playtestReport = PlaytestBuilder.Setup();

            var clips = GenerateSounds();
            var bank = BuildBank(clips);
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);

            var scene = EditorSceneManager.GetActiveScene();
            var old = GameObject.Find(k_Root);
            if (old != null)
                Object.DestroyImmediate(old);
            var root = new GameObject(k_Root);

            var audioGo = new GameObject("GameAudio");
            audioGo.transform.SetParent(root.transform, false);
            var audio = audioGo.AddComponent<GameAudio>();
            var mixerReport = WireAudio(audio, bank, mixer);

            var logGo = new GameObject("PlaytestLogger");
            logGo.transform.SetParent(root.transform, false);
            logGo.AddComponent<PlaytestLogger>();

            var focusGo = new GameObject("GamepadFocus");
            focusGo.transform.SetParent(root.transform, false);
            focusGo.AddComponent<GamepadFocus>();

            var juiceGo = new GameObject("JuiceUI");
            juiceGo.transform.SetParent(root.transform, false);
            var document = juiceGo.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(k_PanelSettingsPath);
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(k_JuiceUxmlPath);
            document.sortingOrder = -0.2f; // over every HUD, under the main and pause menus
            juiceGo.AddComponent<JuiceController>();

            var tv = GameObject.Find("MinistryTV");
            if (tv != null && tv.GetComponent<AmbientEmitter>() == null)
                tv.AddComponent<AmbientEmitter>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"{playtestReport} Feel set up: {clips.Length} sounds generated, sound bank, game audio ({mixerReport}), " +
                   $"juice UI, gamepad focus, playtest log{(tv != null ? ", Ministry TV jingle" : ", no Ministry TV found")}.";
        }

        // ================================================================ sounds

        static AudioClip[] GenerateSounds()
        {
            EnsureFolder(AudioFolder);
            EnsureFolder(GeneratedFolder);
            var ids = (SoundId[])Enum.GetValues(typeof(SoundId));
            var projectRoot = Path.GetDirectoryName(Application.dataPath);
            foreach (var id in ids)
                File.WriteAllBytes(Path.Combine(projectRoot, ClipPath(id)), SoundSynth.ToWav(SoundSynth.Generate(id)));
            AssetDatabase.Refresh();

            var clips = new AudioClip[ids.Length];
            for (var i = 0; i < ids.Length; i++)
            {
                var path = ClipPath(ids[i]);
                if (AssetImporter.GetAtPath(path) is AudioImporter importer)
                {
                    var music = ids[i] == SoundId.MusicLoop;
                    importer.forceToMono = true;
                    importer.loadInBackground = music;
                    var settings = importer.defaultSampleSettings;
                    settings.loadType = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                    settings.compressionFormat = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
                    settings.quality = 0.6f;
                    importer.defaultSampleSettings = settings;
                    importer.SaveAndReimport();
                }
                clips[i] = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            }
            return clips;
        }

        public static string ClipPath(SoundId id) => $"{GeneratedFolder}/{id}.wav";

        /// <summary>Keeps tuned volumes: only missing entries get defaults; every clip is (re)assigned.</summary>
        static SoundBank BuildBank(AudioClip[] clips)
        {
            EnsureFolder(k_DataFolder + "/Audio");
            var bank = HeatSetupBuilder.LoadOrCreate<SoundBank>(k_BankPath, b => { });
            var ids = (SoundId[])Enum.GetValues(typeof(SoundId));
            var entries = new System.Collections.Generic.List<SoundBank.Entry>();
            for (var i = 0; i < ids.Length; i++)
            {
                var entry = bank.Find(ids[i]) ?? SoundBank.Default(ids[i]);
                entry.Clip = clips[i];
                entries.Add(entry);
            }
            bank.Entries = entries.ToArray();
            EditorUtility.SetDirty(bank);
            return bank;
        }

        static string WireAudio(GameAudio audio, SoundBank bank, AudioMixer mixer)
        {
            var so = new SerializedObject(audio);
            so.FindProperty("m_Bank").objectReferenceValue = bank;
            var report = "no GameMixer yet: volumes set on the sources";
            if (mixer != null)
            {
                var music = Group(mixer, "Music");
                var sfx = Group(mixer, "SFX");
                var ui = Group(mixer, "UI");
                var voice = Group(mixer, "Voice");
                so.FindProperty("m_Mixer").objectReferenceValue = mixer;
                so.FindProperty("m_MusicGroup").objectReferenceValue = music;
                so.FindProperty("m_SfxGroup").objectReferenceValue = sfx;
                so.FindProperty("m_UiGroup").objectReferenceValue = ui;
                so.FindProperty("m_VoiceGroup").objectReferenceValue = voice;
                var missing = (music == null ? " Music" : "") + (sfx == null ? " SFX" : "") + (ui == null ? " UI" : "") + (voice == null ? " Voice" : "");
                report = missing.Length == 0 ? "routed through GameMixer" : $"GameMixer is missing groups:{missing}";
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return report;
        }

        static AudioMixerGroup Group(AudioMixer mixer, string name)
        {
            foreach (var group in mixer.FindMatchingGroups(name))
                if (string.Equals(group.name, name, StringComparison.OrdinalIgnoreCase))
                    return group;
            return null;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;
            var parent = Path.GetDirectoryName(path)!.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
