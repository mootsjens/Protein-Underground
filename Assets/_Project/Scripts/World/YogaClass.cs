using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using UnityEngine;

namespace ProteinUnderground.World
{
    /// <summary>
    /// Mandatory Mindfulness on Willow Green, at the times on the sign unless it rains (<see cref="YogaRules"/>). An instructor and five citizens walk in
    /// with a rolled-up mat, unroll it, change pose together and carry it home again. The instructor also brings three spare mats
    /// to hide on. The people are scenery that follows the game clock, so every PC sees the same.
    /// </summary>
    public sealed class YogaClass : GeneratedModel
    {
        const int Cream = 0xFFF0CA, Pine = 0x275451, Teacher = 8;
        const float Head = 0.9f, Width = 0.72f;
        static readonly int[] s_Mats = { 0x4E957F, 0xEDA739, 0xB15977, 0x439FAE };
        const string RelaxLine = "RELAX. THAT'S AN ORDER.";
        static readonly Color s_Ink = new(.015f, .07f, .065f), s_Warning = new(.65f, .06f, .03f);
        static readonly Vector3 s_TeacherMat = new(-4.45f, 0f, 2.35f);

        public Material characters, lettering;

        [Tooltip("The way home from the middle of the class: through the gate, over the pavement and the zebra crossing. The heights are "
                 + "the kerbs.")]
        public Vector3[] wayHome = { new(8.3f, 0f, 0f), new(8.6f, 0.038f, 0f), new(10.9f, 0.038f, 0f), new(11.1f, -0.01f, 0f),
            new(18.9f, -0.01f, 0f), new(19.1f, 0.03f, 0f), new(20.8f, 0.03f, 0f) };

        [Tooltip("Just inside the front doors across the street, where people come from and disappear again.")]
        public Vector3[] homes = { new(26.15f, 0.03f, -4.75f), new(26.15f, 0.03f, 14.25f), new(26.15f, 0.03f, -14.25f) };

        sealed class Attendee
        {
            public ModularNpc Npc;
            public CapsuleCollider Body;
            public Vector3[] Way;    // from the mat to home
            public float Yaw;
            public int Order;
            public string Carries;
            public readonly List<Mat> Mats = new();
        }

        sealed class Mat
        {
            public Transform Root, Flat, Roll;
            public HidingSpot Spot;
        }

        readonly List<Attendee> people = new();
        TextMesh week, notice;
        int signDay = int.MinValue;

        protected override string[] PlaceholderNames => System.Array.Empty<string>();
        public void Rebuild() => RebuildModel();

        /// <summary>Two columns and four rows on the grass, with both park paths free between them. Everybody faces the instructor in the west.</summary>
        public static Vector3 MatAt(int index) => new(index % 2 == 0 ? -2.55f : 2.5f, 0f, new[] { -3.17f, -1.65f, 1.65f, 3.17f }[index / 2]);
        static bool IsFree(int index) => index is 1 or 4 or 7;
        public const int People = 6;

        /// <summary>The longest walk anybody has, from the way home (in metres).</summary>
        public float LongestWalk()
        {
            var longest = 0f;
            foreach (var home in homes)
            {
                longest = Mathf.Max(longest, Metres(Way(s_TeacherMat, true, home)));
                for (var i = 0; i < 8; i++)
                    longest = Mathf.Max(longest, Metres(Way(MatAt(i), false, home)));
            }
            return longest;
        }

        protected override void Sculpt()
        {
            people.Clear();
            signDay = int.MinValue;
            var teacher = Person("Instructor Serenity", s_TeacherMat, 90f, Teacher, 0);
            var colours = $"{0xC0573B:X6}";
            teacher.Mats.Add(Unrolled(s_TeacherMat, 0xC0573B));
            var spare = 0;
            for (var i = 0; i < 8; i++)
            {
                var at = MatAt(i);
                var colour = s_Mats[i % s_Mats.Length];
                var mat = Unrolled(at, colour);
                if (IsFree(i))
                {
                    mat.Spot = HidingSpot.Add(model, HideRules.FirstMat + spare++, at, 270f, new Vector3(0f, 0.5f, 0f), new Vector3(0.8f, 1f, 1.8f), false);
                    mat.Spot.SetOpen(false);
                    teacher.Mats.Add(mat);
                    colours += $",{colour:X6}";
                    continue;
                }
                var citizen = Person($"Mindful citizen {i + 1}", at, 270f, i, people.Count);
                citizen.Mats.Add(mat);
                citizen.Carries = Player.HandProp.YogaMat + $"{colour:X6}";
            }
            teacher.Carries = Player.HandProp.YogaMat + colours;
            Sign();
            m.Batch("Class sign");
        }

        /// <summary>A flat part that grows from the head end, with the rest of the roll in front of it.</summary>
        Mat Unrolled(Vector3 at, int colour)
        {
            var mat = new Mat { Root = Child(model, "Yoga mat", at) };
            mat.Flat = Child(mat.Root, "Flat", new Vector3(Head, 0.035f, 0f));
            var flat = MeshAt(mat.Flat);
            flat.Box(new(-Head, 0f, 0f), new(Head * 2f, 0.025f, Width), colour, 0.01f);
            flat.Batch("Mat");
            flat.Finish();
            mat.Roll = Child(mat.Root, "Roll", Vector3.zero);
            var roll = MeshAt(mat.Roll);
            roll.Tube(colour, 0.1f, new(0f, 0f, -Width * 0.5f), new(0f, 0f, Width * 0.5f));
            roll.Batch("Rolled end");
            roll.Finish();
            mat.Root.gameObject.SetActive(false);
            return mat;
        }

        static Transform Child(Transform parent, string label, Vector3 at)
        {
            var child = new GameObject(label) { hideFlags = HideFlags.DontSave }.transform;
            child.SetParent(parent, false);
            child.localPosition = at;
            return child;
        }

        static void RollOut(Mat mat, float share)
        {
            var show = share > 0f;
            if (mat.Root.gameObject.activeSelf != show)
                mat.Root.gameObject.SetActive(show);
            if (!show)
                return;
            mat.Flat.localScale = new Vector3(Mathf.Max(0.001f, share), 1f, 1f);
            var size = Mathf.Lerp(1f, 0.4f, share);
            mat.Roll.localScale = new Vector3(size, size, 1f);
            mat.Roll.localPosition = new Vector3(Head - 2f * Head * share, 0.03f + 0.1f * size, 0f);
        }

        /// <summary>Off the mat, down the middle of the class to the path, and home. The instructor stands in front of the mats.</summary>
        Vector3[] Way(Vector3 mat, bool teacher, Vector3 home)
        {
            var way = new List<Vector3> { mat };
            if (!teacher)
                way.Add(new Vector3(0f, 0f, mat.z));
            way.Add(new Vector3(teacher ? mat.x : 0f, 0f, 0f));
            way.AddRange(wayHome);
            way.Add(home + Vector3.left * 1.3f); // straight at the door
            way.Add(home);
            return way.ToArray();
        }

        static float Metres(Vector3[] way)
        {
            var metres = 0f;
            for (var i = 1; i < way.Length; i++)
                metres += Vector3.Distance(way[i - 1], way[i]);
            return metres;
        }

        /// <summary>The point this far along the way. False when that's past the end.</summary>
        static bool Along(Vector3[] way, float metres, out Vector3 point)
        {
            for (var i = 1; i < way.Length; i++)
            {
                var step = Vector3.Distance(way[i - 1], way[i]);
                if (metres <= step)
                {
                    point = Vector3.Lerp(way[i - 1], way[i], step > 0f ? metres / step : 0f);
                    return true;
                }
                metres -= step;
            }
            point = way[^1];
            return false;
        }

        Attendee Person(string label, Vector3 at, float yaw, int index, int order)
        {
            var go = new GameObject(label) { hideFlags = HideFlags.DontSave };
            go.SetActive(false);
            go.transform.SetParent(model, false);
            var body = go.AddComponent<CapsuleCollider>();
            body.center = Vector3.up * 0.9f;
            body.height = 1.8f;
            body.radius = 0.3f;
            var npc = go.AddComponent<ModularNpc>();
            var look = NpcAppearance.Default;
            var teacher = index == Teacher;
            look.skin = (NpcAppearance.Skin)(index % 4);
            look.eyes = (NpcAppearance.Eyes)(index * 3 % 4);
            look.hair = teacher ? NpcAppearance.Hair.TopKnot : (NpcAppearance.Hair)(index * 5 % 7);
            look.hairColour = index % 3 == 0 ? new Color(.62f, .33f, .13f) : index % 3 == 1 ? new Color(.19f, .095f, .065f) : new Color(.72f, .7f, .66f);
            look.facialHair = index % 4 == 2 ? NpcAppearance.Beard.FullBeard : NpcAppearance.Beard.CleanShaven;
            look.clothes = index % 2 == 0 ? NpcAppearance.Outfit.Tank : NpcAppearance.Outfit.Tee;
            look.hat = index % 2 == 0 ? NpcAppearance.Hat.Headband : NpcAppearance.Hat.None;
            look.shirt = teacher ? new Color(.95f, .9f, .74f) : Color.HSVToRGB(Mathf.Repeat(.13f + index * .19f, 1f), .5f, .78f);
            look.trousers = Color.HSVToRGB(Mathf.Repeat(.5f + index * .11f, 1f), .35f, .42f);
            npc.appearance = look;
            npc.muscle = teacher ? 12 : 4 + index * 3;
            npc.height = .93f + .02f * (index * 3 % 7);
            npc.characterMaterial = characters;
            var person = new Attendee { Npc = npc, Body = body, Way = Way(at, teacher, homes[order % homes.Length]), Yaw = yaw, Order = order };
            people.Add(person);
            return person;
        }

        /// <summary>A small notice board with the week's times.</summary>
        void Sign()
        {
            m.Space(new(-5.15f, 0f, -1.9f), 90f);
            foreach (var s in new[] { -1, 1 })
                m.Box(new(s * 0.72f, 0.95f, 0f), new(0.08f, 1.9f, 0.08f), Pine);
            m.Box(new(0f, 1.25f, 0f), new(1.36f, 1.2f, 0.06f), Cream, 0.03f);
            m.Box(new(0f, 1.91f, 0f), new(1.62f, 0.09f, 0.14f), Pine, 0.02f);
            m.Space(Vector3.zero);
            Text("Class name", 1.72f, 0.0125f, "MANDATORY MINDFULNESS");
            week = Text("Class times", 1.26f, 0.0128f, string.Join("\n", YogaRules.Timetable()));
            notice = Text("Rain notice", 0.77f, 0.0125f, RelaxLine);
        }

        TextMesh Text(string label, float height, float size, string text)
        {
            var go = new GameObject(label) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(model, false);
            // TextMesh reads from its -Z side, and the class stands to the east of it.
            go.transform.localPosition = new Vector3(-5.1f, height, -1.9f);
            go.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            var mesh = go.AddComponent<TextMesh>();
            mesh.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            mesh.fontSize = 64;
            mesh.fontStyle = FontStyle.Bold;
            mesh.characterSize = size;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.richText = true;
            mesh.color = s_Ink;
            mesh.text = text;
            go.GetComponent<MeshRenderer>().sharedMaterial = lettering ? lettering : mesh.font.material;
            return mesh;
        }

        /// <summary>Today stands out, and a rained-off class is announced at the bottom.</summary>
        void WriteSign(int today)
        {
            signDay = today;
            var lines = YogaRules.Timetable();
            var index = GameClock.WeekdayIndex(today);
            lines[index] = $"<color=#600904>{lines[index]}</color>";
            week.text = string.Join("\n", lines);
            var rain = YogaRules.RainNotice(today);
            notice.text = rain ?? RelaxLine;
            notice.color = rain != null ? s_Warning : s_Ink;
        }

        void Update()
        {
            if (!Application.isPlaying || !model)
                return;
            var state = GameState.Instance;
            var playing = state != null && state.IsSpawned;
            var now = playing ? state.Now : 0;
            var today = Mathf.FloorToInt((float)now);
            if (playing && today != signDay && week && notice)
                WriteSign(today);
            var hours = 0.0;
            var there = playing && YogaRules.TryGetClass(now, out hours);
            var on = there && YogaRules.IsOn(now);
            foreach (var person in people)
                Follow(person, there, on, hours);
        }

        static void Follow(Attendee person, bool there, bool on, double hours)
        {
            var away = 0f;
            var rolledOut = 0f;
            if (there)
                YogaRules.Attendee(hours, person.Order, People, out away, out rolledOut);
            foreach (var mat in person.Mats)
            {
                RollOut(mat, rolledOut);
                if (mat.Spot)
                    mat.Spot.SetOpen(on);
            }
            var point = Vector3.zero;
            var show = there && Along(person.Way, away, out point);
            var npc = person.Npc;
            if (!npc)
                return;
            var body = npc.transform;
            if (show)
            {
                var walking = away > 0f;
                var goal = Quaternion.Euler(0f, person.Yaw, 0f);
                if (walking)
                {
                    // Look a little ahead, so corners aren't sharp.
                    var coming = hours < 0;
                    Along(person.Way, Mathf.Max(0f, away + (coming ? -0.4f : 0.4f)), out var ahead);
                    var way = ahead - point;
                    way.y = 0f;
                    goal = way.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(way) : body.localRotation;
                }
                body.localPosition = point + Vector3.up * 0.05f;
                body.localRotation = npc.gameObject.activeSelf
                    ? Quaternion.RotateTowards(body.localRotation, goal, Time.deltaTime * 260f) : goal;
                // They can't push you, so they walk through you instead of trapping you against something.
                person.Body.isTrigger = walking;
            }
            if (npc.gameObject.activeSelf != show)
                npc.gameObject.SetActive(show);
            if (!show)
                return;
            npc.Carries = rolledOut <= 0f ? person.Carries : null;
            npc.YogaPose = on ? HideRules.PoseOf(HeatDirector.YogaBeat)
                : rolledOut > 0f && rolledOut < 1f ? Player.CharacterModel.BendDown : -1;
        }
    }
}
