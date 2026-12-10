using ProteinUnderground.Progress;
using ProteinUnderground.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProteinUnderground.Editor
{
    /// <summary>
    /// 0.1.13: runs the 0.1.12 setup, then makes Big Ron the guide. The first morning keeps three short clock texts; every other
    /// tip (the ones earlier setups added at set hours) is replaced by the texts in <see cref="GuideSettings"/>, which Ron sends
    /// when they become useful. His phone chat ends with Ron's Plan.
    /// </summary>
    public static class RonGuideSetupBuilder
    {
        const string k_SettingsPath = "Assets/_Project/Data/Progress/GuideSettings.asset";

        static readonly (float hour, string text)[] k_Welcome =
        {
            (7.05f, "Morning, rookie. Big Ron. You've got $100, a garage and me. Open my chat (Tab): my plan for you is at the bottom."),
            (7.15f, "Oh, and I lent you $500. Pay it back by the end of day 7, at my envelope by the garage noticeboard (E)."),
            (7.3f, "Step one: Granny Edda's farm, south through the checkpoint gate. Eggs and milk. Walk up and press E."),
        };

        [MenuItem("Protein Underground/Set Up Big Ron Guide (0.1.13)", priority = 15)]
        public static void SetupMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            Debug.Log(Setup());
        }

        public static string Setup()
        {
            var cratesReport = NoCratesSetupBuilder.Setup();
            var guide = HeatSetupBuilder.LoadOrCreate<GuideSettings>(k_SettingsPath, _ => { });

            var hints = Object.FindAnyObjectByType<BigRonHints>(FindObjectsInactive.Include);
            if (hints == null)
                return $"{cratesReport} Guide setup failed: no Big Ron.";
            var so = new SerializedObject(hints);
            so.FindProperty("m_Guide").objectReferenceValue = guide;
            var list = so.FindProperty("m_Hints");
            var replaced = list.arraySize;
            list.arraySize = k_Welcome.Length;
            for (var i = 0; i < k_Welcome.Length; i++)
            {
                var hint = list.GetArrayElementAtIndex(i);
                hint.FindPropertyRelative("Hour").floatValue = k_Welcome[i].hour;
                hint.FindPropertyRelative("Text").stringValue = k_Welcome[i].text;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"{cratesReport} Big Ron guide set up: {replaced} clock tips became {k_Welcome.Length} welcome texts and " +
                   $"{guide.Tips.Length} tips sent when useful; Ron's Plan has {guide.PlanSteps.Length} steps.";
        }
    }
}
