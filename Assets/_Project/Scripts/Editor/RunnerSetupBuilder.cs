using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Player;
using ProteinUnderground.Runners;
using ProteinUnderground.Sales;
using ProteinUnderground.UI;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProteinUnderground.Editor
{
    /// <summary>
    /// 0.1.9 "Hired Help": runs the 0.1.8 setup, then lets loyal customers become runners. Adds the runner settings, each
    /// customer's runner traits, the RunnerDirector, and three garage props: the wage tin on a shelf, the cash drop crate
    /// by the fridge and the crew corner where idle runners wait.
    /// </summary>
    public static class RunnerSetupBuilder
    {
        const string k_DataFolder = "Assets/_Project/Data";
        const string k_RunnerFolder = "Assets/_Project/Data/Runners";
        const string k_Root = "Runners";

        static readonly Vector3 k_TinPosition = new Vector3(13.4f, 0f, 6.55f);
        static readonly Vector3 k_CashDropPosition = new Vector3(21.2f, 0f, -2.7f);
        static readonly Vector3 k_CrewCorner = new Vector3(10.6f, 0f, 0.6f);

        const string k_RunnerTip = "Bigger crews move more protein. Customers who really like you (loyalty 60+) will offer to run deliveries once you're a Hustler. Hire them from their text, keep the wage tin on the garage shelf topped up, and your phone's CREW tab does the rest.";

        // Name, speed, stealth, honesty, wage, fee, notice multiplier, caught-heat multiplier, quirk, pitch.
        static readonly (string asset, float speed, float stealth, float honesty, int wage, int fee, float notice, float caughtHeat, string quirk, string pitch)[] k_Traits =
        {
            ("Brock", 0.45f, 0.15f, 0.75f, 30, 0, 1.2f, 1f,
                "Strong, loud, impossible to miss. Carries anything.",
                "Bro. BRO. Let me run for you. I need the cardio and you need the muscle. Literally."),
            ("Dolores", 0.4f, 0.75f, 0.85f, 25, 0, 0.9f, 1f,
                "Night-shift ninja. Knows every back door of the Ministry.",
                "I've walked past the Ministry every night for eleven years and nobody has looked at me once. I could carry things for you."),
            ("Gary", 0.4f, 0.95f, 0.65f, 40, 20, 0.3f, 3f,
                "Officers wave him through. If he's ever caught: front-page scandal, huge heat.",
                "Look. My colleagues never search a colleague. For a fair wage I could... deliver. Off duty. Obviously."),
            ("Kevin", 0.6f, 0.4f, 0.25f, 15, 0, 1f, 1f,
                "Cheap. Philosophically flexible about whose cash is whose.",
                "What is ownership, really? Anyway, I'll run your stuff for fifteen a day. Cash. Mostly yours."),
            ("Mildred", 0.12f, 0.6f, 1f, 20, 0, 0.2f, 1f,
                "Slow as a Sunday. Nobody searches a granny.",
                "Dear, I walk to the shops every day anyway. Put a few things in my trolley. Nobody looks in a granny's trolley."),
            ("Priya", 1f, 0.5f, 0.9f, 35, 0, 1f, 1f,
                "The fastest legs in the district. Nobody must know.",
                "Nobody needs to know I can do the hundred in eleven seconds. But your customers could get their orders in eleven seconds."),
            ("Serenity", 0.5f, 0.8f, 0.7f, 25, 0, 0.8f, 1f,
                "Breathes calmly through any search. Namaste-ly stealthy.",
                "The universe told me to help you. Also my lentil classes don't pay. I'll deliver, mindfully."),
            ("Terry", 0.5f, 0.25f, 0.95f, 20, 0, 1.3f, 1f,
                "Honest to a fault. Sweats when an officer looks at him.",
                "I need extra money for the team's new kit. I'll do it. I'll be very calm. Very, very calm."),
        };

        [MenuItem("Protein Underground/Set Up Hired Help (0.1.9)", priority = 11)]
        public static void SetupMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            Debug.Log(Setup());
        }

        public static string Setup()
        {
            var expansionReport = ProgressSetupBuilder.Setup();

            // ---- data
            if (!AssetDatabase.IsValidFolder(k_RunnerFolder))
                AssetDatabase.CreateFolder(k_DataFolder, "Runners");
            var settings = HeatSetupBuilder.LoadOrCreate<RunnerSettings>($"{k_RunnerFolder}/RunnerSettings.asset", _ => { });
            var withTraits = SetTraits();
            AssetDatabase.SaveAssets();

            // ---- scene
            var old = GameObject.Find(k_Root);
            if (old != null)
                Object.DestroyImmediate(old);
            var root = new GameObject(k_Root).transform;

            var directorGo = new GameObject("RunnerDirector");
            directorGo.transform.SetParent(root, false);
            directorGo.AddComponent<NetworkObject>();
            var director = directorGo.AddComponent<RunnerDirector>();

            var tin = BuildWageTin(root);
            var cashDrop = BuildCashDrop(root);
            var corner = new GameObject("CrewCorner").transform;
            corner.SetParent(root, false);
            corner.position = k_CrewCorner;

            var fridge = FindFridge();
            var heat = Object.FindAnyObjectByType<HeatDirector>(FindObjectsInactive.Include);
            var heatSo = heat != null ? new SerializedObject(heat) : null;
            var desk = Object.FindAnyObjectByType<JailDesk>(FindObjectsInactive.Include);

            var so = new SerializedObject(director);
            so.FindProperty("m_Settings").objectReferenceValue = settings;
            so.FindProperty("m_Fridge").objectReferenceValue = fridge;
            so.FindProperty("m_CashDrop").objectReferenceValue = cashDrop;
            so.FindProperty("m_CrewCorner").objectReferenceValue = corner;
            so.FindProperty("m_WageTin").objectReferenceValue = tin;
            so.FindProperty("m_JailCell").objectReferenceValue = heatSo?.FindProperty("m_JailCell").objectReferenceValue;
            so.FindProperty("m_JailDesk").objectReferenceValue = desk != null ? desk.transform : null;
            so.ApplyModifiedPropertiesWithoutUndo();
            DealerSetupBuilder.AddBags(director);

            AddTip();

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"{expansionReport} Hired help set up: {withTraits} customers can run (max {string.Join("/", settings.MaxRunnersByRank)} by rank, " +
                   $"offer at loyalty {settings.OfferLoyalty}), wage tin, cash drop and crew corner in the garage" +
                   $"{(fridge == null ? " (NO FRIDGE FOUND)" : string.Empty)}.";
        }

        static int SetTraits()
        {
            var count = 0;
            foreach (var t in k_Traits)
            {
                var customer = AssetDatabase.LoadAssetAtPath<CustomerDefinition>($"{k_DataFolder}/Customers/{t.asset}.asset");
                if (customer == null)
                    continue;
                customer.CanRun = true;
                customer.RunnerSpeed = t.speed;
                customer.RunnerStealth = t.stealth;
                customer.RunnerHonesty = t.honesty;
                customer.RunnerWage = t.wage;
                customer.RunnerSigningFee = t.fee;
                customer.RunnerNoticeMultiplier = t.notice;
                customer.RunnerCaughtHeatMultiplier = t.caughtHeat;
                customer.RunnerQuirk = t.quirk;
                customer.RunnerPitch = t.pitch;
                EditorUtility.SetDirty(customer);
                count++;
            }
            return count;
        }

        static InventoryContainer FindFridge()
        {
            foreach (var container in Object.FindObjectsByType<InventoryContainer>(FindObjectsInactive.Include))
            {
                if (container.Kind == ContainerKind.Fridge)
                    return container;
            }
            return null;
        }

        /// <summary>A shelf on the garage's north wall with a biscuit tin on it.</summary>
        static Transform BuildWageTin(Transform root)
        {
            var wood = HeatSetupBuilder.LoadOrCreateMaterial("GB_Shelf", new Color(0.45f, 0.32f, 0.2f));
            var tinMat = HeatSetupBuilder.LoadOrCreateMaterial("GB_Tin", new Color(0.75f, 0.2f, 0.2f));
            var go = new GameObject("WageTin");
            go.transform.SetParent(root, false);
            go.transform.position = k_TinPosition;
            var shelf = HeatSetupBuilder.Part(go.transform, PrimitiveType.Cube, "Shelf", new Vector3(0f, 1.05f, -0.1f), new Vector3(1f, 0.05f, 0.3f), wood);
            shelf.AddComponent<BoxCollider>();
            HeatSetupBuilder.Part(go.transform, PrimitiveType.Cylinder, "Tin", new Vector3(0f, 1.15f, -0.12f), new Vector3(0.24f, 0.07f, 0.24f), tinMat);
            HeatSetupBuilder.Part(go.transform, PrimitiveType.Cylinder, "Lid", new Vector3(0f, 1.23f, -0.12f), new Vector3(0.25f, 0.01f, 0.25f),
                HeatSetupBuilder.LoadOrCreateMaterial("GB_Metal", new Color(0.55f, 0.58f, 0.6f)));
            var label = HeatSetupBuilder.Label(go.transform, "WAGE TIN", new Vector3(0f, 1.55f, -0.15f), 0.012f, new Color(1f, 0.85f, 0.5f));
            label.gameObject.AddComponent<NameTag>();
            World.HideoutPiece.Dress(go, World.HideoutPiece.Kind.WageTin);
            var reach = new GameObject("Reach");
            reach.transform.SetParent(go.transform, false);
            var trigger = reach.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(1.2f, 1.2f, 1.2f);
            trigger.center = new Vector3(0f, 1.1f, -0.5f);
            reach.AddComponent<WageTin>();
            return go.transform;
        }

        /// <summary>A crate by the fridge where runners leave the cash. Purely a place; the host counts the cash.</summary>
        static Transform BuildCashDrop(Transform root)
        {
            var crate = HeatSetupBuilder.LoadOrCreateMaterial("GB_CashCrate", new Color(0.35f, 0.5f, 0.3f));
            var go = new GameObject("CashDrop");
            go.transform.SetParent(root, false);
            go.transform.position = k_CashDropPosition;
            var box = HeatSetupBuilder.Part(go.transform, PrimitiveType.Cube, "Crate", new Vector3(0f, 0.25f, 0f), new Vector3(0.6f, 0.5f, 0.6f), crate);
            box.AddComponent<BoxCollider>();
            HeatSetupBuilder.Part(go.transform, PrimitiveType.Cube, "Slot", new Vector3(0f, 0.505f, 0f), new Vector3(0.35f, 0.01f, 0.06f),
                HeatSetupBuilder.LoadOrCreateMaterial("GB_Tyre", new Color(0.1f, 0.1f, 0.1f)));
            var label = HeatSetupBuilder.Label(go.transform, "CASH DROP", new Vector3(0f, 0.9f, 0f), 0.011f, new Color(0.6f, 1f, 0.6f));
            label.gameObject.AddComponent<NameTag>();
            World.HideoutPiece.Dress(go, World.HideoutPiece.Kind.CashDrop);
            return go.transform;
        }

        static void AddTip()
        {
            var hints = Object.FindAnyObjectByType<BigRonHints>(FindObjectsInactive.Include);
            if (hints == null)
                return;
            var so = new SerializedObject(hints);
            ProgressSetupBuilder.AddTip(so.FindProperty("m_Hints"), 9.6f, k_RunnerTip);
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
