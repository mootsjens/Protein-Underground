using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Player;
using ProteinUnderground.Sales;
using ProteinUnderground.UI;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UIElements;

namespace ProteinUnderground.Editor
{
    /// <summary>
    /// Milestone 4 setup: sales settings and the customers (created once, then left to the
    /// designer), the "Watcher" tag, the SalesDirector, meeting spots, customer NPCs and the phone UI.
    /// Runs the milestone 3 setup first. Safe to run again. (The officers of milestone 5 are the watchers.)
    /// </summary>
    public static class SalesSetupBuilder
    {
        const string k_DataFolder = "Assets/_Project/Data";
        const string k_CustomerFolder = "Assets/_Project/Data/Customers";
        const string k_ArtFolder = "Assets/_Project/Art/Greybox";
        const string k_PanelSettingsPath = "Assets/_Project/UI/GamePanelSettings.asset";
        const string k_PhoneUxmlPath = "Assets/_Project/UI/Phone.uxml";
        const string k_WorldTextMaterialPath = "Assets/_Project/Art/Greybox/GB_WorldText.mat";
        const string k_SalesRoot = "Sales";

        static readonly (string name, Vector3 position, string prop)[] k_Spots =
        {
            ("Bin Alley", new Vector3(-32.5f, 0f, -45f), "bins"),
            ("The Broken Vending Machine", new Vector3(-32.5f, 0f, 0f), "vending"),
            ("Behind the Laundrette", new Vector3(32.5f, 0f, -45f), "laundry"), // the alley behind Suds & Duds (0.1.31)
        };

        [MenuItem("Protein Underground/Set Up Sales (Milestone 4)", priority = 3)]
        public static void SetupMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            Debug.Log(Setup());
        }

        public static string Setup()
        {
            var economyReport = EconomySetupBuilder.Setup();
            EnsureTag(CustomerNpc.WatcherTag);

            var eggs = AssetDatabase.LoadAssetAtPath<ProductDefinition>($"{k_DataFolder}/Eggs.asset");
            var milk = AssetDatabase.LoadAssetAtPath<ProductDefinition>($"{k_DataFolder}/Milk.asset");
            var settings = LoadOrCreate<SalesSettings>($"{k_DataFolder}/SalesSettings.asset", s => { });
            var customers = CreateCustomers(eggs, milk);
            var roster = LoadOrCreate<CustomerRoster>($"{k_DataFolder}/CustomerRoster.asset", r => { });
            foreach (var customer in customers)
            {
                if (!roster.Customers.Contains(customer))
                    roster.Customers.Add(customer);
            }
            EditorUtility.SetDirty(roster);
            AssetDatabase.SaveAssets();

            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != GreyboxBuilder.ScenePath)
                scene = EditorSceneManager.OpenScene(GreyboxBuilder.ScenePath, OpenSceneMode.Single);

            var old = GameObject.Find(k_SalesRoot);
            if (old != null)
                Object.DestroyImmediate(old);
            var root = new GameObject(k_SalesRoot).transform;

            var spots = BuildSpots(root);
            BuildDirector(root, settings, roster, spots);
            for (var i = 0; i < roster.Count; i++)
                BuildCustomerNpc(root, roster.Get(i), i);
            SetupPhoneUI();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"{economyReport} Sales set up: {roster.Count} customers, {spots.Length} meeting spots, phone UI.";
        }

        // ------------------------------------------------------------------ data

        static T LoadOrCreate<T>(string path, System.Action<T> initialise) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
                return asset;
            asset = ScriptableObject.CreateInstance<T>();
            initialise(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static List<CustomerDefinition> CreateCustomers(ProductDefinition eggs, ProductDefinition milk)
        {
            if (!AssetDatabase.IsValidFolder(k_CustomerFolder))
                AssetDatabase.CreateFolder(k_DataFolder, "Customers");

            CustomerDefinition Make(string file, System.Action<CustomerDefinition> init) =>
                LoadOrCreate($"{k_CustomerFolder}/{file}.asset", init);

            var brock = Make("Brock", c =>
            {
                c.Id = "brock"; c.DisplayName = "Brock"; c.Color = new Color(0.95f, 0.55f, 0.15f);
                c.Bio = "Gym bro. Calls every meal 'a feast for the gains'. Has never skipped leg day. Has never been to leg day.";
                c.WantedProducts = new List<ProductDefinition> { eggs, milk }; c.MinQuantity = 1; c.MaxQuantity = 3; c.BudgetPerOrder = 70;
                c.Paranoia = 0.15f; c.HaggleTolerance = 0.7f; c.HomePosition = new Vector3(-6f, 0f, 40f); c.KnownAtStart = true;
                c.OrderLines = new[]
                {
                    "BRO. Need {amount}. ${price}. {spot}, {time}. Let's GROW.",
                    "Bulk season. {amount} for ${price}? {spot}, {time}. Don't tell my mum.",
                };
                c.ThanksLine = "Gains secured. You're a legend, bro.";
                c.AnnoyedLine = "Bro. I waited. My pump is GONE.";
                c.LateLine = "Late, bro. I did forty push-ups while I waited.";
                c.SpookedLine = "Bro, someone's watching. Abort. ABORT.";
            });
            var kevin = Make("Kevin", c =>
            {
                c.Id = "kevin"; c.DisplayName = "Kevin"; c.Color = new Color(0.2f, 0.75f, 0.7f);
                c.Bio = "Second-year philosophy student bulking for a summer beach body. It is November.";
                c.WantedProducts = new List<ProductDefinition> { eggs, milk }; c.MinQuantity = 1; c.MaxQuantity = 2; c.BudgetPerOrder = 30;
                c.Paranoia = 0.4f; c.HaggleTolerance = 0.3f; c.HomePosition = new Vector3(-6f, 0f, -45f); c.KnownAtStart = true;
                c.OrderLines = new[]
                {
                    "hey so um. {amount}? i have ${price}. {spot}, {time}?? thx",
                    "is {amount} for ${price} ok. student loan came in. {spot}, {time}",
                };
                c.ThanksLine = "omg thank u. summer kevin will remember this.";
                c.AnnoyedLine = "waited ages. ate a cracker instead. sad.";
                c.LateLine = "u came. late. but u came.";
                c.SpookedLine = "someone's looking. pretending to read Kant. bye.";
            });
            var mildred = Make("Mildred", c =>
            {
                c.Id = "mildred"; c.DisplayName = "Granny Mildred"; c.Color = new Color(0.65f, 0.45f, 0.85f);
                c.Bio = "82, aqua-aerobics champion. Her doctor said 'more protein'. The Ministry said 'more kale'. She sided with the doctor.";
                c.WantedProducts = new List<ProductDefinition> { milk, eggs }; c.MinQuantity = 1; c.MaxQuantity = 3; c.BudgetPerOrder = 45;
                c.Paranoia = 0.2f; c.HaggleTolerance = 0.5f; c.HomePosition = new Vector3(6f, 0f, 45f); c.KnownAtStart = true;
                c.OrderLines = new[]
                {
                    "Hello dear, it's Mildred. {amount} please, ${price}. {spot}, {time}. I'll bring biscuits.",
                    "Mildred again. My biceps need {amount}. ${price}. {spot}, {time}.",
                };
                c.ThanksLine = "Lovely. You're a good egg. Literally.";
                c.AnnoyedLine = "I waited in the cold, dear. I'm 82.";
                c.LateLine = "Fashionably late. My late husband was the same.";
                c.SpookedLine = "There's a nosy one about. Another time, dear.";
            });
            var dolores = Make("Dolores", c =>
            {
                c.Id = "dolores"; c.DisplayName = "Dolores"; c.Color = new Color(0.4f, 0.5f, 0.65f);
                c.Bio = "Night-shift worker at the Ministry Kale Processing Plant. Has seen things. Mostly kale.";
                c.WantedProducts = new List<ProductDefinition> { milk, eggs }; c.MinQuantity = 2; c.MaxQuantity = 3; c.BudgetPerOrder = 50;
                c.Paranoia = 0.5f; c.HaggleTolerance = 0.4f; c.HomePosition = new Vector3(-20f, 0f, -30f);
                c.OrderLines = new[]
                {
                    "Shift starts soon. {amount}, ${price}. {spot}, {time}. Quietly.",
                    "Just woke up. It's dark somewhere. {amount}, ${price}. {spot}, {time}.",
                };
                c.IntroLine = "{referrer} said you're discreet. I need protein that isn't green.";
                c.ThanksLine = "Good. Now I can survive another night of kale.";
                c.AnnoyedLine = "Missed you. Ate a kale bar. Never again.";
                c.SpookedLine = "Eyes on us. I'm going back to bed.";
            });
            var priya = Make("Priya", c =>
            {
                c.Id = "priya"; c.DisplayName = "Priya"; c.Color = new Color(0.95f, 0.85f, 0.2f);
                c.Bio = "Officially a librarian. Unofficially the fastest 100 metres in the district. Nobody must know.";
                c.WantedProducts = new List<ProductDefinition> { eggs }; c.MinQuantity = 2; c.MaxQuantity = 4; c.BudgetPerOrder = 70;
                c.Paranoia = 0.6f; c.HaggleTolerance = 0.6f; c.HomePosition = new Vector3(20f, 0f, 30f);
                c.OrderLines = new[]
                {
                    "Training at dawn. {amount}, ${price}. {spot}, {time}. Shh.",
                    "Overdue: {amount}. Fine: ${price}. Return to {spot}, {time}.",
                };
                c.IntroLine = "{referrer} vouched for you. I train at 5 a.m. I need eggs. Lots.";
                c.ThanksLine = "Personal best incoming. Thank you.";
                c.AnnoyedLine = "I ran there and back twice. You never came.";
                c.SpookedLine = "Someone's watching. I'm out of here. Fast.";
            });
            var gary = Make("Gary", c =>
            {
                c.Id = "gary"; c.DisplayName = "Officer Gary (off duty)"; c.Color = new Color(0.2f, 0.25f, 0.55f);
                c.Bio = "Enforces the protein ban nine to five. After five he just really wants an omelette.";
                c.WantedProducts = new List<ProductDefinition> { eggs, milk }; c.MinQuantity = 1; c.MaxQuantity = 3; c.BudgetPerOrder = 55;
                c.Paranoia = 0.9f; c.HaggleTolerance = 0.2f; c.HomePosition = new Vector3(-45f, 0f, 20f);
                c.OrderLines = new[]
                {
                    "This is a civilian request. {amount}. ${price}. {spot}, {time}. Delete this text.",
                    "Off duty. Hungry. {amount}, ${price}. {spot}, {time}. You didn't hear this from me.",
                };
                c.IntroLine = "{referrer} says you can keep a secret. So can I. Mostly. Eggs?";
                c.ThanksLine = "Pleasure, citizen. Carry on. Quietly.";
                c.AnnoyedLine = "I stood in an alley for an hour. In my own district. Embarrassing.";
                c.LateLine = "Late. I'd write you up, but I'm off duty.";
                c.SpookedLine = "Colleague nearby. I was never here. Neither were you.";
            });
            var terry = Make("Terry", c =>
            {
                c.Id = "terry"; c.DisplayName = "Terry"; c.Color = new Color(0.35f, 0.75f, 0.35f);
                c.Bio = "Nervous dad. Coaches the under-9s football team. They keep losing to the vegan academy.";
                c.WantedProducts = new List<ProductDefinition> { milk }; c.MinQuantity = 2; c.MaxQuantity = 4; c.BudgetPerOrder = 50;
                c.Paranoia = 0.75f; c.HaggleTolerance = 0.3f; c.HomePosition = new Vector3(45f, 0f, -20f);
                c.OrderLines = new[]
                {
                    "Hi! It's Terry! Sorry! {amount}? ${price}? {spot}, {time}? Sorry!",
                    "Big match Saturday. {amount}, ${price}. {spot}, {time}. Is this illegal? Don't answer.",
                };
                c.IntroLine = "Hi! {referrer} gave me your number! Is this... the milk person? Sorry. Hi.";
                c.ThanksLine = "Thank you! The kids will never know. Probably.";
                c.AnnoyedLine = "I waited! Then I panicked and went home. Sorry. Not sorry. Sorry.";
                c.SpookedLine = "Someone saw me. I'm sweating. I'm leaving. Sorry!";
            });
            var serenity = Make("Serenity", c =>
            {
                c.Id = "serenity"; c.DisplayName = "Serenity"; c.Color = new Color(0.95f, 0.5f, 0.7f);
                c.Bio = "Teaches 'Mindful Lentil Flow' every morning. Keeps a protein shaker hidden in her singing bowl.";
                c.WantedProducts = new List<ProductDefinition> { milk, eggs }; c.MinQuantity = 1; c.MaxQuantity = 3; c.BudgetPerOrder = 60;
                c.Paranoia = 0.35f; c.HaggleTolerance = 0.8f; c.HomePosition = new Vector3(-6f, 0f, 0f);
                c.OrderLines = new[]
                {
                    "Namaste. The universe asks for {amount}. It offers ${price}. {spot}, {time}.",
                    "Breathe in, {amount}. Breathe out, ${price}. {spot}, {time}.",
                };
                c.IntroLine = "Namaste. {referrer} says you have... the forbidden smoothie ingredients.";
                c.ThanksLine = "My chakras are aligned. And my glutes.";
                c.AnnoyedLine = "I waited mindfully. Then less mindfully.";
                c.SpookedLine = "Bad energy over there. I'll float away now.";
            });

            AddReferral(brock, priya, 30);
            AddReferral(brock, gary, 60);
            AddReferral(mildred, terry, 30);
            AddReferral(mildred, serenity, 60);
            AddReferral(kevin, dolores, 30);
            var customers = new List<CustomerDefinition> { brock, kevin, mildred, dolores, priya, gary, terry, serenity };
            customers.AddRange(MoreCustomersBuilder.Create());
            return customers;
        }

        internal static void AddReferral(CustomerDefinition from, CustomerDefinition to, int threshold)
        {
            if (from.Referrals.Exists(r => r.Customer == to))
                return;
            from.Referrals.Add(new CustomerReferral { Customer = to, LoyaltyThreshold = threshold });
            EditorUtility.SetDirty(from);
        }

        static void EnsureTag(string tag)
        {
            var manager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var tags = manager.FindProperty("tags");
            for (var i = 0; i < tags.arraySize; i++)
            {
                if (tags.GetArrayElementAtIndex(i).stringValue == tag)
                    return;
            }
            tags.InsertArrayElementAtIndex(tags.arraySize);
            tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
            manager.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------ scene

        static MeetingSpot[] BuildSpots(Transform root)
        {
            var group = new GameObject("MeetingSpots").transform;
            group.SetParent(root, false);
            var crate = AssetDatabase.LoadAssetAtPath<Material>($"{k_ArtFolder}/GB_Crate.mat");
            var accent = AssetDatabase.LoadAssetAtPath<Material>($"{k_ArtFolder}/GB_Accent.mat");
            var spots = new List<MeetingSpot>();
            foreach (var (name, position, prop) in k_Spots)
            {
                var go = new GameObject($"Spot_{name}");
                go.transform.SetParent(group, false);
                go.transform.position = position;
                var spot = go.AddComponent<MeetingSpot>();
                var so = new SerializedObject(spot);
                so.FindProperty("m_DisplayName").stringValue = name;
                so.ApplyModifiedPropertiesWithoutUndo();

                // A prop against the alley wall so the place reads at a glance.
                switch (prop)
                {
                    case "bins":
                        Prop(go.transform, new Vector3(1.4f, 0.6f, 1.5f), new Vector3(1f, 1.2f, 0.8f), accent);
                        Prop(go.transform, new Vector3(1.4f, 0.6f, 0.4f), new Vector3(1f, 1.2f, 0.8f), accent);
                        break;
                    case "vending":
                        Prop(go.transform, new Vector3(1.5f, 1f, 0f), new Vector3(0.8f, 2f, 1.1f), crate)
                            .transform.rotation = Quaternion.Euler(0f, 0f, -8f);
                        break;
                    default:
                        Prop(go.transform, new Vector3(1.4f, 0.4f, 0.5f), new Vector3(0.9f, 0.8f, 0.9f), crate);
                        Prop(go.transform, new Vector3(1.4f, 1.2f, 0.5f), new Vector3(0.8f, 0.8f, 0.8f), crate);
                        break;
                }
                World.StreetPiece.Dress(go, prop switch
                {
                    "bins" => World.StreetPiece.Kind.BinAlley,
                    "vending" => World.StreetPiece.Kind.Vending,
                    _ => World.StreetPiece.Kind.Laundry
                });
                Label(go.transform, name.ToUpperInvariant(), new Vector3(0f, 2.8f, 0f), 0.028f, new Color(0.6f, 0.95f, 0.35f));
                spots.Add(spot);
            }
            var fountain = GameObject.Find("Greybox/Maple Heights/Fountain");
            if (fountain && fountain.TryGetComponent<MeetingSpot>(out var spotAtFountain)) spots.Add(spotAtFountain);
            var monument = GameObject.Find("Greybox/Crown Park/Golden Broccoli");
            if (monument && monument.TryGetComponent<MeetingSpot>(out var atMonument)) spots.Add(atMonument);
            return spots.ToArray();
        }

        static void BuildDirector(Transform root, SalesSettings settings, CustomerRoster roster, MeetingSpot[] spots)
        {
            var go = new GameObject("SalesDirector");
            go.transform.SetParent(root, false);
            go.AddComponent<NetworkObject>();
            var director = go.AddComponent<SalesDirector>();
            var so = new SerializedObject(director);
            so.FindProperty("m_Settings").objectReferenceValue = settings;
            so.FindProperty("m_Roster").objectReferenceValue = roster;
            var spotsProperty = so.FindProperty("m_Spots");
            spotsProperty.arraySize = spots.Length;
            for (var i = 0; i < spots.Length; i++)
                spotsProperty.GetArrayElementAtIndex(i).objectReferenceValue = spots[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void BuildCustomerNpc(Transform root, CustomerDefinition customer, int index)
        {
            var bodyMaterial = LoadOrCreateMaterial("GB_Customer", Color.white);
            var hatMaterial = LoadOrCreateMaterial("GB_CustomerHat", new Color(0.15f, 0.15f, 0.17f));

            var go = new GameObject($"Customer_{customer.Id}");
            go.transform.SetParent(root, false);
            go.transform.position = customer.HomePosition;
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
            agent.speed = 1.1f;
            agent.angularSpeed = 360f;
            agent.acceleration = 8f;
            agent.stoppingDistance = 0.3f;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            agent.enabled = false; // OnNetworkSpawn turns it on for the host, after the NavMesh has loaded

            var collider = go.AddComponent<CapsuleCollider>();
            collider.center = new Vector3(0f, 0.95f, 0f);
            collider.height = 1.9f;
            collider.radius = 0.4f;

            var body = Part(go.transform, PrimitiveType.Capsule, "Body", new Vector3(0f, 0.9f, 0f), new Vector3(0.7f, 0.9f, 0.7f), bodyMaterial);
            Part(go.transform, PrimitiveType.Cube, "Shades", new Vector3(0f, 1.5f, 0.3f), new Vector3(0.5f, 0.12f, 0.12f), hatMaterial);
            Part(go.transform, PrimitiveType.Cylinder, "Cap", new Vector3(0f, 1.86f, 0f), new Vector3(0.6f, 0.06f, 0.6f), hatMaterial);
            Part(go.transform, PrimitiveType.Cube, "CapBrim", new Vector3(0f, 1.82f, 0.32f), new Vector3(0.45f, 0.03f, 0.25f), hatMaterial);

            var tag = Label(go.transform, customer.DisplayName, new Vector3(0f, 2.3f, 0f), 0.03f, Color.white);
            tag.gameObject.AddComponent<NameTag>();

            var npc = go.AddComponent<CustomerNpc>();
            var so = new SerializedObject(npc);
            so.FindProperty("m_CustomerIndex").intValue = index;
            so.FindProperty("m_NameTag").objectReferenceValue = tag;
            var tinted = so.FindProperty("m_TintedRenderers");
            tinted.arraySize = 1;
            NpcRosterBuilder.Attach(go);
            tinted.GetArrayElementAtIndex(0).objectReferenceValue = body.GetComponent<MeshRenderer>();
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetupPhoneUI()
        {
            var controller = Object.FindAnyObjectByType<PhoneController>(FindObjectsInactive.Include);
            GameObject go;
            if (controller != null)
            {
                go = controller.gameObject;
            }
            else
            {
                go = new GameObject("PhoneUI");
                go.AddComponent<UIDocument>();
                go.AddComponent<PhoneController>();
            }
            var document = go.GetComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(k_PanelSettingsPath);
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(k_PhoneUxmlPath);
            document.sortingOrder = -0.5f; // above the HUD, below the main and pause menus
            EditorUtility.SetDirty(document);
        }

        // ------------------------------------------------------------------ helpers

        static Material LoadOrCreateMaterial(string name, Color color)
        {
            var path = $"{k_ArtFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.2f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static GameObject Part(Transform parent, PrimitiveType type, string name, Vector3 position, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        static GameObject Prop(Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Prop";
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            // Solid for the player (the cube keeps its collider). Customers walk round it.
            var obstacle = go.AddComponent<UnityEngine.AI.NavMeshObstacle>();
            obstacle.shape = UnityEngine.AI.NavMeshObstacleShape.Box;
            obstacle.carving = true;
            return go;
        }

        static TextMesh Label(Transform parent, string text, Vector3 localPosition, float characterSize, Color color)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            var mesh = go.AddComponent<TextMesh>();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            mesh.font = font;
            mesh.fontSize = 48;
            mesh.characterSize = characterSize;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.fontStyle = FontStyle.Bold;
            mesh.color = color;
            mesh.text = text;
            var worldText = AssetDatabase.LoadAssetAtPath<Material>(k_WorldTextMaterialPath);
            go.GetComponent<MeshRenderer>().sharedMaterial = worldText != null ? worldText : font.material;
            if (go.GetComponent<NameTag>() == null && parent.GetComponent<MeetingSpot>() != null)
                go.AddComponent<NameTag>();
            return mesh;
        }
    }
}
