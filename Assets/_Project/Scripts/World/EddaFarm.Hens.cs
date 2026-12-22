using ProteinUnderground.Economy;
using UnityEngine;

namespace ProteinUnderground.World
{
    // Edda's hens and what they leave behind.
    public sealed partial class EddaFarm
    {
        /// <summary>The nest boxes hang on the east wall of the henhouse.</summary>
        static readonly Vector3 NestBox = new(40.36f, 0, -160);

        void NestBoxes()
        {
            m.Space(NestBox, 90);
            // Local +Z looks out from the wall, away from the henhouse.
            m.Box(new(0, .52f, 0), new(2.3f, .09f, .74f), Oak);
            m.Box(new(0, .87f, -.33f), new(2.3f, .66f, .07f), Wood);
            m.Box(new(0, .63f, .35f), new(2.3f, .16f, .06f), Cream);
            for (int i = 0; i < 4; i++)
                m.Box(new(-1.11f + .74f * i, .85f, 0), new(.07f, .62f, .72f), Cream);
            m.Box(new(0, 1.21f, .02f), new(2.46f, .07f, .92f), Brick, .03f, new(12, 0, 0));
            foreach (int s in new[] { -1, 1 })
                m.Box(new(s * 1.02f, .25f, .2f), new(.1f, .5f, .1f), Wood);
            for (int i = 0; i < 3; i++)
            for (int j = 0; j < 9; j++)
                m.Box(new(-.74f + .74f * i + Range(-.24f, .24f), .59f + Range(0, .035f), Range(-.2f, .24f)),
                    new(.3f, .025f, .03f), j % 2 == 0 ? Gold : 0xE3AB43, 0, new(0, Range(0, 180), Range(-8, 8)));
            Block(new(NestBox.x, .6f, NestBox.z), new(.74f, 1.2f, 2.3f), true);
        }

        void HenYard()
        {
            // Scratched earth, a feeding trough and water, so the hens have a reason to be here.
            m.Space(new(38.6f, 0, -154.6f));
            m.Oval(new(0, .024f, 0), new(4.1f, .012f, 2.5f), Path, 28);
            for (int i = 0; i < 60; i++)
                m.Oval(new(Range(-2.6f, 2.6f), .04f, Range(-1.6f, 1.6f)), new(.022f, .014f, .022f), Gold, 6);
            m.Space(new(35.5f, 0, -156.6f), 24);
            m.Box(new(0, .1f, 0), new(1.5f, .07f, .36f), Oak);
            foreach (int s in new[] { -1, 1 })
            {
                m.Box(new(0, .19f, .18f * s), new(1.5f, .17f, .05f), Wood);
                m.Box(new(.74f * s, .17f, 0), new(.06f, .26f, .42f), Wood);
            }
            m.Box(new(0, .18f, 0), new(1.4f, .06f, .3f), Gold, 0);
            m.Space(new(42.1f, 0, -156.3f));
            m.Oval(new(0, .07f, 0), new(.36f, .07f, .36f), Iron, 18);
            m.Oval(new(0, .115f, 0), new(.3f, .03f, .3f), 0x6FB3BF, 18);
        }

        void Hens()
        {
            var eggs = new FarmMesh(art.transform, owned);
            for (int i = 0; i < 12; i++)
            {
                // Four to a box, twelve in all: a dozen.
                float along = -.74f + .74f * (i / 4) + .075f * (i % 2 * 2 - 1);
                eggs.Oval(new(.02f + .08f * (i % 4 / 2), .655f, along), new(.047f, .055f, .047f), i % 3 == 0 ? 0xC98F62 : i % 3 == 1 ? Ivory : 0xE0B48C, 12);
            }
            var pile = eggs.Batch("Hen eggs");
            pile.localPosition = NestBox;
            eggs.Finish();
            EggNest.Add(art.transform, EggNest.Henhouse, NestBox + new Vector3(.02f, .85f, 0), new(.98f, .95f, 2.4f), pile.gameObject);

            var root = new GameObject("Edda's hens") { hideFlags = HideFlags.DontSave }.transform;
            root.SetParent(art.transform, false);
            var paint = new FarmMesh(root, owned);
            var flock = root.gameObject.AddComponent<Flock>();
            flock.Add(Bird.Hen(paint, root, Ivory, Cream), new(37.2f, .03f, -155.6f), 54);
            flock.Add(Bird.Hen(paint, root, 0xA9562F, 0x7E3B24), new(38.7f, .03f, -154.3f), 155);
            flock.Add(Bird.Hen(paint, root, Ivory, Cream), new(40.4f, .03f, -155.5f), -35);
            flock.Add(Bird.Hen(paint, root, 0x4C4A55, 0x36343F), new(36.3f, .03f, -153.6f), 230);
            flock.Add(Bird.Hen(paint, root, 0xD9A05B, 0xB77B3E), new(40.9f, .03f, -153.4f), 100);
            flock.Add(Bird.Rooster(paint, root), new(38.9f, .03f, -156.6f), 10);
            paint.Finish();
            flock.Settle(FlockKind.Hens);
        }
    }
}
