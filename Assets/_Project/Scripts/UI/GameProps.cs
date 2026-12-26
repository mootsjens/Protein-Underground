using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.UI
{
    /// <summary>Shapes the powder, sink and blender games share: heaps, streams and lettering that follows a bottle.</summary>
    internal static class GameProps
    {
        /// <summary>Gives a prop that the game scales or tints a better mesh. It keeps its transform, renderer and collider.</summary>
        public static void Reshape(Transform prop, FarmMesh m, bool keepMaterial = false)
        {
            var drawn = m.Batch(prop.name + " shape");
            prop.GetComponent<MeshFilter>().sharedMesh = drawn.GetComponent<MeshFilter>().sharedMesh;
            if (!keepMaterial)
                prop.GetComponent<Renderer>().sharedMaterial = drawn.GetComponent<Renderer>().sharedMaterial;
            Object.Destroy(drawn.gameObject);
        }

        /// <summary>Hangs a model of real size on a stretched prop, which goes on taking the clicks but is not drawn itself.</summary>
        public static void Hang(Transform prop, FarmMesh m, float unit)
        {
            var model = m.Batch(prop.name + " model");
            var s = prop.localScale;
            model.SetParent(prop, false);
            model.localScale = new Vector3(unit / s.x, unit / s.y, unit / s.z);
            prop.GetComponent<Renderer>().enabled = false;
        }

        /// <summary>A heap one across and half as high (times <paramref name="peak"/>), standing on y 0.</summary>
        public static void Heap(FarmMesh m, int colour, int shade, int light, float peak = 1, int seed = 0)
        {
            Vector3 At(float a, float r)
            {
                float edge = 1 + .05f * Mathf.Sin(a * 3 + seed) + .035f * Mathf.Sin(a * 7 + seed * 2);
                float h = Mathf.Pow(Mathf.Max(0, 1 - Mathf.Pow(r, 1.5f)), 1.15f) + .05f * Mathf.Sin(a * 4 + r * 9 + seed) * r * (1 - r) * 4;
                return new Vector3(Mathf.Cos(a) * r * .47f * edge, h * .5f * peak, Mathf.Sin(a) * r * .47f * edge);
            }
            m.Sheet(colour, 36, 12, (u, v) => At(-u * Mathf.PI * 2, 1 - v * .985f));
            for (int i = 0; i < 40; i++)
            {
                float a = i * 2.399f + seed, r = .12f + .92f * Mathf.Sqrt(i / 40f), size = .009f + .006f * (i % 3);
                var at = At(a, Mathf.Min(r, .985f));
                if (r > .985f) at = new Vector3(Mathf.Cos(a) * r * .47f, .01f, Mathf.Sin(a) * r * .47f);
                m.Oval(at, new Vector3(size, size * peak, size), i % 3 == 0 ? light : shade, 6);
            }
            m.Oval(At(0, .01f), new Vector3(.03f, .012f * peak, .03f), colour, 8);
        }

        /// <summary>Something running down: two high and one across, like a cylinder, but uneven.</summary>
        public static void Flow(FarmMesh m, int colour, float top, float foot)
        {
            m.Sheet(colour, 14, 18, (u, v) =>
            {
                float a = -u * Mathf.PI * 2, y = v * 2 - 1, r = Mathf.Lerp(foot, top, Mathf.Sqrt(v)) * (1 + .09f * Mathf.Sin(v * 17 + a) + .05f * Mathf.Sin(v * 31 - a * 2));
                return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
            });
        }

        /// <summary>Lettering around something round, read from +Z.</summary>
        public static void Around(FarmMesh m, string text, float y, float radius, float height, int colour, float weight = .2f, float tall = 1, float gap = .9f)
        {
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == ' ') continue;
                float a = (i - (text.Length - 1) * .5f) * height * gap / radius;
                var outward = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a));
                m.Write(text[i].ToString(), Vector3.up * y + outward * radius, Vector3.Cross(outward, Vector3.up), Vector3.up * tall, height, colour, weight);
            }
        }

        /// <summary>Once around a rounded rectangle, counted so that a sheet faces outwards.</summary>
        public static Vector2 Rounded(float u, float halfWidth, float halfDepth, float corner)
        {
            // Walk the straight sides and the corners at an even pace.
            float w = halfWidth - corner, d = halfDepth - corner, arc = corner * Mathf.PI * .5f, all = 4 * (w + d + arc);
            float s = Mathf.Repeat(u, 1) * all;
            // Start in the middle of the +X side and go towards -Z.
            var at = new Vector2(halfWidth, 0);
            var way = new Vector2(0, -1);
            float left = d;
            for (int k = 0; k < 5; k++)
            {
                if (s <= left) return at + way * s;
                s -= left; at += way * left;
                var turned = new Vector2(way.y, -way.x);
                if (k == 4) return at;
                if (s <= arc)
                {
                    float t = s / Mathf.Max(corner, 1e-6f);
                    return at + way * (Mathf.Sin(t) * corner) + turned * ((1 - Mathf.Cos(t)) * corner);
                }
                s -= arc; at += (way + turned) * corner; way = turned;
                left = k % 2 == 0 ? 2 * w : k == 3 ? d : 2 * d;
            }
            return at;
        }
    }
}
