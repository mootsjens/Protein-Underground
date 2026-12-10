using ProteinUnderground.Law;
using ProteinUnderground.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProteinUnderground.Editor
{
    /// <summary>
    /// 0.1.15: runs the 0.1.14 setup, then makes pouring out at the sink a hands-on job: the sink view
    /// (<see cref="SinkSession"/>) where each oat milk carton or kale smoothie is tipped out over the drain by hand, and the
    /// host pours one unit per finished carton.
    /// </summary>
    public static class SinkPourSetupBuilder
    {
        const string k_PanelSettingsPath = "Assets/_Project/UI/GamePanelSettings.asset";
        const string k_GrocerySettingsPath = "Assets/_Project/Data/Grocery/GrocerySettings.asset";

        [MenuItem("Protein Underground/Set Up Pouring By Hand (0.1.15)", priority = 17)]
        public static void SetupMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            Debug.Log(Setup());
        }

        public static string Setup()
        {
            var streetReport = StreetLookSetupBuilder.Setup();

            var settings = AssetDatabase.LoadAssetAtPath<GrocerySettings>(k_GrocerySettingsPath);
            if (settings == null)
                return $"{streetReport} Sink setup failed: no GrocerySettings.";
            settings.PourUnitsPerUse = 1;
            settings.PourCooldownSeconds = 0.8f;
            EditorUtility.SetDirty(settings);

            var feel = GameObject.Find("FeelAndFeedback");
            if (feel == null)
                return $"{streetReport} Sink setup failed: no FeelAndFeedback object.";
            var old = feel.transform.Find("SinkUI");
            if (old != null)
                Object.DestroyImmediate(old.gameObject);
            var go = new GameObject("SinkUI");
            go.transform.SetParent(feel.transform, false);
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(k_PanelSettingsPath);
            document.sortingOrder = -0.15f; // like the packing view: over the juice UI, under the menus
            var session = go.AddComponent<SinkSession>();
            var so = new SerializedObject(session);
            Set(so, "m_OatCarton", "Sink_OatCarton", new Color(0.93f, 0.88f, 0.7f));
            Set(so, "m_OatLiquid", "Sink_OatMilk", new Color(0.96f, 0.93f, 0.84f));
            Set(so, "m_KaleBottle", "Sink_KaleBottle", new Color(0.35f, 0.62f, 0.3f));
            Set(so, "m_KaleLiquid", "Sink_KaleSmoothie", new Color(0.42f, 0.7f, 0.2f));
            Set(so, "m_Cap", "Sink_Cap", new Color(0.2f, 0.5f, 0.32f));
            Set(so, "m_Water", "Sink_Water", new Color(0.7f, 0.88f, 1f));
            Set(so, "m_Drain", "Sink_Drain", new Color(0.25f, 0.27f, 0.3f));
            so.ApplyModifiedPropertiesWithoutUndo();

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"{streetReport} Pouring by hand: sink view added, the host pours {settings.PourUnitsPerUse} carton per finished pour.";
        }

        static void Set(SerializedObject so, string field, string name, Color color)
        {
            var material = HeatSetupBuilder.LoadOrCreateMaterial(name, color);
            if (name == "Sink_OatMilk" || name == "Sink_KaleSmoothie" || name == "Sink_Water")
                material.SetFloat("_Smoothness", 0.7f); // wet
            EditorUtility.SetDirty(material);
            so.FindProperty(field).objectReferenceValue = material;
        }
    }
}
