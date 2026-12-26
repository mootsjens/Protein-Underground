using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Gains;
using ProteinUnderground.Law;
using ProteinUnderground.Player;
using ProteinUnderground.Regime;
using ProteinUnderground.UI;
using ProteinUnderground.World;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UIElements;

namespace ProteinUnderground.Editor
{
    /// <summary>
    /// Milestone 7 setup: the regime settings and six decrees, muscle settings (all created once, then left to
    /// the designer), the RegimeDirector, a decree-only officer, the crate-bench gym in the garage, reactive
    /// billboards and the Ministry TV in the square, street lamps, day-night lighting and the regime UI
    /// (muscle HUD and Minister Thyme's broadcast). Runs the milestone 6 setup first. Safe to run again.
    /// </summary>
    public static class RegimeSetupBuilder
    {
        const string k_DataFolder = "Assets/_Project/Data";
        const string k_RegimeFolder = "Assets/_Project/Data/Regime";
        const string k_PanelSettingsPath = "Assets/_Project/UI/GamePanelSettings.asset";
        const string k_RegimeUxmlPath = "Assets/_Project/UI/Regime.uxml";
        const string k_Root = "Regime";

        [MenuItem("Protein Underground/Set Up Regime and Gains (Milestone 7)", priority = 6)]
        public static void SetupMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            Debug.Log(Setup());
        }

        public static string Setup()
        {
            var dayReport = DaySetupBuilder.Setup();

            var eggs = AssetDatabase.LoadAssetAtPath<ProductDefinition>($"{k_DataFolder}/Eggs.asset");
            var milk = AssetDatabase.LoadAssetAtPath<ProductDefinition>($"{k_DataFolder}/Milk.asset");
            var tofu = AssetDatabase.LoadAssetAtPath<CoverDefinition>($"{k_DataFolder}/Law/Cover_TofuBox.asset");
            if (!AssetDatabase.IsValidFolder(k_RegimeFolder))
                AssetDatabase.CreateFolder(k_DataFolder, "Regime");
            var decrees = CreateDecrees(eggs, milk, tofu);
            decrees = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Concat(decrees, CreateMoreDecrees(eggs,
                AssetDatabase.LoadAssetAtPath<ProductDefinition>($"{k_DataFolder}/Whey.asset"), new[]
                {
                    AssetDatabase.LoadAssetAtPath<CoverDefinition>($"{k_DataFolder}/Law/Cover_KaleBag.asset"),
                    AssetDatabase.LoadAssetAtPath<CoverDefinition>($"{k_DataFolder}/Law/Cover_OatMilkCarton.asset"),
                    tofu,
                })));
            var settings = HeatSetupBuilder.LoadOrCreate<RegimeSettings>($"{k_RegimeFolder}/RegimeSettings.asset", s =>
            {
                s.Decrees = new List<DecreeDefinition>(decrees);
            });
            // Settings made before a decree existed: add the decrees they are missing, keeping their order.
            var added = false;
            foreach (var decree in decrees)
            {
                if (decree != null && !settings.Decrees.Contains(decree))
                {
                    settings.Decrees.Add(decree);
                    added = true;
                }
            }
            if (added)
                EditorUtility.SetDirty(settings);
            var muscle = HeatSetupBuilder.LoadOrCreate<MuscleSettings>($"{k_DataFolder}/MuscleSettings.asset", s =>
            {
                s.ConsumeGains = new List<ConsumeGain>
                {
                    new ConsumeGain { Product = eggs, Gain = 1.5f, Verb = "eat 1 egg" },
                    new ConsumeGain { Product = milk, Gain = 1f, Verb = "drink 1 milk" },
                };
            });
            AssetDatabase.SaveAssets();

            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != GreyboxBuilder.ScenePath)
                scene = EditorSceneManager.OpenScene(GreyboxBuilder.ScenePath, OpenSceneMode.Single);

            var old = GameObject.Find(k_Root);
            if (old != null)
                Object.DestroyImmediate(old);
            var root = new GameObject(k_Root).transform;

            var directorGo = new GameObject("RegimeDirector");
            directorGo.transform.SetParent(root, false);
            directorGo.AddComponent<NetworkObject>();
            var director = directorGo.AddComponent<RegimeDirector>();
            var so = new SerializedObject(director);
            so.FindProperty("m_Settings").objectReferenceValue = settings;
            so.ApplyModifiedPropertiesWithoutUndo();

            var configGo = new GameObject("MuscleConfig");
            configGo.transform.SetParent(root, false);
            var config = configGo.AddComponent<MuscleConfig>();
            var configSo = new SerializedObject(config);
            configSo.FindProperty("m_Settings").objectReferenceValue = muscle;
            configSo.ApplyModifiedPropertiesWithoutUndo();

            BuildDecreeOfficer(root);
            BuildGym(root);
            var displays = SetupBillboards();
            BuildMinistryTv(root);
            var lighting = BuildLighting(root);
            SetupRegimeUI(root);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"{dayReport} Regime set up: {decrees.Length} decrees, decree officer, garage gym, {displays} billboards + Ministry TV, " +
                   $"{lighting} street lamps, day-night lighting, regime UI.";
        }

        // ------------------------------------------------------------------ data

        static DecreeDefinition[] CreateDecrees(ProductDefinition eggs, ProductDefinition milk, CoverDefinition tofu)
        {
            return new[]
            {
                Decree("hen_registration", "Hen Registration Act", d =>
                {
                    d.BroadcastText = "Every hen in the district must now be registered, photographed and asked about her intentions. " +
                                      "Unregistered eggs are a gateway breakfast.";
                    d.PosterSlogan = "A REGISTERED HEN\nIS A HAPPY HEN";
                    d.Trigger = DecreeTrigger.ProductSold; d.TriggerProduct = eggs; d.WeightPerTriggerEvent = 0.12f;
                    d.ProductEffects.Add(new ProductDecreeEffect { Product = eggs, BuyPriceMultiplier = 1.5f, DailyLimitChange = -1 });
                    d.CoverEffects.Add(new CoverDecreeEffect { Cover = tofu, FlagPerUseMultiplier = 1.6f });
                }),
                Decree("dairy_danger", "Dairy Danger Directive", d =>
                {
                    d.BroadcastText = "Milk has been reclassified as a liquid of concern. Officers will now sniff all cartons, " +
                                      "bottles and suspiciously creamy moustaches.";
                    d.PosterSlogan = "GOT MILK?\nGOT ARRESTED.";
                    d.Trigger = DecreeTrigger.ProductSold; d.TriggerProduct = milk; d.WeightPerTriggerEvent = 0.12f;
                    d.ProductEffects.Add(new ProductDecreeEffect { Product = milk, SearchMultiplier = 1.6f });
                }),
                Decree("early_curfew", "Early Curfew Order", d =>
                {
                    d.BroadcastText = "Too many citizens have been seen enjoying the evening. Enjoyment now ends at eight o'clock sharp. " +
                                      "Go home. Eat a radish. Think about what you did.";
                    d.PosterSlogan = "THE NIGHT IS\nFOR SLEEPING";
                    d.Trigger = DecreeTrigger.CurfewBreaks; d.WeightPerTriggerEvent = 1f;
                    d.CurfewHour = 20f;
                }),
                Decree("kale_watch", "Neighbourhood Kale Watch", d =>
                {
                    d.BroadcastText = "Someone in this district is doing deals. Many deals. Officer Turnip has volunteered " +
                                      "to walk the streets, mostly because he lost a bet.";
                    d.PosterSlogan = "KALE IS WATCHING.\nKALE IS ALWAYS WATCHING.";
                    d.Trigger = DecreeTrigger.DealsDone; d.WeightPerTriggerEvent = 0.25f;
                    d.ExtraOfficers = 1;
                }),
                Decree("blender_licensing", "Blender Licensing Law", d =>
                {
                    d.BroadcastText = "Blenders are dual-use equipment: today a smoothie, tomorrow a protein shake. " +
                                      "All packing, wrapping and blending now requires a licence, payable per use.";
                    d.PosterSlogan = "LICENSED BLENDING\nIS SAFE BLENDING";
                    d.Trigger = DecreeTrigger.CoversPacked; d.WeightPerTriggerEvent = 0.35f;
                    d.PackFeePerStack = 3;
                }),
                Decree("smile_mondays", "Mandatory Smile Mondays", d =>
                {
                    d.BroadcastText = "Morale is mandatory. Officers will now smile at all citizens, even the suspicious ones. " +
                                      "Especially the suspicious ones. Smiling is not optional.";
                    d.PosterSlogan = "SMILE!\nIT'S THE LAW.";
                    d.Trigger = DecreeTrigger.None; d.BaseWeight = 1.2f; d.WeightPerTriggerEvent = 0f;
                    d.SuspicionMultiplier = 0.75f; d.FineMultiplier = 0.8f;
                }),
            };
        }

        /// <summary>0.1.33: five more decrees, all with effects decrees already had. (Street events live in the regime settings.)</summary>
        static DecreeDefinition[] CreateMoreDecrees(ProductDefinition eggs, ProductDefinition whey, CoverDefinition[] covers)
        {
            return new[]
            {
                Decree("egg_shape_ordinance", "Egg-Shaped Objects Ordinance", d =>
                {
                    d.BroadcastText = "Eggs have been hiding in plain sight, disguised as other eggs. From today, anything oval will be inspected. " +
                                      "This includes potatoes, pebbles and Officer Turnip's head.";
                    d.PosterSlogan = "IF IT'S OVAL,\nIT'S ILLEGAL.";
                    d.Trigger = DecreeTrigger.ProductSold; d.TriggerProduct = eggs; d.WeightPerTriggerEvent = 0.12f;
                    d.ProductEffects.Add(new ProductDecreeEffect { Product = eggs, SearchMultiplier = 1.7f });
                }),
                Decree("lentil_levy", "Lentil Levy", d =>
                {
                    d.BroadcastText = "Health food is now taxed, to pay for more health food. The Co-op's tofu, oat milk and kale smoothies cost more. You're welcome.";
                    d.PosterSlogan = "PAY FOR\nYOUR GREENS.";
                    d.Trigger = DecreeTrigger.CoversPacked; d.WeightPerTriggerEvent = 0.3f;
                    foreach (var cover in covers)
                        d.CoverEffects.Add(new CoverDecreeEffect { Cover = cover, PriceMultiplier = 1.5f });
                }),
                Decree("informant_bounty", "Citizen Informant Bounty", d =>
                {
                    d.BroadcastText = "Every citizen who reports a deal now receives a coupon for one free lentil. Officers have been told to take " +
                                      "every report seriously. Every. Single. One.";
                    d.PosterSlogan = "SEE SOMETHING? SAY SOMETHING.\nGET A LENTIL.";
                    d.Trigger = DecreeTrigger.DealsDone; d.WeightPerTriggerEvent = 0.25f;
                    d.SuspicionMultiplier = 1.35f;
                }),
                Decree("sleeve_mandate", "Sleeve Mandate", d =>
                {
                    d.BroadcastText = "Visible arms are now indecent. Anyone caught will be fined extra, in proportion to the arms.";
                    d.PosterSlogan = "COVER YOUR BICEPS.\nNOBODY WANTS TO SEE THAT.";
                    d.Trigger = DecreeTrigger.Arrests; d.WeightPerTriggerEvent = 0.8f;
                    d.FineMultiplier = 1.5f;
                }),
                Decree("powder_registry", "Powder Registry", d =>
                {
                    d.BroadcastText = "All powders must now be registered: flour, chalk, talc and anything that makes a man's shirt tight. " +
                                      "Officers will test suspicious bags with their tongues. The dog goes first.";
                    d.PosterSlogan = "UNREGISTERED POWDER\nIS UNREGISTERED DANGER.";
                    d.Trigger = DecreeTrigger.ProductSold; d.TriggerProduct = whey; d.WeightPerTriggerEvent = 0.15f;
                    d.ProductEffects.Add(new ProductDecreeEffect { Product = whey, SearchMultiplier = 1.6f });
                    d.PoliceDogs = 1;
                }),
                Decree("walk_dont_run", "Walk, Don't Run Act", d =>
                {
                    d.BroadcastText = "Running is the body's way of preparing to flee the authorities. From tomorrow, citizens will walk. " +
                                      "Bicycles will be walked too. Officers will judge your pace. A brisk walk is permitted, if it looks sorry.";
                    d.PosterSlogan = "WALK, DON'T RUN.\nRUNNING IS FOR CRIMINALS.";
                    d.Trigger = DecreeTrigger.CurfewBreaks; d.WeightPerTriggerEvent = 0.35f;
                    d.NoRunning = true; d.DurationDays = 2;
                }),
                Decree("assembly_limit", "Assembly Limit", d =>
                {
                    d.BroadcastText = "Groups are where ideas happen, and ideas are where muscles happen. From tomorrow, no more than two people " +
                                      "may stand together in public. Crews of three or more will split up, or be split up. Friends may wave at each other from a safe distance.";
                    d.PosterSlogan = "TWO IS COMPANY.\nTHREE IS A CONSPIRACY.";
                    d.Trigger = DecreeTrigger.DealsDone; d.WeightPerTriggerEvent = 0.15f;
                    d.AssemblyLimit = 2; d.DurationDays = 3;
                }),
                Decree("sniffer_dogs", "Canine Nutrition Act", d =>
                {
                    d.BroadcastText = "Citizens have been hiding things in tofu. Our officers cannot smell the difference, because our officers eat tofu. " +
                                      "Please welcome the Canine Nutrition Unit. The dogs are strictly vegan, and extremely motivated.";
                    d.PosterSlogan = "THE NOSE KNOWS.\nTOFU DOESN'T BARK.";
                    d.Trigger = DecreeTrigger.CoversPacked; d.WeightPerTriggerEvent = 0.3f;
                    d.PoliceDogs = 2; d.DurationDays = 3;
                }),
            };
        }

        static DecreeDefinition Decree(string id, string name, System.Action<DecreeDefinition> initialise) =>
            HeatSetupBuilder.LoadOrCreate<DecreeDefinition>($"{k_RegimeFolder}/Decree_{id}.asset", d =>
            {
                d.Id = id;
                d.DisplayName = name;
                initialise(d);
            });

        // ------------------------------------------------------------------ scene objects

        static void BuildDecreeOfficer(Transform root)
        {
            var officers = new GameObject("DecreeOfficers").transform;
            officers.SetParent(root, false);
            // Off duty at the station unless Neighbourhood Kale Watch is in force; then walks the west side.
            var turnip = HeatSetupBuilder.BuildOfficer(officers, "Officer Turnip", false, false, 0f, GreyboxBuilder.JailStationPoint, new[]
            {
                new Vector3(-3f, 0f, 40f), new Vector3(-3f, 0f, -10f), new Vector3(-3f, 0f, -25f), new Vector3(-40f, 0f, -25f),
                new Vector3(-40f, 0f, 25f), new Vector3(-3f, 0f, 25f),
            });
            var so = new SerializedObject(turnip);
            so.FindProperty("m_DecreeSlot").intValue = 1;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void BuildGym(Transform root)
        {
            var crate = HeatSetupBuilder.LoadOrCreateMaterial("GB_GymCrate", new Color(0.6f, 0.45f, 0.28f));
            var metal = HeatSetupBuilder.LoadOrCreateMaterial("GB_GymMetal", new Color(0.25f, 0.25f, 0.28f));
            var plate = HeatSetupBuilder.LoadOrCreateMaterial("GB_GymPlate", new Color(0.12f, 0.12f, 0.14f));

            // In the garage's south-east corner, clear of the cover crates, fridge and workbench.
            var go = new GameObject("GymBench");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(18.6f, 0f, -4.4f);
            go.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            HeatSetupBuilder.Part(go.transform, PrimitiveType.Cube, "BenchCrate", new Vector3(0f, 0.25f, 0f), new Vector3(0.6f, 0.5f, 1.6f), crate);
            HeatSetupBuilder.Part(go.transform, PrimitiveType.Cube, "RackCrate_L", new Vector3(-0.75f, 0.45f, 0.55f), new Vector3(0.45f, 0.9f, 0.45f), crate);
            HeatSetupBuilder.Part(go.transform, PrimitiveType.Cube, "RackCrate_R", new Vector3(0.75f, 0.45f, 0.55f), new Vector3(0.45f, 0.9f, 0.45f), crate);
            var bar = HeatSetupBuilder.Part(go.transform, PrimitiveType.Cylinder, "Bar", new Vector3(0f, 0.95f, 0.55f), new Vector3(0.05f, 1.05f, 0.05f), metal);
            bar.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            foreach (var x in new[] { -1.05f, 1.05f })
            {
                var weight = HeatSetupBuilder.Part(go.transform, PrimitiveType.Cylinder, "Plate", new Vector3(x, 0.95f, 0.55f), new Vector3(0.42f, 0.04f, 0.42f), plate);
                weight.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
            World.HideoutPiece.Dress(go, World.HideoutPiece.Kind.Gym);
            var solid = go.AddComponent<BoxCollider>();
            solid.center = new Vector3(0f, 0.5f, 0.2f);
            solid.size = new Vector3(2.2f, 1f, 1.9f);
            var obstacle = go.AddComponent<NavMeshObstacle>();
            obstacle.carving = true;
            obstacle.center = solid.center;
            obstacle.size = solid.size;

            // The trigger the interactor looks for: taller than the bench, so looking straight ahead finds it.
            var reachGo = new GameObject("Reach");
            reachGo.transform.SetParent(go.transform, false);
            var reach = reachGo.AddComponent<BoxCollider>();
            reach.isTrigger = true;
            reach.center = new Vector3(0f, 1.3f, 0.2f);
            reach.size = new Vector3(2.6f, 2.6f, 2.3f);
            reachGo.AddComponent<GymBench>();

            HeatSetupBuilder.Label(go.transform, "CRATE GYM\nNO PAIN, NO PROTEIN", new Vector3(0f, 2f, 0.4f), 0.022f, new Color(1f, 0.75f, 0.35f))
                .gameObject.AddComponent<NameTag>();
        }

        static int SetupBillboards()
        {
            var signs = GameObject.Find("Greybox/Signs");
            if (signs == null)
                return 0;
            var slot = 0;
            foreach (Transform board in signs.transform)
            {
                if (!board.name.StartsWith("Billboard_"))
                    continue;
                var text = board.GetComponentInChildren<TextMesh>();
                if (text == null)
                    continue;
                var display = board.gameObject.AddComponent<PropagandaDisplay>();
                var so = new SerializedObject(display);
                HeatSetupBuilder.SetArray(so.FindProperty("m_Texts"), text);
                so.FindProperty("m_Slot").intValue = slot++;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return slot;
        }

        static void BuildMinistryTv(Transform root)
        {
            var metal = HeatSetupBuilder.LoadOrCreateMaterial("GB_GymMetal", new Color(0.25f, 0.25f, 0.28f));
            var frame = HeatSetupBuilder.LoadOrCreateMaterial("GB_TvFrame", new Color(0.12f, 0.16f, 0.12f));
            var screen = HeatSetupBuilder.LoadOrCreateMaterial("GB_TvScreen", new Color(0.12f, 0.32f, 0.16f));

            // On a column in the middle of the Ministry Square crossroads, readable from both directions of the main street.
            var go = new GameObject("MinistryTV");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(0f, 0f, 25f);
            HeatSetupBuilder.Part(go.transform, PrimitiveType.Cylinder, "Column", new Vector3(0f, 2.5f, 0f), new Vector3(0.45f, 2.5f, 0.45f), metal);
            HeatSetupBuilder.Part(go.transform, PrimitiveType.Cube, "Frame", new Vector3(0f, 6.2f, 0f), new Vector3(5.2f, 3f, 0.5f), frame);
            HeatSetupBuilder.Part(go.transform, PrimitiveType.Cube, "Screen", new Vector3(0f, 6.1f, 0f), new Vector3(4.8f, 2.4f, 0.56f), screen);
            var column = go.AddComponent<CapsuleCollider>();
            column.center = new Vector3(0f, 2.5f, 0f);
            column.radius = 0.25f;
            column.height = 5f;
            var obstacle = go.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Capsule;
            obstacle.carving = true;
            obstacle.center = column.center;
            obstacle.radius = 0.3f;
            obstacle.height = 5f;

            var texts = new List<TextMesh>();
            foreach (var yaw in new[] { 0f, 180f })
            {
                var face = new GameObject(yaw == 0f ? "Face_South" : "Face_North").transform;
                face.SetParent(go.transform, false);
                face.localRotation = Quaternion.Euler(0f, yaw, 0f);
                face.localPosition = face.localRotation * new Vector3(0f, 0f, -0.3f);
                HeatSetupBuilder.Label(face, "MINISTRY TV  ● LIVE", new Vector3(0f, 7.3f, 0f), 0.035f, new Color(1f, 0.45f, 0.4f));
                var slogan = HeatSetupBuilder.Label(face, "STAY WEAK.\nSTAY COMPLIANT.", new Vector3(0f, 6.0f, 0f), 0.06f, new Color(0.85f, 1f, 0.75f));
                texts.Add(slogan);
            }
            var display = go.AddComponent<PropagandaDisplay>();
            var so = new SerializedObject(display);
            HeatSetupBuilder.SetArray(so.FindProperty("m_Texts"), texts.ToArray());
            so.FindProperty("m_Slot").intValue = 4;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static int BuildLighting(Transform root)
        {
            var pole = HeatSetupBuilder.LoadOrCreateMaterial("GB_LampPole", new Color(0.2f, 0.22f, 0.2f));
            var bulbOff = HeatSetupBuilder.LoadOrCreateMaterial("GB_LampBulbOff", new Color(0.7f, 0.7f, 0.62f));
            var bulbOn = HeatSetupBuilder.LoadOrCreateMaterial("GB_LampBulbOn", new Color(1f, 0.85f, 0.55f));
            bulbOn.EnableKeyword("_EMISSION");
            bulbOn.SetColor("_EmissionColor", new Color(1f, 0.78f, 0.45f) * 3f);
            bulbOn.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(bulbOn);

            var group = new GameObject("StreetLamps").transform;
            group.SetParent(root, false);
            // Along both sides of the main street and the two cross streets, clear of the billboards.
            var spots = new[]
            {
                new Vector3(-5.8f, 0f, -45f), new Vector3(-5.8f, 0f, -20f), new Vector3(-5.8f, 0f, 10f), new Vector3(-5.8f, 0f, 35f),
                new Vector3(5.8f, 0f, -35f), new Vector3(5.8f, 0f, -5f), new Vector3(5.8f, 0f, 20f), new Vector3(5.8f, 0f, 48f),
                new Vector3(-20f, 0f, 29.8f), new Vector3(-42f, 0f, 29.8f), new Vector3(22f, 0f, 20.2f), new Vector3(44f, 0f, 20.2f),
                new Vector3(-25f, 0f, -20.2f), new Vector3(25f, 0f, -29.8f),
            };
            var lamps = new List<Light>();
            var bulbs = new List<Renderer>();
            for (var i = 0; i < spots.Length; i++)
            {
                var lamp = new GameObject($"StreetLamp_{i}").transform;
                lamp.SetParent(group, false);
                lamp.position = spots[i];
                HeatSetupBuilder.Part(lamp, PrimitiveType.Cylinder, "Pole", new Vector3(0f, 2f, 0f), new Vector3(0.14f, 2f, 0.14f), pole);
                bulbs.Add(HeatSetupBuilder.Part(lamp, PrimitiveType.Sphere, "Bulb", new Vector3(0f, 4.1f, 0f), new Vector3(0.45f, 0.45f, 0.45f), bulbOff)
                    .GetComponent<Renderer>());
                var collider = lamp.gameObject.AddComponent<CapsuleCollider>();
                collider.center = new Vector3(0f, 2f, 0f);
                collider.radius = 0.12f;
                collider.height = 4f;
                var obstacle = lamp.gameObject.AddComponent<NavMeshObstacle>();
                obstacle.shape = NavMeshObstacleShape.Capsule;
                obstacle.carving = true;
                obstacle.center = collider.center;
                obstacle.radius = 0.2f;
                obstacle.height = 4f;
                var lightGo = new GameObject("Light");
                lightGo.transform.SetParent(lamp, false);
                lightGo.transform.localPosition = new Vector3(0f, 3.8f, 0f);
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Point;
                light.range = 14f;
                light.intensity = 6f;
                light.color = new Color(1f, 0.78f, 0.48f);
                light.shadows = LightShadows.None;
                light.enabled = false;
                lamps.Add(light);
            }

            Light sun = null;
            foreach (var candidate in Object.FindObjectsByType<Light>())
                if (candidate.type == LightType.Directional)
                {
                    sun = candidate;
                    break;
                }
            if (sun == null)
            {
                var sunGo = new GameObject("Directional Light");
                sun = sunGo.AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.shadows = LightShadows.Soft;
            }

            var cycleGo = new GameObject("DayNightLighting");
            cycleGo.transform.SetParent(root, false);
            var cycle = cycleGo.AddComponent<DayNightLighting>();
            var so = new SerializedObject(cycle);
            so.FindProperty("m_Sun").objectReferenceValue = sun;
            HeatSetupBuilder.SetArray(so.FindProperty("m_Lamps"), lamps.ToArray());
            HeatSetupBuilder.SetArray(so.FindProperty("m_Bulbs"), bulbs.ToArray());
            so.FindProperty("m_BulbOn").objectReferenceValue = bulbOn;
            so.FindProperty("m_BulbOff").objectReferenceValue = bulbOff;
            so.ApplyModifiedPropertiesWithoutUndo();
            return spots.Length;
        }

        static void SetupRegimeUI(Transform root)
        {
            var go = new GameObject("RegimeUI");
            go.transform.SetParent(root, false);
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(k_PanelSettingsPath);
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(k_RegimeUxmlPath);
            document.sortingOrder = -0.3f; // above the day HUD and summary, below the menus
            go.AddComponent<MuscleHudController>();
            go.AddComponent<BroadcastController>();
        }
    }
}
