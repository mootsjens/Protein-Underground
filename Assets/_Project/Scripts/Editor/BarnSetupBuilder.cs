using ProteinUnderground.Law;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProteinUnderground.Editor
{
    /// <summary>
    /// 0.1.5 "Edda's back table": runs the 0.1.4 setup, then adds a packing table with two spots against the west wall of
    /// Granny Edda's barn, and two crates where she sells empty wrappers at a mark-up. So goods bought at the farm can be
    /// packed before the checkpoint. Everything goes under the law root, which the earlier setups rebuild each run.
    /// </summary>
    public static class BarnSetupBuilder
    {
        const string k_LawFolder = "Assets/_Project/Data/Law";
        const string k_LawRoot = "Law";
        const string k_Root = "EddasBackTable";

        // Since 0.1.7 the table is inside Edda's farmhouse (x 15 to 25, z -146 to -138, floor 0.1 m up, doorway in the north
        // wall at x = 22.5). It stands against the inside of the west wall (x = 15.2); players stand east of it, in the room.
        static readonly Vector3 k_TableCentre = new Vector3(15.7f, 0.6f, -142.5f);
        static readonly Vector3 k_TableSize = new Vector3(1f, 1f, 3.4f);
        const float k_FloorTop = 0.1f;
        public const string EddaKitchenLine = "Not in the barn, dear. The hens talk.";

        [MenuItem("Protein Underground/Set Up Barn Packing (0.1.5)", priority = 7)]
        public static void SetupMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            Debug.Log(Setup());
        }

        public static string Setup()
        {
            var packingReport = PackingSetupBuilder.Setup();

            var law = GameObject.Find(k_LawRoot);
            var director = Object.FindAnyObjectByType<DisguiseDirector>();
            var tofu = AssetDatabase.LoadAssetAtPath<CoverDefinition>($"{k_LawFolder}/Cover_TofuBox.asset");
            var oat = AssetDatabase.LoadAssetAtPath<CoverDefinition>($"{k_LawFolder}/Cover_OatMilkCarton.asset");
            if (law == null || director == null || tofu == null || oat == null)
                return $"{packingReport} Barn packing setup failed: law objects or covers missing.";

            var old = law.transform.Find(k_Root);
            if (old != null)
                Object.DestroyImmediate(old.gameObject);
            var root = new GameObject(k_Root).transform;
            root.SetParent(law.transform, false);

            // The table, out of sight in Edda's kitchen.
            var wood = HeatSetupBuilder.LoadOrCreateMaterial("Farm_BackTable", new Color(0.55f, 0.38f, 0.22f));
            var table = GameObject.CreatePrimitive(PrimitiveType.Cube);
            table.name = "BackTable";
            table.transform.SetParent(root, false);
            table.transform.position = k_TableCentre;
            table.transform.localScale = k_TableSize;
            table.GetComponent<MeshRenderer>().sharedMaterial = wood;
            var sign = HeatSetupBuilder.Label(root, "EDDA'S KITCHEN\n\"" + EddaKitchenLine + "\"", Vector3.zero, 0.018f, new Color(1f, 0.92f, 0.6f));
            sign.transform.position = new Vector3(15.4f, 2.75f, k_TableCentre.z);
            sign.gameObject.AddComponent<Player.NameTag>();

            // Two packing spots on the table top, after the garage's two.
            var spotsProperty = new SerializedObject(director).FindProperty("m_PackingSpots");
            var first = 0;
            for (var i = 0; i < spotsProperty.arraySize; i++)
            {
                var spot = spotsProperty.GetArrayElementAtIndex(i).objectReferenceValue;
                if (spot != null && !spot.name.StartsWith("BarnSpot"))
                    first = i + 1;
            }
            var facing = Quaternion.Euler(0f, 90f, 0f); // the wall is west, the player stands east of the table, in the room
            var top = k_TableCentre.y + k_TableSize.y * 0.5f;
            var south = HeatSetupBuilder.BuildPackingSpot(root, first, new Vector3(k_TableCentre.x, top, k_TableCentre.z - 0.8f), facing, "BACK TABLE C");
            var north = HeatSetupBuilder.BuildPackingSpot(root, first + 1, new Vector3(k_TableCentre.x, top, k_TableCentre.z + 0.8f), facing, "BACK TABLE D");
            south.name = $"BarnSpot_{first}";
            north.name = $"BarnSpot_{first + 1}";

            // Edda's crates of empty wrappers, against the kitchen's south wall.
            var tofuCrate = HeatSetupBuilder.BuildCoverCrate(root, 0, tofu, new Vector3(17.6f, k_FloorTop + 0.45f, -145.35f), true,
                "Edda: \"Fifteen dollars, dear. The boxes are free. My silence isn't.\"");
            var oatCrate = HeatSetupBuilder.BuildCoverCrate(root, 1, oat, new Vector3(19.3f, k_FloorTop + 0.45f, -145.35f), true,
                "Edda: \"Oat milk cartons for real milk. In my day we just drank it.\"");

            var so = new SerializedObject(director);
            var spots = so.FindProperty("m_PackingSpots");
            spots.arraySize = first + 2;
            spots.GetArrayElementAtIndex(first).objectReferenceValue = south;
            spots.GetArrayElementAtIndex(first + 1).objectReferenceValue = north;
            HeatSetupBuilder.SetArray(so.FindProperty("m_FarmStalls"), tofuCrate, oatCrate);
            so.ApplyModifiedPropertiesWithoutUndo();

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"{packingReport} Barn packing set up: Edda's back table with 2 spots ({first + 2} in all), " +
                   $"her wrappers at ${tofu.FarmPrice.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)} and " +
                   $"${oat.FarmPrice.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)} each.";
        }
    }
}
