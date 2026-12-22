using System.Collections.Generic;
using ProteinUnderground.Law;
using UnityEngine;

namespace ProteinUnderground.World
{
    /// <summary>
    /// Mandatory Mindfulness on Willow Green: an instructor and five citizens who change pose together, and three free mats. The
    /// people are scenery and look the same on every PC. The class only runs in the daytime.
    /// </summary>
    public sealed class YogaClass : GeneratedModel
    {
        const int Cream = 0xFFF0CA, Pine = 0x275451;
        static readonly int[] s_Mats = { 0x4E957F, 0xEDA739, 0xB15977, 0x439FAE };

        public Material characters, lettering;

        readonly List<ModularNpc> people = new();
        GameObject group;

        protected override string[] PlaceholderNames => System.Array.Empty<string>();
        public void Rebuild() => RebuildModel();

        /// <summary>Two columns and four rows on the grass, with both park paths free between them. Everybody faces the instructor in the west.</summary>
        public static Vector3 MatAt(int index) => new(index % 2 == 0 ? -2.55f : 2.5f, 0f, new[] { -3.17f, -1.65f, 1.65f, 3.17f }[index / 2]);
        static bool IsFree(int index) => index is 1 or 4 or 7;

        protected override void Sculpt()
        {
            people.Clear();
            group = new GameObject("Class") { hideFlags = HideFlags.DontSave };
            group.transform.SetParent(model, false);
            var free = 0;
            for (var i = 0; i < 8; i++)
            {
                var at = MatAt(i);
                Mat(at, s_Mats[i % s_Mats.Length]);
                if (IsFree(i))
                    HidingSpot.Add(model, HideRules.FirstMat + free++, at, 270f, new Vector3(0f, 0.5f, 0f), new Vector3(0.8f, 1f, 1.8f), false);
                else
                    Person($"Mindful citizen {i + 1}", at, 270f, i);
            }
            Mat(new(-4.45f, 0f, 2.35f), 0xC0573B);
            Person("Instructor Serenity", new(-4.45f, 0f, 2.35f), 90f, 8);
            Sign();
            m.Batch("Yoga mats");
        }

        void Mat(Vector3 at, int colour)
        {
            m.Box(at + Vector3.up * 0.035f, new(1.8f, 0.025f, 0.72f), colour, 0.01f);
            m.Tube(colour, 0.045f, at + new Vector3(0.9f, 0.065f, -0.36f), at + new Vector3(0.9f, 0.065f, 0.36f));
        }

        void Person(string label, Vector3 at, float yaw, int index)
        {
            var go = new GameObject(label) { hideFlags = HideFlags.DontSave };
            go.SetActive(false);
            go.transform.SetParent(group.transform, false);
            go.transform.localPosition = at + Vector3.up * 0.05f;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var body = go.AddComponent<CapsuleCollider>();
            body.center = Vector3.up * 0.9f;
            body.height = 1.8f;
            body.radius = 0.3f;
            var npc = go.AddComponent<ModularNpc>();
            var look = NpcAppearance.Default;
            var teacher = index == 8;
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
            people.Add(npc);
            go.SetActive(true);
        }

        void Sign()
        {
            m.Space(new(-5.15f, 0f, -1.9f), 90f);
            foreach (var s in new[] { -1, 1 })
                m.Box(new(s * 0.62f, 0.7f, 0f), new(0.08f, 1.4f, 0.08f), Pine);
            m.Box(new(0f, 1.15f, 0f), new(1.6f, 0.82f, 0.07f), Cream, 0.03f);
            m.Space(Vector3.zero);
            var go = new GameObject("Class sign") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(model, false);
            // TextMesh reads from its -Z side, and the class stands to the east of it.
            go.transform.localPosition = new Vector3(-5.1f, 1.15f, -1.9f);
            go.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            var label = go.AddComponent<TextMesh>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 64;
            label.fontStyle = FontStyle.Bold;
            label.characterSize = .0145f;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = new Color(.015f, .07f, .065f);
            label.text = "MANDATORY\nMINDFULNESS\nRELAX.\nTHAT'S AN ORDER.";
            go.GetComponent<MeshRenderer>().sharedMaterial = lettering ? lettering : label.font.material;
        }

        void Update()
        {
            if (!Application.isPlaying || !group)
                return;
            // The menu has no clock yet: let them stretch.
            var on = Economy.GameState.Instance == null || !Economy.GameState.Instance.IsSpawned || HeatDirector.YogaClassOn;
            if (group.activeSelf != on)
                group.SetActive(on);
            if (!on)
                return;
            var pose = HideRules.PoseOf(HeatDirector.YogaBeat);
            foreach (var npc in people)
                if (npc)
                    npc.YogaPose = pose;
        }
    }
}
