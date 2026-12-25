using System.Collections.Generic;
using UnityEngine;

namespace ProteinUnderground.World
{
    // Keep generated meshes transient so scene reloads and play mode use the same artwork.
    [ExecuteAlways, DisallowMultipleComponent]
    public abstract class GeneratedModel : MonoBehaviour
    {
        readonly List<Object> assets = new();
        readonly List<Renderer> placeholders = new();
        protected Transform model;
        private protected FarmMesh m;
        private protected FarmMesh MeshAt(Transform parent) => new FarmMesh(parent, assets);
        /// <summary>Released together with the model.</summary>
        protected T Keep<T>(T asset) where T : Object { assets.Add(asset); return asset; }
        /// <summary>A statue sculpted outside Unity (Tools/ArtPipeline/statue, a mesh in Resources), with a metal for each of its parts.</summary>
        protected void Cast(string sculpture, Vector3 at, float yaw, params (int rgb, float metallic)[] metals)
        {
            var mesh = Resources.Load<Mesh>(sculpture);
            if (!mesh) return;
            var go = new GameObject(sculpture) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(model, false);
            go.transform.SetLocalPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var materials = new Material[metals.Length];
            for (int i = 0; i < metals.Length; i++)
            {
                var (rgb, metallic) = metals[i];
                var material = Keep(new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = sculpture + " metal", hideFlags = HideFlags.DontSave });
                material.SetColor("_BaseColor", new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255));
                material.SetFloat("_Metallic", metallic);
                material.SetFloat("_Smoothness", .62f);
                materials[i] = material;
            }
            go.AddComponent<MeshRenderer>().sharedMaterials = materials;
        }
        protected abstract string[] PlaceholderNames { get; }
        protected virtual float ModelScale => 1;
        protected abstract void Sculpt();

        /// <summary>Every model standing right now, and a number that changes whenever one is built or taken down.</summary>
        internal static readonly List<GeneratedModel> Built = new();
        internal static int Version { get; private set; }

        /// <summary>Its tall colliders are walls you can't see through, so <see cref="CrowdCulling"/> may leave out who is
        /// behind them. Not for a model with see-through or invisible walls, like the ends of the quay.</summary>
        protected virtual bool HidesPeople => false;

        /// <summary>Doors and gates have an object of their own, so they are never in it.</summary>
        internal virtual void AddWalls(List<BoxCollider> into)
        {
            if (!HidesPeople) return;
            foreach (var box in model.GetComponents<BoxCollider>()) into.Add(box);
        }

        protected void OnEnable()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                UnityEditor.EditorApplication.delayCall += Build;
                return;
            }
#endif
            if (gameObject.scene.isLoaded) Build();
        }

        protected void Start()
        {
            if (Application.isPlaying) Build();
        }

        void Build()
        {
            if (!this || !isActiveAndEnabled || model || !gameObject.scene.isLoaded) return;
            foreach (var part in PlaceholderNames)
            {
                var child = transform.Find(part);
                if (!child) continue;
                foreach (var renderer in child.GetComponentsInChildren<MeshRenderer>(true))
                    HidePlaceholder(renderer);
            }
            model = new GameObject(name + " model") { hideFlags = HideFlags.DontSave }.transform;
            model.SetParent(transform, false);
            model.localScale = Vector3.one * ModelScale;
            m = new FarmMesh(model, assets);
            Sculpt();
            m.Finish();
            m = null;
            Built.Add(this);
            Version++;
        }

        protected void HidePlaceholder(Renderer renderer)
        {
            if (!renderer || renderer.forceRenderingOff) return;
            renderer.forceRenderingOff = true;
            placeholders.Add(renderer);
        }

        protected void OnDisable()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.delayCall -= Build;
#endif
            ClearModel();
        }

        protected void RebuildModel()
        {
            ClearModel();
            Build();
        }

        void ClearModel()
        {
            if (Built.Remove(this)) Version++;
            foreach (var r in placeholders) if (r) r.forceRenderingOff = false;
            placeholders.Clear();
            if (model)
            {
                model.gameObject.SetActive(false);
                Release(model.gameObject);
            }
            model = null;
            foreach (var asset in assets) Release(asset);
            assets.Clear();
        }

        static void Release(Object obj)
        {
            if (!obj) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }

    }
}
