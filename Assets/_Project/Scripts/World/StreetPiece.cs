using System;
using ProteinUnderground.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProteinUnderground.World
{
    /// <summary>
    /// The look of things around town that you meet people at, pick things up from or buy things over. Colliders, triggers and
    /// scripts belong to the object it sits on; this only draws. Local +Z is the front unless a model says otherwise.
    /// </summary>
    [ExecuteAlways]
    public sealed partial class StreetPiece : GeneratedModel
    {
        // Saved as a number in the scene: only add at the end.
        public enum Kind { Vending, Laundry, BinAlley, Hive, Pollen, Locker, Creatine, Drain, Moss, Glint, ChemistCrate, LittleLibrary, OldBook, Tubs, Counter, SignBoard }
        public Kind kind;

        const int Ink = 0x202736, Night = 0x2C3440, Brass = 0xE8A443, Gold = 0xFFCE57, Cream = 0xFFF0CC, Paper = 0xF4E7C8;
        const int Coral = 0xE15137, Teal = 0x24898D, Chrome = 0xCBD6DA, Steel = 0x94A3AA, SteelDark = 0x65757E, Rust = 0x8E4F2F;
        const int Oak = 0xA85833, Walnut = 0x67332B, Pine = 0x24654D, Leaf = 0x5E9A4B, Lime = 0x93BF55, Straw = 0xE3C069;

        // The rough blocks this model replaces. They stay where they are, unseen.
        static readonly string[][] Blocks =
        {
            new[] { "Prop" }, new[] { "Prop" }, new[] { "Prop" },
            new[] { "Box", "Lid", "Entrance" }, new[] { "Pollen" },
            new[] { "Locker", "Door" }, new[] { "Crystal" },
            new[] { "Kerb", "Grate" }, new[] { "Moss" },
            Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(),
            new[] { "Tub" },
            new[] { "Counter", "CounterTop", "Stripe_0", "Stripe_1", "Stripe_2", "Stripe_3", "Stripe_4", "Till", "Pot", "Plant" },
            new[] { "Board", "Post" }
        };
        protected override string[] PlaceholderNames => Array.Empty<string>();

        public static StreetPiece Dress(GameObject on, Kind kind)
        {
            if (on.TryGetComponent<StreetPiece>(out var there)) return there;
            var active = on.activeSelf;
            on.SetActive(false);
            var piece = on.AddComponent<StreetPiece>();
            piece.kind = kind;
            on.SetActive(active);
            return piece;
        }

        /// <summary>For something that stands next to a person who already has a model of their own.</summary>
        public static StreetPiece DressBeside(Transform person, string name, Kind kind)
        {
            var there = person.Find(name);
            if (!there)
            {
                there = new GameObject(name).transform;
                there.SetParent(person, false);
            }
            return Dress(there.gameObject, kind);
        }

        protected override void Sculpt()
        {
            foreach (Transform child in kind is Kind.Tubs or Kind.Counter ? transform.parent : transform)
                if (child != model && Array.IndexOf(Blocks[(int)kind], child.name) >= 0 && child.TryGetComponent<MeshRenderer>(out var block))
                    HidePlaceholder(block);
            if (kind == Kind.Glint && TryGetComponent<MeshRenderer>(out var cube)) HidePlaceholder(cube);
            switch (kind)
            {
                case Kind.Vending: Vending(); break;
                case Kind.Laundry: Laundry(); break;
                case Kind.BinAlley: BinAlley(); break;
                case Kind.Hive: Hive(); break;
                case Kind.Pollen: Ware("bee_pollen", new(0, .872f, 0), 1.35f, 12); break;
                case Kind.Locker: Locker(); break;
                case Kind.Creatine: Ware("ancient_creatine", new(.03f, .468f, .0f), 1.6f, 172, 9); break;
                case Kind.Drain: Drain(); break;
                case Kind.Moss: Moss(); break;
                case Kind.Glint: Glint(); break;
                case Kind.ChemistCrate: ChemistCrate(); break;
                case Kind.LittleLibrary: LittleLibrary(); break;
                case Kind.OldBook: OldBook(); break;
                case Kind.Tubs: Tubs(); break;
                case Kind.Counter: Counter(); break;
                case Kind.SignBoard: SignBoard(); break;
            }
        }

        static void NoShadow(Transform part) => part.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

        Transform Glowing(string label, Color light)
        {
            var part = m.Batch(label, true);
            NoShadow(part);
            part.GetComponent<MeshRenderer>().sharedMaterial.SetColor("_EmissionColor", light);
            return part;
        }

        /// <summary>The very thing you hold after you take it, standing a bit larger than life.</summary>
        void Ware(string id, Vector3 foot, float scale, float yaw, float lean = 0)
        {
            var stand = Part(id, foot, Quaternion.Euler(0, yaw, lean));
            stand.localScale = Vector3.one * scale;
            var mesh = MeshAt(stand);
            Wares.Draw(mesh, id);
            mesh.Batch(id);
            mesh.Finish();
        }

        Transform Part(string label, Vector3 at, Quaternion turn)
        {
            var part = new GameObject(label) { hideFlags = HideFlags.DontSave }.transform;
            part.SetParent(model, false);
            part.SetLocalPositionAndRotation(at, turn);
            return part;
        }

        /// <summary>
        /// Clear glass, only for things you look into from close by. Unlit, like the shop windows:
        /// a build leaves out see-through Lit unless a saved material asks for the very same keywords.
        /// </summary>
        void Pane(Transform on, Vector3 centre, float width, float height, Color tint)
        {
            var glass = MeshAt(on);
            float w = width * .5f, h = height * .5f;
            glass.Panel(centre + new Vector3(-w, -h, 0), centre + new Vector3(w, -h, 0), centre + new Vector3(w, h, 0), centre + new Vector3(-w, h, 0), 0xFFFFFF);
            var pane = glass.Batch("Glass");
            glass.Finish();
            NoShadow(pane);
            var clear = Keep(new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "Clear glass", hideFlags = HideFlags.DontSave });
            clear.SetFloat("_Surface", 1);
            clear.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            clear.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            clear.SetFloat("_ZWrite", 0);
            clear.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            clear.SetOverrideTag("RenderType", "Transparent");
            clear.renderQueue = (int)RenderQueue.Transparent;
            clear.SetColor("_BaseColor", tint);
            pane.GetComponent<MeshRenderer>().sharedMaterial = clear;
        }

        /// <summary>Writing on the front, for someone who looks at it from +Z.</summary>
        void Front(string text, float x, float y, float z, float height, int colour, float weight = .17f, float shake = 0, float fit = 0) =>
            m.Write(text, new Vector3(x, y, z), Vector3.left, Vector3.up, height, colour, weight, shake, fit);

        /// <summary>A leaf that bends over, seen from both sides.</summary>
        internal static void Blade(FarmMesh m, Vector3 root, float yaw, float lift, float length, float width, float droop, int colour, int under)
        {
            var turn = Quaternion.Euler(0, yaw, 0);
            Vector3 At(float u, float v, float off)
            {
                float a = (u - .5f) * 2, reach = v * length;
                float half = width * .5f * Mathf.Sin(Mathf.PI * Mathf.Pow(Mathf.Clamp01(v * .985f + .012f), .8f));
                float rise = Mathf.Sin(lift * Mathf.Deg2Rad), run = Mathf.Cos(lift * Mathf.Deg2Rad);
                return root + turn * new Vector3(a * half, rise * reach - droop * v * v * length + Mathf.Abs(a) * half * .35f + off, run * reach);
            }
            m.Sheet(colour, 4, 8, (u, v) => At(1 - u, v, .001f));
            m.Sheet(under, 4, 8, (u, v) => At(u, v, -.001f));
        }
    }
}
