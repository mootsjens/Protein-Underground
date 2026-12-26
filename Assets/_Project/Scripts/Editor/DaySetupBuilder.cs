using ProteinUnderground.Days;
using ProteinUnderground.Player;
using ProteinUnderground.UI;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProteinUnderground.Editor
{
    /// <summary>
    /// Milestone 6 setup: day settings (created once, then left to the designer), the DayDirector, a bed in
    /// the garage and the day HUD with the end-of-day summary. Runs the milestone 5 setup first. Safe to run again.
    /// </summary>
    public static class DaySetupBuilder
    {
        const string k_DataFolder = "Assets/_Project/Data";
        const string k_ArtFolder = "Assets/_Project/Art/Greybox";
        const string k_PanelSettingsPath = "Assets/_Project/UI/GamePanelSettings.asset";
        const string k_DayUxmlPath = "Assets/_Project/UI/Day.uxml";
        const string k_WorldTextMaterialPath = "Assets/_Project/Art/Greybox/GB_WorldText.mat";
        const string k_DaysRoot = "Days";

        [MenuItem("Protein Underground/Set Up Days (Milestone 6)", priority = 5)]
        public static void SetupMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            Debug.Log(Setup());
        }

        public static string Setup()
        {
            var lawReport = HeatSetupBuilder.Setup();

            var settingsPath = $"{k_DataFolder}/DaySettings.asset";
            var settings = AssetDatabase.LoadAssetAtPath<DaySettings>(settingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<DaySettings>();
                AssetDatabase.CreateAsset(settings, settingsPath);
                AssetDatabase.SaveAssets();
            }

            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != GreyboxBuilder.ScenePath)
                scene = EditorSceneManager.OpenScene(GreyboxBuilder.ScenePath, OpenSceneMode.Single);

            var old = GameObject.Find(k_DaysRoot);
            if (old != null)
                Object.DestroyImmediate(old);
            var root = new GameObject(k_DaysRoot).transform;

            var directorGo = new GameObject("DayDirector");
            directorGo.transform.SetParent(root, false);
            directorGo.AddComponent<NetworkObject>();
            var director = directorGo.AddComponent<DayDirector>();
            var so = new SerializedObject(director);
            so.FindProperty("m_Settings").objectReferenceValue = settings;
            so.ApplyModifiedPropertiesWithoutUndo();

            BuildBed(root);
            SetupDayUI(root);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"{lawReport} Days set up: day director, garage bed, day HUD.";
        }

        static void BuildBed(Transform root)
        {
            var frame = LoadOrCreateMaterial("GB_BedFrame", new Color(0.45f, 0.30f, 0.20f));
            var sheet = LoadOrCreateMaterial("GB_BedSheet", new Color(0.55f, 0.75f, 0.45f));
            var pillow = LoadOrCreateMaterial("GB_BedPillow", new Color(0.95f, 0.95f, 0.9f));

            // Against the garage's north wall, out of the way of the spawn points and the door.
            var go = new GameObject("Bed");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(11.8f, 0f, 5.9f);
            var solid = go.AddComponent<BoxCollider>();
            solid.center = new Vector3(0f, 0.3f, 0f);
            solid.size = new Vector3(2.2f, 0.6f, 1.1f);
            // A taller trigger, so looking at the bed from standing height finds it.
            var reach = go.AddComponent<BoxCollider>();
            reach.isTrigger = true;
            reach.center = new Vector3(0f, 1.1f, 0f);
            reach.size = new Vector3(2.4f, 2.2f, 1.3f);
            go.AddComponent<Bed>();

            Part(go.transform, "Frame", new Vector3(0f, 0.2f, 0f), new Vector3(2.2f, 0.4f, 1.1f), frame);
            Part(go.transform, "Mattress", new Vector3(0.1f, 0.47f, 0f), new Vector3(1.95f, 0.15f, 1f), sheet);
            Part(go.transform, "Pillow", new Vector3(-0.8f, 0.6f, 0f), new Vector3(0.4f, 0.12f, 0.7f), pillow);
            Part(go.transform, "Headboard", new Vector3(-1.08f, 0.55f, 0f), new Vector3(0.06f, 1.1f, 1.1f), frame);

            World.HideoutPiece.Dress(go, World.HideoutPiece.Kind.Bed);
            var label = new GameObject("Label");
            label.transform.SetParent(go.transform, false);
            label.transform.localPosition = new Vector3(0f, 1.3f, 0f);
            var mesh = label.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            mesh.font = font;
            mesh.fontSize = 48;
            mesh.characterSize = 0.025f;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.fontStyle = FontStyle.Bold;
            mesh.color = new Color(0.8f, 0.9f, 1f);
            mesh.text = "BED";
            var worldText = AssetDatabase.LoadAssetAtPath<Material>(k_WorldTextMaterialPath);
            label.GetComponent<MeshRenderer>().sharedMaterial = worldText != null ? worldText : font.material;
            label.AddComponent<NameTag>();
        }

        static void SetupDayUI(Transform root)
        {
            var go = new GameObject("DayUI");
            go.transform.SetParent(root, false);
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(k_PanelSettingsPath);
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(k_DayUxmlPath);
            document.sortingOrder = -0.4f; // the summary covers the HUD and the phone; the menus stay on top
            go.AddComponent<DayHudController>();
        }

        static Material LoadOrCreateMaterial(string name, Color color)
        {
            var path = $"{k_ArtFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.15f);
            EditorUtility.SetDirty(material);
            return material;
        }

        static void Part(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
        }
    }
}
