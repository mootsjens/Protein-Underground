using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ProteinUnderground.Editor
{
    /// <summary>
    /// The Unity half of the art pipeline (see docs/ART_PIPELINE.md). Tools/ArtPipeline/optimize_model.py writes
    /// Assets/_Project/Art/Models/&lt;Name&gt;/&lt;Name&gt;.fbx, an optional &lt;Name&gt;_Albedo.png and &lt;Name&gt;_report.json.
    /// The postprocessor below sets their import settings; the menu item makes a URP material and a prefab for each model:
    /// a logic root with a simple collider, and the model as a child called "Visual", so gameplay scripts and network
    /// components go on the root and the visual can be swapped later without touching them.
    /// </summary>
    public class ModelImportPipeline : AssetPostprocessor
    {
        public const string ModelsFolder = "Assets/_Project/Art/Models";
        const string k_VisualName = "Visual";

        static bool InModels(string path) => path.Replace('\\', '/').StartsWith(ModelsFolder + "/");

        void OnPreprocessModel()
        {
            if (!InModels(assetPath))
                return;
            var importer = (ModelImporter)assetImporter;
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.bakeAxisConversion = true;   // Blender +Z up / -Y front becomes Unity +Y up / +Z forward, with no root rotation
            importer.importCameras = false;
            importer.importLights = false;
            importer.importVisibility = false;
            importer.importBlendShapes = false;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.meshCompression = ModelImporterMeshCompression.Medium;
            importer.isReadable = false;
            importer.importNormals = ModelImporterNormals.Import;
            importer.materialImportMode = ModelImporterMaterialImportMode.None; // our own URP material instead
            importer.addCollider = false;
        }

        void OnPreprocessTexture()
        {
            var albedo = assetPath.EndsWith("_Albedo.png");
            var metallic = assetPath.EndsWith("_MetallicSmooth.png"); // red = metallic, alpha = smoothness (data, not colour)
            if (!InModels(assetPath) || (!albedo && !metallic))
                return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = albedo;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.alphaSource = albedo ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput;
        }

        [System.Serializable]
        class Report
        {
            public string name;
            public string category;
            public int triangles_before;
            public int[] triangles_after;
            public float[] size_metres;
            public string texture;
        }

        [MenuItem("Protein Underground/Art/Make Prefabs From Optimised Models", priority = 40)]
        public static void MakeAllMenu() => Debug.Log(MakeAll());

        /// <summary>Material and prefab for every model folder; safe to run again (the root and anything added to it stay).</summary>
        public static string MakeAll()
        {
            if (!AssetDatabase.IsValidFolder(ModelsFolder))
                return "No models yet.";
            var lines = new List<string>();
            foreach (var folder in AssetDatabase.GetSubFolders(ModelsFolder))
                lines.Add(Make(Path.GetFileName(folder)));
            AssetDatabase.SaveAssets();
            return lines.Count == 0 ? "No models yet." : string.Join("\n", lines);
        }

        public static string Make(string name)
        {
            var folder = $"{ModelsFolder}/{name}";
            var modelPath = $"{folder}/{name}.fbx";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (model == null)
                return $"{name}: no {name}.fbx, skipped.";
            var reportPath = $"{folder}/{name}_report.json";
            var report = File.Exists(reportPath) ? JsonUtility.FromJson<Report>(File.ReadAllText(reportPath)) : new Report();

            // URP material: the baked texture if there is one, else a plain palette colour to tint by hand.
            var matPath = $"{folder}/{name}_Mat.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.SetColor("_BaseColor", new Color(0.8f, 0.78f, 0.72f));
                AssetDatabase.CreateAsset(material, matPath);
            }
            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/{name}_Albedo.png");
            if (albedo != null)
            {
                material.SetTexture("_BaseMap", albedo);
                material.SetColor("_BaseColor", Color.white);
            }
            // Optional metallic (red) and smoothness (alpha) map, e.g. the iron frame of a wooden bench (0.1.10).
            var metallicPath = $"{folder}/{name}_MetallicSmooth.png";
            if (AssetImporter.GetAtPath(metallicPath) is TextureImporter metallicImporter && metallicImporter.sRGBTexture)
            {
                metallicImporter.sRGBTexture = false; // in case it was imported before this postprocessor knew the name
                metallicImporter.alphaSource = TextureImporterAlphaSource.FromInput;
                metallicImporter.SaveAndReimport();
            }
            var metallicMap = AssetDatabase.LoadAssetAtPath<Texture2D>(metallicPath);
            material.SetTexture("_MetallicGlossMap", metallicMap);
            material.SetFloat("_SmoothnessTextureChannel", 0f);
            if (metallicMap != null)
            {
                material.EnableKeyword("_METALLICSPECGLOSSMAP");
                material.SetFloat("_Smoothness", 1f); // scales the map's alpha
            }
            else
            {
                material.DisableKeyword("_METALLICSPECGLOSSMAP");
                material.SetFloat("_Smoothness", 0.15f);
            }
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);

            // Prefab: logic root + collider, model as the "Visual" child.
            var prefabPath = $"{folder}/{name}.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null;
            var root = existing ? PrefabUtility.LoadPrefabContents(prefabPath) : new GameObject(name);
            var old = root.transform.Find(k_VisualName);
            if (old != null)
                Object.DestroyImmediate(old.gameObject);
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(model);
            PrefabUtility.UnpackPrefabInstance(visual, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            visual.name = k_VisualName;
            visual.transform.SetParent(root.transform, false);
            visual.transform.SetSiblingIndex(0);
            var renderers = visual.GetComponentsInChildren<MeshRenderer>();
            foreach (var r in renderers)
                r.sharedMaterial = material;
            foreach (var c in visual.GetComponentsInChildren<Collider>())
                Object.DestroyImmediate(c);

            var bounds = LocalBounds(root.transform, renderers);
            FitCollider(root, bounds, report.category == "character");

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            if (existing)
                PrefabUtility.UnloadPrefabContents(root);
            else
                Object.DestroyImmediate(root);

            var lods = model.GetComponent<LODGroup>() != null ? ", LOD group" : "";
            var tris = report.triangles_after != null ? string.Join("/", report.triangles_after) : "?";
            var size = bounds.size;
            return $"{name}: prefab {prefabPath} ({report.triangles_before} -> {tris} triangles, " +
                   $"{F(size.x)} x {F(size.y)} x {F(size.z)} m, {(albedo != null ? $"{albedo.width}px texture" : "plain material")}{lods}).";
        }

        static string F(float v) => v.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);

        static Bounds LocalBounds(Transform root, IEnumerable<MeshRenderer> renderers)
        {
            var any = false;
            var bounds = new Bounds();
            foreach (var r in renderers)
            {
                var filter = r.GetComponent<MeshFilter>();
                if (filter == null || filter.sharedMesh == null || r.name.Contains("_LOD") && !r.name.EndsWith("_LOD0"))
                    continue;
                var mesh = filter.sharedMesh.bounds;
                var toRoot = root.worldToLocalMatrix * r.transform.localToWorldMatrix;
                for (var i = 0; i < 8; i++)
                {
                    var corner = mesh.center + Vector3.Scale(mesh.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = toRoot.MultiplyPoint3x4(corner);
                    if (!any) { bounds = new Bounds(p, Vector3.zero); any = true; }
                    else bounds.Encapsulate(p);
                }
            }
            return bounds;
        }

        static void FitCollider(GameObject root, Bounds bounds, bool capsule)
        {
            foreach (var c in root.GetComponents<Collider>().Where(c => !(capsule ? c is CapsuleCollider : c is BoxCollider)))
                Object.DestroyImmediate(c);
            if (capsule)
            {
                var col = root.GetComponent<CapsuleCollider>();
                if (col == null) col = root.AddComponent<CapsuleCollider>();
                col.center = bounds.center;
                col.height = bounds.size.y;
                col.radius = Mathf.Max(bounds.extents.x, bounds.extents.z);
                col.direction = 1;
            }
            else
            {
                var col = root.GetComponent<BoxCollider>();
                if (col == null) col = root.AddComponent<BoxCollider>();
                col.center = bounds.center;
                col.size = bounds.size;
            }
        }
    }
}
