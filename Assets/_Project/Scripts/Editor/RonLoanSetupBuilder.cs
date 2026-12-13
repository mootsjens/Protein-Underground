using ProteinUnderground.Economy;
using ProteinUnderground.Player;
using ProteinUnderground.Progress;
using ProteinUnderground.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProteinUnderground.Editor
{
    /// <summary>
    /// 0.1.18: runs the 0.1.17 setup, then the crew starts with $0 and has to meet Big Ron for the loan. He holds court in
    /// the yard behind the lock-up (in off Cross Street) with a plastic chair, a cooler and the bins. His first texts send
    /// you there, Ron's Plan starts with meeting him, and his spot is on the map.
    /// </summary>
    public static class RonLoanSetupBuilder
    {
        const string k_Root = "BigRon";
        static readonly Vector3 k_RonPosition = new Vector3(25f, 0f, -15.5f);

        internal static readonly (float hour, string text)[] k_Welcome =
        {
            (7.05f, "Morning, rookie. Big Ron. You've got $0, a lock-up that's technically mine, and me. Tap the highlighted step in Ron's Plan at the bottom of this chat. It'll mark my yard on the map. Come see me for a loan."),
            (7.15f, "Big guy, gold chain, by the bins. You can't miss me. Don't bring anything: that's the whole point of a loan."),
            (7.3f, "Then: Granny Edda's farm, south through the checkpoint gate. Eggs and milk. Walk up and press E."),
        };

        [MenuItem("Protein Underground/Set Up Big Ron's Loan (0.1.18)", priority = 20)]
        public static void SetupMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            Debug.Log(Setup());
        }

        public static string Setup()
        {
            var earlier = PropertySetupBuilder.Setup();

            // You start broke.
            var game = AssetDatabase.LoadAssetAtPath<GameSettings>("Assets/_Project/Data/GameSettings.asset");
            if (game != null)
            {
                game.StartingCash = 0;
                EditorUtility.SetDirty(game);
            }
            var progress = AssetDatabase.LoadAssetAtPath<ProgressSettings>("Assets/_Project/Data/Progress/ProgressSettings.asset");
            if (progress != null)
            {
                progress.LoanAmount = 500;
                progress.LoanCash = 200;
                progress.LoanDueDay = 7;
                progress.PaidOffText = "Paid in full. I'm not crying, you're crying. The Bolt & Brick catalogue is open, kid.";
                progress.LoanTakenText = "{name} came round. ${cash} in the crew pot, ${owed} back to me by the end of day {day}. " +
                                         "The other bit's for my trouble. Pay at my envelope in the lock-up.";
                EditorUtility.SetDirty(progress);
            }
            var guide = AssetDatabase.LoadAssetAtPath<GuideSettings>("Assets/_Project/Data/Progress/GuideSettings.asset");
            if (guide != null)
            {
                var defaults = ScriptableObject.CreateInstance<GuideSettings>();
                guide.PlanSteps = defaults.PlanSteps;
                Object.DestroyImmediate(defaults);
                EditorUtility.SetDirty(guide);
            }

            var ron = BuildRon();
            var director = Object.FindAnyObjectByType<ProgressDirector>();
            if (director != null)
            {
                var so = new SerializedObject(director);
                so.FindProperty("m_RonPoint").objectReferenceValue = ron;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            var hints = Object.FindAnyObjectByType<BigRonHints>();
            if (hints != null)
            {
                var so = new SerializedObject(hints);
                var list = so.FindProperty("m_Hints");
                list.arraySize = k_Welcome.Length;
                for (var i = 0; i < k_Welcome.Length; i++)
                {
                    list.GetArrayElementAtIndex(i).FindPropertyRelative("Hour").floatValue = k_Welcome[i].hour;
                    list.GetArrayElementAtIndex(i).FindPropertyRelative("Text").stringValue = k_Welcome[i].text;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            var lockUpPin = GameObject.Find("MapPin_LOCKUP");
            if (lockUpPin != null)
            {
                var old = GameObject.Find("MapPin_BIGRON");
                if (old != null)
                    Object.DestroyImmediate(old);
                var pin = Object.Instantiate(lockUpPin, lockUpPin.transform.parent);
                pin.name = "MapPin_BIGRON";
                pin.transform.position = k_RonPosition;
                var pinSo = new SerializedObject(pin.GetComponent<MapPin>());
                pinSo.FindProperty("m_Label").stringValue = "BIG RON";
                pinSo.FindProperty("m_Color").colorValue = new Color(0.75f, 0.45f, 1f);
                pinSo.ApplyModifiedPropertiesWithoutUndo();
            }

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"{earlier} Big Ron's loan: start with $0, Ron in the yard behind the lock-up at {k_RonPosition}, " +
                   $"${progress?.LoanCash} now and ${progress?.LoanAmount} back by day {progress?.LoanDueDay}.";
        }

        static Transform BuildRon()
        {
            var old = GameObject.Find(k_Root);
            if (old != null)
                Object.DestroyImmediate(old);
            var track = HeatSetupBuilder.LoadOrCreateMaterial("GB_RonTracksuit", new Color(0.42f, 0.18f, 0.55f));
            var stripe = HeatSetupBuilder.LoadOrCreateMaterial("GB_RonStripe", new Color(0.95f, 0.95f, 0.95f));
            var skin = HeatSetupBuilder.LoadOrCreateMaterial("GB_RonSkin", new Color(0.86f, 0.66f, 0.52f));
            var gold = HeatSetupBuilder.LoadOrCreateMaterial("GB_RonGold", new Color(1f, 0.8f, 0.2f));
            var black = HeatSetupBuilder.LoadOrCreateMaterial("GB_RonShades", new Color(0.05f, 0.05f, 0.06f));
            var white = HeatSetupBuilder.LoadOrCreateMaterial("GB_RonChair", new Color(0.92f, 0.92f, 0.9f));
            var bin = HeatSetupBuilder.LoadOrCreateMaterial("GB_RonBin", new Color(0.18f, 0.38f, 0.24f));
            var cooler = HeatSetupBuilder.LoadOrCreateMaterial("GB_RonCooler", new Color(0.2f, 0.45f, 0.85f));

            var root = new GameObject(k_Root);
            // Faces south, towards the way in from Cross Street.
            root.transform.SetPositionAndRotation(k_RonPosition, Quaternion.Euler(0f, 180f, 0f));
            var oldProps = GameObject.Find("RonsOffice");
            if (oldProps != null)
                Object.DestroyImmediate(oldProps);
            var props = new GameObject("RonsOffice").transform;
            props.SetPositionAndRotation(k_RonPosition, Quaternion.Euler(0f, 180f, 0f));

            var collider = root.AddComponent<CapsuleCollider>();
            collider.center = new Vector3(0f, 1f, 0f);
            collider.height = 2.05f;
            collider.radius = 0.6f;
            // A big man in a purple tracksuit with a gold chain and shades.
            var t = root.transform;
            HeatSetupBuilder.Part(t, PrimitiveType.Capsule, "Body", new Vector3(0f, 0.95f, 0f), new Vector3(1.2f, 0.95f, 0.95f), track);
            HeatSetupBuilder.Part(t, PrimitiveType.Cube, "Stripe_L", new Vector3(-0.56f, 1.05f, 0f), new Vector3(0.04f, 0.9f, 0.12f), stripe);
            HeatSetupBuilder.Part(t, PrimitiveType.Cube, "Stripe_R", new Vector3(0.56f, 1.05f, 0f), new Vector3(0.04f, 0.9f, 0.12f), stripe);
            HeatSetupBuilder.Part(t, PrimitiveType.Sphere, "Head", new Vector3(0f, 1.98f, 0f), new Vector3(0.5f, 0.5f, 0.5f), skin);
            HeatSetupBuilder.Part(t, PrimitiveType.Cube, "Shades", new Vector3(0f, 2.02f, 0.22f), new Vector3(0.42f, 0.09f, 0.05f), black);
            HeatSetupBuilder.Part(t, PrimitiveType.Cylinder, "Chain", new Vector3(0f, 1.6f, 0.38f), new Vector3(0.42f, 0.015f, 0.3f), gold).transform.localRotation = Quaternion.Euler(-35f, 0f, 0f);
            HeatSetupBuilder.Part(t, PrimitiveType.Cylinder, "Medallion", new Vector3(0f, 1.42f, 0.5f), new Vector3(0.14f, 0.01f, 0.14f), gold).transform.localRotation = Quaternion.Euler(80f, 0f, 0f);
            var tag = HeatSetupBuilder.Label(t, "BIG RON", new Vector3(0f, 2.55f, 0f), 0.03f, Color.white);
            tag.gameObject.AddComponent<NameTag>();
            root.AddComponent<BigRonNpc>();

            // His office: a plastic chair, a cooler and the bins.
            Solid(props, "Bin", new Vector3(1.9f, 0.6f, 0.6f), new Vector3(1.6f, 1.2f, 1.0f), bin);
            Solid(props, "BinLid", new Vector3(1.9f, 1.25f, 0.45f), new Vector3(1.65f, 0.08f, 1.1f), bin).transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);
            Solid(props, "Cooler", new Vector3(-1.1f, 0.22f, 0.4f), new Vector3(0.6f, 0.44f, 0.4f), cooler);
            HeatSetupBuilder.Part(props, PrimitiveType.Cube, "CoolerLid", new Vector3(-1.1f, 0.47f, 0.4f), new Vector3(0.62f, 0.06f, 0.42f), stripe);
            var chair = new GameObject("PlasticChair").transform;
            chair.SetParent(props, false);
            chair.localPosition = new Vector3(-0.2f, 0f, -0.9f);
            chair.localRotation = Quaternion.Euler(0f, 160f, 0f);
            Solid(chair, "Seat", new Vector3(0f, 0.45f, 0f), new Vector3(0.5f, 0.05f, 0.5f), white);
            HeatSetupBuilder.Part(chair, PrimitiveType.Cube, "Back", new Vector3(0f, 0.75f, -0.23f), new Vector3(0.5f, 0.55f, 0.04f), white).transform.localRotation = Quaternion.Euler(-8f, 0f, 0f);
            for (var i = 0; i < 4; i++)
                HeatSetupBuilder.Part(chair, PrimitiveType.Cube, $"Leg_{i}", new Vector3((i & 1) == 0 ? -0.22f : 0.22f, 0.22f, (i & 2) == 0 ? -0.22f : 0.22f), new Vector3(0.04f, 0.45f, 0.04f), white);
            return root.transform;
        }

        static GameObject Solid(Transform parent, string name, Vector3 localPosition, Vector3 size, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }
    }
}
