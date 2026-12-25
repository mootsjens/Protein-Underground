using ProteinUnderground.Progress;
using UnityEngine;
using UnityEngine.AI;

namespace ProteinUnderground.World
{
    /// <summary>
    /// The Ministry Quarter: the gate in Maple Square's west hedge, the square with the Minister's statue, the headquarters
    /// (<see cref="Headquarters"/>) and the TV studio (<see cref="Studio"/>). Built in town coordinates, under the Greybox so its
    /// colliders are part of the navmesh. The square is wide and straight from the gate to the front doors on purpose: a crowd fits.
    /// </summary>
    public sealed partial class Ministry : GeneratedModel
    {
        public Material lettering;

        const int Pale = 0xe9e2cc, Stone = 0xcfc5a9, Pine = 0x1f4f3f, Moss = 0x2f6a4b, Gold = 0xf0b23e, Ink = 0x222b30, Cream = 0xfff1c7;
        const int Red = 0xc8392b, Glass = 0xffdf8f, Lawn = 0x7da24c, Leaf = 0x4e8a42, Iron = 0x35434b, Wood = 0x7d4a2e, Bronze = 0xb98237;
        static readonly int[] Sides = { -1, 1 };

        public const float West = -94f, East = -28f, South = 68f, North = 148.5f;
        /// <summary>The line from the gate, past the statue, to the front doors.</summary>
        public const float Axis = 125f;
        const float k_GateX = -26f;

        public static readonly Vector3 GatePoint = new(-31f, 0f, Axis), StatuePoint = new(-50f, 0f, Axis), MeetingPoint = new(-50f, 0f, 119.6f);
        public static readonly Vector3 SquareStation = new(-66.5f, 0f, 106.5f), StudioStation = new(-46f, 0f, 70.8f), HallStation = new(-82f, 0f, 140.6f);

        /// <summary>Round the square, day and night.</summary>
        public static Vector3[] SquareRound => new Vector3[] { new(-34f, 0f, 125f), new(-41f, 0f, 115f), new(-58f, 0f, 115f), new(-65f, 0f, 125f), new(-58f, 0f, 135f), new(-41f, 0f, 135f) };
        /// <summary>Round the outside of the studio, past its door.</summary>
        public static Vector3[] StudioRound => new Vector3[] { new(-55f, 0f, 102f), new(-40f, 0f, 102f), new(-40f, 0f, 71.4f), new(-55f, 0f, 71.4f), new(-70f, 0f, 71.4f), new(-70f, 0f, 102f) };
        /// <summary>Up and down the corridor, and through the lobby.</summary>
        public static Vector3[] HallRound => new Vector3[] { new(-82f, 0f, 139f), new(-82f, 0f, 125f), new(-75.8f, 0f, 125f), new(-75.8f, 0f, 116.5f), new(-75.8f, 0f, 133f), new(-75.8f, 0f, 125f), new(-82f, 0f, 125f), new(-82f, 0f, 110f) };

        protected override string[] PlaceholderNames => System.Array.Empty<string>();
        protected override bool HidesPeople => true;
        public void Rebuild() => RebuildModel();

        public static bool Covers(Vector3 p) => p.x > West && p.x < East + 1f && p.z > South && p.z < North;
        public static bool OnGrass(Vector3 p) => (p.z > 138f && p.x > -70f) || (p.x > -38f && p.z < 101f);

        Transform gate;
        BoxCollider barrier;
        NavMeshObstacle obstacle;
        TextMesh status, prompter;
        GameObject airLights;
        readonly System.Collections.Generic.List<Light> lamps = new();
        float travel;
        bool open;

        protected override void Sculpt()
        {
            lamps.Clear();
            m.WindowGlass(Glass, 0);
            Ground();
            Walls();
            Gate();
            Square();
            Statue();
            Yard();
            Garden();
            Headquarters();
            Studio();
        }

        void Update()
        {
            if (!Application.isPlaying || !gate) return;
            if (open != ProgressDirector.MinistryOpen) SetOpen(!open);
            if (travel != (open ? 1f : 0f))
            {
                travel = open ? Mathf.MoveTowards(travel, 1f, Time.deltaTime / 1.8f) : 0f;
                gate.localPosition = Vector3.down * (4.3f * Mathf.SmoothStep(0f, 1f, travel));
                barrier.enabled = travel < .98f;
            }
            bool live = MinistryDirector.IsLive;
            if (airLights.activeSelf != live) airLights.SetActive(live);
            var words = live ? Mathf.Max(0, Mathf.CeilToInt(MinistryRules.AirSeconds - MinistryDirector.LiveSeconds)).ToString() : "SMILE";
            if (prompter.text != words) prompter.text = words;
            var eye = Camera.main;
            if (!eye) return;
            foreach (var lamp in lamps)
            {
                bool near = (lamp.transform.position - eye.transform.position).sqrMagnitude < 45f * 45f;
                if (lamp.enabled != near) lamp.enabled = near;
            }
        }

        void SetOpen(bool value)
        {
            open = value;
            status.text = open ? "WELCOME.  ADMIRE  QUIETLY." : "LOCKED  •  LIBERATOR  REQUIRED";
            status.color = open ? new Color(.65f, 1f, .76f) : new Color(1f, .78f, .3f);
            obstacle.enabled = !open;
            barrier.enabled = true;
        }

        // ---------------------------------------------------------------- helpers

        void Block(Vector3 center, Vector3 size)
        {
            var box = model.gameObject.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
        }

        /// <summary>A solid box from corner to corner: what you see is what you bump into.</summary>
        void Solid(float x0, float x1, float y0, float y1, float z0, float z1, int colour, float bevel = 0f)
        {
            Vector3 at = new((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f), size = new(x1 - x0, y1 - y0, z1 - z0);
            m.Box(at, size, colour, bevel);
            Block(at, size);
        }

        TextMesh Letter(string text, Vector3 at, float yaw, float size, int colour, Transform on = null)
        {
            var go = new GameObject("Ministry lettering") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(on ? on : model, false);
            go.transform.SetLocalPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            var t = go.AddComponent<TextMesh>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = 80;
            t.characterSize = size;
            t.fontStyle = FontStyle.Bold;
            t.anchor = TextAnchor.MiddleCenter;
            t.alignment = TextAlignment.Center;
            // The lettering shader takes its colour as light: dark paint has to be converted or it comes out pale.
            Color paint = new Color32((byte)(colour >> 16), (byte)(colour >> 8), (byte)colour, 255);
            t.color = paint.grayscale < .5f ? paint.linear : paint;
            t.text = text;
            go.GetComponent<MeshRenderer>().sharedMaterial = lettering ? lettering : t.font.material;
            return t;
        }

        /// <summary>A painted board in a frame, as big as its text. <paramref name="at"/> is on the wall behind it, and
        /// <paramref name="yaw"/> as for lettering: 0 is read by somebody who looks north.</summary>
        void Sign(string text, Vector3 at, float yaw, float size, int ink, int board, int frame)
        {
            Vector2 words = MinistryRules.TextSize(text, size);
            float line = size * 8f, w = words.x + line * 1.1f, h = words.y + line * .75f;
            float rim = Mathf.Clamp(line * .22f, .018f, .14f), deep = rim * .8f + .012f;
            m.Space(at, yaw);
            m.Box(new(0f, 0f, -deep * .3f), new(w, h, deep * .6f), board, 0f);
            foreach (int s in Sides)
            {
                m.Box(new(s * (w + rim) / 2f, 0f, -deep / 2f), new(rim, h + rim * 2f, deep), frame, rim * .25f);
                m.Box(new(0f, s * (h + rim) / 2f, -deep / 2f), new(w, rim, deep), frame, rim * .25f);
            }
            m.Batch("Ministry sign");
            Letter(text, at + Quaternion.Euler(0f, yaw, 0f) * Vector3.back * (deep * .6f + .006f), yaw, size, ink);
        }

        /// <summary>A lamp indoors: always on, but only burning while somebody is near enough to see it.</summary>
        void Lamp(Vector3 at, float range, float strength, Color colour)
        {
            var go = new GameObject("Ministry lamp") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(model, false);
            go.transform.localPosition = at;
            var lamp = go.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = range;
            lamp.intensity = strength;
            lamp.color = colour;
            lamp.shadows = LightShadows.None;
            lamps.Add(lamp);
        }

        static readonly Color k_Warm = new(1f, .88f, .66f), k_Cold = new(.72f, .9f, 1f);

        // ---------------------------------------------------------------- outside

        void Ground()
        {
            m.Box(new(-61f, .012f, 108.2f), new(66f, .024f, 80.5f), 0xb9b094, 0f);
            // Slabs, with a green carpet of them from the gate to the doors.
            for (int i = 0; i < 13; i++)
            for (int j = 0; j < 12; j++)
            {
                float x = -68.6f + i * 3.2f, z = 103.6f + j * 3.1f;
                if (z > 137.5f) continue;
                m.Box(new(x, .03f, z), new(3.12f, .03f, 3.02f), (i * 5 + j * 3) % 7 == 0 ? 0xd9cfb2 : (i + j) % 2 == 0 ? Stone : 0xc5bb9e, 0f);
            }
            m.Box(new(-49f, .05f, Axis), new(40f, .014f, 6.4f), Moss, 0f);
            foreach (int s in Sides)
                m.Box(new(-49f, .054f, Axis + s * 3.1f), new(40f, .014f, .22f), Gold, 0f);
            m.Box(new(-21f, .022f, Axis), new(10.2f, .044f, 3f), 0xbea588, 0f); // from Maple Square to the gate
            m.Box(new(-49.5f, .034f, 143.2f), new(41f, .02f, 10.6f), Lawn, 0f);
            m.Box(new(-33.2f, .034f, 84.5f), new(9.8f, .02f, 33f), Lawn, 0f);
            m.Box(new(-82f, .03f, 87.6f), new(23f, .02f, 38.8f), 0x4b4f55, 0f);
            for (int i = 0; i < 5; i++)
                m.Box(new(-92.3f + i * 4.2f, .044f, 76.5f), new(.12f, .01f, 6f), Cream, 0f);
            m.Batch("Ministry paving");
        }

        void Walls()
        {
            void Wall(float x0, float x1, float z0, float z1)
            {
                Vector3 at = new((x0 + x1) / 2f, 0f, (z0 + z1) / 2f);
                bool along = x1 - x0 > z1 - z0;
                float length = along ? x1 - x0 : z1 - z0;
                m.Box(at + Vector3.up * 2.2f, new(x1 - x0, 4.4f, z1 - z0), Pale, 0f);
                Block(at + Vector3.up * 3f, new(x1 - x0, 6f, z1 - z0));
                m.Box(at + Vector3.up * .4f, new(x1 - x0 + .16f, .8f, z1 - z0 + .16f), Pine, 0f);
                m.Box(at + Vector3.up * 4.5f, new(x1 - x0 + .24f, .24f, z1 - z0 + .24f), Moss, .04f);
                int n = Mathf.Max(1, Mathf.RoundToInt(length / 5.5f));
                for (int i = 0; i <= n; i++)
                {
                    float d = (i / (float)n - .5f) * (length - .6f);
                    var p = at + (along ? new Vector3(d, 0f, 0f) : new Vector3(0f, 0f, d));
                    m.Box(p + Vector3.up * 2.4f, new(.9f, 4.8f, .9f), Stone, .05f);
                    m.Oval(p + Vector3.up * 5f, new(.34f, .34f, .34f), i % 2 == 0 ? Gold : Leaf, 12);
                }
            }
            Wall(West - .6f, West, South, North);
            Wall(West - .6f, East + .6f, South - .6f, South);
            Wall(West - .6f, East + .6f, North, North + .6f);
            Wall(East, East + .6f, South, Axis - 4f);
            Wall(East, East + .6f, Axis + 4f, North);
            // Between the wall and the hedge of Maple Heights.
            foreach (int s in Sides)
                Solid(East + .3f, k_GateX + .2f, 0f, 4.4f, Axis + s * 3.95f - .35f, Axis + s * 3.95f + .35f, Pale);
            m.Batch("Ministry walls");
        }

        void Gate()
        {
            foreach (int s in Sides)
            {
                float z = Axis + s * 3.5f;
                Block(new(k_GateX, 2.7f, z), new(1.5f, 5.4f, 1.3f));
                m.Box(new(k_GateX, 2.7f, z), new(1.5f, 5.4f, 1.3f), Pale, .05f);
                foreach (float y in new[] { .4f, 3.6f, 5.3f })
                    m.Box(new(k_GateX, y, z), new(1.8f, .34f, 1.6f), Pine, .04f);
                Broccoli(new(k_GateX, 5.4f, z), .62f, Gold, 0xffc94d);
            }
            m.Box(new(k_GateX, 4.65f, Axis), new(.9f, 1.7f, 6.4f), Pine, .08f);
            foreach (float y in new[] { 3.84f, 5.46f })
                m.Box(new(k_GateX, y, Axis), new(1f, .12f, 6.4f), Gold, .02f);
            m.Batch("Ministry gate arch");
            Letter("MINISTRY  QUARTER", new(k_GateX + .48f, 4.96f, Axis), -90f, .052f, Cream);
            status = Letter("", new(k_GateX + .48f, 4.28f, Axis), -90f, .03f, Cream);
            Letter("THANK YOU FOR ADMIRING", new(k_GateX - .48f, 4.65f, Axis), 90f, .042f, Cream);
            m.StreetLight(new(k_GateX - 2f, 4.4f, Axis));

            for (int i = -9; i <= 9; i++)
            {
                float z = Axis + i * .303f;
                m.Box(new(k_GateX, 1.8f, z), new(.12f, 3.6f, .09f), Iron, 0f);
                m.Oval(new(k_GateX, 3.6f, z), new(.08f, .2f, .08f), Gold, 8);
            }
            foreach (float y in new[] { .25f, 1.9f, 3.35f })
                m.Box(new(k_GateX, y, Axis), new(.2f, .15f, 5.84f), Gold, .02f);
            m.Oval(new(k_GateX, 1.9f, Axis), new(.2f, .8f, .8f), Pine, 20);
            gate = m.Batch("Ministry gate");
            barrier = gate.gameObject.AddComponent<BoxCollider>();
            barrier.center = new(k_GateX, 1.9f, Axis);
            barrier.size = new(.44f, 3.8f, 5.9f);
            obstacle = gate.gameObject.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = barrier.center;
            obstacle.size = barrier.size;
            obstacle.carving = true;
            travel = 0f;
            SetOpen(Application.isPlaying && ProgressDirector.MinistryOpen);
            if (!Application.isPlaying) barrier.enabled = obstacle.enabled = false; // the navmesh goes through; a closed gate carves it

            // The booth where nobody has ever been let through without a sigh.
            var at = new Vector3(-31.8f, 0f, 131.4f);
            Block(at + Vector3.up * 1.4f, new(2.4f, 2.8f, 2.4f));
            m.Space(at);
            m.Box(new(0f, 1.3f, 0f), new(2.2f, 2.6f, 2.2f), Pale, .05f);
            m.Box(new(0f, .4f, 0f), new(2.3f, .8f, 2.3f), Pine, .04f);
            m.Box(new(0f, 2.75f, 0f), new(2.8f, .24f, 2.8f), Moss, .06f);
            m.Box(new(0f, 1.65f, -1.12f), new(1.6f, .95f, .06f), Glass, .01f);
            m.Box(new(1.12f, 1.65f, 0f), new(.06f, .95f, 1.6f), Glass, .01f);
            m.Batch("Ministry booth");
            Sign("NO BAGS. NO ARMS.", at + new Vector3(0f, 2.36f, -1.1f), 0f, .018f, Ink, Cream, Gold);
        }

        void Broccoli(Vector3 foot, float size, int stalk, int top)
        {
            m.Tube(stalk, size * .28f, foot, foot + Vector3.up * size * .9f);
            for (int i = 0; i < 6; i++)
            {
                var out_ = Quaternion.Euler(0f, i * 60f, 0f) * Vector3.forward;
                m.Oval(foot + out_ * size * .5f + Vector3.up * size * (1.05f + i % 2 * .1f), Vector3.one * size * .46f, i % 2 == 0 ? top : stalk, 10);
            }
            m.Oval(foot + Vector3.up * size * 1.45f, Vector3.one * size * .56f, top, 12);
        }

        void Square()
        {
            // Banners on both sides of the carpet, all with the same sprig on them.
            foreach (int s in Sides)
            for (int i = 0; i < 5; i++)
            {
                var p = new Vector3(-64f + i * 7.2f, 0f, Axis + s * 7.6f);
                Block(p + Vector3.up * 1.6f, new(.5f, 3.2f, .5f));
                m.Box(p + Vector3.up * .3f, new(.8f, .6f, .8f), Stone, .05f);
                m.Tube(Iron, .08f, p, p + Vector3.up * 7f);
                m.Oval(p + Vector3.up * 7.05f, Vector3.one * .2f, Gold, 10);
                m.Box(p + new Vector3(.75f, 6.6f, 0f), new(1.7f, .09f, .09f), Gold, .01f);
                m.Box(p + new Vector3(.8f, 4.9f, 0f), new(1.4f, 3.3f, .05f), i % 2 == 0 ? Pine : Moss, 0f);
                foreach (int side in Sides)
                {
                    m.Oval(p + new Vector3(.8f, 5.3f, side * .03f), new(.42f, .42f, .02f), Cream, 18);
                    for (int k = -1; k <= 1; k++)
                        m.Oval(p + new Vector3(.8f + k * .14f, 5.36f - Mathf.Abs(k) * .08f, side * .055f), new(.09f, .2f, .015f), Leaf, 10, new(0f, 0f, -k * 32f));
                    m.Box(p + new Vector3(.8f, 4.1f, side * .035f), new(1f, .1f, .02f), Gold, 0f);
                }
            }
            m.Batch("Ministry banners");

            foreach (int s in Sides)
            for (int i = 0; i < 4; i++)
            {
                var p = new Vector3(-60.4f + i * 7.2f, 0f, Axis + s * 7.6f);
                m.Tube(Iron, .07f, p, p + Vector3.up * 3.2f);
                m.Box(p + Vector3.up * .3f, new(.34f, .6f, .34f), Pine, .03f);
                m.Oval(p + Vector3.up * 3.4f, Vector3.one * .3f, Glass, 14);
                m.Box(p + Vector3.up * 3.14f, new(.44f, .08f, .44f), Gold, .01f);
                Block(p + Vector3.up * 1.6f, new(.28f, 3.2f, .28f));
                m.StreetLight(p + Vector3.up * 3.1f);
            }
            // Cabbages in stone tubs, at attention.
            foreach (int s in Sides)
            for (int i = 0; i < 4; i++)
            {
                var p = new Vector3(-64f + i * 9.4f, 0f, Axis + s * 12.2f - (s < 0 ? 1.4f : 0f));
                Block(p + Vector3.up * .4f, new(2.6f, .8f, 1.1f));
                m.Box(p + Vector3.up * .36f, new(2.6f, .72f, 1.1f), Pale, .08f);
                m.Box(p + Vector3.up * .72f, new(2.3f, .06f, .8f), 0x5b4030, 0f);
                for (int k = -1; k <= 1; k++)
                {
                    m.Oval(p + new Vector3(k * .72f, .92f, 0f), new(.36f, .3f, .36f), 0x8fbf5a, 12);
                    m.Oval(p + new Vector3(k * .72f, 1.02f, .04f), new(.22f, .24f, .22f), 0xc4df8c, 10);
                }
            }
            m.Batch("Lamps and cabbages");

            // The north lawn: clipped into broccoli. Complaints are welcome, and composted.
            for (int i = 0; i < 6; i++)
            {
                var p = new Vector3(-66f + i * 6.6f, 0f, 143.6f + i % 2 * 1.4f);
                Broccoli(p, 1.9f, 0x6e8f42, i % 2 == 0 ? Leaf : 0x5f9a4c);
                Block(p + Vector3.up * 1.4f, new(1.1f, 2.8f, 1.1f));
            }
            var box = new Vector3(-37.5f, 0f, 139.3f);
            Block(box + Vector3.up * .8f, new(1.2f, 1.6f, .8f));
            m.Box(box + Vector3.up * .75f, new(1.1f, 1.5f, .7f), Red, .06f);
            m.Box(box + new Vector3(0f, 1.15f, -.36f), new(.7f, .07f, .04f), Ink, 0f);
            m.Tube(Iron, .16f, box + new Vector3(.3f, .5f, .2f), box + new Vector3(1f, .5f, .2f), box + new Vector3(1.4f, .9f, .2f));
            m.Batch("Broccoli hedges and the complaints box");
            Sign("COMPLAINTS", box + new Vector3(0f, 1.325f, -.35f), 0f, .012f, Ink, Cream, Gold);
            Sign("(STRAIGHT TO COMPOST)", box + new Vector3(0f, .95f, -.35f), 0f, .0065f, Ink, Cream, Gold);
        }

        void Statue()
        {
            // The Minister, four times life size, which he says is modest.
            Block(StatuePoint + Vector3.up * 1.5f, new(4.4f, 3f, 4.4f));
            m.Space(StatuePoint, 90f); // looks at the gate
            m.Box(new(0f, .2f, 0f), new(5f, .4f, 5f), Stone, .06f);
            m.Box(new(0f, 1.4f, 0f), new(3.6f, 2.2f, 3.6f), Pale, .08f);
            m.Box(new(0f, 2.55f, 0f), new(4f, .24f, 4f), Pine, .05f);
            m.Batch("Statue plinth");
            Sign("HE WATCHES\nWHAT YOU EAT", StatuePoint + new Vector3(1.8f, 1.45f, 0f), -90f, .042f, Gold, Pine, Gold);

            m.Space(StatuePoint + Vector3.up * 2.66f, 90f);
            foreach (int s in Sides)
            {
                m.Oval(new(s * .42f, .14f, .16f), new(.28f, .16f, .52f), Bronze, 14);
                m.Tube(Bronze, .27f, new Vector3(s * .42f, .1f, 0f), new Vector3(s * .4f, 1.2f, .02f), new Vector3(s * .33f, 2.4f, 0f));
            }
            m.Profile(Bronze, 180f, (2f, .1f, .1f, 0f), (2.02f, .86f, .66f, 0f), (2.7f, .74f, .54f, 0f), (3.5f, .82f, .56f, 0f), (4.1f, .98f, .56f, 0f), (4.4f, .72f, .44f, 0f), (4.56f, .28f, .28f, 0f), (4.7f, .26f, .26f, 0f));
            for (int i = 0; i < 3; i++)
                m.Oval(new(0f, 3.8f - i * .42f, .54f), Vector3.one * .07f, Gold, 10);
            m.Tube(Gold, .08f, new Vector3(-.72f, 4.2f, .3f), new Vector3(0f, 3.5f, .62f), new Vector3(.66f, 2.8f, .36f));
            // One hand on his heart, the other holding up a sprig.
            m.Tube(Bronze, .2f, new Vector3(-.9f, 4.1f, 0f), new Vector3(-1.2f, 3.3f, .2f), new Vector3(-.3f, 3.5f, .66f));
            m.Tube(Bronze, .2f, new Vector3(.9f, 4.1f, 0f), new Vector3(1.4f, 4.4f, .3f), new Vector3(1.5f, 5.5f, .5f));
            m.Oval(new(1.5f, 5.62f, .5f), new(.22f, .26f, .22f), Bronze, 12);
            m.Tube(Leaf, .05f, new Vector3(1.5f, 5.6f, .5f), new Vector3(1.52f, 7f, .52f));
            for (int i = 0; i < 6; i++)
                m.Oval(new(1.51f + (i % 2 == 0 ? .2f : -.2f), 6f + i * .17f, .52f), new(.24f, .1f, .12f), i % 2 == 0 ? Leaf : 0x79ad4a, 10, new(0f, 0f, i % 2 == 0 ? 30f : -30f));
            m.Oval(new(0f, 5.22f, .02f), new(.5f, .6f, .52f), Bronze, 20);
            m.Oval(new(0f, 5.18f, .55f), new(.1f, .18f, .14f), Bronze, 12);
            foreach (int s in Sides)
            {
                m.Tube(0x7d5420, .045f, new Vector3(0f, 4.98f, .54f), new Vector3(s * .26f, 4.96f, .5f), new Vector3(s * .42f, 5.08f, .38f));
                m.Oval(new(s * .19f, 5.33f, .47f), new(.09f, .05f, .05f), 0x7d5420, 10);
                m.Oval(new(s * .5f, 5.2f, 0f), new(.08f, .16f, .11f), Bronze, 10);
            }
            m.Profile(Bronze, 180f, (5.55f, .1f, .1f, 0f), (5.55f, .86f, .82f, 0f), (5.63f, .86f, .82f, 0f), (5.65f, .54f, .54f, 0f), (6.7f, .6f, .6f, 0f), (6.72f, .1f, .1f, 0f));
            m.Profile(Gold, 180f, (5.68f, .57f, .57f, 0f), (5.84f, .57f, .57f, 0f));
            var statue = m.Batch("Statue of Minister Thyme").GetComponent<MeshRenderer>();
            var polish = new MaterialPropertyBlock();
            polish.SetFloat("_Metallic", .5f);
            polish.SetFloat("_Smoothness", .55f);
            statue.SetPropertyBlock(polish);
        }

        void Yard()
        {
            // The Minister's car. It runs on rapeseed oil, and so slowly that he is often overtaken by the seeds.
            var at = new Vector3(-82f, 0f, 77f);
            Block(at + Vector3.up * .8f, new(2.2f, 1.6f, 6.4f));
            m.Space(at);
            m.Box(new(0f, .72f, 0f), new(2f, .7f, 6.2f), Pine, .16f);
            m.Box(new(0f, 1.32f, -.5f), new(1.76f, .72f, 3.6f), Ink, .2f);
            foreach (int s in Sides)
            {
                m.Box(new(s * .89f, 1.34f, -.5f), new(.03f, .42f, 3f), 0x86a8b0, 0f);
                m.Box(new(s * 1.01f, .74f, 0f), new(.03f, .06f, 6f), Gold, 0f);
                m.Oval(new(s * .7f, .8f, 3.08f), new(.17f, .17f, .08f), Cream, 14);
                m.Tube(Iron, .02f, new Vector3(s * .86f, 1.05f, 2.8f), new Vector3(s * .86f, 1.6f, 2.8f));
                m.Box(new(s * .86f, 1.5f, 2.66f), new(.02f, .18f, .28f), Leaf, 0f);
                foreach (float z in new[] { -2f, 2f })
                {
                    m.Tube(Ink, .4f, new Vector3(s * .8f, .4f, z), new Vector3(s * 1.04f, .4f, z));
                    m.Oval(new(s * 1.05f, .4f, z), new(.04f, .22f, .22f), 0xd9dfe2, 14);
                }
            }
            m.Box(new(0f, .72f, 3.12f), new(.9f, .32f, .06f), 0xd9dfe2, .02f);
            m.Oval(new(0f, 1.16f, 2.9f), new(.09f, .16f, .09f), Gold, 10);
            m.Batch("The Minister's car");
            Letter("THYME 1", at + new Vector3(0f, .72f, 3.17f), 180f, .022f, Ink);

            // Deliveries. Kale on the outside of the stack.
            foreach (var (x, y, z) in new[] { (-90.6f, 0f, 103.6f), (-89f, 0f, 103.8f), (-89.8f, .8f, 103.7f), (-75f, 0f, 104.6f), (-75f, .8f, 104.7f), (-91.4f, 0f, 90f), (-91.4f, 0f, 91.6f) })
            {
                var p = new Vector3(x, y, z);
                Block(p + Vector3.up * .4f, new(1.4f, .8f, 1.2f));
                m.Box(p + Vector3.up * .4f, new(1.4f, .8f, 1.2f), 0xb98a52, .03f);
                foreach (float h in new[] { .12f, .4f, .68f })
                    m.Box(p + Vector3.up * h, new(1.44f, .1f, 1.24f), 0x9c7040, .01f);
                m.Oval(p + new Vector3(0f, .82f, 0f), new(.5f, .16f, .4f), Leaf, 10);
            }
            m.Batch("Deliveries");
            Sign("KALE.\nDEFINITELY KALE.", new(-89.8f, 1.2f, 103.08f), 0f, .0125f, Ink, Cream, Wood);
            m.StreetLight(new(-82f, 3.4f, 105.6f));
            m.StreetLight(new(-74.5f, 3.4f, 84f));
            m.StreetLight(new(-44f, 3.4f, 71f));
            Bench(StudioStation + new Vector3(-1.9f, 0f, 0f));
        }

        void Bench(Vector3 at)
        {
            Block(at + Vector3.up * .45f, new(1.8f, .9f, .7f));
            m.Space(at);
            for (int i = 0; i < 3; i++)
            {
                m.Box(new(0f, .46f, -.2f + i * .2f), new(1.8f, .07f, .17f), Wood, .015f);
                m.Box(new(0f, .66f + i * .16f, .32f), new(1.8f, .12f, .06f), Wood, .015f);
            }
            foreach (int s in Sides) m.Box(new(s * .75f, .23f, 0f), new(.1f, .46f, .6f), Iron, .01f);
            m.Oval(new(.5f, .55f, 0f), new(.07f, .08f, .07f), Cream, 10);
            m.Batch("Guard's bench");
            Sign("NIGHT GUARD\nON BREAK UNTIL CURFEW", new(at.x, 2f, StudioSouth), 0f, .02f, Ink, Cream, Wood);
        }

        void Garden()
        {
            // The Ministry's own lettuce. For looking at.
            for (int row = 0; row < 3; row++)
            {
                float x = -35.6f + row * 2.7f;
                Block(new(x, .25f, 86f), new(1.4f, .5f, 22f));
                m.Box(new(x, .16f, 86f), new(1.4f, .32f, 22f), 0x5b4030, .06f);
                for (int i = 0; i < 17; i++)
                {
                    var p = new Vector3(x, .4f, 75.8f + i * 1.27f);
                    m.Oval(p, new(.42f, .22f, .42f), i % 3 == 0 ? 0xa5cf62 : 0x86b94c, 10);
                    m.Oval(p + Vector3.up * .12f, new(.24f, .2f, .24f), 0xcbe58e, 8);
                }
            }
            m.Box(new(-33f, 1f, 99.2f), new(.1f, 2f, .1f), Iron, 0f);
            m.Batch("The Ministry's lettuce");
            Sign("LOOK, DON'T EAT", new(-33f, 1.75f, 99.25f), 180f, .026f, Cream, Pine, Gold);
        }
    }
}
