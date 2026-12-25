using System.Collections.Generic;
using ProteinUnderground.Law;
using ProteinUnderground.Player;
using ProteinUnderground.UI;
using UnityEngine;

namespace ProteinUnderground.World
{
    /// <summary>
    /// The Sewers: tunnels eight metres under the Burrows, the wall and the rail yard, with a ladder and a grate at five places and a
    /// pump room in the middle. It stands in world space, with its transform at the origin. The colliders are always there, for the
    /// inspector; what you see is switched off while you're above ground.
    /// </summary>
    public sealed partial class Sewers : GeneratedModel
    {
        const int Brick = 0x8d5a45, BrickDark = 0x74483a, BrickLight = 0xa06a50, Tile = 0x5d7a6c, TileDark = 0x4b6559;
        const int Stone = 0x8f8b7a, StoneDark = 0x79766a, Lip = 0xc9a24a, Slime = 0x5f7f3a, Moss = 0x86a544;
        const int Iron = 0x36434a, Rust = 0x9a5a34, Copper = 0x3f8a7a, Black = 0x14181a, Cream = 0xffedc3, Glow = 0xffd98a, Wood = 0x8a5b3b;

        public Material lettering;

        public readonly struct Grate
        {
            /// <summary>Reads after "It's" and "You come up".</summary>
            public readonly string Where;
            public readonly string Sign;
            public readonly int Node;
            /// <summary>Directions as quarter turns from north: which wall the ladder is on, and which way you step off in the street.</summary>
            public readonly int Wall, Out;
            public Grate(string where, string sign, int node, int wall, int outward) { Where = where; Sign = sign; Node = node; Wall = wall; Out = outward; }
        }

        /// <summary>Where tunnels meet, bend or end (x, z).</summary>
        public static readonly Vector2[] Nodes =
        {
            new(30.2f, 0f), new(30.2f, 25f), new(79.5f, 25f), new(0f, 25f), new(-32.5f, 25f), new(-58.5f, 25f), new(-58.5f, 44f),
            new(-32.5f, -25f), new(-32.5f, -52f), new(0f, -25f), new(0f, -92f), new(30.2f, -25f),
        };

        public static readonly (int a, int b)[] Tunnels =
        {
            (0, 1), (0, 11), (1, 2), (1, 3), (3, 4), (4, 5), (5, 6), (4, 7), (7, 8), (7, 9), (9, 10), (9, 11),
        };

        // Saved by number: only add to the end. The first one is open as soon as the crew hears about the Sewers.
        public static readonly Grate[] Grates =
        {
            new("in the alley behind the lock-up", "LOCK-UP", 0, 1, 2),
            new("in Bin Alley, west of Main Street", "BIN ALLEY", 8, 2, 0),
            new("at the old rail yard", "RAIL YARD", 2, 1, 3),
            new("outside the wall, by the road to Edda's", "EDDA'S ROAD", 10, 2, 1),
            new("behind the Detention Wing", "DETENTION", 6, 0, 2),
        };
        /// <summary>The grate a flood washes you out of.</summary>
        public const int Outfall = 3;

        /// <summary>Half the width of a tunnel, of the channel in it, and of the rooms where tunnels meet.</summary>
        public const float HalfWidth = 2.1f, Channel = 1.1f, Half = 2.9f;
        const float k_Drop = SewerRules.Ledge - SewerRules.Bottom, k_Spring = 1.7f, k_Rise = 1.45f, k_Ceiling = 3.5f, k_LadderAt = 2.2f, k_Shaft = .68f;
        const int k_PumpNode = 3;
        public const float PumpFloor = .7f;
        const float k_RoomHalf = 5f, k_RoomLength = 9f, k_RoomHeight = 4.6f;

        static readonly int[] Sides = { -1, 1 };

        static Vector3 Way(int turn) => turn switch { 0 => Vector3.forward, 1 => Vector3.right, 2 => Vector3.back, _ => Vector3.left };
        static Vector3 At(Vector2 p, float y) => new(p.x, y, p.y);

        /// <summary>The ladder goes straight up, so the grate is over the ladder and not over the middle of the room below.</summary>
        static Vector3 Shaft(int grate) => At(Nodes[Grates[grate].Node], 0f) + Way(Grates[grate].Wall) * k_LadderAt;
        public static Vector3 GratePoint(int grate) => Shaft(grate);
        public static Vector3 LadderPoint(int grate) => Shaft(grate) + Vector3.up * SewerRules.Ledge;
        public static Vector3 TopExit(int grate) => Shaft(grate) + Way(Grates[grate].Out) * 1.4f + Vector3.up * .1f;
        public static float TopYaw(int grate) => Grates[grate].Out * 90f;
        public static Vector3 LadderFoot(int grate) => At(Nodes[Grates[grate].Node], SewerRules.Ledge + .06f) + Way(Grates[grate].Wall) * 1.35f;
        public static float FootYaw(int grate) => Grates[grate].Wall * 90f + 180f;

        static Vector3 Room => At(Nodes[k_PumpNode], SewerRules.Ledge) + Vector3.forward * Half;
        public static Vector3 StationPoint => Room + new Vector3(2.9f, PumpFloor, 6.8f);
        public static Vector3 StrainerPoint => Room + new Vector3(-3.6f, PumpFloor + .6f, 3.4f);

        /// <summary>The inspector's round: past every ladder but the one behind the Detention Wing.</summary>
        public static Vector3[] Round
        {
            get
            {
                var order = new[] { 3, 1, 0, 11, 9, 10, 9, 7, 8, 7, 4, 3, 1, 2, 1 };
                var points = new Vector3[order.Length];
                for (int i = 0; i < points.Length; i++) points[i] = At(Nodes[order[i]], SewerRules.Bottom);
                return points;
            }
        }

        protected override string[] PlaceholderNames => System.Array.Empty<string>();
        public void Rebuild() => RebuildModel();

        GameObject below;
        Transform water, barbell;
        readonly List<(Light light, float bright)> daylight = new();
        readonly List<Material> skylights = new();
        readonly List<(Transform thing, int tunnel, float phase, float speed)> drift = new();
        readonly List<(Transform streaks, int tunnel, float from)> foam = new();
        readonly Dictionary<Component, (Light glow, Light beam)> torches = new();
        readonly List<Component> gone = new();
        DayNightLighting sky;
        System.Random random;
        int line;

        /// <summary>This player is underground, so there is no sun, sky or rain to draw.</summary>
        public static bool LocalBelow => FirstPersonController.Local && SewerRules.Below(FirstPersonController.Local.transform.position);

        protected override void Sculpt()
        {
            random = new System.Random(1908);
            daylight.Clear(); skylights.Clear(); drift.Clear(); foam.Clear(); torches.Clear();
            var street = m;
            for (int i = 0; i < Grates.Length; i++) Cover(i);

            below = Child("Below the street", model);
            m = MeshAt(below.transform);
            for (int i = 0; i < Tunnels.Length; i++) Tunnel(i);
            for (int i = 0; i < Nodes.Length; i++) Junction(i);
            PumpRoom();
            m.Finish();
            Water();
            m = street;
        }

        static GameObject Child(string name, Transform parent)
        {
            var go = new GameObject(name) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(parent, false);
            return go;
        }

        float Any(float from, float to) => from + (to - from) * (float)random.NextDouble();

        void Block(Transform on, Vector3 center, Vector3 size)
        {
            var box = on.gameObject.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
        }

        /// <summary>A flat quad that can be seen from the side <paramref name="outward"/> points to.</summary>
        void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, int colour)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0f) m.Panel(d, c, b, a, colour);
            else m.Panel(a, b, c, d, colour);
        }

        void Letter(string text, Vector3 at, float yaw, float size, int colour)
        {
            var go = Child(text, below.transform);
            go.transform.SetLocalPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            var t = go.AddComponent<TextMesh>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = 80;
            t.characterSize = size;
            t.fontStyle = FontStyle.Bold;
            t.anchor = TextAnchor.MiddleCenter;
            t.alignment = TextAlignment.Center;
            t.color = new Color32((byte)(colour >> 16), (byte)(colour >> 8), (byte)colour, 255);
            t.text = text;
            go.GetComponent<MeshRenderer>().sharedMaterial = lettering ? lettering : t.font.material;
        }

        Light Lamp(Vector3 at, float range, float bright, Color colour)
        {
            var light = Child("Sewer lamp", below.transform).AddComponent<Light>();
            light.transform.localPosition = at;
            light.type = LightType.Point;
            light.range = range;
            light.intensity = bright;
            light.color = colour;
            light.shadows = LightShadows.None;
            return light;
        }

        static readonly Color k_LampLight = new(1f, .74f, .42f);

        /// <summary>A caged lamp on a wall: glass now, and the light with it if the bulb still works.</summary>
        void CagedLamp(Vector3 at, float yaw, bool works, List<Vector3> lit)
        {
            m.Space(at, yaw);
            m.Box(new(0f, .2f, .06f), new(.3f, .1f, .14f), Iron, .02f);
            m.Tube(Iron, .02f, new Vector3(-.12f, .18f, .2f), new Vector3(-.12f, -.18f, .2f), new Vector3(.12f, -.18f, .2f), new Vector3(.12f, .18f, .2f));
            m.Tube(Iron, .02f, new Vector3(0f, .18f, .06f), new Vector3(0f, .1f, .27f), new Vector3(0f, -.14f, .27f), new Vector3(0f, -.2f, .1f));
            if (!works) m.Oval(new(0f, 0f, .14f), new(.09f, .15f, .09f), 0x4a4a40, 8);
            m.Space(Vector3.zero);
            if (!works) return;
            var to = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            lit.Add(at + to * .14f);
            Lamp(at + to * .5f, 8.5f, 2.6f, k_LampLight);
        }

        void Glass(List<Vector3> lit)
        {
            if (lit.Count == 0) return;
            foreach (var p in lit) m.Oval(p, new(.09f, .15f, .09f), Glow, 8);
            m.Batch("Sewer lamps", true);
        }

        // ---------------------------------------------------------------- in the street

        void Cover(int i)
        {
            var at = GratePoint(i);
            m.Space(at, i * 37f);
            m.Oval(new(0f, .03f, 0f), new(.92f, .07f, .92f), Stone, 20);
            m.Oval(new(0f, .055f, 0f), new(.74f, .06f, .74f), Iron, 20);
            for (int k = 0; k < 6; k++)
            {
                float a = k * 63f * Mathf.Deg2Rad;
                m.Oval(new(Mathf.Sin(a) * .98f, .04f, Mathf.Cos(a) * .98f), new(.15f, .11f, .12f), k % 2 == 0 ? Moss : Slime, 6);
            }
            m.Batch("Sewer grate rim");

            var grate = SewerGrate.Add(model, i, false, at, new(1.7f, .5f, 1.7f), new(0f, .22f, 0f));
            GameObject Lid(bool shut)
            {
                var go = Child(shut ? "Grate, rusted shut" : "Grate, pushed aside", grate.transform);
                go.transform.localRotation = Quaternion.Euler(0f, i * 37f, 0f);
                var top = m;
                m = MeshAt(go.transform);
                float x = shut ? 0f : 1.02f, y = shut ? .115f : .13f;
                if (!shut)
                {
                    m.Oval(new(0f, .1f, 0f), new(.62f, .025f, .62f), 0x040506, 20);
                    foreach (int s in Sides) m.Tube(Rust, .035f, new Vector3(s * .22f, .08f, .5f), new Vector3(s * .22f, .34f, .5f), new Vector3(s * .22f, .34f, .72f), new Vector3(s * .22f, .08f, .78f));
                }
                m.Oval(new(x, y - .012f, 0f), new(.61f, .03f, .61f), shut ? Black : Rust, 20);
                for (int k = -3; k <= 3; k++)
                    m.Box(new(x + k * .15f, y + .02f, 0f), new(.07f, .05f, 2f * Mathf.Sqrt(.36f - k * k * .0225f)), k % 2 == 0 ? Rust : 0x7d4b30, .012f);
                m.Box(new(x, y + .025f, 0f), new(1.16f, .06f, .09f), Rust, .012f);
                m.Batch(go.name);
                m.Finish();
                m = top;
                return go;
            }
            grate.Lids(Lid(true), Lid(false));
        }

        // ---------------------------------------------------------------- tunnels

        /// <summary>Up one wall, over and down the other, from the walkway.</summary>
        static List<Vector2> Bore()
        {
            var bore = new List<Vector2> { new(-HalfWidth, 0f), new(-HalfWidth, .85f) };
            for (int i = 0; i <= 10; i++)
            {
                float a = Mathf.PI * (1f - i / 10f);
                bore.Add(new(HalfWidth * Mathf.Cos(a), k_Spring + k_Rise * Mathf.Sin(a)));
            }
            bore.Add(new(HalfWidth, .85f));
            bore.Add(new(HalfWidth, 0f));
            return bore;
        }

        static (Vector3 start, float yaw, float length) Span(int tunnel)
        {
            var (a, b) = Tunnels[tunnel];
            var d = Nodes[b] - Nodes[a];
            var way = d.normalized;
            return (At(Nodes[a] + way * Half, SewerRules.Ledge), Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, d.magnitude - 2f * Half);
        }

        /// <summary>One brick that sits a little proud of the wall, so the walls read as brickwork.</summary>
        void LooseBrick(Vector3 at, bool alongZ) =>
            m.Box(at, alongZ ? new(.05f, .16f, .4f) : new(.4f, .16f, .05f), random.Next(3) switch { 0 => BrickLight, 1 => BrickDark, _ => 0x9c5f45 }, 0f);

        void Tunnel(int index)
        {
            var (start, yaw, length) = Span(index);
            int n = Mathf.CeilToInt(length / 2f);
            float step = length / n;
            var bore = Bore();
            var turn = Quaternion.Euler(0f, yaw, 0f);
            var lit = new List<Vector3>();
            for (int i = 0; i < n; i++)
            {
                m.Space(start, yaw);
                float z0 = i * step, z1 = z0 + step;
                for (int j = 1; j < bore.Count; j++)
                {
                    var a = new Vector3(bore[j - 1].x, bore[j - 1].y, z0);
                    var b = new Vector3(bore[j].x, bore[j].y, z0);
                    var along = Vector3.forward * step;
                    bool tile = j == 1 || j == bore.Count - 1;
                    int k = (i * 3 + j * 5 + index) % 7;
                    Face(a, b, b + along, a + along, new Vector3(0f, 1.6f, z0) - a, tile ? (i % 2 == 0 ? Tile : TileDark) : k < 3 ? Brick : k < 6 ? BrickDark : BrickLight);
                }
                foreach (int s in Sides)
                {
                    Face(new(s * Channel, 0f, z0), new(s * HalfWidth, 0f, z0), new(s * HalfWidth, 0f, z1), new(s * Channel, 0f, z1), Vector3.up, (i + s) % 3 == 0 ? StoneDark : Stone);
                    Face(new(s * Channel, -k_Drop, z0), new(s * Channel, 0f, z0), new(s * Channel, 0f, z1), new(s * Channel, -k_Drop, z1), Vector3.left * s, StoneDark);
                    m.Box(new(s * (Channel + .05f), .012f, (z0 + z1) / 2f), new(.1f, .03f, step * .8f), Lip, 0f);
                }
                Face(new(-Channel, -k_Drop, z0), new(Channel, -k_Drop, z0), new(Channel, -k_Drop, z1), new(-Channel, -k_Drop, z1), Vector3.up, 0x55584a);

                // Pipes and a cable that sags between its hooks.
                float mid = (z0 + z1) / 2f;
                m.Tube(Copper, .1f, new Vector3(1.86f, 2.1f, z0), new Vector3(1.86f, 2.1f, z1));
                m.Tube(Rust, .06f, new Vector3(1.92f, 1.86f, z0), new Vector3(1.92f, 1.86f, z1));
                m.Tube(Black, .025f, new Vector3(-1.93f, 2.05f, z0), new Vector3(-1.9f, 1.93f, mid), new Vector3(-1.93f, 2.05f, z1));
                if (i % 2 == 0) m.Box(new(1.93f, 2f, z0 + .1f), new(.3f, .5f, .08f), Iron, .02f);
                if (i % 4 == 0 || i == n - 1)
                {
                    float z = i == n - 1 ? z1 - .05f : z0 + .05f;
                    var rib = new Vector3[bore.Count];
                    for (int j = 0; j < rib.Length; j++) rib[j] = new Vector3(bore[j].x * .99f, bore[j].y, z);
                    m.Tube(BrickLight, .13f, rib);
                }
                // Things grow, drip and lie about.
                for (int k = 0; k < 2; k++)
                {
                    int s = random.Next(2) * 2 - 1;
                    var patch = new Vector3(s * HalfWidth, Any(.05f, 1.1f), Any(z0, z1));
                    float wide = Any(.1f, .3f);
                    m.Oval(patch, new(.035f, wide * .55f, wide), k == 0 ? Slime : Moss, 12);
                    foreach (float drip in new[] { -.62f, -.1f, .5f }) // it runs down the wall in uneven streaks
                    {
                        float low = Any(.45f, 1.5f) * wide;
                        m.Oval(patch + new Vector3(0f, -low * .75f, drip * wide), new(.028f, low, wide * .3f), k == 0 ? Slime : Moss, 10);
                    }
                }
                foreach (int s in Sides)
                for (int k = 0; k < 3; k++)
                    LooseBrick(new(s * HalfWidth, 1f + .19f * random.Next(4), Any(z0 + .3f, z1 - .3f)), true);
                int litter = random.Next(9), side = random.Next(2) * 2 - 1;
                var lie = new Vector3(side * Any(1.5f, 1.85f), .06f, Any(z0 + .3f, z1 - .3f));
                if (litter == 0) // a carrot
                {
                    m.Tube(0xe8873a, .045f, lie, lie + new Vector3(.2f, 0f, .12f));
                    m.Oval(lie + new Vector3(.24f, .02f, .14f), new(.07f, .04f, .07f), Moss, 6);
                }
                else if (litter == 1) // somebody trained here
                {
                    m.Tube(Iron, .03f, lie + new Vector3(0f, .06f, -.2f), lie + new Vector3(0f, .06f, .2f));
                    foreach (int e in Sides) m.Tube(Black, .1f, lie + new Vector3(0f, .05f, e * .2f), lie + new Vector3(0f, .05f, e * .28f));
                }
                else if (litter == 2)
                    m.Box(lie, new(.4f, .12f, .3f), Wood, .02f, new(0f, Any(0f, 90f), 0f));

                if (i % 8 == 4)
                    CagedLamp(start + turn * new Vector3(-(HalfWidth - .05f), 1.75f, mid), yaw + 90f, random.Next(4) != 0, lit);
                if (i % 9 == 7) // a drain from some kitchen, still dripping
                {
                    m.Space(start, yaw);
                    m.Tube(Rust, .2f, new Vector3(HalfWidth + .1f, 1.2f, mid), new Vector3(HalfWidth - .28f, 1.16f, mid));
                    m.Oval(new(HalfWidth - .285f, 1.16f, mid), new(.012f, .15f, .15f), Black, 10);
                    m.Tube(0x7f9a7c, .03f, new Vector3(HalfWidth - .34f, 1.02f, mid), new Vector3(HalfWidth - .4f, 0f, mid));
                }
                if (i % 4 == 3 || i == n - 1) m.Batch("Sewer tunnel"); // short pieces, so each only has the lamps nearby
            }
            m.Space(Vector3.zero);
            Glass(lit);

            var walls = Child("Sewer tunnel walls", model).transform;
            walls.SetLocalPositionAndRotation(start, turn);
            foreach (int s in Sides)
            {
                Block(walls, new(s * (HalfWidth + .25f), 1.6f, length / 2f), new(.5f, 4.2f, length));
                Block(walls, new(s * (Channel + HalfWidth) / 2f, -.4f, length / 2f), new(HalfWidth - Channel, .8f, length));
            }
            Block(walls, new(0f, -k_Drop - .25f, length / 2f), new(Channel * 2f, .5f, length));
        }

        // ---------------------------------------------------------------- where tunnels meet

        void Junction(int node)
        {
            var next = new[] { -1, -1, -1, -1 };
            foreach (var (a, b) in Tunnels)
            {
                int other = a == node ? b : b == node ? a : -1;
                if (other < 0) continue;
                var d = Nodes[other] - Nodes[node];
                next[Mathf.Abs(d.x) > Mathf.Abs(d.y) ? (d.x > 0 ? 1 : 3) : d.y > 0 ? 0 : 2] = other;
            }
            int grate = System.Array.FindIndex(Grates, g => g.Node == node);
            var middle = At(Nodes[node], SewerRules.Ledge);
            var walls = Child("Sewer junction walls", model).transform;
            walls.localPosition = middle;
            var lit = new List<Vector3>();
            var signs = new List<(string text, Vector3 at, float yaw)>();

            m.Space(middle);
            Face(new(-Channel, -k_Drop, -Channel), new(Channel, -k_Drop, -Channel), new(Channel, -k_Drop, Channel), new(-Channel, -k_Drop, Channel), Vector3.up, 0x55584a);
            Block(walls, new(0f, -k_Drop - .25f, 0f), new(Half * 2f, .5f, Half * 2f));
            bool lamp = false;
            for (int turn = 0; turn < 4; turn++)
            {
                float yaw = turn * 90f;
                bool room = node == k_PumpNode && turn == 0, open = next[turn] >= 0;
                bool ladder = grate >= 0 && Grates[grate].Wall == turn;
                m.Space(middle, yaw);

                // The corner to the right of this side, and the middle of the side: a channel if there is a tunnel, else walkway.
                Face(new(Channel, 0f, Channel), new(Half, 0f, Channel), new(Half, 0f, Half), new(Channel, 0f, Half), Vector3.up, Stone);
                Solid(walls, turn, new((Channel + Half) / 2f, -.175f, (Channel + Half) / 2f), new(Half - Channel, k_Drop, Half - Channel));
                if (open)
                {
                    Face(new(-Channel, -k_Drop, Channel), new(Channel, -k_Drop, Channel), new(Channel, -k_Drop, Half), new(-Channel, -k_Drop, Half), Vector3.up, 0x55584a);
                    foreach (int s in Sides)
                        Face(new(s * Channel, -k_Drop, Channel), new(s * Channel, 0f, Channel), new(s * Channel, 0f, Half), new(s * Channel, -k_Drop, Half), Vector3.left * s, StoneDark);
                }
                else
                {
                    Face(new(-Channel, 0f, Channel), new(Channel, 0f, Channel), new(Channel, 0f, Half), new(-Channel, 0f, Half), Vector3.up, StoneDark);
                    Face(new(-Channel, -k_Drop, Channel), new(Channel, -k_Drop, Channel), new(Channel, 0f, Channel), new(-Channel, 0f, Channel), Vector3.back, StoneDark);
                    m.Box(new(0f, .012f, Channel + .05f), new(Channel * 2f, .03f, .1f), Lip, 0f);
                    Solid(walls, turn, new(0f, -.175f, (Channel + Half) / 2f), new(Channel * 2f, k_Drop, Half - Channel));
                }

                if (open || room)
                {
                    Arch(Half, Half, k_Ceiling, Vector3.back);
                    foreach (int s in Sides)
                        Solid(walls, turn, new(s * (HalfWidth + Half + .5f) / 2f, 1.6f, Half + .25f), new(Half + .5f - HalfWidth, 4.2f, .5f));
                    if (room) signs.Add(("PUMP ROOM", new(0f, 3.32f, Half - .03f), yaw));
                    else
                    {
                        var to = new List<string>();
                        foreach (int g in SewerRules.Leads(node, next[turn])) to.Add(Grates[g].Sign);
                        signs.Add((string.Join("  ·  ", to), new(0f, 3.32f, Half - .03f), yaw));
                    }
                }
                else
                {
                    for (int row = 0; row < 5; row++)
                    for (int part = 0; part < 4; part++)
                    {
                        float w = Half / 2f, x = -Half + part * w, y0 = row == 0 ? 0f : .85f + (row - 1) * .6625f, y1 = .85f + row * .6625f;
                        Face(new(x, y0, Half), new(x + w, y0, Half), new(x + w, y1, Half), new(x, y1, Half), Vector3.back,
                            row == 0 ? (part % 2 == 0 ? Tile : TileDark) : (row + part) % 3 == 0 ? BrickLight : (row + part) % 2 == 0 ? Brick : BrickDark);
                    }
                    for (int k = 0; k < 12; k++) LooseBrick(new(Any(-2.4f, 2.4f), 1f + .19f * random.Next(12), Half), false);
                    Solid(walls, turn, new(0f, 1.6f, Half + .25f), new(Half * 2f + 1f, 4.2f, .5f));
                    if (!ladder && !lamp)
                    {
                        lamp = true;
                        CagedLamp(middle + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 2.3f, Half - .02f), yaw + 180f, true, lit);
                        m.Space(middle, yaw);
                    }
                }
                // Brick pillars hide the corners.
                // Beside the pump room they stop at the wall: it's thin, and they would come out on the other side.
                bool thinX = node == k_PumpNode && turn == 3, thinZ = node == k_PumpNode && turn == 0;
                void Pillar(float y, float size, float high, int colour, float bevel)
                {
                    float near = Half - .06f - size / 2f, far = Half - .06f + size / 2f, stop = Half - .01f;
                    float x = thinX ? stop : far, z = thinZ ? stop : far;
                    m.Box(new((near + x) / 2f, y, (near + z) / 2f), new(x - near, high, z - near), colour, bevel);
                }
                Pillar(k_Ceiling / 2f, .42f, k_Ceiling, BrickLight, .05f);
                Pillar(.2f, .54f, .4f, Stone, .04f);
                if (ladder) Ladder(grate, middle, yaw);
            }

            // The ceiling, around the shaft if there is one.
            m.Space(middle, grate >= 0 ? Grates[grate].Wall * 90f : 0f);
            void Roof(float x0, float x1, float z0, float z1, int colour) =>
                Face(new(x0, k_Ceiling, z0), new(x1, k_Ceiling, z0), new(x1, k_Ceiling, z1), new(x0, k_Ceiling, z1), Vector3.down, colour);
            if (grate < 0) Roof(-Half, Half, -Half, Half, BrickDark);
            else
            {
                Roof(-Half, Half, -Half, k_LadderAt - k_Shaft, BrickDark);
                Roof(-Half, -k_Shaft, k_LadderAt - k_Shaft, Half, BrickDark);
                Roof(k_Shaft, Half, k_LadderAt - k_Shaft, Half, BrickDark);
            }
            m.Batch("Sewer junction");
            Glass(lit);
            foreach (var (text, at, yaw) in signs)
                Letter(text, middle + Quaternion.Euler(0f, yaw, 0f) * at, yaw, text.Length > 16 ? .026f : .034f, Cream);
        }

        void Solid(Transform walls, int turn, Vector3 center, Vector3 size)
        {
            var q = Quaternion.Euler(0f, turn * 90f, 0f);
            Block(walls, q * center, turn % 2 == 0 ? size : new(size.z, size.y, size.x));
        }

        /// <summary>A wall at <paramref name="z"/> with the mouth of a tunnel in it.</summary>
        void Arch(float z, float half, float top, Vector3 outward)
        {
            foreach (int s in Sides)
                Face(new(s * HalfWidth, 0f, z), new(s * half, 0f, z), new(s * half, top, z), new(s * HalfWidth, top, z), outward, Brick);
            for (int i = 0; i < 10; i++)
            {
                Vector3 P(int k) => new(HalfWidth * Mathf.Cos(Mathf.PI * k / 10f), k_Spring + k_Rise * Mathf.Sin(Mathf.PI * k / 10f), z);
                Vector3 a = P(i), b = P(i + 1);
                Face(a, b, new(b.x, top, z), new(a.x, top, z), outward, i % 2 == 0 ? Brick : BrickDark);
            }
        }

        void Ladder(int grate, Vector3 middle, float yaw)
        {
            const float top = -SewerRules.Ledge - .45f;
            const float back = k_LadderAt + k_Shaft, front = k_LadderAt - k_Shaft;
            for (float y = k_Ceiling; y < top - .01f; y += .7f)
            {
                float y1 = Mathf.Min(y + .7f, top);
                int colour = Mathf.RoundToInt(y / .7f) % 2 == 0 ? Brick : BrickDark;
                foreach (int s in Sides)
                    Face(new(s * k_Shaft, y, front), new(s * k_Shaft, y, back), new(s * k_Shaft, y1, back), new(s * k_Shaft, y1, front), Vector3.left * s, colour);
                Face(new(-k_Shaft, y, back), new(k_Shaft, y, back), new(k_Shaft, y1, back), new(-k_Shaft, y1, back), Vector3.back, colour);
                Face(new(-k_Shaft, y, front), new(k_Shaft, y, front), new(k_Shaft, y1, front), new(-k_Shaft, y1, front), Vector3.forward, colour);
            }
            foreach (int s in Sides)
                m.Tube(Rust, .04f, new Vector3(s * .27f, 0f, Half - .16f), new Vector3(s * .27f, top - .1f, Half - .16f));
            for (float y = .3f; y < top - .2f; y += .34f)
                m.Tube(Iron, .025f, new Vector3(-.27f, y, Half - .16f), new Vector3(.27f, y, Half - .16f));
            for (int k = -3; k <= 3; k++)
                m.Box(new(k * .19f, top - .06f, k_LadderAt), new(.08f, .06f, k_Shaft * 2f), Rust, .01f);
            m.Batch("Sewer ladder");

            m.Space(middle, yaw);
            m.Panel(new(-k_Shaft, top, front), new(k_Shaft, top, front), new(k_Shaft, top, back), new(-k_Shaft, top, back), 0xe8f2ff);
            var glow = m.Batch("Daylight through the grate", true).GetComponent<MeshRenderer>().sharedMaterial;
            skylights.Add(glow);
            m.Space(middle, yaw); // Batch starts again at the origin

            var beam = Lamp(middle + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, top - .5f, k_LadderAt), 11f, 0f, new Color(.78f, .9f, 1f));
            beam.type = LightType.Spot;
            beam.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            beam.spotAngle = 38f;
            beam.innerSpotAngle = 20f;
            daylight.Add((beam, 60f));

            SewerGrate.Add(model, grate, true, LadderPoint(grate), new(1.3f, 2.8f, 1.3f), new(0f, 1.4f, 0f));
        }

        // ---------------------------------------------------------------- the pump room

        void PumpRoom()
        {
            var at = Room;
            var walls = Child("Pump room walls", model).transform;
            walls.localPosition = at;
            const float w = k_RoomHalf, l = k_RoomLength, h = k_RoomHeight, f = PumpFloor;
            m.Space(at);
            // Two steps up, so the floods stay out.
            foreach (var (y, z0, z1) in new[] { (f / 2f, .45f, .95f), (f, .95f, l) })
            {
                float side = z0 < .9f ? HalfWidth : w;
                Face(new(-side, y, z0), new(side, y, z0), new(side, y, z1), new(-side, y, z1), Vector3.up, z0 < .9f ? Stone : 0x6f7d74);
                Face(new(-side, y - f / 2f, z0), new(side, y - f / 2f, z0), new(side, y, z0), new(-side, y, z0), Vector3.back, Lip);
                Block(walls, new(0f, y - .5f, (z0 + z1) / 2f), new(side * 2f, 1f, z1 - z0));
            }
            foreach (int s in Sides) // the front corners beside the steps
            {
                Face(new(s * HalfWidth, f, 0f), new(s * w, f, 0f), new(s * w, f, .95f), new(s * HalfWidth, f, .95f), Vector3.up, 0x6f7d74);
                Face(new(s * HalfWidth, 0f, 0f), new(s * HalfWidth, f, 0f), new(s * HalfWidth, f, .95f), new(s * HalfWidth, 0f, .95f), Vector3.left * s, StoneDark);
                Block(walls, new(s * (HalfWidth + w) / 2f, f / 2f - .25f, .475f), new(w - HalfWidth, f + .5f, .95f));
                Block(walls, new(s * (HalfWidth + w) / 2f, h / 2f, -.25f), new(w - HalfWidth, h, .5f));
            }
            Face(new(-HalfWidth, 0f, 0f), new(HalfWidth, 0f, 0f), new(HalfWidth, 0f, .45f), new(-HalfWidth, 0f, .45f), Vector3.up, Stone);
            Block(walls, new(0f, -.4f, .25f), new(HalfWidth * 2f, .8f, .5f));

            Arch(0f, w, h, Vector3.forward);
            for (int row = 0; row < 4; row++)
            for (int part = 0; part < 6; part++)
            {
                float y0 = row * h / 4f, y1 = y0 + h / 4f, a = part / 6f, b = (part + 1) / 6f;
                int colour = row == 0 ? TileDark : row == 1 ? Tile : (row + part) % 2 == 0 ? Brick : BrickDark;
                Face(new(Mathf.Lerp(-w, w, a), y0, l), new(Mathf.Lerp(-w, w, b), y0, l), new(Mathf.Lerp(-w, w, b), y1, l), new(Mathf.Lerp(-w, w, a), y1, l), Vector3.back, colour);
                foreach (int s in Sides)
                    Face(new(s * w, y0, l * a), new(s * w, y0, l * b), new(s * w, y1, l * b), new(s * w, y1, l * a), Vector3.left * s, colour);
            }
            Face(new(-w, h, 0f), new(w, h, 0f), new(w, h, l), new(-w, h, l), Vector3.down, BrickDark);
            for (int k = 0; k < 16; k++)
            {
                LooseBrick(new(Any(-w + .4f, w - .4f), 2.5f + .19f * random.Next(10), l), false);
                foreach (int s in Sides) LooseBrick(new(s * w, 2.5f + .19f * random.Next(10), Any(.4f, l - .4f)), true);
            }
            foreach (int s in Sides) Block(walls, new(s * (w + .25f), h / 2f, l / 2f), new(.5f, h, l + 1f));
            Block(walls, new(0f, h / 2f, l + .25f), new(w * 2f + 1f, h, .5f));
            for (int i = 1; i < 4; i++) m.Box(new(0f, h - .12f, i * l / 4f), new(w * 2f, .24f, .22f), Iron, .02f);
            m.Batch("Pump room");

            // Two pumps that have been "back in service next week" since 1961.
            m.Space(at);
            foreach (float x in new[] { -1.1f, 1.1f })
            {
                m.Box(new(x, f + .12f, 7.6f), new(1.5f, .24f, 1.5f), Iron, .04f);
                m.Tube(Copper, .52f, new Vector3(x, f + .2f, 7.6f), new Vector3(x, f + 1.5f, 7.6f));
                m.Oval(new(x, f + 1.5f, 7.6f), new(.52f, .32f, .52f), Copper, 14);
                foreach (float y in new[] { .35f, .9f, 1.42f }) m.Tube(Lip, .56f, new Vector3(x, f + y, 7.6f), new Vector3(x, f + y + .07f, 7.6f));
                m.Tube(Rust, .16f, new Vector3(x, f + 1.7f, 7.6f), new Vector3(x, 3.7f, 7.6f), new Vector3(x, 3.7f, l));
                m.Oval(new(x, f + 1.1f, 7.06f), new(.17f, .17f, .05f), Cream, 14);
                m.Box(new(x + .04f, f + 1.14f, 7f), new(.02f, .14f, .02f), 0xb5402f, 0f, new(0f, 0f, 40f));
            }
            // The valve box joins them up. One block, to the wall: a gap as wide as a player is a gap a player gets stuck in.
            m.Box(new(0f, f + .5f, 7.6f), new(.72f, 1f, 1f), Iron, .03f);
            m.Tube(Rust, .1f, new Vector3(-.6f, f + 1.15f, 7.6f), new Vector3(.6f, f + 1.15f, 7.6f));
            m.Tube(Iron, .05f, new Vector3(0f, f + .62f, 7.1f), new Vector3(0f, f + .62f, 7f));
            m.Oval(new(0f, f + .62f, 6.98f), new(.2f, .2f, .035f), 0xb5402f, 14);
            Block(walls, new(0f, f + .9f, (6.85f + l) / 2f), new(3.7f, 1.8f, l - 6.85f));
            m.Batch("Pumps");

            // The inspector's desk, with a very full ashtray of carrot ends.
            m.Space(at);
            m.Box(new(4.2f, f + .74f, 4.6f), new(1f, .08f, 2f), Wood, .02f);
            foreach (int s in Sides) m.Box(new(4.2f, f + .36f, 4.6f + s * .85f), new(.9f, .72f, .1f), 0x6d452c, .02f);
            m.Box(new(4.15f, f + .8f, 4.9f), new(.45f, .04f, .32f), Cream, 0f, new(0f, 14f, 0f));
            m.Tube(Copper, .06f, new Vector3(4.4f, f + .78f, 4.1f), new Vector3(4.4f, f + 1.1f, 4.1f));
            m.Oval(new(4.36f, f + 1.16f, 4.1f), new(.2f, .1f, .2f), Copper, 12);
            Block(walls, new(4.2f, f + .4f, 4.6f), new(1f, .8f, 2f));
            m.Box(new(4.93f, f + 2f, 4.6f), new(.06f, 1.1f, 1.9f), 0x35594c, .01f);
            m.Batch("The inspector's desk");
            Letter("DAYS SINCE LAST\nPROTEIN: 0", at + new Vector3(4.88f, f + 2f, 4.6f), 90f, .021f, Cream);
            Letter("PLEASE FLUSH\nRESPONSIBLY", at + new Vector3(-4.95f, f + 2.4f, 3.4f), -90f, .035f, Cream);

            Strainer(at, walls);
            Ratsby(at, walls);

            var lit = new List<Vector3>();
            foreach (var p in new[] { new Vector3(-2.4f, h - .7f, 3f), new Vector3(2.4f, h - .7f, 5.6f) })
            {
                m.Tube(Black, .03f, at + p + Vector3.up * .7f, at + p + Vector3.up * .15f);
                m.Oval(at + p + Vector3.up * .1f, new(.34f, .12f, .34f), Copper, 14);
                lit.Add(at + p);
                Lamp(at + p + Vector3.down * .3f, 10f, 5f, k_LampLight);
            }
            m.Batch("Pump room lamp shades");
            Glass(lit);
        }

        void Strainer(Vector3 at, Transform walls)
        {
            const float f = PumpFloor;
            m.Space(at + new Vector3(-3.9f, f, 3.4f));
            m.Tube(Rust, .26f, new Vector3(-1.15f, 1.75f, 0f), new Vector3(-.35f, 1.7f, 0f), new Vector3(-.05f, 1.5f, 0f), new Vector3(0f, 1.2f, 0f));
            m.Tube(Iron, .3f, new Vector3(0f, 1.24f, 0f), new Vector3(0f, 1.14f, 0f));
            foreach (float y in new[] { .12f, .45f, .78f })
            {
                var ring = new Vector3[17];
                for (int i = 0; i < ring.Length; i++) ring[i] = new Vector3(Mathf.Sin(i * Mathf.PI / 8f) * .7f, y, Mathf.Cos(i * Mathf.PI / 8f) * .7f);
                m.Tube(Iron, .035f, ring);
            }
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI / 8f;
                m.Tube(0x6c7a80, .014f, new Vector3(Mathf.Sin(a) * .7f, 0f, Mathf.Cos(a) * .7f), new Vector3(Mathf.Sin(a) * .7f, .8f, Mathf.Cos(a) * .7f));
            }
            for (int i = 0; i < 14; i++)
                m.Oval(new(Any(-.45f, .45f), .1f + i * .02f, Any(-.45f, .45f)), new(.2f, .05f, .16f), i % 3 == 0 ? Moss : i % 3 == 1 ? 0x9fbf5a : Slime, 7, new(Any(-25f, 25f), Any(0f, 180f), 0f));
            m.Batch("The strainer");
            Block(walls, new(-4.1f, f + .45f, 3.4f), new(1.8f, .9f, 1.4f)); // to the wall

            var tubs = Child("Flushed whey", below.transform);
            tubs.transform.localPosition = at + new Vector3(-3.9f, f + .42f, 3.4f);
            var room = m;
            m = MeshAt(tubs.transform);
            foreach (var (x, z, tilt) in new[] { (-.18f, .1f, 14f), (.24f, -.12f, -20f) })
            {
                m.Box(new(x, .16f, z), new(.3f, .36f, .3f), 0xf2e5bf, .06f, new(tilt, 20f, 0f));
                m.Box(new(x, .16f, z), new(.31f, .14f, .31f), 0xb5402f, .06f, new(tilt, 20f, 0f));
            }
            m.Batch("Flushed whey");
            m.Finish();
            m = room;
            whey = tubs;
            SewerFind.Add(model, "Strainer", StrainerPoint, new(1.7f, 1.3f, 1.7f), () => SewerDirector.StrainerFull, () => "Fish the whey out of the strainer",
                () => SewerDirector.Instance.RequestStrainer());
        }

        GameObject whey;

        /// <summary>The Great Ratsby: the strongest animal in town, and the only honest weather forecast.</summary>
        void Ratsby(Vector3 at, Transform walls)
        {
            const float f = PumpFloor;
            const int Fur = 0x7c6a5c, Belly = 0xc9b39c, Pink = 0xe3a196;
            var spot = at + new Vector3(-3.7f, f, 6.6f);
            m.Space(spot, 140f);
            m.Box(new(0f, .3f, 0f), new(1.3f, .6f, .9f), Wood, .03f);
            foreach (int s in Sides) m.Box(new(s * .5f, .3f, .46f), new(.12f, .6f, .03f), 0x6d452c, 0f);
            m.Oval(new(0f, .84f, 0f), new(.2f, .22f, .16f), Fur, 12);            // hips
            m.Oval(new(0f, 1.06f, .01f), new(.3f, .24f, .2f), Fur, 14);          // that back
            foreach (int s in Sides)
            {
                m.Oval(new(s * .11f, 1.08f, .16f), new(.13f, .1f, .07f), Belly, 10); // pecs
                m.Oval(new(s * .11f, .68f, .06f), new(.09f, .12f, .15f), Fur, 8);
                m.Oval(new(s * .12f, .63f, .16f), new(.06f, .03f, .11f), Pink, 8);
                m.Oval(new(s * .13f, 1.5f, -.02f), new(.09f, .1f, .03f), Pink, 10);  // ears
                m.Oval(new(s * .06f, 1.41f, .15f), new(.022f, .028f, .02f), Black, 8);
                m.Oval(new(s * .3f, 1.17f, .02f), new(.1f, .1f, .1f), Fur, 10);
            }
            for (int i = 0; i < 3; i++) m.Box(new(0f, .84f + i * .07f, .165f), new(.17f, .05f, .03f), Belly, .01f);
            m.Oval(new(0f, 1.38f, .04f), new(.13f, .13f, .15f), Fur, 12);
            m.Oval(new(0f, 1.34f, .19f), new(.06f, .05f, .1f), Fur, 10);
            m.Oval(new(0f, 1.35f, .29f), new(.022f, .02f, .02f), Pink, 6);
            m.Box(new(0f, 1.45f, .05f), new(.27f, .045f, .29f), 0xb5402f, .015f); // headband
            m.Tube(Pink, .025f, new Vector3(0f, .72f, -.12f), new Vector3(.1f, .66f, -.35f), new Vector3(.32f, .63f, -.36f), new Vector3(.46f, .63f, -.2f));
            m.Batch("The Great Ratsby");
            Block(walls, new(-4.025f, f + .6f, 6.6f), new(1.95f, 1.2f, 1.3f)); // to the wall

            var lift = Child("Chickpea barbell", below.transform);
            lift.transform.SetLocalPositionAndRotation(spot, Quaternion.Euler(0f, 140f, 0f));
            var room = m;
            m = MeshAt(lift.transform);
            m.Tube(Iron, .015f, new Vector3(-.55f, 1.3f, .14f), new Vector3(.55f, 1.3f, .14f));
            foreach (int s in Sides)
            {
                m.Oval(new(s * .55f, 1.3f, .14f), new(.13f, .12f, .12f), 0xe0b872, 10);
                m.Oval(new(s * .55f, 1.31f, .26f), new(.03f, .05f, .03f), 0xc99a55, 6);
                m.Tube(Fur, .055f, new Vector3(s * .33f, 1.12f, .04f), new Vector3(s * .4f, 1.18f, .12f), new Vector3(s * .34f, 1.29f, .14f));
            }
            m.Batch("Chickpea barbell");
            m.Finish();
            m = room;
            barbell = lift.transform;
            SewerFind.Add(model, "The Great Ratsby", spot + Vector3.up * 1f, new(1.4f, 1.6f, 1.4f), () => SewerDirector.Known, () => "Ask the Great Ratsby about the weather", Squeak);
        }

        void Squeak()
        {
            var state = Economy.GameState.Instance;
            if (state == null) return;
            double hours = SewerRules.HoursToFlood(state.Now);
            string text = hours == 0 ? "He points at the water. Then at you. Then at the ladder."
                : hours > 0 ? $"He mimes a big wave and squeaks {Mathf.Max(1, Mathf.RoundToInt((float)hours))} time{(hours >= 1.5 ? "s" : "")}. A flood in about that many hours."
                : (line++ % 4) switch
                {
                    0 => "He shrugs. No flood within a day. Then he does another set.",
                    1 => "No flood in sight. He offers you half a chickpea. You're touched.",
                    2 => "No flood in sight. He flexes. You feel small.",
                    _ => "No flood in sight. He taps his nose: the inspector hears splashing, not walking on the side.",
                };
            PhoneController.Toast("The Great Ratsby", text, false);
        }

        // ---------------------------------------------------------------- the water

        void Water()
        {
            var go = Child("Sewer water", below.transform);
            water = go.transform;
            m = MeshAt(water);
            for (int i = 0; i < Tunnels.Length; i++)
            {
                var (start, yaw, length) = Span(i);
                m.Space(new(start.x, 0f, start.z), yaw);
                m.Panel(new(-HalfWidth, 0f, 0f), new(-HalfWidth, 0f, length), new(HalfWidth, 0f, length), new(HalfWidth, 0f, 0f), 0x50683f);
            }
            foreach (var node in Nodes)
            {
                m.Space(At(node, 0f));
                m.Panel(new(-Half, 0f, -Half), new(-Half, 0f, Half), new(Half, 0f, Half), new(Half, 0f, -Half), 0x50683f);
            }
            // Into the pump room, up to the steps.
            m.Space(new(Room.x, 0f, Room.z));
            m.Panel(new(-k_RoomHalf, 0f, 0f), new(-k_RoomHalf, 0f, k_RoomLength), new(k_RoomHalf, 0f, k_RoomLength), new(k_RoomHalf, 0f, 0f), 0x50683f);
            var surface = m.Batch("Water", true).GetComponent<MeshRenderer>();
            surface.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            surface.sharedMaterial.SetFloat("_Smoothness", .88f);
            surface.sharedMaterial.SetColor("_EmissionColor", new Color(.004f, .012f, .004f));
            m.Finish();
            water.localPosition = Vector3.up * (SewerRules.Bottom + SewerRules.DryWater);

            if (!Application.isPlaying) return;
            // Streaks of foam show which way the water goes.
            var streaks = Child("Foam", below.transform);
            m = MeshAt(streaks.transform);
            for (int i = 0; i < 9; i++)
                m.Oval(new(Any(-.9f, .9f), 0f, Any(-3.4f, 3.4f)), new(Any(.02f, .06f), .008f, Any(.25f, .8f)), i % 3 == 0 ? 0xb9c79a : 0x7f9663, 12);
            m.Batch("Foam", true).GetComponent<MeshRenderer>().sharedMaterial.SetColor("_EmissionColor", new Color(.022f, .042f, .024f)); // or it turns black between the lamps
            m.Finish();
            for (int i = 0; i < Tunnels.Length; i++)
            {
                float length = Span(i).length;
                int pieces = Mathf.Max(1, Mathf.FloorToInt(length / 7f));
                for (int k = 0; k < pieces; k++)
                    foam.Add((i == 0 && k == 0 ? streaks.transform : Instantiate(streaks, below.transform).transform, i, k * length / pieces));
            }
            foreach (var (piece, _, _) in foam) piece.gameObject.hideFlags = HideFlags.DontSave;
            for (int i = 0; i < 16; i++)
            {
                var thing = Child(i == 0 ? "Rubber duck" : "Lettuce", below.transform);
                m = MeshAt(thing.transform);
                if (i == 0)
                {
                    m.Oval(new(0f, .05f, 0f), new(.13f, .09f, .18f), 0xffcf3f, 10);
                    m.Oval(new(0f, .19f, .09f), new(.08f, .08f, .08f), 0xffcf3f, 10);
                    m.Oval(new(0f, .18f, .19f), new(.04f, .02f, .05f), 0xf08030, 6);
                    foreach (int s in Sides) m.Oval(new(s * .05f, .22f, .15f), new(.012f, .016f, .012f), Black, 6);
                }
                else
                    for (int k = 0; k < 3; k++)
                        m.Oval(new(Any(-.1f, .1f), .015f + k * .012f, Any(-.1f, .1f)), new(.17f, .02f, .13f), k == 1 ? 0xa9c95f : Moss, 7, new(0f, k * 55f, Any(-9f, 9f)));
                m.Batch(thing.name);
                m.Finish();
                drift.Add((thing.transform, i % Tunnels.Length, Any(0f, 60f), Any(.25f, .5f)));
            }
        }

        // ---------------------------------------------------------------- while the game runs

        void Update()
        {
            if (!Application.isPlaying || !below) return;
            bool here = LocalBelow;
            if (below.activeSelf != here) below.SetActive(here);
            if (!here) return;
            float depth = SewerDirector.Water;
            water.localPosition = Vector3.up * (SewerRules.Bottom + depth + .012f * Mathf.Sin(Time.time * 1.1f));
            if (whey && whey.activeSelf != SewerDirector.StrainerFull) whey.SetActive(SewerDirector.StrainerFull);
            if (barbell)
            {
                float push = Mathf.SmoothStep(0f, 1f, Mathf.PingPong(Time.time * .9f, 1f));
                var p = barbell.localPosition;
                p.y = Room.y + PumpFloor + push * .16f;
                barbell.localPosition = p;
            }
            if (!sky) sky = FindAnyObjectByType<DayNightLighting>();
            float day = sky ? Mathf.Max(.06f, sky.DaylightLevel * (1f - .5f * sky.Conditions.Cloud)) : 1f;
            foreach (var (light, bright) in daylight) if (light) light.intensity = bright * day;
            foreach (var glow in skylights) if (glow) glow.SetColor("_EmissionColor", new Color(.7f, .85f, 1f) * (1.4f * day));
            float ran = (float)((Economy.GameState.Instance ? Economy.GameState.Instance.Now * 1200 : Time.timeAsDouble) % 100000);
            foreach (var (streaks, tunnel, from) in foam)
            {
                var (start, yaw, length) = Span(tunnel);
                float z = Mathf.Repeat(from + ran * .45f, length);
                var at = start + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0f, z);
                streaks.SetPositionAndRotation(new(at.x, water.position.y, at.z), Quaternion.Euler(0f, yaw, 0f));
                float size = Mathf.Clamp01(Mathf.Min(z, length - z) / 1.5f); // never through the wall at the end
                streaks.localScale = new(1f, 1f, Mathf.Max(.001f, size));
            }
            foreach (var (thing, tunnel, phase, speed) in drift)
            {
                var (start, yaw, length) = Span(tunnel);
                float z = Mathf.Repeat(phase * 3f + (float)(Economy.GameState.Instance ? Economy.GameState.Instance.Now * 1200 : Time.time) * speed, length);
                float x = .55f * Mathf.Sin(z * .7f + phase);
                var at = start + Quaternion.Euler(0f, yaw, 0f) * new Vector3(x, 0f, z);
                thing.SetPositionAndRotation(new(at.x, water.position.y, at.z), Quaternion.Euler(0f, phase * 40f + Time.time * 9f, 3f * Mathf.Sin(Time.time * 1.4f + phase)));
            }
        }

        void LateUpdate()
        {
            if (!Application.isPlaying || !below || !below.activeSelf) return;
            foreach (var player in PlayerHeat.All)
                if (player && player.IsSpawned) Torch(player, player == PlayerHeat.Local, new Color(1f, .88f, .66f), !player.IsHidden);
            foreach (var officer in OfficerNpc.All)
                if (officer && officer.IsSpawned) Torch(officer, false, new Color(.72f, 1f, .78f), officer.IsOnDuty);
            gone.Clear();
            foreach (var who in torches.Keys) if (!who) gone.Add(who);
            foreach (var who in gone)
            {
                if (torches[who].glow) Destroy(torches[who].glow.gameObject);
                if (torches[who].beam) Destroy(torches[who].beam.gameObject);
                torches.Remove(who);
            }
        }

        /// <summary>Everybody down here carries a torch, so you see each other, and the inspector, coming.</summary>
        void Torch(Component who, bool mine, Color colour, bool lit)
        {
            var at = who.transform.position;
            lit &= SewerRules.Below(at);
            if (!torches.TryGetValue(who, out var torch))
            {
                if (!lit) return;
                var beam = Lamp(at, 17f, 9f, colour);
                beam.type = LightType.Spot;
                beam.spotAngle = 62f;
                beam.innerSpotAngle = 24f;
                torches[who] = torch = (Lamp(at, 7f, 1.6f, colour), beam);
                if (!mine) // the lamp itself, so you see it from the far end of a tunnel
                {
                    var lens = MeshAt(beam.transform);
                    lens.Oval(Vector3.zero, new(.08f, .08f, .05f), Black, 12);
                    lens.Batch("Torch", true).GetComponent<MeshRenderer>().sharedMaterial.SetColor("_EmissionColor", colour * colour * colour * 1.1f);
                    lens.Finish();
                }
            }
            if (torch.glow.gameObject.activeSelf != lit)
            {
                torch.glow.gameObject.SetActive(lit);
                torch.beam.gameObject.SetActive(lit);
            }
            if (!lit) return;
            var eyes = mine && Camera.main ? Camera.main.transform : null;
            var look = eyes ? eyes.rotation : who.transform.rotation;
            var hand = eyes ? eyes.position + look * new Vector3(.2f, -.25f, .1f) : at + Vector3.up * 1.08f + look * new Vector3(.27f, 0f, .42f);
            torch.glow.transform.position = at + Vector3.up * 1.7f;
            torch.beam.transform.SetPositionAndRotation(hand, look * Quaternion.Euler(eyes ? 0f : 8f, 0f, 0f));
        }

        /// <summary>How deep feet at this place stand in the sewer water (metres).</summary>
        public static float Depth(Vector3 feet) => SewerRules.Depth(feet, SewerDirector.Water);
    }
}
