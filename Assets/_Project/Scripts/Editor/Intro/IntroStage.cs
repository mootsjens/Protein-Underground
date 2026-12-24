using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ProteinUnderground.World;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ProteinUnderground.Editor.Intro
{
    /// <summary>
    /// The Burrows, opened in memory only and cleared of players, crowds, name tags and UI. The film never saves the scene.
    /// Also the camera and the light: the game's own day and night cycle, asked for one hour at a time.
    /// </summary>
    sealed class IntroStage : IDisposable
    {
        internal const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        static readonly string[] k_OffSet =
        {
            "NetworkManager", "BigRon", "Properties", "SessionService", "Raids", "Main Camera", "FeelAndFeedback", "GameplayUI", "TruckerDmitri",
            "PowderLab", "GrannyEdda", "GameState", "BlenderSetup", "ShopUI", "RaidDirector", "Furniture", "Map", "GameMenu", "Progress",
            "Runners", "RaidUI", "Sales", "Days", "Floorboard_B_Garage",
        };

        public readonly Transform Root;
        public readonly Camera Camera;
        public readonly Light Sun;
        readonly DayNightLighting m_Clock;
        readonly MethodInfo m_Apply;
        readonly Material m_Sky;
        readonly Dictionary<string, GameObject> m_Found = new();

        public IntroStage()
        {
            EditorSceneManager.OpenScene(GreyboxBuilder.ScenePath, OpenSceneMode.Single);
            var roots = EditorSceneManager.GetActiveScene().GetRootGameObjects();
            foreach (var go in roots)
                if (k_OffSet.Contains(go.name)) go.SetActive(false);
            foreach (var name in new[] { "Regime/DecreeOfficers", "Regime/RegimeUI", "Regime/RegimeDirector", "Regime/MuscleConfig", "Regime/GymBench",
                         "Greybox/GreenLeafCoop/CashierFern" })
                if (Find(name) is { } off) off.SetActive(false);
            foreach (var wanda in UnityEngine.Object.FindObjectsByType<ModularNpc>()) wanda.gameObject.SetActive(false);
            // Generated scenery is normally built one editor tick after the scene opens.
            foreach (var model in UnityEngine.Object.FindObjectsByType<GeneratedModel>())
                Build(model);
            foreach (var pin in UnityEngine.Object.FindObjectsByType<UI.MapPin>()) pin.enabled = false;

            // Anything a run that failed left behind would stand in the picture.
            foreach (var old in Resources.FindObjectsOfTypeAll<Transform>())
                if (old && !old.parent && old.name == "Intro film") UnityEngine.Object.DestroyImmediate(old.gameObject);
            Root = new GameObject("Intro film") { hideFlags = HideFlags.DontSave }.transform;
            var rig = new GameObject("Film camera") { hideFlags = HideFlags.DontSave };
            rig.transform.SetParent(Root, false);
            Camera = rig.AddComponent<Camera>();
            Camera.enabled = false;
            Camera.nearClipPlane = .05f;
            Camera.farClipPlane = 600;
            Camera.allowHDR = true;
            var data = Camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.renderShadows = true;

            m_Clock = UnityEngine.Object.FindAnyObjectByType<DayNightLighting>();
            var type = typeof(DayNightLighting);
            m_Apply = type.GetMethod("Apply", Any);
            m_Sky = new Material(Resources.Load<Shader>("BurrowsSky")) { hideFlags = HideFlags.DontSave };
            type.GetField("m_Sky", Any).SetValue(m_Clock, m_Sky);
            RenderSettings.skybox = m_Sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fog = true;
            Sun = (Light)type.GetField("m_Sun", Any).GetValue(m_Clock);
            if (!Sun) Sun = RenderSettings.sun;
            Sky(10.5f, 0);
        }

        public static void Build(GeneratedModel model) => typeof(GeneratedModel).GetMethod("Build", Any).Invoke(model, null);

        public GameObject Find(string path)
        {
            if (m_Found.TryGetValue(path, out var go) && go) return go;
            var parts = path.Split(new[] { '/' }, 2);
            foreach (var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (root.name != parts[0]) continue;
                go = parts.Length == 1 ? root : root.transform.Find(parts[1])?.gameObject;
                if (go) return m_Found[path] = go;
            }
            return null;
        }

        /// <summary>The game's light at an hour of the day, under this much cloud (0 to 1).</summary>
        public void Sky(float hour, float cloud)
        {
            var weather = Activator.CreateInstance(typeof(Weather), Any, null, new object[] { cloud, .05f * cloud, 0f, .2f, 0f, 0f }, null);
            typeof(DayNightLighting).GetProperty("Conditions", Any).SetValue(m_Clock, weather);
            m_Apply.Invoke(m_Clock, new object[] { hour });
        }

        public void Aim(Vector3 from, Vector3 at, float fov, float roll = 0)
        {
            Camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from) * Quaternion.Euler(0, 0, roll));
            Camera.fieldOfView = fov;
        }

        public void Dispose()
        {
            if (m_Clock) typeof(DayNightLighting).GetField("m_Sky", Any).SetValue(m_Clock, null);
            if (Root) UnityEngine.Object.DestroyImmediate(Root.gameObject);
            if (m_Sky) UnityEngine.Object.DestroyImmediate(m_Sky);
            // Drop every change: an empty scene replaces the town without saving it.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }
    }
}
