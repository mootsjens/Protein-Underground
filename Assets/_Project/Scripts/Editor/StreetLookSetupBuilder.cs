using System.Collections.Generic;
using ProteinUnderground.Player;
using ProteinUnderground.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProteinUnderground.Editor
{
    /// <summary>
    /// 0.1.14: runs the 0.1.13 setup, then gives the street a chunky cartoon look (all shapes and colours made here):
    /// warm asphalt with patches and manholes, bold painted lines and zebra crossings, chunky kerbs, and fat cartoon street lamps
    /// that still light the street at night. Floating labels are hidden at runtime (<see cref="NameTag"/>); the co-op's name goes
    /// flat on its shop front, and free-standing signs get a board and posts, so no text floats in the air.
    /// The road markings, patches and kerbs are merged into a few meshes (one per colour) to keep draw calls low.
    /// </summary>
    public static class StreetLookSetupBuilder
    {
        const string k_Folder = "Assets/_Project/Art/Street";
        const string k_Root = "StreetLook";

        const float k_MainHalf = 5f;      // GreyboxBuilder.k_MainStreetHalfWidth
        const float k_CrossHalf = 4f;     // GreyboxBuilder.k_CrossStreetHalfWidth
        const float k_TownHalf = 60f;     // GreyboxBuilder.k_TownHalf
        static readonly float[] k_CrossZ = { -25f, 25f };
        const float k_RoadTop = 0.032f;   // top of the street boxes
        const float k_Paint = 0.006f;     // paint and patches sit this far above the asphalt

        [MenuItem("Protein Underground/Set Up Cartoon Street (0.1.14)", priority = 16)]
        public static void SetupMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            Debug.Log(Setup());
        }

        public static string Setup()
        {
            var guideReport = RonGuideSetupBuilder.Setup();
            if (!AssetDatabase.IsValidFolder(k_Folder))
                AssetDatabase.CreateFolder("Assets/_Project/Art", "Street");

            var old = GameObject.Find(k_Root);
            if (old != null)
                Object.DestroyImmediate(old);
            var root = new GameObject(k_Root).transform;

            var asphalt = Mat("CT_Asphalt", new Color(0.35f, 0.33f, 0.36f));
            var road = Retint(asphalt);
            var pieces = BuildRoad(root);
            var lamps = RestyleLamps();
            var signs = FixSigns();

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"{guideReport} Cartoon street: {road} road surfaces repainted, {pieces} painted lines, patches and kerb pieces " +
                   $"(merged), {lamps} cartoon lamps, {signs} signs fixed to boards or walls; floating labels hidden.";
        }

        // ------------------------------------------------------------------ road

        static int Retint(Material asphalt)
        {
            var count = 0;
            foreach (var renderer in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID))
            {
                var name = renderer.gameObject.name;
                if (name == "MainStreet" || name.StartsWith("CrossStreet_") || name == "Driveway")
                {
                    renderer.sharedMaterial = asphalt;
                    count++;
                }
            }
            return count;
        }

        /// <summary>Everything painted or laid on the road, collected per material and merged.</summary>
        sealed class Batch
        {
            readonly Dictionary<Material, List<CombineInstance>> m_Parts = new Dictionary<Material, List<CombineInstance>>();
            readonly Mesh m_Cube;
            readonly Mesh m_Cylinder;
            public int Count;

            public Batch()
            {
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                m_Cube = cube.GetComponent<MeshFilter>().sharedMesh;
                Object.DestroyImmediate(cube);
                var cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                m_Cylinder = cylinder.GetComponent<MeshFilter>().sharedMesh;
                Object.DestroyImmediate(cylinder);
            }

            public void Box(Material material, Vector3 centre, Vector3 size, float yaw = 0f) =>
                Add(material, m_Cube, Matrix4x4.TRS(centre, Quaternion.Euler(0f, yaw, 0f), size));

            public void Disc(Material material, Vector3 centre, float diameter, float height) =>
                Add(material, m_Cylinder, Matrix4x4.TRS(centre, Quaternion.identity, new Vector3(diameter, height * 0.5f, diameter)));

            void Add(Material material, Mesh mesh, Matrix4x4 matrix)
            {
                if (!m_Parts.TryGetValue(material, out var list))
                    m_Parts[material] = list = new List<CombineInstance>();
                list.Add(new CombineInstance { mesh = mesh, transform = matrix });
                Count++;
            }

            public void Build(Transform parent, string prefix)
            {
                foreach (var pair in m_Parts)
                {
                    var mesh = new Mesh { name = $"{prefix}_{pair.Key.name}", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                    mesh.CombineMeshes(pair.Value.ToArray(), true, true);
                    mesh.RecalculateBounds();
                    var path = $"{k_Folder}/{mesh.name}.asset";
                    AssetDatabase.DeleteAsset(path);
                    AssetDatabase.CreateAsset(mesh, path);
                    var go = new GameObject(mesh.name);
                    go.transform.SetParent(parent, false);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = go.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = pair.Key;
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
                }
            }
        }

        static int BuildRoad(Transform root)
        {
            var yellow = Mat("CT_LineYellow", new Color(1f, 0.79f, 0.16f));
            var white = Mat("CT_LineWhite", new Color(0.97f, 0.95f, 0.88f));
            var patchDark = Mat("CT_PatchDark", new Color(0.27f, 0.25f, 0.29f));
            var patchLight = Mat("CT_PatchLight", new Color(0.43f, 0.40f, 0.41f));
            var manhole = Mat("CT_Manhole", new Color(0.2f, 0.21f, 0.25f));
            var kerb = Mat("CT_Kerb", new Color(0.84f, 0.80f, 0.73f));
            var gutter = Mat("CT_Gutter", new Color(0.55f, 0.52f, 0.5f));

            var paint = new Batch();
            var y = k_RoadTop + k_Paint * 0.5f;

            // Main street (north-south): a dashed yellow middle line and solid white edges, broken at the crossings.
            foreach (var (from, to) in Free(-k_TownHalf, k_TownHalf, k_CrossZ, k_CrossHalf + 3.4f))
            {
                for (var z = from + 0.6f; z + 2.2f <= to; z += 4.5f)
                    paint.Box(yellow, new Vector3(0f, y, z + 1.1f), new Vector3(0.26f, k_Paint, 2.2f));
                foreach (var side in new[] { -1f, 1f })
                    paint.Box(white, new Vector3(side * (k_MainHalf - 0.45f), y, (from + to) * 0.5f), new Vector3(0.18f, k_Paint, to - from));
            }
            // Cross streets (east-west), the same.
            foreach (var cz in k_CrossZ)
            {
                foreach (var (from, to) in Free(-k_TownHalf, k_TownHalf, new[] { 0f }, k_MainHalf + 3.4f))
                {
                    for (var x = from + 0.6f; x + 2.2f <= to; x += 4.5f)
                        paint.Box(yellow, new Vector3(x + 1.1f, y, cz), new Vector3(2.2f, k_Paint, 0.26f));
                    foreach (var side in new[] { -1f, 1f })
                        paint.Box(white, new Vector3((from + to) * 0.5f, y, cz + side * (k_CrossHalf - 0.45f)), new Vector3(to - from, k_Paint, 0.18f));
                }
                // Fat zebra crossings on all four sides of the junction.
                foreach (var side in new[] { -1f, 1f })
                {
                    var zc = cz + side * (k_CrossHalf + 1.7f);
                    for (var x = -k_MainHalf + 0.7f; x <= k_MainHalf - 0.5f; x += 1.05f)
                        paint.Box(white, new Vector3(x, y, zc), new Vector3(0.6f, k_Paint, 2.4f));
                    var xc = side * (k_MainHalf + 1.7f);
                    for (var z = cz - k_CrossHalf + 0.7f; z <= cz + k_CrossHalf - 0.5f; z += 1.05f)
                        paint.Box(white, new Vector3(xc, y, z), new Vector3(2.4f, k_Paint, 0.6f));
                }
            }

            // Patched asphalt and a few manholes (seeded, so every rebuild looks the same).
            var random = new System.Random(1414);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            for (var i = 0; i < 46; i++)
            {
                Vector3 at;
                if (i % 3 == 0)
                    at = new Vector3(R(-k_TownHalf + 3f, k_TownHalf - 3f), 0f, k_CrossZ[i % 2] + R(-k_CrossHalf + 1f, k_CrossHalf - 1f));
                else
                    at = new Vector3(R(-k_MainHalf + 1f, k_MainHalf - 1f), 0f, R(-k_TownHalf + 3f, k_TownHalf - 3f));
                at.y = k_RoadTop + k_Paint * 0.25f;
                paint.Box(i % 2 == 0 ? patchDark : patchLight, at, new Vector3(R(0.7f, 2.6f), k_Paint * 0.5f, R(0.6f, 1.8f)), R(-25f, 25f));
            }
            foreach (var at in new[] { new Vector3(-2.2f, 0f, -42f), new Vector3(2.4f, 0f, -8f), new Vector3(-2.6f, 0f, 41f), new Vector3(-30f, 0f, 26.5f), new Vector3(33f, 0f, -23.6f) })
                paint.Disc(manhole, new Vector3(at.x, k_RoadTop + k_Paint * 0.5f, at.z), 1f, k_Paint);

            // Chunky kerbs along every road edge, dropped at the junctions and the garage driveway.
            var kerbs = new Batch();
            const float kerbH = 0.14f, kerbW = 0.32f;
            foreach (var side in new[] { -1f, 1f })
            {
                var x = side * (k_MainHalf + kerbW * 0.5f);
                var gaps = side > 0 ? new[] { k_CrossZ[0], 0f, k_CrossZ[1] } : k_CrossZ;
                foreach (var (from, to) in Free(-k_TownHalf, k_TownHalf, gaps, k_CrossHalf + 0.3f))
                {
                    kerbs.Box(kerb, new Vector3(x, kerbH * 0.5f, (from + to) * 0.5f), new Vector3(kerbW, kerbH, to - from));
                    kerbs.Box(gutter, new Vector3(side * (k_MainHalf - 0.12f), k_RoadTop + k_Paint * 0.5f, (from + to) * 0.5f), new Vector3(0.24f, k_Paint, to - from));
                }
            }
            foreach (var cz in k_CrossZ)
            {
                foreach (var side in new[] { -1f, 1f })
                {
                    var z = cz + side * (k_CrossHalf + kerbW * 0.5f);
                    foreach (var (from, to) in Free(-k_TownHalf, k_TownHalf, new[] { 0f }, k_MainHalf + 0.3f))
                    {
                        kerbs.Box(kerb, new Vector3((from + to) * 0.5f, kerbH * 0.5f, z), new Vector3(to - from, kerbH, kerbW));
                        kerbs.Box(gutter, new Vector3((from + to) * 0.5f, k_RoadTop + k_Paint * 0.5f, cz + side * (k_CrossHalf - 0.12f)), new Vector3(to - from, k_Paint, 0.24f));
                    }
                }
            }

            paint.Build(root, "StreetPaint");
            kerbs.Build(root, "StreetKerb");
            // The kerbs are low enough to step over (the player's step offset is 0.4 m); give them one merged collider each side.
            foreach (Transform child in root)
            {
                if (child.name.StartsWith("StreetKerb_CT_Kerb"))
                    child.gameObject.AddComponent<MeshCollider>();
            }
            return paint.Count + kerbs.Count;
        }

        /// <summary>The stretches of [from, to] left after cutting out ±halfGap around each centre.</summary>
        static List<(float from, float to)> Free(float from, float to, float[] centres, float halfGap)
        {
            var cuts = new List<float>(centres);
            cuts.Sort();
            var result = new List<(float, float)>();
            var start = from;
            foreach (var c in cuts)
            {
                if (c - halfGap > start)
                    result.Add((start, c - halfGap));
                start = Mathf.Max(start, c + halfGap);
            }
            if (to > start)
                result.Add((start, to));
            return result;
        }

        // ------------------------------------------------------------------ lamps

        static int RestyleLamps()
        {
            var group = GameObject.Find("StreetLamps");
            var cycle = Object.FindAnyObjectByType<DayNightLighting>(FindObjectsInactive.Include);
            if (group == null || cycle == null)
                return 0;
            var teal = Mat("CT_LampTeal", new Color(0.13f, 0.36f, 0.38f));
            var gold = Mat("CT_LampGold", new Color(0.98f, 0.74f, 0.22f));
            var bulbOff = Mat("CT_LampBulbOff", new Color(0.93f, 0.9f, 0.78f));
            // Lit: a flat, bright, unlit glow (cartoon lamps don't need shading to read as "on").
            var glowPath = $"{k_Folder}/CT_LampGlow.mat";
            var bulbOn = AssetDatabase.LoadAssetAtPath<Material>(glowPath);
            if (bulbOn == null)
            {
                bulbOn = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(bulbOn, glowPath);
            }
            bulbOn.SetColor("_BaseColor", new Color(1f, 0.88f, 0.55f));
            EditorUtility.SetDirty(bulbOn);

            var bulbs = new List<Object>();
            foreach (Transform lamp in group.transform)
            {
                for (var i = lamp.childCount - 1; i >= 0; i--)
                {
                    var child = lamp.GetChild(i);
                    if (child.name != "Light")
                        Object.DestroyImmediate(child.gameObject);
                }
                // Towards the middle of the nearest street.
                var p = lamp.position;
                var nearestCross = Mathf.Abs(p.z - k_CrossZ[0]) < Mathf.Abs(p.z - k_CrossZ[1]) ? k_CrossZ[0] : k_CrossZ[1];
                var onMain = Mathf.Abs(Mathf.Abs(p.x) - (k_MainHalf + 0.8f)) < 0.5f;
                var towards = onMain ? new Vector3(-Mathf.Sign(p.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(nearestCross - p.z));
                lamp.rotation = Quaternion.LookRotation(towards);

                // A fat base, a gold collar, a slightly tapered pole, a hooked arm and a big round lantern.
                HeatSetupBuilder.Part(lamp, PrimitiveType.Cylinder, "Base", new Vector3(0f, 0.22f, 0f), new Vector3(0.56f, 0.22f, 0.56f), teal);
                HeatSetupBuilder.Part(lamp, PrimitiveType.Cylinder, "Collar", new Vector3(0f, 0.5f, 0f), new Vector3(0.38f, 0.06f, 0.38f), gold);
                HeatSetupBuilder.Part(lamp, PrimitiveType.Cylinder, "PoleLow", new Vector3(0f, 1.3f, 0f), new Vector3(0.26f, 0.8f, 0.26f), teal);
                HeatSetupBuilder.Part(lamp, PrimitiveType.Cylinder, "Band", new Vector3(0f, 2.1f, 0f), new Vector3(0.3f, 0.05f, 0.3f), gold);
                HeatSetupBuilder.Part(lamp, PrimitiveType.Cylinder, "PoleHigh", new Vector3(0f, 3.05f, 0f), new Vector3(0.19f, 0.95f, 0.19f), teal);
                HeatSetupBuilder.Part(lamp, PrimitiveType.Sphere, "Knob", new Vector3(0f, 4.05f, 0f), new Vector3(0.3f, 0.3f, 0.3f), gold);
                var arm1 = HeatSetupBuilder.Part(lamp, PrimitiveType.Cube, "Arm", new Vector3(0f, 4.12f, 0.45f), new Vector3(0.14f, 0.14f, 0.85f), teal);
                arm1.transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);
                var arm2 = HeatSetupBuilder.Part(lamp, PrimitiveType.Cube, "ArmTip", new Vector3(0f, 4.08f, 1.0f), new Vector3(0.14f, 0.14f, 0.4f), teal);
                arm2.transform.localRotation = Quaternion.Euler(30f, 0f, 0f);
                HeatSetupBuilder.Part(lamp, PrimitiveType.Cylinder, "Hanger", new Vector3(0f, 3.88f, 1.15f), new Vector3(0.08f, 0.12f, 0.08f), gold);
                HeatSetupBuilder.Part(lamp, PrimitiveType.Cylinder, "Hat", new Vector3(0f, 3.72f, 1.15f), new Vector3(0.78f, 0.07f, 0.78f), teal);
                HeatSetupBuilder.Part(lamp, PrimitiveType.Sphere, "HatTop", new Vector3(0f, 3.78f, 1.15f), new Vector3(0.6f, 0.2f, 0.6f), teal);
                var bulb = HeatSetupBuilder.Part(lamp, PrimitiveType.Sphere, "Bulb", new Vector3(0f, 3.47f, 1.15f), new Vector3(0.55f, 0.5f, 0.55f), bulbOff);
                bulb.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                bulbs.Add(bulb.GetComponent<Renderer>());
                var light = lamp.Find("Light");
                if (light != null)
                    light.localPosition = new Vector3(0f, 3.25f, 1.15f);
            }
            var so = new SerializedObject(cycle);
            HeatSetupBuilder.SetArray(so.FindProperty("m_Bulbs"), bulbs.ToArray());
            so.FindProperty("m_BulbOn").objectReferenceValue = bulbOn;
            so.FindProperty("m_BulbOff").objectReferenceValue = bulbOff;
            so.ApplyModifiedPropertiesWithoutUndo();
            return bulbs.Count;
        }

        // ------------------------------------------------------------------ signs

        static int FixSigns()
        {
            var fixedCount = 0;
            var board = Mat("CT_SignBoard", new Color(0.25f, 0.2f, 0.16f));
            var post = Mat("CT_SignPost", new Color(0.35f, 0.27f, 0.2f));
            var cream = Mat("CT_SignCream", new Color(0.97f, 0.94f, 0.82f));

            // The co-op's name and motto go flat on its shop front, on a cream board.
            var coop = GameObject.Find("GreenLeafCoop");
            if (coop != null)
            {
                foreach (var text in coop.GetComponentsInChildren<TextMesh>(true))
                {
                    if (text.transform.parent != coop.transform || (text.text != "GREEN LEAF CO-OP" && !text.text.StartsWith("Plants.")))
                        continue;
                    var tag = text.GetComponent<NameTag>();
                    if (tag != null)
                        Object.DestroyImmediate(tag);
                    text.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // read from the street
                    text.GetComponent<Renderer>().enabled = true;
                    var big = text.text == "GREEN LEAF CO-OP";
                    var plate = HeatSetupBuilder.Part(coop.transform, PrimitiveType.Cube, $"SignBoard_{(big ? "Name" : "Motto")}",
                        text.transform.localPosition + new Vector3(0f, 0f, -0.06f), big ? new Vector3(5.2f, 0.75f, 0.05f) : new Vector3(3.6f, 0.36f, 0.05f), cream);
                    plate.name = plate.name; // keeps the inspector tidy
                    fixedCount++;
                }
            }

            // Free-standing flat signs (the town gate, Edda's farm gate, the fridge's joke): a board behind them, and posts
            // down to the ground when nothing holds them up.
            foreach (var text in Object.FindObjectsByType<TextMesh>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID))
            {
                if (text.GetComponent<NameTag>() != null || text.transform.root.name == k_Root)
                    continue;
                var name = text.text;
                if (name.Contains("DEFINITELY JUST TOFU"))
                {
                    // Painted on the fridge door instead of hovering over the fridge.
                    text.transform.localPosition = new Vector3(0f, 1.75f, 0.47f);
                    text.characterSize = 0.0145f;
                    text.color = new Color(0.2f, 0.45f, 0.2f);
                    fixedCount++;
                    continue;
                }
                var free = name.StartsWith("THE BURROWS") || name.StartsWith("CHECKPOINT") || name.StartsWith("GRANNY EDDA'S FARM");
                if (!free)
                    continue;
                var t = text.transform;
                var size = EstimateSize(text);
                var parent = t.parent;
                var holder = new GameObject($"SignBoard_{name.Split('\n')[0]}").transform;
                holder.SetParent(parent, false);
                holder.SetPositionAndRotation(t.position, t.rotation);
                HeatSetupBuilder.Part(holder, PrimitiveType.Cube, "Board", new Vector3(0f, 0f, 0.06f),
                    new Vector3(size.x + 0.4f, size.y + 0.25f, 0.08f), board);
                var bottom = t.position.y - (size.y + 0.25f) * 0.5f;
                if (bottom > 0.3f)
                {
                    foreach (var side in new[] { -1f, 1f })
                    {
                        HeatSetupBuilder.Part(holder, PrimitiveType.Cylinder, "Post", new Vector3(side * (name.StartsWith("GRANNY") ? size.x * 0.5f + 0.05f : k_MainHalf + 0.5f), -bottom * 0.5f - (size.y + 0.25f) * 0.5f, 0.1f),
                            new Vector3(0.16f, (t.position.y) * 0.5f, 0.16f), post);
                    }
                }
                fixedCount++;
            }
            return fixedCount;
        }

        static Vector2 EstimateSize(TextMesh text)
        {
            var lines = text.text.Split('\n');
            var longest = 0;
            foreach (var line in lines)
                longest = Mathf.Max(longest, line.Length);
            var unit = text.characterSize * text.fontSize * 0.1f * text.transform.lossyScale.x;
            return new Vector2(longest * unit * 0.62f, lines.Length * unit * 1.05f);
        }

        static Material Mat(string name, Color color)
        {
            var path = $"{k_Folder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.08f); // matte and flat: the cartoon look
            material.SetFloat("_EnvironmentReflections", 0f);
            material.SetFloat("_SpecularHighlights", 0f);
            material.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            material.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
