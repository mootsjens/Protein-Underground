using System.Collections.Generic;
using System.IO;
using ProteinUnderground.Audio;
using ProteinUnderground.Base;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Powder;
using ProteinUnderground.Progress;
using ProteinUnderground.Sales;
using ProteinUnderground.UI;
using Unity.AI.Navigation;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProteinUnderground.Editor
{
    /// <summary>
    /// 0.1.23: homemade protein powder. Adds the product, its packing cover, the blender setup in the Bolt &amp; Brick catalogue, the
    /// blender itself (hidden until it's bought and put up in the garage), the <see cref="BlendDirector"/> and the hands-on view.
    /// Unlike the earlier setups this one only adds to the scene and the data: it doesn't run the setups before it, so nothing
    /// that was changed by hand since then is rebuilt. Safe to run again.
    /// </summary>
    public static class PowderSetupBuilder
    {
        const string k_Data = "Assets/_Project/Data";
        const string k_Folder = k_Data + "/Powder";
        const string k_Root = "BlenderSetup";
        const string k_Lab = "PowderLab";
        const int k_FurnitureId = 6;

        [MenuItem("Protein Underground/Add Homemade Powder (0.1.23)", priority = 22)]
        public static void SetupMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            Debug.Log(Setup());
        }

        public static string Setup()
        {
            var garage = Load<UpgradeDefinition>("Progress/Upgrade_garage");
            var progress = Load<ProgressSettings>("Progress/ProgressSettings");
            var catalog = Load<ProductCatalog>("ProductCatalog");
            var milk = Load<ProductDefinition>("Milk");
            var kale = Load<CoverDefinition>("Law/Cover_KaleBag");
            var disguises = Object.FindAnyObjectByType<DisguiseDirector>();
            var sink = Object.FindAnyObjectByType<SinkSession>();
            if (garage == null || progress == null || catalog == null || milk == null || kale == null || disguises == null || sink == null)
                return "Powder setup failed: run the 0.1.19 setup first (garage, catalogue or scene objects are missing).";
            if (!AssetDatabase.IsValidFolder(k_Folder))
                AssetDatabase.CreateFolder(k_Data, "Powder");

            var settings = HeatSetupBuilder.LoadOrCreate<BlendSettings>($"{k_Folder}/BlendSettings.asset", _ => { });
            var powder = HeatSetupBuilder.LoadOrCreate<ProductDefinition>($"{k_Folder}/HomemadePowder.asset", p =>
            {
                p.Id = "homemade_powder";
                p.DisplayName = "Homemade powder";
                p.UnitName = "tub";
                p.UnitNamePlural = "tubs";
                p.UnitTakesOf = true;
                p.BuyPrice = 0;
                p.BaseSellPrice = 34;
                p.ShelfLifeDays = 10000f;
                p.SlotSize = 1;
                p.MaxStack = 4;
                p.IsContraband = true;
                p.HeatWeight = 1.5f;
                p.BuyerMuscle = 10f;
                p.BuyerRetentionHours = 36f;
                p.BuyerFadePerHour = 0.5f;
                p.UiColor = new Color(0.96f, 0.82f, 0.5f);
            });
            if (!catalog.Products.Contains(powder))
                catalog.Products.Add(powder); // saves store the position: only ever at the end
            EditorUtility.SetDirty(catalog);

            // --- who wants it: the gym types, Brock twice as often. (Nobody orders it until the crew owns a blender.)
            foreach (var name in new[] { "Brock", "Brock", "Gary", "Priya", "Kevin" })
            {
                var customer = Load<CustomerDefinition>($"Customers/{name}");
                var want = name == "Brock" ? 2 : 1;
                if (customer == null || customer.WantedProducts.FindAll(p => p == powder).Count >= want)
                    continue;
                customer.WantedProducts.Add(powder);
                EditorUtility.SetDirty(customer);
            }
            var whey = Load<ProductDefinition>("Whey");
            var citizens = Load<CitizenRoster>("CitizenRoster");
            if (citizens != null)
            {
                foreach (var citizen in citizens.Citizens)
                    if (citizen.Likes.Contains(whey) && !citizen.Likes.Contains(powder))
                        citizen.Likes.Add(powder);
                EditorUtility.SetDirty(citizens);
            }

            // --- packing it: rinsed kale smoothie bags, like whey.
            var cover = HeatSetupBuilder.LoadOrCreate<CoverDefinition>($"{k_Folder}/Cover_HomemadeBag.asset", c =>
            {
                EditorUtility.CopySerialized(kale, c);
                c.Id = "homemade_bag";
                c.PluralName = "kale bags (homemade)";
                c.WarningLine = "That's a lot of smoothies for one street. Inspectors are eyeing kale bags.";
            });
            cover.Product = powder;
            cover.Grocery = null; // the kale bag cover already sells and pours the smoothies
            EditorUtility.SetDirty(cover);
            var so = new SerializedObject(disguises);
            Append(so.FindProperty("m_Covers"), cover);
            so.ApplyModifiedPropertiesWithoutUndo();

            // --- the catalogue entry (appended).
            var upgrade = HeatSetupBuilder.LoadOrCreate<UpgradeDefinition>($"{k_Data}/Progress/Upgrade_blender.asset", u =>
            {
                u.Id = "blender";
                u.DisplayName = "Blender setup";
                u.Description = "An industrial blender, a heat lamp and a stack of empty tubs. Turns milk into your own protein powder. Garage only. Very, very loud.";
                u.Cost = 400;
                u.Tier = 2;
                u.RequiredRank = 1;
                u.RequiresLoanPaid = true;
                u.Effect = UpgradeEffect.Blender;
                u.Kind = CatalogueKind.Furniture;
            });
            upgrade.Requires = garage;
            EditorUtility.SetDirty(upgrade);
            if (!progress.Upgrades.Contains(upgrade))
                progress.Upgrades.Add(upgrade);
            progress.Homemade = powder;
            EditorUtility.SetDirty(progress);
            var upgradeIndex = progress.Upgrades.IndexOf(upgrade);

            var sound = AddSound(SoundId.BlenderLoop);

            // --- the blender and its director.
            Remove(k_Root);
            Remove(k_Lab);
            var station = BuildBlender(upgradeIndex);
            var lab = new GameObject(k_Lab);
            lab.AddComponent<NetworkObject>();
            var labSo = new SerializedObject(lab.AddComponent<BlendDirector>());
            labSo.FindProperty("m_Settings").objectReferenceValue = settings;
            labSo.FindProperty("m_Milk").objectReferenceValue = milk;
            labSo.FindProperty("m_Powder").objectReferenceValue = powder;
            labSo.FindProperty("m_Station").objectReferenceValue = station;
            labSo.ApplyModifiedPropertiesWithoutUndo();

            // --- the hands-on view, next to the sink's.
            var parent = sink.transform.parent;
            var old = parent != null ? parent.Find("BlendUI") : null;
            if (old != null)
                Object.DestroyImmediate(old.gameObject);
            var ui = new GameObject("BlendUI");
            ui.transform.SetParent(parent, false);
            var document = ui.AddComponent<UIDocument>();
            var sinkDocument = sink.GetComponent<UIDocument>();
            document.panelSettings = sinkDocument.panelSettings;
            document.sortingOrder = sinkDocument.sortingOrder;
            var uiSo = new SerializedObject(ui.AddComponent<BlendSession>());
            uiSo.FindProperty("m_MilkMaterial").objectReferenceValue = HeatSetupBuilder.LoadOrCreateMaterial("Blend_Milk", new Color(0.97f, 0.95f, 0.88f));
            uiSo.FindProperty("m_BottleMaterial").objectReferenceValue = HeatSetupBuilder.LoadOrCreateMaterial("Blend_Bottle", new Color(0.85f, 0.92f, 0.98f));
            uiSo.FindProperty("m_PowderMaterial").objectReferenceValue = HeatSetupBuilder.LoadOrCreateMaterial("Blend_Powder", new Color(0.97f, 0.94f, 0.86f));
            uiSo.ApplyModifiedPropertiesWithoutUndo();

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"Homemade powder: product #{catalog.IndexOf(powder)}, catalogue #{upgradeIndex}, sound {(sound ? "made" : "missing")}, " +
                   $"UI {(document.panelSettings != null ? "ok" : "has no panel settings")}.";
        }

        static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>($"{k_Data}/{path}.asset");

        static void Append(SerializedProperty array, Object value)
        {
            for (var i = 0; i < array.arraySize; i++)
                if (array.GetArrayElementAtIndex(i).objectReferenceValue == value)
                    return;
            array.arraySize++;
            array.GetArrayElementAtIndex(array.arraySize - 1).objectReferenceValue = value;
        }

        static void Remove(string name)
        {
            foreach (var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
                if (root.name == name)
                    Object.DestroyImmediate(root);
        }

        /// <summary>One new clip and its bank entry; the other sounds and their tuned volumes stay as they are.</summary>
        static bool AddSound(SoundId id)
        {
            var path = FeelSetupBuilder.ClipPath(id);
            File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(Application.dataPath), path), SoundSynth.ToWav(SoundSynth.Generate(id)));
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(path) is AudioImporter importer)
            {
                importer.forceToMono = true;
                var sample = importer.defaultSampleSettings;
                sample.loadType = AudioClipLoadType.DecompressOnLoad;
                sample.compressionFormat = AudioCompressionFormat.PCM;
                importer.defaultSampleSettings = sample;
                importer.SaveAndReimport();
            }
            var bank = Load<SoundBank>("Audio/SoundBank");
            if (bank == null)
                return false;
            var entry = bank.Find(id);
            if (entry == null)
            {
                entry = SoundBank.Default(id);
                bank.Entries = new List<SoundBank.Entry>(bank.Entries) { entry }.ToArray();
            }
            entry.Clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            EditorUtility.SetDirty(bank);
            return entry.Clip != null;
        }

        // ================================================================ the model (primitives, until there's a proper one)

        static BlenderStation BuildBlender(int upgradeIndex)
        {
            var root = new GameObject(k_Root);
            root.transform.position = new Vector3(15f, 0f, 4f); // hidden until it's put up
            var t = root.transform;
            var steel = HeatSetupBuilder.LoadOrCreateMaterial("Blend_Steel", new Color(0.62f, 0.65f, 0.68f));
            var dark = HeatSetupBuilder.LoadOrCreateMaterial("Blend_Dark", new Color(0.16f, 0.17f, 0.19f));
            var red = HeatSetupBuilder.LoadOrCreateMaterial("Blend_Red", new Color(0.8f, 0.2f, 0.16f));
            var amber = HeatSetupBuilder.LoadOrCreateMaterial("Blend_Lamp", new Color(1f, 0.72f, 0.3f));
            var label = HeatSetupBuilder.LoadOrCreateMaterial("Blend_Label", new Color(0.96f, 0.91f, 0.74f));
            var swirl = HeatSetupBuilder.LoadOrCreateMaterial("Blend_Milk", new Color(0.97f, 0.95f, 0.88f));
            amber.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            amber.EnableKeyword("_EMISSION");
            amber.SetColor("_EmissionColor", new Color(1.6f, 0.9f, 0.3f));
            EditorUtility.SetDirty(amber);
            const float top = BlenderLayout.TableHeight;

            // A steel kitchen table with a shelf.
            Solid(t, "Top", new Vector3(0.08f, top - 0.02f, 0f), new Vector3(1.4f, 0.04f, 0.66f), steel);
            HeatSetupBuilder.Part(t, PrimitiveType.Cube, "Shelf", new Vector3(0.08f, 0.28f, 0f), new Vector3(1.3f, 0.03f, 0.58f), steel);
            for (var i = 0; i < 4; i++)
                Solid(t, "Leg", new Vector3(0.08f + (i % 2 == 0 ? -0.66f : 0.66f), (top - 0.04f) * 0.5f, i < 2 ? -0.29f : 0.29f), new Vector3(0.05f, top - 0.04f, 0.05f), dark);

            // The motor block, with a big red button and a badge.
            var jugBase = BlenderLayout.JugBase;
            Solid(t, "Motor", new Vector3(jugBase.x, (top + jugBase.y) * 0.5f, 0f), new Vector3(0.36f, jugBase.y - top, 0.34f), dark);
            var button = HeatSetupBuilder.Part(t, PrimitiveType.Cylinder, "Button", new Vector3(jugBase.x + 0.12f, top + 0.06f, 0.175f), new Vector3(0.055f, 0.012f, 0.055f), red);
            button.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            FrontText(t, "BLEND-O-MATIC", new Vector3(jugBase.x, top + 0.15f, 0.173f), 0.0085f, new Color(1f, 0.82f, 0.35f));
            FrontText(t, "not for smoothies", new Vector3(jugBase.x - 0.05f, top + 0.06f, 0.173f), 0.006f, Color.white);

            // The jug (see-through) with its handle.
            var jug = new GameObject("Jug").transform;
            jug.SetParent(t, false);
            var grab = jug.gameObject.AddComponent<BoxCollider>(); // so looking at the jug works as well as the table
            grab.center = BlenderLayout.JugBase + new Vector3(-0.03f, BlenderLayout.JugHeight * 0.5f, 0f);
            grab.size = new Vector3(BlenderLayout.JugRadius * 2f + 0.08f, BlenderLayout.JugHeight, BlenderLayout.JugRadius * 2f);
            var h = BlenderLayout.JugHeight;
            var r = BlenderLayout.JugRadius;
            var glass = HeatSetupBuilder.Part(jug, PrimitiveType.Cylinder, "Glass", jugBase + new Vector3(0f, h * 0.5f, 0f), new Vector3(r * 2f, h * 0.5f, r * 2f), Glass());
            glass.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            HeatSetupBuilder.Part(jug, PrimitiveType.Cylinder, "Ring", jugBase + new Vector3(0f, 0.012f, 0f), new Vector3(r * 2.2f, 0.014f, r * 2.2f), steel);
            HeatSetupBuilder.Part(jug, PrimitiveType.Cube, "Handle", jugBase + new Vector3(-r - 0.06f, h * 0.5f, 0f), new Vector3(0.025f, h * 0.6f, 0.04f), dark);
            HeatSetupBuilder.Part(jug, PrimitiveType.Cube, "HandleTop", jugBase + new Vector3(-r - 0.03f, h * 0.78f, 0f), new Vector3(0.07f, 0.025f, 0.04f), dark);
            HeatSetupBuilder.Part(jug, PrimitiveType.Cube, "HandleBottom", jugBase + new Vector3(-r - 0.03f, h * 0.22f, 0f), new Vector3(0.07f, 0.025f, 0.04f), dark);
            var mix = HeatSetupBuilder.Part(jug, PrimitiveType.Cylinder, "Swirl", jugBase + new Vector3(0f, h * 0.36f, 0f), new Vector3(r * 1.7f, h * 0.34f, r * 1.7f), swirl);
            mix.SetActive(false);

            // The drying corner: a tray under a heat lamp.
            var tray = BlenderLayout.Tray;
            HeatSetupBuilder.Part(t, PrimitiveType.Cube, "Tray", tray + new Vector3(0f, -0.008f, 0f), new Vector3(0.36f, 0.02f, 0.28f), dark);
            HeatSetupBuilder.Part(t, PrimitiveType.Cylinder, "LampPole", new Vector3(tray.x + 0.22f, top + 0.24f, -0.22f), new Vector3(0.025f, 0.24f, 0.025f), steel);
            var arm = HeatSetupBuilder.Part(t, PrimitiveType.Cube, "LampArm", new Vector3(tray.x + 0.11f, top + 0.48f, -0.09f), new Vector3(0.025f, 0.025f, 0.35f), steel);
            arm.transform.localRotation = Quaternion.Euler(0f, -40f, 0f);
            HeatSetupBuilder.Part(t, PrimitiveType.Cylinder, "LampShade", tray + new Vector3(0f, 0.43f, 0f), new Vector3(0.18f, 0.045f, 0.18f), red);
            HeatSetupBuilder.Part(t, PrimitiveType.Sphere, "LampBulb", tray + new Vector3(0f, 0.385f, 0f), new Vector3(0.11f, 0.07f, 0.11f), amber);

            // Tubs on the shelf, in the flavour's colour.
            var labels = new List<Object>();
            for (var i = 0; i < 4; i++)
            {
                var x = -0.35f + i * 0.28f;
                HeatSetupBuilder.Part(t, PrimitiveType.Cylinder, "Tub", new Vector3(x, 0.42f, 0.1f), new Vector3(0.2f, 0.125f, 0.2f), dark);
                labels.Add(HeatSetupBuilder.Part(t, PrimitiveType.Cylinder, "TubLabel", new Vector3(x, 0.41f, 0.1f), new Vector3(0.206f, 0.06f, 0.206f), label).GetComponent<Renderer>());
                HeatSetupBuilder.Part(t, PrimitiveType.Cylinder, "TubLid", new Vector3(x, 0.555f, 0.1f), new Vector3(0.21f, 0.015f, 0.21f), red);
            }

            var station = root.AddComponent<BlenderStation>();
            var so = new SerializedObject(station);
            so.FindProperty("m_Jug").objectReferenceValue = jug;
            so.FindProperty("m_Swirl").objectReferenceValue = mix.transform;
            HeatSetupBuilder.SetArray(so.FindProperty("m_Labels"), labels.ToArray());
            so.ApplyModifiedPropertiesWithoutUndo();

            FurnitureSetupBuilder.Make(root, k_FurnitureId, "Blender setup");
            var furniture = new SerializedObject(root.GetComponent<Furniture>());
            furniture.FindProperty("m_RequiresUpgrade").intValue = upgradeIndex;
            furniture.FindProperty("m_OnlyIn").stringValue = "Garage";
            furniture.FindProperty("m_Height").floatValue = 1.45f;
            furniture.ApplyModifiedPropertiesWithoutUndo();
            root.AddComponent<NavMeshModifier>().ignoreFromBuild = true; // it carves its own hole wherever it stands
            World.HideoutPiece.Dress(root, World.HideoutPiece.Kind.Blender);
            return station;
        }

        static void FrontText(Transform parent, string text, Vector3 position, float size, Color color)
        {
            var mesh = HeatSetupBuilder.Label(parent, text, position, size, color);
            foreach (var behaviour in mesh.GetComponents<MonoBehaviour>())
                Object.DestroyImmediate(behaviour); // printed on the front, not floating towards the camera
            mesh.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        }

        static void Solid(Transform parent, string name, Vector3 position, Vector3 size, Material material) =>
            HeatSetupBuilder.Part(parent, PrimitiveType.Cube, name, position, size, material).AddComponent<BoxCollider>();

        static Material Glass()
        {
            var material = HeatSetupBuilder.LoadOrCreateMaterial("Blend_Glass", new Color(0.75f, 0.9f, 1f, 0.25f));
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Smoothness", 0.85f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
