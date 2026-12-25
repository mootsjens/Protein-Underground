using System.Collections.Generic;
using UnityEngine;

namespace ProteinUnderground.World
{
    /// <summary>The 1908 rail tunnel: in at the yard, round the corner of Crown Park, out at the quay, with a grassy ridge on top.</summary>
    public sealed partial class Harbour
    {
        // The middle of the track. It starts inside RailYard's portal and stays clear of the hedge at Crown Park's corner (96, 101.5).
        public static readonly Vector2[] Track =
        {
            new(88f, 78f), new(88f, 84f), new(89.5f, 87.6f), new(100.5f, 98.6f), new(103f, 102f), new(104f, 106f), new(104f, 151f),
        };

        public const float HalfWidth = 2.75f, Spring = 3.4f;
        const float k_Step = 2f;

        void Tunnel()
        {
            // The track in short steps, with a mitred sideways vector at each so nothing gaps in the bends.
            var points = new List<Vector2>();
            for (int i = 1; i < Track.Length; i++)
            {
                int steps = Mathf.CeilToInt((Track[i] - Track[i - 1]).magnitude / k_Step);
                for (int j = i == 1 ? 0 : 1; j <= steps; j++)
                    points.Add(Vector2.Lerp(Track[i - 1], Track[i], j / (float)steps));
            }
            int n = points.Count;
            var across = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                var into = (points[Mathf.Max(1, i)] - points[Mathf.Max(1, i) - 1]).normalized;
                var outOf = (points[Mathf.Min(n - 1, i + 1)] - points[Mathf.Min(n - 1, i + 1) - 1]).normalized;
                var way = (into + outOf).normalized;
                across[i] = new Vector3(way.y, 0f, -way.x) / Vector2.Dot(way, into);
            }
            Vector3 At(int i, float x, float y) => new Vector3(points[i].x, y, points[i].y) + across[i] * x;

            // Up one wall, over, and down the other.
            var bore = new List<Vector2> { new(-HalfWidth, 0f), new(-HalfWidth, 1.2f), new(-HalfWidth, 2.3f) };
            for (int i = 0; i <= 10; i++)
            {
                float a = Mathf.PI * (1f - i / 10f);
                bore.Add(new(HalfWidth * Mathf.Cos(a), Spring + HalfWidth * Mathf.Sin(a)));
            }
            bore.Add(new(HalfWidth, 2.3f));
            bore.Add(new(HalfWidth, 1.2f));
            bore.Add(new(HalfWidth, 0f));

            for (int i = 1; i < n; i++)
            {
                var heart = At(i, 0f, 2.6f);
                for (int j = 1; j < bore.Count; j++)
                {
                    var a = At(i - 1, bore[j - 1].x, bore[j - 1].y);
                    bool wall = j <= 2 || j >= bore.Count - 2;
                    int colour = wall ? (j == 1 || j == bore.Count - 1 ? 0x4f5a5c : i % 2 == 0 ? 0xb9ab8f : 0xad9f83)
                        : (i + j) % 3 == 0 ? 0x7c4a3a : (i + j) % 3 == 1 ? 0x875444 : 0x724233;
                    Face(a, At(i - 1, bore[j].x, bore[j].y), At(i, bore[j].x, bore[j].y), At(i, bore[j - 1].x, bore[j - 1].y), heart - a, colour);
                }
                Face(At(i - 1, -HalfWidth, .015f), At(i - 1, HalfWidth, .015f), At(i, HalfWidth, .015f), At(i, -HalfWidth, .015f), Vector3.up, i % 2 == 0 ? 0x6b6257 : 0x72695c);
                foreach (int s in Sides)
                    m.Tube(0xad8972, .055f, At(i - 1, s * .7f, .15f), At(i, s * .7f, .15f));
                if (i % 3 == 0 || i == n - 1) // the last one also closes the seam with the portal
                {
                    var rib = new Vector3[bore.Count];
                    for (int j = 0; j < rib.Length; j++) rib[j] = At(i, bore[j].x * .985f, bore[j].y);
                    m.Tube(0x553328, .17f, rib);
                }
                var along = points[i] - points[i - 1];
                float yaw = Mathf.Atan2(along.x, along.y) * Mathf.Rad2Deg;
                for (int j = 0; j < 2; j++)
                {
                    var p = Vector2.Lerp(points[i - 1], points[i], .25f + j * .5f);
                    m.Box(new(p.x, .06f, p.y), new(2.4f, .08f, .26f), (i + j) % 3 == 0 ? 0x694333 : 0x533b32, 0f, new(0f, yaw, 0f));
                }
                if (i % 5 == 3 && i < n - 1)
                    m.Box(At(i, (i % 2 == 0 ? 1 : -1) * (HalfWidth - .16f), 3.2f), new(.34f, .1f, .34f), Iron, .02f);
                // Short pieces, so only the lamps nearby light each of them.
                if (i % 7 == 0 || i == n - 1)
                    m.Batch("Rail tunnel").GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided; // no sun through the seams
            }

            for (int i = 1; i < Track.Length; i++)
            {
                var d = Track[i] - Track[i - 1];
                var go = new GameObject("Tunnel wall") { hideFlags = HideFlags.DontSave };
                go.transform.SetParent(model, false);
                var middle = (Track[i] + Track[i - 1]) / 2f;
                go.transform.SetLocalPositionAndRotation(new(middle.x, 0f, middle.y), Quaternion.Euler(0f, Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, 0f));
                foreach (int s in Sides)
                {
                    var side = go.AddComponent<BoxCollider>();
                    side.center = new(s * (HalfWidth + .25f), 3.2f, 0f);
                    side.size = new(.5f, 6.4f, d.magnitude + .5f);
                }
                var roof = go.AddComponent<BoxCollider>(); // keeps the rain out too
                roof.center = new(0f, 6.5f, 0f);
                roof.size = new(6f, .5f, d.magnitude + .5f);
            }

            for (int i = 3; i < n - 1; i += 5)
            {
                int s = i % 2 == 0 ? 1 : -1;
                var p = At(i, s * (HalfWidth - .16f), 2.9f);
                m.Oval(p, new(.15f, .22f, .15f), Glass, 12);
                if (!Application.isPlaying) continue;
                // Always on: it's just as dark in here at noon.
                var lamp = new GameObject("Tunnel lamp") { hideFlags = HideFlags.DontSave };
                lamp.transform.SetParent(model, false);
                lamp.transform.localPosition = At(i, s * (HalfWidth - .7f), 2.8f);
                var light = lamp.AddComponent<Light>();
                light.type = LightType.Point;
                light.range = 9f;
                light.intensity = 4f;
                light.color = new Color(1f, .75f, .45f);
            }
            m.Batch("Tunnel lamps", true);

            Ridge(points, across, n);
            HarbourPortal();
        }

        void Ridge(List<Vector2> points, Vector3[] across, int n)
        {
            (float x, float y)[] slope = { (-1f, -.3f), (-.92f, 2.8f), (-.77f, 5f), (-.48f, 6.9f), (0f, 7.7f), (.48f, 6.9f), (.77f, 5f), (.92f, 2.8f), (1f, -.3f) };
            Vector3 At(int i, int j)
            {
                // Narrow where it passes Crown Park, broad by the sea.
                float width = Mathf.Lerp(4.6f, 6.6f, Mathf.InverseLerp(106f, 122f, points[i].y));
                float bump = slope[j].y > 5.5f ? .45f * Mathf.Sin(i * 1.3f + j) : 0f;
                return new Vector3(points[i].x, slope[j].y + bump, points[i].y) + across[i] * (slope[j].x * width);
            }
            for (int i = 1; i < n; i++)
            {
                if (points[i - 1].y < 81.5f) continue;
                for (int j = 1; j < slope.Length; j++)
                    Face(At(i - 1, j - 1), At(i - 1, j), At(i, j), At(i, j - 1), At(i, j) - new Vector3(points[i].x, 1f, points[i].y),
                        j == 1 || j == slope.Length - 1 ? 0x8e8174 : (i * 3 + j) % 4 == 0 ? 0x86a94c : (i + j) % 2 == 0 ? 0x729946 : 0x7ba04a);
                if (i % 3 == 0)
                    m.Oval(At(i, 3 + i % 3) + Vector3.up * .5f, new(1.1f, .8f, 1f), i % 2 == 0 ? 0x51763c : 0x698c41, 8);
                if (i % 7 == 3)
                {
                    // A chimney for the smoke of trains that stopped coming.
                    var p = At(i, 4);
                    m.Tube(0x8c5141, .7f, p + Vector3.down, p + Vector3.up * 1.3f);
                    m.Tube(0xd3b089, .82f, p + Vector3.up * 1.3f, p + Vector3.up * 1.55f);
                    m.Oval(p + Vector3.up * 1.56f, new(.6f, .03f, .6f), Black, 12);
                }
            }
            m.Batch("Tunnel ridge");
        }

        void HarbourPortal()
        {
            m.Space(new(104f, 0f, 151f));
            foreach (int s in Sides)
            {
                m.Box(new(s * 5.1f, 3.9f, 0f), new(4.5f, 7.8f, 1.8f), 0x9d5b43, .1f);
                Block(new(104f + s * 5.2f, 3.9f, 151f), new(4.6f, 7.8f, 2f));
                m.Box(new(s * 7f, 4.1f, .1f), new(1f, 8.2f, 2.2f), Stone, .09f);
                m.Box(new(s * 7f, 8.3f, .1f), new(1.3f, .4f, 2.5f), Cream);
                for (int i = 0; i < 6; i++)
                    m.Box(new(s * 3.05f, .3f + i * .6f, .75f), new(.72f, .57f, .7f), i % 2 == 0 ? 0xc49568 : 0xd1a979, .05f);
            }
            m.Box(new(0f, 7.15f, 0f), new(5.9f, 1.4f, 1.8f), 0x9d5b43, .1f);
            m.Box(new(0f, 7.95f, .1f), new(14.4f, .35f, 2.3f), 0xd1a979, .08f);
            // The corners between the arch and the straight brickwork.
            foreach (int s in Sides)
            for (int i = 0; i < 6; i++)
            {
                Vector3 Arch(int k) => new(s * 3f * Mathf.Cos(k * Mathf.PI / 12f), Spring + 3f * Mathf.Sin(k * Mathf.PI / 12f), .89f);
                Vector3 a = Arch(i), b = Arch(i + 1);
                Face(a, b, new(b.x, 6.55f, .89f), new(a.x, 6.55f, .89f), Vector3.forward, 0x9d5b43);
            }
            for (int i = -9; i <= 9; i++)
            {
                float a = i * Mathf.PI / 19f;
                m.Box(new(3.05f * Mathf.Sin(a), Spring + 3.05f * Mathf.Cos(a), .8f), new(.5f, i == 0 ? 1.1f : .8f, i == 0 ? .8f : .62f),
                    i == 0 ? Cream : 0xd9b183, .05f, new(0f, 0f, -a * Mathf.Rad2Deg));
            }
            m.Box(new(0f, 8.75f, .2f), new(7.4f, 1.15f, .2f), Navy);
            var portal = m.Batch("Harbour portal");
            Letter("THE HARBOUR", portal, new(104f, 8.75f, 151.32f), 180f, .085f, Cream);

            // The track runs on to the crane.
            foreach (int s in Sides)
                m.Tube(0xad8972, .055f, new Vector3(104f + s * .7f, .07f, 151f), new Vector3(104f + s * .7f, .07f, 171f));
            for (int i = 0; i < 22; i++)
                m.Box(new(104f, .03f, 151.5f + i * .9f), new(2.4f, .06f, .26f), i % 3 == 0 ? 0x694333 : 0x533b32, 0f);
            m.Box(new(104f, .8f, 171.6f), new(2.6f, .4f, .3f), Red);
            foreach (int s in Sides)
                m.Box(new(104f + s * .9f, .5f, 171.6f), new(.22f, 1f, .3f), Iron);
            Block(new(104f, .5f, 171.6f), new(2.6f, 1f, .4f));
            m.Batch("Quay railway");
        }
    }
}
