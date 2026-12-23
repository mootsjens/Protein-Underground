using System.Linq;
using ProteinUnderground.Sales;
using ProteinUnderground.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProteinUnderground.Editor
{
    /// <summary>
    /// The true believers: stereotypical vegans with dyed hair who report everything illegal they notice. Four walk the Burrows and
    /// one lives in each later area. Added after everybody else in the roster, because saves hold citizen numbers. Safe to run again.
    /// Their looks are in <see cref="NpcRosterBuilder"/>.
    /// </summary>
    public static class BelieversSetupBuilder
    {
        static readonly (string name, int colour, TownArea area, float x, float z)[] k_Believers =
        {
            ("Sage Moonbeam", 0x2F7BFF, TownArea.Burrows, -22, 14),
            ("River Quinoa", 0x35D04A, TownArea.Burrows, 20, -16),
            ("Kale Rainwater", 0xE0202E, TownArea.Burrows, 32, 28),
            ("Willow Chard", 0xFF4FC0, TownArea.Burrows, -34, -28),
            ("Clover Starchild", 0x18C9C4, TownArea.MapleHeights, 6, 78),
            ("Zephyr Beansprout", 0x9A3FF0, TownArea.CrownPark, 47, 129.7f),
        };

        [MenuItem("Protein Underground/Characters/Add Vegans Who Always Snitch", priority = 43)]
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
            var citizens = AssetDatabase.LoadAssetAtPath<CitizenRoster>("Assets/_Project/Data/CitizenRoster.asset");
            var customers = AssetDatabase.LoadAssetAtPath<CustomerRoster>("Assets/_Project/Data/CustomerRoster.asset");
            if (citizens == null || customers == null || citizens.Count < 14)
                return "Believers failed: add the residents of the later areas first.";
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != GreyboxBuilder.ScenePath)
                scene = EditorSceneManager.OpenScene(GreyboxBuilder.ScenePath, OpenSceneMode.Single);
            var root = GameObject.Find("Sales");
            var people = root != null ? root.transform.Find("Citizens") : null;
            if (people == null)
                return "Believers failed: no Sales/Citizens in the scene.";
            var town = customers.Get(0).HomePosition;
            foreach (var b in k_Believers)
                if (!FancyResidentsBuilder.Reaches(new Vector3(b.x, 0, b.z), town))
                    return $"Believers failed: {b.name} can't be reached on the NavMesh.";

            foreach (var b in k_Believers)
            {
                if (citizens.Citizens.Any(c => c.DisplayName == b.name)) continue;
                citizens.Citizens.Add(new CitizenProfile
                {
                    DisplayName = b.name, Color = NpcRosterBuilder.Colour(b.colour), Area = b.area, Budget = 1, RegimeLoyalty = 1, AlwaysSnitches = true,
                });
            }
            EditorUtility.SetDirty(citizens);
            foreach (var b in k_Believers)
            {
                var i = citizens.Citizens.FindIndex(c => c.DisplayName == b.name);
                if (people.Find($"Citizen_{i}") != null) continue;
                var npc = StreetSetupBuilder.BuildCitizen(people, citizens.Get(i), i, new Vector3(b.x, 0, b.z));
                if (b.area == TownArea.Burrows) continue;
                var so = new SerializedObject(npc);
                var (min, max) = FancyResidentsBuilder.Stroll(b.area);
                so.FindProperty("m_WanderMin").vector2Value = min;
                so.FindProperty("m_WanderMax").vector2Value = max;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"Believers: {k_Believers.Length} vegans who always snitch, {citizens.Count} citizens in all.";
        }
    }
}
