using ProteinUnderground.Economy;
using ProteinUnderground.Runners;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProteinUnderground.Editor
{
    /// <summary>Adds the bag a dealer carries to the crew's runner director. Only adds what is missing; safe to run again.
    /// For a second dealer, raise MaxDealers in the RunnerSettings and run it once more.</summary>
    public static class DealerSetupBuilder
    {
        const int k_BagSlots = 8;

        [MenuItem("Protein Underground/Set Up Dealers", priority = 42)]
        public static void SetupMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                Debug.Log(Setup());
        }

        /// <summary>For batch mode (-executeMethod).</summary>
        public static void SetupBatch()
        {
            var result = Setup();
            Debug.Log(result);
            if (result.Contains("failed"))
                EditorApplication.Exit(1);
        }

        public static string Setup()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != GreyboxBuilder.ScenePath)
                scene = EditorSceneManager.OpenScene(GreyboxBuilder.ScenePath, OpenSceneMode.Single);
            var director = Object.FindAnyObjectByType<RunnerDirector>(FindObjectsInactive.Include);
            if (director == null)
                return "Dealers failed: set up hired help first.";
            AddBags(director);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return $"Dealers: {director.MaxDealers} bag(s) ready.";
        }

        internal static void AddBags(RunnerDirector director)
        {
            var so = new SerializedObject(director);
            var bags = so.FindProperty("m_Bags");
            for (var i = bags.arraySize; i < director.Settings.MaxDealers; i++)
            {
                var go = new GameObject($"DealerBag_{i + 1}");
                go.transform.SetParent(director.transform.parent, false);
                go.AddComponent<NetworkObject>();
                var bag = go.AddComponent<InventoryContainer>();
                var bagSo = new SerializedObject(bag);
                bagSo.FindProperty("m_Kind").enumValueIndex = (int)ContainerKind.Dealer;
                bagSo.FindProperty("m_DisplayName").stringValue = "dealer's bag";
                bagSo.FindProperty("m_SlotCount").intValue = k_BagSlots;
                bagSo.ApplyModifiedPropertiesWithoutUndo();
                bags.InsertArrayElementAtIndex(i);
                bags.GetArrayElementAtIndex(i).objectReferenceValue = bag;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
