using UnityEngine;

namespace ProteinUnderground.World
{
    /// <summary>
    /// Everything that fits in a hand, in metres, standing on the origin with its label to +Z. Used by <see cref="Player.HandProp"/>
    /// and, a bit larger, where you find or buy it. The covers look like the groceries they claim to be: at most one small thing is off.
    /// </summary>
    internal sealed partial class Wares
    {
        const int Ink = 0x203441, Night = 0x2A3038, Cream = 0xFFF3D3, Paper = 0xF7E9C9, Gold = 0xFFB541, Red = 0xD9472F, Blue = 0x2F7FA8, White = 0xFBF8EE;
        const int Pine = 0x14534B, Leaf = 0x479C66, Mint = 0x99D6A1, Lime = 0x8CC25C, Choc = 0x5B3222, Wet = 0xBFE6EE;

        readonly FarmMesh m;
        Wares(FarmMesh m) => this.m = m;

        internal static readonly string[] Ids =
        {
            "kale_bag", "homemade_bag", "empty_kale_bag", "rinsed_kale_bag", "kale_smoothie", "kale_krunch",
            "oat_milk", "oat_milk_carton", "shake_carton", "empty_oat_milk_carton", "rinsed_oat_carton",
            "silken_tofu", "tofu_box", "empty_tofu_box",
            "homemade_powder", "protein_bars", "pump_dust", "beetroot_powder", "cinnamon", "oat_fibre",
            "bee_pollen", "glow_moss", "ancient_creatine", "syringes",
            "whey", "protein_shake", "milk", "peptides", "steroids"
        };

        /// <summary>False for something it does not know.</summary>
        internal static bool Draw(FarmMesh m, string id)
        {
            var w = new Wares(m);
            switch (id)
            {
                case "kale_bag": w.KaleBag(false); break;
                case "homemade_bag": w.KaleBag(true); break;
                case "empty_kale_bag": w.OpenBag(false); break;
                case "rinsed_kale_bag": w.OpenBag(true); break;
                case "kale_smoothie": w.Smoothie(); break;
                case "kale_krunch": w.Krunch(); break;
                case "oat_milk": w.Carton(0); break;
                case "oat_milk_carton": w.Carton(1); break;
                case "shake_carton": w.Carton(2); break;
                case "empty_oat_milk_carton": w.OpenCarton(false); break;
                case "rinsed_oat_carton": w.OpenCarton(true); break;
                case "silken_tofu": w.Tofu(false); break;
                case "tofu_box": w.Tofu(true); break;
                case "empty_tofu_box": w.EmptyTofu(); break;
                case "homemade_powder": w.ZipBag(); break;
                case "protein_bars": w.Bars(); break;
                case "pump_dust": w.PumpDust(); break;
                case "beetroot_powder": w.Beetroot(); break;
                case "cinnamon": w.Cinnamon(); break;
                case "oat_fibre": w.OatSack(); break;
                case "bee_pollen": w.Pollen(); break;
                case "glow_moss": w.MossJar(); break;
                case "ancient_creatine": w.Creatine(); break;
                case "syringes": w.Syringes(); break;
                case "whey": w.WheyTub(); break;
                case "protein_shake": w.Shaker(); break;
                case "milk": w.MilkBottle(); break;
                case "peptides": w.Peptides(); break;
                case "steroids": w.Steroids(); break;
                default: return false;
            }
            return true;
        }

        /// <summary>The part of it that gives light, as a batch of its own.</summary>
        internal static bool Glow(FarmMesh m, string id)
        {
            if (id != "glow_moss") return false;
            for (int i = 0; i < 16; i++)
            {
                float a = i * 2.399f, k = .036f * Mathf.Sqrt(i / 16f), y = .034f + .042f * Mathf.Repeat(i * .7549f, 1);
                float size = .017f + .006f * (i % 3);
                m.Oval(new(Mathf.Cos(a) * k, y, Mathf.Sin(a) * k), new(size, size * .8f, size), i % 3 == 0 ? 0x47B862 : i % 3 == 1 ? 0x2F9450 : 0x74D285, 9);
            }
            for (int i = 0; i < 4; i++)
            {
                float a = i * 1.7f;
                Vector3 foot = new(Mathf.Cos(a) * .018f, .075f, Mathf.Sin(a) * .018f), tip = foot + new Vector3(Mathf.Cos(a) * .008f, .02f + .006f * i, Mathf.Sin(a) * .008f);
                m.Tube(0x49C06E, .0016f, foot, tip);
                m.Oval(tip, new(.005f, .007f, .005f), 0xD8FFC2, 8);
            }
            return true;
        }

        // ------------------------------------------------------------------ how a soft bag bulges

        readonly struct Pouch
        {
            readonly float w, d, h, open;
            public Pouch(float w, float h, float d, float open) { this.w = w; this.h = h; this.d = d; this.open = open; }
            static float Smooth(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));
            public float Depth(float y)
            {
                float t = y / h;
                return d * Mathf.Lerp(Mathf.Lerp(.72f, 1, Smooth(0, .16f, t)), open, Smooth(.42f, .9f, t));
            }
            public float Width(float y) => w * (1 - .05f * Smooth(.45f, .86f, y / h) + .03f * Smooth(.88f, .95f, y / h));
            /// <summary>The front of the bag at this place on the label.</summary>
            public float Front(float x, float y)
            {
                float k = Mathf.Clamp01(Mathf.Abs(x) / Width(y));
                return Depth(y) * Mathf.Pow(Mathf.Max(0, 1 - k * k * k), 1 / 3f) + .0012f * Mathf.Sin(x * 130 + y * 70);
            }
            public Vector3 Around(float u, float y, float shrink)
            {
                float a = -u * Mathf.PI * 2, c = Mathf.Cos(a), s = Mathf.Sin(a);
                float x = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), .667f) * Width(y), z = Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), .667f) * Depth(y);
                return new Vector3(x * shrink, y, z * shrink + .0012f * Mathf.Sin(x * 130 + y * 70));
            }
        }

        Pouch Bag(float w, float h, float d, int colour, float open = .07f, int inside = 0)
        {
            var p = new Pouch(w, h, d, open);
            m.Sheet(colour, 40, 18, (u, v) => v < .001f ? new Vector3(0, .001f, 0) : p.Around(u, Mathf.Max(0, (v - 1 / 18f) / (17 / 18f)) * h, 1));
            if (inside == 0) m.Sheet(colour, 40, 1, (u, v) => p.Around(u, h, 1 - v)); // sealed
            else m.Sheet(inside, 40, 8, (u, v) => p.Around(1 - u, Mathf.Max(.28f, Mathf.Lerp(.2f, 1, v)) * h, v < .01f ? 0 : .95f));
            return p;
        }

        void Label(Pouch p, float w, float h, float y, int colour, float off = .0011f) =>
            m.Sheet(colour, 14, 8, (u, v) =>
            {
                float x = (u - .5f) * w, at = y + (v - .5f) * h;
                return new Vector3(x, at, p.Front(x, at) + off);
            });

        void Print(Pouch p, string text, float y, float height, int colour, float width, float weight = .2f, float off = .0022f, float centre = 0)
        {
            float step = Mathf.Min(height * .9f, width / text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                float x = centre - (i - (text.Length - 1) * .5f) * step;
                if (text[i] == ' ') continue;
                // Each letter lies flat on the bulge it is printed on.
                float r = height * .45f, side = step * .4f;
                var right = new Vector3(-2 * side, 0, p.Front(x - side, y) - p.Front(x + side, y)).normalized;
                var up = new Vector3(0, 2 * r, p.Front(x, y + r) - p.Front(x, y - r)).normalized;
                float z = Mathf.Max(p.Front(x, y), (p.Front(x - side, y) + p.Front(x + side, y)) * .5f, (p.Front(x, y - r) + p.Front(x, y + r)) * .5f);
                m.Write(text[i].ToString(), new(x, y, z + off), right, up, height, colour, weight, 0, step * .92f);
            }
        }

        void Around(string text, float y, float radius, float height, int colour, float turn = 0, float weight = .19f, float shake = 0)
        {
            for (int i = 0; i < text.Length; i++)
            {
                float a = (i - (text.Length - 1) * .5f) * height * .9f / radius - turn * Mathf.Deg2Rad;
                var outward = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a));
                m.Write(text[i].ToString(), Vector3.up * y + outward * radius, Vector3.Cross(outward, Vector3.up), Vector3.up, height, colour, weight, shake);
            }
        }

        /// <summary>Two sides of something thin.</summary>
        void Thin(int front, int back, int across, int along, System.Func<float, float, Vector3> shape)
        {
            m.Sheet(front, across, along, shape);
            m.Sheet(back, across, along, (u, v) => shape(1 - u, v));
        }

        /// <summary>A curly leaf of kale, flat on a face or sticking out of a bag.</summary>
        void Kale(Vector3 foot, float lean, float size, float depth, int colour, int rib)
        {
            var q = Quaternion.Euler(0, 0, lean);
            Thin(colour, 0x2F6B45, 14, 10, (u, v) =>
            {
                float x = (u - .5f) * 2, half = .36f * Mathf.Sin(Mathf.PI * Mathf.Pow(.1f + v * .88f, .9f));
                float curl = 1 + .13f * Mathf.Sin(v * 26 + x * 2) * Mathf.Abs(x);
                return foot + q * new Vector3(x * half * curl * size, v * size, (depth + .022f * Mathf.Sin(v * 24 + x * 6) * Mathf.Abs(x)) * size);
            });
            m.Tube(rib, size * .022f, foot + q * new Vector3(0, -.1f * size, depth * size + .001f), foot + q * new Vector3(0, .8f * size, depth * size + .001f));
            for (int i = 1; i < 4; i++)
                foreach (int s in new[] { -1, 1 })
                    m.Tube(rib, size * .011f, foot + q * new Vector3(0, i * .17f * size, depth * size + .001f), foot + q * new Vector3(s * .19f * size, (i * .17f + .13f) * size, (depth + .012f) * size));
        }

        void Drops(System.Func<int, Vector3> at, int count)
        {
            for (int i = 0; i < count; i++) m.Oval(at(i), new(.0028f + .0012f * (i % 3), .0036f + .0016f * (i % 2), .0018f), i % 4 == 0 ? White : Wet, 9);
        }

        void Bubble(Vector3 at, float r)
        {
            m.Oval(at, Vector3.one * r, Wet, 12);
            m.Oval(at + new Vector3(-.3f, .35f, .75f) * r, Vector3.one * r * .28f, White, 8);
        }

        // ------------------------------------------------------------------ from the GreenLeaf

        void KaleBag(bool homemade)
        {
            var p = Bag(.0665f, .158f, .036f, Leaf);
            m.Box(new(0, .156f, 0), new(.132f, .013f, .0065f), Pine, .002f);
            for (int i = -9; i <= 9; i++) m.Box(new(i * .0068f, .156f, 0), new(.0016f, .0128f, .0075f), 0x1F6A5B, 0);
            Label(p, .1f, .088f, .068f, Cream);
            Label(p, .1f, .006f, .028f, Gold, .0016f);
            Print(p, "KALE", .038f, .017f, Pine, .08f, .22f);
            Kale(new(0, .055f, p.Front(0, .075f) + .0035f), -7, .053f, 0, 0x5DB060, Mint);
            Print(p, homemade ? "SMOOTHIE MIX" : "SMOOTHIE MIX", .124f, .0085f, Cream, .1f, .18f, .0012f);
            if (!homemade) return;
            // A little of what is in it got on the seam.
            foreach (var (x, y, r) in new[] { (.041f, .1475f, .0052f), (.034f, .1455f, .0032f), (.048f, .143f, .003f) })
                m.Oval(new(x, y, p.Front(x, y) + .0008f), new(r, r * .7f, .0012f), White, 10);
        }

        void OpenBag(bool rinsed)
        {
            // Empty: thin, creased, with its mouth open. Rinsed: the same one, turned over to dry, still dripping.
            var p = Bag(.0665f, .15f, .014f, rinsed ? 0x58AE78 : 0x458F5F, rinsed ? 1.7f : 1.25f, rinsed ? 0x9FD8B4 : 0x1D4A3C);
            for (int s = -1; s <= 1; s += 2)
                m.Tube(Pine, .0022f, Rim(s, 0), Rim(s, .25f), Rim(s, .5f), Rim(s, .75f), Rim(s, 1));
            Vector3 Rim(int s, float t) { float x = Mathf.Lerp(-.0625f, .0625f, t); return new(x, .15f + .004f * Mathf.Sin(t * 9 + s), s * p.Depth(.15f) * Mathf.Pow(Mathf.Max(0, 1 - Mathf.Pow(Mathf.Abs(x) / .065f, 3)), 1 / 3f)); }
            Label(p, .1f, .07f, .062f, rinsed ? 0xE8F2E0 : Paper);
            Print(p, "KALE", .044f, .015f, Pine, .08f, .22f);
            Kale(new(0, .058f, p.Front(0, .07f) + .0032f), rinsed ? 172 : -7, .034f, 0, 0x6FA96A, Mint);
            if (rinsed)
            {
                Drops(i => { float x = -.052f + .104f * Mathf.Repeat(i * .7549f, 1), y = .012f + .125f * Mathf.Repeat(i * .5698f + .2f, 1); return new(x, y, p.Front(x, y) + .001f); }, 20);
                Bubble(new(-.03f, .155f, .012f), .0085f); Bubble(new(-.017f, .163f, .006f), .0055f); Bubble(new(.036f, .154f, -.004f), .0065f);
            }
            else
            {
                // Crumpled, and one leaf that nobody wanted.
                m.Tube(0x34774D, .0012f, new(-.05f, .125f, p.Front(-.05f, .125f)), new(-.02f, .112f, p.Front(-.02f, .112f)), new(.02f, .121f, p.Front(.02f, .121f)), new(.054f, .108f, p.Front(.054f, .108f)));
                Kale(new(.03f, .112f, .002f), -24, .058f, 0, 0x6FAF55, Mint);
            }
        }

        void Smoothie()
        {
            // The squat bottle with the fat green cap that you tip out over the sink.
            m.Turn(0x5DB23C, default, default, 28, (0, .001f), (0, .035f), (.006f, .041f), (.09f, .041f), (.105f, .037f), (.117f, .026f), (.13f, .0235f));
            m.Turn(0x79C94F, default, default, 28, (.1f, .0392f), (.103f, .0388f));
            m.Turn(Pine, default, default, 26, (.125f, .024f), (.126f, .031f), (.152f, .031f), (.157f, .027f), (.157f, .0001f));
            for (int i = 0; i < 20; i++) m.Box(Quaternion.Euler(0, i * 18, 0) * new Vector3(0, .139f, .031f), new(.0042f, .021f, .003f), 0x1F6A5B, .001f, new(0, i * 18, 0));
            m.Turn(Cream, default, default, 28, (.02f, .0412f), (.021f, .0418f), (.08f, .0418f), (.081f, .0412f));
            m.Turn(Gold, default, default, 28, (.023f, .0419f), (.0235f, .0423f), (.0275f, .0423f), (.028f, .0419f));
            Around("KALE", .042f, .0425f, .014f, Pine, 0, .22f);
            Around("SMOOTHIE", .031f, .0425f, .006f, Leaf);
            Kale(new(0, .053f, .0435f), -6, .026f, 0, 0x5DB060, Mint);
            m.Box(new(-.0225f, .092f, .0345f), new(.004f, .016f, .002f), 0xB9E88F, .001f, new(0, -33, 0));
        }

        void Krunch()
        {
            // One wrapper, fat in the middle and crimped at both ends.
            Wrapper(new(0, .026f, 0), .172f, .027f, .034f, Leaf, 0x3B8757);
            m.Oval(new(0, .0535f, .004f), new(.052f, .0012f, .024f), Cream, 22);
            m.Write("KALE", new(0, .0555f, -.0035f), Vector3.left, Vector3.back, .014f, Pine, .22f);
            m.Write("KRUNCH", new(0, .0555f, .0135f), Vector3.left, Vector3.back, .012f, Red, .22f);
            m.Write("KALE KRUNCH", new(0, .0265f, .0353f), Vector3.left, Vector3.up, .0135f, Cream, .2f, 0, .115f);
            // Kale is not usually brown at the corner.
            m.Box(new(.0785f, .0265f, .012f), new(.013f, .017f, .024f), Choc, .004f, new(0, 6, 0));
            m.Oval(new(.0855f, .029f, .014f), new(.003f, .003f, .004f), 0xC98B5A, 8);
        }

        void Wrapper(Vector3 at, float length, float h, float d, int colour, int shade)
        {
            float half = length * .5f;
            float Fat(float t) { float k = Mathf.Abs(t * 2 - 1); return k > .86f ? .1f : Mathf.Sqrt(1 - Mathf.Pow(k / .86f, 5)) * .9f + .1f; }
            m.Sheet(colour, 28, 24, (u, v) =>
            {
                float a = -u * Mathf.PI * 2, c = Mathf.Cos(a), s = Mathf.Sin(a), f = Fat(v), pinch = Mathf.Lerp(.9f, 1, f);
                float y = Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), .6f) * h * f, z = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), .6f) * d * pinch;
                return at + new Vector3(Mathf.Lerp(half, -half, v), y + .0006f * Mathf.Sin(v * 70 + z * 160), z);
            });
            foreach (int e in new[] { -1, 1 })
                for (int k = 0; k < 9; k++) m.Box(at + new Vector3(e * (half - .0055f), 0, (k - 4) * d * .205f), new(.011f, h * .23f, .0022f), shade, 0);
        }

        void Carton(int tell)
        {
            const float w = .042f, d = .0385f, y0 = .112f, y1 = .147f;
            m.Box(new(0, y0 * .5f, 0), new(w * 2, y0, d * 2), Cream, .0025f);
            Gable(w, d, y0, y1, .5f);
            // The band of green, oats in the middle and a cap on the slope.
            Wrap(.004f, .034f, Leaf); Wrap(.036f, .039f, Gold);
            m.Write("OAT", new(0, .0245f, d + .0012f), Vector3.left, Vector3.up, .0135f, Cream, .24f);
            m.Write("MILK", new(0, .0105f, d + .0012f), Vector3.left, Vector3.up, .0075f, Cream, .2f);
            m.Turn(Mint, new(0, .074f, d + .0002f), new(90, 0, 0), 26, (0, .03f), (.0008f, .029f), (.0008f, .0001f));
            m.Tube(0xB98A3C, .0013f, new(0, .052f, d + .002f), new(.001f, .072f, d + .003f), new(-.001f, .094f, d + .002f));
            for (int i = 0; i < 4; i++)
                foreach (int s in new[] { -1, 1 })
                    m.Oval(new(s * .0085f, .067f + i * .0082f, d + .0028f), new(.0042f, .0078f, .0026f), i % 2 == 0 ? 0xE8B85A : Gold, 10, new(0, 0, -s * 34));
            m.Oval(new(0, .1f, d + .0025f), new(.004f, .0075f, .0026f), 0xE8B85A, 10);
            var slope = Quaternion.LookRotation(new Vector3(0, d, y1 - y0));
            var cap = new Vector3(.0f, Mathf.Lerp(y0, y1, .46f), d * .54f);
            m.Turn(Pine, cap, (slope * Quaternion.Euler(90, 0, 0)).eulerAngles, 20, (-.002f, .0145f), (.002f, .0145f), (.003f, .0125f), (.0115f, .0125f), (.013f, .011f), (.013f, .0001f));
            foreach (int s in new[] { -1, 1 })
            {
                var right = s > 0 ? Vector3.forward : Vector3.back;
                m.Write(s > 0 ? "SHAKE WELL" : "NO COWS", new(s * (w + .0012f), .078f, 0), right, Vector3.up, .0085f, Pine, .19f, 0, .062f);
                m.Write(s > 0 ? "THEN CALM DOWN" : "WERE ASKED", new(s * (w + .0012f), .064f, 0), right, Vector3.up, .006f, Leaf, .18f, 0, .062f);
            }
            if (tell == 1)
            {
                // One black patch, the sort that cows have.
                m.Blot(new(-.0265f, .1005f, d + .0008f), Vector3.left, Vector3.up, .021f, .016f, Ink, 4);
                m.Blot(new(-.0335f, .0875f, d + .0008f), Vector3.left, Vector3.up, .009f, .008f, Ink, 7);
            }
            if (tell == 2)
            {
                // A very small dumbbell where the recycling mark should be.
                var c = new Vector3(-.029f, .0475f, d + .0012f);
                m.Box(c, new(.012f, .0018f, .0012f), Ink, 0);
                foreach (int s in new[] { -1, 1 }) { m.Box(c + Vector3.right * (s * .0052f), new(.0024f, .0092f, .0014f), Ink, 0); m.Box(c + Vector3.right * (s * .0078f), new(.0018f, .006f, .0014f), Ink, 0); }
            }

            void Wrap(float a, float b, int colour) => m.Box(new(0, (a + b) * .5f, 0), new(w * 2 + .0014f, b - a, d * 2 + .0014f), colour, .0025f);
        }

        void Gable(float w, float d, float y0, float y1, float fold)
        {
            foreach (int s in new[] { -1, 1 })
            {
                m.Panel(new(-w * s, y0, d * s), new(w * s, y0, d * s), new(w * s, y1, .0018f * s), new(-w * s, y1, .0018f * s), Leaf);
                m.Panel(new(-w * s * .9f, y0 + .004f, d * s * .9f + .0006f * s), new(w * s * .9f, y0 + .004f, d * s * .9f + .0006f * s), new(w * s * .9f, y0 + .0065f, d * s * .834f + .0006f * s), new(-w * s * .9f, y0 + .0065f, d * s * .834f + .0006f * s), Gold);
                Vector3 a = new(w * s, y0, d * s), b = new(w * s, y0, -d * s), c = new(w * s * (1 - fold * .5f), y1, 0), e = new(w * s, y1, 0);
                m.Panel(a, b, c, c, 0x3B8757);
                m.Panel(a, c, e, e, Leaf); m.Panel(c, b, e, e, Leaf);
            }
            m.Box(new(0, y1 + .0085f, 0), new(w * 2, .019f, .0036f), Leaf, .0008f);
            m.Box(new(0, y1 + .0165f, 0), new(w * 2 + .0008f, .0035f, .0044f), Pine, .0008f);
        }

        void OpenCarton(bool rinsed)
        {
            const float w = .042f, d = .0385f, h = .116f, t = .0018f;
            int card = rinsed ? 0xF4F6EA : Cream, inside = rinsed ? 0xDCEDEB : 0xD8CDA9;
            foreach (int s in new[] { -1, 1 })
            {
                m.Box(new(0, h * .5f, s * (d - t * .5f)), new(w * 2, h, t), card, .0006f);
                m.Box(new(s * (w - t * .5f), h * .5f, 0), new(t, h, d * 2), card, .0006f);
                m.Box(new(0, h * .55f, s * (d - t - .0004f)), new(w * 2 - .003f, h * .88f, .0006f), inside, 0);
                m.Box(new(s * (w - t - .0004f), h * .55f, 0), new(.0006f, h * .88f, d * 2 - .003f), inside, 0);
                // Flaps, torn open and never closed again.
                float a = s > 0 ? 52 : -38, up = .031f;
                var q = Quaternion.Euler(a, 0, 0);
                m.Box(new Vector3(0, h, s * d) + q * new Vector3(0, up * .5f, 0), new(w * 2 - .001f, up, t), Leaf, .0006f, new(a, 0, 0));
                float b = s > 0 ? -58 : 66;
                var r = Quaternion.Euler(0, 0, b);
                m.Box(new Vector3(s * w, h, 0) + r * new Vector3(0, .012f, 0), new(t, .024f, d * 2 - .004f), 0x3B8757, .0006f, new(0, 0, b));
            }
            m.Box(new(0, .012f, 0), new(w * 2 - .002f, .02f, d * 2 - .002f), rinsed ? inside : 0xEFE3BC, .001f);
            m.Box(new(0, .019f, 0), new(w * 2 + .0014f, .03f, d * 2 + .0014f), Leaf, .0025f);
            m.Box(new(0, .0375f, 0), new(w * 2 + .0014f, .003f, d * 2 + .0014f), Gold, .001f);
            m.Write("OAT", new(0, .0245f, d + .0012f), Vector3.left, Vector3.up, .0135f, Cream, .24f);
            m.Write("MILK", new(0, .0105f, d + .0012f), Vector3.left, Vector3.up, .0075f, Cream, .2f);
            m.Turn(rinsed ? 0xBFE3D2 : Mint, new(0, .074f, d + .0002f), new(90, 0, 0), 26, (0, .03f), (.0008f, .029f), (.0008f, .0001f));
            if (rinsed)
            {
                m.Write("CLEAN", new(0, .077f, d + .0022f), Vector3.left, new Vector3(-.08f, 1, 0).normalized, .013f, Blue, .22f, .5f);
                m.Write("ISH", new(0, .061f, d + .0022f), Vector3.left, Vector3.up, .009f, Blue, .22f, .5f);
                Drops(i => i % 2 == 0 ? new(-.038f + .076f * Mathf.Repeat(i * .309f, 1), .04f + .072f * Mathf.Repeat(i * .19f + .2f, 1), d + .0008f)
                    : new Vector3(-w - .0008f, .02f + .09f * Mathf.Repeat(i * .27f, 1), -.03f + .06f * Mathf.Repeat(i * .41f, 1)), 24);
                Bubble(new(.012f, .121f, .012f), .0115f); Bubble(new(-.008f, .118f, .02f), .008f); Bubble(new(.027f, .117f, .004f), .0075f); Bubble(new(-.02f, .119f, -.004f), .01f); Bubble(new(.004f, .131f, .003f), .006f);
            }
            else
            {
                for (int i = 0; i < 5; i++) m.Oval(new(-.0225f + i * .0112f, .074f + .004f * (i % 2), d + .0024f), new(.0042f, .0078f, .0022f), i % 2 == 0 ? 0xE8B85A : Gold, 10, new(0, 0, i * 23 - 46));
                // A straw nobody took out, and the last of it down the side.
                m.Tube(Red, .0032f, new(.012f, .02f, -.006f), new(.022f, .142f, -.014f), new(.036f, .158f, -.016f));
                m.Tube(White, .0022f, new(-.03f, .112f, d + .0008f), new(-.0305f, .096f, d + .0012f), new(-.03f, .087f, d + .0014f));
                m.Oval(new(-.03f, .086f, d + .0014f), new(.0034f, .005f, .0022f), White, 10);
            }
        }

        void Tray(int colour, int inside, float top)
        {
            const float w = .079f, d = .034f, t = .003f;
            float up = top;
            foreach (int s in new[] { -1, 1 })
            {
                m.Panel(new(-w * .93f * s, 0, d * .88f * s), new(w * .93f * s, 0, d * .88f * s), new(w * s, up, d * s), new(-w * s, up, d * s), colour);
                m.Panel(new(w * .93f * s, 0, d * .88f * s), new(w * .93f * s, 0, -d * .88f * s), new(w * s, up, -d * s), new(w * s, up, d * s), colour);
                m.Panel(new((w - t) * s, up, (d - t) * s), new(-(w - t) * s, up, (d - t) * s), new(-(w * .93f - t) * s, .004f, (d * .88f - t) * s), new((w * .93f - t) * s, .004f, (d * .88f - t) * s), inside);
                m.Panel(new((w - t) * s, up, -(d - t) * s), new((w - t) * s, up, (d - t) * s), new((w * .93f - t) * s, .004f, (d * .88f - t) * s), new((w * .93f - t) * s, .004f, -(d * .88f - t) * s), inside);
                m.Box(new(0, up, s * (d + .0015f)), new(w * 2 + .015f, .003f, .009f), colour, .001f);
                m.Box(new(s * (w + .002f), up, 0), new(.011f, .003f, d * 2 + .008f), colour, .001f);
                for (int i = -4; i <= 4; i++) m.Box(new(i * .0165f, up * .46f, s * (d * .945f + .0002f)), new(.0022f, up * .74f, .0022f), 0xE3E8DC, .0006f, new(s * 4.5f, 0, 0));
            }
            m.Box(new(0, .003f, 0), new(w * 1.82f, .003f, d * 1.7f), inside, 0);
        }

        void Tofu(bool cover)
        {
            Tray(White, 0xDCE4D6, .05f);
            // Tofu under the film, a paper sleeve round the middle.
            m.Box(new(0, .0285f, 0), new(.142f, .037f, .056f), 0xFFFDF3, .006f);
            m.Box(new(0, .0518f, 0), new(.17f, .0012f, .077f), 0xE6F1EA, .0004f);
            for (int s = -1; s <= 1; s += 2)
            {
                m.Box(new(s * .061f, .0526f, .006f), new(.028f, .0008f, .05f), 0xFFFDF3, .0003f);
                m.Box(new(s * .066f, .0533f, -.012f), new(.003f, .0004f, .018f), White, 0, new(0, 28, 0));
            }
            m.Box(new(0, .0275f, 0), new(.086f, .056f, .08f), Pine, .003f);
            m.Box(new(0, .0275f, .0403f), new(.076f, .044f, .0012f), Cream, .0005f);
            m.Box(new(0, .0558f, 0), new(.076f, .0012f, .07f), Cream, .0005f);
            m.Write("TOFU", new(0, .0315f, .0412f), Vector3.left, Vector3.up, .017f, Pine, .24f);
            m.Write("SILKEN. SAFE.", new(0, .0135f, .0412f), Vector3.left, Vector3.up, .0068f, Leaf, .19f, 0, .068f);
            m.Box(new(0, .0572f, .002f), new(.034f, .0022f, .026f), White, .001f, new(0, 12, 0));
            m.Write("TOFU", new(0, .0567f, .0245f), Vector3.left, Vector3.back, .01f, Pine, .22f);
            foreach (int s in new[] { -1, 1 })
                m.Oval(new(s * .02f, .057f, -.02f), new(.0085f, .0009f, .0042f), Leaf, 12, new(0, s * 28, 0));
            if (!cover) return;
            // Tofu does not have feathers.
            Thin(White, 0xE9E1CC, 4, 8, (u, v) =>
            {
                float x = (u - .5f) * 2, half = .0052f * Mathf.Sin(Mathf.PI * (.12f + .86f * v));
                return new Vector3(.0475f + v * .021f + x * half * .5f, .049f + v * .019f, .0395f + .003f * Mathf.Sin(v * 3) - x * half * .3f) + new Vector3(-.4f, .6f, 0) * (x * half);
            });
            m.Tube(0xD9CBA8, .0006f, new(.0475f, .049f, .0402f), new(.058f, .0587f, .0425f), new(.068f, .068f, .0405f));
        }

        void EmptyTofu()
        {
            Tray(White, 0xCBD8CF, .05f);
            m.Oval(new(.02f, .0065f, .004f), new(.034f, .001f, .015f), 0xEAF6F4, 16); // a bit of the water
            m.Box(new(-.034f, .0095f, -.006f), new(.012f, .01f, .011f), 0xFFFDF3, .003f, new(0, 25, 8));
            // The film, peeled back.
            Thin(0xE6F1EA, 0xD2E4DB, 10, 12, (u, v) =>
            {
                float x = Mathf.Lerp(.082f, -.004f, v), a = v * v * 2.5f;
                return new(.082f - (v < .3f ? v * .05f : .015f + .034f * Mathf.Sin((v - .3f) * 2.4f)), .053f + (v < .3f ? 0 : .042f * (1 - Mathf.Cos((v - .3f) * 2.5f))) + .0012f * Mathf.Sin(u * 14 + v * 8), Mathf.Lerp(-.036f, .036f, u) * (1 - .1f * a * .3f));
            });
            m.Box(new(0, .0275f, .0365f), new(.066f, .034f, .0014f), Pine, .0005f);
            m.Write("TOFU", new(.006f, .0275f, .0378f), Vector3.left, Vector3.up, .016f, Cream, .24f);
            Thin(Paper, Cream, 3, 6, (u, v) => new(-.033f - v * .012f, .0445f - u * .034f, .0378f + .014f * v * v));
        }
    }
}
