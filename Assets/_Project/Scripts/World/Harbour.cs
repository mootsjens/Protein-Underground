using ProteinUnderground.Heist;
using UnityEngine;

namespace ProteinUnderground.World
{
    /// <summary>
    /// The Harbour: the old rail tunnel from the yard (<see cref="Tunnel"/>), the quay at the other end of it, and the boats. Built in
    /// town coordinates, under the Greybox so its colliders are part of the navmesh.
    /// </summary>
    public sealed partial class Harbour : GeneratedModel
    {
        public Material lettering;

        const int Stone = 0xb5a58d, Paving = 0xa89c89, Kerb = 0xd9c8a4, Iron = 0x303942, Black = 0x22232b, Rust = 0xa4512f;
        const int Navy = 0x24425c, Cream = 0xffedc3, Red = 0xce4031, Gold = 0xffb337, Teal = 0x34746b, Wood = 0x965536, Glass = 0xffda79;
        static readonly int[] Sides = { -1, 1 };

        /// <summary>The land: from the cliff to the water.</summary>
        public const float West = 69f, East = 139f, South = 150f, Quay = 186f;
        /// <summary>Where Captain Brine keeps his stall, and which way he looks.</summary>
        public static readonly Vector3 CaptainPoint = new(92f, 0f, 181.6f);
        public const float CaptainYaw = 180f;
        public static readonly Vector3 TunnelMouth = new(104f, 0f, 153f), CustomsPoint = new(131.5f, 0f, 173.5f), CranePoint = new(110f, 0f, 176f);
        static readonly Vector3 k_Berth = new(119f, -.75f, 190.4f), k_Offshore = new(62f, 0f, 46f);
        const float k_SailSeconds = 16f;

        protected override string[] PlaceholderNames => System.Array.Empty<string>();
        public void Rebuild() => RebuildModel();

        Transform nightBoat, trawler, sea;
        float sailed;

        /// <summary>On the quay, where customs looks for crates after curfew.</summary>
        public static bool OnQuay(Vector3 p) => p.x > West && p.x < East && p.z > 170f && p.z < Quay + 1f;

        /// <summary>Where the crates from the night boat are put down: two rows, by the gangplank.</summary>
        public static Vector3 CrateSpot(int i) => new(113.6f + i % 4 * 2.2f, .06f, 182.6f - i / 4 * 1.7f);

        protected override void Sculpt()
        {
            m.WindowGlass(Glass, 0);
            Tunnel();
            Ground();
            Cliffs();
            ColdStore();
            Containers();
            Crane();
            CustomsHut();
            Stall();
            QuaySide();
            Sea();
            trawler = Trawler();
            trawler.localPosition = new(89f, -.75f, 189.9f);
            nightBoat = NightBoat();
            sailed = 0f;
            nightBoat.localPosition = k_Berth + k_Offshore;
            nightBoat.gameObject.SetActive(false);
        }

        void Update()
        {
            if (!Application.isPlaying || !nightBoat) return;
            var swell = Mathf.Sin(Time.time * .7f) * .07f;
            sea.localPosition = Vector3.up * swell * .5f;
            trawler.localPosition = new(89f, -.75f + swell, 189.9f);
            trawler.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * .9f) * 1.4f, 0f, Mathf.Sin(Time.time * .6f) * .8f);

            sailed = Mathf.MoveTowards(sailed, HeistDirector.NightBoatIn ? 1f : 0f, Time.deltaTime / k_SailSeconds);
            if (nightBoat.gameObject.activeSelf != sailed > 0f) nightBoat.gameObject.SetActive(sailed > 0f);
            if (sailed <= 0f) return;
            nightBoat.localPosition = k_Berth + k_Offshore * (1f - Mathf.SmoothStep(0f, 1f, sailed)) + Vector3.up * swell;
            nightBoat.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * .8f) * 1.1f, 0f, Mathf.Sin(Time.time * .5f) * .6f);
        }

        // ---------------------------------------------------------------- helpers

        void Block(Vector3 center, Vector3 size)
        {
            var box = model.gameObject.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
        }

        /// <summary>A flat quad that can be seen from the side <paramref name="outward"/> points to.</summary>
        void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, int colour)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0f) m.Panel(d, c, b, a, colour);
            else m.Panel(a, b, c, d, colour);
        }

        void Letter(string text, Transform on, Vector3 at, float yaw, float size, int colour)
        {
            var go = new GameObject(text) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(on, false);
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

        // ---------------------------------------------------------------- the land

        void Ground()
        {
            float width = East - West, depth = Quay - South;
            Vector3 middle = new((West + East) / 2f, 0f, (South + Quay) / 2f);
            Block(middle + Vector3.down * 1.5f, new(width, 3f, depth));
            // Nobody walks off the quay, or round the ends of it.
            Block(new(middle.x, 2.5f, Quay + .1f), new(width, 5f, .4f));
            Block(new(West + .2f, 2.5f, middle.z), new(.6f, 5f, depth));
            Block(new(East - .2f, 2.5f, middle.z), new(.6f, 5f, depth));

            m.Box(middle + Vector3.down * 1.56f, new(width, 3f, depth), 0x8d8272, 0f);
            for (int i = 0; i < 17; i++)
            for (int j = 0; j < 9; j++)
                m.Box(new(West + 3f + i * 4f, -.05f, South + 2f + j * 4f), new(3.95f, .12f, 3.95f),
                    (i * 5 + j * 3) % 7 == 0 ? 0x9a8e7c : (i + j) % 2 == 0 ? Paving : 0xafa390, .02f);
            for (int i = 0; i < 17; i++)
                m.Box(new(West + 3f + i * 4f, .02f, Quay - .35f), new(3.96f, .26f, .9f), Kerb, .05f);
            m.Batch("Quay paving");
        }

        void Cliffs()
        {
            // Rock on both sides of the tunnel mouth, and at the ends of the quay.
            void Rocks(Vector3 from, Vector3 to, int seed)
            {
                var along = to - from;
                int n = Mathf.CeilToInt(along.magnitude / 3.4f);
                for (int i = 0; i <= n; i++)
                {
                    var p = from + along * (i / (float)n);
                    float h = 6.2f + 1.5f * Mathf.Sin(i * 2.3f + seed);
                    m.Box(p + Vector3.up * (h * .5f - .4f), new(4.3f, h, 3.6f), i % 3 == 0 ? 0x8e8174 : i % 3 == 1 ? 0xa3937f : 0x978876, .7f, new(0f, i * 37f + seed * 11f, 4f * Mathf.Sin(i)));
                    m.Oval(p + Vector3.up * (h - .5f), new(2.7f, 1f, 2.3f), i % 2 == 0 ? 0x729946 : 0x88a950, 10);
                    if (i % 2 == 0)
                        m.Oval(p + new Vector3(Mathf.Sin(i) * .7f, .3f, 1.9f), new(1f, .7f, .8f), 0x7d7263, 8);
                }
                var size = new Vector3(Mathf.Max(3.4f, Mathf.Abs(along.x)), 7f, Mathf.Max(3f, Mathf.Abs(along.z)));
                Block((from + to) / 2f + Vector3.up * 3.5f, size);
            }
            Rocks(new(70f, 0f, 151f), new(96f, 0f, 151f), 1);
            Rocks(new(112f, 0f, 151f), new(138f, 0f, 151f), 4);
            Rocks(new(69.5f, 0f, 153f), new(69.5f, 0f, 172f), 7);
            Rocks(new(138.5f, 0f, 153f), new(138.5f, 0f, 168f), 9);
            m.Batch("Harbour cliffs");
        }

        void ColdStore()
        {
            // Front to the north, towards the water.
            const float width = 18f, depth = 11f, height = 6.4f;
            var at = new Vector3(83f, 0f, 160.5f);
            Block(at + Vector3.up * height / 2f, new(width, height, depth));
            m.Space(at);
            m.Box(new(0f, height / 2f, 0f), new(width, height, depth), 0xc9d4cf, .08f);
            m.Box(new(0f, .5f, 0f), new(width + .16f, 1f, depth + .16f), Navy, .05f);
            for (int i = -8; i <= 8; i++)
                m.Box(new(i * 1.08f, 3.6f, depth / 2f + .03f), new(.09f, 5.2f, .08f), 0xaebcb6, 0f);
            foreach (int s in Sides)
                m.Box(new(0f, height + .75f, s * depth * .26f), new(width + .9f, .2f, depth * .57f), 0x587b84, .05f, new(s * 15f, 0f, 0f));
            m.Box(new(0f, height + 1.46f, 0f), new(width + 1f, .26f, .5f), Navy);
            for (int i = -1; i <= 1; i++)
            {
                float x = i * 5.4f;
                m.Box(new(x, 1.9f, depth / 2f + .06f), new(3.9f, 3.6f, .14f), Iron);
                for (int j = 0; j < 8; j++)
                    m.Box(new(x, .35f + j * .43f, depth / 2f + .16f), new(3.6f, .37f, .1f), j % 2 == 0 ? Teal : 0x3d8378, .02f);
                m.Box(new(x, .72f, depth / 2f + .25f), new(.6f, .12f, .08f), Gold);
                m.Box(new(x, 4.6f, depth / 2f + .1f), new(2.6f, .8f, .1f), Glass, .02f);
            }
            m.Box(new(0f, 5.75f, depth / 2f + .14f), new(11.4f, .95f, .14f), Navy);
            var store = m.Batch("Cold store");
            Letter("COLD STORE No. 4  •  VEGETABLES ONLY", store, at + new Vector3(0f, 5.75f, depth / 2f + .23f), 180f, .047f, Cream);
        }

        void Containers()
        {
            void Container(float x, float y, float z, int colour, int trim)
            {
                m.Space(new(x, y, z));
                m.Box(new(0f, 1.3f, 0f), new(6.1f, 2.5f, 2.4f), colour, .04f);
                for (int i = -9; i <= 9; i++)
                foreach (int s in Sides)
                    m.Box(new(i * .31f, 1.3f, s * 1.21f), new(.13f, 2.2f, .06f), trim, 0f);
                foreach (int s in Sides)
                foreach (float h in new[] { .1f, 2.52f })
                    m.Box(new(0f, h, s * 1.18f), new(6.16f, .16f, .16f), trim, .02f);
                for (int i = 0; i < 4; i++)
                    m.Box(new(-3.08f, 1.3f, -.9f + i * .6f), new(.07f, 2.2f, .06f), Iron, 0f);
            }
            Container(122f, 0f, 156.5f, 0xc65b3a, 0xa44527);
            Container(129f, 0f, 156.5f, 0x3f7f9c, 0x2f6480);
            Container(125.4f, 2.62f, 156.5f, 0xe0a63c, 0xbd8627);
            Container(129.4f, 0f, 160f, 0x4f8c5c, 0x3b7047);
            Container(129.4f, 2.62f, 160f, 0xc65b3a, 0xa44527);
            Container(120.6f, 0f, 164.6f, 0x8a5a8c, 0x6e4570);
            Block(new(125.5f, 2.6f, 156.5f), new(13.2f, 5.2f, 2.5f));
            Block(new(129.4f, 2.6f, 160f), new(6.2f, 5.2f, 2.5f));
            Block(new(120.6f, 1.3f, 164.6f), new(6.2f, 2.6f, 2.5f));
            m.Batch("Containers");
        }

        void Crane()
        {
            m.Space(CranePoint);
            foreach (int s in Sides)
            foreach (int t in Sides)
            {
                m.Box(new(s * 2.3f, 3.6f, t * 2.1f), new(.42f, 7.2f, .42f), Gold, .05f);
                m.Box(new(s * 2.3f, .22f, t * 2.1f), new(.9f, .44f, .9f), Iron);
                Block(CranePoint + new Vector3(s * 2.3f, 2f, t * 2.1f), new(.9f, 4f, .9f));
            }
            foreach (int s in Sides)
            {
                m.Box(new(s * 2.3f, 4.5f, 0f), new(.22f, .22f, 5.4f), 0xd98e22, .02f, new(38f, 0f, 0f));
                m.Box(new(0f, 7f, s * 2.1f), new(5f, .4f, .4f), Gold);
            }
            m.Box(new(0f, 7.4f, 0f), new(5.4f, .4f, 5f), Iron);
            m.Box(new(0f, 8.7f, -.5f), new(2.7f, 2.3f, 3f), Red, .12f);
            m.Box(new(0f, 9f, 1.05f), new(2.2f, 1.1f, .12f), Glass, .03f);
            m.Box(new(0f, 9.95f, -.5f), new(3f, .22f, 3.4f), Iron);
            // The arm reaches out over the water.
            foreach (int s in Sides)
                m.Tube(Gold, .13f, new Vector3(s * .7f, 8.6f, 1f), new Vector3(s * .3f, 15.6f, 11.6f));
            for (int i = 1; i < 9; i++)
            {
                var p = Vector3.Lerp(new(0f, 8.6f, 1f), new(0f, 15.6f, 11.6f), i / 9f);
                m.Box(p, new(1.35f - i * .09f, .09f, .09f), 0xd98e22, 0f);
            }
            m.Tube(Black, .035f, new Vector3(0f, 15.5f, 11.5f), new Vector3(0f, 6.4f, 11.5f));
            m.Box(new(0f, 6.2f, 11.5f), new(.3f, .6f, .3f), Red);
            m.Batch("Harbour crane");
        }

        void CustomsHut()
        {
            var at = new Vector3(133.5f, 0f, 177.5f);
            Block(at + Vector3.up * 1.5f, new(4.2f, 3f, 4.2f));
            m.Space(at);
            m.Box(new(0f, 1.45f, 0f), new(4f, 2.9f, 4f), 0x9fc49a, .06f);
            m.Box(new(0f, .3f, 0f), new(4.15f, .6f, 4.15f), 0x2f5a42);
            m.Box(new(0f, 3.05f, 0f), new(4.7f, .26f, 4.7f), 0x2f5a42, .07f);
            foreach (int s in Sides)
                m.Box(new(-2.02f, 1.75f, s * .95f), new(.08f, 1.1f, 1.4f), Glass, .02f);
            m.Box(new(0f, 1.75f, -2.02f), new(2.4f, 1.1f, .08f), Glass, .02f);
            m.Box(new(-1.4f, 1.1f, -2.03f), new(.1f, 2.2f, .1f), Iron);
            m.Box(new(0f, 3.75f, 0f), new(.12f, 1.4f, .12f), Iron);
            m.Box(new(0f, 3.62f, -2.2f), new(3.6f, .8f, .12f), 0x2f5a42);
            // The barrier, always up. It has never stopped a boat.
            m.Box(new(-3f, .55f, 3f), new(.4f, 1.1f, .4f), Iron);
            for (int i = 0; i < 6; i++)
                m.Box(new(-3f, 1.2f + i * .55f, 3f + i * .16f), new(.13f, .54f, .13f), i % 2 == 0 ? Red : Cream, 0f, new(16f, 0f, 0f));
            Block(at + new Vector3(-3f, 1f, 3f), new(.5f, 2f, .5f));
            var hut = m.Batch("Customs hut");
            Letter("CUSTOMS\nANYTHING TO DECLARE? NO MEAT.", hut, at + new Vector3(0f, 3.62f, -2.28f), 0f, .021f, Cream);
        }

        void Stall()
        {
            // Captain Brine stands behind it and sells from the ice.
            var at = CaptainPoint + new Vector3(0f, 0f, -1f);
            Block(at + Vector3.up * .5f, new(3.4f, 1f, .95f));
            m.Space(at);
            m.Box(new(0f, .48f, 0f), new(3.3f, .9f, .85f), Navy, .04f);
            for (int i = -5; i <= 5; i++)
                m.Box(new(i * .3f, .48f, -.44f), new(.25f, .82f, .05f), i % 2 == 0 ? 0x2f5878 : 0x3a6a8c, .01f);
            m.Box(new(0f, .98f, 0f), new(3.4f, .12f, .98f), Wood);
            m.Box(new(0f, 1.05f, 0f), new(3.1f, .1f, .8f), 0xd9eef5, .04f);
            for (int i = 0; i < 9; i++)
                Fish(new(-1.35f + i * .34f, 1.14f, (i % 2 - .5f) * .16f), i * 9f - 30f, i % 3 == 0 ? 0xe08a5a : i % 3 == 1 ? 0x7f9fb4 : 0x9db7a6);
            foreach (int s in Sides)
            foreach (int t in Sides)
                m.Box(new(s * 1.75f, 1.35f, .55f + t * 1.1f), new(.09f, 2.7f, .09f), Cream, .01f);
            for (int i = 0; i < 8; i++)
                m.Box(new(-1.66f + i * .475f, 2.72f, .45f), new(.47f, .07f, 2.7f), i % 2 == 0 ? Red : Cream, 0f, new(9f, 0f, 0f));
            // Lobster pots. The lobsters left when they heard the price.
            for (int i = 0; i < 4; i++)
            {
                var p = new Vector3(2.7f + i % 2 * .85f, .28f + i / 2 * .5f, .5f + i % 2 * .1f);
                m.Box(p, new(.78f, .46f, .56f), 0xb98a4e, .1f);
                m.Box(p + Vector3.up * .02f, new(.66f, .34f, .6f), 0x6b4a2b, .02f);
            }
            Block(at + new Vector3(3.1f, .5f, .55f), new(1.8f, 1f, .75f));
            m.Box(new(0f, 2.42f, -1.02f), new(2.5f, .5f, .07f), Navy, .02f);
            var stall = m.Batch("Captain Brine's stall");
            Letter("THE CATCH OF THE NIGHT", stall, at + new Vector3(0f, 2.42f, -1.07f), 0f, .021f, Cream);
        }

        void Fish(Vector3 p, float yaw, int colour)
        {
            var way = Quaternion.Euler(0f, yaw, 0f);
            m.Oval(p, new(.075f, .055f, .2f), colour, 10, new(0f, yaw, 0f));
            m.Box(p + way * new Vector3(0f, 0f, -.23f), new(.13f, .02f, .09f), colour, .005f, new(0f, yaw + 45f, 0f));
            m.Oval(p + way * new Vector3(.045f, .035f, .13f), Vector3.one * .014f, Black, 6);
        }

        void QuaySide()
        {
            for (int i = 0; i < 18; i++)
            {
                float x = West + 1.6f + i * 4f;
                m.Oval(new(x, .42f, Quay - .4f), new(.26f, .32f, .26f), Iron, 12);
                m.Tube(Iron, .12f, new Vector3(x, .05f, Quay - .4f), new Vector3(x, .5f, Quay - .4f));
                if (i < 17)
                    m.Tube(Black, .03f, new(x, .46f, Quay - .4f), new(x + 1f, .27f, Quay - .4f), new(x + 2f, .21f, Quay - .4f), new(x + 3f, .27f, Quay - .4f), new(x + 4f, .46f, Quay - .4f));
                m.Tube(Black, .5f, new Vector3(x + 2f, -.35f, Quay + .02f), new Vector3(x + 2f, -.35f, Quay + .28f));
            }
            // Barrels, nets and a coil of rope, out of the way of the crates.
            foreach (var (x, z, c) in new[] { (76f, 183f, Teal), (77.1f, 183.4f, Rust), (76.4f, 182f, Navy), (127.6f, 168f, Rust), (128.7f, 168.4f, Teal), (98.4f, 157f, Navy) })
            {
                m.Tube(c, .42f, new Vector3(x, .02f, z), new Vector3(x, 1.12f, z));
                m.Oval(new(x, 1.12f, z), new(.42f, .05f, .42f), Iron, 12);
                m.Oval(new(x, .4f, z), new(.45f, .05f, .45f), Iron, 12);
                m.Oval(new(x, .8f, z), new(.45f, .05f, .45f), Iron, 12);
                Block(new(x, .6f, z), new(.8f, 1.2f, .8f));
            }
            m.Oval(new(80.4f, .1f, 183f), new(1.5f, .36f, 1f), 0x3f7d6c, 12);
            m.Oval(new(79.7f, .25f, 182.8f), new(.9f, .35f, .7f), 0x4c917d, 10);
            for (int i = 0; i < 3; i++)
                m.Oval(new(79.4f + i * .8f, .46f, 183f + (i % 2) * .3f), Vector3.one * .16f, 0xe07a34, 10);
            for (int i = 0; i < 4; i++)
                m.Oval(new(105.6f, .08f + i * .11f, 184.2f), new(.55f - i * .05f, .09f, .55f - i * .05f), i % 2 == 0 ? 0xd9b778 : 0xc7a263, 14);
            foreach (var (x, z) in new[] { (78f, 171f), (97f, 171f), (118f, 171f), (126.5f, 183.4f), (106.6f, 183.4f), (85.5f, 183.4f), (111f, 158f), (97.5f, 158f) })
            {
                m.Tube(Navy, .09f, new Vector3(x, 0f, z), new Vector3(x, 3.5f, z));
                m.Box(new(x, .25f, z), new(.42f, .5f, .42f), Navy);
                m.Box(new(x, 3.5f, z), new(.5f, .1f, .5f), Navy);
                m.Oval(new(x, 3.76f, z), Vector3.one * .27f, Glass, 14);
                m.Box(new(x, 4.05f, z), new(.62f, .1f, .62f), Navy);
                Block(new(x, 1.75f, z), new(.36f, 3.5f, .36f));
                m.StreetLight(new(x, 3.5f, z));
            }
            m.Batch("Quay side");
        }

        void Sea()
        {
            // Down to the water behind the cliffs, so the town doesn't end in the air.
            m.Box(new(-80f, -1.3f, 156f), new(298f, 1.6f, 16f), 0xcdb98c, .3f, new(5f, 0f, 0f));
            m.Box(new(180f, -1.3f, 156f), new(82f, 1.6f, 16f), 0xcdb98c, .3f, new(5f, 0f, 0f));
            // The lighthouse, on its own rock.
            m.Space(new(166f, 0f, 226f));
            for (int i = 0; i < 7; i++)
                m.Oval(new(4f * Mathf.Sin(i * 2.1f), -.8f, 4f * Mathf.Cos(i * 2.1f)), new(3.6f, 1.6f + .5f * Mathf.Sin(i), 3f), i % 2 == 0 ? 0x8e8174 : 0x7d7263, 9);
            for (int i = 0; i < 6; i++)
                m.Profile(i % 2 == 0 ? Cream : Red, 180f, (.2f + i * 2.4f, 2.4f - i * .2f, 2.4f - i * .2f, 0f), (2.6f + i * 2.4f, 2.2f - i * .2f, 2.2f - i * .2f, 0f));
            m.Tube(Iron, 1.75f, new Vector3(0f, 14.5f, 0f), new Vector3(0f, 14.9f, 0f));
            m.Tube(Glass, .95f, new Vector3(0f, 14.9f, 0f), new Vector3(0f, 16.6f, 0f));
            m.Oval(new(0f, 16.7f, 0f), new(1.35f, .9f, 1.35f), Red, 14);
            m.Batch("Beach and lighthouse");

            Face(new(-260f, -1.25f, 150f), new(420f, -1.25f, 150f), new(420f, -1.25f, 620f), new(-260f, -1.25f, 620f), Vector3.up, 0x2c6d86);
            sea = m.Batch("The sea");
            var water = sea.GetComponent<MeshRenderer>();
            var shine = new MaterialPropertyBlock();
            shine.SetFloat("_Smoothness", .82f);
            water.SetPropertyBlock(shine);
            water.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // ---------------------------------------------------------------- the boats, bow to the east, around their own middle

        /// <summary>A hull with a flat stern: two bands of paint, a deck and a rail.</summary>
        void Hull(float length, float beam, float side, int colour, int below, int deck)
        {
            const int n = 14;
            float Along(int i) => -length / 2f + length * i / n;
            float Half(int i, float share)
            {
                float u = Mathf.Max(0f, (i / (float)n - .5f) / .5f);
                return beam / 2f * share * (1f - u * u * (share < 1f ? 1f : .97f));
            }
            float Top(int i) => side + side * .55f * Mathf.Pow(i / (float)n, 3f);
            foreach (int s in Sides)
            {
                Vector3 P(int i, float share, float y) => new(Along(i), y, s * Half(i, share));
                var rail = new Vector3[n + 1];
                for (int i = 0; i <= n; i++)
                {
                    rail[i] = P(i, 1f, Top(i) + .08f);
                    if (i == 0) continue;
                    var outward = Vector3.forward * s;
                    Face(P(i - 1, .62f, -.9f), P(i, .62f, -.9f), P(i, .9f, .55f), P(i - 1, .9f, .55f), outward, below);
                    Face(P(i - 1, .9f, .55f), P(i, .9f, .55f), P(i, .92f, .75f), P(i - 1, .92f, .75f), outward, Cream);
                    Face(P(i - 1, .92f, .75f), P(i, .92f, .75f), P(i, 1f, Top(i)), P(i - 1, 1f, Top(i - 1)), outward, colour);
                    Face(new(Along(i - 1), Top(i - 1) - .25f, 0f), new(Along(i), Top(i) - .25f, 0f), P(i, .98f, Top(i) - .25f), P(i - 1, .98f, Top(i - 1) - .25f), Vector3.up, deck);
                    // The inside of the rail.
                    Face(P(i - 1, .97f, Top(i - 1) - .3f), P(i, .97f, Top(i) - .3f), P(i, .97f, Top(i)), P(i - 1, .97f, Top(i - 1)), -outward, colour);
                }
                m.Tube(Wood, .1f, rail);
                // The stern follows the bulge of the sides, or you see through its corners.
                (float share, float y)[] stern = { (.62f, -.9f), (.9f, .55f), (.92f, .75f), (1f, Top(0)) };
                for (int i = 1; i < stern.Length; i++)
                    Face(P(0, stern[i - 1].share, stern[i - 1].y), new(Along(0), stern[i - 1].y, 0f), new(Along(0), stern[i].y, 0f), P(0, stern[i].share, stern[i].y), Vector3.left, colour);
            }
        }

        Transform Trawler()
        {
            Hull(13f, 4.4f, 1.9f, 0x2f7f86, Rust, 0xb98a58);
            m.Box(new(-1.6f, 2.9f, 0f), new(3f, 2.5f, 2.5f), Cream, .08f);
            m.Box(new(-1.5f, 4.25f, 0f), new(3.5f, .2f, 3f), Red);
            foreach (int s in Sides)
                m.Box(new(-1.5f, 3.3f, s * 1.27f), new(1.9f, .75f, .06f), Glass, .02f);
            m.Box(new(-.08f, 3.3f, 0f), new(.06f, .8f, 1.9f), Glass, .02f);
            m.Tube(Wood, .12f, new Vector3(1.9f, 1.7f, 0f), new Vector3(1.9f, 7.4f, 0f));
            m.Tube(Wood, .08f, new Vector3(1.9f, 3f, 0f), new Vector3(4.9f, 5.9f, 0f));
            m.Tube(Black, .025f, new Vector3(1.9f, 7.3f, 0f), new Vector3(6.1f, 3f, 0f));
            m.Tube(Black, .025f, new Vector3(1.9f, 7.3f, 0f), new Vector3(-5.9f, 2.1f, 0f));
            m.Tube(Iron, .24f, new Vector3(-2.4f, 4.3f, .5f), new Vector3(-2.4f, 5.5f, .5f));
            m.Oval(new(3.4f, 2.1f, 0f), new(1.1f, .4f, .9f), 0x4c917d, 10);
            for (int i = 0; i < 4; i++)
                m.Oval(new(2.7f + i * .45f, 2.5f, (i % 2 - .5f) * .7f), Vector3.one * .17f, 0xe07a34, 10);
            var boat = m.Batch("The Codfather");
            Letter("THE CODFATHER", boat, new(-3.6f, 1.45f, -2.24f), 0f, .03f, Cream);
            return boat;
        }

        Transform NightBoat()
        {
            Hull(19f, 5.6f, 2.3f, Black, 0x5c2320, 0x8a6847);
            m.Box(new(-5.6f, 3.6f, 0f), new(4.2f, 3.1f, 3.6f), 0x39424c, .08f);
            m.Box(new(-5.4f, 5.75f, 0f), new(2.9f, 1.4f, 2.8f), 0x4a5560, .06f);
            m.Box(new(-5.4f, 6.55f, 0f), new(3.4f, .2f, 3.3f), Black);
            m.Box(new(-3.92f, 5.85f, 0f), new(.06f, .7f, 2.3f), Glass, .02f);
            foreach (int s in Sides)
            {
                m.Box(new(-5.4f, 5.85f, s * 1.42f), new(2.1f, .7f, .06f), Glass, .02f);
                for (int i = 0; i < 3; i++)
                    m.Oval(new(-6.8f + i * 1.2f, 3.9f, s * 1.81f), new(.24f, .24f, .05f), Glass, 12);
            }
            m.Tube(Black, .5f, new Vector3(-7.1f, 5.1f, 0f), new Vector3(-7.1f, 7.5f, 0f));
            m.Tube(Red, .52f, new Vector3(-7.1f, 6.5f, 0f), new Vector3(-7.1f, 6.95f, 0f));
            m.Tube(0x39424c, .13f, new Vector3(1f, 2.2f, 0f), new Vector3(1f, 8.2f, 0f));
            m.Tube(0x39424c, .09f, new Vector3(1f, 3.6f, 0f), new Vector3(-.6f, 6.9f, -4.6f));
            // More of what is standing on the quay.
            for (int i = 0; i < 7; i++)
            {
                var p = new Vector3(3.1f + i % 3 * 1.15f, 2.5f + i / 3 * .72f, (i * 5 % 3 - 1) * .6f);
                m.Box(p, new(1f, .68f, .8f), i % 2 == 0 ? 0xC79C63 : 0xBF9259, .02f, new(0f, i * 17 % 15 - 7f, 0f));
                m.Box(p + Vector3.back * .41f, new(.4f, .24f, .02f), Navy, 0f);
            }
            // The gangplank, over the rail and down to the quay.
            m.Box(new(1.5f, 1.85f, -3.85f), new(1.2f, .1f, 3.4f), Wood, .02f, new(-29.6f, 0f, 0f));
            var boat = m.Batch("Night boat");
            Letter("COD ALMIGHTY", boat, new(-4.4f, 1.65f, -2.88f), 0f, .036f, Cream);
            return boat;
        }
    }
}
