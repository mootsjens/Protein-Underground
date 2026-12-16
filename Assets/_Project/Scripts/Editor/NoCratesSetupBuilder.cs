using ProteinUnderground.Law;
using ProteinUnderground.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProteinUnderground.Editor
{
    /// <summary>
    /// 0.1.12: runs the 0.1.11 setup, then takes the crates of empty wrappers away (the garage's, Granny Edda's and Dmitri's).
    /// Packing uses store-bought packaging only (<see cref="GrocerySettings.CratesRetired"/>); crate wrappers in older saves
    /// turn into their store-bought equivalents when the save loads. Big Ron's packing tip points at the co-op instead.
    /// </summary>
    public static class NoCratesSetupBuilder
    {
        const string k_SettingsPath = "Assets/_Project/Data/Grocery/GrocerySettings.asset";

        const string k_OldPackingTipStart = "Officers take any protein that isn't packed. Buy empty tofu boxes";
        const string k_PackingTip = "Officers take any protein that isn't packed. Real groceries hide it: the Green Leaf Co-op on Main Street sells silken tofu (for eggs) and oat milk (for milk), one per unit. Pour the oat milk out at the sink by the garage door and keep the cartons. Put the packaging on the shelf under the garage workbench and pack there by hand, or carry it to Granny Edda's kitchen (walk into her farmhouse) to pack before the checkpoint (E). Sloppy packing gets found, neat packing slips through. Your backpack marks unpacked goods RISKY.";

        [MenuItem("Protein Underground/Remove Wrapper Crates (0.1.12)", priority = 14)]
        public static void SetupMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            Debug.Log(Setup());
        }

        public static string Setup()
        {
            var groceryReport = GrocerySetupBuilder.Setup();

            var settings = AssetDatabase.LoadAssetAtPath<GrocerySettings>(k_SettingsPath);
            if (settings == null)
                return $"{groceryReport} Crate removal failed: no grocery settings.";
            settings.CratesRetired = true;
            EditorUtility.SetDirty(settings);

            // The crates and their price labels (the labels are not children, so they are found by position).
            var removed = 0;
            var labels = Object.FindObjectsByType<TextMesh>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID);
            foreach (var stall in Object.FindObjectsByType<CoverStall>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID))
            {
                var labelAt = stall.transform.position + Vector3.up;
                foreach (var label in labels)
                {
                    if (label != null && (label.transform.position - labelAt).sqrMagnitude < 0.01f && label.text.Contains("$"))
                        Object.DestroyImmediate(label.gameObject);
                }
                Object.DestroyImmediate(stall.gameObject);
                removed++;
            }

            var director = Object.FindAnyObjectByType<DisguiseDirector>(FindObjectsInactive.Include);
            if (director == null)
                return $"{groceryReport} Crate removal failed: no disguise director.";
            var so = new SerializedObject(director);
            so.FindProperty("m_Stalls").arraySize = 0;
            so.FindProperty("m_FarmStalls").arraySize = 0;
            so.ApplyModifiedPropertiesWithoutUndo();

            var tips = UpdateTips();

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"{groceryReport} Crates removed: {removed} wrapper crates gone, store packaging only; {tips} tips updated.";
        }

        static int UpdateTips()
        {
            var hints = Object.FindAnyObjectByType<BigRonHints>(FindObjectsInactive.Include);
            if (hints == null)
                return 0;
            var so = new SerializedObject(hints);
            var list = so.FindProperty("m_Hints");
            var changed = 0;
            for (var i = list.arraySize - 1; i >= 0; i--)
            {
                var text = list.GetArrayElementAtIndex(i).FindPropertyRelative("Text");
                if (text.stringValue.StartsWith(k_OldPackingTipStart))
                {
                    text.stringValue = k_PackingTip;
                    changed++;
                }
                else if (text.stringValue.StartsWith(GrocerySetupBuilder.OldTipStart))
                {
                    list.DeleteArrayElementAtIndex(i);
                    changed++;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return changed;
        }
    }
}
