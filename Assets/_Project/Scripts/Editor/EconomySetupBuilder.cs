using ProteinUnderground.Economy;
using ProteinUnderground.Player;
using ProteinUnderground.UI;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProteinUnderground.Editor
{
    /// <summary>
    /// Milestone 3 setup: product, settings and vendor data assets (created once, then left to
    /// the designer), the shared GameState, Granny Edda at the farm, the garage fridge and the
    /// gameplay HUD. Safe to run again: data assets keep their tuning, scene objects are rebuilt.
    /// </summary>
    public static class EconomySetupBuilder
    {
        const string k_DataFolder = "Assets/_Project/Data";
        const string k_ArtFolder = "Assets/_Project/Art/Greybox";
        const string k_PanelSettingsPath = "Assets/_Project/UI/GamePanelSettings.asset";
        const string k_GameplayUxmlPath = "Assets/_Project/UI/GameplayUI.uxml";
        const string k_WorldTextMaterialPath = "Assets/_Project/Art/Greybox/GB_WorldText.mat";

        // In the yard between the farmhouse and the barn, facing the gate and the road from town.
        static readonly Vector3 k_EddaPosition = new Vector3(29f, 0f, -143f);
        static readonly Vector3 k_FridgePosition = new Vector3(21.1f, 0f, -0.8f);

        [MenuItem("Protein Underground/Set Up Economy (Milestone 3)", priority = 2)]
        public static void SetupMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            Debug.Log(Setup());
        }

        public static string Setup()
        {
            var eggs = LoadOrCreate<ProductDefinition>("Eggs", p =>
            {
                p.Id = "eggs";
                p.DisplayName = "Eggs";
                p.UnitName = "dozen";
                p.UnitNamePlural = "dozen";
                p.BuyPrice = 4;
                p.BaseSellPrice = 15;
                p.ShelfLifeDays = 5f;
                p.SlotSize = 1;
                p.MaxStack = 4;
                p.UiColor = new Color(0.98f, 0.82f, 0.45f);
            });
            var milk = LoadOrCreate<ProductDefinition>("Milk", p =>
            {
                p.Id = "milk";
                p.DisplayName = "Milk";
                p.UnitName = "litre";
                p.UnitNamePlural = "litres";
                p.UnitTakesOf = true;
                p.BuyPrice = 3;
                p.BaseSellPrice = 12;
                p.ShelfLifeDays = 3f;
                p.SlotSize = 1;
                p.MaxStack = 4;
                p.UiColor = new Color(0.72f, 0.86f, 1f);
            });
            var catalog = LoadOrCreate<ProductCatalog>("ProductCatalog", c => { });
            if (!catalog.Products.Contains(eggs)) catalog.Products.Add(eggs);
            if (!catalog.Products.Contains(milk)) catalog.Products.Add(milk);
            EditorUtility.SetDirty(catalog);

            var settings = LoadOrCreate<GameSettings>("GameSettings", s => { });
            var edda = LoadOrCreate<VendorDefinition>("GrannyEdda", v =>
            {
                v.DisplayName = "Granny Edda";
                v.Offers.Add(new VendorOffer { Product = eggs, BaseDailyLimit = 2, DailyLimitPerTrust = 0.5f, MaxDailyLimit = 12 });
                v.Offers.Add(new VendorOffer { Product = milk, BaseDailyLimit = 4, DailyLimitPerTrust = 1f, MaxDailyLimit = 16 });
                v.StartingTrust = 0;
                v.TrustPerPurchase = 1;
                v.MaxTrust = 20;
                v.GreetingLines = new[]
                {
                    "Eggs? Never heard of them. Here's a dozen. Don't tell the Ministry.",
                    "My hens lay contraband every morning. Disgraceful. Cash only, dear.",
                    "Back again? You're looking skinny, dear. The government would love that.",
                    "The Kale Inspector came by yesterday. I hid the milk in my knitting basket.",
                };
                v.ThanksLines = new[]
                {
                    "Pleasure doing crimes with you.",
                    "Wrap them in a kale leaf. Nobody ever checks the kale.",
                    "Grow big and strong, dear. Just not where anyone can see.",
                };
                v.NotEnoughMoneyLine = "I take cash, not compliments, sweetheart.";
                v.DailyLimitLine = "That's all the girls gave me today. Come back tomorrow, or earn a little more of my trust.";
                v.BackpackFullLine = "Your bag is fuller than a Ministry quota. Empty it first.";
                v.TooFarLine = "Come closer, dear. My ears are older than the regime.";
            });

            // Rebuild the player prefab and networking objects first (adds the backpack and interactor).
            var networkReport = NetworkSetupBuilder.Setup();

            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != GreyboxBuilder.ScenePath)
                scene = EditorSceneManager.OpenScene(GreyboxBuilder.ScenePath, OpenSceneMode.Single);

            SetupGameState(settings, catalog);
            BuildFridge();
            BuildEdda(edda);
            SetupGameplayUI();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"{networkReport} Economy set up: {catalog.Count} products, GameState, Granny Edda, garage fridge, gameplay HUD.";
        }

        // ------------------------------------------------------------------ data

        static T LoadOrCreate<T>(string name, System.Action<T> initialise) where T : ScriptableObject
        {
            var path = $"{k_DataFolder}/{name}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
                return asset;
            asset = ScriptableObject.CreateInstance<T>();
            initialise(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static Material LoadOrCreateMaterial(string name, Color color, float smoothness = 0.2f)
        {
            var path = $"{k_ArtFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        // ------------------------------------------------------------------ scene

        static void SetupGameState(GameSettings settings, ProductCatalog catalog)
        {
            var state = Object.FindAnyObjectByType<GameState>();
            if (state == null)
            {
                var go = new GameObject("GameState");
                go.AddComponent<NetworkObject>();
                state = go.AddComponent<GameState>();
            }
            var so = new SerializedObject(state);
            so.FindProperty("m_Settings").objectReferenceValue = settings;
            so.FindProperty("m_Catalog").objectReferenceValue = catalog;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void BuildFridge()
        {
            DestroyExisting("GarageFridge");
            var white = LoadOrCreateMaterial("GB_Fridge", new Color(0.93f, 0.94f, 0.92f), 0.6f);
            var accent = AssetDatabase.LoadAssetAtPath<Material>($"{k_ArtFolder}/GB_Accent.mat") ?? white;

            var root = new GameObject("GarageFridge");
            root.transform.position = k_FridgePosition;
            root.transform.rotation = Quaternion.Euler(0f, -90f, 0f); // door faces the garage opening (west)
            root.AddComponent<NetworkObject>();
            var collider = root.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 1f, 0f);
            collider.size = new Vector3(1.1f, 2f, 0.9f);

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 1f, 0f);
            body.transform.localScale = new Vector3(1.1f, 2f, 0.9f);
            body.GetComponent<MeshRenderer>().sharedMaterial = white;

            var handle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            handle.name = "Handle";
            Object.DestroyImmediate(handle.GetComponent<Collider>());
            handle.transform.SetParent(root.transform, false);
            handle.transform.localPosition = new Vector3(0.42f, 1.2f, 0.48f);
            handle.transform.localScale = new Vector3(0.06f, 0.6f, 0.06f);
            handle.GetComponent<MeshRenderer>().sharedMaterial = accent;

            var seam = GameObject.CreatePrimitive(PrimitiveType.Cube);
            seam.name = "FreezerSeam";
            Object.DestroyImmediate(seam.GetComponent<Collider>());
            seam.transform.SetParent(root.transform, false);
            seam.transform.localPosition = new Vector3(0f, 1.45f, 0.455f);
            seam.transform.localScale = new Vector3(1.08f, 0.03f, 0.01f);
            seam.GetComponent<MeshRenderer>().sharedMaterial = accent;

            CreateLabel(root.transform, "\"DEFINITELY JUST TOFU\"", new Vector3(0f, 2.25f, 0f), 0.022f, billboard: false,
                localRotation: Quaternion.Euler(0f, 180f, 0f), color: new Color(0.95f, 0.85f, 0.3f));

            var container = root.AddComponent<InventoryContainer>();
            var so = new SerializedObject(container);
            so.FindProperty("m_Kind").enumValueIndex = (int)ContainerKind.Fridge;
            so.FindProperty("m_DisplayName").stringValue = "Garage Fridge";
            so.ApplyModifiedPropertiesWithoutUndo();
            root.AddComponent<StorageInteractable>();
        }

        static void BuildEdda(VendorDefinition vendor)
        {
            DestroyExisting("GrannyEdda");
            var cardigan = LoadOrCreateMaterial("GB_EddaCardigan", new Color(0.62f, 0.5f, 0.78f));
            var headscarf = LoadOrCreateMaterial("GB_EddaHeadscarf", new Color(0.86f, 0.2f, 0.25f));
            var skin = LoadOrCreateMaterial("GB_EddaSkin", new Color(0.96f, 0.8f, 0.68f));
            var apron = LoadOrCreateMaterial("GB_EddaApron", new Color(0.97f, 0.95f, 0.85f));

            var root = new GameObject("GrannyEdda");
            root.transform.position = k_EddaPosition;
            root.transform.rotation = Quaternion.identity; // faces north, towards the farm gate
            root.AddComponent<NetworkObject>();
            var collider = root.AddComponent<CapsuleCollider>();
            // Taller than she looks, so a straight-ahead look at eye height still finds her.
            collider.center = new Vector3(0f, 0.95f, 0f);
            collider.height = 1.9f;
            collider.radius = 0.45f;

            Part(root.transform, PrimitiveType.Capsule, "Body", new Vector3(0f, 0.7f, 0f), new Vector3(0.75f, 0.7f, 0.75f), cardigan);
            Part(root.transform, PrimitiveType.Cube, "Apron", new Vector3(0f, 0.55f, 0.3f), new Vector3(0.5f, 0.7f, 0.12f), apron);
            Part(root.transform, PrimitiveType.Sphere, "Head", new Vector3(0f, 1.5f, 0f), new Vector3(0.42f, 0.42f, 0.42f), skin);
            Part(root.transform, PrimitiveType.Sphere, "Headscarf", new Vector3(0f, 1.6f, -0.07f), new Vector3(0.48f, 0.34f, 0.46f), headscarf);
            Part(root.transform, PrimitiveType.Cube, "ScarfKnot", new Vector3(0f, 1.32f, -0.2f), new Vector3(0.16f, 0.12f, 0.1f), headscarf);
            Part(root.transform, PrimitiveType.Cube, "Glasses", new Vector3(0f, 1.52f, 0.2f), new Vector3(0.3f, 0.06f, 0.03f),
                AssetDatabase.LoadAssetAtPath<Material>($"{k_ArtFolder}/GB_Accent.mat") ?? skin);

            var tag = CreateLabel(root.transform, vendor.DisplayName, new Vector3(0f, 2.05f, 0f), 0.03f, billboard: true,
                localRotation: Quaternion.identity, color: Color.white);

            var npc = root.AddComponent<VendorNpc>();
            var so = new SerializedObject(npc);
            so.FindProperty("m_Vendor").objectReferenceValue = vendor;
            so.FindProperty("m_NameTag").objectReferenceValue = tag;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetupGameplayUI()
        {
            var controller = Object.FindAnyObjectByType<GameplayUIController>();
            GameObject go;
            if (controller != null)
            {
                go = controller.gameObject;
            }
            else
            {
                go = new GameObject("GameplayUI");
                go.AddComponent<UIDocument>();
                go.AddComponent<GameplayUIController>();
            }
            var document = go.GetComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(k_PanelSettingsPath);
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(k_GameplayUxmlPath);
            document.sortingOrder = -1; // the main and pause menus draw on top
            EditorUtility.SetDirty(document);
        }

        // ------------------------------------------------------------------ helpers

        static void DestroyExisting(string name)
        {
            var existing = GameObject.Find(name);
            if (existing != null)
                Object.DestroyImmediate(existing);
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

        static TextMesh CreateLabel(Transform parent, string text, Vector3 localPosition, float characterSize, bool billboard,
            Quaternion localRotation, Color color)
        {
            var go = new GameObject(billboard ? "NameTag" : "Label");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = localRotation;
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
            if (billboard)
                go.AddComponent<NameTag>();
            return mesh;
        }
    }
}
