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
        readonly List<(Vector3 point, Vector3 outward)> doors = new();
        protected Transform model;
        private protected FarmMesh m;
        protected abstract string[] PlaceholderNames { get; }
        protected virtual float ModelScale => 1;
        protected abstract void Sculpt();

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
            doors.Clear();
            Sculpt();
            m.Finish();
            m = null;
            if (doors.Count > 0) Doorways.Register(this);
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

        /// <summary>Sculpt: mark a door that townspeople can walk into, at a point in the current space
        /// just in front of it. The space's +Z must face out of the building.</summary>
        private protected void AddDoorway(Vector3 threshold) => doors.Add((m.At(threshold), m.Facing));

        /// <summary>The doors marked while sculpting, in world space.</summary>
        public void CollectDoorways(List<Doorway> into)
        {
            if (!model) return;
            foreach (var (point, outward) in doors)
            {
                var direction = model.TransformDirection(outward);
                direction.y = 0;
                into.Add(new Doorway(model.TransformPoint(point), direction.normalized, this));
            }
        }

        void ClearModel()
        {
            Doorways.Unregister(this);
            doors.Clear();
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
