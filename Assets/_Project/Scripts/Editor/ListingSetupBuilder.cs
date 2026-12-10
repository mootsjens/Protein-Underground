using ProteinUnderground.Progress;
using ProteinUnderground.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProteinUnderground.Editor
{
    /// <summary>
    /// 0.1.19: runs the 0.1.18 setup, then customers only text about what the crew has put up on Flexlist (the Onion Browser app on
    /// the phone). Ron's Plan gets the "put it up for sale" step and his first texts mention it.
    /// </summary>
    public static class ListingSetupBuilder
    {
        const string k_ListHint = "Nobody texts you out of nowhere. Phone, Onion Browser app, Flexlist: list what you sell (eggs, milk) and the customers who want it start texting.";

        [MenuItem("Protein Underground/Set Up Flexlist Listings (0.1.19)", priority = 21)]
        public static void SetupMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            Debug.Log(Setup());
        }

        public static string Setup()
        {
            var earlier = RonLoanSetupBuilder.Setup();

            var guide = AssetDatabase.LoadAssetAtPath<GuideSettings>("Assets/_Project/Data/Progress/GuideSettings.asset");
            if (guide != null)
            {
                var defaults = ScriptableObject.CreateInstance<GuideSettings>();
                guide.PlanSteps = defaults.PlanSteps;
                Object.DestroyImmediate(defaults);
                EditorUtility.SetDirty(guide);
            }

            var hints = Object.FindAnyObjectByType<BigRonHints>();
            if (hints != null)
            {
                var welcome = RonLoanSetupBuilder.k_Welcome;
                var so = new SerializedObject(hints);
                var list = so.FindProperty("m_Hints");
                list.arraySize = welcome.Length + 1;
                for (var i = 0; i < welcome.Length; i++)
                {
                    list.GetArrayElementAtIndex(i).FindPropertyRelative("Hour").floatValue = welcome[i].hour;
                    list.GetArrayElementAtIndex(i).FindPropertyRelative("Text").stringValue = welcome[i].text;
                }
                list.GetArrayElementAtIndex(welcome.Length).FindPropertyRelative("Hour").floatValue = 7.45f;
                list.GetArrayElementAtIndex(welcome.Length).FindPropertyRelative("Text").stringValue = k_ListHint;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"{earlier} Flexlist: customers only text about listed products; Ron's Plan has {guide?.PlanSteps.Length} steps.";
        }
    }
}
