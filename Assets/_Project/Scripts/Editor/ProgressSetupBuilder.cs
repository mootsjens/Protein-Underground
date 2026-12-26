using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Player;
using ProteinUnderground.Progress;
using ProteinUnderground.Sales;
using ProteinUnderground.UI;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProteinUnderground.Editor
{
    /// <summary>
    /// 0.1.8 "Expansion": runs the 0.1.7 setup, then adds street rank and reputation, Big Ron's $500 loan (an envelope
    /// in the garage), the upgrade corkboard with five upgrades, sinks, a third (locked) garage packing spot, and whey:
    /// Dmitri's truck at the old rail yard east of the wall, kale smoothie bags as the new cover, and whey for gym types.
    /// </summary>
    public static class ProgressSetupBuilder
    {
        const string k_DataFolder = "Assets/_Project/Data";
        const string k_ProgressFolder = "Assets/_Project/Data/Progress";
        const string k_LawFolder = "Assets/_Project/Data/Law";
        const string k_PanelSettingsPath = "Assets/_Project/UI/GamePanelSettings.asset";
        const string k_UxmlPath = "Assets/_Project/UI/Progress.uxml";
        const string k_Root = "Progress";
        const string k_DmitriRoot = "TruckerDmitri"; // vendors are saved in name order: after GrannyEdda
        const string k_MapRoot = "Map";

        static readonly Vector3 k_DmitriPosition = new Vector3(77.5f, 0f, 41f);
        static readonly Vector3 k_TruckPosition = new Vector3(81.5f, 0f, 45f);

        const string k_LoanTip = "Almost forgot: I lent you $500 to get started. The garage cash is yours, the debt is mine. I want it back by the end of day 7. Pay at my envelope on the garage wall by the noticeboard, bit by bit if you like (E). Pay it off and the upgrade board opens.";
        const string k_RankTip = "Every deal makes your name: on time and neatly packed counts extra, happy customers too. Get known and a trucker called Dmitri will text you. He sells whey. Your phone's RANK tab has your goals.";

        [MenuItem("Protein Underground/Set Up Expansion (0.1.8)", priority = 10)]
        public static void SetupMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            Debug.Log(Setup());
        }

        public static string Setup()
        {
            var kitchenReport = KitchenSetupBuilder.Setup();

            // ---- data
            if (!AssetDatabase.IsValidFolder(k_ProgressFolder))
                AssetDatabase.CreateFolder(k_DataFolder, "Progress");
            var whey = CreateWhey();
            var bag = CreateKaleBagWrapper();
            var cover = CreateKaleCover(whey, bag);
            var catalog = AssetDatabase.LoadAssetAtPath<ProductCatalog>($"{k_DataFolder}/ProductCatalog.asset");
            AddToCatalog(catalog, whey, bag);
            var dmitri = CreateDmitri(whey);
            var upgrades = CreateUpgrades();
            var settings = HeatSetupBuilder.LoadOrCreate<ProgressSettings>($"{k_ProgressFolder}/ProgressSettings.asset", s => InitSettings(s, upgrades));
            settings.Whey = whey;
            if (settings.Upgrades.Count == 0)
                settings.Upgrades = new List<UpgradeDefinition>(upgrades);
            EditorUtility.SetDirty(settings);
            var gymTypes = AddWheyFans(whey);
            AssetDatabase.SaveAssets();

            // ---- scene
            var old = GameObject.Find(k_Root);
            if (old != null)
                Object.DestroyImmediate(old);
            var root = new GameObject(k_Root).transform;

            var directorGo = new GameObject("ProgressDirector");
            directorGo.transform.SetParent(root, false);
            directorGo.AddComponent<NetworkObject>();
            var director = directorGo.AddComponent<ProgressDirector>();

            var board = BuildBoard(root);
            var envelope = BuildEnvelope(root);
            var garageSink = BuildSink(root, "GarageSink", new Vector3(10.4f, 0f, -6.1f), Quaternion.identity);
            World.HideoutPiece.Dress(garageSink.gameObject, World.HideoutPiece.Kind.Sink);
            var kitchenSink = BuildSink(root, "KitchenSink", new Vector3(24.45f, 0.1f, -139.4f), Quaternion.Euler(0f, -90f, 0f));
            var so = new SerializedObject(director);
            so.FindProperty("m_Settings").objectReferenceValue = settings;
            so.FindProperty("m_LoanPoint").objectReferenceValue = envelope;
            so.FindProperty("m_Board").objectReferenceValue = board;
            HeatSetupBuilder.SetArray(so.FindProperty("m_Sinks"), garageSink, kitchenSink);
            so.ApplyModifiedPropertiesWithoutUndo();

            var spots = BuildExtraSpotAndCovers(root, cover);
            BuildRailYard();
            BuildDmitri(dmitri);
            AddMapPin();
            SetupUI(root);
            SetupPackingMaterials();
            AddTips();

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"{kitchenReport} Expansion set up: {settings.Ranks.Count} ranks, Big Ron's ${settings.LoanAmount} loan due day {settings.LoanDueDay}, " +
                   $"{settings.Upgrades.Count} upgrades on the garage board, 2 sinks, {spots} packing spots (one locked), whey at Dmitri's truck " +
                   $"(${whey.BuyPrice} a tub, street ${whey.BaseSellPrice}), kale smoothie bags, {gymTypes} whey fans.";
        }

        // ------------------------------------------------------------------ data

        static ProductDefinition CreateWhey() =>
            HeatSetupBuilder.LoadOrCreate<ProductDefinition>($"{k_DataFolder}/Whey.asset", p =>
            {
                p.Id = "whey";
                p.DisplayName = "Whey protein";
                p.UnitName = "tub";
                p.UnitNamePlural = "tubs";
                p.UnitTakesOf = true;
                p.BuyPrice = 18;
                p.BaseSellPrice = 40;
                p.ShelfLifeDays = 10000f; // never spoils
                p.SlotSize = 1;
                p.MaxStack = 2;
                p.UiColor = new Color(0.95f, 0.9f, 0.75f);
                p.IsContraband = true;
                p.HeatWeight = 2f;
                p.BuyerMuscle = 14f;
                p.BuyerRetentionHours = 48f;
                p.BuyerFadePerHour = 0.4f;
            });

        static ProductDefinition CreateKaleBagWrapper() =>
            HeatSetupBuilder.LoadOrCreate<ProductDefinition>($"{k_LawFolder}/Wrapper_KaleBag.asset", p =>
            {
                p.Id = "empty_kale_bag";
                p.DisplayName = "Kale bags";
                p.UnitName = "bag";
                p.UnitNamePlural = "bags";
                p.BuyPrice = 0;
                p.BaseSellPrice = 0;
                p.ShelfLifeDays = 10000f;
                p.SlotSize = 1;
                p.MaxStack = 10;
                p.UiColor = new Color(0.45f, 0.75f, 0.35f);
                p.IsContraband = false;
            });

        static CoverDefinition CreateKaleCover(ProductDefinition whey, ProductDefinition bag)
        {
            var cover = HeatSetupBuilder.LoadOrCreate<CoverDefinition>($"{k_LawFolder}/Cover_KaleBag.asset", c =>
            {
                c.Id = "kale_bag";
                c.DisplayName = "Kale smoothie bag";
                c.PluralName = "kale smoothie bags";
                c.ShortName = "Kale";
                c.Style = PackStyle.Powder;
                c.MinPackSeconds = 6f;
                c.Price = 2;
                c.FarmPrice = 1.5f; // Dmitri's, at the truck
                c.BundleSize = 10;
                c.Protection = 0.85f;
                c.FlagPerUse = 5f;
                c.WarningLine = "The Ministry wonders why kale smoothie sales tripled. Inspectors are eyeing {cover}.";
                c.UiColor = new Color(0.45f, 0.75f, 0.35f);
            });
            cover.Product = whey;
            cover.Wrapper = bag;
            EditorUtility.SetDirty(cover);
            return cover;
        }

        static void AddToCatalog(ProductCatalog catalog, params ProductDefinition[] products)
        {
            if (catalog == null)
                return;
            foreach (var product in products)
            {
                if (!catalog.Products.Contains(product))
                    catalog.Products.Add(product); // appended: saved slots refer to products by index
            }
            EditorUtility.SetDirty(catalog);
        }

        static VendorDefinition CreateDmitri(ProductDefinition whey)
        {
            var vendor = HeatSetupBuilder.LoadOrCreate<VendorDefinition>($"{k_DataFolder}/Dmitri.asset", v =>
            {
                v.DisplayName = "Dmitri";
                v.StartingTrust = 0;
                v.TrustPerPurchase = 1;
                v.MaxTrust = 20;
                v.RequiredRank = 1;
                v.GreetingLines = new[]
                {
                    "Ah, my friend. Whey, best in the East. Do not ask which East.",
                    "Tubs fresh from the truck. Never spoils. Like my love for my mother.",
                    "You want gains? I have gains. In tubs. Vanilla only, I am not a magician.",
                };
                v.ThanksLines = new[]
                {
                    "Pleasure. Put it in kale bags. Nobody looks twice at kale.",
                    "Go. Walk careful. Scoop careful. Powder on your shirt is a confession.",
                    "Good. Tell your friends. Do not tell your friends.",
                };
                v.NotEnoughMoneyLine = "No money, no whey. Is simple economics.";
                v.DailyLimitLine = "Truck is empty today, friend. Tomorrow, more.";
                v.BackpackFullLine = "Your bag is full. Make room for gains.";
                v.TooFarLine = "Come closer. I do not shout. Trees have ears.";
                v.LockedLine = "Who are you? I don't know you. Come back when the street says your name.";
            });
            if (vendor.Offers.Count == 0)
                vendor.Offers.Add(new VendorOffer { Product = whey, BaseDailyLimit = 3, DailyLimitPerTrust = 0.5f, MaxDailyLimit = 10 });
            EditorUtility.SetDirty(vendor);
            return vendor;
        }

        static UpgradeDefinition[] CreateUpgrades()
        {
            return new[]
            {
                Upgrade("better_fridge", "Better fridge", 1, 150, 0, true, UpgradeEffect.Fridge, 0.5f,
                    "A second-hand fridge with a seal that actually seals. The garage fridge spoils goods half as fast."),
                Upgrade("bigger_backpack", "Bigger backpacks", 1, 200, 0, true, UpgradeEffect.Backpack, 2f,
                    "Hiking rucksacks with NATURE WALK patches. Everyone in the crew gets 2 more backpack slots."),
                Upgrade("lookout", "Lookout Lenny", 2, 180, 1, false, UpgradeEffect.Lookout, 1f,
                    "Lenny sits on the garage roof eating sunflower seeds. He texts the crew when an officer comes near."),
                Upgrade("extra_spot", "Third packing spot", 2, 220, 1, false, UpgradeEffect.PackingSpot, 1f,
                    "A wobbly side table by the workbench. Three of you can pack in the garage at once."),
                Upgrade("forged_permit", "Forged permit", 3, 350, 2, false, UpgradeEffect.Permit, 1f,
                    "'Certified Kale Courier'. Once a day, the first checkpoint check treats you as low heat."),
            };
        }

        static UpgradeDefinition Upgrade(string id, string name, int tier, int cost, int rank, bool loan, UpgradeEffect effect, float value, string description) =>
            HeatSetupBuilder.LoadOrCreate<UpgradeDefinition>($"{k_ProgressFolder}/Upgrade_{id}.asset", u =>
            {
                u.Id = id;
                u.DisplayName = name;
                u.Tier = tier;
                u.Cost = cost;
                u.RequiredRank = rank;
                u.RequiresLoanPaid = loan;
                u.Effect = effect;
                u.Value = value;
                u.Description = description;
            });

        static void InitSettings(ProgressSettings s, UpgradeDefinition[] upgrades)
        {
            s.Ranks = new List<RankDefinition>
            {
                new RankDefinition
                {
                    Name = "Scrawny", Threshold = 0,
                    Slogan = "STAY WEAK. STAY COMPLIANT.",
                    Unlocks = "Big Ron's loan\nThe garage upgrade board (pay Ron first)",
                },
                new RankDefinition
                {
                    Name = "Hustler", Threshold = 60,
                    Slogan = "PROTEIN BUILDS REBELLION!\n(The Ministry would like you to stop.)",
                    Unlocks = "Dmitri's whey truck at the old rail yard\nWhey orders from gym types\nLookout Lenny and a third packing spot on the board",
                    Job = RankJobKind.PastePoster, JobGoal = 1, JobText = "Paste a crew poster over a Ministry billboard",
                    JobNudge = "The street knows your name. The Ministry doesn't yet. Walk up to one of their billboards and paste our poster over it. Ten bucks. Then you're a Hustler.",
                    JobDoneText = "Your poster's up. My mother wants a copy. Now sell some goods and you're a Hustler.",
                },
                new RankDefinition
                {
                    Name = "Supplier", Threshold = 200,
                    Slogan = "ONE SCOOP TOO MANY IS ONE SCOOP TOO FAR!\n(You have had several.)",
                    Unlocks = "A forged checkpoint permit on the board\nMaple Heights and fountain deliveries via the north gate",
                    Job = RankJobKind.PayRon, JobGoal = 1, JobText = "Pay Big Ron back",
                    JobNudge = "People would call you a Supplier already. I'll join in the day my loan's paid back, all of it.",
                },
                // 0.1.32: ranks past Supplier, for the story's later chapters.
                new RankDefinition
                {
                    Name = "Distributor", Threshold = 500,
                    Slogan = "PROTEIN IS A GATEWAY NUTRIENT!\n(The gateway is now wide open.)",
                    Unlocks = "A third runner",
                    Job = RankJobKind.HireRunners, JobGoal = 2, JobText = "Have two people working for you",
                    JobNudge = "You've got a Distributor's name and you still carry every egg yourself. Get two people on the payroll. Happy customers text you when they want the work.",
                    JobDoneText = "Two on the payroll. That's a business. Make a bit more noise and they'll call you a Distributor.",
                },
                new RankDefinition
                {
                    Name = "Kingpin", Threshold = 1000,
                    Slogan = "A STRONG CITIZEN IS A SUSPICIOUS CITIZEN!\n(You are extremely suspicious.)",
                    Unlocks = "A fourth runner\nCrown Park estates and Golden Broccoli deliveries east of Maple Square\nMinister Thyme's personal attention",
                    Job = RankJobKind.CrateHome, JobGoal = 1, JobText = "Bring home a crate from the Evidence Room or the night boat",
                    JobNudge = "Kingpins don't only sell. Get one crate home: from the Ministry's Evidence Room, or off Captain Brine's boat. Then nobody can argue.",
                    JobDoneText = "A whole crate! They'll be telling that one for years. Keep selling and they'll call you Kingpin.",
                },
                new RankDefinition
                {
                    Name = "Liberator", Threshold = 2000,
                    Slogan = "THERE IS NO RESISTANCE!\n(Please ignore the resistance.)",
                    Unlocks = "The town is ready to listen",
                    Job = RankJobKind.LoosenGrip, JobGoal = 30, JobText = "Build resistance until the Ministry's grip is down to half",
                    JobNudge = "The town's ready, but Thyme's still got it by the neck. Posters, snitch boxes, decrees: hit them all until his grip is down to half. Then you're the Liberator.",
                    JobDoneText = "Half the town doesn't listen to Thyme any more. That's your doing. Get your name up to match.",
                },
            };
            s.GuiltTrips = new[]
            {
                "The deadline came and went, kid. No envelope. I'm not angry, I'm disappointed. And a little angry. It's ${owed} now. End of day {day}.",
                "My mother asked about you. I said you were 'working on it'. She laughed for eleven minutes. ${owed}, end of day {day}.",
                "I lent you that money in good faith. And in cash. Mostly the cash part. ${owed} by the end of day {day}, or I start calling you 'buddy'.",
            };
            s.Upgrades = new List<UpgradeDefinition>(upgrades);
        }

        /// <summary>Gym types want whey (and a bigger budget for it); a few passers-by like it too.</summary>
        static int AddWheyFans(ProductDefinition whey)
        {
            var count = 0;
            foreach (var (name, copies, budget) in new[] { ("Brock", 2, 100), ("Priya", 1, 100), ("Gary", 1, 90) })
            {
                var customer = AssetDatabase.LoadAssetAtPath<CustomerDefinition>($"{k_DataFolder}/Customers/{name}.asset");
                if (customer == null)
                    continue;
                count++;
                var have = customer.WantedProducts.FindAll(p => p == whey).Count;
                for (var i = have; i < copies; i++)
                    customer.WantedProducts.Add(whey); // listed twice: gym bros order it twice as often
                customer.BudgetPerOrder = Mathf.Max(customer.BudgetPerOrder, budget);
                EditorUtility.SetDirty(customer);
            }
            var roster = AssetDatabase.LoadAssetAtPath<CitizenRoster>($"{k_DataFolder}/CitizenRoster.asset");
            if (roster != null)
            {
                foreach (var citizen in roster.Citizens)
                {
                    if (citizen == null || (citizen.DisplayName != "Gym-Bro Kyle" && !citizen.DisplayName.StartsWith("Tiny Tim") && citizen.DisplayName != "Skater Dev"))
                        continue;
                    count++;
                    if (!citizen.Likes.Contains(whey))
                        citizen.Likes.Add(whey);
                    citizen.Budget = Mathf.Max(citizen.Budget, 50);
                }
                EditorUtility.SetDirty(roster);
            }
            return count;
        }

        // ------------------------------------------------------------------ the garage

        static Transform BuildBoard(Transform root)
        {
            // A corkboard on the inside of the garage's north wall (z = 6.6), right of the bed.
            var cork = HeatSetupBuilder.LoadOrCreateMaterial("GB_Cork", new Color(0.72f, 0.52f, 0.32f));
            var paper = HeatSetupBuilder.LoadOrCreateMaterial("GB_Paper", new Color(0.97f, 0.95f, 0.88f));
            var go = new GameObject("UpgradeBoard");
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(new Vector3(16f, 1.8f, 6.55f), Quaternion.identity); // its front (-z) faces into the room
            HeatSetupBuilder.Part(go.transform, PrimitiveType.Cube, "Cork", Vector3.zero, new Vector3(2.2f, 1.3f, 0.06f), cork);
            for (var i = 0; i < 5; i++)
            {
                var x = -0.8f + i * 0.4f;
                var y = i % 2 == 0 ? 0.25f : -0.2f;
                HeatSetupBuilder.Part(go.transform, PrimitiveType.Cube, $"Note_{i}", new Vector3(x, y, -0.04f), new Vector3(0.3f, 0.36f, 0.01f), paper);
            }
            var label = HeatSetupBuilder.Label(go.transform, "UPGRADE BOARD", new Vector3(0f, 0.85f, -0.05f), 0.02f, new Color(1f, 0.92f, 0.6f));
            label.transform.localRotation = Quaternion.identity;
            var trigger = go.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(2.4f, 2.2f, 1.2f);
            trigger.center = new Vector3(0f, -0.2f, -0.5f);
            go.AddComponent<UpgradeBoard>();
            return go.transform;
        }

        static Transform BuildEnvelope(Transform root)
        {
            var envelopeMat = HeatSetupBuilder.LoadOrCreateMaterial("GB_Envelope", new Color(0.86f, 0.75f, 0.52f));
            var go = new GameObject("BigRonEnvelope");
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(new Vector3(18.3f, 1.6f, 6.55f), Quaternion.identity);
            HeatSetupBuilder.Part(go.transform, PrimitiveType.Cube, "Envelope", Vector3.zero, new Vector3(0.5f, 0.32f, 0.04f), envelopeMat);
            HeatSetupBuilder.Part(go.transform, PrimitiveType.Cube, "Flap", new Vector3(0f, 0.1f, -0.025f), new Vector3(0.5f, 0.12f, 0.01f),
                HeatSetupBuilder.LoadOrCreateMaterial("GB_EnvelopeFlap", new Color(0.7f, 0.58f, 0.38f)));
            var label = HeatSetupBuilder.Label(go.transform, "BIG RON", new Vector3(0f, 0.4f, -0.05f), 0.014f, new Color(1f, 0.85f, 0.5f));
            label.transform.localRotation = Quaternion.identity;
            World.HideoutPiece.Dress(go, World.HideoutPiece.Kind.Envelope);
            var trigger = go.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(1f, 1.6f, 1.2f);
            trigger.center = new Vector3(0f, -0.2f, -0.5f);
            go.AddComponent<LoanEnvelope>();
            return go.transform;
        }

        /// <summary>A sink against a wall: <paramref name="position"/> is on the floor, forward (+z) points into the room.</summary>
        static Transform BuildSink(Transform root, string name, Vector3 position, Quaternion rotation)
        {
            var enamel = HeatSetupBuilder.LoadOrCreateMaterial("GB_Sink", new Color(0.9f, 0.93f, 0.95f));
            var metal = HeatSetupBuilder.LoadOrCreateMaterial("GB_Metal", new Color(0.55f, 0.58f, 0.6f));
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(position, rotation);
            HeatSetupBuilder.Part(go.transform, PrimitiveType.Cube, "Cabinet", new Vector3(0f, 0.42f, 0f), new Vector3(0.9f, 0.84f, 0.55f), metal);
            HeatSetupBuilder.Part(go.transform, PrimitiveType.Cube, "Basin", new Vector3(0f, 0.9f, 0f), new Vector3(0.8f, 0.12f, 0.5f), enamel);
            HeatSetupBuilder.Part(go.transform, PrimitiveType.Cylinder, "Tap", new Vector3(0f, 1.08f, -0.2f), new Vector3(0.05f, 0.12f, 0.05f), metal);
            var label = HeatSetupBuilder.Label(go.transform, "SINK", new Vector3(0f, 1.45f, -0.2f), 0.012f, new Color(0.8f, 0.9f, 1f));
            label.gameObject.AddComponent<NameTag>();
            var solid = go.AddComponent<BoxCollider>();
            solid.size = new Vector3(0.9f, 0.96f, 0.55f);
            solid.center = new Vector3(0f, 0.48f, 0f);
            var reach = new GameObject("Reach");
            reach.transform.SetParent(go.transform, false);
            var trigger = reach.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(1.2f, 2f, 1.4f);
            trigger.center = new Vector3(0f, 1f, 0.5f);
            reach.AddComponent<Sink>();
            return go.transform;
        }

        /// <summary>The locked third packing spot on a side table by the workbench, and the kale bag crates (garage and Dmitri).</summary>
        static int BuildExtraSpotAndCovers(Transform root, CoverDefinition kale)
        {
            var disguise = Object.FindAnyObjectByType<DisguiseDirector>();
            var law = GameObject.Find("Law");
            if (disguise == null || law == null)
                return 0;
            var so = new SerializedObject(disguise);

            // The side table and its spot (hidden until bought).
            var wood = HeatSetupBuilder.LoadOrCreateMaterial("Farm_BackTable", new Color(0.55f, 0.38f, 0.22f));
            var table = GameObject.CreatePrimitive(PrimitiveType.Cube);
            table.name = "SideTable";
            table.transform.SetParent(root, false);
            table.transform.position = new Vector3(20.9f, 0.5f, 5.6f);
            table.transform.localScale = new Vector3(1.4f, 1f, 1.5f);
            table.GetComponent<MeshRenderer>().sharedMaterial = wood;
            var spots = so.FindProperty("m_PackingSpots");
            var index = spots.arraySize;
            var before = root.childCount;
            var spot = HeatSetupBuilder.BuildPackingSpot(root, index, new Vector3(20.9f, 1.0f, 5.6f), Quaternion.Euler(0f, -90f, 0f), "PACKING SPOT X\n(upgrade)");
            spot.name = "UpgradeSpot";
            var label = root.childCount > before + 1 ? root.GetChild(root.childCount - 1).gameObject : null;
            var bench = spot.GetComponent<PackingBench>();
            var benchSo = new SerializedObject(bench);
            benchSo.FindProperty("m_NeedsUpgrade").boolValue = true;
            HeatSetupBuilder.SetArray(benchSo.FindProperty("m_UnlockedVisuals"), table, label);
            benchSo.ApplyModifiedPropertiesWithoutUndo();
            spots.arraySize = index + 1;
            spots.GetArrayElementAtIndex(index).objectReferenceValue = spot;

            // Kale smoothie bags: the third cover, sold in the garage and (cheaper) at Dmitri's truck.
            var covers = so.FindProperty("m_Covers");
            var coverIndex = covers.arraySize;
            for (var i = 0; i < covers.arraySize; i++)
            {
                if (covers.GetArrayElementAtIndex(i).objectReferenceValue == kale)
                    coverIndex = i;
            }
            if (coverIndex == covers.arraySize)
            {
                covers.arraySize++;
                covers.GetArrayElementAtIndex(coverIndex).objectReferenceValue = kale;
            }
            var garageCrate = HeatSetupBuilder.BuildCoverCrate(law.transform, coverIndex, kale, new Vector3(17.0f, 0.45f, -6.1f));
            var truckCrate = HeatSetupBuilder.BuildCoverCrate(law.transform, coverIndex, kale, new Vector3(76.2f, 0.45f, 44.2f), true,
                "Dmitri: \"Kale bags. Nobody searches kale. Nobody wants to touch kale.\"");
            SetAt(so.FindProperty("m_Stalls"), coverIndex, garageCrate);
            SetAt(so.FindProperty("m_FarmStalls"), coverIndex, truckCrate);
            so.ApplyModifiedPropertiesWithoutUndo();
            return index + 1;
        }

        static void SetAt(SerializedProperty array, int index, Object value)
        {
            if (array.arraySize <= index)
                array.arraySize = index + 1;
            array.GetArrayElementAtIndex(index).objectReferenceValue = value;
        }

        // ------------------------------------------------------------------ the rail yard

        static void BuildRailYard()
        {
            var old = GameObject.Find("RailYard");
            if (old != null)
                Object.DestroyImmediate(old);
            var root = new GameObject("RailYard").transform;
            var rust = HeatSetupBuilder.LoadOrCreateMaterial("GB_Rust", new Color(0.45f, 0.28f, 0.18f));
            var sleeper = HeatSetupBuilder.LoadOrCreateMaterial("GB_Sleeper", new Color(0.32f, 0.24f, 0.18f));
            var gravel = HeatSetupBuilder.LoadOrCreateMaterial("GB_Gravel", new Color(0.5f, 0.48f, 0.44f));
            var cab = HeatSetupBuilder.LoadOrCreateMaterial("GB_TruckCab", new Color(0.75f, 0.2f, 0.18f));
            var trailer = HeatSetupBuilder.LoadOrCreateMaterial("GB_TruckTrailer", new Color(0.85f, 0.85f, 0.8f));
            var tyre = HeatSetupBuilder.LoadOrCreateMaterial("GB_Tyre", new Color(0.1f, 0.1f, 0.1f));

            // An old siding: gravel bed, sleepers and two rusty rails running north-south.
            HeatSetupBuilder.Part(root, PrimitiveType.Cube, "Gravel", new Vector3(88f, 0.02f, 40f), new Vector3(4f, 0.06f, 70f), gravel);
            for (var z = 6f; z <= 74f; z += 1.6f)
                HeatSetupBuilder.Part(root, PrimitiveType.Cube, "Sleeper", new Vector3(88f, 0.08f, z), new Vector3(2.6f, 0.08f, 0.3f), sleeper);
            HeatSetupBuilder.Part(root, PrimitiveType.Cube, "RailW", new Vector3(87.3f, 0.18f, 40f), new Vector3(0.1f, 0.14f, 70f), rust);
            HeatSetupBuilder.Part(root, PrimitiveType.Cube, "RailE", new Vector3(88.7f, 0.18f, 40f), new Vector3(0.1f, 0.14f, 70f), rust);
            // A forgotten goods wagon on the siding.
            Solid(root, "Wagon", new Vector3(88f, 1.8f, 24f), new Vector3(2.8f, 2.8f, 8f), rust);

            // Dmitri's truck: a white trailer and a red cab, parked along the siding, back doors open towards the wall.
            var truck = new GameObject("DmitriTruck").transform;
            truck.SetParent(root, false);
            truck.position = k_TruckPosition;
            Solid(truck, "Trailer", new Vector3(0f, 2f, 0f), new Vector3(2.6f, 2.8f, 8.5f), trailer);
            Solid(truck, "Cab", new Vector3(0f, 1.6f, 5.6f), new Vector3(2.5f, 2.4f, 2.4f), cab);
            HeatSetupBuilder.Part(truck, PrimitiveType.Cube, "Windscreen", new Vector3(0f, 2.1f, 6.81f), new Vector3(2.1f, 0.9f, 0.02f),
                HeatSetupBuilder.LoadOrCreateMaterial("GB_Glass", new Color(0.55f, 0.7f, 0.8f)));
            foreach (var (x, z) in new[] { (-1.3f, -2.8f), (1.3f, -2.8f), (-1.3f, 2.2f), (1.3f, 2.2f), (-1.3f, 5.6f), (1.3f, 5.6f) })
            {
                var wheel = HeatSetupBuilder.Part(truck, PrimitiveType.Cylinder, "Wheel", new Vector3(x, 0.5f, z), new Vector3(1f, 0.15f, 1f), tyre);
                wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
            var sign = HeatSetupBuilder.Label(truck, "DMITRI'S\nTOTALLY LEGAL\nVEGETABLE LOGISTICS", new Vector3(-1.32f, 2.4f, 0f), 0.035f, new Color(0.2f, 0.45f, 0.2f));
            sign.transform.localRotation = Quaternion.Euler(0f, 90f, 0f); // painted on the west side
            var yard = HeatSetupBuilder.Label(root, "OLD RAIL YARD", new Vector3(72f, 3.2f, 40f), 0.05f, new Color(1f, 0.92f, 0.6f));
            yard.gameObject.AddComponent<NameTag>();
            root.gameObject.AddComponent<World.RailYard>();
        }

        static void Solid(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            var part = HeatSetupBuilder.Part(parent, PrimitiveType.Cube, name, position, size, material);
            part.AddComponent<BoxCollider>();
        }

        static void BuildDmitri(VendorDefinition vendor)
        {
            var old = GameObject.Find(k_DmitriRoot);
            if (old != null)
                Object.DestroyImmediate(old);
            var jacket = HeatSetupBuilder.LoadOrCreateMaterial("GB_DmitriJacket", new Color(0.2f, 0.22f, 0.35f));
            var vest = HeatSetupBuilder.LoadOrCreateMaterial("GB_DmitriVest", new Color(1f, 0.55f, 0.1f));
            var skin = HeatSetupBuilder.LoadOrCreateMaterial("GB_DmitriSkin", new Color(0.92f, 0.76f, 0.64f));
            var cap = HeatSetupBuilder.LoadOrCreateMaterial("GB_DmitriCap", new Color(0.85f, 0.15f, 0.15f));
            var tub = HeatSetupBuilder.LoadOrCreateMaterial("GB_WheyTub", new Color(0.12f, 0.12f, 0.16f));

            var root = new GameObject(k_DmitriRoot);
            root.transform.SetPositionAndRotation(k_DmitriPosition, Quaternion.Euler(0f, -90f, 0f)); // faces west, towards the wall
            root.AddComponent<NetworkObject>();
            var collider = root.AddComponent<CapsuleCollider>();
            collider.center = new Vector3(0f, 0.95f, 0f);
            collider.height = 1.9f;
            collider.radius = 0.5f;
            HeatSetupBuilder.Part(root.transform, PrimitiveType.Capsule, "Body", new Vector3(0f, 0.85f, 0f), new Vector3(0.95f, 0.85f, 0.85f), jacket);
            HeatSetupBuilder.Part(root.transform, PrimitiveType.Cube, "HiVis", new Vector3(0f, 1.0f, 0.36f), new Vector3(0.7f, 0.6f, 0.1f), vest);
            HeatSetupBuilder.Part(root.transform, PrimitiveType.Sphere, "Head", new Vector3(0f, 1.82f, 0f), new Vector3(0.45f, 0.45f, 0.45f), skin);
            HeatSetupBuilder.Part(root.transform, PrimitiveType.Cylinder, "Cap", new Vector3(0f, 2.02f, 0.02f), new Vector3(0.48f, 0.07f, 0.48f), cap);
            HeatSetupBuilder.Part(root.transform, PrimitiveType.Cube, "Peak", new Vector3(0f, 1.98f, 0.27f), new Vector3(0.36f, 0.03f, 0.2f), cap);
            HeatSetupBuilder.Part(root.transform, PrimitiveType.Cube, "Moustache", new Vector3(0f, 1.73f, 0.22f), new Vector3(0.28f, 0.05f, 0.04f), tub);
            // A stack of tubs by his feet.
            for (var i = 0; i < 3; i++)
                HeatSetupBuilder.Part(root.transform, PrimitiveType.Cylinder, "Tub", new Vector3(0.75f, 0.2f + i * 0.4f, 0.1f), new Vector3(0.35f, 0.2f, 0.35f), tub);
            World.StreetPiece.DressBeside(root.transform, "Tubs look", World.StreetPiece.Kind.Tubs);

            var tag = HeatSetupBuilder.Label(root.transform, vendor.DisplayName, new Vector3(0f, 2.45f, 0f), 0.03f, Color.white);
            tag.gameObject.AddComponent<NameTag>();
            NpcRosterBuilder.Attach(root);
            var npc = root.AddComponent<VendorNpc>();
            var so = new SerializedObject(npc);
            so.FindProperty("m_Vendor").objectReferenceValue = vendor;
            so.FindProperty("m_NameTag").objectReferenceValue = tag;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void AddMapPin()
        {
            var map = GameObject.Find(k_MapRoot);
            if (map == null)
                return;
            var pin = new GameObject("MapPin_DMITRI'S TRUCK");
            pin.transform.SetParent(map.transform, false);
            pin.transform.position = k_DmitriPosition;
            var component = pin.AddComponent<MapPin>();
            var so = new SerializedObject(component);
            so.FindProperty("m_Label").stringValue = "DMITRI'S TRUCK";
            so.FindProperty("m_Color").colorValue = new Color(0.95f, 0.45f, 0.3f);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------ UI, packing, tips

        static void SetupUI(Transform root)
        {
            var go = new GameObject("ProgressUI");
            go.transform.SetParent(root, false);
            var document = go.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(k_PanelSettingsPath);
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(k_UxmlPath);
            document.sortingOrder = -0.25f; // above the HUDs, below the packing view and the menus
            go.AddComponent<ProgressUIController>();
        }

        static void SetupPackingMaterials()
        {
            var session = Object.FindAnyObjectByType<PackingSession>(FindObjectsInactive.Include);
            if (session == null)
                return;
            var so = new SerializedObject(session);
            so.FindProperty("m_Powder").objectReferenceValue = HeatSetupBuilder.LoadOrCreateMaterial("Pack_Powder", new Color(0.98f, 0.96f, 0.88f));
            so.FindProperty("m_KaleBag").objectReferenceValue = HeatSetupBuilder.LoadOrCreateMaterial("Pack_KaleBag", new Color(0.35f, 0.68f, 0.3f));
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void AddTips()
        {
            var hints = Object.FindAnyObjectByType<BigRonHints>(FindObjectsInactive.Include);
            if (hints == null)
                return;
            var so = new SerializedObject(hints);
            var list = so.FindProperty("m_Hints");
            AddTip(list, 7.15f, k_LoanTip);
            AddTip(list, 8.7f, k_RankTip);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void AddTip(SerializedProperty list, float hour, string text)
        {
            for (var i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).FindPropertyRelative("Text").stringValue == text)
                    return;
            }
            // Keep the tips in time order.
            var at = list.arraySize;
            for (var i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).FindPropertyRelative("Hour").floatValue > hour)
                {
                    at = i;
                    break;
                }
            }
            list.InsertArrayElementAtIndex(at);
            var tip = list.GetArrayElementAtIndex(at);
            tip.FindPropertyRelative("Hour").floatValue = hour;
            tip.FindPropertyRelative("Text").stringValue = text;
        }
    }
}
