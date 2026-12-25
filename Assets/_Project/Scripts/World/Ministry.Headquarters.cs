using ProteinUnderground.Law;
using UnityEngine;

namespace ProteinUnderground.World
{
    /// <summary>
    /// The Ministry's headquarters: the lobby for visitors, the corridor behind it, Minister Thyme's office, and the cold room behind
    /// his bookcase. Everything else in the building is walls.
    /// </summary>
    public sealed partial class Ministry
    {
        // Outside faces of the building, and the partitions. The office door, the staff door and the front doors are in one line.
        const float HqWest = -93.4f, HqEast = -71f, HqSouth = 107f, HqNorth = 143f, Thick = .4f, Inner = .2f;
        const float LobbyWest = -80f, LobbySouth = 113f, LobbyNorth = 137f, CorridorWest = -84f;
        const float OfficeSouth = 119f, OfficeNorth = 131f, FreezerNorth = 138f, Ceiling = 4.2f, Roof = 8f;
        const float BackX = -82f, ShelfX = -90f;

        /// <summary>The compost bin in the lobby counts as a hiding place like the ones in the alleys (those have 0 to 6).</summary>
        public const int LobbyBin = 30;
        public static readonly Vector3 BinPoint = new(-72.6f, 0f, 114.4f);

        public static readonly Vector3 ParsnipPoint = new(-75.7f, 1.3f, LobbyNorth - .25f);
        public static readonly Vector3 DeskPoint = new(-89f, .9f, Axis), FilePoint = new(-86.6f, .9f, OfficeSouth + .4f);

        /// <summary>The middle of a doorway, on the floor.</summary>
        public static Vector3 DoorPoint(MinistryDoorKind door) => door switch
        {
            MinistryDoorKind.Front => new(HqEast - Thick / 2f, 0f, Axis),
            MinistryDoorKind.Staff => new(LobbyWest - Inner / 2f, 0f, Axis),
            MinistryDoorKind.Back => new(BackX, 0f, HqSouth + Thick / 2f),
            MinistryDoorKind.Office => new(CorridorWest - Inner / 2f, 0f, Axis),
            MinistryDoorKind.Studio => new(StudioDoorX, 0f, StudioNorth - Thick / 2f),
            MinistryDoorKind.FireExit => new(StudioWest + Thick / 2f, 0f, FireExitZ),
            _ => new(ShelfX, 0f, OfficeNorth),
        };

        public static bool InHeadquarters(Vector3 p) => p.x > HqWest && p.x < HqEast - Thick / 2f && p.z > HqSouth + Thick / 2f && p.z < HqNorth && p.y < Ceiling;
        public static bool InOffice(Vector3 p) => InHeadquarters(p) && p.x < CorridorWest - Inner / 2f;

        /// <summary>On the side of the door where the handle is.</summary>
        public static bool IsInside(MinistryDoorKind door, Vector3 p) => door switch
        {
            MinistryDoorKind.Studio or MinistryDoorKind.FireExit => InStudio(p),
            MinistryDoorKind.Office or MinistryDoorKind.Bookcase => InOffice(p),
            MinistryDoorKind.Staff => InHeadquarters(p) && p.x < LobbyWest,
            _ => InHeadquarters(p),
        };

        /// <summary>Two rows on the freezer floor, clear of the way in.</summary>
        public static Vector3 CrateSpot(int i) => new(-92.4f + i % 3 * 1.05f + (i % 3 == 2 ? 3.2f : 0f), .06f, 136.9f - i / 3 * 1.25f);

        void Headquarters()
        {
            Shell();
            Facade();
            Lobby();
            Corridor();
            Office();
            Freezer();
        }

        /// <summary>A wall along X or Z with a doorway in it.</summary>
        void WithDoor(float x0, float x1, float z0, float z1, float top, float middle, float width, float height, int colour)
        {
            bool along = x1 - x0 > z1 - z0;
            float a = middle - width / 2f, b = middle + width / 2f;
            if (along)
            {
                Solid(x0, a, 0f, top, z0, z1, colour);
                Solid(b, x1, 0f, top, z0, z1, colour);
                Solid(a, b, height, top, z0, z1, colour);
            }
            else
            {
                Solid(x0, x1, 0f, top, z0, a, colour);
                Solid(x0, x1, 0f, top, b, z1, colour);
                Solid(x0, x1, height, top, a, b, colour);
            }
        }

        void Frame(MinistryDoorKind door, float yaw, float width, float height, float deep, int colour)
        {
            m.Space(DoorPoint(door), yaw);
            foreach (int s in Sides)
                m.Box(new(s * (width / 2f - .02f), height / 2f, 0f), new(.14f, height, deep), colour, .015f);
            m.Box(new(0f, height, 0f), new(width + .1f, .14f, deep), colour, .015f);
            m.Space(Vector3.zero);
        }

        void Shell()
        {
            const int inside = 0xd9d6bd;
            WithDoor(HqEast - Thick, HqEast, HqSouth, HqNorth, Roof, Axis, 3f, 3.1f, Pale);
            WithDoor(HqWest, HqEast - Thick, HqSouth, HqSouth + Thick, Roof, BackX, 1.5f, 2.5f, Pale);
            Solid(HqWest, HqEast - Thick, 0f, Roof, HqNorth - Thick, HqNorth, Pale);
            Solid(HqWest, HqWest + Thick, 0f, Roof, HqSouth + Thick, HqNorth - Thick, Pale);
            // Partitions.
            WithDoor(LobbyWest - Inner, LobbyWest, HqSouth + Thick, HqNorth - Thick, Ceiling, Axis, 2f, 2.8f, inside);
            WithDoor(CorridorWest - Inner, CorridorWest, HqSouth + Thick, HqNorth - Thick, Ceiling, Axis, 1.5f, 2.5f, inside);
            WithDoor(HqWest + Thick, CorridorWest - Inner, OfficeNorth - Inner / 2f, OfficeNorth + Inner / 2f, Ceiling, ShelfX, 1.5f, 2.4f, 0x4c6b52);
            // Rooms nobody has been in for years are solid.
            Solid(LobbyWest, HqEast - Thick, 0f, Ceiling, HqSouth + Thick, LobbySouth, inside);
            Solid(LobbyWest, HqEast - Thick, 0f, Ceiling, LobbyNorth, HqNorth - Thick, inside);
            Solid(HqWest + Thick, CorridorWest - Inner, 0f, Ceiling, HqSouth + Thick, OfficeSouth, 0x4c6b52);
            Solid(HqWest + Thick, CorridorWest - Inner, 0f, Ceiling, FreezerNorth, HqNorth - Thick, 0xc9dce0);
            Solid(HqWest + Thick, HqEast - Thick, Ceiling, Ceiling + .3f, HqSouth + Thick, HqNorth - Thick, 0xeae6d2);
            Solid(HqWest - .3f, HqEast + .3f, Roof, Roof + .3f, HqSouth - .3f, HqNorth + .3f, Moss, .06f);
            Block(new((West + HqWest) / 2f, 3f, (HqSouth + HqNorth) / 2f), new(HqWest - West, 6f, HqNorth - HqSouth)); // no gap to get stuck in
            m.Batch("Headquarters walls");

            Frame(MinistryDoorKind.Front, 90f, 3f, 3.1f, .52f, Gold);
            Frame(MinistryDoorKind.Staff, 90f, 2f, 2.8f, .3f, Pine);
            Frame(MinistryDoorKind.Back, 0f, 1.5f, 2.5f, .52f, Iron);
            Frame(MinistryDoorKind.Office, 90f, 1.5f, 2.5f, .3f, Gold);
            m.Batch("Headquarters door frames");
            MinistryDoor.Add(model, MinistryDoorKind.Front, 90f, 2.8f, 3f, MeshAt);
            MinistryDoor.Add(model, MinistryDoorKind.Staff, 90f, 1.94f, 2.7f, MeshAt);
            MinistryDoor.Add(model, MinistryDoorKind.Back, 0f, 1.4f, 2.42f, MeshAt);
            MinistryDoor.Add(model, MinistryDoorKind.Office, 90f, 1.4f, 2.42f, MeshAt);
        }

        void Facade()
        {
            const float porch = -67.6f;
            Vector3 step = new((HqEast + porch) / 2f, .06f, Axis);
            m.Box(step, new(porch - HqEast, .12f, 23f), Stone, .03f);
            Block(step, new(porch - HqEast, .12f, 23f));
            for (int i = 0; i < 6; i++)
            {
                float z = Axis + (i - 2.5f) * 4.1f;
                var p = new Vector3(porch + .75f - 1.6f, .12f, z);
                Block(p + Vector3.up * 3.2f, new(1f, 6.4f, 1f));
                m.Box(p + Vector3.up * .2f, new(1.2f, .4f, 1.2f), Pale, .05f);
                m.Tube(Pale, .44f, p, p + Vector3.up * 6.2f);
                for (int k = 0; k < 8; k++)
                {
                    var way = Quaternion.Euler(0f, k * 45f, 0f) * Vector3.forward * .43f;
                    m.Box(p + way + Vector3.up * 3.2f, new(.07f, 5.5f, .07f), Stone, 0f);
                }
                // The capitals are cauliflower. The architect was paid in it.
                for (int k = 0; k < 7; k++)
                    m.Oval(p + Quaternion.Euler(0f, k * 51f, 0f) * Vector3.forward * .4f + Vector3.up * 6.15f, Vector3.one * .3f, k % 2 == 0 ? Cream : 0xf3ead0, 10);
            }
            Vector3 beam = new((HqEast + porch) / 2f - .1f, 7.3f, Axis);
            m.Box(beam, new(porch - HqEast - .2f, 1.7f, 23.4f), Pale, .06f);
            m.Box(beam + Vector3.up * .95f, new(porch - HqEast + .3f, .26f, 24f), Pine, .05f);
            m.Box(beam + Vector3.down * .9f, new(porch - HqEast + .1f, .16f, 23.6f), Gold, .03f);
            // A stepped gable with the great seal in it.
            for (int i = 0; i < 5; i++)
                m.Box(beam + new Vector3(-.6f, 1.35f + i * .55f, 0f), new(2.2f, .56f, 20f - i * 4.2f), i % 2 == 0 ? Pale : 0xe0d8bf, .04f);
            m.Oval(new(HqEast + 2.15f, 9.3f, Axis), new(.12f, 1f, 1f), Pine, 24);
            m.Oval(new(HqEast + 2.23f, 9.3f, Axis), new(.12f, .84f, .84f), Gold, 24);
            for (int k = -1; k <= 1; k++)
                m.Oval(new(HqEast + 2.33f, 9.36f - Mathf.Abs(k) * .14f, Axis + k * .28f), new(.06f, .46f, .18f), Leaf, 12, new(k * 30f, 0f, 0f));
            // Windows on the front, the yard side and the back lawn.
            for (int i = 0; i < 8; i++)
            {
                float z = Axis + (i < 4 ? -16f + i * 2.9f : 16f - (i - 4) * 2.9f);
                foreach (float y in new[] { 2f, 5.8f })
                    Window(new(HqEast + .04f, y, z), 90f);
            }
            for (int i = 0; i < 6; i++)
            {
                float x = HqWest + 2.2f + i * 3.6f;
                Window(new(x, 5.8f, HqSouth - .04f), 180f);
                Window(new(x, 5.8f, HqNorth + .04f), 0f);
            }
            m.Box(new(HqEast + .05f, 4.1f, Axis), new(.16f, .22f, 36f), Moss, .02f);
            // The dome is a head of broccoli. From above it looks like lunch.
            var dome = new Vector3(-82f, Roof + .3f, Axis);
            m.Space(dome);
            m.Profile(Pale, 180f, (0f, 5f, 5f, 0f), (1.4f, 4.8f, 4.8f, 0f), (1.5f, 5.2f, 5.2f, 0f), (1.8f, 5.2f, 5.2f, 0f), (1.82f, .1f, .1f, 0f));
            m.Space(Vector3.zero);
            for (int k = 0; k < 10; k++)
                m.Oval(dome + Quaternion.Euler(0f, k * 36f, 0f) * Vector3.forward * 3.5f + Vector3.up * 2.9f, Vector3.one * 1.75f, k % 2 == 0 ? Leaf : 0x5f9a4c, 12);
            for (int k = 0; k < 6; k++)
                m.Oval(dome + Quaternion.Euler(0f, k * 60f + 20f, 0f) * Vector3.forward * 1.8f + Vector3.up * 4.3f, Vector3.one * 1.8f, k % 2 == 0 ? 0x5f9a4c : 0x6cab55, 12);
            m.Oval(dome + Vector3.up * 5.3f, Vector3.one * 1.8f, 0x79b85e, 14);
            m.Tube(Gold, .07f, dome + Vector3.up * 6.8f, dome + Vector3.up * 9.4f);
            m.Box(dome + new Vector3(0f, 8.9f, .8f), new(.05f, .9f, 1.5f), Pine, 0f);
            m.Batch("Headquarters front and dome");
            Letter("MINISTRY OF NUTRITION", new(porch - .18f, 7.35f, Axis), -90f, .115f, Pine);
            Letter("STAFF ENTRANCE. WIPE YOUR FEET.\nEMPTY YOUR POCKETS.", new(BackX, 2.95f, HqSouth - .05f), 0f, .02f, Ink);
            m.StreetLight(new(porch + .6f, 4.6f, Axis - 5f));
            m.StreetLight(new(porch + .6f, 4.6f, Axis + 5f));
        }

        void Window(Vector3 at, float yaw)
        {
            m.Space(at, yaw);
            m.Box(new(0f, 0f, 0f), new(1.5f, 2.1f, .1f), Stone, .02f);
            m.Box(new(0f, 0f, .05f), new(1.2f, 1.8f, .06f), Glass, 0f);
            m.Box(new(0f, 0f, .09f), new(.07f, 1.8f, .04f), Pine, 0f);
            m.Box(new(0f, .2f, .09f), new(1.2f, .07f, .04f), Pine, 0f);
            m.Box(new(0f, -1.1f, .1f), new(1.7f, .14f, .3f), Pine, .02f);
            m.Space(Vector3.zero);
        }

        void Lobby()
        {
            float west = LobbyWest, east = HqEast - Thick;
            for (int i = 0; i < 6; i++)
            for (int j = 0; j < 16; j++)
                m.Box(new(west + .72f + i * 1.43f, .03f, LobbySouth + .75f + j * 1.5f), new(1.43f, .04f, 1.5f), (i + j) % 2 == 0 ? 0xe6dfc6 : 0x3b6b55, 0f);
            m.Box(new((west + east) / 2f, .06f, Axis), new(east - west, .02f, 2.4f), 0x9c2f35, 0f);
            // Panelling, and portraits of him doing things he has never done.
            foreach (int s in Sides)
            {
                float z = s < 0 ? LobbySouth + .03f : LobbyNorth - .03f;
                if (s < 0) m.Box(new((west + east) / 2f, .6f, z), new(east - west, 1.2f, .06f), Pine, 0f);
                foreach (var (a, b) in new[] { (LobbySouth, Axis - 1.1f), (Axis + 1.1f, LobbyNorth) })
                    if (s < 0) m.Box(new(west + .03f, .6f, (a + b) / 2f), new(.06f, 1.2f, b - a), Pine, 0f);
            }
            Portrait(new(west + .05f, 2.4f, 117.6f), 90f, 0);
            Portrait(new(west + .05f, 2.4f, 121f), 90f, 1);
            Portrait(new(west + .05f, 2.4f, 129f), 90f, 2);
            Portrait(new(west + .05f, 2.4f, 132.4f), 90f, 3);
            m.Batch("Lobby");
            Letter("HARVESTING", new(west + .1f, 1.5f, 117.6f), -90f, .016f, Cream);
            Letter("BOXING A HAM", new(west + .1f, 1.5f, 121f), -90f, .016f, Cream);
            Letter("INVENTING WATER", new(west + .1f, 1.5f, 129f), -90f, .016f, Cream);
            Letter("NOT HUNGRY", new(west + .1f, 1.5f, 132.4f), -90f, .016f, Cream);
            Letter("STAFF ONLY", new(west + .04f, 3.2f, Axis), -90f, .035f, Ink);

            // Clerk Parsnip's window. The blind goes up as far as his conscience.
            var at = new Vector3(ParsnipPoint.x, 0f, LobbyNorth);
            Block(at + new Vector3(0f, .55f, -.3f), new(3.4f, 1.1f, .6f));
            m.Space(at);
            m.Box(new(0f, .52f, -.3f), new(3.4f, 1.04f, .56f), Wood, .03f);
            m.Box(new(0f, 1.08f, -.32f), new(3.6f, .08f, .7f), 0x5a3524, .02f);
            m.Box(new(0f, 1.85f, -.02f), new(2.2f, 1.5f, .08f), Pine, .02f);
            m.Box(new(0f, 1.8f, -.06f), new(1.9f, 1.26f, .04f), 0x1a2226, 0f);
            for (int i = 0; i < 8; i++)
                m.Box(new(0f, 2.4f - i * .115f, -.1f), new(1.9f, .1f, .03f), i % 2 == 0 ? 0xe3dabb : 0xd3c9a7, .008f, new(18f, 0f, 0f));
            // Ten fingertips and the top of a head.
            for (int i = 0; i < 8; i++)
                m.Oval(new(-.62f + i * .13f + (i > 3 ? .33f : 0f), 1.2f, -.1f), new(.045f, .05f, .07f), 0xf0c49c, 8);
            m.Oval(new(0f, 1.2f, .0f), new(.2f, .2f, .14f), 0xf0c49c, 14);
            m.Oval(new(0f, 1.36f, .0f), new(.22f, .07f, .12f), 0xd9d3c4, 12);
            m.Oval(new(1.2f, 1.17f, -.35f), new(.1f, .06f, .1f), Gold, 12);
            m.Batch("Clerk Parsnip's window");
            Letter("FORMS, STAMPS, SIGHS", at + new Vector3(0f, 2.86f, -.05f), 0f, .024f, Pine);
            Letter("BACK IN 5 YEARS", at + new Vector3(0f, .6f, -.6f), 0f, .02f, Cream);
            SewerFind.Add(model, "Clerk Parsnip's window", ParsnipPoint, new(2.4f, 1.6f, 1f), () => Progress.ProgressDirector.MinistryOpen,
                () => MinistryDirector.HasKey ? "Ring for Clerk Parsnip\nYou have his key already" : MinistryDirector.AfterHours ? "Ring for Clerk Parsnip\nGone home at curfew"
                    : $"Slide ${MinistryRules.KeyPrice} under the blind\nClerk Parsnip \"loses\" his key until tomorrow",
                () => MinistryDirector.Instance.RequestKey());

            // The queue. It is a permanent exhibit.
            for (int i = 0; i < 4; i++)
            {
                var p = new Vector3(-78.4f + i * 1.7f, 0f, 134.2f);
                m.Tube(Gold, .035f, p, p + Vector3.up);
                m.Oval(p + Vector3.up * 1.03f, Vector3.one * .07f, Gold, 10);
                m.Oval(p, new(.2f, .05f, .2f), Gold, 12);
                Block(p + Vector3.up * .5f, new(.2f, 1f, .2f));
                if (i < 3 && i != 1) m.Tube(0x9c2f35, .035f, p + Vector3.up * .95f, p + new Vector3(.45f, .74f, 0f), p + new Vector3(.85f, .68f, 0f), p + new Vector3(1.25f, .74f, 0f), p + new Vector3(1.7f, .95f, 0f));
            }
            // Today's menu, for a nation.
            m.Box(new(-75.7f, 2.4f, LobbySouth + .06f), new(4.4f, 2f, .1f), Pine, .03f);
            m.Box(new(-75.7f, 2.4f, LobbySouth + .1f), new(4.1f, 1.7f, .06f), 0x24332d, 0f);
            m.Batch("Lobby furniture");
            Letter("TODAY'S CALORIES\nBREAKFAST  12\nLUNCH  8\nDINNER  SEE LUNCH", new(-75.7f, 2.4f, LobbySouth + .15f), 180f, .03f, Cream);

            m.Space(BinPoint, 270f);
            CompostBins.Tub(m);
            m.Batch("Lobby compost bin");
            var bin = HidingSpot.Add(model, LobbyBin, BinPoint, 270f, new Vector3(0f, CompostBins.Size.y / 2f, 0f), CompostBins.Size, true);
            bin.SetLid(CompostBins.Lid(bin.transform, MeshAt));
            Letter("BIN FOR OPINIONS", new(-71.5f, 1.75f, BinPoint.z), 90f, .018f, Ink);

            CeilingLamp(new(-75.7f, 0f, 118.5f));
            CeilingLamp(new(-75.7f, 0f, 131.5f));
        }

        void CeilingLamp(Vector3 at)
        {
            m.Tube(Iron, .025f, at + Vector3.up * Ceiling, at + Vector3.up * 3.6f);
            m.Oval(at + Vector3.up * 3.5f, new(.45f, .16f, .45f), Gold, 16);
            m.Oval(at + Vector3.up * 3.42f, new(.36f, .14f, .36f), Cream, 16);
            m.Batch("Ceiling lamp");
            Lamp(at + Vector3.up * 3.1f, 13f, 7f, k_Warm);
        }

        /// <summary>The Minister in oils. <paramref name="yaw"/>: which way he looks.</summary>
        void Portrait(Vector3 at, float yaw, int what, float size = 1f)
        {
            m.Space(at, yaw);
            Vector3 P(float x, float y, float z) => new(x * size, y * size, z * size);
            m.Box(P(0f, 0f, 0f), P(1.3f, 1.6f, .08f), Gold, .02f);
            m.Box(P(0f, 0f, .03f), P(1.1f, 1.4f, .06f), what % 2 == 0 ? 0x7f9d8a : 0xb58a68, 0f);
            m.Oval(P(0f, -.52f, .07f), P(.42f, .3f, .03f), Pine, 18);
            m.Oval(P(0f, .02f, .08f), P(.2f, .26f, .03f), 0xf1b98c, 18);
            m.Box(P(0f, .27f, .09f), P(.62f, .05f, .04f), Ink, .01f);
            m.Box(P(0f, .46f, .09f), P(.36f, .36f, .04f), Ink, .02f);
            m.Oval(P(.14f, .5f, .115f), P(.05f, .13f, .01f), Leaf, 10, new(0f, 0f, -20f));
            foreach (int s in Sides)
            {
                m.Oval(P(s * .08f, .08f, .11f), P(.028f, .02f, .01f), Ink, 8);
                m.Oval(P(s * .08f, -.075f, .112f), P(.085f, .016f, .01f), 0x352530, 10, new(0f, 0f, s * 12f));
            }
            switch (what)
            {
                case 0: // a sheaf of something green
                    for (int i = -2; i <= 2; i++) m.Oval(P(.34f + i * .05f, -.22f, .11f), P(.03f, .24f, .012f), Leaf, 8, new(0f, 0f, -i * 12f));
                    break;
                case 1: // gloves, and the ham
                    m.Oval(P(-.3f, -.3f, .11f), P(.12f, .12f, .03f), Red, 12);
                    m.Oval(P(.36f, -.12f, .11f), P(.15f, .2f, .03f), 0xe2998b, 14);
                    break;
                case 2: // the water
                    m.Box(P(.34f, -.26f, .11f), P(.17f, .28f, .02f), 0xa9dbe6, .01f);
                    break;
                default: // an empty plate
                    m.Oval(P(0f, -.4f, .11f), P(.26f, .09f, .02f), Cream, 16);
                    break;
            }
            m.Space(Vector3.zero);
        }

        void Corridor()
        {
            float x = (LobbyWest - Inner + CorridorWest) / 2f;
            m.Box(new(x, .03f, (HqSouth + HqNorth) / 2f), new(LobbyWest - Inner - CorridorWest, .04f, HqNorth - HqSouth - Thick * 2f), 0x55796a, 0f);
            m.Box(new(x, .055f, (HqSouth + HqNorth) / 2f), new(1.5f, .02f, HqNorth - HqSouth - 1.4f), 0x9c2f35, 0f);
            // Filing cabinets along the lobby side. All of them are about hens.
            for (int i = 0; i < 9; i++)
            {
                float z = i < 5 ? 110.6f + i * 1.15f : 129.6f + (i - 5) * 1.15f;
                var p = new Vector3(LobbyWest - Inner - .32f, 0f, z);
                Block(p + Vector3.up * .7f, new(.6f, 1.4f, 1f));
                m.Box(p + Vector3.up * .7f, new(.58f, 1.4f, .96f), i % 2 == 0 ? 0x6c8577 : 0x627b6e, .02f);
                for (int k = 0; k < 3; k++)
                {
                    m.Box(p + new Vector3(-.3f, .28f + k * .44f, 0f), new(.03f, .38f, .86f), 0x86a090, .01f);
                    m.Box(p + new Vector3(-.33f, .34f + k * .44f, 0f), new(.03f, .05f, .22f), Gold, 0f);
                }
                if (i % 3 == 0)
                    m.Box(p + new Vector3(0f, 1.55f, .1f), new(.4f, .3f, .5f), 0xc9b98d, .02f, new(0f, 12f, 0f));
            }
            m.Batch("Corridor");
            Letter("THE HENS, A TO D", new(LobbyWest - Inner - .03f, 2.1f, 112.9f), 90f, .022f, Ink);
            Letter("THE HENS, E TO F", new(LobbyWest - Inner - .03f, 2.1f, 131.3f), 90f, .022f, Ink);
            Letter("MINISTER B. THYME\nKNOCK. THEN DON'T.", new(CorridorWest + .04f, 2.95f, Axis), -90f, .024f, Ink);
            Letter("YARD", new(BackX, 2.9f, HqSouth + Thick + .04f), 180f, .035f, Ink);
            CeilingLamp(new(x, 0f, 113f));
            CeilingLamp(new(x, 0f, 125f));
            CeilingLamp(new(x, 0f, 137f));
        }

        void Office()
        {
            float west = HqWest + Thick, east = CorridorWest - Inner;
            m.Box(new((west + east) / 2f, .03f, Axis), new(east - west, .04f, OfficeNorth - OfficeSouth), 0x6a4029, 0f);
            m.Oval(new(-88.4f, .05f, Axis), new(3.2f, .02f, 3.6f), 0x9c2f35, 28);
            m.Oval(new(-88.4f, .06f, Axis), new(2.7f, .02f, 3.1f), Pine, 28);
            // The desk: big enough to hide behind, which he does.
            Block(new(-89.8f, .5f, Axis), new(1.3f, 1f, 3f));
            m.Box(new(-89.8f, .48f, Axis), new(1.2f, .92f, 2.9f), 0x5a3524, .04f);
            m.Box(new(-89.8f, .97f, Axis), new(1.45f, .09f, 3.2f), Wood, .03f);
            foreach (int s in Sides)
                m.Box(new(-89.17f, .5f, Axis + s * .85f), new(.04f, .62f, 1f), 0x6a4029, .01f);
            m.Box(new(-89.17f, .5f, Axis), new(.05f, .3f, .4f), Gold, .02f);
            // Papers, the stamps, a lamp, and a fork he forgot to put away.
            for (int i = 0; i < 4; i++)
                m.Box(new(-89.6f, 1.03f + i * .012f, Axis - .3f), new(.42f, .012f, .6f), i % 2 == 0 ? Cream : 0xe9e2cc, 0f, new(0f, i * 9f - 12f, 0f));
            m.Box(new(-89.5f, 1.06f, Axis + .45f), new(.2f, .08f, .3f), 0x2a2f36, .01f);
            m.Tube(Wood, .04f, new Vector3(-89.5f, 1.08f, Axis + .45f), new Vector3(-89.5f, 1.24f, Axis + .45f));
            m.Oval(new(-89.5f, 1.27f, Axis + .45f), Vector3.one * .06f, Red, 12);
            m.Tube(Gold, .03f, new Vector3(-90f, 1f, Axis - 1.2f), new Vector3(-90f, 1.4f, Axis - 1.2f));
            m.Oval(new(-90f, 1.45f, Axis - 1.2f), new(.24f, .12f, .24f), Pine, 14);
            m.Oval(new(-89.9f, 1.03f, Axis + 1.1f), new(.22f, .025f, .22f), Cream, 18);
            m.Box(new(-89.88f, 1.06f, Axis + 1.1f), new(.05f, .04f, .22f), 0xf6edd8, .015f, new(0f, 30f, 0f)); // a bone
            m.Box(new(-89.9f, 1.03f, Axis + 1.42f), new(.24f, .015f, .03f), 0xd9dfe2, 0f);
            // His chair is higher than any other chair in the country.
            Block(new(-91.5f, 1f, Axis), new(.9f, 2f, 1.1f));
            m.Box(new(-91.5f, .62f, Axis), new(.8f, .18f, .9f), 0x9c2f35, .06f);
            m.Box(new(-91.9f, 1.5f, Axis), new(.16f, 1.8f, 1f), 0x9c2f35, .06f);
            foreach (int s in Sides) m.Oval(new(-91.9f, 2.45f, Axis + s * .4f), Vector3.one * .09f, Gold, 10);
            m.Tube(Iron, .07f, new Vector3(-91.5f, .05f, Axis), new Vector3(-91.5f, .55f, Axis));
            Portrait(new(west + .06f, 2.95f, Axis), 90f, 3, 1.5f);
            // The crew's file has its own cabinet.
            var file = new Vector3(FilePoint.x, 0f, OfficeSouth + .36f);
            Block(file + Vector3.up * .75f, new(1.3f, 1.5f, .6f));
            m.Box(file + Vector3.up * .7f, new(1.2f, 1.4f, .56f), 0x6c8577, .02f);
            for (int k = 0; k < 3; k++)
            {
                m.Box(file + new Vector3(0f, .28f + k * .44f, .29f), new(1.1f, .38f, .03f), 0x86a090, .01f);
                m.Box(file + new Vector3(0f, .34f + k * .44f, .32f), new(.26f, .05f, .03f), Gold, 0f);
            }
            m.Box(file + new Vector3(-.2f, 1.46f, 0f), new(.62f, .12f, .4f), 0x2a2f36, .02f); // the shredder on top
            m.Box(file + new Vector3(-.2f, 1.53f, 0f), new(.5f, .02f, .05f), Cream, 0f);
            // A pot plant. He talks to it. It has asked for a transfer.
            m.Tube(0xb0573a, .28f, new Vector3(-92.3f, 0f, 120f), new Vector3(-92.3f, .5f, 120f));
            for (int i = 0; i < 9; i++)
                m.Oval(new Vector3(-92.3f, .9f + i % 3 * .3f, 120f) + Quaternion.Euler(0f, i * 40f, 0f) * Vector3.forward * .32f, new(.1f, .36f, .2f), i % 2 == 0 ? Leaf : 0x5f9a4c, 10, new(24f, i * 40f, 0f));
            Block(new(-92.3f, .6f, 120f), new(.6f, 1.2f, .6f));
            m.Batch("The Minister's office");
            Letter("SUSPICIOUSLY STRONG PEOPLE", file + new Vector3(0f, 1.95f, -.32f), 180f, .02f, Cream);
            Letter("NO MEAT. NOT EVEN ONCE.", new(-87f, 2.9f, OfficeNorth - Inner / 2f - .03f), 0f, .024f, Cream);
            MinistryDoor.Add(model, MinistryDoorKind.Bookcase, 0f, 1.66f, 2.5f, MeshAt);

            SewerFind.Add(model, "The Minister's desk", DeskPoint + new Vector3(-.4f, .1f, 0f), new(1.5f, .9f, 2.6f), () => MinistryDirector.AfterHours,
                () => !MinistryDirector.DeskReady ? "Look for the stamps\nThey've locked them up after last time" : "Stamp REPEALED on the newest decree\nIn triplicate",
                () => MinistryDirector.Instance.RequestDesk());
            SewerFind.Add(model, "The crew's file", FilePoint + new Vector3(0f, .1f, .1f), new(1.4f, 1.5f, .8f), () => MinistryDirector.AfterHours,
                () => !MinistryDirector.FileReady ? "Read your new file\nTwo pages. One is a drawing" : "Shred the crew's file\nNo district heat, no case for a raid",
                () => MinistryDirector.Instance.RequestFile());
            Lamp(new(-88.6f, 3.2f, Axis), 11f, 6f, k_Warm);
        }

        void Freezer()
        {
            float west = HqWest + Thick, east = CorridorWest - Inner, south = OfficeNorth + Inner / 2f;
            const int ice = 0xdcebf0, frost = 0xc4dde6;
            m.Box(new((west + east) / 2f, .03f, (south + FreezerNorth) / 2f), new(east - west, .04f, FreezerNorth - south), 0xb7cdd6, 0f);
            // White tiles, and a strip of ice that has been there since the ban.
            for (int i = 0; i < 9; i++)
            for (int k = 0; k < 4; k++)
                m.Box(new(west + .5f + i * .98f, .55f + k * 1f, FreezerNorth - .02f), new(.94f, .96f, .04f), (i + k) % 2 == 0 ? ice : frost, 0f);
            for (int i = 0; i < 6; i++)
            for (int k = 0; k < 4; k++)
            {
                m.Box(new(west + .02f, .55f + k * 1f, south + .55f + i * 1.12f), new(.04f, .96f, 1.08f), (i + k) % 2 == 0 ? ice : frost, 0f);
                m.Box(new(east - .02f, .55f + k * 1f, south + .55f + i * 1.12f), new(.04f, .96f, 1.08f), (i + k) % 2 == 0 ? frost : ice, 0f);
            }
            m.Batch("Freezer tiles");
            // Two rails of sirloin.
            foreach (float z in new[] { 133f, 135.4f })
            {
                m.Tube(0x8f9ba1, .05f, new Vector3(west + .1f, 3.4f, z), new Vector3(east - .1f, 3.4f, z));
                for (int i = 0; i < 6; i++)
                {
                    float x = west + 1f + i * 1.25f;
                    m.Tube(0x8f9ba1, .02f, new Vector3(x, 3.4f, z), new Vector3(x, 3.05f, z));
                    m.Oval(new(x, 2.62f, z), new(.1f, .46f, .34f), 0xf3e2cc, 24);
                    m.Oval(new(x, 2.6f, z), new(.15f, .4f, .27f), i % 2 == 0 ? 0xb8332f : 0xa92c2c, 24);
                    m.Oval(new(x, 2.75f, z + .03f), new(.158f, .12f, .1f), 0xd9574c, 10);
                    m.Box(new(x, 2.42f, z), new(.29f, .06f, .22f), 0xfbf2dc, .02f);
                    m.Box(new(x, 2.54f, z - .03f), new(.31f, .24f, .05f), 0xfbf2dc, .02f);
                }
            }
            // Shelves of the same, with labels in case anyone looks.
            Block(new(east - .35f, 1f, 134.6f), new(.7f, 2f, 5f));
            for (int row = 0; row < 3; row++)
            {
                float y = .4f + row * .7f;
                m.Box(new(east - .35f, y, 134.6f), new(.66f, .05f, 5f), 0xaebac0, .01f);
                for (int i = 0; i < 7; i++)
                {
                    var p = new Vector3(east - .36f, y + .09f, 132.6f + i * .66f);
                    m.Box(p, new(.46f, .05f, .5f), Cream, .02f);
                    m.Oval(p + Vector3.up * .06f, new(.17f, .05f, .2f), i % 2 == 0 ? 0xb8332f : 0xc23f38, 12);
                }
            }
            foreach (float z in new[] { 132.2f, 137f })
                m.Box(new(east - .35f, 1f, z), new(.66f, 2f, .06f), 0x8f9ba1, 0f);
            // Icicles, and frost in the corners.
            for (int i = 0; i < 16; i++)
                m.Tube(ice, .035f, new Vector3(west + .4f + i * .52f, Ceiling, south + .5f + i * 7 % 5 * 1.25f), new Vector3(west + .4f + i * .52f, Ceiling - .25f - i % 3 * .13f, south + .5f + i * 7 % 5 * 1.25f));
            // The partitions are thin: the frost stays on this side of them.
            foreach (var p in new[] { new Vector3(west, 0f, FreezerNorth), new Vector3(east - .7f, 0f, FreezerNorth), new Vector3(west, 0f, south + .6f) })
                m.Oval(p, new(.8f, .3f, .7f), 0xf2f8fa, 14);
            m.Batch("The Minister's freezer");
            Letter("EMERGENCY SALAD", new(-88.6f, 1.7f, FreezerNorth - .06f), 0f, .036f, 0x9c2f35);
            Lamp(new(-88.6f, 3f, 134.4f), 9f, 6f, k_Cold);
        }
    }
}
