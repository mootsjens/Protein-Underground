using ProteinUnderground.Economy;
using ProteinUnderground.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProteinUnderground.Editor
{
    /// <summary>
    /// 0.1.7: Edda's packing table moves from the barn wall into her farmhouse kitchen. The greybox builds the hollow house
    /// and the barn packing setup puts the table inside; this step runs all of that and updates what people say about it.
    /// </summary>
    public static class KitchenSetupBuilder
    {
        const string k_EddaPath = "Assets/_Project/Data/GrannyEdda.asset";
        const string k_OldTip = "or at Granny Edda's back table by her barn, so you can pack before the checkpoint (E)";
        const string k_NewTip = "or in Granny Edda's kitchen (walk into her farmhouse), so you can pack before the checkpoint (E)";

        [MenuItem("Protein Underground/Set Up Edda's Kitchen (0.1.7)", priority = 9)]
        public static void SetupMenu()
        {
            Debug.Log(Setup());
        }

        public static string Setup()
        {
            var streetReport = StreetSetupBuilder.Setup();

            // Edda says it herself now and then.
            var edda = AssetDatabase.LoadAssetAtPath<VendorDefinition>(k_EddaPath);
            if (edda != null && !System.Array.Exists(edda.GreetingLines, l => l.StartsWith(BarnSetupBuilder.EddaKitchenLine)))
            {
                var lines = new string[edda.GreetingLines.Length + 1];
                edda.GreetingLines.CopyTo(lines, 0);
                lines[lines.Length - 1] = BarnSetupBuilder.EddaKitchenLine + " Pack in my kitchen, the door's open.";
                edda.GreetingLines = lines;
                EditorUtility.SetDirty(edda);
            }

            // Big Ron's packing tip is serialized in the scene: point it at the kitchen.
            var hints = Object.FindAnyObjectByType<BigRonHints>(FindObjectsInactive.Include);
            if (hints != null)
            {
                var so = new SerializedObject(hints);
                var list = so.FindProperty("m_Hints");
                for (var i = 0; i < list.arraySize; i++)
                {
                    var text = list.GetArrayElementAtIndex(i).FindPropertyRelative("Text");
                    if (text.stringValue.Contains(k_OldTip))
                        text.stringValue = text.stringValue.Replace(k_OldTip, k_NewTip);
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"{streetReport} Edda's kitchen set up: the farmhouse is hollow with a doorway, and her packing table, spots C and D and her wrapper crates are inside.";
        }
    }
}
