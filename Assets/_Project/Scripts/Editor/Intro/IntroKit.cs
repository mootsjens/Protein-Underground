using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProteinUnderground.Editor.Intro
{
    static class Ease
    {
        /// <summary>0 before a, 1 after b, smooth in between.</summary>
        public static float Ss(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));
        public static float Lin(float a, float b, float t) => Mathf.InverseLerp(a, b, t);
        /// <summary>Grows from nothing with a small overshoot.</summary>
        public static float Pop(float start, float t, float length = .35f)
        {
            float u = Mathf.Clamp01((t - start) / length);
            if (u <= 0) return 0;
            float v = u - 1;
            return 1 + 2.7f * v * v * v + 1.7f * v * v;
        }
        public static float Hash(int i) => Mathf.Repeat(Mathf.Sin(i * 127.1f + 11.7f) * 43758.547f, 1);
        public static float Wave(float t, float speed, float phase = 0) => Mathf.Sin(t * speed + phase);
        public static Color Rgb(int c, float a = 1) => new(((c >> 16) & 255) / 255f, ((c >> 8) & 255) / 255f, (c & 255) / 255f, a);
    }

    /// <summary>A line or two of lettering as a plain mesh. Unity's own TextMesh loses its letters when many frames are drawn in one go.</summary>
    sealed class Label
    {
        public const int Size = 90;
        /// <summary>How high a capital is before scaling.</summary>
        public const float Capital = .65f;
        const float Pixel = .01f, Spacing = .9f;
        readonly Dictionary<char, CharacterInfo> m_Font;
        readonly Mesh m_Mesh;
        readonly Color m_Ink;
        readonly TextAnchor m_Anchor;
        string m_Text;
        public readonly GameObject gameObject;
        public Transform transform => gameObject.transform;
        public float Width { get; private set; }

        public Label(Dictionary<char, CharacterInfo> font, Material ink, Mesh mesh, int rgb, TextAnchor anchor, string words)
        {
            (m_Font, m_Mesh, m_Ink, m_Anchor) = (font, mesh, Ease.Rgb(rgb).linear, anchor);
            gameObject = new GameObject("Lettering " + words.Split('\n')[0]) { hideFlags = HideFlags.DontSave };
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = ink;
            r.shadowCastingMode = ShadowCastingMode.Off;
            text = words;
        }

        public string text
        {
            get => m_Text;
            set
            {
                if (m_Text == value) return;
                m_Text = value;
                var points = new List<Vector3>();
                var uv = new List<Vector2>();
                var triangles = new List<int>();
                var lines = value.Split('\n');
                float y = ((lines.Length - 1) * Spacing - Capital) / 2;
                Width = 0;
                foreach (var line in lines)
                {
                    float wide = 0;
                    foreach (char c in line) if (m_Font.TryGetValue(c, out var one)) wide += one.advance * Pixel;
                    Width = Mathf.Max(Width, wide);
                    float x = m_Anchor == TextAnchor.MiddleLeft ? 0 : -wide / 2;
                    foreach (char c in line)
                    {
                        if (!m_Font.TryGetValue(c, out var glyph)) continue;
                        int n = points.Count;
                        points.Add(new(x + glyph.minX * Pixel, y + glyph.minY * Pixel));
                        points.Add(new(x + glyph.minX * Pixel, y + glyph.maxY * Pixel));
                        points.Add(new(x + glyph.maxX * Pixel, y + glyph.maxY * Pixel));
                        points.Add(new(x + glyph.maxX * Pixel, y + glyph.minY * Pixel));
                        uv.Add(glyph.uvBottomLeft); uv.Add(glyph.uvTopLeft); uv.Add(glyph.uvTopRight); uv.Add(glyph.uvBottomRight);
                        triangles.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
                        x += glyph.advance * Pixel;
                    }
                    y -= Spacing;
                }
                m_Mesh.Clear();
                m_Mesh.SetVertices(points);
                m_Mesh.SetUVs(0, uv);
                var inks = new Color[points.Count];
                System.Array.Fill(inks, m_Ink);
                m_Mesh.SetColors(inks);
                m_Mesh.SetTriangles(triangles, 0);
                m_Mesh.RecalculateBounds();
            }
        }
    }

    /// <summary>Everything the film makes that isn't in the scene: materials, meshes and lettering. Released with the film.</summary>
    sealed class IntroPaint : System.IDisposable
    {
        readonly List<Object> m_Owned = new();
        readonly Dictionary<int, float> m_Swatches = new();
        readonly Texture2D m_Palette;
        bool m_Dirty;
        public readonly Material Enamel, Glow, Letters;
        readonly Dictionary<char, CharacterInfo> m_Font = new();

        public IntroPaint()
        {
            m_Palette = Keep(new Texture2D(512, 1, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp });
            // The same enamel as the game's generated models.
            Enamel = Keep(new Material(Shader.Find("Universal Render Pipeline/Lit")));
            Enamel.SetTexture("_BaseMap", m_Palette);
            Enamel.SetFloat("_Smoothness", .18f);
            Glow = Keep(new Material(Enamel));
            Glow.EnableKeyword("_EMISSION");
            Glow.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            Glow.SetTexture("_EmissionMap", m_Palette);
            Glow.SetColor("_EmissionColor", Color.white * .85f);
            // Only the finished film needs this font. Without it the signs use the game's own.
            // Unity repacks a live font whenever it likes, so the letters are copied out once.
            var font = Font.CreateDynamicFontFromOSFont(new[] { "Arial Black", "Arial" }, Label.Size);
            bool own = font;
            if (!own) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var every = new System.Text.StringBuilder();
            for (char c = ' '; c < 127; c++) every.Append(c);
            font.RequestCharactersInTexture(every.ToString(), Label.Size, FontStyle.Bold);
            for (char c = ' '; c < 127; c++) if (font.GetCharacterInfo(c, out var glyph, Label.Size, FontStyle.Bold)) m_Font[c] = glyph;
            var live = font.material.mainTexture;
            var copy = RenderTexture.GetTemporary(live.width, live.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            Graphics.Blit(live, copy);
            var before = RenderTexture.active;
            RenderTexture.active = copy;
            var letters = Keep(new Texture2D(live.width, live.height, TextureFormat.RGBA32, true, true) { filterMode = FilterMode.Trilinear, anisoLevel = 8 });
            letters.ReadPixels(new Rect(0, 0, live.width, live.height), 0, 0);
            letters.Apply(true);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(copy);
            if (own) Object.DestroyImmediate(font);
            Letters = Keep(new Material(Shader.Find("ProteinUnderground/WorldText")) { mainTexture = letters });
        }

        public T Keep<T>(T asset) where T : Object
        {
            asset.hideFlags = HideFlags.DontSave;
            m_Owned.Add(asset);
            return asset;
        }

        public float Swatch(int rgb)
        {
            if (m_Swatches.TryGetValue(rgb, out var u)) return u;
            int i = m_Swatches.Count;
            m_Palette.SetPixel(i, 0, new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255));
            m_Dirty = true;
            return m_Swatches[rgb] = (i + .5f) / m_Palette.width;
        }

        public void Flush()
        {
            if (m_Dirty) m_Palette.Apply(false);
            m_Dirty = false;
        }

        /// <summary>Flat colour with transparency, for light cones, dust and the fade.</summary>
        public Material Veil(Color colour, bool additive = false)
        {
            var m = Keep(new Material(Shader.Find("Universal Render Pipeline/Unlit")));
            m.SetFloat("_Surface", 1);
            m.SetFloat("_ZWrite", 0);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_Cull", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3100;
            m.SetColor("_BaseColor", colour);
            return m;
        }

        /// <summary>A line of lettering that reads from the front, no wider or higher than asked.</summary>
        public Label Text(Transform parent, string text, Vector3 at, float height, int rgb, float maxWidth = 0, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var label = new Label(m_Font, Letters, Keep(new Mesh { name = "Lettering" }), rgb, anchor, text);
            label.transform.SetParent(parent, false);
            label.transform.localPosition = Sculptor.Flip(at);
            label.transform.localRotation = Quaternion.Euler(0, 180, 0);
            Fit(label, height, maxWidth);
            return label;
        }

        /// <summary>Capitals become this high, unless the line would be too wide.</summary>
        public static void Fit(Label label, float height, float maxWidth)
        {
            float scale = height / Label.Capital;
            if (maxWidth > 0 && label.Width * scale > maxWidth) scale = maxWidth / label.Width;
            label.transform.localScale = Vector3.one * scale;
        }

        public void Dispose()
        {
            foreach (var asset in m_Owned) if (asset) Object.DestroyImmediate(asset);
            m_Owned.Clear();
        }
    }

    /// <summary>
    /// Bevelled boxes, ovals and tubes in one mesh, like the game's own generated models. Coordinates are the viewer's: x to
    /// the right of the picture, y up and z towards the camera. Parents face the camera with their local +Z.
    /// </summary>
    sealed class Sculptor
    {
        readonly IntroPaint m_Paint;
        readonly List<Vector3> m_Points = new(), m_Normals = new();
        readonly List<Vector2> m_Uv = new();
        readonly List<int> m_Triangles = new();
        Vector3 m_Origin;
        Quaternion m_Turn = Quaternion.identity;
        float m_Tint;

        public Sculptor(IntroPaint paint) => m_Paint = paint;
        public static Vector3 Flip(Vector3 p) => new(-p.x, p.y, p.z);

        public Sculptor Space(Vector3 origin, Vector3 angles = default)
        {
            m_Origin = origin;
            m_Turn = Quaternion.Euler(angles);
            return this;
        }

        void Vertex(Vector3 p, Vector3 n)
        {
            m_Points.Add(Flip(m_Origin + m_Turn * p));
            m_Normals.Add(Flip(m_Turn * n));
            m_Uv.Add(new Vector2(m_Tint, .5f));
        }

        // Mirrored, so the winding turns round.
        void Quad(int a, int b, int c, int d)
        {
            m_Triangles.Add(a); m_Triangles.Add(c); m_Triangles.Add(b);
            m_Triangles.Add(a); m_Triangles.Add(d); m_Triangles.Add(c);
        }

        public Sculptor Box(Vector3 centre, Vector3 size, int colour, float bevel = .03f, Vector3 angles = default)
        {
            m_Tint = m_Paint.Swatch(colour);
            var q = Quaternion.Euler(angles);
            var half = size * .5f;
            float r = Mathf.Min(bevel, Mathf.Min(half.x, Mathf.Min(half.y, half.z)) * .96f);
            var inner = half - Vector3.one * r;
            int count = r > 0 ? 4 : 2;
            float Edge(int i, float h, float n) => i == 0 ? -h : i == count - 1 ? h : i == 1 ? -n : n;
            for (int axis = 0; axis < 3; axis++)
            for (int sign = -1; sign <= 1; sign += 2)
            {
                int u = (axis + 1) % 3, v = (axis + 2) % 3;
                for (int j = 0; j < count; j++)
                for (int i = 0; i < count; i++)
                {
                    var p = Vector3.zero;
                    p[axis] = sign * half[axis];
                    p[u] = Edge(i, half[u], inner[u]);
                    p[v] = sign * Edge(j, half[v], inner[v]);
                    var n = Vector3.zero;
                    n[axis] = sign;
                    if (r > 0)
                    {
                        var core = Vector3.Max(-inner, Vector3.Min(inner, p));
                        n = (p - core).normalized;
                        p = core + n * r;
                    }
                    int k = m_Points.Count;
                    Vertex(centre + q * p, q * n);
                    if (j > 0 && i > 0) Quad(k - count - 1, k - count, k, k - 1);
                }
            }
            return this;
        }

        public Sculptor Oval(Vector3 centre, Vector3 radii, int colour, int sides = 16, Vector3 angles = default)
        {
            m_Tint = m_Paint.Swatch(colour);
            var q = Quaternion.Euler(angles);
            int rows = sides / 2;
            for (int j = 0; j <= rows; j++)
            {
                float a = Mathf.PI * (j / (float)rows - .5f);
                for (int i = 0; i < sides; i++)
                {
                    float b = 2 * Mathf.PI * i / sides;
                    var n = new Vector3(Mathf.Cos(a) * Mathf.Sin(b), Mathf.Sin(a), Mathf.Cos(a) * Mathf.Cos(b));
                    int k = m_Points.Count;
                    Vertex(centre + q * Vector3.Scale(radii, n), q * new Vector3(n.x / radii.x, n.y / radii.y, n.z / radii.z).normalized);
                    if (j == 0) continue;
                    int next = i == sides - 1 ? k + 1 - sides : k + 1;
                    Quad(k - sides, next - sides, next, k);
                }
            }
            return this;
        }

        /// <summary>A turned shape: radius at each height, round the given centre.</summary>
        public Sculptor Lathe(Vector3 centre, int colour, Vector3 angles, params (float y, float r)[] rings)
        {
            m_Tint = m_Paint.Swatch(colour);
            var q = Quaternion.Euler(angles);
            const int sides = 28;
            for (int j = 1; j < rings.Length; j++)
            {
                var a = rings[j - 1];
                var b = rings[j];
                var slope = new Vector2(b.y - a.y, a.r - b.r).normalized;
                for (int i = 0; i <= sides; i++)
                {
                    float t = 2 * Mathf.PI * i / sides;
                    var way = new Vector3(Mathf.Sin(t), 0, Mathf.Cos(t));
                    var n = q * (way * slope.x + Vector3.up * slope.y);
                    int k = m_Points.Count;
                    Vertex(centre + q * (way * a.r + Vector3.up * a.y), n);
                    Vertex(centre + q * (way * b.r + Vector3.up * b.y), n);
                    if (i > 0) Quad(k - 2, k, k + 1, k - 1);
                }
            }
            return this;
        }

        public Sculptor Tube(int colour, float radius, params Vector3[] path)
        {
            m_Tint = m_Paint.Swatch(colour);
            const int sides = 12;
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
                    int k = m_Points.Count;
                    Vertex(path[j] + n * radius, n);
                    if (j == 0) continue;
                    int next = i == sides - 1 ? k + 1 - sides : k + 1;
                    Quad(k - sides, next - sides, next, k);
                }
            }
            // Round ends.
            Oval(path[0], Vector3.one * radius, colour, 12);
            Oval(path[^1], Vector3.one * radius, colour, 12);
            return this;
        }

        /// <summary>A flat outline seen from the front, with a little thickness. Points run clockwise; the shape is convex or star-shaped round its middle.</summary>
        public Sculptor Slab(int colour, float depth, params Vector2[] outline)
        {
            m_Tint = m_Paint.Swatch(colour);
            var middle = Vector2.zero;
            foreach (var p in outline) middle += p / outline.Length;
            foreach (int s in new[] { 1, -1 })
            {
                int k = m_Points.Count;
                Vertex(new(middle.x, middle.y, s * depth / 2), Vector3.forward * s);
                foreach (var p in outline) Vertex(new(p.x, p.y, s * depth / 2), Vector3.forward * s);
                for (int i = 0; i < outline.Length; i++)
                {
                    int a = k + 1 + i, b = k + 1 + (i + 1) % outline.Length;
                    m_Triangles.Add(k); m_Triangles.Add(s > 0 ? a : b); m_Triangles.Add(s > 0 ? b : a);
                    m_Triangles.Add(k); m_Triangles.Add(s > 0 ? b : a); m_Triangles.Add(s > 0 ? a : b);
                }
            }
            return this;
        }

        public Transform Batch(string name, Transform parent, Material material = null)
        {
            var mesh = m_Paint.Keep(new Mesh { name = name });
            if (m_Points.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(m_Points);
            mesh.SetNormals(m_Normals);
            mesh.SetUVs(0, m_Uv);
            mesh.SetTriangles(m_Triangles, 0);
            var go = new GameObject(name) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material ? material : m_Paint.Enamel;
            m_Points.Clear(); m_Normals.Clear(); m_Triangles.Clear(); m_Uv.Clear();
            Space(Vector3.zero);
            return go.transform;
        }
    }

    /// <summary>A place to film. Directions are the viewer's: right of the picture, up, and towards the camera.</summary>
    sealed class Place
    {
        public readonly Transform Root;
        readonly float m_Yaw;

        public Place(Transform parent, string name, Vector3 origin, float yaw)
        {
            Root = new GameObject(name) { hideFlags = HideFlags.DontSave }.transform;
            Root.SetParent(parent, false);
            Root.SetPositionAndRotation(origin, Quaternion.Euler(0, yaw, 0));
            m_Yaw = yaw;
        }

        public Vector3 At(float right, float up, float front) => Root.TransformPoint(-right, up, front);
        public Vector3 Way(float right, float up, float front) => Root.TransformDirection(-right, up, front);
        /// <summary>0 faces the camera, 90 the right of the picture, 180 away.</summary>
        public float Yaw(float turn) => m_Yaw - turn;
        public Quaternion Facing(float turn) => Quaternion.Euler(0, Yaw(turn), 0);
        public bool Shown { set => Root.Away(!value); }
    }

    static class TransformTools
    {
        /// <summary>Position in the viewer's directions, relative to a parent that faces the camera.</summary>
        public static Transform Put(this Transform t, float right, float up, float front, float scale = 1, Vector3 angles = default)
        {
            t.localPosition = new Vector3(-right, up, front);
            var q = Quaternion.Euler(angles);
            t.localRotation = new Quaternion(q.x, -q.y, -q.z, q.w); // mirrored in x
            t.localScale = Vector3.one * scale;
            return t;
        }

        public static Transform Show(this Transform t, bool on)
        {
            if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on);
            return t;
        }

        /// <summary>Takes something off the set without switching it off: the game's houses forget their walls when that happens.</summary>
        public static void Away(this Transform t, bool away)
        {
            const float cellar = 500;
            if (t.position.y < -cellar / 2 != away) t.position += Vector3.up * (away ? -cellar : cellar);
        }

        public static Transform Copy(this Transform t, Transform parent)
        {
            var copy = Object.Instantiate(t.gameObject, parent, false);
            foreach (var part in copy.GetComponentsInChildren<Transform>(true)) part.gameObject.hideFlags = HideFlags.DontSave;
            return copy.transform;
        }
    }
}
