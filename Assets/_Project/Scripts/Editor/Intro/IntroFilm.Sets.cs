using System.Collections.Generic;
using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.Editor.Intro
{
    sealed partial class IntroFilm
    {
        Place m_Street, m_Rally, m_Stall, m_Hall, m_Desk, m_Count, m_Square, m_Throne, m_Lockup, m_Title;

        void BuildSets()
        {
            foreach (var disguise in m_Disguises) Loose(disguise);
            BuildStreet();
            BuildRally();
            BuildVoting();
            BuildCountingRoom();
            BuildSquare();
            BuildThroneRoom();
            BuildLockup();
            BuildTitle();
        }

        // ================================================================ Main Street

        // Where the film's four shops stand: in place of the long block on the west side, facing the street.
        const float Butcher = -11.5f, West = -4, East = 4, Dairy = 11.5f;
        /// <summary>When each thing is lost, as a fraction of the year.</summary>
        const float Bacon = .1f, Meat = .16f, Eggs = .27f, EastShut = .42f, WestShut = .56f, Box = .62f, Gate = .7f, Stay = .82f;

        sealed class Flip { public Transform Turn, Old, New, Last; public float At, Again = 9; }
        readonly List<Flip> m_Flips = new();
        /// <summary>Things on the street before and after a moment of the year.</summary>
        readonly List<(Transform thing, float from, float until)> m_Changes = new();
        readonly List<(Transform plank, float at, Quaternion turn)> m_Planks = new();
        readonly Transform[] m_LampJoints = new Transform[12];
        readonly List<Transform> m_Barbells = new();
        Transform m_SnitchBox, m_Checkpoint, m_CheckpointBar, m_DairyDoor, m_NewDairyDoor, m_DairyHole, m_DairyFrame, m_DayPane;
        readonly List<Light> m_StreetLights = new(), m_ShopLights = new();
        Label m_Day;
        Transform m_Oops;
        readonly List<GameObject> m_RealStreet = new(), m_RealSlogans = new();

        ModularBuilding House(Place place, float right, float front, float width, float height, ModularHouse.Paint paint, ModularHouse.Paint second,
            ModularBuilding.Skyline roof, ModularBuilding.Glazing glazing, int variation, bool shops)
        {
            var go = new GameObject("Film house") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(place.Root, false);
            const float depth = 10;
            go.transform.Put(right, 0, front - depth / 2);
            var house = go.AddComponent<ModularBuilding>();
            house.width = width;
            house.depth = depth;
            house.height = height;
            house.paint = paint;
            house.secondary = second;
            house.roof = roof;
            house.windows = glazing;
            house.variation = variation;
            house.frontage = shops ? ModularBuilding.Frontage.Shops : ModularBuilding.Frontage.Apartments;
            house.streets = shops ? ModularBuilding.Street.Front : ModularBuilding.Street.None;
            IntroStage.Build(house);
            return house;
        }

        Flip Sign(Transform parent, float x, float y, float z, float width, float height, float at, string before, int paper, int ink, string after, int paper2 = 0x14433F, int ink2 = 0xD6F0C0)
        {
            var turn = new GameObject("Sign " + before) { hideFlags = HideFlags.DontSave }.transform;
            turn.SetParent(parent, false);
            turn.Put(x, y, z);
            Transform Face(string text, int back, int front)
            {
                m.Box(Vector3.zero, new(width, height, .14f), 0xFFF1C7, .04f).Box(new(0, 0, .05f), new(width - .12f, height - .12f, .08f), back, .03f);
                var face = m.Batch(text, turn);
                m_Paint.Text(face, text, new(0, 0, .1f), height * .5f, front, width - .45f);
                return face;
            }
            var flip = new Flip { Turn = turn, Old = Face(before, paper, ink), New = Face(after, paper2, ink2), At = at };
            m_Flips.Add(flip);
            return flip;
        }

        void Awning(float x, float width, int colour)
        {
            int n = Mathf.RoundToInt(width / .5f);
            float step = width / n;
            for (int i = 0; i < n; i++)
            {
                int ink = i % 2 == 0 ? colour : 0xFFF1C7;
                float at = x + (i + .5f) * step - width / 2;
                m.Box(new(at, 2.72f, .5f), new(step + .004f, .06f, 1.1f), ink, .015f, new(20, 0, 0)).Box(new(at, 2.47f, 1.01f), new(step, .2f, .05f), ink, .015f)
                    .Oval(new(at, 2.38f, 1.01f), new(step * .5f, .1f, .025f), ink, 12);
            }
        }

        /// <summary>An open shopfront room, three metres deep, in front of a house. The window and the door are really open.</summary>
        void Room(float w, int wall, int trim, int inside, float winFrom, float winTo, float doorAt, float doorWidth)
        {
            const float d = 3, top = 3.45f, sill = .62f, head = 2.55f, door = 2.42f;
            float l = -w / 2, r = w / 2;
            m.Box(new(0, .02f, -d / 2), new(w, .04f, d), 0x9A8470, 0).Box(new(0, top / 2, -d + .06f), new(w, top, .1f), inside, 0).Box(new(0, top, -d / 2), new(w, .16f, d + .1f), 0xFFF1C7, .03f);
            foreach (int s in new[] { -1, 1 }) m.Box(new(s * (w / 2 - .07f), top / 2, -d / 2), new(.14f, top, d), wall, 0).Box(new(s * (w / 2 - .12f), top / 2, .02f), new(.26f, top, .2f), 0xFFF1C7, .03f);
            void Wall(float from, float to, float low, float high)
            {
                if (to - from > .02f && high - low > .02f) m.Box(new((from + to) / 2, (low + high) / 2, -.07f), new(to - from, high - low, .16f), wall, .005f);
            }
            float a = doorAt - doorWidth / 2, b = doorAt + doorWidth / 2;
            Wall(l, r, head, top);
            bool doorFirst = doorAt < winFrom;
            float from1 = l, to1 = doorFirst ? a : winFrom, from2 = doorFirst ? b : winTo, to2 = doorFirst ? winFrom : a, from3 = doorFirst ? winTo : b;
            Wall(from1, to1, 0, head);
            Wall(from2, to2, 0, head);
            Wall(from3, r, 0, head);
            Wall(winFrom, winTo, 0, sill);
            Wall(a, b, door, head);
            // Window frame, sill and skirting.
            float mid = (winFrom + winTo) / 2, span = winTo - winFrom;
            m.Box(new(mid, head, .04f), new(span + .2f, .12f, .16f), 0xFFF1C7, .02f).Box(new(mid, sill, .08f), new(span + .3f, .1f, .3f), 0xFFF1C7, .02f);
            foreach (float x in new[] { winFrom, winTo }) m.Box(new(x, (sill + head) / 2, .04f), new(.12f, head - sill, .16f), 0xFFF1C7, .02f);
            m.Box(new(mid, sill / 2 - .02f, .035f), new(span, sill - .16f, .06f), trim, .02f);
            m.Box(new(0, 3.62f, -.02f), new(w + .1f, .2f, .36f), 0xFFF1C7, .04f);
        }

        void Boards(Transform parent, float x, float width, float at, string line, string small)
        {
            for (int i = 0; i < 5; i++)
            {
                m.Box(Vector3.zero, new(width + .5f + .25f * Ease.Hash(i + (int)(at * 100)), .34f, .08f), i % 2 == 0 ? 0xA9763F : 0x8F6231, .02f);
                foreach (int s in new[] { -1, 1 }) m.Oval(new(s * width / 2, .07f, .05f), Vector3.one * .03f, 0x2B2937, 8).Oval(new(s * width / 2, -.07f, .05f), Vector3.one * .03f, 0x2B2937, 8);
                float tilt = (i % 2 == 0 ? 1 : -1) * (2 + 3 * Ease.Hash(i * 3));
                var plank = m.Batch("Plank", parent).Put(x, .45f + i * .47f, .2f + .03f * (i % 2), 1, new(0, 0, tilt));
                m_Planks.Add((plank, at + i * .006f, plank.localRotation));
            }
            m.Box(Vector3.zero, new(2.9f, 1.02f, .05f), 0xFFF6E0, .02f);
            var notice = m.Batch("Closed", parent).Put(x, 1.45f, .36f, 1, new(0, 0, 3));
            m_Paint.Text(notice, "CLOSED", new(0, .17f, .04f), .42f, 0xC8372F, 2.5f);
            m_Paint.Text(notice, small, new(0, -.29f, .04f), .17f, 0x1E1929, 2.6f);
            m_Planks.Add((notice, at + .032f, notice.localRotation));
        }

        void BuildStreet()
        {
            var place = m_Street = Set("Film street", new Vector3(-7, 0, 0), 90);
            var root = place.Root;
            House(place, Butcher, -3, 7, 8.6f, ModularHouse.Paint.Coral, ModularHouse.Paint.Coral, ModularBuilding.Skyline.Stepped, ModularBuilding.Glazing.Arched, 2, false);
            House(place, West, -3, 8, 7.4f, ModularHouse.Paint.Honey, ModularHouse.Paint.Honey, ModularBuilding.Skyline.Cornice, ModularBuilding.Glazing.Arched, 4, false);
            House(place, East, -3, 8, 7.2f, ModularHouse.Paint.Teal, ModularHouse.Paint.Teal, ModularBuilding.Skyline.Cornice, ModularBuilding.Glazing.Sash, 6, false);
            House(place, Dairy, -3, 7, 8.9f, ModularHouse.Paint.Lavender, ModularHouse.Paint.Lavender, ModularBuilding.Skyline.Stepped, ModularBuilding.Glazing.Shutters, 8, false);
            House(place, -19, -.4f, 8, 10, ModularHouse.Paint.Sage, ModularHouse.Paint.Honey, ModularBuilding.Skyline.Gables, ModularBuilding.Glazing.Sash, 10, true);
            House(place, 19, -.4f, 8, 9.4f, ModularHouse.Paint.Honey, ModularHouse.Paint.Sage, ModularBuilding.Skyline.Mansard, ModularBuilding.Glazing.Arched, 13, true);

            Transform Shop(string name, float at)
            {
                var shop = new GameObject(name) { hideFlags = HideFlags.DontSave }.transform;
                shop.SetParent(root, false);
                return shop.Put(at, 0, 0);
            }
            void Lamp(Transform parent, float x, float y, float z)
            {
                var light = new GameObject("Shop light") { hideFlags = HideFlags.DontSave }.AddComponent<Light>();
                light.transform.SetParent(parent, false);
                light.transform.Put(x, y, z);
                light.type = LightType.Point;
                light.range = 6;
                light.intensity = 9;
                light.color = new Color(1, .84f, .6f);
                m_ShopLights.Add(light);
            }

            // ---- Butcher, later the co-op
            var butcher = Shop("Butcher", Butcher);
            Room(7, 0xD98A6A, 0x8B2F2A, 0xFFE3C0, -3, 1.1f, 2.3f, 1.3f);
            m.Batch("Butcher shop", butcher);
            Awning(-.95f, 4.6f, 0xC8372F);
            m.Tube(0x7A6A5A, .03f, new(-2.9f, 2.42f, -.4f), new(1, 2.42f, -.4f));
            for (int i = 0; i < 6; i++)
            {
                float x = -2.6f + i * .66f;
                m.Tube(0x7A6A5A, .012f, new(x, 2.42f, -.4f), new(x, 2.24f, -.4f));
                if (i % 2 == 0)
                    m.Oval(new(x, 1.92f, -.4f), new(.23f, .36f, .2f), 0xC24A42, 20).Oval(new(x, 1.98f, -.32f), new(.15f, .24f, .15f), 0xE58A7D, 16).Tube(0xFFF1D6, .04f, new(x, 1.6f, -.4f), new(x, 1.4f, -.4f));
                else
                    for (int j = 0; j < 5; j++) m.Oval(new(x + (j % 2 == 0 ? .05f : -.05f), 2.12f - .19f * j, -.4f), new(.085f, .12f, .085f), 0xB5472F, 14, new(0, 0, j % 2 == 0 ? 18 : -18));
            }
            m.Box(new(-.95f, .75f, -.5f), new(3.8f, .22f, .8f), 0xFFF6E0, .03f);
            for (int i = 0; i < 5; i++) m.Oval(new(-2.4f + i * .72f, .98f, -.4f), new(.26f, .14f, .2f), i % 2 == 0 ? 0xD9594C : 0xE58A7D, 16);
            Door(2.3f, 1.3f, 0x8B2F2A);
            m_Changes.Add((m.Batch("Meat", butcher), -1, Bacon));
            Awning(-.95f, 4.6f, 0x24654D);
            for (int i = 0; i < 5; i++)
            {
                float x = -2.5f + i * .78f;
                m.Box(new(x, .84f, -.35f), new(.68f, .4f, .6f), 0xAE6B3A, .03f);
                for (int j = 0; j < 5; j++) m.Oval(new(x + (j - 2) * .12f, 1.15f + .05f * (j % 2), -.3f), new(.09f, .24f, .08f), j % 2 == 0 ? 0x3D8A45 : 0x6EAD49, 10, new(0, 0, (2 - j) * 16));
            }
            for (int i = 0; i < 4; i++) m.Box(new(-2.4f + i * 1f, 2.05f, -2.6f), new(.7f, .5f, .3f), i % 2 == 0 ? 0xA6D59C : 0xE9BD70, .03f);
            Door(2.3f, 1.3f, 0x24654D);
            m_Changes.Add((m.Batch("Kale", butcher), Bacon, 9));
            Sign(butcher, 0, 3.06f, .16f, 6.3f, .84f, Bacon, "BUTCHER", 0x9E2A24, 0xFFF1C7, "GREEN LEAF CO-OP");
            Lamp(butcher, -.8f, 2.7f, -1.2f);

            // ---- The two gyms, in the colours of the real ones
            void Gym(float at, int wall, int trim, string name, float shut, string next, string why, bool mirrored)
            {
                var gym = Shop(name, at);
                float k = mirrored ? -1 : 1, a = k > 0 ? -3.5f : -1.5f;
                Room(8, wall, trim, 0xFFD996, a, a + 5, k * 2.7f, 1.5f);
                m.Batch(name + " room", gym);
                m.Box(new(k * -1, .045f, -1.5f), new(5.4f, .02f, 2.8f), 0x262539, 0).Box(new(k * -1, 2.3f, -2.9f), new(4.6f, .1f, .04f), trim, 0).Box(new(k * -1, 1.2f, -2.9f), new(4.8f, 1.7f, .03f), 0xB9DCE0, .01f);
                m_Paint.Text(m.Batch("Gym floor", gym), "NO PAIN  NO PAIN", new(k * -1, 2.32f, -2.84f), .26f, 0xDA4D39, 4.4f);
                Door(k * 2.7f, 1.5f, trim, true);
                m_Changes.Add((m.Batch("Open door", gym), -1, shut));
                m.Box(new(k * -1, 1.55f, -.18f), new(5, 1.95f, .04f), 0x2A2630, 0).Box(new(k * 2.7f, 1.2f, -.18f), new(1.5f, 2.42f, .04f), 0x2A2630, 0);
                m_Changes.Add((m.Batch("Dark inside", gym), shut, 9));
                Boards(gym, k * -1, 4.9f, shut, "CLOSED", why);
                Sign(gym, 0, 3.06f, .16f, 6.9f, .84f, shut, name, trim, 0xFFF1C7, next);
                Lamp(gym, -1.5f, 2.9f, -1.3f);
                Lamp(gym, 1.5f, 2.9f, -1.3f);
            }
            Gym(West, 0xE8A33D, 0x136861, "WESTSIDE GYM", WestShut, "CHAIR MUSEUM", "FOR YOUR HEALTH", false);
            Gym(East, 0x4FA6A0, 0x48395C, "EASTSIDE CLUB", EastShut, "CLUB FOR NAPS", "BY POPULAR DEMAND*", true);
            for (int i = 0; i < 6; i++)
            {
                Barbell();
                m_Barbells.Add(Loose(m.Batch("Barbell", root)));
            }

            // ---- The dairy, with the last working door in town
            var dairy = Shop("Dairy", Dairy);
            Room(7, 0xC97BA0, 0x3E7CB1, 0xFFF3D6, -3, .6f, 1.9f, 1.5f);
            m.Batch("Dairy shop", dairy);
            for (int i = 0; i < 4; i++)
            {
                float x = -2.6f + i * .92f;
                if (i % 2 == 0) m.Oval(new(x, 1.14f, -.4f), new(.33f, .44f, .33f), i == 0 ? 0xFFF1DC : 0xEDB581, 24);
                else
                    m.Lathe(new(x, .7f, -.4f), 0xFDFBF2, default, (0, .24f), (.62f, .24f), (.84f, .11f), (1.02f, .11f)).Lathe(new(x, .7f, -.4f), 0x3E7CB1, default, (1, .13f), (1.1f, .13f), (1.1f, 0))
                        .Box(new(x, 1.02f, -.15f), new(.3f, .26f, .03f), 0x3E7CB1, .01f);
            }
            m_Changes.Add((m.Batch("Eggs and milk", dairy), -1, Eggs));
            for (int i = 0; i < 5; i++)
            {
                float x = -2.65f + i * .74f;
                m.Box(new(x, 1.1f, -.4f), new(.52f, .84f, .36f), i % 2 == 0 ? 0xE9DDBB : 0x8FB27A, .03f).Box(new(x, 1.08f, -.21f), new(.4f, .36f, .02f), i % 2 == 0 ? 0x8A6B3B : 0x24654D, .01f);
            }
            m_Changes.Add((m.Batch("Oats and beans", dairy), Eggs, 9));
            Sign(dairy, 0, 3.06f, .16f, 6.3f, .84f, Eggs, "EGGS & MILK", 0x3E7CB1, 0xFFF1C7, "OATS & BEANS");
            Lamp(dairy, -.8f, 2.7f, -1.2f);
            m.Box(new(1.9f - .79f, 1.22f, .03f), new(.14f, 2.44f, .18f), 0xFFF1C7, .02f).Box(new(1.9f + .79f, 1.22f, .03f), new(.14f, 2.44f, .18f), 0xFFF1C7, .02f).Box(new(1.9f, 2.44f, .03f), new(1.72f, .14f, .18f), 0xFFF1C7, .02f);
            m_DairyFrame = m.Batch("Dairy door frame", dairy);
            m.Space(new(-.62f, 1.18f, 0));
            DoorLeaf(0x3E7CB1, 1.46f, 2.36f);
            m_DairyDoor = m.Batch("Dairy door", dairy).Put(1.9f, 0, 0);
            m.Space(new(-.62f, 1.18f, 0));
            DoorLeaf(0x24654D, 1.46f, 2.36f);
            m_NewDairyDoor = m.Batch("New door", dairy).Put(1.9f, 0, 0);
            m.Box(new(0, 0, 0), new(.62f, .26f, .03f), 0xFFF6E0, .01f);
            m_Paint.Text(m.Batch("Pull", m_NewDairyDoor).Put(0, 1.02f, .1f), "PULL", new(0, 0, .03f), .15f, 0x1E1929, .5f);
            // The hole he leaves.
            var ragged = new Vector2[26];
            for (int i = 0; i < ragged.Length; i++)
            {
                float a = i * Mathf.PI * 2 / ragged.Length, r = 1 + .2f * (Ease.Hash(i + 40) - .5f);
                ragged[i] = new(Mathf.Sin(a) * 1.22f * r, 1.36f + Mathf.Cos(a) * 1.42f * r);
            }
            m.Slab(0x4A2A36, .02f, ragged);
            for (int i = 0; i < ragged.Length; i++) m.Box(new(ragged[i].x, Mathf.Max(.1f, ragged[i].y), .02f), new(.3f, .18f, .1f), i % 3 == 0 ? 0xA85F82 : 0x8A4B67, .02f, new(0, 0, 90 * Ease.Hash(i) - 45));
            m_DairyHole = m.Batch("Hole", dairy).Put(1.9f, 0, .1f);

            // ---- Billboard over the rooftops
            foreach (int s in new[] { -1, 1 }) m.Box(new(s * 2, 8.1f, -4.2f), new(.2f, 3.4f, .2f), 0x2B3A49, .02f);
            m.Batch("Billboard posts", root);
            var board = new GameObject("Billboard") { hideFlags = HideFlags.DontSave }.transform;
            board.SetParent(root, false);
            board.Put(0, 10.1f, -4);
            Transform Poster(string name, int back)
            {
                m.Box(Vector3.zero, new(7, 2.9f, .16f), 0x2B3A49, .04f).Box(new(0, 0, .06f), new(6.7f, 2.6f, .1f), back, .02f);
                return m.Batch(name, board);
            }
            var eat = Poster("Eat big", 0xFFBF36);
            m.Oval(new(-2.15f, -.05f, .15f), new(.85f, .68f, .08f), 0xA5312B, 28, new(0, 0, 14)).Oval(new(-2.15f, -.05f, .18f), new(.72f, .55f, .08f), 0xD9594C, 28, new(0, 0, 14))
                .Oval(new(-2.35f, .1f, .23f), new(.2f, .15f, .06f), 0xFFF1D6, 18).Oval(new(-1.9f, -.25f, .2f), new(.35f, .1f, .07f), 0xF0A79B, 16, new(0, 0, 20));
            m.Batch("Steak", eat);
            m_Paint.Text(eat, "EAT BIG", new(1, .52f, .14f), .8f, 0x9F2342, 4.1f);
            m_Paint.Text(eat, "LIFT BIG", new(1, -.55f, .14f), .68f, 0x1E1929, 4.1f);
            var defeat = Poster("Meat is defeat", 0x5FA04A);
            m.Oval(new(2.35f, .35f, .16f), new(.42f, .36f, .1f), 0x24654D, 18).Oval(new(2, .1f, .16f), new(.36f, .3f, .1f), 0x24654D, 18).Oval(new(2.75f, .08f, .16f), new(.36f, .3f, .1f), 0x24654D, 18).Tube(0xD6F0C0, .13f, new(2.37f, -.1f, .14f), new(2.37f, -.8f, .14f));
            m.Batch("Broccoli", defeat);
            m_Paint.Text(defeat, "MEAT IS", new(-.8f, .55f, .14f), .72f, 0xFFF6E0, 4.4f);
            m_Paint.Text(defeat, "DEFEAT!", new(-.8f, -.5f, .14f), .82f, 0xFFF6E0, 4.4f);
            var stay = Poster("Stay weak", 0x14433F);
            m_Paint.Text(stay, "STAY WEAK.", new(0, .55f, .14f), .78f, 0xFFBF36, 6.2f);
            m_Paint.Text(stay, "STAY COMPLIANT.", new(0, -.55f, .14f), .66f, 0xFFF6E0, 6.2f);
            m_Flips.Add(new Flip { Turn = board, Old = eat, New = defeat, Last = stay, At = Meat, Again = Stay });

            // ---- A lamp post in joints, so that it can bend
            var joint = root;
            const float link = .34f;
            for (int i = 0; i < m_LampJoints.Length; i++)
            {
                m.Lathe(Vector3.zero, 0x205951, default, (-.04f, i < 3 ? .1f : .075f), (link + .04f, i < 2 ? .1f : .075f));
                if (i == 0) m.Lathe(Vector3.zero, 0x205951, default, (0, .24f), (.2f, .22f), (.32f, .1f));
                if (i is 3 or 8) m.Lathe(Vector3.zero, 0xFFC354, default, (0, .1f), (.06f, .1f));
                joint = m.Batch("Lamp joint", joint);
                if (i > 0) joint.Put(0, link, 0);
                m_LampJoints[i] = joint;
            }
            m.Lathe(new(0, .3f, 0), 0x205951, default, (0, .1f), (.08f, .22f), (.1f, .22f)).Lathe(new(0, .74f, 0), 0x205951, default, (0, .3f), (.05f, .28f), (.26f, .05f), (.34f, 0)).Oval(new(0, 1.1f, 0), Vector3.one * .06f, 0xFFC354, 12);
            m.Batch("Lantern", joint);
            m.Lathe(new(0, .4f, 0), 0xFFE9A8, default, (0, .15f), (.34f, .22f), (.36f, 0));
            m.Batch("Lantern glass", joint, m_Paint.Glow);
            m_LampJoints[0].Put(5.4f, 0, 1.5f);
            void Glow(Transform parent, Vector3 at)
            {
                var light = new GameObject("Lamplight") { hideFlags = HideFlags.DontSave }.AddComponent<Light>();
                light.transform.SetParent(parent, false);
                light.transform.localPosition = at;
                light.type = LightType.Point;
                light.range = 11;
                light.intensity = 16;
                light.color = new Color(1, .78f, .48f);
                m_StreetLights.Add(light);
            }
            Glow(joint, new(0, .5f, .3f));
            var second = m_LampJoints[0].Copy(root);
            second.Put(-7.6f, 0, 1.5f);
            foreach (var light in second.GetComponentsInChildren<Light>(true)) m_StreetLights.Add(light);
            var third = m_LampJoints[0].Copy(root);
            third.Put(15.3f, 0, 1.5f);
            foreach (var light in third.GetComponentsInChildren<Light>(true)) m_StreetLights.Add(light);

            // ---- What the Ministry adds
            m.Box(new(0, .3f, 0), new(.12f, .6f, .12f), 0x2B2937, .01f).Box(new(0, 1.05f, 0), new(.82f, 1, .5f), 0xC8372F, .06f).Box(new(0, 1.3f, .26f), new(.5f, .07f, .02f), 0x1E1929, 0);
            m_SnitchBox = m.Batch("Snitch box", root);
            m_Paint.Text(m_SnitchBox, "SNITCH", new(0, 1.08f, .27f), .17f, 0xFFF6E0, .7f);
            m_Paint.Text(m_SnitchBox, "HERE", new(0, .8f, .27f), .17f, 0xFFF6E0, .7f);
            m.Box(new(0, 1.15f, 0), new(1.3f, 2.3f, 1.3f), 0x14433F, .05f).Box(new(0, 1.62f, .64f), new(.95f, .8f, .06f), 0xFFE9A8, .02f).Box(new(0, 2.38f, 0), new(1.6f, .16f, 1.6f), 0xFFC354, .04f);
            m_Checkpoint = m.Batch("Checkpoint", root);
            m_Paint.Text(m_Checkpoint, "PROTEIN\nCHECK", new(0, .75f, .69f), .2f, 0xFFC354, 1.1f);
            for (int i = 0; i < 8; i++) m.Box(new(.25f + i * .5f, 0, 0), new(.5f, .16f, .1f), i % 2 == 0 ? 0xC8372F : 0xFFF6E0, 0);
            m_CheckpointBar = m.Batch("Barrier", m_Checkpoint).Put(.66f, 1.05f, .5f);

            // ---- Day counter and one speechless word
            m.Box(Vector3.zero, new(.86f, .27f, .004f), 0x14433F, .001f);
            m_DayPane = Loose(m.Batch("Day pane", m_Hud, m_Flat));
            m_DayPane.Put(-1.28f, .79f, 0);
            m_Day = m_Paint.Text(m_DayPane, "DAY 365", new(0, 0, .02f), .115f, 0xFFC93C);
            m.Box(new(0, 0, -.06f), new(1.75f, .66f, .06f), 0x4B2A6B, .025f);
            m_Oops = m.Batch("Oops", root);
            m_Paint.Text(m_Oops, "OOPS.", Vector3.zero, .36f, 0xFFC93C);

            foreach (var name in new[] { "Greybox/Blocks/Building_05", "Greybox/PlayerGarage", "Greybox/LockUp7", "Regime/StreetLamps/StreetLamp_2", "Regime/StreetLamps/StreetLamp_5" })
                if (m_Stage.Find(name) is { } real) m_RealStreet.Add(real);
            foreach (Transform sign in m_Stage.Find("Greybox/Signs").transform)
                if (sign.name.StartsWith("Billboard_")) m_RealSlogans.Add(sign.gameObject);
        }

        void Door(float x, float width, int colour, bool ajar = false)
        {
            float w = width - .1f;
            foreach (int s in new[] { -1, 1 }) m.Box(new(x + s * width / 2, 1.2f, .04f), new(.13f, 2.42f, .17f), 0xFFF1C7, .02f);
            m.Box(new(x, 2.43f, .04f), new(width + .13f, .13f, .17f), 0xFFF1C7, .02f);
            if (ajar) return;
            m.Box(new(x, 1.18f, -.06f), new(w, 2.34f, .08f), colour, .02f).Box(new(x, 1.7f, 0), new(w * .68f, .8f, .04f), 0x79B1BE, .02f).Oval(new(x + w * .38f, 1.1f, .03f), Vector3.one * .05f, 0xFFC354, 12);
        }

        // ================================================================ The campaign

        Transform m_StallCelery;

        void BuildRally()
        {
            // Ron takes the middle of Main Street, with the whole town behind him.
            var place = m_Rally = Set("Rally", new Vector3(0, .02f, -9), 180);
            m.Box(new(0, .5f, -.4f), new(8.4f, 1, 3.6f), 0x7C3A32, .04f).Box(new(0, 1.05f, -.4f), new(8.8f, .14f, 3.9f), 0xA9552F, .04f);
            for (int i = 0; i < 9; i++) m.Box(new(-4 + i, .5f, 1.42f), new(.12f, .9f, .05f), 0x5A2A26, .01f);
            foreach (int s in new[] { -1, 1 })
            {
                m.Tube(0x55287D, .1f, new(s * 5, 0, -.8f), new(s * 5, 6.6f, -.8f)).Oval(new(s * 5, 6.75f, -.8f), Vector3.one * .2f, 0xFFC354, 16);
                for (int i = 0; i < 5; i++) m.Slab(i % 2 == 0 ? 0xFFC354 : 0x783BA2, .03f, new(s * 5.2f, 5.6f - i * .8f), new(s * 5.2f, 5.1f - i * .8f), new(s * 5.95f, 5.35f - i * .8f));
            }
            m.Box(new(0, 5.98f, -.8f), new(9.8f, 1.24f, .1f), 0xFFC354, .04f).Box(new(0, 5.98f, -.74f), new(9.6f, 1.05f, .06f), 0x55287D, .03f);
            m_Paint.Text(m.Batch("Stage", place.Root), "BIG RON: HE'LL CARRY US", new(0, 5.98f, -.69f), .56f, 0xFFC93C, 9);

            // Thyme gets a folding table on a side street.
            place = m_Stall = Set("Stall", new Vector3(-26.6f, .02f, 28.2f), 180);
            m.Box(new(0, .84f, .7f), new(2.7f, .07f, .85f), 0xA9763F, .02f);
            foreach (int s in new[] { -1, 1 })
                m.Tube(0x8A5C2E, .035f, new(s * 1.2f, .82f, .4f), new(s * 1.05f, 0, 1)).Tube(0x8A5C2E, .035f, new(s * 1.2f, .82f, 1), new(s * 1.05f, 0, .4f)).Tube(0x5A4A33, .05f, new(s * 2.75f, 0, -.5f), new(s * 2.75f, 3.45f, -.5f));
            m.Box(new(0, .52f, 1.14f), new(2.3f, .5f, .03f), 0xFFF6E0, .01f).Box(new(0, 3.12f, -.5f), new(5.6f, .74f, .08f), 0xFFC354, .03f).Box(new(0, 3.12f, -.46f), new(5.45f, .6f, .06f), 0x14433F, .02f)
                .Lathe(new(.72f, .87f, .72f), 0x3E7CB1, default, (0, .15f), (.2f, .19f), (.21f, .16f));
            for (int i = 0; i < 4; i++)
            {
                m.Space(new(.72f, .95f, .72f));
                CelerySticks((i - 1.5f) * .07f, (i - 1.5f) * .09f);
            }
            m.Space(Vector3.zero);
            var stall = m.Batch("Folding table", place.Root);
            m_Paint.Text(stall, "THYME FOR CHANGE", new(0, 3.12f, -.42f), .33f, 0xFFC93C, 5);
            m_Paint.Text(stall, "FREE CELERY", new(0, .52f, 1.17f), .24f, 0x24654D, 2.1f);
            CelerySticks(0, .02f);
            m_StallCelery = m.Batch("The celery", place.Root).Put(.98f, .97f, .85f, 1, new(0, 0, -14));
        }

        // ================================================================ Election day

        readonly Transform[] m_Booths = new Transform[3];
        Transform m_Pencil, m_PencilTip, m_Thumb, m_Print, m_Snap;

        void BuildVoting()
        {
            var place = m_Hall = Set("Village hall", new Vector3(300, 0, 0), 180);
            m.Box(new(0, -.05f, 0), new(24, .1f, 14), 0xB98A5A, 0).Box(new(0, 4, -3.2f), new(24, 8, .2f), 0xF1DDB0, 0).Box(new(0, .55f, -3.05f), new(24, 1.1f, .12f), 0xC79A66, .02f).Box(new(0, 1.13f, -3.02f), new(24, .1f, .18f), 0xFFF1C7, .02f);
            for (int i = 0; i < 24; i++) m.Box(new(-11.5f + i, .003f, 0), new(.02f, .004f, 14), 0x9C7248, 0);
            for (int i = 0; i < 13; i++) m.Box(new(-9 + i * 1.5f, 4.6f, -3.08f), new(.7f, 6.8f, .02f), 0xEBD39C, 0);
            for (int i = 0; i < 26; i++)
            {
                float x = -8.1f + i * .65f, y = 4.62f - .5f * Mathf.Sin(Mathf.Repeat(i / 6.5f, 1) * Mathf.PI);
                m.Space(new(x, y, -2.5f)).Slab(new[] { 0xC8372F, 0xFFC354, 0x3E7CB1, 0x3D9152 }[i % 4], .02f, new(-.24f, 0), new(.24f, 0), new(0, -.45f));
            }
            m.Space(Vector3.zero).Box(new(0, 3.72f, -2.1f), new(5.3f, .86f, .1f), 0x9F2342, .04f);
            m_Paint.Text(m.Batch("Hall", place.Root), "ELECTION DAY", new(0, 3.72f, -2.03f), .46f, 0xFFF6E0, 4.9f);
            for (int i = 0; i < 3; i++)
            {
                foreach (int s in new[] { -1, 1 }) m.Box(new(s * .72f, 1.28f, .1f), new(.09f, 2.56f, .7f), 0x3E7CB1, .02f);
                m.Box(new(0, 2.56f, .1f), new(1.6f, .12f, .8f), 0x3E7CB1, .03f).Box(new(0, 2.8f, .46f), new(1.3f, .36f, .05f), 0xFFF6E0, .02f);
                for (int j = 0; j < 7; j++) m.Lathe(new(-.6f + j * .2f, .72f, .5f), j % 2 == 0 ? 0xD8432F : 0xB93526, default, (0, .1f), (.68f, .085f), (.7f, 0));
                m.Tube(0xFFC354, .025f, new(-.72f, 1.42f, .5f), new(.72f, 1.42f, .5f));
                m_Booths[i] = m.Batch("Booth", place.Root).Put((i - 1) * 3.6f, 0, 0);
                m_Paint.Text(m_Booths[i], "VOTE HERE", new(0, 2.8f, .5f), .17f, 0x1E1929, 1.15f);
            }

            // A ballot, much closer than anyone needs it.
            place = m_Desk = Set("Ballot paper", new Vector3(340, 0, 0), 180);
            m.Box(new(0, 0, -.2f), new(14, 8, .2f), 0x8A5C2E, 0);
            for (int i = 0; i < 8; i++) m.Box(new(0, -3.4f + i, -.098f), new(14, .05f, .01f), 0x74491F, 0);
            m.Space(new(-.5f, .1f, 0), new(0, 0, 3)).Box(Vector3.zero, new(4.7f, 4.9f, .03f), 0xFFFDF0, .005f).Box(new(0, 1.35f, .02f), new(4, .035f, .01f), 0x1E1929, 0);
            foreach (float y in new[] { .55f, -.75f })
            {
                const float b = .42f;
                foreach (int s in new[] { -1, 1 }) m.Box(new(1.35f + s * b, y, .025f), new(.07f, 2 * b + .07f, .02f), 0x1E1929, 0).Box(new(1.35f, y + s * b, .025f), new(2 * b + .07f, .07f, .02f), 0x1E1929, 0);
            }
            var paper = m.Batch("Paper", place.Root);
            var ink = new GameObject("Print") { hideFlags = HideFlags.DontSave }.transform;
            ink.SetParent(paper, false);
            ink.Put(-.5f, .1f, .04f, 1, new(0, 0, 3));
            m_Paint.Text(ink, "BALLOT PAPER", new(0, 1.8f, 0), .4f, 0x1E1929, 3.9f);
            m_Paint.Text(ink, "BIG RON", new(-2, .55f, 0), .4f, 0x783BA2, 2.7f, TextAnchor.MiddleLeft);
            m_Paint.Text(ink, "BASIL THYME", new(-2, -.75f, 0), .4f, 0x24654D, 2.7f, TextAnchor.MiddleLeft);
            m.Oval(Vector3.zero, new(.5f, .64f, .02f), 0x4B2A7A, 30);
            for (int i = 1; i < 6; i++)
            {
                var ring = new Vector3[33];
                for (int j = 0; j < ring.Length; j++) ring[j] = new(Mathf.Sin(j * Mathf.PI / 16) * .088f * i, -.06f + Mathf.Cos(j * Mathf.PI / 16) * .11f * i, .022f);
                m.Tube(0x9F7CD0, .014f, ring);
            }
            m_Print = m.Batch("Thumbprint", place.Root);
            m.Tube(0xFFC93C, .085f, new(0, .3f, 0), new(0, 1.05f, 0)).Lathe(Vector3.zero, 0xF3D9A8, default, (0, 0), (.3f, .085f)).Lathe(Vector3.zero, 0x1E1929, default, (-.01f, 0), (.1f, .03f));
            m_PencilTip = m.Batch("Pencil", place.Root);
            m.Tube(0xFFC93C, .085f, new(0, 1.12f, 0), new(0, 2, 0)).Lathe(Vector3.zero, 0xACBBC8, default, (2, .09f), (2.16f, .09f)).Lathe(Vector3.zero, 0xE58A9D, default, (2.16f, .085f), (2.36f, .08f), (2.4f, 0));
            foreach (int s in new[] { -1, 0, 1 }) m.Box(new(s * .05f, 1.06f, 0), new(.04f, .2f, .05f), 0xF3D9A8, 0, new(0, 0, s * 20));
            m_Pencil = m.Batch("Rest of the pencil", place.Root);
            const int skin = 0xC2754A, pale = 0xE3A57C;
            m.Lathe(Vector3.zero, skin, default, (-6, 1.35f), (-3, 1.05f), (-1.9f, .8f), (-1.35f, .84f), (-.6f, .86f), (-.1f, .76f), (.25f, .55f), (.45f, .3f), (.52f, 0))
                .Oval(new(0, -.2f, .66f), new(.52f, .58f, .17f), pale, 28).Oval(new(0, .22f, .62f), new(.46f, .24f, .15f), 0xFFE9D6, 20);
            for (int i = 0; i < 3; i++) m.Tube(0xA35D38, .025f, new(-.5f + .06f * i, -1.62f - i * .13f, .7f), new(0, -1.68f - i * .13f, .87f), new(.5f - .06f * i, -1.62f - i * .13f, .7f));
            m_Thumb = m.Batch("Thumb", place.Root);
            var snap = new GameObject("Snap") { hideFlags = HideFlags.DontSave }.transform;
            snap.SetParent(place.Root, false);
            m_Snap = snap;
            m_Paint.Text(snap, "SNAP!", new(.05f, -.05f, -.02f), .5f, 0x1E1929);
            m_Paint.Text(snap, "SNAP!", Vector3.zero, .5f, 0xFFC93C);
        }

        // ================================================================ The counting room

        Transform m_CountTable, m_Compost, m_Pane, m_CountDecor;
        readonly List<(Transform sheet, Transform mark)> m_Sheets = new();
        Label m_PaneTitle, m_PaneNumber, m_Fine;
        Light m_RoomLight, m_FaceLight;

        void BuildCountingRoom()
        {
            var place = m_Count = Set("Counting room", new Vector3(380, 0, 0), 180);
            const int wall = 0x3E5273, stripe = 0x364866;
            m.Box(new(0, -.05f, 0), new(20, .1f, 14), 0x54465C, 0).Box(new(0, 3.4f, -2.6f), new(20, 6.8f, .2f), wall, 0).Box(new(0, .5f, -2.46f), new(20, 1, .1f), 0x4A3A4E, .02f).Box(new(0, 1.03f, -2.42f), new(20, .09f, .16f), 0x8A6B4B, .02f);
            for (int i = 0; i < 14; i++) m.Box(new(-9.1f + i * 1.4f, 3.9f, -2.49f), new(.7f, 5.7f, .02f), stripe, 0);
            for (int i = 0; i < 20; i++) m.Box(new(-9.5f + i, .003f, 0), new(.02f, .004f, 14), 0x40344A, 0);
            m.Batch("Room", place.Root);
            m.Box(new(3.4f, 2.75f, -2.45f), new(1.9f, 1.7f, .12f), 0x8A6B4B, .03f).Box(new(3.4f, 2.75f, -2.4f), new(1.7f, 1.5f, .08f), 0x101A33, 0);
            m.Batch("Window", place.Root);
            m.Oval(new(3.72f, 3, -2.36f), new(.26f, .26f, .02f), 0xF5EFC9, 26);
            m.Batch("Moon", place.Root, m_Paint.Glow);
            m.Oval(new(3.6f, 3.07f, -2.34f), new(.23f, .23f, .02f), 0x101A33, 26).Box(new(3.4f, 2.75f, -2.33f), new(.06f, 1.5f, .04f), 0x8A6B4B, 0).Box(new(3.4f, 2.75f, -2.33f), new(1.7f, .06f, .04f), 0x8A6B4B, 0);
            m.Batch("Window bars", place.Root);
            m.Box(new(-2.3f, 3.3f, -2.42f), new(3.1f, .56f, .06f), 0x14433F, .02f);
            m_CountDecor = m.Batch("Room sign", place.Root);
            m_Paint.Text(m_CountDecor, "COUNTING ROOM", new(-2.3f, 3.3f, -2.38f), .24f, 0xFFF6E0, 2.8f);

            // Compost
            m.Box(new(0, .55f, 0), new(1.9f, 1.1f, 1.2f), 0x2F7A4A, .06f).Box(new(0, 1.1f, 0), new(2.02f, .14f, 1.32f), 0x14433F, .04f);
            for (int i = 0; i < 9; i++) m.Oval(new(-.76f + i * .19f, 1.25f, .12f * (i % 3 - 1)), new(.08f, .24f, .05f), i % 2 == 0 ? 0x6EAD49 : 0x7C8A3A, 10, new(0, 0, (4 - i) * 13));
            m_Compost = m.Batch("Compost", place.Root);
            m_Paint.Text(m_Compost, "COMPOST", new(0, .56f, .62f), .27f, 0xFFF6E0, 1.65f);

            // The stamping table, sheets sliding past
            m.Box(new(0, .84f, .3f), new(12, .1f, 1.5f), 0xA9763F, .02f).Box(new(0, .4f, .3f), new(11.6f, .8f, 1.2f), 0x7A512A, .03f);
            m_CountTable = m.Batch("Stamping table", place.Root);
            for (int i = 0; i < 12; i++)
            {
                m.Box(Vector3.zero, new(.7f, .9f, .012f), 0xFFFDF0, 0);
                foreach (float y in new[] { .16f, -.24f })
                    foreach (int s in new[] { -1, 1 }) m.Box(new(.2f + s * .075f, y, .01f), new(.012f, .16f, .006f), 0x1E1929, 0).Box(new(.2f, y + s * .075f, .01f), new(.16f, .012f, .006f), 0x1E1929, 0);
                var sheet = m.Batch("Ballot sheet", place.Root);
                m_Paint.Text(sheet, "BIG RON", new(-.29f, .16f, .012f), .075f, 0x783BA2, .36f, TextAnchor.MiddleLeft);
                m_Paint.Text(sheet, "THYME", new(-.29f, -.24f, .012f), .075f, 0x24654D, .36f, TextAnchor.MiddleLeft);
                foreach (int s in new[] { -1, 1 }) m.Box(new(0, s * .105f, 0), new(.62f, .025f, .006f), 0xC8372F, 0).Box(new(s * .3f, 0, 0), new(.025f, .22f, .006f), 0xC8372F, 0);
                var mark = m.Batch("Stamp mark", sheet).Put(0, -.05f, .02f, 1, new(0, 0, 12));
                m_Paint.Text(mark, "THYME!", new(0, 0, .004f), .115f, 0xC8372F, .54f);
                m_Sheets.Add((sheet, mark));
            }

            m.Box(Vector3.zero, new(1.04f, .36f, .004f), 0x14433F, .001f);
            m_Pane = Loose(m.Batch("Counter", m_Hud, m_Flat));
            m_Pane.Put(1.18f, .76f, 0);
            m_PaneTitle = m_Paint.Text(m_Pane, "VOTES FOR THYME", new(0, .1f, .02f), .055f, 0xD6F0C0, .95f);
            m_PaneNumber = m_Paint.Text(m_Pane, "9,412", new(0, -.055f, .02f), .125f, 0xFFC93C);
            var fine = new GameObject("Fine") { hideFlags = HideFlags.DontSave }.transform;
            fine.SetParent(place.Root, false);
            m_Fine = m_Paint.Text(fine, "Seems fine.", Vector3.zero, .15f, 0xFFF6E0);

            Light Point(string name, Vector3 at, float range, float intensity, Color colour)
            {
                var light = new GameObject(name) { hideFlags = HideFlags.DontSave }.AddComponent<Light>();
                light.transform.SetParent(place.Root, false);
                light.transform.Put(at.x, at.y, at.z);
                light.type = LightType.Point;
                light.range = range;
                light.intensity = intensity;
                light.color = colour;
                return light;
            }
            m_RoomLight = Point("Night light", new(0, 3.6f, 3), 12, 9, new Color(.55f, .68f, 1));
            m_FaceLight = Point("Guilty light", new(0, 1.2f, 3), 7, 6, new Color(1, .86f, .6f));
        }

        // ================================================================ The square

        Transform m_Result, m_Turnout, m_BarRon, m_BarThyme;
        Label m_ScoreRon, m_ScoreThyme;
        readonly List<Renderer> m_TvLettering = new();

        void BuildSquare()
        {
            var tv = m_Stage.Find("Regime/MinistryTV");
            foreach (var text in tv.GetComponentsInChildren<TextMesh>(true)) m_TvLettering.Add(text.GetComponent<Renderer>());
            m_Square = Set("Square", new Vector3(0, .02f, 24.7f), 180);
            m.Box(new(0, 6.1f, .02f), new(4.86f, 2.55f, .04f), 0x14433F, .01f);
            m_Result = m.Batch("Result", m_Square.Root, m_Paint.Glow);
            m_Paint.Text(m_Result, "ELECTION RESULT", new(0, 7.05f, .06f), .25f, 0xFFF6E0, 4.3f);
            m_Paint.Text(m_Result, "BIG RON", new(-2.2f, 6.55f, .06f), .22f, 0xD9B8F5, 1.35f, TextAnchor.MiddleLeft);
            m_Paint.Text(m_Result, "THYME", new(-2.2f, 6.1f, .06f), .22f, 0xA6D59C, 1.35f, TextAnchor.MiddleLeft);
            m.Box(new(.5f, 0, 0), new(1, .27f, .02f), 0x9A5FD0, 0);
            m_BarRon = m.Batch("Ron's bar", m_Result, m_Paint.Glow).Put(-.75f, 6.55f, .06f);
            m.Box(new(.5f, 0, 0), new(1, .27f, .02f), 0x6EAD49, 0);
            m_BarThyme = m.Batch("Thyme's bar", m_Result, m_Paint.Glow).Put(-.75f, 6.1f, .06f);
            m_ScoreRon = m_Paint.Text(m_Result, "6", new(-.55f, 6.55f, .06f), .25f, 0xFFF6E0, 0, TextAnchor.MiddleLeft);
            m_ScoreThyme = m_Paint.Text(m_Result, "9,412", new(1.18f, 6.1f, .06f), .25f, 0xFFC93C, 1.1f, TextAnchor.MiddleLeft);
            m.Box(Vector3.zero, new(3, .52f, .03f), 0x9F2342, .01f);
            m_Turnout = m.Batch("Turnout", m_Result, m_Paint.Glow);
            m_Paint.Text(m_Turnout, "TURNOUT: 314%", new(0, 0, .03f), .29f, 0xFFF6E0, 2.75f);
        }

        // ================================================================ The chair

        void BuildThroneRoom()
        {
            var place = m_Throne = Set("The chair", new Vector3(420, 0, 0), 180);
            m.Box(new(0, -.05f, 0), new(20, .1f, 14), 0x3C6E5C, 0).Box(new(0, 3.5f, -2.4f), new(20, 7, .2f), 0x7FB59A, 0).Box(new(0, .5f, -2.25f), new(20, 1, .1f), 0x4F8A72, .02f).Box(new(0, 1.03f, -2.2f), new(20, .1f, .18f), 0xFFC354, .02f)
                .Box(new(0, .012f, 1), new(4.6f, .024f, 6), 0x9F2342, 0).Box(new(0, .015f, 1), new(4.2f, .026f, 6), 0xB83A58, 0);
            for (int i = 0; i < 13; i++) m.Box(new(-8.4f + i * 1.4f, 4, -2.29f), new(.6f, 5.8f, .02f), 0x74AA90, 0);
            foreach (int s in new[] { -1, 1 })
            {
                float x = s * 2.95f;
                m.Box(new(x, 3.25f, -2.22f), new(1.5f, 1.7f, .12f), 0xFFC354, .05f).Box(new(x, 3.25f, -2.17f), new(1.22f, 1.42f, .1f), 0x14433F, .02f)
                    .Oval(new(x, 3.55f, -2.1f), new(.27f, .23f, .06f), 0x6EAD49, 18).Oval(new(x - .24f, 3.38f, -2.1f), new(.22f, .19f, .06f), 0x5B9A3E, 18).Oval(new(x + .24f, 3.38f, -2.1f), new(.22f, .19f, .06f), 0x5B9A3E, 18)
                    .Tube(0xB7DB7C, .075f, new(x, 3.3f, -2.1f), new(x, 2.85f, -2.1f));
                // Green drapes, because power needs drapes.
                for (int i = 0; i < 5; i++) m.Lathe(new(s * (5.2f + i * .3f), 0, -1.9f), i % 2 == 0 ? 0x24654D : 0x1B4F3D, default, (0, .2f), (5.5f, .17f));
            }
            // One very proper red armchair.
            const int red = 0xB5273F, deep = 0x8E1C32;
            m.Box(new(0, .3f, 0), new(1.55f, .36f, 1.1f), deep, .1f).Box(new(0, .52f, .08f), new(1.02f, .2f, .98f), red, .09f).Box(new(0, 1.3f, -.44f), new(1.5f, 1.7f, .3f), red, .14f, new(-5, 0, 0)).Oval(new(0, 2.08f, -.5f), new(.62f, .3f, .17f), red, 26)
                .Oval(new(0, 2.44f, -.48f), new(.13f, .13f, .08f), 0xFFC354, 18);
            foreach (int s in new[] { -1, 1 })
            {
                m.Box(new(s * .68f, .62f, .06f), new(.3f, .66f, 1.12f), red, .12f).Oval(new(s * .68f, .97f, .1f), new(.2f, .15f, .6f), red, 22).Oval(new(s * .68f, .97f, .68f), new(.13f, .11f, .04f), 0xFFC354, 16).Oval(new(s * .7f, 1.98f, -.48f), Vector3.one * .1f, 0xFFC354, 16);
                foreach (int f in new[] { -1, 1 }) m.Oval(new(s * .62f, .08f, f * .42f), new(.08f, .09f, .08f), 0xFFC354, 14);
                for (int i = 0; i < 3; i++) m.Oval(new(s * .28f, 1.05f + i * .36f, -.26f - i * .03f), Vector3.one * .035f, deep, 10);
            }
            m.Batch("Chair room", place.Root);
        }

        // ================================================================ Lock-Up 7

        readonly List<Transform> m_Slats = new();
        Light m_Warm;

        void BuildLockup()
        {
            // The game's own lock-up. Only the shutter and the goods are the film's.
            var place = m_Lockup = Set("Lock-up", new Vector3(8, 0, -15), 270);
            for (int i = 0; i < 12; i++)
            {
                m.Box(Vector3.zero, new(1.84f, .2f, .05f), i % 2 == 0 ? 0x8B93A8 : 0x7D859B, .02f).Box(new(0, -.09f, .01f), new(1.84f, .02f, .05f), 0x565D72, 0);
                m_Slats.Add(m.Batch("Slat", place.Root));
            }
            m.Box(new(0, 1.3f, -3.9f), new(4.4f, 2.6f, .1f), 0x9A5A2C, 0);
            for (int shelf = 0; shelf < 4; shelf++)
            {
                float y = .5f + shelf * .52f;
                foreach (int s in new[] { -1, 1 })
                {
                    m.Box(new(s * 1.05f, y, -2.9f), new(1.3f, .06f, .5f), 0x5F351C, .01f);
                    for (int i = 0; i < 4; i++)
                    {
                        float x = s * 1.05f - .45f + i * .3f;
                        if (s < 0) m.Oval(new(x, y + .15f, -2.82f), new(.085f, .115f, .085f), (i + shelf) % 3 == 0 ? 0xEDB581 : 0xFFF1DC, 18);
                        else
                            m.Lathe(new(x, y + .03f, -2.82f), (i + shelf) % 2 == 0 ? 0x3E7CB1 : 0xFFF1C7, default, (0, .11f), (.24f, .11f)).Lathe(new(x, y + .03f, -2.82f), 0x1E1929, default, (.24f, .115f), (.31f, .115f), (.31f, 0))
                                .Box(new(x, y + .15f, -2.71f), new(.13f, .11f, .02f), 0xFFC354, .005f);
                    }
                }
            }
            m.Batch("Goods", place.Root);
            Light Point(Vector3 at, float range, float intensity, Color colour)
            {
                var light = new GameObject("Warm light") { hideFlags = HideFlags.DontSave }.AddComponent<Light>();
                light.transform.SetParent(place.Root, false);
                light.transform.Put(at.x, at.y, at.z);
                light.type = LightType.Point;
                light.range = range;
                light.intensity = intensity;
                light.color = colour;
                return light;
            }
            m_Warm = Point(new(0, 2.3f, -2.2f), 7, 30, new Color(1, .72f, .36f));
            m_Warm.shadows = LightShadows.Soft;
            Point(new(.9f, 1.9f, 1.6f), 5, 5, new Color(1, .82f, .6f));
        }

        // ================================================================ Title

        Transform m_Rays, m_Protein, m_Underground, m_Gains;
        readonly Transform[] m_TitleBells = new Transform[2];

        void BuildTitle()
        {
            var place = m_Title = Set("Title", new Vector3(460, 0, 0), 180);
            m.Box(new(0, 0, -1), new(16, 10, .1f), 0x2A1840, 0);
            m.Batch("Night", place.Root, m_Flat);
            for (int i = 0; i < 20; i++)
            {
                float a = i * Mathf.PI / 10, b = a + Mathf.PI / 20;
                m.Slab(0x3A2459, .01f, Vector2.zero, new(Mathf.Sin(a) * 9, Mathf.Cos(a) * 9), new(Mathf.Sin(b) * 9, Mathf.Cos(b) * 9));
            }
            m_Rays = m.Batch("Rays", place.Root, m_Flat);
            Transform Words(string text, float height, int ink, float width, int plate)
            {
                var root = new GameObject(text) { hideFlags = HideFlags.DontSave }.transform;
                root.SetParent(place.Root, false);
                if (plate != 0)
                {
                    m.Box(new(0, 0, -.12f), new(width + .5f, height * 1.7f, .2f), plate, .08f);
                    m.Batch("Plate", root);
                }
                else // A thick dark edge, like the drawn title.
                    for (int i = 0; i < 16; i++)
                    {
                        float a = i * Mathf.PI / 8;
                        m_Paint.Text(root, text, new(Mathf.Sin(a) * .075f, Mathf.Cos(a) * .075f - .03f, -.03f), height, 0x140B22, width);
                    }
                m_Paint.Text(root, text, new(0, 0, .02f), height, ink, width);
                return root;
            }
            m_Protein = Words("PROTEIN", 1.05f, 0xFFC93C, 6.4f, 0);
            m_Underground = Words("UNDERGROUND", .62f, 0xFFF6E0, 5.2f, 0x9F2342);
            m_Gains = Words("BRING BACK THE GAINS", .25f, 0xD6F0C0, 4.2f, 0);
            for (int i = 0; i < 2; i++)
            {
                Dumbbell(4.2f);
                m_TitleBells[i] = m.Batch("Title dumbbell", place.Root);
            }
        }
    }
}
