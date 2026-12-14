using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Powder;
using ProteinUnderground.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProteinUnderground.Editor
{
    /// <summary>
    /// 0.1.28: more additives for the blender. Adds six products: three on a baking shelf at the Green Leaf Co-op, three that turn
    /// up in small amounts at six places around the map (beehives at the farm, old gym lockers, mossy drains). Rebuilds only its own
    /// shelf and spots. Safe to run again.
    /// </summary>
    public static class AdditivesSetupBuilder
    {
        const string k_Data = "Assets/_Project/Data";
        const string k_Folder = k_Data + "/Powder";
        const string k_Root = "AdditiveSpots";
        const string k_Shelf = "BakingShelf";

        // Only add at the end: saves store the position. Each is moved to the nearest free ground.
        static readonly (int extra, Vector3 near, string where)[] k_Spots =
        {
            (4, new Vector3(13f, 0f, -167f), "the hive in the corner of Edda's yard"),
            (4, new Vector3(47f, 0f, -167f), "the hive behind the hen coop"),
            (5, new Vector3(73f, 0f, 26f), "the locker at the old rail yard"),
            (5, new Vector3(-32f, 0f, 14f), "the locker in the west alley"),
            (6, new Vector3(32f, 0f, 44f), "the drain in the alley behind the co-op"),
            (6, new Vector3(-32f, 0f, -44f), "the drain in the south-west alley"),
        };

        [MenuItem("Protein Underground/Add More Additives (0.1.28)", priority = 26)]
        public static void SetupMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            Debug.Log(Setup());
        }

        /// <summary>For batch mode (-executeMethod): opens the game scene, runs the setup and fails the run if it didn't work.</summary>
        public static void SetupBatch()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Burrows.unity");
            var result = Setup();
            Debug.Log(result);
            if (result.Contains("failed"))
                EditorApplication.Exit(1);
        }

        public static string Setup()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ProductCatalog>($"{k_Data}/ProductCatalog.asset");
            var settings = AssetDatabase.LoadAssetAtPath<BlendSettings>($"{k_Folder}/BlendSettings.asset");
            var director = Object.FindAnyObjectByType<BlendDirector>();
            var till = Object.FindAnyObjectByType<Law.GroceryStall>();
            if (catalog == null || settings == null || settings.Dust == null || director == null || till == null)
                return "Additives setup failed: run the 0.1.27 Pump Dust setup first (blender, co-op or data missing).";

            // --- the six additives, in the order stacks and saves refer to them.
            settings.Additives = new[]
            {
                new BlendAdditive
                {
                    Product = Product(catalog, "BeetrootPowder", "beetroot_powder", "Beetroot Powder", "scoop", "scoops", 3, new Color(0.6f, 0.1f, 0.3f)),
                    Line = "Looks like a vegan pre-workout: 30% less heat per deal. Tastes like soil: -8 grade.",
                    InStore = true, GradeChange = -8, HeatMultiplier = 0.7f,
                },
                new BlendAdditive
                {
                    Product = Product(catalog, "Cinnamon", "cinnamon", "Cinnamon", "stick", "sticks", 3, new Color(0.65f, 0.35f, 0.15f)),
                    Line = "Tastes like a holiday that's still legal: customers pay 10% more.",
                    InStore = true, PricePercent = 10,
                },
                new BlendAdditive
                {
                    Product = Product(catalog, "OatFibre", "oat_fibre", "Oat Fibre", "bag", "bags", 2, new Color(0.85f, 0.76f, 0.55f)),
                    Line = "Pure filler: one more unit per batch. People notice: -20 grade.",
                    InStore = true, GradeChange = -20, ExtraUnits = 1,
                },
                new BlendAdditive
                {
                    Product = Product(catalog, "BeePollen", "bee_pollen", "Bee Pollen", "jar", "jars", 0, new Color(1f, 0.8f, 0.2f)),
                    Line = "Edda's bees work harder than you: +25 grade.",
                    GradeChange = 25,
                },
                new BlendAdditive
                {
                    Product = Product(catalog, "AncientCreatine", "ancient_creatine", "Ancient Creatine Crystals", "pouch", "pouches", 0, new Color(0.75f, 0.9f, 1f)),
                    Line = "From before the ban: the batch is always at least Smooth, and a good deal builds 6 more loyalty.",
                    MinGrade = 70, LoyaltyBonus = 6,
                },
                new BlendAdditive
                {
                    Product = Product(catalog, "GlowMoss", "glow_moss", "Glow Moss", "clump", "clumps", 0, new Color(0.45f, 1f, 0.55f)),
                    Line = "Nobody can look at it for long: half the heat per deal. It glows through the packaging: searches find it more often.",
                    HeatMultiplier = 0.5f, SearchFactor = 0.7f,
                },
            };
            EditorUtility.SetDirty(catalog);
            EditorUtility.SetDirty(settings);

            // --- the scene: the shelf, the spots, and both hooked into the blender's director.
            var stalls = BuildShelf(FindShop(till), settings);
            var report = new List<string>();
            var spots = BuildSpots(settings, report);
            var so = new SerializedObject(director);
            HeatSetupBuilder.SetArray(so.FindProperty("m_AdditiveStalls"), stalls);
            HeatSetupBuilder.SetArray(so.FindProperty("m_FindSpots"), spots);
            so.ApplyModifiedPropertiesWithoutUndo();

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"Additives: {settings.Additives.Length} products (catalog now {catalog.Count}), {stalls.Length} on the co-op's baking shelf, " +
                   $"{spots.Length} places to find the rest: {string.Join("; ", report)}.";
        }

        static ProductDefinition Product(ProductCatalog catalog, string asset, string id, string name, string unit, string units, int price, Color color)
        {
            var product = HeatSetupBuilder.LoadOrCreate<ProductDefinition>($"{k_Folder}/{asset}.asset", p =>
            {
                p.Id = id;
                p.DisplayName = name;
                p.UnitName = unit;
                p.UnitNamePlural = units;
                p.UnitTakesOf = true;
                p.BuyPrice = price;
                p.BaseSellPrice = 0; // never sold as it is: it goes in a batch
                p.ShelfLifeDays = 10000f;
                p.SlotSize = 1;
                p.MaxStack = 8;
                p.IsContraband = false;
                p.HeatWeight = 0f;
                p.UiColor = color;
            });
            if (!catalog.Products.Contains(product))
                catalog.Products.Add(product);
            return product;
        }

        // ------------------------------------------------------------------ the co-op

        /// <summary>The shop itself: the displays stand directly under it.</summary>
        static Transform FindShop(Law.GroceryStall stall) => stall.transform.parent.parent;

        static Object[] BuildShelf(Transform shop, BlendSettings settings)
        {
            var old = shop.Find(k_Shelf);
            if (old != null)
                Object.DestroyImmediate(old.gameObject);
            var wood = HeatSetupBuilder.LoadOrCreateMaterial("GB_CoopWood", new Color(0.55f, 0.4f, 0.25f));
            var shelf = new GameObject(k_Shelf).transform;
            shelf.SetParent(shop, false);
            shelf.localPosition = new Vector3(0.05f, 0f, 0.8f); // between the oat milk and the kale smoothies
            HeatSetupBuilder.Part(shelf, PrimitiveType.Cube, "Table", new Vector3(0f, 0.45f, 0f), new Vector3(1.5f, 0.9f, 0.5f), wood).AddComponent<BoxCollider>();
            var sign = HeatSetupBuilder.Label(shelf, "BAKING AISLE\nBake responsibly.", new Vector3(0f, 1.6f, 0.1f), 0.012f, Color.white);
            sign.gameObject.AddComponent<NameTag>();

            var stalls = new List<Object>();
            for (var i = 0; i < settings.Additives.Length; i++)
            {
                var additive = settings.Additives[i];
                if (!additive.InStore)
                    continue;
                var go = new GameObject($"Jar_{additive.Product.Id}");
                go.transform.SetParent(shelf, false);
                go.transform.localPosition = new Vector3(-0.5f + stalls.Count * 0.5f, 0.9f, 0f);
                var material = HeatSetupBuilder.LoadOrCreateMaterial($"GB_{additive.Product.Id}", additive.Product.UiColor);
                HeatSetupBuilder.Part(go.transform, PrimitiveType.Cylinder, "Jar", new Vector3(0f, 0.16f, 0f), new Vector3(0.24f, 0.16f, 0.24f), material);
                HeatSetupBuilder.Part(go.transform, PrimitiveType.Cylinder, "Lid", new Vector3(0f, 0.34f, 0f), new Vector3(0.26f, 0.02f, 0.26f), wood);
                var reach = go.AddComponent<BoxCollider>();
                reach.isTrigger = true;
                reach.center = new Vector3(0f, 0.1f, 0.1f);
                reach.size = new Vector3(0.5f, 0.7f, 0.75f);
                var so = new SerializedObject(go.AddComponent<AdditiveStall>());
                so.FindProperty("m_Extra").intValue = i + 1;
                so.ApplyModifiedPropertiesWithoutUndo();
                while (stalls.Count < i)
                    stalls.Add(null);
                stalls.Add(go.transform);
            }
            return stalls.ToArray();
        }

        // ------------------------------------------------------------------ the finds

        static Object[] BuildSpots(BlendSettings settings, List<string> report)
        {
            var old = GameObject.Find(k_Root);
            if (old != null)
                Object.DestroyImmediate(old);
            Physics.SyncTransforms();
            var root = new GameObject(k_Root).transform;
            var spots = new Object[k_Spots.Length];
            for (var i = 0; i < k_Spots.Length; i++)
            {
                var (extra, near, where) = k_Spots[i];
                var at = FreeGround(near);
                var go = new GameObject($"Find_{settings.Additives[extra - 1].Product.Id}_{i}");
                go.transform.SetParent(root, false);
                go.transform.position = at;
                var glow = Glowing($"GB_Find_{settings.Additives[extra - 1].Product.Id}", settings.Additives[extra - 1].Product.UiColor);
                var goods = new GameObject("Goods").transform;
                goods.SetParent(go.transform, false);
                float top;
                if (extra == 4)
                    top = Hive(go.transform, goods, glow);
                else if (extra == 5)
                    top = Locker(go.transform, goods, glow);
                else
                    top = Drain(go.transform, goods, glow);
                var glint = HeatSetupBuilder.Part(goods, PrimitiveType.Cube, "Glint", new Vector3(0f, top + 0.25f, 0f), Vector3.one * 0.08f, glow);
                glint.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
                var reach = go.AddComponent<BoxCollider>();
                reach.isTrigger = true;
                reach.center = new Vector3(0f, 0.7f, 0f);
                reach.size = new Vector3(1.1f, 1.4f, 1.1f);
                var so = new SerializedObject(go.AddComponent<AdditiveSpot>());
                so.FindProperty("m_Extra").intValue = extra;
                so.FindProperty("m_Index").intValue = i;
                so.FindProperty("m_Goods").objectReferenceValue = goods.gameObject;
                so.FindProperty("m_Glint").objectReferenceValue = glint.transform;
                so.FindProperty("m_Reach").objectReferenceValue = reach;
                so.ApplyModifiedPropertiesWithoutUndo();
                spots[i] = go.GetComponent<AdditiveSpot>();
                report.Add($"{where} ({at.x:0.#}, {at.z:0.#})");
            }
            return spots;
        }

        /// <summary>The nearest place to <paramref name="near"/> with ground under it and room to stand next to it.</summary>
        static Vector3 FreeGround(Vector3 near)
        {
            for (var ring = 0; ring <= 16; ring++)
            {
                for (var k = 0; k < (ring == 0 ? 1 : 16); k++)
                {
                    var angle = k * Mathf.PI / 8f;
                    var p = near + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (ring * 0.5f);
                    if (Physics.Raycast(p + Vector3.up * 2f, Vector3.down, out var hit, 3f, ~0, QueryTriggerInteraction.Ignore) && hit.point.y < 0.35f
                        && !Physics.CheckBox(p + Vector3.up * 1.25f, new Vector3(0.9f, 0.8f, 0.9f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                        return new Vector3(p.x, hit.point.y, p.z);
                }
            }
            Debug.LogWarning($"Additives: no free ground near {near}.");
            return near;
        }

        static float Hive(Transform at, Transform goods, Material glow)
        {
            var wood = HeatSetupBuilder.LoadOrCreateMaterial("GB_Hive", new Color(0.93f, 0.86f, 0.65f));
            var dark = HeatSetupBuilder.LoadOrCreateMaterial("GB_HiveDark", new Color(0.35f, 0.25f, 0.15f));
            HeatSetupBuilder.Part(at, PrimitiveType.Cube, "Box", new Vector3(0f, 0.45f, 0f), new Vector3(0.6f, 0.7f, 0.5f), wood).AddComponent<BoxCollider>();
            HeatSetupBuilder.Part(at, PrimitiveType.Cube, "Lid", new Vector3(0f, 0.84f, 0f), new Vector3(0.7f, 0.08f, 0.6f), dark);
            HeatSetupBuilder.Part(at, PrimitiveType.Cube, "Entrance", new Vector3(0f, 0.2f, 0.26f), new Vector3(0.3f, 0.05f, 0.02f), dark);
            HeatSetupBuilder.Part(goods, PrimitiveType.Cylinder, "Pollen", new Vector3(0f, 0.97f, 0f), new Vector3(0.18f, 0.1f, 0.18f), glow);
            return 1.07f;
        }

        static float Locker(Transform at, Transform goods, Material glow)
        {
            var steel = HeatSetupBuilder.LoadOrCreateMaterial("GB_OldLocker", new Color(0.35f, 0.45f, 0.5f));
            var rust = HeatSetupBuilder.LoadOrCreateMaterial("GB_Rust", new Color(0.45f, 0.28f, 0.18f));
            HeatSetupBuilder.Part(at, PrimitiveType.Cube, "Locker", new Vector3(0f, 0.3f, 0f), new Vector3(1f, 0.6f, 0.5f), steel).AddComponent<BoxCollider>();
            var door = HeatSetupBuilder.Part(at, PrimitiveType.Cube, "Door", new Vector3(0f, 0.5f, -0.42f), new Vector3(1f, 0.6f, 0.04f), rust);
            door.transform.localRotation = Quaternion.Euler(50f, 0f, 0f);
            HeatSetupBuilder.Part(goods, PrimitiveType.Cube, "Crystal", new Vector3(-0.1f, 0.7f, 0f), new Vector3(0.12f, 0.22f, 0.12f), glow)
                .transform.localRotation = Quaternion.Euler(10f, 20f, 25f);
            HeatSetupBuilder.Part(goods, PrimitiveType.Cube, "Crystal", new Vector3(0.12f, 0.67f, 0.05f), new Vector3(0.1f, 0.16f, 0.1f), glow)
                .transform.localRotation = Quaternion.Euler(-15f, 40f, -20f);
            return 0.8f;
        }

        static float Drain(Transform at, Transform goods, Material glow)
        {
            var concrete = HeatSetupBuilder.LoadOrCreateMaterial("GB_Drain", new Color(0.45f, 0.46f, 0.45f));
            var grate = HeatSetupBuilder.LoadOrCreateMaterial("GB_DrainGrate", new Color(0.12f, 0.12f, 0.13f));
            HeatSetupBuilder.Part(at, PrimitiveType.Cube, "Kerb", new Vector3(0f, 0.06f, 0f), new Vector3(0.9f, 0.12f, 0.9f), concrete).AddComponent<BoxCollider>();
            HeatSetupBuilder.Part(at, PrimitiveType.Cube, "Grate", new Vector3(0f, 0.125f, 0f), new Vector3(0.6f, 0.02f, 0.6f), grate);
            foreach (var (x, z, size) in new[] { (-0.2f, 0.1f, 0.26f), (0.15f, 0.2f, 0.2f), (0.1f, -0.2f, 0.3f) })
                HeatSetupBuilder.Part(goods, PrimitiveType.Sphere, "Moss", new Vector3(x, 0.14f, z), new Vector3(size, size * 0.5f, size), glow);
            return 0.25f;
        }

        static Material Glowing(string name, Color color)
        {
            var material = HeatSetupBuilder.LoadOrCreateMaterial(name, color);
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            material.SetColor("_EmissionColor", color * 0.9f);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
