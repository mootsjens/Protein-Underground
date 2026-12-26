using System.Collections.Generic;
using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.UI
{
    /// <summary>The bottle, what is in the jug and the dried heap of the blender game. The game moves, stretches and tints them.</summary>
    public sealed partial class BlendSession
    {
        readonly List<Object> m_Drawn = new();

        void DrawProps()
        {
            // White takes the tint as it is; the other two are a touch darker.
            const int plain = 0xFFFFFF, shade = 0xE3E0DA, soft = 0xF3F1EC;
            var art = new FarmMesh(m_Root, m_Drawn);

            // What is in the jug: a dimple where the blades pull, and froth against the glass.
            art.Turn(soft, default, default, 44, (-1, .0001f), (-1, .49f), (-.96f, .5f), (.97f, .5f), (1, .49f));
            art.Sheet(soft, 44, 10, (u, v) =>
            {
                float a = -u * Mathf.PI * 2, r = 1 - v * .985f;
                return new Vector3(Mathf.Cos(a) * r * .49f, 1 - .09f * Mathf.Exp(-r * r * 9) + .012f * Mathf.Sin(a * 3 + r * 11) * r * (1 - r) * 4, Mathf.Sin(a) * r * .49f);
            });
            for (int i = 0; i < 46; i++)
            {
                float a = i * 2.399f, r = .3f + .165f * Mathf.Sqrt(i / 46f), size = .011f + .006f * (i % 4);
                art.Oval(new(Mathf.Cos(a) * r, 1, Mathf.Sin(a) * r), new(size, size * .8f, size), i % 5 == 0 ? shade : plain, 8);
            }
            GameProps.Reshape(m_Milk, art);

            GameProps.Flow(art, plain, .4f, .52f);
            GameProps.Reshape(m_Stream, art);

            GameProps.Heap(art, soft, shade, plain, 1.05f, 3);
            GameProps.Reshape(m_Pile, art);

            // A squat bottle, full: the prop itself is what shows through the glass, the label and the ring hang on it.
            art.Turn(plain, default, default, 40, (-.985f, .0001f), (-1, .4f), (-.965f, .47f), (-.93f, .5f), (.36f, .5f), (.5f, .47f), (.68f, .34f), (.78f, .27f), (.9f, .25f),
                (.905f, .285f), (.985f, .285f), (1, .27f), (1, .215f), (.88f, .21f), (.87f, .0001f));
            GameProps.Reshape(m_Bottle, art);
            const int Pine = 0x14534B, Cream = 0xFFF3D3, Gold = 0xFFB541, Red = 0xEB5236;
            art.Turn(Red, default, default, 34, (.8f, .268f), (.805f, .29f), (.86f, .29f), (.865f, .26f));
            art.Turn(Pine, default, default, 40, (-.62f, .5f), (-.612f, .51f), (.232f, .51f), (.24f, .5f));
            art.Turn(Cream, default, default, 40, (-.53f, .51f), (-.525f, .516f), (.145f, .516f), (.15f, .51f));
            art.Turn(Gold, default, default, 40, (-.585f, .51f), (-.58f, .516f), (-.56f, .516f), (-.555f, .51f));
            // Lettering keeps its shape: the prop is .09 across and .12 for each unit of height.
            for (int side = 0; side < 2; side++)
            {
                art.Space(default, side * 180);
                GameProps.Around(art, "MIX", -.13f, .526f, .33f, Pine, .22f, .75f);
                GameProps.Around(art, "NOT MILK", -.4f, .526f, .125f, Red, .2f, .75f);
            }
            var label = art.Batch("Bottle label");
            label.SetParent(m_Bottle, false);
            art.Finish();
        }

        void FreeProps()
        {
            foreach (var asset in m_Drawn) Destroy(asset);
            m_Drawn.Clear();
        }
    }
}
