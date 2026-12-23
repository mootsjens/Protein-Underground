using System.Collections.Generic;
using ProteinUnderground.Law;
using ProteinUnderground.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace ProteinUnderground.Editor
{
    /// <summary>
    /// Places to hide from the officers: compost bins in the alleys (<see cref="CompostBins"/>) and the yoga class on Willow Green
    /// (<see cref="YogaClass"/>), then rebakes the navmesh around them. Safe to run again.
    /// </summary>
    public static class ChaseSetupBuilder
    {
        const string k_Bins = "Compost Bins", k_Class = "Yoga Class";
        const string k_WorldText = "Assets/_Project/Art/Greybox/GB_WorldText.mat";
        const string k_NavMeshPath = "Assets/_Project/Scenes/Burrows/NavMesh-Greybox.asset";

        [MenuItem("Protein Underground/Set Up Chases", priority = 46)]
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
            LaundretteSetupBuilder.BuildPendingModels();

            var greybox = GameObject.Find("Greybox");
            var surface = greybox != null ? greybox.GetComponent<NavMeshSurface>() : null;
            var green = Object.FindAnyObjectByType<WillowGreen>(FindObjectsInactive.Include);
            if (surface == null || green == null)
                return "Chases failed: no navmesh surface or Willow Green.";

            foreach (var (parent, name) in new[] { (greybox.transform, k_Bins), (green.transform, k_Class) })
            {
                var old = parent.Find(name);
                if (old != null)
                    Object.DestroyImmediate(old.gameObject);
            }

            // Nothing may stand where a bin or its opening goes. Checked before the bins exist, so they don't find themselves.
            var go = new GameObject(k_Bins);
            go.transform.SetParent(greybox.transform, false);
            var bins = go.AddComponent<CompostBins>();
            Physics.SyncTransforms();
            for (var i = 0; i < bins.bins.Length; i++)
            {
                var turn = Quaternion.Euler(0f, bins.bins[i].z, 0f);
                var centre = new Vector3(bins.bins[i].x, 0.75f, bins.bins[i].y) + turn * Vector3.forward * 0.45f;
                foreach (var hit in Physics.OverlapBox(centre, new Vector3(0.6f, 0.55f, 0.85f), turn, ~0, QueryTriggerInteraction.Ignore))
                    if (!hit.transform.IsChildOf(go.transform))
                        return $"Chases failed: {hit.name} stands in the way of bin {i} at {centre}.";
            }
            bins.Rebuild();

            var lesson = new GameObject(k_Class);
            lesson.transform.SetParent(green.transform, false);
            var yoga = lesson.AddComponent<YogaClass>();
            yoga.lettering = AssetDatabase.LoadAssetAtPath<Material>(k_WorldText);
            foreach (var npc in Object.FindObjectsByType<ModularNpc>())
                if (npc.characterMaterial != null && EditorUtility.IsPersistent(npc.characterMaterial))
                {
                    yoga.characters = npc.characterMaterial;
                    break;
                }
            yoga.Rebuild();

            Physics.SyncTransforms();
            surface.BuildNavMesh();
            if (surface.navMeshData == null)
                return "Chases failed: the navmesh didn't bake.";
            if (AssetDatabase.LoadAssetAtPath<NavMeshData>(k_NavMeshPath) != null)
                AssetDatabase.DeleteAsset(k_NavMeshPath);
            AssetDatabase.CreateAsset(surface.navMeshData, k_NavMeshPath);
            EditorUtility.SetDirty(surface);

            // HidingSpot.All only fills up in play mode, and scene searches skip generated objects.
            var spots = new List<HidingSpot>(bins.GetComponentsInChildren<HidingSpot>());
            spots.AddRange(yoga.GetComponentsInChildren<HidingSpot>());
            if (spots.Count <= bins.bins.Length)
                return $"Chases failed: only {spots.Count} hiding places were built.";
            var street = new Vector3(0f, 0f, 25f);
            foreach (var spot in spots)
            {
                var path = new NavMeshPath();
                if (!NavMesh.SamplePosition(street, out var a, 2f, NavMesh.AllAreas) || !NavMesh.SamplePosition(spot.Exit, out var b, 1f, NavMesh.AllAreas)
                    || !NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                    return $"Chases failed: officers can't walk to hiding place {spot.Id} at {spot.Exit}.";
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"Chases: {spots.Count} hiding places ready, navmesh rebaked.";
        }
    }
}
