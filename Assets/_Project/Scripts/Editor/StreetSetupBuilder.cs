using System.Collections.Generic;
using ProteinUnderground.Economy;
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
    /// 0.1.6 "Sell to anyone": runs the 0.1.5 setup, then
    /// - tunes the selling fix (more time to answer, calmer watchers) and gives every customer a loyalty to the regime,
    /// - creates the street sale settings and ten wandering citizens,
    /// - adds the phone map (map settings, pins for the main places, a waypoint beacon) and the offer panel.
    /// </summary>
    public static class StreetSetupBuilder
    {
        const string k_DataFolder = "Assets/_Project/Data";
        const string k_CustomerFolder = "Assets/_Project/Data/Customers";
        const string k_SalesRoot = "Sales";
        const string k_CitizenRoot = "Citizens";
        const string k_MapRoot = "Map";

        static readonly (string name, Color color, bool eggs, bool milk, int budget, float regime, Vector3 position)[] k_Citizens =
        {
            ("Herbert Lentilson", new Color(0.55f, 0.75f, 0.45f), false, true, 20, 0.85f, new Vector3(0f, 0f, 12f)),
            ("Gym-Bro Kyle", new Color(0.95f, 0.45f, 0.3f), true, true, 45, 0.05f, new Vector3(-24f, 0f, 2f)),
            ("Mrs Pumpernickel", new Color(0.8f, 0.6f, 0.85f), true, false, 25, 0.35f, new Vector3(24f, 0f, -2f)),
            ("Barista Juniper", new Color(0.6f, 0.45f, 0.3f), false, true, 30, 0.2f, new Vector3(-12f, 0f, 30f)),
            ("Comrade Chad", new Color(0.4f, 0.8f, 0.6f), false, false, 15, 0.95f, new Vector3(12f, 0f, -30f)),
            ("Doris from Accounts", new Color(0.9f, 0.85f, 0.5f), true, false, 35, 0.4f, new Vector3(-40f, 0f, -40f)),
            ("Skater Dev", new Color(0.35f, 0.55f, 0.95f), true, true, 18, 0.1f, new Vector3(40f, 0f, 40f)),
            ("Pastor Quinn", new Color(0.3f, 0.3f, 0.35f), true, false, 28, 0.55f, new Vector3(30f, 0f, -12f)),
            ("Tiny Tim (6'5\")", new Color(0.85f, 0.35f, 0.5f), true, true, 50, 0.15f, new Vector3(0f, 0f, -45f)),
            ("Influencer Saffron", new Color(0.95f, 0.7f, 0.2f), false, true, 40, 0.6f, new Vector3(-30f, 0f, 45f)),
        };

        static readonly (string label, Vector3 position, Color color)[] k_Pins =
        {
            ("GARAGE", new Vector3(15f, 0f, 0f), new Color(0.35f, 0.75f, 1f)),
            ("EDDA'S FARM", new Vector3(38f, 0f, -152f), new Color(0.6f, 0.85f, 0.35f)),
            ("EDDA'S KITCHEN", new Vector3(17f, 0f, -142.5f), new Color(0.6f, 0.85f, 0.35f)),
            ("CHECKPOINT", new Vector3(0f, 0f, -64f), new Color(0.95f, 0.4f, 0.35f)),
            ("FENCE GAP", new Vector3(64f, 0f, 40f), new Color(0.95f, 0.85f, 0.4f)),
            ("JAIL", new Vector3(-47f, 0f, 40f), new Color(0.75f, 0.75f, 0.8f)),
            ("CO-OP", new Vector3(6f, 0f, 35.5f), new Color(0.55f, 0.85f, 0.5f)), // 0.1.11: the Green Leaf Co-op (GrocerySetupBuilder)
        };

        [MenuItem("Protein Underground/Set Up Street Sales and Phone Map (0.1.6)", priority = 8)]
        public static void SetupMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            Debug.Log(Setup());
        }

        public static string Setup()
        {
            var barnReport = BarnSetupBuilder.Setup();
            var director = Object.FindAnyObjectByType<SalesDirector>();
            var sales = GameObject.Find(k_SalesRoot);
            var phone = Object.FindAnyObjectByType<PhoneController>(FindObjectsInactive.Include);
            var eggs = AssetDatabase.LoadAssetAtPath<ProductDefinition>($"{k_DataFolder}/Eggs.asset");
            var milk = AssetDatabase.LoadAssetAtPath<ProductDefinition>($"{k_DataFolder}/Milk.asset");
            if (director == null || sales == null || phone == null || eggs == null || milk == null)
                return $"{barnReport} Street setup failed: sales director, phone or products missing.";

            TuneSelling();
            var street = HeatSetupBuilder.LoadOrCreate<StreetSaleSettings>($"{k_DataFolder}/StreetSaleSettings.asset", s => { });
            var roster = BuildRoster(eggs, milk);
            var citizens = BuildCitizens(sales.transform, roster);

            var so = new SerializedObject(director);
            so.FindProperty("m_StreetSettings").objectReferenceValue = street;
            so.FindProperty("m_Citizens").objectReferenceValue = roster;
            so.ApplyModifiedPropertiesWithoutUndo();

            var map = HeatSetupBuilder.LoadOrCreate<MapSettings>($"{k_DataFolder}/MapSettings.asset", m => { });
            var beacon = BuildMap();
            if (phone.GetComponent<OfferPanel>() == null)
                phone.gameObject.AddComponent<OfferPanel>();
            var phoneSo = new SerializedObject(phone);
            phoneSo.FindProperty("m_MapSettings").objectReferenceValue = map;
            phoneSo.FindProperty("m_Beacon").objectReferenceValue = beacon;
            phoneSo.ApplyModifiedPropertiesWithoutUndo();
            AddStreetTip();

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"{barnReport} Street sales set up: {citizens} citizens wandering, offers to anyone, phone map with {k_Pins.Length} pins and a waypoint beacon.";
        }

        const string k_StreetTip = "Slow day? Walk up to anyone in town and press E to offer them something. Cheap sells, greedy pays, and some folk would report their own gran, so watch who you ask. Your phone's MAP shows where your customers are waiting.";

        /// <summary>Big Ron mentions selling to anyone and the map. The tips are serialized in the scene, so add it there once.</summary>
        static void AddStreetTip()
        {
            var hints = Object.FindAnyObjectByType<BigRonHints>(FindObjectsInactive.Include);
            if (hints == null)
                return;
            var so = new SerializedObject(hints);
            var list = so.FindProperty("m_Hints");
            for (var i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).FindPropertyRelative("Text").stringValue == k_StreetTip)
                    return;
            list.arraySize++;
            var tip = list.GetArrayElementAtIndex(list.arraySize - 1);
            tip.FindPropertyRelative("Hour").floatValue = 8.4f;
            tip.FindPropertyRelative("Text").stringValue = k_StreetTip;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The 0.1.6 selling fix in data: more time to answer an order, and watchers spotted from less far away.</summary>
        static void TuneSelling()
        {
            var settings = AssetDatabase.LoadAssetAtPath<SalesSettings>($"{k_DataFolder}/SalesSettings.asset");
            if (settings != null)
            {
                if (settings.ResponseHours < 3f)
                    settings.ResponseHours = 3f;
                if (settings.WatcherRangeParanoid > 20f)
                    settings.WatcherRangeParanoid = 20f;
                EditorUtility.SetDirty(settings);
            }
            // How likely each customer reports you when you offer them something they didn't order.
            var loyalties = new Dictionary<string, float>
            {
                { "Brock", 0.05f }, { "Kevin", 0.15f }, { "Mildred", 0.1f }, { "Dolores", 0.25f },
                { "Priya", 0.1f }, { "Gary", 0.7f }, { "Terry", 0.3f }, { "Serenity", 0.45f },
            };
            foreach (var pair in loyalties)
            {
                var customer = AssetDatabase.LoadAssetAtPath<CustomerDefinition>($"{k_CustomerFolder}/{pair.Key}.asset");
                if (customer == null)
                    continue;
                customer.RegimeLoyalty = pair.Value;
                EditorUtility.SetDirty(customer);
            }
        }

        static CitizenRoster BuildRoster(ProductDefinition eggs, ProductDefinition milk)
        {
            var roster = HeatSetupBuilder.LoadOrCreate<CitizenRoster>($"{k_DataFolder}/CitizenRoster.asset", r => { });
            roster.Citizens.Clear();
            foreach (var c in k_Citizens)
            {
                var profile = new CitizenProfile { DisplayName = c.name, Color = c.color, Budget = c.budget, RegimeLoyalty = c.regime };
                if (c.eggs)
                    profile.Likes.Add(eggs);
                if (c.milk)
                    profile.Likes.Add(milk);
                roster.Citizens.Add(profile);
            }
            EditorUtility.SetDirty(roster);
            return roster;
        }

        static int BuildCitizens(Transform salesRoot, CitizenRoster roster)
        {
            var old = salesRoot.Find(k_CitizenRoot);
            if (old != null)
                Object.DestroyImmediate(old.gameObject);
            var root = new GameObject(k_CitizenRoot).transform;
            root.SetParent(salesRoot, false);
            var body = HeatSetupBuilder.LoadOrCreateMaterial("GB_Citizen", Color.white);
            var dark = HeatSetupBuilder.LoadOrCreateMaterial("GB_CitizenScarf", new Color(0.2f, 0.22f, 0.2f));
            for (var i = 0; i < roster.Count; i++)
            {
                var profile = roster.Get(i);
                var position = k_Citizens[i].position;
                if (NavMesh.SamplePosition(position, out var hit, 6f, NavMesh.AllAreas))
                    position = hit.position;

                var go = new GameObject($"Citizen_{i}");
                go.transform.SetParent(root, false);
                go.transform.position = position;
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
                agent.speed = 1.3f;
                agent.angularSpeed = 300f;
                agent.acceleration = 6f;
                agent.stoppingDistance = 0.3f;
                agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
                agent.enabled = false; // the host turns it on when it spawns

                var collider = go.AddComponent<CapsuleCollider>();
                collider.center = new Vector3(0f, 0.9f, 0f);
                collider.height = 1.8f;
                collider.radius = 0.4f;

                var bodyPart = HeatSetupBuilder.Part(go.transform, PrimitiveType.Capsule, "Body", new Vector3(0f, 0.85f, 0f), new Vector3(0.65f, 0.85f, 0.65f), body);
                HeatSetupBuilder.Part(go.transform, PrimitiveType.Sphere, "Head", new Vector3(0f, 1.72f, 0f), new Vector3(0.42f, 0.42f, 0.42f), body);
                HeatSetupBuilder.Part(go.transform, PrimitiveType.Cylinder, "Scarf", new Vector3(0f, 1.45f, 0f), new Vector3(0.5f, 0.05f, 0.5f), dark);
                var tag = HeatSetupBuilder.Label(go.transform, profile.DisplayName, new Vector3(0f, 2.2f, 0f), 0.025f, new Color(0.85f, 0.9f, 0.85f));
                tag.gameObject.AddComponent<Player.NameTag>();

                var npc = go.AddComponent<CitizenNpc>();
                var so = new SerializedObject(npc);
                so.FindProperty("m_CitizenIndex").intValue = i;
                so.FindProperty("m_NameTag").objectReferenceValue = tag;
                var tinted = so.FindProperty("m_TintedRenderers");
                tinted.arraySize = 2;
                tinted.GetArrayElementAtIndex(0).objectReferenceValue = bodyPart.GetComponent<MeshRenderer>();
                NpcRosterBuilder.Attach(go);
                tinted.GetArrayElementAtIndex(1).objectReferenceValue = go.transform.Find("Head").GetComponent<MeshRenderer>();
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return roster.Count;
        }

        static GameObject BuildMap()
        {
            var old = GameObject.Find(k_MapRoot);
            if (old != null)
                Object.DestroyImmediate(old);
            var root = new GameObject(k_MapRoot).transform;
            foreach (var p in k_Pins)
            {
                var pin = new GameObject($"MapPin_{p.label}");
                pin.transform.SetParent(root, false);
                pin.transform.position = p.position;
                var component = pin.AddComponent<MapPin>();
                var so = new SerializedObject(component);
                so.FindProperty("m_Label").stringValue = p.label;
                so.FindProperty("m_Color").colorValue = p.color;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // A tall glowing post at the waypoint, so you can see the meeting spot over the rooftops.
            var glow = HeatSetupBuilder.LoadOrCreateMaterial("Map_Beacon", new Color(0.98f, 0.84f, 0.27f));
            glow.EnableKeyword("_EMISSION");
            glow.SetColor("_EmissionColor", new Color(0.98f, 0.84f, 0.27f) * 1.5f);
            glow.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(glow);
            var beacon = new GameObject("WaypointBeacon");
            beacon.transform.SetParent(root, false);
            HeatSetupBuilder.Part(beacon.transform, PrimitiveType.Cylinder, "Post", new Vector3(0f, 12f, 0f), new Vector3(0.35f, 12f, 0.35f), glow);
            HeatSetupBuilder.Part(beacon.transform, PrimitiveType.Cylinder, "Ring", new Vector3(0f, 0.05f, 0f), new Vector3(3f, 0.02f, 3f), glow);
            beacon.SetActive(false);
            return beacon;
        }
    }
}
