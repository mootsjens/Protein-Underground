using ProteinUnderground.Law;
using ProteinUnderground.Sales;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace ProteinUnderground.Editor
{
    /// <summary>Undercover officers: the stranger who asks to buy, and the officer who takes their place when the trap closes.
    /// Both start out of sight, so the navmesh stays as it is. Safe to run again.</summary>
    public static class UndercoverSetupBuilder
    {
        const string k_Stranger = "Stranger", k_Officer = "Officer Sprout";

        [MenuItem("Protein Underground/Set Up Undercover Officers", priority = 47)]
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

            var officers = GameObject.Find("Law/Officers");
            var sales = Object.FindAnyObjectByType<SalesDirector>(FindObjectsInactive.Include);
            if (officers == null || sales == null)
                return "Undercover officers failed: no Law/Officers or SalesDirector.";

            if (officers.transform.Find(k_Officer.Replace(' ', '_')) == null)
            {
                var hired = HeatSetupBuilder.BuildOfficer(officers.transform, k_Officer, false, false, 0f, GreyboxBuilder.JailStationPoint,
                    new Vector3[0]);
                var so = new SerializedObject(hired);
                so.FindProperty("m_Undercover").boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            if (Object.FindAnyObjectByType<StrangerNpc>(FindObjectsInactive.Include) == null)
                BuildStranger(officers.transform.parent);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return "Undercover officers: the stranger and Officer Sprout are ready.";
        }

        static void BuildStranger(Transform parent)
        {
            var go = new GameObject(k_Stranger);
            go.transform.SetParent(parent, false);
            go.transform.position = GreyboxBuilder.JailStationPoint;
            go.AddComponent<NetworkObject>();
            var networkTransform = go.AddComponent<NetworkTransform>();
            networkTransform.SyncRotAngleX = false;
            networkTransform.SyncRotAngleZ = false;
            networkTransform.SyncScaleX = false;
            networkTransform.SyncScaleY = false;
            networkTransform.SyncScaleZ = false;
            networkTransform.Interpolate = true;

            var agent = go.AddComponent<NavMeshAgent>();
            agent.radius = 0.35f;
            agent.height = 1.8f;
            agent.speed = 2f;
            agent.angularSpeed = 300f;
            agent.acceleration = 8f;
            agent.stoppingDistance = 0.3f;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            agent.enabled = false; // the host turns it on when somebody steps out of a door

            var body = go.AddComponent<CapsuleCollider>();
            body.center = new Vector3(0f, 0.9f, 0f);
            body.height = 1.8f;
            body.radius = 0.4f;

            var tag = HeatSetupBuilder.Label(go.transform, "A stranger", new Vector3(0f, 2.2f, 0f), 0.025f, new Color(0.85f, 0.9f, 0.85f));
            tag.gameObject.AddComponent<Player.NameTag>();
            var so = new SerializedObject(go.AddComponent<StrangerNpc>());
            so.FindProperty("m_NameTag").objectReferenceValue = tag;
            so.ApplyModifiedPropertiesWithoutUndo();
            NpcRosterBuilder.Attach(go);
        }
    }
}
