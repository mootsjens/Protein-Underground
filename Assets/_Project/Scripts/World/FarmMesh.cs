using System.Collections.Generic;
using UnityEngine;

namespace ProteinUnderground.World
{
    // A palette atlas keeps each section of the farm to one material and one draw.
    // Bevels use shared analytic normals, including across the six faces of a board.
    internal sealed partial class FarmMesh
    {
        readonly List<Vector3> points = new();
        readonly List<Vector3> normals = new();
        readonly List<Vector2> uv = new();
        readonly List<int> triangles = new();
        readonly Dictionary<int, float> swatches = new();
        readonly Texture2D palette;
        readonly Material paint;
        readonly Transform root;
        readonly List<Object> owned;
        Vector3 origin;
        Quaternion rotation = Quaternion.identity;
        float tint;

        public FarmMesh(Transform root, List<Object> owned)
        {
            this.root = root;
            this.owned = owned;
            palette = new Texture2D(256, 1, TextureFormat.RGBA32, false)
            {
                name = "Edda's paints", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            paint = new Material(Shader.Find("Universal Render Pipeline/Lit"))
                { name = "Farm enamel", hideFlags = HideFlags.DontSave };
            paint.SetTexture("_BaseMap", palette);
            paint.SetFloat("_Smoothness", .18f);
            owned.Add(paint);
            owned.Add(palette);
        }

        public void Space(Vector3 position, float yaw = 0)
        {
            origin = position;
            rotation = Quaternion.Euler(0, yaw, 0);
        }

        void Colour(int rgb)
        {
            if (swatches.TryGetValue(rgb, out tint)) return;
            var index = swatches.Count;
            palette.SetPixel(index, 0, new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255));
            tint = (index + .5f) / palette.width;
            swatches.Add(rgb, tint);
        }

        /// <summary>Nothing reaches below this height: a bust instead of a whole man.</summary>
        public float Floor = float.NegativeInfinity;

        void Vertex(Vector3 p, Vector3 n)
        {
            var at = origin + rotation * p;
            if (at.y < Floor) at.y = Floor;
            points.Add(at);
            normals.Add(rotation * n);
            uv.Add(new Vector2(tint, .5f));
        }

        void Quad(int a, int b, int c, int d)
        {
            triangles.Add(a); triangles.Add(b); triangles.Add(c);
            triangles.Add(a); triangles.Add(c); triangles.Add(d);
        }

        public void Box(Vector3 center, Vector3 size, int colour, float bevel = .035f, Vector3 angles = default)
        {
            Colour(colour);
            var q = Quaternion.Euler(angles);
            var half = size * .5f;
            var r = Mathf.Min(bevel, Mathf.Min(half.x, Mathf.Min(half.y, half.z)) * .96f);
            var inner = half - Vector3.one * r;
            var count = r > 0 ? 4 : 2;
            for (int axis = 0; axis < 3; axis++)
            for (int sign = -1; sign <= 1; sign += 2)
            {
                var u = (axis + 1) % 3;
                var v = (axis + 2) % 3;
                for (int j = 0; j < count; j++)
                for (int i = 0; i < count; i++)
                {
                    var p = Vector3.zero;
                    p[axis] = sign * half[axis];
                    p[u] = Edge(i, count, half[u], inner[u]);
                    p[v] = sign * Edge(j, count, half[v], inner[v]);
                    var n = Vector3.zero;
                    n[axis] = sign;
                    if (r > 0)
                    {
                        var core = Vector3.Max(-inner, Vector3.Min(inner, p));
                        n = (p - core).normalized;
                        p = core + n * r;
                    }
                    var k = points.Count;
                    Vertex(center + q * p, q * n);
                    if (j > 0 && i > 0) Quad(k - count - 1, k - count, k, k - 1);
                }
            }
        }

        static float Edge(int i, int count, float half, float inset) =>
            i == 0 ? -half : i == count - 1 ? half : i == 1 ? -inset : inset;

        public void Oval(Vector3 center, Vector3 radii, int colour, int sides = 10, Vector3 angles = default)
        {
            Colour(colour);
            var q = Quaternion.Euler(angles);
            var rows = sides / 2;
            for (int j = 0; j <= rows; j++)
            {
                var a = Mathf.PI * (j / (float)rows - .5f);
                for (int i = 0; i < sides; i++)
                {
                    var b = 2 * Mathf.PI * i / sides;
                    var n = new Vector3(Mathf.Cos(a) * Mathf.Sin(b), Mathf.Sin(a), Mathf.Cos(a) * Mathf.Cos(b));
                    var k = points.Count;
                    Vertex(center + q * Vector3.Scale(radii, n),
                        q * new Vector3(n.x / radii.x, n.y / radii.y, n.z / radii.z).normalized);
                    if (j == 0) continue;
                    var next = i == sides - 1 ? k + 1 - sides : k + 1;
                    Quad(k - sides, next - sides, next, k);
                }
            }
        }

        public void Panel(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int colour)
        {
            Colour(colour);
            var n = Vector3.Cross(b - a, c - a).normalized;
            var k = points.Count;
            Vertex(a, n); Vertex(b, n); Vertex(c, n); Vertex(d, n);
            Quad(k, k + 1, k + 2, k + 3);
        }

        // Elliptical sections from bottom to top. An open arc can be used for layered clothing.
        public void Profile(int colour, float arc, params (float y, float width, float depth, float z)[] rings)
            => Profile(colour, arc, null, rings);

        public void Profile(int colour, float arc, System.Func<Vector3, Vector3> sculpt,
            params (float y, float width, float depth, float z)[] rings)
        {
            Colour(colour);
            const int steps = 40;
            Vector3 Sample(int row, float angle)
            {
                var ring = rings[row];
                return sculpt(new(Mathf.Sin(angle)*ring.width,ring.y,Mathf.Cos(angle)*ring.depth+ring.z));
            }
            for (int j = 0; j < rings.Length; j++)
            {
                var r = rings[j];
                var lo = rings[Mathf.Max(0, j - 1)];
                var hi = rings[Mathf.Min(j + 1, rings.Length - 1)];
                for (int i = 0; i <= steps; i++)
                {
                    float a = (2f * i / steps - 1) * arc * Mathf.Deg2Rad;
                    float x = Mathf.Sin(a), z = Mathf.Cos(a);
                    var tangent = new Vector3(z * r.width, 0, -x * r.depth);
                    var up = new Vector3(x * (hi.width - lo.width), hi.y - lo.y, z * (hi.depth - lo.depth) + hi.z - lo.z);
                    var k = points.Count;
                    var point = new Vector3(x * r.width, r.y, z * r.depth + r.z);
                    if (sculpt != null)
                    {
                        point = sculpt(point);
                        tangent = Sample(j,a+.025f) - Sample(j,a-.025f);
                        up = Sample(Mathf.Min(j+1,rings.Length-1),a) - Sample(Mathf.Max(0,j-1),a);
                    }
                    Vertex(point, Vector3.Cross(tangent, up).normalized);
                    if (j > 0 && i > 0) Quad(k - steps - 2, k - steps - 1, k, k - 1);
                }
            }
        }

        public void Tube(int colour, float radius, params Vector3[] path)
        {
            Colour(colour);
            const int sides = 10;
            var forward = Vector3.forward;
            for (int j = 0; j < path.Length; j++)
            {
                var axis = (path[Mathf.Min(j + 1, path.Length - 1)] - path[Mathf.Max(j - 1, 0)]).normalized;
                if (Mathf.Abs(Vector3.Dot(axis, forward)) > .99f) forward = Vector3.up;
                var right = Vector3.Cross(axis, forward).normalized;
                forward = Vector3.Cross(right, axis);
                for (int i = 0; i < sides; i++)
                {
                    float a = Mathf.PI * 2 * i / sides;
                    var n = forward * Mathf.Cos(a) + right * Mathf.Sin(a);
                    int k = points.Count;
                    Vertex(path[j] + n * radius, n);
                    if (j == 0) continue;
                    int next = i == sides - 1 ? k + 1 - sides : k + 1;
                    Quad(k - sides, next - sides, next, k);
                }
            }
        }

        public Transform Batch(string name, bool luminous = false)
        {
            var mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            if (points.Count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.UploadMeshData(true);
            owned.Add(mesh);
            var go = new GameObject(name) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var material = paint;
            if (luminous)
            {
                material = new Material(paint) { name = name, hideFlags = HideFlags.DontSave };
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", new Color(1,.62f,.2f));
                owned.Add(material);
            }
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            points.Clear(); normals.Clear(); triangles.Clear(); uv.Clear();
            Space(Vector3.zero);
            return go.transform;
        }

        List<Light> lamps;

        public void StreetLight(Vector3 position)
        {
            if (!Application.isPlaying) return;
            var go = new GameObject("Streetlight") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(root, false);
            go.transform.localPosition = position;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 9;
            light.color = new Color(1,.78f,.48f);
            light.intensity = 5.5f;
            light.enabled = false;
            lamps ??= new List<Light>();
            lamps.Add(light);
        }

        int glass, reflection;

        // Opt in only for buildings and lamp globes. A second palette masks the existing panes on the batched mesh.
        public void WindowGlass(int pane, int highlight)
        {
            glass = pane;
            reflection = highlight;
        }

        public void Finish()
        {
            palette.Apply(false, true);
            if (!Application.isPlaying || glass == 0 || !swatches.ContainsKey(glass)) return;
            var mask = new Texture2D(palette.width, 1, TextureFormat.RGBA32, false, true)
            {
                name = "Window mask", filterMode = FilterMode.Point, hideFlags = HideFlags.DontSave
            };
            var pixels = new Color[palette.width];
            pixels[(int)(swatches[glass] * palette.width)] = Color.white;
            if (reflection != 0 && swatches.TryGetValue(reflection, out var highlight))
                pixels[(int)(highlight * palette.width)] = new Color(.78f,.7f,.57f);
            mask.SetPixels(pixels);
            mask.Apply(false, true);
            owned.Add(mask);
            paint.EnableKeyword("_EMISSION");
            paint.SetTexture("_EmissionMap", mask);
            root.gameObject.AddComponent<WindowLights>().Bind(paint, lamps);
        }
    }
}
