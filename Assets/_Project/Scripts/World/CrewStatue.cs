using ProteinUnderground.Player;
using ProteinUnderground.Progress;
using ProteinUnderground.Regime;
using UnityEngine;
using UnityEngine.AI;

namespace ProteinUnderground.World
{
    /// <summary>
    /// The crew in bronze, showing both biceps, once they have bought it (<see cref="UpgradeEffect.CrewStatue"/>). It starts on the grass
    /// of Willow Green and stands wherever the crew has moved it since (<see cref="StatueSpots"/>). The plinth carries the crew's brand.
    /// </summary>
    public sealed class CrewStatue : GeneratedModel
    {
        const int Bronze = 0xC9823A, Shade = 0x8F5B26, Shine = 0xE8B45E, Stone = 0xB9AE98, Base = 0x8D8578, Plate = 0x275451,
            Trunks = 0x2F7A63, Globe = 0xFFE3A0;
        /// <summary>On Willow Green (its origin is the middle), and which way it flexes there: towards the gate.</summary>
        public static readonly Vector3 Spot = new(3.72f, 0f, 15.42f);
        public const float Yaw = 152f, Half = .86f, Top = 1.16f;

        Material lettering;
        TextMesh title;
        float nextLook;
        int spot;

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
            var wanted = ProgressDirector.StatueSpot;
            // Not on top of a player: it waits until they step aside.
            var local = FirstPersonController.Local;
            if ((bought != IsUp || wanted != spot) && !(bought && local && Vector3.Distance(local.transform.position, StatueSpots.All[wanted].Position) < 2f))
            {
                spot = wanted;
                transform.SetPositionAndRotation(StatueSpots.All[spot].Position, Quaternion.Euler(0f, StatueSpots.All[spot].Yaw, 0f));
                model.gameObject.SetActive(bought);
            }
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

        // One continuous body, sculpted outside Unity (Tools/ArtPipeline/statue): bronze skin, green trunks, dark hair and waistband.
        void Body()
        {
            var mesh = Resources.Load<Mesh>("CrewStatue");
            if (!mesh)
                return;
            var go = new GameObject("Bodybuilder") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(model, false);
            go.transform.localPosition = new(0f, Top, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = new[] { Metal("Bronze", Bronze), Metal("Patina", Trunks), Metal("Dark bronze", Shade) };
        }

        Material Metal(string label, int rgb)
        {
            var material = Keep(new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = label, hideFlags = HideFlags.DontSave });
            material.SetColor("_BaseColor", new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255));
            // Any less metallic and it looks like caramel by day.
            material.SetFloat("_Metallic", .85f);
            material.SetFloat("_Smoothness", .62f);
            return material;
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
