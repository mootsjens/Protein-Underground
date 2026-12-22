using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.Heist
{
    /// <summary>
    /// The Ministry's Evidence Room: the back of the Detention Wing, south of the cell. Generated walls, racks, two doors and the vent.
    /// It stands in world space (its transform stays at the origin), and it brings its own colliders. The doors only block the way
    /// while the game runs, so the navmesh is baked through them; closed doors carve it.
    /// </summary>
    public sealed class EvidenceRoom : GeneratedModel
    {
        public Material lettering;

        // The Detention Wing's inside faces: west -55.6, south 33.4; the cell's bars run along z 43.
        const float West = -55.6f, East = -49.5f, South = 33.4f, North = 42.7f, Height = 4.5f, Thick = 0.2f;
        const float DoorHeight = 2.4f, DoorWidth = 1.5f, QuietZ = 38f, BackZ = 37f, VentX = -52.5f;
        public const float BackDoorZ = BackZ, BackDoorWidth = DoorWidth, BackDoorHeight = DoorHeight;

        public static readonly Vector3 VentPoint = new(VentX, 0.4f, North);
        /// <summary>Where you end up after crawling out of the cell.</summary>
        public static readonly Vector3 VentExit = new(VentX, 0.1f, 41.4f);
        public static readonly Vector3 CratesPoint = new(-50f, 0f, 35.4f);

        /// <summary>Dark lettering. Vertex colours aren't converted, so anything lighter than this reads as grey.</summary>
        internal static readonly Color Ink = new(0.008f, 0.012f, 0.01f);
        const int Wall = 0xB8DBB3, Trim = 0x3F6B4C, Steel = 0x5B6B74, Board = 0xC49A62, Dark = 0x26333A, Cream = 0xFFF1C7, Warning = 0xF2B632;

        protected override string[] PlaceholderNames => System.Array.Empty<string>();
        public void Rebuild() => RebuildModel();

        public static bool Contains(Vector3 position) => position.x > West && position.x < East && position.z > South && position.z < North
                                                         && position.y > -1f && position.y < Height;

        public static Vector3 DoorPoint(HeistDoorKind door) => door == HeistDoorKind.Quiet
            ? new Vector3(East + Thick * 0.5f, 0f, QuietZ) : new Vector3(West - 0.2f, 0f, BackZ);

        /// <summary>The middle of a shelf spot, at the height of its board, and the way it faces.</summary>
        static (Vector3 at, float yaw) Spot(int spot)
        {
            var level = spot % 2 == 0 ? 0.62f : 1.42f;
            var bay = spot / 2;
            return bay switch
            {
                0 => (new Vector3(-54.6f, level, South + 0.3f), 0f),
                1 => (new Vector3(-52.9f, level, South + 0.3f), 0f),
                2 => (new Vector3(-51.2f, level, South + 0.3f), 0f),
                3 => (new Vector3(West + 0.3f, level, 39.4f), 90f), // Big Ron's rack is bays 3 and 4
                4 => (new Vector3(West + 0.3f, level, 41.1f), 90f),
                _ => (new Vector3(East - 0.3f, level, 40.6f), -90f),
            };
        }

        public static Vector3 SpotPoint(int spot) => Spot(spot).at;

        protected override void Sculpt()
        {
            Walls();
            Racks();
            Dressing();
            Door(HeistDoorKind.Quiet, new Vector3(East + Thick * 0.5f, 0f, QuietZ), 90f);
            Door(HeistDoorKind.Back, new Vector3(West - 0.2f, 0f, BackZ), -90f);
            HeistVent.Add(model, VentPoint, MeshAt);
            EmptyCrateStack.Add(model, CratesPoint, MeshAt);
            Lamp();
        }

        void Solid(Vector3 centre, Vector3 size, string part)
        {
            var go = new GameObject(part) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(model, false);
            go.transform.localPosition = centre;
            go.AddComponent<BoxCollider>().size = size;
        }

        void WallBox(Vector3 min, Vector3 max)
        {
            m.Box((min + max) * 0.5f, max - min, Wall, 0f);
            Solid((min + max) * 0.5f, max - min, "Evidence room wall");
        }

        void Walls()
        {
            float east = East + Thick, half = DoorWidth * 0.5f;
            // Behind the bars of the cell. The vent's grate covers a painted hole, nobody walks through it.
            WallBox(new(West, 0f, North), new(east, Height, North + Thick));
            // To the lobby, around the quiet door.
            WallBox(new(East, 0f, South), new(east, Height, QuietZ - half));
            WallBox(new(East, 0f, QuietZ + half), new(east, Height, North));
            WallBox(new(East, DoorHeight, QuietZ - half), new(east, Height, QuietZ + half));
            // The building's west wall, now with a back door (the builder switches the plain one off).
            WallBox(new(-56f, 0f, 33f), new(West, Height, BackZ - half));
            WallBox(new(-56f, 0f, BackZ + half), new(West, Height, 49f));
            WallBox(new(-56f, DoorHeight, BackZ - half), new(West, Height, BackZ + half));
            // Skirting on the room's own walls.
            m.Box(new((West + East) * 0.5f, 0.12f, North - 0.02f), new(East - West, 0.24f, 0.05f), Trim, 0.01f);
            m.Box(new((West + East) * 0.5f, 2.72f, North - 0.02f), new(East - West, 0.12f, 0.05f), Trim, 0.01f);
            m.Batch("Evidence room walls");
        }

        void Racks()
        {
            for (var bay = 0; bay < HeistRules.Spots / 2; bay++)
            {
                var (at, yaw) = Spot(bay * 2);
                var foot = new Vector3(at.x, 0f, at.z);
                m.Space(foot, yaw);
                foreach (var x in new[] { -0.76f, 0.76f })
                foreach (var z in new[] { -0.24f, 0.24f })
                    m.Box(new(x, 1.1f, z), new(0.06f, 2.2f, 0.06f), Steel, 0.01f);
                foreach (var y in new[] { 0.6f, 1.4f, 2.18f })
                {
                    m.Box(new(0f, y, 0f), new(1.6f, 0.045f, 0.54f), Board, 0.01f);
                    m.Box(new(0f, y - 0.03f, 0.27f), new(1.6f, 0.09f, 0.03f), bay is 3 or 4 ? Warning : Steel, 0.008f);
                }
                // Old case files nobody will ever read.
                for (var i = 0; i < 7; i++)
                    m.Box(new(-0.66f + i * 0.21f, 2.36f, 0.02f), new(0.17f, 0.31f, 0.34f), i % 3 == 0 ? 0x9F4B3B : i % 3 == 1 ? 0x476C83 : 0xD8C48A, 0.012f, new(0f, i * 5 % 7 - 3, 0f));
                m.Batch("Evidence rack");
                Solid(foot + Vector3.up * 1.25f, yaw == 0f ? new Vector3(1.6f, 2.5f, 0.54f) : new Vector3(0.54f, 2.5f, 1.6f), "Evidence rack");
                for (var level = 0; level < 2; level++)
                    EvidenceShelf.Add(model, bay * 2 + level, Spot(bay * 2 + level).at, yaw, lettering);
            }
        }

        void Dressing()
        {
            // The sign over Ron's rack, and the ones on the doors.
            Letters("BIG RON", new Vector3(West + 0.06f, 2.98f, 40.25f), -90f, 0.055f, new Color(0.4f, 0.03f, 0.02f));
            Letters("(SEE ALSO: BASEMENT, ATTIC, CAR PARK)", new Vector3(West + 0.06f, 2.74f, 40.25f), -90f, 0.017f, Ink);
            Letters("DO NOT EAT\nTHE EVIDENCE\n(THIS MEANS YOU, GARY)", new Vector3(-54.3f, 3.35f, North - 0.02f), 0f, 0.03f, Ink);
            Letters("EVIDENCE ROOM\nSTAFF ONLY. NO SNACKING.", new Vector3(East + Thick + 0.02f, 2.95f, QuietZ), -90f, 0.026f, Ink);
            Letters("NOT A DOOR", new Vector3(-56.24f, 2.72f, BackZ), 90f, 0.03f, new Color(1f, 0.95f, 0.78f));
            m.Space(new Vector3(-52.6f, 0f, 37.6f), 12f);
            m.Box(new(0f, 0.008f, 0f), new(2.4f, 0.012f, 1.7f), 0x7E9A86, 0.004f);
            m.Batch("Evidence room mat");
        }

        void Letters(string text, Vector3 at, float yaw, float size, Color colour)
        {
            var go = new GameObject("Evidence room sign") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(model, false);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            SetUpText(go.AddComponent<TextMesh>(), text, size, colour, lettering);
        }

        internal static void SetUpText(TextMesh label, string text, float size, Color colour, Material lettering)
        {
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 64;
            label.fontStyle = FontStyle.Bold;
            label.characterSize = size;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = colour;
            label.text = text;
            label.GetComponent<MeshRenderer>().sharedMaterial = lettering ? lettering : label.font.material;
        }

        void Door(HeistDoorKind kind, Vector3 at, float yaw)
        {
            // The frame. Local z points at the side people come from.
            m.Space(at, yaw);
            foreach (var x in new[] { -DoorWidth * 0.5f, DoorWidth * 0.5f })
                m.Box(new(x, DoorHeight * 0.5f, 0f), new(0.1f, DoorHeight, kind == HeistDoorKind.Back ? 0.56f : 0.3f), Trim, 0.012f);
            m.Box(new(0f, DoorHeight, 0f), new(DoorWidth + 0.1f, 0.1f, kind == HeistDoorKind.Back ? 0.56f : 0.3f), Trim, 0.012f);
            m.Batch("Evidence room door frame");
            HeistDoor.Add(model, kind, at, yaw, DoorWidth - 0.1f, DoorHeight - 0.05f, MeshAt);
        }

        void Lamp()
        {
            var go = new GameObject("Evidence room lamp") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(model, false);
            go.transform.localPosition = new Vector3(-52.6f, 3.45f, 38f); // under the glass, so that is lit too
            var lamp = go.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = 8f;
            lamp.intensity = 4.5f;
            lamp.color = new Color(1f, 0.9f, 0.68f);
            lamp.shadows = LightShadows.None;
            m.Space(new Vector3(-52.6f, 0f, 38f));
            m.Box(new(0f, 4.1f, 0f), new(0.04f, 0.8f, 0.04f), Dark, 0f);
            m.Box(new(0f, 3.78f, 0f), new(0.7f, 0.1f, 0.7f), Dark, 0.03f);
            m.Box(new(0f, 3.72f, 0f), new(0.54f, 0.05f, 0.54f), Cream, 0.01f);
            m.Batch("Evidence room lamp");
        }
    }
}
