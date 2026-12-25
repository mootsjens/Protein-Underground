using ProteinUnderground.Law;
using UnityEngine;

namespace ProteinUnderground.World
{
    /// <summary>The Ministry's compost bins in the alleys of the Burrows. Big enough for one citizen (<see cref="HidingSpot"/>).</summary>
    public sealed class CompostBins : GeneratedModel
    {
        const int Green = 0x3F7A52, Dark = 0x27493A, Cream = 0xFFF0CA, Honey = 0xEDA739, Tyre = 0x24282C, Peel = 0xE58A3A, Leaf = 0x7FAF46;
        public static readonly Vector3 Size = new(1.3f, 1.2f, 0.92f);

        [Tooltip("One bin each: x, z and the way it opens (degrees). The number in the list is the bin's id, so only add to the end.")]
        public Vector3[] bins =
        {
            new(-34f, -38.5f, 90f), new(31f, -51f, 90f), new(34f, -5f, 270f), new(-34f, 8f, 90f),
            new(31f, 52f, 90f), new(-31f, 52f, 270f), new(-34f, -14f, 90f),
        };

        protected override string[] PlaceholderNames => System.Array.Empty<string>();
        public void Rebuild() => RebuildModel();

        protected override void Sculpt()
        {
            for (var i = 0; i < bins.Length; i++)
            {
                var at = new Vector3(bins[i].x, 0f, bins[i].y);
                m.Space(at, bins[i].z);
                Tub(m);
                var spot = HidingSpot.Add(model, i, at, bins[i].z, new Vector3(0f, Size.y * 0.5f, 0f), Size, true);
                spot.SetLid(Lid(spot.transform, MeshAt));
            }
            m.Batch("Compost bins");
        }

        internal static void Tub(FarmMesh m)
        {
            float w = Size.x, h = Size.y - 0.14f, d = Size.z;
            m.Box(new(0f, 0.1f + h * 0.5f, 0f), new(w - 0.06f, h, d - 0.06f), Green, 0.05f);
            m.Box(new(0f, h + 0.06f, 0f), new(w, 0.09f, d), Dark, 0.03f);
            foreach (var s in new[] { -1, 1 })
            {
                m.Box(new(s * 0.36f, 0.62f, d * 0.5f - 0.02f), new(0.07f, 0.74f, 0.05f), Dark, 0.02f);
                foreach (var z in new[] { -1, 1 })
                    m.Oval(new(s * 0.5f, 0.09f, z * 0.32f), new(0.06f, 0.09f, 0.09f), Tyre, 12);
            }
            // A cream label with a smiling carrot. No words, so nothing can end up mirrored.
            m.Box(new(0f, 0.66f, d * 0.5f - 0.015f), new(0.5f, 0.46f, 0.03f), Cream, 0.012f);
            m.Oval(new(0f, 0.62f, d * 0.5f + 0.005f), new(0.085f, 0.14f, 0.012f), Honey, 16);
            foreach (var s in new[] { -1, 0, 1 })
                m.Oval(new(s * 0.05f, 0.79f, d * 0.5f + 0.005f), new(0.025f, 0.065f, 0.01f), Leaf, 10, new(0f, 0f, -s * 28f));
            foreach (var s in new[] { -1, 1 })
                m.Oval(new(s * 0.03f, 0.66f, d * 0.5f + 0.017f), new(0.011f, 0.015f, 0.004f), Tyre, 8);
            m.Box(new(0f, 0.6f, d * 0.5f + 0.017f), new(0.06f, 0.012f, 0.004f), Tyre, 0.002f);
            // Yesterday's lunch.
            m.Oval(new(0.52f, 0.015f, 0.62f), new(0.09f, 0.014f, 0.05f), Peel, 10, new(0f, 40f, 0f));
            m.Oval(new(-0.4f, 0.015f, 0.68f), new(0.08f, 0.012f, 0.05f), Leaf, 10, new(0f, -25f, 0f));
        }

        internal static Transform Lid(Transform spot, System.Func<Transform, FarmMesh> mesh)
        {
            var hinge = new GameObject("Lid") { hideFlags = HideFlags.DontSave }.transform;
            hinge.SetParent(spot, false);
            hinge.localPosition = new Vector3(0f, Size.y - 0.05f, -Size.z * 0.5f);
            var lid = mesh(hinge);
            lid.Box(new(0f, 0.03f, Size.z * 0.5f), new(Size.x + 0.04f, 0.07f, Size.z + 0.05f), Dark, 0.03f);
            lid.Box(new(0f, 0.08f, Size.z * 0.5f), new(Size.x - 0.25f, 0.05f, Size.z - 0.25f), Green, 0.02f);
            lid.Box(new(0f, 0.05f, Size.z + 0.04f), new(0.34f, 0.04f, 0.05f), Honey, 0.015f);
            lid.Batch("Bin lid");
            lid.Finish();
            return hinge;
        }
    }
}
