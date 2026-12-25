using ProteinUnderground.Player;
using ProteinUnderground.Progress;
using ProteinUnderground.Regime;
using UnityEngine;
using UnityEngine.AI;

namespace ProteinUnderground.World
{
    /// <summary>
    /// The crew in bronze on Willow Green, one boot on a broccoli. It stands on the grass between the bandstand, the garden path and the
    /// north path, and only once the crew has bought it (<see cref="UpgradeEffect.CrewStatue"/>). The plinth carries the crew's brand.
    /// </summary>
    public sealed class CrewStatue : GeneratedModel
    {
        const int Bronze = 0xC98A3A, Shade = 0x8F5B26, Shine = 0xE8B45E, Stone = 0xB9AE98, Base = 0x8D8578, Plate = 0x275451,
            Trunks = 0x2F7A63, Floret = 0x4F8F3A, Stem = 0x9CC46A, Globe = 0xFFE3A0;
        /// <summary>On the green (its origin is the middle), and which way it flexes: towards the gate.</summary>
        public static readonly Vector3 Spot = new(3.72f, 0f, 15.42f);
        public const float Yaw = 152f, Half = .86f, Top = 1.16f;

        Material lettering;
        TextMesh title;
        float nextLook;

        public static CrewStatue Instance { get; private set; }
        /// <summary>The crew has bought it and it's standing there.</summary>
        public bool IsUp => model && model.gameObject.activeSelf;
        protected override string[] PlaceholderNames => System.Array.Empty<string>();

        internal static void Add(Transform green, Material lettering)
        {
            var go = new GameObject("Crew statue") { hideFlags = HideFlags.DontSave };
            go.SetActive(false);
            go.transform.SetParent(green, false);
            go.transform.SetLocalPositionAndRotation(Spot, Quaternion.Euler(0f, Yaw, 0f));
            go.AddComponent<CrewStatue>().lettering = lettering;
            go.SetActive(true);
        }

        protected override void Sculpt()
        {
            Instance = this;
            m.WindowGlass(Globe, 0);
            Plinth();
            m.Batch("Plinth");
            Body();
            m.Batch("Bronze");
            title = Sign("Name", new(0f, .7f, .755f), .03f);
            Sign("Motto", new(0f, .47f, .755f), .0135f).text = "BUILT ON GAINS\nSTILL NOT SORRY";

            var box = model.gameObject.AddComponent<BoxCollider>();
            box.center = new(0f, 2.2f, 0f);
            box.size = new(Half * 2f, 4.4f, Half * 2f);
            var obstacle = model.gameObject.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = new(0f, .6f, 0f);
            obstacle.size = new(Half * 2f, 1.4f, Half * 2f);
            obstacle.carving = true;
            model.gameObject.SetActive(false);
        }

        void Update()
        {
            if (!model || Time.time < nextLook)
                return;
            nextLook = Time.time + .5f;
            var bought = ProgressDirector.Has(UpgradeEffect.CrewStatue);
            // Not on top of the player who is buying it.
            var local = FirstPersonController.Local;
            if (bought != IsUp && !(bought && local && Vector3.Distance(local.transform.position, transform.position) < 2f))
                model.gameObject.SetActive(bought);
            if (!bought)
                return;
            var name = LateGameRules.StatueName(RegimeDirector.CrewBrand());
            if (title.text == name)
                return;
            title.text = name;
            title.characterSize = LateGameRules.StatueLetters(name);
        }

        void Plinth()
        {
            m.Box(new(0f, .11f, 0f), new(Half * 2f, .22f, Half * 2f), Base, .03f);
            m.Box(new(0f, .62f, 0f), new(1.44f, .82f, 1.44f), Stone, .03f);
            m.Box(new(0f, 1.09f, 0f), new(1.6f, .14f, 1.6f), Base, .04f);
            m.Box(new(0f, .61f, .725f), new(1.28f, .56f, .05f), Plate, .015f);
            foreach (var side in new[] { -1, 1 })
            {
                m.Oval(new(.76f * side, .28f, .76f), Vector3.one * .085f, Globe, 12);
                m.Oval(new(.78f * side, 1.22f, -.7f), Vector3.one * .1f, Shine, 12);
            }
            m.StreetLight(new(0f, 1.5f, 1.9f));
        }

        // The left side is -x. Everything is in metres above the ground, on the plinth.
        void Body()
        {
            const float y = Top;
            // The left boot on the ground, the right one on a broccoli.
            Leg(new(-.36f, y + .12f, .05f), new(-.35f, y + .72f, .12f), new(-.2f, y + 1.32f, 0f));
            Leg(new(.38f, y + .46f, .34f), new(.4f, y + 1.02f, .42f), new(.2f, y + 1.32f, .02f));
            m.Tube(Stem, .09f, new(.38f, y, .3f), new(.38f, y + .2f, .32f));
            for (var i = 0; i < 9; i++)
            {
                var a = i * 40f * Mathf.Deg2Rad;
                m.Oval(new(.38f + Mathf.Sin(a) * .16f, y + .24f + .04f * (i % 2), .33f + Mathf.Cos(a) * .16f), Vector3.one * (.1f + .02f * (i % 3)), Floret, 10);
            }

            m.Oval(new(0f, y + 1.36f, 0f), new(.33f, .24f, .25f), Trunks, 16);
            m.Profile(Bronze, 180f, (y + 1.38f, .3f, .22f, 0f), (y + 1.56f, .27f, .2f, .01f), (y + 1.8f, .36f, .25f, .01f), (y + 2.06f, .5f, .3f, 0f),
                (y + 2.24f, .5f, .28f, -.01f), (y + 2.4f, .3f, .2f, -.02f), (y + 2.46f, .1f, .1f, -.02f));
            m.Box(new(0f, y + 1.44f, .02f), new(.62f, .07f, .47f), Shine, .03f);
            // A six-pack is six; this is art, so it has eight.
            for (var row = 0; row < 4; row++)
                foreach (var side in new[] { -1, 1 })
                    m.Oval(new(.085f * side, y + 1.53f + .105f * row, .2f + .016f * row), new(.078f, .05f, .04f), row % 2 == 0 ? Bronze : Shine, 10);
            foreach (var side in new[] { -1, 1 })
            {
                m.Oval(new(.21f * side, y + 2.1f, .215f), new(.235f, .165f, .13f), Bronze, 16, new(0f, 12f * side, -6f * side));
                m.Oval(new(.3f * side, y + 2.05f, .32f), new(.026f, .026f, .02f), Shade, 8);
                m.Oval(new(.2f * side, y + 2.4f, -.04f), new(.24f, .13f, .15f), Bronze, 12, new(0f, 0f, -24f * side));
                m.Oval(new(.56f * side, y + 2.27f, -.01f), new(.215f, .2f, .2f), Shine, 14);
                // Double biceps: out from the shoulder, up from the elbow, the fists by the ears.
                Vector3 shoulder = new(.6f * side, y + 2.25f, 0f), elbow = new(1.06f * side, y + 2.36f, .02f), fist = new(.86f * side, y + 2.86f, .06f);
                m.Tube(Bronze, .13f, shoulder, elbow);
                m.Oval(new(.84f * side, y + 2.45f, .02f), new(.2f, .185f, .16f), Shine, 14, new(0f, 0f, 12f * side));
                m.Oval(new(.83f * side, y + 2.21f, 0f), new(.2f, .12f, .14f), Bronze, 12, new(0f, 0f, 12f * side));
                m.Oval(elbow, Vector3.one * .115f, Bronze, 12);
                m.Tube(Bronze, .095f, elbow, fist);
                m.Oval(Vector3.Lerp(elbow, fist, .35f), new(.13f, .2f, .13f), Bronze, 12, new(0f, 0f, 22f * side));
                m.Box(fist + new Vector3(-.02f * side, .07f, .02f), new(.2f, .19f, .2f), Bronze, .06f);
                for (var i = 0; i < 4; i++)
                    m.Box(fist + new Vector3((-.095f + i * .05f) * side, .075f, .125f), new(.042f, .13f, .05f), Shade, .015f);
            }

            // A very small head, for a very good reason.
            m.Tube(Bronze, .13f, new(0f, y + 2.4f, -.02f), new(0f, y + 2.6f, 0f));
            m.Oval(new(0f, y + 2.76f, .02f), new(.145f, .18f, .16f), Bronze, 16);
            m.Box(new(0f, y + 2.655f, .07f), new(.22f, .11f, .19f), Bronze, .045f);
            m.Box(new(0f, y + 2.67f, .17f), new(.12f, .03f, .02f), Shine, .006f);
            m.Oval(new(0f, y + 2.745f, .185f), new(.026f, .042f, .032f), Shine, 8);
            m.Oval(new(0f, y + 2.86f, 0f), new(.152f, .1f, .165f), Shade, 14);
            foreach (var side in new[] { -1, 1 })
            {
                m.Oval(new(.055f * side, y + 2.785f, .165f), new(.022f, .016f, .012f), Shade, 8);
                m.Box(new(.055f * side, y + 2.82f, .172f), new(.075f, .02f, .02f), Shade, .006f, new(0f, 0f, -10f * side));
                m.Oval(new(.147f * side, y + 2.755f, .01f), new(.022f, .04f, .03f), Bronze, 8);
            }
        }

        void Leg(Vector3 ankle, Vector3 knee, Vector3 hip)
        {
            m.Box(ankle + new Vector3(0f, -.045f, .08f), new(.2f, .15f, .4f), Shade, .05f);
            m.Tube(Bronze, .085f, ankle, knee);
            m.Oval(Vector3.Lerp(ankle, knee, .62f) + Vector3.back * .05f, new(.13f, .2f, .14f), Shine, 14);
            m.Oval(knee, Vector3.one * .11f, Bronze, 12);
            m.Tube(Bronze, .15f, knee, hip);
            m.Oval(Vector3.Lerp(knee, hip, .5f) + Vector3.forward * .04f, new(.2f, .3f, .2f), Bronze, 16);
        }

        // TextMesh reads from its -Z side, and the front of the plinth is +Z.
        TextMesh Sign(string label, Vector3 position, float size)
        {
            var go = new GameObject(label) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(model, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var text = go.AddComponent<TextMesh>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 64;
            text.fontStyle = FontStyle.Bold;
            text.characterSize = size;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = new Color(1f, .9f, .6f);
            go.GetComponent<MeshRenderer>().sharedMaterial = lettering ? lettering : text.font.material;
            return text;
        }
    }
}
