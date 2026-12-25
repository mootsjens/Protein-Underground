using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ProteinUnderground.World
{
    /// <summary>
    /// The shape of the strawberry shake in the Maple Heights fountain, at rest: one sheet from the middle of the bowl over the rim
    /// and down into the basin, the basin itself, a few spills, whipped cream with a cherry, and three straws. It is built once.
    /// The shader (BurrowsShake) makes it flow. The origin is the middle of the fountain, on the ground.
    /// </summary>
    public static class ShakeFountain
    {
        // The same numbers as in the shader.
        enum Kind { Fall, Pool, Spill, Straw, Cream, Cherry }
        /// <summary>How high the shake stands in the basin, and how far out it reaches (just into the stone).</summary>
        public const float Level = .69f, Radius = 2.29f;
        const float Tau = 2 * Mathf.PI;
        static readonly int s_Rain = Shader.PropertyToID("_Rain"), s_Straws = Shader.PropertyToID("_Straws");
        static readonly float[] k_StrawTurns = { 25, 150, 265 };
        const float StrawFoot = 2.02f, StrawWidth = .068f;

        // From the middle of the bowl to the rim, and from there down into the basin: distance from the middle, and height.
        static readonly Vector2[] k_Bowl = { new(0, 2.1f), new(.4f, 2.085f), new(.8f, 2.03f), new(1.05f, 1.96f), new(1.2f, 1.88f) };
        static readonly Vector2[] k_Curtain = { new(1.2f, 1.88f), new(1.285f, 1.79f), new(1.335f, 1.66f), new(1.375f, 1.52f), new(1.42f, 1.24f),
            new(1.475f, .98f), new(1.55f, .8f), new(1.66f, .69f), new(1.8f, .62f) };
        // Over the edge of the stone basin and down its side.
        static readonly Vector2[] k_Edge = { new(2.275f, .72f), new(2.278f, .81f), new(2.31f, .843f), new(2.45f, .845f), new(2.62f, .843f), new(2.672f, .815f),
            new(2.672f, .772f), new(2.6f, .725f), new(2.535f, .66f), new(2.533f, .5f), new(2.533f, .31f), new(2.56f, .262f), new(2.8f, .2f) };

        public static Material Paint()
        {
            var shader = Resources.Load<Shader>("BurrowsShake");
            if (!shader) return null;
            var material = new Material(shader) { name = "Strawberry shake", hideFlags = HideFlags.DontSave };
            material.SetVectorArray(s_Straws, System.Array.ConvertAll(k_StrawTurns, turn =>
            {
                var foot = Quaternion.Euler(0, turn, 0) * Vector3.forward * StrawFoot;
                return new Vector4(foot.x, foot.z);
            }));
            return material;
        }

        public static void Rain(Material paint, float amount) => paint.SetFloat(s_Rain, amount);

        sealed class Sheet
        {
            public readonly List<Vector3> Points = new(), Normals = new();
            public readonly List<Vector4> Along = new(), At = new(), More = new();
            public readonly List<int> Triangles = new();

            public void Add(Vector3 point, Vector3 normal, Vector3 along, float x, float y, Kind kind, float side, float weight = 0, float length = 0, float seed = 0)
            {
                Points.Add(point);
                Normals.Add(normal);
                Along.Add(new Vector4(along.x, along.y, along.z, 1));
                At.Add(new Vector4(x, y, (int)kind, side));
                More.Add(new Vector4(weight, length, seed));
            }

            /// <summary>Join the last <paramref name="rows"/> rows of <paramref name="columns"/> points.</summary>
            public void Weave(int rows, int columns, bool inside = false)
            {
                int start = Points.Count - rows * columns;
                for (int r = 1; r < rows; r++)
                for (int c = 1; c < columns; c++)
                {
                    int d = start + r * columns + c, b = d - columns;
                    // Rows go down and columns go round, seen from outside.
                    if (inside) Triangles.AddRange(new[] { b - 1, d - 1, d, b - 1, d, b });
                    else Triangles.AddRange(new[] { b - 1, d, d - 1, b - 1, b, d });
                }
            }
        }

        /// <summary>A smooth curve through the points, evenly spaced: where, which way, and how far along.</summary>
        static List<(Vector2 at, Vector2 way, float along)> Curve(Vector2[] through, int count)
        {
            Vector2 Point(float t)
            {
                int i = Mathf.Min((int)t, through.Length - 2);
                float f = t - i;
                Vector2 b = through[i], c = through[i + 1];
                Vector2 a = i > 0 ? through[i - 1] : 2 * b - c, d = i < through.Length - 2 ? through[i + 2] : 2 * c - b;
                return .5f * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (3 * b - a - 3 * c + d) * f * f * f);
            }
            const int fine = 800;
            var length = new float[fine + 1];
            for (int i = 1; i <= fine; i++)
                length[i] = length[i - 1] + Vector2.Distance(Point((i - 1f) / fine * (through.Length - 1)), Point((float)i / fine * (through.Length - 1)));
            var curve = new List<(Vector2, Vector2, float)>(count);
            for (int k = 0, i = 0; k < count; k++)
            {
                float want = length[fine] * k / (count - 1);
                while (i < fine - 1 && length[i + 1] < want) i++;
                float t = (i + Mathf.InverseLerp(length[i], length[i + 1], want)) / fine * (through.Length - 1);
                var way = Point(Mathf.Min(t + .02f, through.Length - 1)) - Point(Mathf.Max(t - .02f, 0));
                curve.Add((Point(t), way.normalized, want));
            }
            return curve;
        }

        static Vector3 Turn(Vector2 profile, float angle) => new(Mathf.Cos(angle) * profile.x, profile.y, Mathf.Sin(angle) * profile.x);

        static void Lathe(Sheet sheet, List<(Vector2 at, Vector2 way, float along)> curve, int columns, Kind kind, float offset, System.Func<float, float> weight, bool inside = false)
        {
            foreach (var (at, way, along) in curve)
                for (int c = 0; c <= columns; c++)
                {
                    float angle = c * Tau / columns;
                    sheet.Add(Turn(at, angle), Turn(new(-way.y, way.x), angle), Turn(way, angle), angle, along + offset, kind, inside ? -1 : 1, weight(along + offset));
                }
            sheet.Weave(curve.Count, columns + 1, inside);
        }

        /// <summary>The whole shape. <paramref name="rough"/> is the same with far fewer points, for its shadow.</summary>
        public static Mesh Build(bool rough = false)
        {
            int columns = rough ? 72 : 216;
            var sheet = new Sheet();
            // Distances count from the rim, so the bowl is below zero.
            // One curve for the whole outside, so there is no seam at the rim.
            var whole = Curve(k_Bowl.Concat(k_Curtain.Skip(1)).ToArray(), rough ? 26 : 84);
            float rim = whole.OrderBy(p => (p.at - k_Curtain[0]).sqrMagnitude).First().along;
            var inside = whole.Where(p => p.along >= rim).ToList();
            float Hangs(float d) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.22f, .08f, d));
            Lathe(sheet, whole, columns, Kind.Fall, -rim, Hangs);
            Lathe(sheet, inside, columns, Kind.Fall, -rim, Hangs, true);
            if (!rough)
            {
                Lathe(sheet, Curve(new Vector2[] { new(.3f, Level), new(1.2f, Level), new(Radius, Level) }, 66), 168, Kind.Pool, 0, _ => 0);
                Spills(sheet);
            }
            foreach (float turn in k_StrawTurns) Straw(sheet, Quaternion.Euler(0, turn, 0));
            Topping(sheet);

            var mesh = new Mesh { name = rough ? "Strawberry shake shadow" : "Strawberry shake", hideFlags = HideFlags.DontSave, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(sheet.Points);
            mesh.SetNormals(sheet.Normals);
            mesh.SetTangents(sheet.Along);
            mesh.SetUVs(0, sheet.At);
            mesh.SetUVs(1, sheet.More);
            mesh.SetTriangles(sheet.Triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        static void Spills(Sheet sheet)
        {
            var curve = Curve(k_Edge, 64);
            var spills = new[] { (at: 12f, length: .98f), (52, .46f), (97, .84f), (141, .42f), (188, 1.12f), (232, .74f), (251, .5f), (302, .94f), (338, .44f) };
            const int columns = 14;
            const float half = .17f;
            foreach (var (degrees, length) in spills)
            {
                foreach (var (at, way, along) in curve)
                    for (int c = 0; c <= columns; c++)
                    {
                        float x = Mathf.Lerp(-half, half, c / (float)columns), angle = degrees * Mathf.Deg2Rad + x / 2.5f;
                        sheet.Add(Turn(at, angle), Turn(new(-way.y, way.x), angle), Turn(way, angle), x, along, Kind.Spill, 1, 0, length, degrees * .1f);
                    }
                sheet.Weave(curve.Count, columns + 1);
            }
        }

        /// <summary>A tube along a path. <paramref name="width"/> may vary round and along it.</summary>
        static void Tube(Sheet sheet, IReadOnlyList<Vector3> path, int sides, Kind kind, System.Func<float, float, float> width, float side = 1, System.Func<float, float> weight = null)
        {
            var across = Vector3.zero;
            float along = 0;
            var rings = new List<(Vector3 at, Vector3 way, Vector3 u, Vector3 v, float along)>();
            for (int j = 0; j < path.Count; j++)
            {
                var way = (path[Mathf.Min(j + 1, path.Count - 1)] - path[Mathf.Max(j - 1, 0)]).normalized;
                across = j == 0 ? Vector3.Cross(way, Mathf.Abs(way.y) > .9f ? Vector3.right : Vector3.up).normalized : Vector3.ProjectOnPlane(across, way).normalized;
                if (j > 0) along += Vector3.Distance(path[j], path[j - 1]);
                rings.Add((path[j], way, across, Vector3.Cross(way, across), along));
            }
            foreach (var (at, way, u, v, d) in rings)
                for (int c = 0; c <= sides; c++)
                {
                    float a = c * Tau / sides, w = width(a, d / along);
                    var outwards = u * Mathf.Cos(a) + v * Mathf.Sin(a);
                    var round = v * Mathf.Cos(a) - u * Mathf.Sin(a);
                    float slope = (width(a + .02f, d / along) - width(a - .02f, d / along)) / .04f / Mathf.Max(w, .001f);
                    float before = Mathf.Max(0, d / along - .01f), after = Mathf.Min(1, d / along + .01f);
                    float taper = (width(a, after) - width(a, before)) / ((after - before) * along);
                    sheet.Add(at + outwards * w, (outwards - round * slope - way * taper).normalized, way, a, d, kind, side,
                        weight?.Invoke(a) ?? 0);
                }
            sheet.Weave(rings.Count, sides + 1);
        }

        static void Straw(Sheet sheet, Quaternion turn)
        {
            Vector3 foot = new(0, .5f, StrawFoot - .02f), bend = new(0, 2.32f, 2.2f), tip = new(0, 2.62f, 2.78f);
            var path = new List<Vector3>();
            for (int i = 0; i < 12; i++) path.Add(Vector3.Lerp(foot, bend, i / 12f * .92f));
            Vector3 from = Vector3.Lerp(foot, bend, .92f), to = Vector3.Lerp(bend, tip, .25f);
            for (int i = 0; i <= 24; i++)
            {
                float t = i / 24f;
                path.Add((1 - t) * (1 - t) * from + 2 * t * (1 - t) * bend + t * t * to);
            }
            for (int i = 1; i <= 5; i++) path.Add(Vector3.Lerp(to, tip, i / 5f));
            for (int i = 0; i < path.Count; i++) path[i] = turn * path[i];
            // The folds of a bendy straw.
            Tube(sheet, path, 20, Kind.Straw, (_, t) => StrawWidth * (1 + .1f * Mathf.Sin(t * 210) * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.055f, .03f, Mathf.Abs(t - .765f)))));
            // Dark inside.
            var way = turn * (tip - to).normalized;
            Vector3 end = turn * tip - way * .012f, u = turn * Vector3.right, v = Vector3.Cross(way, u);
            for (int r = 0; r < 2; r++)
            for (int c = 0; c <= 20; c++)
            {
                float a = c * Tau / 20;
                sheet.Add(end + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * (r == 0 ? 0 : StrawWidth * .99f) + way * .0125f, way, u, a, 0, Kind.Straw, -1);
            }
            sheet.Weave(2, 21, true);
        }

        /// <summary>Whipped cream from a piping bag, going round and up, with a cherry on it.</summary>
        static void Topping(Sheet sheet)
        {
            // A star nozzle: eight soft ridges that wind upwards, in three layers that each sit a little smaller on the last.
            var path = new List<Vector3>();
            for (int i = 0; i <= 72; i++) path.Add(new Vector3(0, 2.02f + .92f * i / 72, 0));
            float Layer(float t) => .5f * (1 - .93f * Mathf.Pow(t, 1.15f)) * (.86f + .17f * Mathf.Sqrt(Mathf.Abs(Mathf.Sin(Mathf.PI * 3.2f * t)) + .01f)) * Mathf.Sqrt(Mathf.Clamp01((1 - t) * 14) + .0004f);
            Tube(sheet, path, 96, Kind.Cream, (a, t) => Layer(t) * (.86f + .16f * Mathf.Sqrt(Mathf.Abs(Mathf.Cos(4 * a + t * 9)) + .015f)), 1, _ => .85f);
            Ball(sheet, new(.01f, 2.99f, .005f), new(.125f, .118f, .125f), Kind.Cherry, 1);
            var stem = new List<Vector3>();
            for (int i = 0; i <= 12; i++)
            {
                float t = i / 12f;
                stem.Add(new Vector3(.02f + .13f * t * t, 3.08f + .26f * t, .01f + .03f * Mathf.Sin(t * 3)));
            }
            Tube(sheet, stem, 8, Kind.Cherry, (_, t) => .011f + .008f * t * t, -1);
        }

        static void Ball(Sheet sheet, Vector3 middle, Vector3 size, Kind kind, float weight)
        {
            const int rows = 18, columns = 28;
            for (int r = 0; r <= rows; r++)
            for (int c = 0; c <= columns; c++)
            {
                float up = Mathf.PI * r / rows, a = c * Tau / columns;
                var n = new Vector3(Mathf.Sin(up) * Mathf.Cos(a), Mathf.Cos(up), Mathf.Sin(up) * Mathf.Sin(a));
                sheet.Add(middle + Vector3.Scale(size, n), new Vector3(n.x / size.x, n.y / size.y, n.z / size.z).normalized, Vector3.down, a, 0, kind, 1, weight);
            }
            sheet.Weave(rows + 1, columns + 1);
        }
    }
}
