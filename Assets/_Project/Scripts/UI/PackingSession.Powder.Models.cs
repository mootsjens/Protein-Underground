using UnityEngine;

namespace ProteinUnderground.UI
{
    /// <summary>What lies on the bench when whey goes into a kale smoothie bag. Drawn in millimetres, like the milk and eggs.</summary>
    public partial class PackingSession
    {
        const int Whey = 0xF4E8CD, WheyShade = 0xE2CFA8, Tub = 0x1E2740, TubLight = 0x33405F, Steel = 0xC9D6DA, SteelShade = 0x9FB1B8;
        Transform sealModel, crimpModel;

        void DrawPowder()
        {
            StartModels();
            DrawWheyTub();
            DrawScoop();
            DrawScale();
            DrawBag();

            m_SpillPile = Prop(PrimitiveType.Sphere, "Spilled", null, new Vector3(-0.07f, 0f, -0.07f), Vector3.zero, null, false);
            GameProps.Heap(art, Whey, WheyShade, White, 1, 5);
            GameProps.Reshape(m_SpillPile, art);
            m_PowderStream = Prop(PrimitiveType.Cylinder, "Stream", null, Vector3.zero, new Vector3(0.01f, 0.02f, 0.01f), null, false);
            GameProps.Flow(art, Whey, .34f, .75f);
            for (int i = 0; i < 26; i++)
                art.Oval(new(Mathf.Sin(i * 2.4f) * (.45f + i % 4 * .12f), -.95f + i * .072f, Mathf.Cos(i * 2.4f) * (.45f + i % 3 * .12f)), new(.13f, .03f, .13f), i % 2 == 0 ? WheyShade : White, 6);
            GameProps.Reshape(m_PowderStream, art);
            m_PowderStream.gameObject.SetActive(false);

            m_LabelTool = Pivot("Label", null, k_BagPos + new Vector3(0f, k_BagH * 0.45f, -k_BagD * 0.5f - 0.04f));
            art.Box(default, new(85, 50, 1.6f), Pine, .7f);
            art.Box(new(0, 1.5f, -.7f), new(79, 41, 1), Paper, .3f);
            art.Box(new(0, -20.5f, -.8f), new(79, 3, 1), Honey, .3f);
            for (int s = -1; s <= 1; s += 2)
                art.Oval(new(s * 33, 14, -1.2f), new(3, 6, .6f), Leaf, 12, new(0, 0, s * 38));
            Part("Printed label", m_LabelTool);
            var ink = new Color32(4, 29, 20, 255);
            Print(m_LabelTool, "KALE", new(0, 10, -1.7f), 46, ink);
            Print(m_LabelTool, "SMOOTHIE", new(0, -9, -1.7f), 68, ink);
            m_LabelTool.gameObject.SetActive(false);
            art.Finish();
        }

        void DrawWheyTub()
        {
            var tub = Pivot("WheyTub", null, k_TubPos);
            art.Space(default, 172); // its label is read from the front of the bench
            art.Turn(Tub, default, default, 44, (0, .1f), (0, 46), (3, 49), (99, 49), (101, 47.5f), (117, 47.5f), (119, 46.5f), (119, 45), (100, 45));
            for (int i = 0; i < 3; i++)
                art.Turn(TubLight, default, default, 40, (103 + i * 5, 47.4f), (104 + i * 5, 49), (105.5f + i * 5, 49), (106.5f + i * 5, 47.4f));
            art.Turn(Honey, default, default, 44, (15, 49), (16, 50), (88, 50), (89, 49));
            art.Turn(0xE0892B, default, default, 44, (19, 50), (19.5f, 50.4f), (23, 50.4f), (23.5f, 50));
            art.Turn(0xE0892B, default, default, 44, (81, 50), (81.5f, 50.4f), (85, 50.4f), (85.5f, 50));
            bool homemade = Powder.BlendDirector.IsHomemade(m_Cover.Product);
            GameProps.Around(art, homemade ? "HOME" : "WHEY", 60, 51, homemade ? 17 : 18, Tub, .2f, 1.25f, 1.12f);
            GameProps.Around(art, homemade ? "MADE" : "SHH", 34, 51, homemade ? 17 : 13, Tub, .2f, 1.15f, 1.12f);
            Part("Open tub", tub);

            // What is in it, with the hollow of the last scoop.
            art.Sheet(Whey, 40, 14, (u, v) =>
            {
                float a = -u * Mathf.PI * 2, r = 45 * (1 - v * .985f), x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
                float hollow = Mathf.Exp(-((x - 12) * (x - 12) + (z + 10) * (z + 10)) / 260);
                return new Vector3(x, 115 + 1.6f * Mathf.Sin(x * .16f + z * .1f) + .9f * Mathf.Sin(z * .33f) - 9 * hollow, z);
            });
            for (int i = 0; i < 34; i++)
            {
                float a = i * 2.399f, r = 42 * Mathf.Sqrt(i / 34f), x = Mathf.Cos(a) * r, z = Mathf.Sin(a) * r;
                if ((x - 12) * (x - 12) + (z + 10) * (z + 10) > 420)
                    art.Oval(new(x, 115 + 1.6f * Mathf.Sin(x * .16f + z * .1f) + .9f * Mathf.Sin(z * .33f), z), new(1.6f + i % 3 * .5f, 1, 1.6f), i % 2 == 0 ? WheyShade : White, 7);
            }
            Part("Whey", tub);

            var lid = Pivot("Tub lid", null, new(-.222f, 0, .125f));
            art.Turn(Tub, default, default, 44, (.5f, 52), (13, 52), (15, 50), (15, 45), (13.5f, 44), (13.5f, .1f));
            for (int i = 0; i < 40; i++)
            {
                float a = i * 9;
                art.Box(Quaternion.Euler(0, a, 0) * new Vector3(0, 7, 52), new(3, 11, 1.6f), TubLight, .6f, new(0, a, 0));
            }
            art.Turn(Honey, new(0, 13.6f, 0), default, 36, (0, 30), (.8f, 29), (.8f, 26), (0, 25));
            Part("Ribbed lid", lid);
        }

        void DrawScoop()
        {
            m_Scoop = Prop(PrimitiveType.Cylinder, "Scoop", null, k_ScoopHome, new Vector3(0.045f, 0.012f, 0.045f), null, true);
            art.Turn(Red, default, default, 34, (-11.4f, .1f), (-11.4f, 17), (-9, 19.5f), (9.5f, 22), (10.5f, 23.2f), (12, 23.2f), (12, 20.6f), (-8, 18), (-9, 16), (-9, .1f));
            art.Box(new(0, 8.4f, -46), new(11, 4.4f, 50), Red, 2);
            for (int s = -1; s <= 1; s += 2)
                art.Box(new(s * 4.6f, 5.4f, -44), new(2, 5, 46), 0xC4402A, .8f);
            art.Turn(Red, new(0, 6.2f, -72), default, 24, (0, 5), (0, 9), (1, 10), (3.4f, 10), (4.4f, 9), (4.4f, 5), (0, 5));
            for (int i = 0; i < 4; i++)
                art.Box(new(0, 10.8f, -36 - i * 6), new(7, .8f, 2), 0xFF8064, .3f);
            GameProps.Hang(m_Scoop, art, .001f);

            m_ScoopPowder = Prop(PrimitiveType.Cylinder, "ScoopPowder", m_Scoop, new Vector3(0f, 0.9f, 0f), new Vector3(0.85f, 0.4f, 0.85f), null, false);
            // Fills the bowl and stands a little proud of the rim. One across, two high, as the prop was.
            art.Turn(Whey, default, default, 26, (-2.4f, .4f), (0, .49f));
            art.Space(Vector3.zero);
            GameProps.Heap(art, Whey, WheyShade, White, 3, 2);
            GameProps.Reshape(m_ScoopPowder, art);
            m_ScoopPowder.gameObject.SetActive(false);
        }

        void DrawScale()
        {
            var scale = Pivot("Kitchen scale", null, k_ScalePos);
            art.Box(new(0, 13, 0), new(130, 21, 119), Mint, 6);
            art.Box(new(0, 5.4f, 0), new(131, 5, 119.5f), Pine, 2);
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                    art.Turn(Tub, new(x * 52, 0, z * 46), default, 14, (0, 7), (4, 7));
            // The window the grams are read in.
            art.Box(new(0, 12, -58.6f), new(64, 18, 3.4f), White, 1.4f);
            art.Box(new(0, 12, -59.2f), new(57, 13.5f, 2.6f), 0x122B2B, .8f);
            for (int s = -1; s <= 1; s += 2)
                art.Turn(s < 0 ? Red : Honey, new(s * 45, 13, -58.4f), new(-90, 0, 0), 20, (0, 6), (2, 6), (2.8f, 5), (2.8f, .1f));
            art.Turn(SteelShade, default, default, 26, (22, 24), (24, 22), (24.5f, 15), (28.5f, 15));
            Part("Scale", scale);

            m_Pan = Prop(PrimitiveType.Cylinder, "Pan", null, k_ScalePos + new Vector3(0f, k_PanHeight, 0f), new Vector3(0.11f, 0.004f, 0.11f), null, true);
            art.Turn(Steel, default, default, 48, (-2, .1f), (-2, 40), (1, 49), (6.4f, 54), (7.4f, 55), (8.2f, 54.6f), (7.6f, 53), (3.4f, 49.5f), (2, 46), (2, .1f));
            foreach (float r in new[] { 18f, 32f })
                art.Turn(SteelShade, default, default, 40, (2, r - .7f), (2.25f, r), (2, r + .7f));
            GameProps.Hang(m_Pan, art, .001f);
            m_Mound = Prop(PrimitiveType.Sphere, "Mound", m_Pan, new Vector3(0f, 0.5f, 0f), Vector3.zero, null, false);
            GameProps.Heap(art, Whey, WheyShade, White, 1.9f, 1);
            GameProps.Reshape(m_Mound, art);

            var display = Pivot("Readout", null, k_ScalePos + new Vector3(0f, 0.012f, -0.061f));
            m_ScaleReadout = Text(display, "0 g", new Vector3(0f, 0f, -0.001f), 0.0024f, new Color(0.4f, 1f, 0.4f), false);
            m_ScaleReadout.GetComponent<MeshRenderer>().sharedMaterial = printMaterial;

            // How much it should be, on a card behind the scale.
            var target = Pivot("Target", null, k_ScalePos + new Vector3(0f, 0.09f, 0.03f));
            art.Box(new(0, 0, 2.4f), new(112, 27, 3), Honey, 1.4f);
            art.Box(new(0, 0, 1.4f), new(106, 21, 2), Pine, .6f);
            for (int s = -1; s <= 1; s += 2)
            {
                art.Tube(SteelShade, 1.5f, new(s * 38, 4, 5), new(s * 38, -14, 12), new(s * 38, -89, 40), new(s * 38, -89, 58));
                art.Box(new(s * 38, 7, 4.6f), new(9, 12, 2.4f), SteelShade, 1);
            }
            Part("Target card", target);
            Text(target, $"TARGET {m_Settings.TargetGrams:0} g", Vector3.zero, 0.0024f, new Color(1f, 0.92f, 0.6f), false)
                .GetComponent<MeshRenderer>().sharedMaterial = printMaterial;
        }

        void DrawBag()
        {
            const float w = k_BagW * 500, d = k_BagD * 500, h = k_BagH * 1000;
            static float Fat(float y) => Mathf.Lerp(.84f, 1, Mathf.SmoothStep(0, 1, y / 26)) - .12f * Mathf.SmoothStep(0, 1, (y - 104) / 50);
            Vector3 Side(float u, float y, float inset)
            {
                float f = Fat(y);
                var p = GameProps.Rounded(u, w - inset, d * f - inset, Mathf.Min(11, d * f - inset - 1));
                float crease = .7f * Mathf.Sin(y * .13f + p.x * .1f) * Mathf.InverseLerp(100, 150, y);
                return new Vector3(p.x, y, p.y + crease);
            }
            m_Bag = Pivot("KaleBag", null, k_BagPos);
            art.Sheet(Leaf, 72, 26, (u, v) => Side(u, v * h, 0));
            art.Sheet(0x2C6B49, 72, 12, (u, v) => Side(1 - u, Mathf.Lerp(2, h, v), 1.4f)); // the inside
            var rim = new Vector3[49];
            for (int i = 0; i < rim.Length; i++) rim[i] = Side(i / 48f, h, .7f);
            art.Tube(Mint, 1.1f, rim);
            art.Sheet(Pine, 72, 3, (u, v) => Side(u, 3 + v * 25, -.5f));
            art.Sheet(Honey, 72, 1, (u, v) => Side(u, 28 + v * 3, -.6f));
            art.Sheet(Mint, 72, 3, (u, v) => Side(u, 118 + v * 20, -.5f));
            art.Space(default, 180);
            art.Write("500 g", new(0, 16, d + 1.4f), Vector3.left, Vector3.up, 13, Paper, .2f);
            art.Write("PLANTS ONLY", new(0, 128, d * Fat(128) + 1.9f), Vector3.left, Vector3.up, 9.5f, Pine, .22f, 0, 78);
            Part("Kale bag", m_Bag);

            m_BagFill = Prop(PrimitiveType.Cube, "Fill", m_Bag, new Vector3(0f, 0.001f, 0f), new Vector3(k_BagW * 0.9f, 0.001f, k_BagD * 0.8f), null, false);
            Vector2 Around(float u, float k) { var p = GameProps.Rounded(u, 45, 20, 10) * k; return new(p.x / 90, p.y / 40); }
            art.Sheet(WheyShade, 48, 1, (u, v) => { var p = Around(u, .96f); return new(p.x, v * .93f - .5f, p.y); });
            art.Sheet(Whey, 48, 8, (u, v) => { var p = Around(u, .96f * (1 - v * .98f)); return new(p.x, .43f + .07f * Mathf.Sin(v * Mathf.PI * .5f), p.y); });
            GameProps.Reshape(m_BagFill, art);
            m_BagFill.gameObject.SetActive(false);

            // Folded shut, and what a hot iron does to each stretch of it. The colours must be in the paint before it is finished.
            Vector3 Fold(float u, float v) { var p = Side(u, h, -.4f); return new(p.x * Mathf.Lerp(1, 1.02f, v), Mathf.Lerp(-6.4f, 1, v), p.z * Mathf.Lerp(1, .11f, v)); }
            art.Sheet(Leaf, 72, 5, Fold);
            art.Box(new(0, 3.6f, 0), new(103, 8.4f, 4.4f), Mint, 1);
            sealModel = Part("Folded top", m_Bag);
            art.Box(new(0, -2.8f, 0), new(15.4f, 8.8f, 6), Pine, 1);
            for (int i = -2; i <= 2; i++)
                art.Box(new(i * 2.9f, -2.8f, 0), new(1.1f, 9.4f, 7), 0x2B7B6B, .3f);
            crimpModel = Part("Hot seam", m_Bag);
            sealModel.gameObject.SetActive(false);
            crimpModel.gameObject.SetActive(false);
        }

        static void Dress(Transform prop, Transform model)
        {
            var s = prop.localScale;
            model.SetParent(prop, false);
            model.localPosition = Vector3.zero;
            model.localScale = new Vector3(.001f / s.x, .001f / s.y, .001f / s.z);
            model.gameObject.SetActive(true);
            prop.GetComponent<Renderer>().enabled = false;
        }
    }
}
