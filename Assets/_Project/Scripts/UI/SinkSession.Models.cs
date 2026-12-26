using System.Collections.Generic;
using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.UI
{
    /// <summary>What you hold over the sink: an oat milk carton with its spout open, or a kale smoothie bottle without its cap.</summary>
    public sealed partial class SinkSession
    {
        const int Pine = 0x14534B, Leaf = 0x479C66, Mint = 0x99D6A1, Cream = 0xFFF3D3, Gold = 0xFFB541, Glass = 0xBFD9CF, Oat = 0xF2E3BE, Kale = 0x6FA51E;
        readonly List<Object> m_CartonAssets = new();

        void FreeCarton()
        {
            foreach (var asset in m_CartonAssets) Destroy(asset);
            m_CartonAssets.Clear();
        }

        void DrawCarton()
        {
            FreeCarton();
            var art = new FarmMesh(m_Root, m_CartonAssets);
            if (m_Kale) DrawBottle(art);
            else DrawOat(art);
            art.Batch("Drawn carton").SetParent(m_Carton, false);

            // The level you can see through the side window; it follows the side it is behind.
            m_Level = Prop(PrimitiveType.Cube, "Level", m_Carton, new Vector3(-0.0435f, 0f, 0f), new Vector3(0.002f, 0.001f, 0.03f), m_Liquid);
            bool round = m_Kale;
            art.Sheet(m_Kale ? Kale : Oat, 10, 2, (u, v) =>
            {
                float z = u - .5f, bend = round ? (.0428f - Mathf.Sqrt(.0428f * .0428f - z * z * .0009f)) / .002f : 0;
                return new Vector3(-.45f + bend, v - .5f, z);
            });
            GameProps.Reshape(m_Level, art, true);

            if (m_Stream == null)
            {
                m_Stream = Prop(PrimitiveType.Cylinder, "Stream", m_Root, Vector3.zero, new Vector3(0.016f, 0.05f, 0.016f), m_Liquid);
                m_Swirl = Prop(PrimitiveType.Cylinder, "Swirl", m_Root, new Vector3(0f, m_BasinTop + 0.002f, 0f), Vector3.one * 0.001f, m_Liquid);
            }
            GameProps.Flow(art, Cream, .5f, .4f);
            GameProps.Reshape(m_Stream, art, true);
            // Thin arms trail behind the pool as it turns.
            art.Sheet(Cream, 60, 5, (u, v) =>
            {
                float a = -u * Mathf.PI * 2, r = (1 - v * .98f) * (.43f + .07f * Mathf.Pow(Mathf.Abs(Mathf.Sin(a * 1.5f)), 3) + .02f * Mathf.Sin(a * 5));
                return new Vector3(Mathf.Cos(a) * r, .6f + v * .4f, Mathf.Sin(a) * r);
            });
            GameProps.Reshape(m_Swirl, art, true);
            m_Stream.GetComponent<Renderer>().sharedMaterial = m_Liquid;
            m_Swirl.GetComponent<Renderer>().sharedMaterial = m_Liquid;
            art.Finish();
        }

        static void DrawOat(FarmMesh m)
        {
            const float w = .0425f, y0 = .157f, y1 = .19f;
            m.Box(new(0, y0 * .5f, 0), new(w * 2, y0, w * 2), Cream, .0025f);
            // Slopes left and right, a folded gusset front and back, a glued fin on top.
            m.Panel(new(-w, y0, w - .001f), new(-w, y0, -w + .001f), new(-.002f, y1, -w + .001f), new(-.002f, y1, w - .001f), Cream);
            m.Panel(new(w, y0, -w + .001f), new(w, y0, w - .001f), new(.002f, y1, w - .001f), new(.002f, y1, -w + .001f), Cream);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 a = new(-s * w, y0, s * (w - .001f)), b = new(s * w, y0, s * (w - .001f)), top = new(0, y1, s * (w - .001f)), fold = new(0, y0 + .02f, s * (w - .013f));
                m.Panel(b, a, fold, fold, 0xE9DDBB);
                m.Panel(a, top, fold, fold, 0xF6E9C6);
                m.Panel(top, b, fold, fold, 0xF6E9C6);
            }
            m.Box(new(0, y1 + .0075f, 0), new(.0052f, .017f, .0835f), Leaf, .001f);
            for (int i = -8; i <= 8; i++) m.Box(new(0, y1 + .0105f, i * .0048f), new(.0062f, .009f, .0016f), Pine, .0003f);

            // The spout, open: its cap is on the draining board, or on the floor.
            var tilt = new Vector3(0, 0, Mathf.Atan2(y1 - y0, w) * Mathf.Rad2Deg);
            var spout = new Vector3(-.0235f, Mathf.Lerp(y0, y1, .46f), 0);
            m.Turn(Leaf, spout, tilt, 26, (-.001f, .0155f), (.002f, .0155f), (.0028f, .0125f), (.014f, .0122f), (.015f, .0116f), (.015f, .0098f), (.004f, .0098f));
            m.Turn(Mint, spout, tilt, 26, (.0065f, .0123f), (.0075f, .0132f), (.0088f, .0132f), (.0098f, .0123f));
            m.Turn(Oat, spout, tilt, 20, (.0075f, .0099f), (.0076f, .0001f));

            // The side with the window, and the printing.
            Window(m, -w - .0003f, .158f * .985f, false);
            foreach (int s in new[] { -1, 1 })
            {
                m.Space(default, s > 0 ? 0 : 180);
                m.Box(new(0, .026f, w), new(.0852f, .044f, .0012f), Leaf, .0004f);
                m.Box(new(0, .0495f, w), new(.0852f, .003f, .0014f), Gold, .0004f);
                m.Write("OAT", new(0, .0325f, w + .0012f), Vector3.left, Vector3.up, .02f, Cream, .24f);
                m.Write("MILK", new(0, .0135f, w + .0012f), Vector3.left, Vector3.up, .0115f, Cream, .22f);
                m.Turn(Mint, new(0, .1f, w), new(90, 0, 0), 34, (0, .035f), (.0009f, .034f), (.0009f, .0001f));
                m.Tube(0xB98A3C, .0015f, new(0, .073f, w + .002f), new(.001f, .097f, w + .003f), new(-.001f, .126f, w + .002f));
                for (int i = 0; i < 5; i++)
                    foreach (int k in new[] { -1, 1 })
                        m.Oval(new(k * .0098f, .089f + i * .0088f, w + .0026f), new(.0046f, .0088f, .0026f), i % 2 == 0 ? 0xE8B85A : Gold, 10, new(0, 0, -k * 34));
                m.Oval(new(0, .132f, w + .0024f), new(.0044f, .0082f, .0026f), 0xE8B85A, 10);
            }
            m.Space(default, -90);
            m.Write("SHAKE WELL", new(0, .112f, -w - .0012f), Vector3.right, Vector3.up, .0095f, Pine, .2f, 0, .066f);
            m.Write("THEN CALM DOWN", new(0, .096f, -w - .0012f), Vector3.right, Vector3.up, .007f, Leaf, .19f, 0, .066f);
            m.Space(default);
        }

        static void DrawBottle(FarmMesh m)
        {
            const int body = 0x5DB23C;
            m.Turn(body, default, default, 40, (.001f, .0001f), (0, .035f), (.005f, .0418f), (.128f, .0418f), (.147f, .0385f), (.163f, .0295f), (.174f, .0222f), (.18f, .0208f));
            // An open neck with its thread.
            m.Turn(0x79C94F, default, default, 34, (.178f, .0212f), (.179f, .0235f), (.182f, .0235f), (.183f, .0205f), (.1985f, .0202f), (.2f, .0192f), (.2f, .0172f), (.186f, .017f));
            for (int i = 0; i < 2; i++)
                m.Turn(0x8EDB62, default, default, 34, (.1865f + i * .0055f, .0203f), (.1875f + i * .0055f, .0214f), (.189f + i * .0055f, .0214f), (.19f + i * .0055f, .0203f));
            m.Turn(Kale, default, default, 24, (.1895f, .0172f), (.1896f, .0001f));
            m.Turn(Cream, default, default, 40, (.03f, .042f), (.0312f, .0425f), (.1f, .0425f), (.1012f, .042f));
            m.Turn(Gold, default, default, 40, (.034f, .0425f), (.0346f, .0429f), (.0374f, .0429f), (.038f, .0425f));
            for (int side = 0; side < 2; side++)
            {
                m.Space(default, side * 180);
                GameProps.Around(m, "KALE", .063f, .0433f, .0185f, Pine, .22f);
                GameProps.Around(m, "SMOOTHIE", .047f, .0433f, .0085f, Leaf, .2f);
                for (int k = -1; k <= 1; k++)
                    m.Oval(new(k * .0088f, .087f - Mathf.Abs(k) * .002f, .0428f), new(.0052f, .0098f, .0014f), k == 0 ? 0x5DB060 : Leaf, 14, new(0, k * -12, k * 30));
                m.Box(new(-.0245f, .118f, .0342f), new(.0042f, .021f, .0016f), 0xB9E88F, .0007f, new(0, -35.6f, 0));
            }
            m.Space(default);
            Window(m, 0, .1558f, true);
        }

        /// <summary>A clear strip down the side, with marks to see how much is left.</summary>
        static void Window(FarmMesh m, float x, float height, bool round)
        {
            float At(float z) => round ? -Mathf.Sqrt(.0429f * .0429f - z * z) : x;
            void Strip(int colour, float half, float from, float to, float off) =>
                m.Sheet(colour, 10, 2, (u, v) => { float z = (u - .5f) * 2 * half; return new Vector3(At(z) - off, Mathf.Lerp(from, to, v), z); });
            Strip(Pine, .0182f, .0015f, height + .0022f, 0);
            Strip(Glass, .0158f, .0035f, height, .0002f);
            for (int i = 1; i < 6; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    float z = s * .0142f;
                    m.Box(new(At(z) - (round ? .0018f : .0019f), height * i / 6, z), new(.0008f, .0011f, i % 3 == 0 ? .0066f : .0036f), Pine, 0);
                }
        }
    }
}
