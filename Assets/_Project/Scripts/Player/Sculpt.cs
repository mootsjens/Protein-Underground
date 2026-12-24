using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace ProteinUnderground.Player
{
    /// <summary>
    /// Bodies modelled as muscles instead of stacked rings: rounded solids that melt together where they touch.
    /// The skin is wherever <see cref="Distance"/> is zero, so the creases between two muscles come for free.
    /// Nothing here touches the scene, so bodies can be modelled on other threads.
    /// </summary>
    public sealed class Sculpt
    {
        readonly struct Solid
        {
            readonly bool m_Round;
            readonly Vector3 m_A, m_B;
            readonly float m_Start, m_Slope;
            // The turned axes of an ellipsoid, each divided by its radius.
            readonly Vector3 m_X, m_Y, m_Z;
            /// <summary>Everything lies within <see cref="Bound"/> of the middle.</summary>
            public readonly Vector3 Middle;
            public readonly float Bound, Blend;

            public Solid(Vector3 a, Vector3 b, float start, float end, float blend)
            {
                (m_Round, m_A, m_Start, m_Slope, Blend) = (false, a, start, end - start, blend);
                m_X = b - a;
                m_B = m_X / Mathf.Max(1e-9f, m_X.sqrMagnitude);
                m_Y = m_Z = default;
                Middle = (a + b) * .5f;
                Bound = m_X.magnitude * .5f + Mathf.Max(start, end);
            }

            public Solid(Vector3 centre, Vector3 radii, Quaternion turn, float blend)
            {
                (m_Round, m_A, m_B, m_Start, m_Slope, Blend) = (true, centre, new(1 / radii.x, 1 / radii.y, 1 / radii.z), 0, 0, blend);
                (m_X, m_Y, m_Z) = (turn * Vector3.right * m_B.x, turn * Vector3.up * m_B.y, turn * Vector3.forward * m_B.z);
                Middle = centre;
                Bound = Mathf.Max(radii.x, Mathf.Max(radii.y, radii.z));
            }

            public float Distance(Vector3 p)
            {
                float px = p.x - m_A.x, py = p.y - m_A.y, pz = p.z - m_A.z;
                if (!m_Round)
                {
                    float t = Mathf.Clamp01(px * m_B.x + py * m_B.y + pz * m_B.z);
                    px -= m_X.x * t; py -= m_X.y * t; pz -= m_X.z * t;
                    return Mathf.Sqrt(px * px + py * py + pz * pz) - m_Start - m_Slope * t;
                }
                float x = px * m_X.x + py * m_X.y + pz * m_X.z, y = px * m_Y.x + py * m_Y.y + pz * m_Y.z, z = px * m_Z.x + py * m_Z.y + pz * m_Z.z;
                float near = Mathf.Sqrt(x * x + y * y + z * z);
                x *= m_B.x; y *= m_B.y; z *= m_B.z;
                float slope = Mathf.Sqrt(x * x + y * y + z * z);
                return slope < 1e-6f ? -1 / Mathf.Max(m_B.x, Mathf.Max(m_B.y, m_B.z)) : near * (near - 1) / slope;
            }

            /// <summary>Too far away to change a distance of <paramref name="d"/>.</summary>
            public bool Beyond(Vector3 p, float d) => Outside(p, Middle, d + 1.1f * Blend + Bound);
        }

        static bool Outside(Vector3 p, Vector3 middle, float reach)
        {
            float x = p.x - middle.x, y = p.y - middle.y, z = p.z - middle.z;
            return reach <= 0 || x * x + y * y + z * z > reach * reach;
        }

        Solid[] m_Solids = new Solid[8], m_Creases = new Solid[4];
        int m_SolidCount, m_CreaseCount;
        readonly List<Sculpt> m_Parts = new();
        readonly List<float> m_PartBlend = new();
        Vector3 m_Middle;
        float m_Bound;

        static void Add(ref Solid[] list, ref int count, in Solid solid)
        {
            if (count == list.Length) Array.Resize(ref list, 2 * count);
            list[count++] = solid;
        }

        void Measure()
        {
            m_Middle = Vector3.zero;
            for (int i = 0; i < m_SolidCount; i++) m_Middle += m_Solids[i].Middle / m_SolidCount;
            m_Bound = 0;
            for (int i = 0; i < m_SolidCount; i++)
                m_Bound = Mathf.Max(m_Bound, (m_Solids[i].Middle - m_Middle).magnitude + m_Solids[i].Bound + m_Solids[i].Blend);
        }

        /// <summary>A limb or tendon between two points.</summary>
        public Sculpt Limb(Vector3 a, Vector3 b, float start, float end, float blend)
        {
            Add(ref m_Solids, ref m_SolidCount, new Solid(a, b, start, end, blend));
            return this;
        }

        /// <summary>A muscle belly. <paramref name="blend"/> is how softly it runs into the ones before it.</summary>
        public Sculpt Belly(Vector3 centre, Vector3 radii, float blend, Quaternion? turn = null)
        {
            Add(ref m_Solids, ref m_SolidCount, new Solid(centre, radii, turn ?? Quaternion.identity, blend));
            return this;
        }

        /// <summary>Press a line into the finished surface.</summary>
        public Sculpt Crease(Vector3 a, Vector3 b, float radius, float blend = .002f)
        {
            Add(ref m_Creases, ref m_CreaseCount, new Solid(a, b, radius, radius, blend));
            return this;
        }

        /// <summary>Something modelled on its own, such as a finger, that only just touches the rest.</summary>
        public Sculpt Join(Sculpt part, float blend)
        {
            part.Measure();
            m_Parts.Add(part);
            m_PartBlend.Add(blend);
            return this;
        }

        static float Melt(float a, float b, float k)
        {
            if (k <= 0) return Mathf.Min(a, b);
            float h = Mathf.Max(0, k - Mathf.Abs(a - b)) / k;
            return Mathf.Min(a, b) - h * h * k * .25f;
        }

        public float Distance(Vector3 p)
        {
            // Most muscles are nowhere near any given point, so look at their distance to it first.
            float d = 1;
            for (int i = 0; i < m_SolidCount; i++)
            {
                ref readonly var solid = ref m_Solids[i];
                if (!solid.Beyond(p, d)) d = Melt(d, solid.Distance(p), solid.Blend);
            }
            for (int i = 0; i < m_Parts.Count; i++)
            {
                var part = m_Parts[i];
                if (!Outside(p, part.m_Middle, d + 1.1f * m_PartBlend[i] + part.m_Bound)) d = Melt(d, part.Distance(p), m_PartBlend[i]);
            }
            for (int i = 0; i < m_CreaseCount; i++)
            {
                ref readonly var crease = ref m_Creases[i];
                if (!crease.Beyond(p, -d)) d = -Melt(-d, crease.Distance(p), crease.Blend);
            }
            return d;
        }

        public Vector3 Normal(Vector3 p)
        {
            const float e = .0006f;
            return new Vector3(Distance(p + Vector3.right * e) - Distance(p - Vector3.right * e),
                Distance(p + Vector3.up * e) - Distance(p - Vector3.up * e),
                Distance(p + Vector3.forward * e) - Distance(p - Vector3.forward * e)).normalized;
        }

        /// <summary>1 in the open, towards 0 deep in a crease.</summary>
        public float Openness(Vector3 p, Vector3 normal, float reach)
        {
            float shade = 0, weight = .5f;
            for (int i = 1; i <= 4; i++, weight *= .6f)
            {
                float step = reach * i / 4;
                shade += weight * Mathf.Clamp01(1 - Distance(p + normal * step) / step);
            }
            return Mathf.Clamp01(1 - 1.25f * shade);
        }

        /// <summary>Where a ray from inside leaves the body for the last time, <paramref name="skin"/> above it.</summary>
        public Vector3 Surface(Vector3 origin, Vector3 direction, float from, float skin = 0)
        {
            float r = from;
            for (int i = 0; i < 28; i++)
            {
                float d = Distance(origin + direction * r) - skin;
                if (d < .0002f) break;
                r -= d * .85f;
                if (r <= .002f) return origin + direction * .002f;
            }
            return origin + direction * r;
        }

        /// <summary>
        /// A closed mesh around the whole sculpture: one vertex in every cell the skin passes through, pulled onto the skin.
        /// </summary>
        public void Wrap(Vector3 min, Vector3 max, float cell, List<Vector3> vertices, List<int> triangles)
        {
            var size = max - min;
            int nx = Mathf.CeilToInt(size.x / cell) + 1, ny = Mathf.CeilToInt(size.y / cell) + 1, nz = Mathf.CeilToInt(size.z / cell) + 1;
            var field = new float[nx * ny * nz];
            int At(int x, int y, int z) => (z * ny + y) * nx + x;
            Vector3 Point(int x, int y, int z) => min + new Vector3(x, y, z) * cell;

            // Most of the box is empty. Look at each block once and only fill in the ones near the skin.
            const int block = 6;
            float reach = block * cell * 1.05f;
            Parallel.For(0, (nz + block - 1) / block, slab =>
            {
                int z = slab * block;
                for (int y = 0; y < ny; y += block)
                for (int x = 0; x < nx; x += block)
                {
                    float middle = Distance(Point(x, y, z) + Vector3.one * ((block - 1) * .5f * cell));
                    bool near = Mathf.Abs(middle) < reach;
                    for (int k = z; k < Mathf.Min(z + block, nz); k++)
                    for (int j = y; j < Mathf.Min(y + block, ny); j++)
                    for (int i = x; i < Mathf.Min(x + block, nx); i++)
                        field[At(i, j, k)] = near ? Distance(Point(i, j, k)) : middle;
                }
            });

            var index = new int[field.Length];
            var points = new List<Vector3>();
            for (int z = 0; z < nz - 1; z++)
            for (int y = 0; y < ny - 1; y++)
            for (int x = 0; x < nx - 1; x++)
            {
                int inside = 0;
                for (int c = 0; c < 8; c++)
                    if (field[At(x + (c & 1), y + (c >> 1 & 1), z + (c >> 2))] < 0) inside++;
                index[At(x, y, z)] = -1;
                if (inside is 0 or 8) continue;
                index[At(x, y, z)] = points.Count;
                points.Add(Point(x, y, z) + Vector3.one * (.5f * cell));
            }
            var skin = points.ToArray();
            Parallel.For(0, skin.Length, v =>
            {
                for (int i = 0; i < 4; i++) skin[v] -= Normal(skin[v]) * Distance(skin[v]);
            });
            vertices.AddRange(skin);

            void Quad(int a, int b, int c, int d, bool flip)
            {
                if (flip) (b, d) = (d, b);
                triangles.Add(a); triangles.Add(b); triangles.Add(c);
                triangles.Add(a); triangles.Add(c); triangles.Add(d);
            }
            for (int z = 1; z < nz - 1; z++)
            for (int y = 1; y < ny - 1; y++)
            for (int x = 1; x < nx - 1; x++)
            {
                bool here = field[At(x, y, z)] < 0;
                if (here != field[At(x + 1, y, z)] < 0)
                    Quad(index[At(x, y - 1, z - 1)], index[At(x, y, z - 1)], index[At(x, y, z)], index[At(x, y - 1, z)], !here);
                if (here != field[At(x, y + 1, z)] < 0)
                    Quad(index[At(x - 1, y, z - 1)], index[At(x - 1, y, z)], index[At(x, y, z)], index[At(x, y, z - 1)], !here);
                if (here != field[At(x, y, z + 1)] < 0)
                    Quad(index[At(x - 1, y - 1, z)], index[At(x, y - 1, z)], index[At(x, y, z)], index[At(x - 1, y, z)], !here);
            }
        }

        /// <summary>What a point of the surface is covered with.</summary>
        public enum Paint { Skin, Cloth, Stripe }

        // Creases are painted a little darker. The body material only knows one colour, so this small picture multiplies it:
        // left is deep in a crease, right is in the open, with a band for each kind of paint. Stripes turn cream into denim.
        static Texture2D s_Shading;

        public static Texture2D Shading
        {
            get
            {
                if (s_Shading) return s_Shading;
                const int width = 64, band = 4;
                s_Shading = new Texture2D(width, 3 * band, TextureFormat.RGBA32, false)
                {
                    name = "Muscle shading", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave
                };
                var pixels = new Color[width * 3 * band];
                for (int i = 0; i < pixels.Length; i++)
                {
                    var paint = (Paint)(i / width / band);
                    var full = paint == Paint.Stripe ? new Color(.163f, .245f, .405f) : Color.white;
                    var deep = paint == Paint.Skin ? new Color(.62f, .40f, .36f) : full * .5f;
                    var colour = Color.Lerp(deep, full, Mathf.SmoothStep(0, 1, i % width / (width - 1f)));
                    colour.a = 1;
                    pixels[i] = colour;
                }
                s_Shading.SetPixels(pixels);
                s_Shading.Apply(false, true);
                return s_Shading;
            }
        }

        public static Vector2 Shade(float openness, Paint paint) => new(Mathf.Lerp(.01f, .99f, openness), ((int)paint + .5f) / 3);
    }
}
