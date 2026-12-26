using System.Collections.Generic;
using UnityEngine;

namespace ProteinUnderground.World
{
    // Shapes for the things you stand right next to at home: turned parts, soft fabric, slatted crates and painted letters.
    internal sealed partial class FarmMesh
    {
        /// <summary>Turned on a lathe around the local Y of <paramref name="angles"/>: (height, radius) from the bottom up. Corners sharper than 35 degrees stay crisp.</summary>
        public void Turn(int colour, Vector3 at, Vector3 angles, int sides, params (float y, float r)[] cut)
        {
            Colour(colour);
            var q = Quaternion.Euler(angles);
            Vector2 Slope(int j)
            {
                var d = new Vector2(cut[j + 1].r - cut[j].r, cut[j + 1].y - cut[j].y) * 1000;
                return new Vector2(d.y, -d.x).normalized;
            }
            void Ring(int j, Vector2 n)
            {
                for (int i = 0; i <= sides; i++)
                {
                    float a = 2 * Mathf.PI * i / sides, x = Mathf.Sin(a), z = Mathf.Cos(a);
                    Vertex(at + q * new Vector3(x * cut[j].r, cut[j].y, z * cut[j].r), q * new Vector3(x * n.x, n.y, z * n.x));
                }
            }
            for (int j = 0; j + 1 < cut.Length; j++)
            {
                var n = Slope(j);
                var from = j > 0 && Vector2.Dot(n, Slope(j - 1)) > .82f ? (n + Slope(j - 1)).normalized : n;
                var to = j + 2 < cut.Length && Vector2.Dot(n, Slope(j + 1)) > .82f ? (n + Slope(j + 1)).normalized : n;
                var k = points.Count;
                Ring(j, from);
                Ring(j + 1, to);
                for (int i = 0; i < sides; i++) Quad(k + i, k + i + 1, k + i + sides + 2, k + i + sides + 1);
            }
        }

        /// <summary>A soft sheet: shape(u, v) for u and v from 0 to 1. The front is the side that u x v points to.</summary>
        public void Sheet(int colour, int across, int along, System.Func<float, float, Vector3> shape)
        {
            Colour(colour);
            const float e = .004f;
            for (int j = 0; j <= along; j++)
            for (int i = 0; i <= across; i++)
            {
                float u = i / (float)across, v = j / (float)along;
                var du = (shape(Mathf.Min(1, u + e), v) - shape(Mathf.Max(0, u - e), v)) * 1000;
                var dv = (shape(u, Mathf.Min(1, v + e)) - shape(u, Mathf.Max(0, v - e))) * 1000;
                var k = points.Count;
                Vertex(shape(u, v), Vector3.Cross(du, dv).normalized);
                if (i > 0 && j > 0) Quad(k - across - 2, k - across - 1, k, k - 1);
            }
        }

        /// <summary>A flat blot of paint, oil or damp: a wobbly disc facing <paramref name="normal"/>.</summary>
        public void Blot(Vector3 at, Vector3 right, Vector3 up, float width, float height, int colour, int seed)
        {
            Colour(colour);
            var n = Vector3.Cross(up, right).normalized;
            const int steps = 26;
            int k = points.Count;
            Vertex(at, n);
            for (int i = 0; i <= steps; i++)
            {
                float a = -2 * Mathf.PI * i / steps;
                float r = 1 + .13f * Mathf.Sin(a * 3 + seed) + .09f * Mathf.Sin(a * 5 + seed * 2.3f) + .05f * Mathf.Cos(a * 8 + seed);
                Vertex(at + right * (Mathf.Sin(a) * r * width * .5f) + up * (Mathf.Cos(a) * r * height * .5f), n);
                if (i > 0) { triangles.Add(k); triangles.Add(k + i + 1); triangles.Add(k + i); }
            }
        }

        public void Nail(Vector3 at, Vector3 axis, float radius, int colour) =>
            Oval(at, new Vector3(radius, radius * .45f, radius), colour, 8, Quaternion.FromToRotation(Vector3.up, axis).eulerAngles);

        /// <summary>A slatted wooden crate, standing on <paramref name="foot"/>. The dark inside shows between the boards.</summary>
        public void Crate(Vector3 foot, Vector3 size, int seed, int boards = 5, bool brace = true)
        {
            int[] wood = { 0xC08A4E, 0xB47E45, 0xCB9759, 0xA9733D };
            const int batten = 0x8B5A30, nail = 0x4A4B52;
            var h = size * .5f;
            var c = foot + Vector3.up * h.y;
            Box(c, size - Vector3.one * .07f, 0x3A2718, 0);
            float gap = Mathf.Min(.024f, size.y * .03f), rise = (size.y - .02f) / boards, post = Mathf.Min(.1f, size.x * .17f);
            for (int side = 0; side < 4; side++)
            {
                bool wide = side % 2 == 0;
                float s = side < 2 ? 1 : -1, span = wide ? size.x : size.z, depth = wide ? h.z : h.x;
                Vector3 P(float along, float y, float inward) => c + (wide ? new Vector3(along, y, s * (depth - inward)) : new Vector3(s * (depth - inward), y, along));
                Vector3 S(float along, float y, float thick) => wide ? new Vector3(along, y, thick) : new Vector3(thick, y, along);
                for (int i = 0; i < boards; i++)
                {
                    float y = -h.y + .01f + rise * (i + .5f);
                    int tone = wood[(i * 3 + side * 5 + seed * 7) % wood.Length];
                    Box(P(0, y, .03f), S(span - .03f, rise - gap, .024f), tone, .005f);
                    for (int e = -1; e <= 1; e += 2)
                        Nail(P(e * (span * .5f - post * .5f), y, .0005f), P(0, 0, 0) - P(0, 0, 1), .011f, nail);
                }
                for (int e = -1; e <= 1; e += 2)
                    Box(P(e * (span * .5f - post * .5f - (wide ? 0 : .009f)), 0, .009f), S(post - (wide ? 0 : .018f), size.y - .004f, .018f), batten, .005f);
                if (brace && (side + seed) % 2 == 0)
                {
                    float run = span - post * 2, tilt = Mathf.Atan2(size.y - .12f, run) * Mathf.Rad2Deg * ((side + seed) % 4 == 0 ? 1 : -1);
                    float length = Mathf.Sqrt(run * run + (size.y - .12f) * (size.y - .12f)) * .93f;
                    Box(P(0, 0, .0105f), new Vector3(length, post * .85f, .015f), batten, .004f, wide ? new Vector3(0, 0, tilt) : new Vector3(0, 90, tilt));
                }
            }
            int lid = Mathf.Max(3, Mathf.RoundToInt(size.z / .19f));
            for (int i = 0; i < lid; i++)
            {
                float z = -h.z + size.z * (i + .5f) / lid;
                Box(c + new Vector3(0, h.y - .011f, z), new Vector3(size.x - .002f, .022f, size.z / lid - .012f), wood[(i * 2 + seed) % wood.Length], .005f);
                for (int e = -1; e <= 1; e += 2) Nail(c + new Vector3(e * (h.x - post * .5f), h.y - .001f, z), Vector3.up, .011f, nail);
            }
        }

        

        // ------------------------------------------------------------------ letters, in strokes on a 4 x 6 grid

        static readonly Dictionary<char, string> Strokes = new()
        {
            ['A'] = "002640 1333", ['B'] = "000636454433 033342413000", ['C'] = "45361605011030 3041", ['D'] = "00062644422000",
            ['E'] = "46060040 0333", ['F'] = "460600 0333", ['G'] = "4536160501103041 414323", ['H'] = "0006 4640 0343",
            ['I'] = "0006", ['J'] = "4641301001", ['K'] = "0006 4602 1440", ['L'] = "060040", ['M'] = "0006234640",
            ['N'] = "00064046", ['O'] = "100105163645413010", ['P'] = "00063645443303", ['Q'] = "100105163645413010 2240",
            ['R'] = "00063645443303 2340", ['S'] = "453616050413334241301001", ['T'] = "0646 2620", ['U'] = "060110304146",
            ['V'] = "062046", ['W'] = "0610233046", ['X'] = "0046 0640", ['Y'] = "062346 2320", ['Z'] = "06460040",
            ['0'] = "100105163645413010", ['1'] = "152620", ['2'] = "05163645440040", ['3'] = "051636454433 13333342413010 1001",
            ['4'] = "30360242", ['5'] = "4606033342413010 1001", ['6'] = "36160501103041423303", ['7'] = "064610",
            ['8'] = "133342413010010213 130405163645443313", ['9'] = "1030414536160504133344", ['$'] = "453616050413334241301001 2027",
            ['-'] = "1333", ['.'] = "0000", ['\''] = "0605", ['!'] = "0602 0000", ['&'] = "4014152636350100103042", ['?'] = "0516364544232200", [':'] = "0101 0404",
        };

        /// <summary>
        /// Painted or handwritten text, one flat brush stroke per line. Read with <paramref name="right"/> to the right and
        /// <paramref name="up"/> up. <paramref name="shake"/> makes it look done by hand. Returns how wide it came out.
        /// </summary>
        public float Write(string text, Vector3 centre, Vector3 right, Vector3 up, float height, int colour, float weight = .15f, float shake = 0, float fit = 0)
        {
            Colour(colour);
            float unit = height / 6, space = 1.5f + weight * 3, width = 0;
            foreach (char c in text) width += Advance(c) + space;
            width -= space;
            if (fit > 0 && width * unit > fit) unit = fit / width;
            var n = Vector3.Cross(up, right).normalized;
            float x = -width * .5f, thick = weight * 6 * unit * .5f;
            int index = 0;
            foreach (char raw in text)
            {
                char c = char.ToUpperInvariant(raw);
                index++;
                if (Strokes.TryGetValue(c, out var strokes))
                {
                    float wide = Advance(c), lean = shake * Mathf.Sin(index * 2.4f) * 7, hop = shake * Mathf.Sin(index * 4.1f) * .35f;
                    var spin = Quaternion.AngleAxis(lean, n);
                    var middle = centre + right * ((x + wide * .5f) * unit) + up * (hop * unit);
                    foreach (var line in strokes.Split(' '))
                        for (int i = 0; i + 3 < line.Length; i += 2)
                        {
                            Vector3 At(int k) => middle + spin * (right * ((line[k] - '0' - Middle(c)) * unit) + up * ((line[k + 1] - '3') * unit));
                            var a = At(i);
                            var b = At(i + 2);
                            var along = b - a;
                            along = along.sqrMagnitude < 1e-10f ? right : along / along.magnitude;
                            var over = Vector3.Cross(n, along) * thick;
                            float end = thick * (shake > 0 ? .8f + .25f * Mathf.Sin(index * 3 + i) : .9f);
                            Panel(b + along * end - over, a - along * end - over, a - along * end + over, b + along * end + over, colour, n);
                        }
                }
                x += Advance(raw) + space;
            }
            return width * unit;
        }

        void Panel(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int colour, Vector3 facing)
        {
            Colour(colour);
            var k = points.Count;
            Vertex(a, facing); Vertex(b, facing); Vertex(c, facing); Vertex(d, facing);
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), facing) >= 0) Quad(k, k + 1, k + 2, k + 3);
            else Quad(k + 3, k + 2, k + 1, k);
        }

        static float Middle(char c) => char.ToUpperInvariant(c) is 'I' or '.' or '\'' or '!' or ':' ? 0 : 2;
        static float Advance(char c) => c == ' ' ? 1.6f : Middle(c) == 0 ? .2f : 4;
    }
}
