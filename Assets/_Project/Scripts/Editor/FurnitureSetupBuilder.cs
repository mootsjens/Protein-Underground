using System.Collections.Generic;
using ProteinUnderground.Base;
using ProteinUnderground.Player;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace ProteinUnderground.Editor
{
    /// <summary>
    /// 0.1.16: runs the 0.1.15 setup, then makes the garage workbench (with its packing spots and bench shelf) and the
    /// fridge movable: a <see cref="FurnitureDirector"/> that owns and saves their poses, the garage as the room they can
    /// stand in (with the doorway kept clear), and the ghost materials for move mode.
    /// </summary>
    public static class FurnitureSetupBuilder
    {
        const string k_Folder = "Assets/_Project/Data/Base";
        const string k_ArtFolder = "Assets/_Project/Art/Base";
        const string k_Root = "Furniture";

        // The garage (GreyboxBuilder.BuildGarage): x 8..22, z -7..7, 0.4 m walls, the 8 m door on the x = 8 side.
        static readonly Rect k_GarageRoom = Rect.MinMaxRect(8.4f, -6.6f, 21.6f, 6.6f);
        static readonly Rect k_GarageDoor = Rect.MinMaxRect(8.4f, -4.2f, 10.2f, 4.2f);

        [MenuItem("Protein Underground/Set Up Furniture Moving (0.1.16)", priority = 18)]
        public static void SetupMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            Debug.Log(Setup());
        }

        public static string Setup()
        {
            var sinkReport = SinkPourSetupBuilder.Setup();
            Folder("Assets/_Project/Data", "Base");
            Folder("Assets/_Project/Art", "Base");

            var settings = HeatSetupBuilder.LoadOrCreate<FurnitureSettings>($"{k_Folder}/FurnitureSettings.asset", _ => { });
            settings.GhostOk = Ghost("FurnitureGhostOk", new Color(0.35f, 1f, 0.45f, 0.42f));
            settings.GhostBad = Ghost("FurnitureGhostBad", new Color(1f, 0.3f, 0.25f, 0.42f));
            EditorUtility.SetDirty(settings);

            var old = GameObject.Find(k_Root);
            if (old != null)
                Object.DestroyImmediate(old);
            var go = new GameObject(k_Root);
            go.AddComponent<NetworkObject>();
            var director = go.AddComponent<FurnitureDirector>();
            go.AddComponent<FurnitureMover>();
            var so = new SerializedObject(director);
            so.FindProperty("m_Settings").objectReferenceValue = settings;
            var areas = so.FindProperty("m_Areas");
            areas.arraySize = 1;
            var garage = areas.GetArrayElementAtIndex(0);
            garage.FindPropertyRelative("Name").stringValue = "Garage";
            garage.FindPropertyRelative("Room").rectValue = k_GarageRoom;
            var doors = garage.FindPropertyRelative("Doors");
            doors.arraySize = 1;
            doors.GetArrayElementAtIndex(0).rectValue = k_GarageDoor;
            so.ApplyModifiedPropertiesWithoutUndo();

            var report = new List<string>();
            var bench = GameObject.Find("GarageBench");
            if (bench != null)
            {
                // The packing spots on the bench and their labels move with it.
                var moved = 0;
                foreach (var spot in Object.FindObjectsByType<Law.PackingBench>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID))
                {
                    if (!spot.UsesBenchShelf || spot.transform.IsChildOf(bench.transform))
                        continue;
                    foreach (var tag in Object.FindObjectsByType<NameTag>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID))
                    {
                        var d = tag.transform.position - spot.transform.position;
                        if (tag.transform.parent == spot.transform.parent && new Vector2(d.x, d.z).magnitude < 0.8f)
                            tag.transform.SetParent(bench.transform, true);
                    }
                    spot.transform.SetParent(bench.transform, true);
                    moved++;
                }
                report.Add(Make(bench, 1, "Workbench") + $" (+{moved} packing spots)");
            }
            var fridge = GameObject.Find("GarageFridge");
            if (fridge != null)
                report.Add(Make(fridge, 2, "Fridge"));

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"{sinkReport} Furniture: {string.Join(", ", report)} movable in the garage (hold E).";
        }

        /// <summary>Makes this object a movable piece: its footprint and height from its solid colliders, and a carving obstacle.</summary>
        internal static string Make(GameObject go, int id, string name)
        {
            var root = go.transform;
            Physics.SyncTransforms(); // collider bounds are stale in the editor right after the earlier setups move things
            var min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            var max = new Vector3(float.MinValue, float.MinValue, float.MinValue);
            foreach (var collider in go.GetComponentsInChildren<Collider>(true))
            {
                if (collider.isTrigger || !collider.enabled)
                    continue;
                var b = collider.bounds;
                for (var i = 0; i < 8; i++)
                {
                    var corner = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                    var local = root.InverseTransformPoint(corner);
                    min = Vector3.Min(min, local);
                    max = Vector3.Max(max, local);
                }
            }
            if (min.x > max.x)
                return $"{name}: no colliders";
            var furniture = go.GetComponent<Furniture>();
            if (furniture == null)
                furniture = go.AddComponent<Furniture>();
            var so = new SerializedObject(furniture);
            so.FindProperty("m_Id").intValue = id;
            so.FindProperty("m_DisplayName").stringValue = name;
            so.FindProperty("m_Movable").boolValue = true;
            var footprint = so.FindProperty("m_Footprint");
            footprint.FindPropertyRelative("Center").vector2Value = new Vector2((min.x + max.x) * 0.5f, (min.z + max.z) * 0.5f);
            footprint.FindPropertyRelative("Size").vector2Value = new Vector2(max.x - min.x, max.z - min.z);
            so.FindProperty("m_Height").floatValue = Mathf.Max(0.3f, max.y);
            so.ApplyModifiedPropertiesWithoutUndo();

            // Walkers path around it wherever it stands.
            var obstacle = go.GetComponent<NavMeshObstacle>();
            if (obstacle == null)
                obstacle = go.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = new Vector3((min.x + max.x) * 0.5f, Mathf.Max(0.3f, max.y) * 0.5f, (min.z + max.z) * 0.5f);
            obstacle.size = new Vector3(max.x - min.x, Mathf.Max(0.3f, max.y), max.z - min.z);
            obstacle.carving = true;
            GameObjectUtility.SetStaticEditorFlags(go, 0);
            foreach (Transform child in go.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(child.gameObject, 0);
            return $"{name} {max.x - min.x:0.00} x {max.z - min.z:0.00} m";
        }

        static Material Ghost(string name, Color color)
        {
            var path = $"{k_ArtFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
            return material;
        }

        static void Folder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{name}"))
                AssetDatabase.CreateFolder(parent, name);
        }
    }
}
