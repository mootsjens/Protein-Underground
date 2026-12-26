using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Sales;
using UnityEngine;

namespace ProteinUnderground.World
{
    // Dot's Diner, opposite the crew's garage, and Ration Depot No. 4 further up. Both open onto Main Street, so unlike the other
    // premises they sit behind the right-hand elevation, and you can look in through the windows.
    // Everything here is in the space of the room: +z is the street, x runs along the shop front, and the floor goes back to -z.
    public sealed partial class ModularBuilding
    {
        const float DinerHalf = 4.6f, DinerDepth = 13f, DepotHalf = 4.35f, DepotDepth = 14f;
        const float DoorHalf = 1.2f, DoorTop = 2.65f, DepotDoor = -1.9f; // clear of the street lamp outside
        const int Cherry = 0xC8403F, Milkshake = 0xFFE3DC, Teal = 0x3F8F8C, Drab = 0x8E9A7B, DrabDark = 0x5E6B52, Card = 0xB79B74, White = 0xF6F3EA;
        const float WindowOneX = 1.6f, QueueGap = 1f;
        const float Lining = .2f; // the side walls are this thick inside: at a street corner the outside wall of the next face sits behind them

        bool IsShopfront => premises == Site.Diner || premises == Site.RationDepot;
        int EntranceFace => IsShopfront ? 1 : 0;
        int EntranceBay(int count) => premises == Site.Diner ? Mathf.Min(1, count - 1) : premises == Site.RationDepot ? count - 1 : count / 2;

        static readonly Dictionary<Site, ModularBuilding> s_Places = new();

        /// <summary>The block with this place in it, or null.</summary>
        public static ModularBuilding Find(Site site)
        {
            if (s_Places.TryGetValue(site, out var known) && known && known.premises == site)
                return known;
            foreach (var block in FindObjectsByType<ModularBuilding>())
                if (block.premises == site)
                    return s_Places[site] = block;
            return null;
        }

        /// <summary>The middle of the shop front at street level, in the building's space. Forward is the street.</summary>
        Pose Room
        {
            get
            {
                bool side = EntranceFace % 2 == 1;
                float span = side ? depth : width, radius = (side ? width : depth) / 2;
                int bays = Mathf.Max(1, Mathf.RoundToInt(span / 8.8f));
                float x = (EntranceBay(bays) + .5f) * span / bays - span / 2;
                var turn = Quaternion.Euler(0, EntranceFace * 90, 0);
                return new Pose(turn * new Vector3(x, 0, radius), turn);
            }
        }

        Vector3 FromRoom(Vector3 point) => transform.TransformPoint(Room.position + Room.rotation * point);
        Vector3 ToRoom(Vector3 world) => Quaternion.Inverse(Room.rotation) * (transform.InverseTransformPoint(world) - Room.position);

        /// <summary>Where the keeper stands (Dot, or the clerk), in the building's space.</summary>
        public Pose Keeper
        {
            get
            {
                var room = Room;
                var at = premises == Site.Diner ? new Vector3(3.6f, 0, -6f) : new Vector3(WindowOneX, 0, -DepotDepth + 1.3f);
                return new Pose(room.position + room.rotation * at, room.rotation * Quaternion.Euler(0, premises == Site.Diner ? -90 : 0, 0));
            }
        }

        /// <summary>Behind the counter or the windows, in the building's space: passers-by who wander in don't belong there.</summary>
        public (Pose at, Vector3 size) StaffOnly
        {
            get
            {
                var room = Room;
                bool diner = premises == Site.Diner;
                var centre = diner ? new Vector3(3.6f, 1, -DinerDepth / 2) : new Vector3(0, 1, -DepotDepth + 1.1f);
                var size = diner ? new Vector3(2, 2, DinerDepth) : new Vector3(2 * DepotHalf, 2, 2.2f);
                return (new Pose(room.position + room.rotation * centre, room.rotation), size);
            }
        }

        // ---------------------------------------------------------------- who goes where

        static readonly float[] s_Booths = { -2.5f, -5.6f, -8.7f };

        /// <summary>Two people across a table are seat and seat ^ 1.</summary>
        public void AddBoothSeats(List<Seating.Seat> into)
        {
            foreach (float z in s_Booths)
                for (int s = 1; s >= -1; s -= 2)
                    into.Add(new Seating.Seat(FromRoom(new(-3.35f, -.02f, z + s * .88f)),
                        transform.rotation * Room.rotation * new Vector3(0, 0, -s), FromRoom(new(-1.75f, 0, z + s * .88f))));
        }

        /// <summary>Where somebody stands in line for window one: 0 is next, -1 is the window itself.</summary>
        public Vector3 RationLinePlace(int place) => FromRoom(new(WindowOneX, 0, -DepotDepth + 3.6f + place * QueueGap));

        /// <summary>In the line, or beside it near enough to hear: from the window to a little past the last place.</summary>
        public bool InRationLine(Vector3 world)
        {
            var p = ToRoom(world);
            return p.y > -.5f && p.y < 2 && Mathf.Abs(p.x - WindowOneX) < 1.5f && p.z > -DepotDepth + 1.9f && p.z < -DepotDepth + 3.6f + 6.5f * QueueGap;
        }

        /// <summary>Under the shutter, on the floor.</summary>
        public Vector3 DepotDoorPoint => FromRoom(new(DepotDoor, 0, -.1f));

        /// <summary>On the pavement, clear of the shutter.</summary>
        public Vector3 DepotStreetPoint => FromRoom(new(DepotDoor, 0, 2.4f));

        /// <summary>Anywhere behind the shop front.</summary>
        public bool InDepot(Vector3 world)
        {
            var p = ToRoom(world);
            return p.y > -.5f && p.y < 3.4f && Mathf.Abs(p.x) < DepotHalf && p.z < -.2f && p.z > -DepotDepth;
        }

        /// <summary>A delivery stands left of the line, between the bench and the closed windows.</summary>
        public Vector3 DepotCrateSpot(int i) => FromRoom(new(-2.7f + i % 3 * 1.05f, .035f, -10.6f + i / 3 * 1.1f));

        // ---------------------------------------------------------------- the shell

        Transform room;

        void At(Vector3 point, float yaw = 0)
        {
            var pose = Room;
            m.Space(pose.position + pose.rotation * point, EntranceFace * 90 + yaw);
        }

        Transform InRoom(string title, Vector3 at, float yaw = 0)
        {
            var child = new GameObject(title) { hideFlags = HideFlags.DontSave }.transform;
            child.SetParent(room, false);
            child.localPosition = at;
            child.localRotation = Quaternion.Euler(0, yaw, 0);
            return child;
        }

        /// <summary>Furniture and window panes: in the way, but nothing that hides a person (<see cref="CrowdCulling"/>).</summary>
        void Solid(Vector3 centre, Vector3 size)
        {
            var hit = room.gameObject.AddComponent<BoxCollider>();
            hit.center = centre;
            hit.size = size;
        }

        /// <summary>A wall of the block. On the model itself, so it hides who is behind it.</summary>
        void Block(Vector3 centre, Vector3 size)
        {
            var pose = Room;
            var turned = pose.rotation * size;
            var hit = model.gameObject.AddComponent<BoxCollider>();
            hit.center = pose.position + pose.rotation * centre;
            hit.size = new(Mathf.Abs(turned.x), Mathf.Abs(turned.y), Mathf.Abs(turned.z));
        }

        void Shell(float h, float d, float door, int walls, int dado, int tileA, int tileB, int fascia, int trimming, string name, Color pinColour)
        {
            var pose = Room;
            room = new GameObject("Room") { hideFlags = HideFlags.DontSave }.transform;
            room.SetParent(model, false);
            room.SetLocalPositionAndRotation(pose.position, pose.rotation);

            // The rest of the block stays solid, upper storeys included.
            bool side = EntranceFace % 2 == 1;
            float span = side ? depth : width, back = side ? width : depth;
            float middle = Vector3.Dot(pose.position, pose.rotation * Vector3.right);
            float left = -span / 2 - middle, right = span / 2 - middle;
            Block(new((left + right) / 2, height / 2, -(back + d) / 2), new(span, height, back - d));
            Block(new(0, (height + 3.4f) / 2, -d / 2), new(2 * h, height - 3.4f, d));
            Block(new((left - h) / 2, height / 2, -d / 2), new(-h - left, height, d));
            Block(new((right + h) / 2, height / 2, -d / 2), new(right - h, height, d));
            Solid(new(0, (DoorTop + 3.4f) / 2, -.13f), new(2 * h, 3.4f - DoorTop, .26f));

            At(Vector3.zero);
            m.Box(new(0, .01f, -d / 2), new(2 * h, .02f, d), tileA, 0);
            int across = Mathf.RoundToInt(2 * h), along = Mathf.RoundToInt(d);
            float tx = 2 * h / across, tz = d / along;
            for (int x = 0; x < across; x++)
                for (int z = 0; z < along; z++)
                    if ((x + z) % 2 == 0)
                        m.Box(new(-h + (x + .5f) * tx, .025f, -(z + .5f) * tz), new(tx, .012f, tz), tileB, 0);
            m.Box(new(0, 3.47f, -d / 2), new(2 * h, .14f, d), Cream, 0);
            m.Box(new(0, 1.7f, -d), new(2 * h, 3.4f, .18f), walls, 0);
            m.Box(new(0, .5f, -d + .1f), new(2 * h, 1f, .06f), dado, 0);
            for (int s = -1; s <= 1; s += 2)
            {
                m.Box(new(s * (h - Lining / 2), 1.7f, -d / 2), new(Lining, 3.4f, d), walls, 0);
                m.Box(new(s * (h - Lining), .5f, -d / 2), new(.06f, 1f, d), dado, 0);
                m.Box(new(s * (h - Lining - .02f), 1.03f, -d / 2), new(.1f, .08f, d), trimming, 0);
            }
            // The inside of the wall over the door and the windows.
            m.Box(new(0, 3.02f, -.2f), new(2 * h, .76f, .16f), walls, 0);

            // The shop front: a door you can see through, and a window on each side of it.
            for (int s = -1; s <= 1; s += 2)
            {
                float inner = door + s * DoorHalf, outer = s * h, wide = Mathf.Abs(outer - inner), x = (inner + outer) / 2;
                m.Box(new(inner + s * .09f, DoorTop / 2, -.1f), new(.18f, DoorTop, .34f), trimming);
                m.Box(new(outer - s * .1f, DoorTop / 2, -.1f), new(.2f, DoorTop, .34f), trimming);
                m.Box(new(x, .33f, -.1f), new(wide, .66f, .3f), dado, 0);
                m.Box(new(x, .7f, -.08f), new(wide, .09f, .42f), trimming);
                m.Box(new(x, DoorTop - .05f, -.1f), new(wide, .1f, .24f), trimming, 0);
                int panes = Mathf.Max(1, Mathf.RoundToInt(wide / 1.4f));
                for (int i = 1; i < panes; i++)
                    m.Box(new(inner + s * wide * i / panes, 1.65f, -.1f), new(.07f, 1.9f, .09f), trimming, 0);
                for (int i = 0; i < panes; i++)
                    m.Box(new(inner + s * wide * (i + .5f) / panes, 1.95f, -.1f), new(.05f, .8f, .012f), 0xD6ECEA, 0, new(0, 0, -26));
                Solid(new(x, DoorTop / 2, -.1f), new(wide, DoorTop, .3f));
                // The door leaves, folded back against the wall inside.
                m.Box(new(door + s * (DoorHalf + .02f), 1.2f, -.78f), new(.07f, 2.4f, 1f), fascia);
                m.Box(new(door + s * (DoorHalf + .02f), 1.55f, -.78f), new(.09f, 1.2f, .66f), Glass, 0);
            }
            m.Box(new(door, .035f, .25f), new(2 * DoorHalf, .05f, .9f), DrabDark, 0);
            m.Box(new(0, 3.04f, .18f), new(2 * h + .1f, .76f, .39f), fascia, .07f);
            m.Box(new(0, DoorTop + .02f, .3f), new(2 * h + .2f, .076f, .5f), trimming);

            var pin = InRoom("Street entrance", new(door, 0, .7f)).gameObject.AddComponent<UI.MapPin>();
            pin.SetLabel(name, pinColour);
        }

        static Material s_Glass;

        /// <summary>The panes in the shop front. Call it after the room's own batch: glass has a material of its own.</summary>
        void Panes(float h, float door)
        {
            if (!s_Glass)
            {
                s_Glass = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "Shop window", hideFlags = HideFlags.DontSave };
                s_Glass.SetFloat("_Surface", 1);
                s_Glass.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                s_Glass.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                s_Glass.SetFloat("_ZWrite", 0);
                s_Glass.SetColor("_BaseColor", new Color(.55f, .8f, .82f, .13f));
                s_Glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                s_Glass.renderQueue = 3000;
            }
            At(Vector3.zero);
            for (int s = -1; s <= 1; s += 2)
            {
                float inner = door + s * DoorHalf, outer = s * h;
                m.Box(new((inner + outer) / 2, 1.65f, -.1f), new(Mathf.Abs(outer - inner), 1.9f, .01f), White, 0);
            }
            var pane = m.Batch("Shop window").GetComponent<MeshRenderer>();
            pane.sharedMaterial = s_Glass;
            pane.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void Lamps(float first, float gap, float last, Color colour, int shade)
        {
            for (float z = first; z < last; z += gap)
            {
                At(new(0, 0, -z));
                m.Box(new(0, 3.35f, 0), new(2.2f, .08f, .22f), shade);
                var light = InRoom("Ceiling light", new(0, 2.5f, -z)).gameObject.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = colour;
                light.range = 10;
                light.intensity = 5;
                light.shadows = LightShadows.None;
            }
        }

        /// <summary>A painted board in a frame, as big as its text. It faces <paramref name="yaw"/>: 0 is the street.</summary>
        void Board(Transform parent, string text, Vector3 at, float yaw, float size, int ink, int board, int frame)
        {
            Vector2 words = MinistryRules.TextSize(text, size);
            float line = size * 8f, w = words.x + line * 1.1f, high = words.y + line * .75f, rim = Mathf.Clamp(line * .22f, .02f, .1f);
            At(at, yaw);
            m.Box(new(0, 0, .02f), new(w, high, .04f), board, 0);
            for (int s = -1; s <= 1; s += 2)
            {
                m.Box(new(s * (w + rim) / 2, 0, .03f), new(rim, high + 2 * rim, .06f), frame, .01f);
                m.Box(new(0, s * (high + rim) / 2, .03f), new(w, rim, .06f), frame, .01f);
            }
            Words(parent, text, at + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0, .047f), yaw, size, ink);
        }

        void Words(Transform parent, string text, Vector3 at, float yaw, float size, int ink)
        {
            var label = Lettering(parent, text, at, size);
            label.fontSize = 80; // what TextSize measures
            label.alignment = TextAlignment.Center;
            label.transform.localRotation = Quaternion.Euler(0, 180 + yaw, 0);
            // The text shader takes linear colours; without the conversion dark ink comes out pale.
            label.color = ((Color)new Color32((byte)(ink >> 16), (byte)(ink >> 8), (byte)ink, 255)).linear;
        }

        // ---------------------------------------------------------------- Dot's Diner

        void BuildDiner()
        {
            const float h = DinerHalf, d = DinerDepth;
            Shell(h, d, 0, Milkshake, Teal, White, Cherry, Cherry, Cream, "DOT'S DINER", new Color(1f, .62f, .55f));
            Words(room, "DOT'S DINER", new(0, 3.05f, .39f), 0, .062f, Cream);
            Lamps(2.2f, 4.2f, d, new Color(1f, .86f, .68f), Cream);

            // Booths along one wall.
            foreach (float z in s_Booths)
            {
                At(new(-h + 1.15f, 0, z));
                for (int s = -1; s <= 1; s += 2)
                {
                    m.Box(new(0, .27f, s * .95f), new(1.9f, .5f, .56f), Cherry, .06f);
                    m.Box(new(0, .82f, s * 1.3f), new(1.9f, 1.05f, .16f), Cherry, .06f);
                    m.Box(new(0, 1.36f, s * 1.3f), new(1.94f, .08f, .2f), Chrome);
                    Solid(new(-h + 1.15f, .65f, z + s * 1.1f), new(1.95f, 1.3f, .7f));
                }
                m.Box(new(-.05f, .74f, 0), new(1.7f, .07f, .84f), White);
                m.Box(new(-.05f, .74f, 0), new(1.74f, .04f, .88f), Chrome);
                m.Box(new(-.05f, .36f, 0), new(.14f, .72f, .14f), Chrome);
                // Sad salt, no pepper, and somebody's loaf.
                m.Box(new(-.72f, .84f, .1f), new(.08f, .13f, .08f), White, .02f);
                m.Oval(new(.1f, .79f, z < -4 && z > -7 ? .16f : -.16f), new(.2f, .015f, .2f), White, 16);
                m.Box(new(.1f, .84f, z < -4 && z > -7 ? .16f : -.16f), new(.2f, .1f, .12f), Card, .03f);
                Solid(new(-h + 1.1f, .4f, z), new(1.7f, .8f, .8f));
                // A pendant over the table.
                m.Box(new(0, 2.85f, 0), new(.03f, 1.1f, .03f), Iron, 0);
                m.Oval(new(0, 2.38f, 0), new(.24f, .15f, .24f), Cherry, 18);
                m.Oval(new(0, 2.27f, 0), new(.12f, .1f, .12f), 0xFFF1C4, 14);
            }

            // The counter, with stools nobody sits on for long.
            const float bar = 2.35f;
            At(new(bar, 0, -6f));
            m.Box(new(0, .5f, 0), new(.6f, 1f, 8f), Teal);
            for (int i = 0; i < 20; i++)
                m.Box(new(-.31f, .55f, -3.8f + i * .4f), new(.03f, .8f, .05f), Chrome, 0);
            m.Box(new(-.06f, 1.05f, 0), new(.86f, .09f, 8.1f), White);
            m.Box(new(-.49f, 1.05f, 0), new(.03f, .06f, 8.1f), Chrome, 0);
            Solid(new(bar, .55f, -6f), new(.8f, 1.1f, 8.1f));
            foreach (float z in new[] { -2.7f, -3.8f, -8.2f, -9.3f })
            {
                At(new(1.45f, 0, z));
                m.Oval(new(0, .72f, 0), new(.24f, .07f, .24f), Cherry, 16);
                m.Box(new(0, .36f, 0), new(.07f, .7f, .07f), Chrome);
                m.Oval(new(0, .04f, 0), new(.2f, .03f, .2f), Chrome, 14);
                Solid(new(1.45f, .4f, z), new(.4f, .8f, .4f));
            }
            // On top: the till, a cake dome with one lentil in it, and the napkin tin that isn't.
            At(new(bar, 1.1f, 0));
            m.Box(new(.05f, .16f, -3f), new(.4f, .3f, .42f), Mint);
            m.Box(new(-.08f, .34f, -3f), new(.1f, .2f, .36f), Mint, .03f, new(0, 0, 20));
            m.Oval(new(0, .02f, -8.4f), new(.27f, .02f, .27f), White, 18);
            m.Oval(new(0, .05f, -8.4f), new(.035f, .02f, .035f), Clay, 8);
            m.Box(new(.05f, .11f, -7f), new(.22f, .2f, .3f), Chrome, .02f);
            m.Box(new(.05f, .225f, -7f), new(.13f, .04f, .2f), White, 0);
            // The hatch below, half open. That's all anybody needs to know.
            At(new(bar - .3f, 0, -6f));
            m.Box(new(-.025f, .5f, 0), new(.03f, .62f, 1.2f), Iron, 0);
            m.Box(new(-.05f, .5f, .72f), new(.05f, .66f, .5f), Cream, .02f);
            m.Oval(new(-.09f, .5f, .56f), new(.03f, .03f, .03f), Gold, 8);

            // Behind it: shelves, a hatch to the kitchen, and the coffee.
            At(new(h - .3f, 0, -6f));
            m.Box(new(0, .48f, 0), new(.5f, .95f, 8f), DrabDark);
            m.Box(new(0, .98f, 0), new(.56f, .06f, 8f), White);
            foreach (float y in new[] { 1.65f, 2.2f })
            {
                m.Box(new(.05f, y, 0), new(.34f, .05f, 7.6f), Oak);
                for (int i = 0; i < 18; i++)
                {
                    float z = -3.6f + i * .42f;
                    int ink = i % 3 == 0 ? Card : i % 3 == 1 ? 0x9BB36A : 0xD9CDB2;
                    if (y < 2) m.Box(new(.04f, y + .15f, z), new(.2f, .24f, .26f), ink, .02f);
                    else m.Oval(new(.04f, y + .13f, z), new(.1f, .12f, .1f), ink, 10);
                }
            }
            m.Box(new(-.02f, 1.22f, 2.6f), new(.4f, .46f, .5f), Chrome);
            m.Oval(new(-.14f, 1.13f, 2.6f), new(.1f, .12f, .1f), 0x3B2418, 12);
            Solid(new(h - .3f, .55f, -6f), new(.6f, 1.1f, 8f));

            // The rear wall: the way to the kitchen, for staff and lentils only.
            At(new(-1.2f, 0, -d + .1f));
            m.Box(new(0, 1.15f, 0), new(1.2f, 2.3f, .08f), Chrome, .02f);
            m.Oval(new(0, 1.6f, .05f), new(.2f, .2f, .03f), Glass, 18);
            Board(room, "LENTIL LOAF  $4\nLENTIL SOUP  $4\nLENTIL  $4\nCHICKPEA SURPRISE\n(ASK DOT)", new(2.1f, 2.05f, -d + .1f), 0, .024f, White, 0x2E3B38, Oak);
            Board(room, "PLEASE DO NOT\nENJOY YOUR MEAL\nTOO LOUDLY", new(-3.35f, 2.15f, -d + .1f), 0, .02f, 0x8E2A2A, Cream, Cherry);
            Board(room, "NOW SERVING\nREAL FOOD-LIKE FOOD", new(-h + Lining, 1.86f, -4.05f), 90, .024f, 0x1E4F4C, Cream, Teal);
            Board(room, "SMILE! THE MINISTRY\nEATS HERE TOO", new(-h + Lining, 1.86f, -7.15f), 90, .024f, 0x1E4F4C, Cream, Teal);
            m.Batch("Diner");
            Panes(h, 0);

            // What only shows sometimes.
            At(new(bar - .34f, 0, -6.1f));
            m.Box(new(0, .3f, 0), new(.06f, .16f, .72f), Card, .02f);
            for (int i = 0; i < 5; i++)
                m.Oval(new(-.01f, .4f, -.28f + i * .14f), new(.055f, .075f, .055f), i % 2 == 0 ? 0xF7E7CE : 0xE2B07E, 10);
            var eggs = m.Batch("Eggs under the counter").gameObject;
            var closed = InRoom("Closed by order", Vector3.zero);
            Board(closed, "CLOSED BY ORDER\nOF THE MINISTRY\nEGG INCIDENT", new(bar - .49f, 1.45f, -4.6f), -90, .022f, White, 0xA32626, White);
            m.Batch("Closed notice").SetParent(closed, true);

            // Aim anywhere from the hatch up to Dot's face.
            var counter = InRoom("Dot's counter", new(bar, .7f, -6f));
            counter.gameObject.AddComponent<BoxCollider>().size = new(.98f, 1f, 2.4f);
            var dot = counter.gameObject.AddComponent<BoxCollider>();
            dot.center = new(1.25f, .3f, 0);
            dot.size = new(.6f, 2f, .7f);
            counter.gameObject.AddComponent<DinerCounter>().Configure(eggs, closed.gameObject);
        }

        // ---------------------------------------------------------------- Ration Depot No. 4

        void BuildRationDepot()
        {
            const float h = DepotHalf, d = DepotDepth, wall = -d + 2.2f;
            Shell(h, d, DepotDoor, 0xD5D8C4, Drab, 0xC9C8BC, 0xB4B5A6, DrabDark, Drab, "RATION DEPOT NO. 4", new Color(.75f, .86f, .6f));
            Words(room, "RATION DEPOT No. 4", new(DepotDoor, 3.05f, .39f), 0, .046f, Cream);
            Lamps(2f, 3.6f, 10f, new Color(.86f, 1f, .86f), White); // not too close to the signs over the windows

            // Five windows. One is open.
            At(new(0, 0, wall));
            m.Box(new(0, .55f, 0), new(2 * h, 1.1f, .3f), DrabDark, 0);
            m.Box(new(0, 1.12f, .1f), new(2 * h, .07f, .62f), Oak);
            m.Box(new(0, 2.9f, 0), new(2 * h, 1f, .3f), DrabDark, 0);
            float[] windowsAt = { -3.25f, -1.65f, 0f, WindowOneX, 3.3f };
            for (int i = 0; i < windowsAt.Length; i++)
            {
                float x = windowsAt[i];
                bool open = i == 3;
                m.Box(new(x - .62f, 1.78f, 0), new(.16f, 1.3f, .3f), DrabDark, 0);
                m.Box(new(x + .62f, 1.78f, 0), new(.16f, 1.3f, .3f), DrabDark, 0);
                if (open)
                {
                    // A grille with a gap for the rations, high enough to see who says no.
                    for (int j = -2; j <= 2; j++)
                        m.Box(new(x + j * .22f, 2.14f, 0), new(.025f, .56f, .025f), Gold, 0);
                    m.Box(new(x, 1.86f, 0), new(1.1f, .03f, .04f), Gold, 0);
                    continue;
                }
                m.Box(new(x, 1.78f, -.04f), new(1.12f, 1.3f, .04f), 0x4A5145, 0);
                for (float y = 1.2f; y < 2.42f; y += .16f)
                    m.Box(new(x, y, .02f), new(1.12f, .14f, .06f), 0x9AA08F, .02f);
            }
            for (int i = 0; i + 1 < windowsAt.Length; i++)
            {
                float from = windowsAt[i] + .7f, to = windowsAt[i + 1] - .7f;
                if (to > from) m.Box(new((from + to) / 2, 1.78f, 0), new(to - from, 1.3f, .3f), DrabDark, 0);
            }
            m.Box(new((-h - 3.95f) / 2, 1.78f, 0), new(h - 3.95f, 1.3f, .3f), DrabDark, 0);
            m.Box(new((h + 4f) / 2, 1.78f, 0), new(h - 4f, 1.3f, .3f), DrabDark, 0);
            Solid(new(0, 1.7f, wall), new(2 * h, 3.4f, .4f));
            // Rations behind the glass, as far as the eye can see, all the same.
            At(new(0, 0, -d + .35f));
            for (int row = 0; row < 5; row++)
            {
                m.Box(new(0, .55f + row * .56f, 0), new(2 * h - .3f, .04f, .5f), Oak, 0);
                for (int i = 0; i < 17; i++)
                    m.Box(new(-4f + i * .5f, .78f + row * .56f, (i * 7 + row) % 3 * .03f), new(.4f, .4f, .36f), i % 5 == row ? 0xC7B08A : Card, .015f);
            }
            // The stamp, the bell that is not to be rung, and a stack of forms.
            At(new(WindowOneX, 1.16f, wall));
            m.Box(new(-.34f, .06f, .2f), new(.1f, .1f, .1f), Cherry);
            m.Oval(new(-.34f, .14f, .2f), new(.04f, .05f, .04f), Oak, 10);
            m.Oval(new(.4f, .02f, .22f), new(.08f, .05f, .08f), Gold, 14);

            // The line on the floor, and posts with a rope to lean on.
            float first = -d + 3.6f;
            At(new(WindowOneX, 0, 0));
            for (int i = 0; i < 6; i++)
                m.Box(new(0, .036f, first + i * QueueGap), new(.7f, .012f, .08f), Gold, 0);
            for (int s = -1; s <= 1; s += 2)
            {
                float side = s * 1.15f;
                for (int i = 0; i < 4; i++)
                {
                    float z = first - .3f + i * 1.8f;
                    m.Oval(new(side, .04f, z), new(.17f, .04f, .17f), Iron, 14);
                    m.Box(new(side, .48f, z), new(.05f, .92f, .05f), Gold);
                    m.Oval(new(side, .97f, z), new(.05f, .05f, .05f), Gold, 10);
                    Solid(new(WindowOneX + side, .5f, z), new(.12f, 1f, .12f));
                    if (i < 3) m.Tube(Cherry, .022f, new(side, .9f, z), new(side, .74f, z + .5f), new(side, .69f, z + .9f), new(side, .74f, z + 1.3f), new(side, .9f, z + 1.8f));
                }
            }
            // A bench for people who gave up, and a plant that did.
            At(new(-h + .5f, 0, -6.5f));
            m.Box(new(0, .45f, 0), new(.5f, .07f, 3f), Oak);
            for (int s = -1; s <= 1; s += 2)
                m.Box(new(0, .22f, s * 1.3f), new(.42f, .44f, .08f), Iron);
            Solid(new(-h + .5f, .25f, -6.5f), new(.5f, .5f, 3f));
            At(new(-h + .5f, 0, -9.3f));
            m.Box(new(0, .2f, 0), new(.36f, .4f, .36f), Clay, .05f);
            m.Tube(0x8A7A4A, .02f, new(0, .4f, 0), new(.03f, .8f, 0), new(.16f, .98f, .02f), new(.3f, .86f, .03f));
            m.Oval(new(.33f, .8f, .03f), new(.05f, .1f, .03f), 0xA08C4E, 8);
            Solid(new(-h + .5f, .25f, -9.3f), new(.4f, .5f, .4f));

            string[] signs = { "CLOSED", "CLOSED", "CLOSED\n(TRY 2)", "WINDOW 1", "ALSO\nCLOSED" };
            for (int i = 0; i < signs.Length; i++)
                Board(room, signs[i], new(windowsAt[i], 2.72f, wall + .15f), 0, .018f, i == 3 ? 0x1F4A2A : 0x8E2A2A, White, i == 3 ? Gold : Iron);
            Board(room, "NOW SERVING  12", new(WindowOneX, 3.13f, wall + .15f), 0, .02f, 0xFFC354, 0x23282A, Iron);
            Board(room, "TODAY: BEIGE\nTOMORROW: SEE TODAY", new(-h + Lining, 2.2f, -4.3f), 90, .026f, 0x2E3B2A, White, DrabDark);
            Board(room, "HUNGER IS JUST\nPATRIOTISM LEAVING\nTHE STOMACH", new(-h + Lining, 2.2f, -7.8f), 90, .024f, White, 0x4C6B3C, Gold);
            Board(room, "TALKING IN LINE IS\nPERMITTED.\nLISTENING IS NOT.", new(h - Lining, 2.2f, -6.2f), -90, .024f, 0x8E2A2A, White, Cherry);
            m.Batch("Ration depot");
            Panes(h, DepotDoor);

            var window = InRoom("Window one", new(WindowOneX, 1.5f, wall + .2f));
            window.gameObject.AddComponent<BoxCollider>().size = new(1.2f, 1.6f, .6f);
            window.gameObject.AddComponent<RationWindow>();
            BuildShutter();
        }

        /// <summary>Rolled up over the door by day. Drawn all the way down, and scaled.</summary>
        void BuildShutter()
        {
            const float wide = 2 * DoorHalf - .03f;
            var at = new Vector3(DepotDoor, DoorTop, -.1f);
            var pivot = InRoom("Shutter leaf", at);
            var skin = InRoom("Shutter skin", Vector3.zero);
            At(at);
            for (int i = 0; i < 16; i++)
                m.Box(new(0, -DoorTop * (i + .5f) / 16, 0), new(wide, DoorTop / 16 - .012f, .06f), i % 2 == 0 ? 0x9AA08F : 0x8B927F, .012f);
            m.Box(new(0, -DoorTop / 2, 0), new(wide, DoorTop - .02f, .03f), 0x4A5145, 0);
            m.Box(new(0, -DoorTop + .05f, 0), new(wide, .1f, .12f), Iron);
            Board(skin, "SHUT.\nHUNGER OPENS\nAT 08:00", new(DepotDoor, 1.55f, -.055f), 0, .024f, 0x8E2A2A, White, Iron);
            m.Batch("Shutter").SetParent(skin, true);
            skin.SetParent(pivot, true);
            InRoom("Depot shutter", new(DepotDoor, 0, -.1f)).gameObject.AddComponent<Heist.DepotShutter>().Configure(this, pivot, wide, DoorTop);
        }
    }
}
