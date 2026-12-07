using ProteinUnderground.Law;
using ProteinUnderground.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProteinUnderground.Editor
{
    /// <summary>
    /// 0.1.4 "Physical packing": runs the 0.1.3 setup (which rebuilds the law objects with two packing spots on
    /// the garage workbench), then creates the packing settings, sets each cover's minigame and minimum time per
    /// unit, and adds the local packing view (camera, props, UI) under FeelAndFeedback. Assets are created once
    /// and then left to the designer, except for the one-time migrations noted below.
    /// </summary>
    public static class PackingSetupBuilder
    {
        const string k_LawFolder = "Assets/_Project/Data/Law";
        const string k_PanelSettingsPath = "Assets/_Project/UI/GamePanelSettings.asset";
        const float k_OldFlagPerStack = 12f;
        const float k_FlagPerUnit = 5f;

        [MenuItem("Protein Underground/Set Up Packing (0.1.4)", priority = 8)]
        public static void SetupMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            Debug.Log(Setup());
        }

        public static string Setup()
        {
            var wrappingReport = WrappingSetupBuilder.Setup();

            var settings = HeatSetupBuilder.LoadOrCreate<PackingSettings>($"{k_LawFolder}/PackingSettings.asset", s => { });
            // 0.1.4: grades got a separate line for milk cartons; fill it in where it is still empty.
            for (var i = 0; i < settings.Grades.Length; i++)
            {
                if (settings.Grades[i].Name == "Disaster" && string.IsNullOrEmpty(settings.Grades[i].CartonLine))
                    settings.Grades[i].CartonLine = "Most of this milk is on the bench.";
            }
            EditorUtility.SetDirty(settings);
            var tofu = AssetDatabase.LoadAssetAtPath<CoverDefinition>($"{k_LawFolder}/Cover_TofuBox.asset");
            var oat = AssetDatabase.LoadAssetAtPath<CoverDefinition>($"{k_LawFolder}/Cover_OatMilkCarton.asset");
            if (tofu == null || oat == null)
                return $"{wrappingReport} Packing setup failed: covers missing.";
            var migrated = Configure(tofu, PackStyle.Box, 6f) | Configure(oat, PackStyle.Carton, 3f);

            var director = Object.FindAnyObjectByType<DisguiseDirector>();
            if (director != null)
            {
                var so = new SerializedObject(director);
                so.FindProperty("m_PackingSettings").objectReferenceValue = settings;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            var feel = GameObject.Find("FeelAndFeedback");
            if (feel == null)
                return $"{wrappingReport} Packing setup failed: no FeelAndFeedback object.";
            foreach (Transform child in feel.transform)
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(child.gameObject); // the old hold-to-wrap controller
            var old = feel.transform.Find("PackingUI");
            if (old != null)
                Object.DestroyImmediate(old.gameObject);
            var go = new GameObject("PackingUI");
            go.transform.SetParent(feel.transform, false);
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(k_PanelSettingsPath);
            document.sortingOrder = -0.15f; // over the juice UI, under the main and pause menus
            var session = go.AddComponent<PackingSession>();
            var sso = new SerializedObject(session);
            Material(sso, "m_Carton", "Pack_Carton", new Color(0.93f, 0.9f, 0.78f));
            Material(sso, "m_MilkMat", "Pack_Milk", new Color(0.98f, 0.98f, 0.96f));
            Material(sso, "m_BottleMat", "Pack_Bottle", new Color(0.75f, 0.88f, 1f));
            Material(sso, "m_Egg", "Pack_Egg", new Color(0.95f, 0.82f, 0.62f));
            Material(sso, "m_Yolk", "Pack_Yolk", new Color(1f, 0.72f, 0.1f));
            Material(sso, "m_Foam", "Pack_Foam", new Color(0.85f, 0.9f, 0.95f));
            Material(sso, "m_TofuBox", "Pack_TofuBox", new Color(0.55f, 0.78f, 0.45f));
            Material(sso, "m_Tofu", "Pack_Tofu", new Color(0.97f, 0.95f, 0.86f));
            Material(sso, "m_Film", "Pack_Film", new Color(0.8f, 0.92f, 1f));
            Material(sso, "m_Label", "Pack_Label", new Color(1f, 1f, 0.92f));
            Material(sso, "m_ClothMat", "Pack_Cloth", new Color(0.35f, 0.55f, 0.9f));
            Material(sso, "m_Ink", "Pack_Ink", new Color(0.12f, 0.12f, 0.16f));
            Material(sso, "m_EggCarton", "Pack_EggCarton", new Color(0.66f, 0.6f, 0.52f));
            sso.ApplyModifiedPropertiesWithoutUndo();

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"{wrappingReport} Packing set up: 2 bench spots, packing view, tofu boxes take {tofu.MinPackSeconds}s+ a dozen, " +
                   $"cartons {oat.MinPackSeconds}s+{(migrated ? $", Ministry flag per packed unit {k_OldFlagPerStack} -> {k_FlagPerUnit}" : string.Empty)}.";
        }

        static bool Configure(CoverDefinition cover, PackStyle style, float minSeconds)
        {
            cover.Style = style;
            if (Mathf.Approximately(cover.MinPackSeconds, 4f))
                cover.MinPackSeconds = minSeconds; // the field default, never tuned yet
            // The flag used to rise per packed stack; now it rises per packed unit.
            var migrated = Mathf.Approximately(cover.FlagPerUse, k_OldFlagPerStack);
            if (migrated)
                cover.FlagPerUse = k_FlagPerUnit;
            EditorUtility.SetDirty(cover);
            return migrated;
        }

        static void Material(SerializedObject so, string field, string name, Color color)
        {
            var material = HeatSetupBuilder.LoadOrCreateMaterial(name, color);
            if (name == "Pack_Film")
            {
                // See-through cling film.
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_Blend", 0f);
                material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0f);
                material.SetColor("_BaseColor", new Color(color.r, color.g, color.b, 0.45f));
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                material.SetFloat("_Smoothness", 0.9f);
                EditorUtility.SetDirty(material);
            }
            so.FindProperty(field).objectReferenceValue = material;
        }
    }
}
