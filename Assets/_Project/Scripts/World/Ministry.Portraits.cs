using UnityEngine;

namespace ProteinUnderground.World
{
    /// <summary>
    /// The paintings of the Minister. He is the same model that walks through town (<see cref="MinisterThymeModel.Bust"/>), pressed
    /// nearly flat, so it is unmistakably him. Whatever he is painted doing, he has never done.
    /// </summary>
    public sealed partial class Ministry
    {
        // In metres, inside the frame. He is sculpted in centimetres, and cut off where the frame begins.
        const float PaintingWidth = 1.16f, PaintingHeight = 1.5f, PaintingScale = .0144f, Waist = 126f;

        /// <summary><paramref name="yaw"/>: which way he looks. <paramref name="what"/>: 0 the harvest, 1 the ham, 2 the water, 3 the plate.</summary>
        void Portrait(Vector3 at, float yaw, int what, float size = 1f)
        {
            var picture = new GameObject("Portrait of Minister Thyme") { hideFlags = HideFlags.DontSave }.transform;
            picture.SetParent(model, false);
            picture.SetLocalPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            picture.localScale = Vector3.one * size;
            Canvas(picture, what);

            // Flat like paint, but with a little relief for the light to find.
            var paint = new GameObject("Oils") { hideFlags = HideFlags.DontSave }.transform;
            paint.SetParent(picture, false);
            paint.localPosition = new Vector3(0f, -PaintingHeight / 2f - Waist * PaintingScale, .05f);
            paint.localScale = new Vector3(PaintingScale, PaintingScale, PaintingScale * .14f);
            var turned = new GameObject("Three-quarter view") { hideFlags = HideFlags.DontSave }.transform;
            turned.SetParent(paint, false);
            float turn = what switch { 0 => -16f, 1 => 18f, 2 => -20f, _ => 12f };
            turned.localRotation = Quaternion.Euler(0f, turn, 0f);
            var him = MeshAt(turned);
            MinisterThymeModel.Bust(him, Waist, new Vector3(-4f, turn * .3f, turn > 0f ? -4f : 4f), what == 1 ? .2f : 1f);
            him.Finish();

            var props = MeshAt(paint);
            props.Floor = Waist;
            Props(props, what);
            props.Batch("Props");
            props.Finish();
        }

        void Canvas(Transform picture, int what)
        {
            var c = MeshAt(picture);
            const float w = PaintingWidth, h = PaintingHeight, rim = .11f;
            var (sky, ground, line) = what switch
            {
                0 => (0xa9d3d8, 0xd9b04c, -.12f), 1 => (0x7a3b34, 0xd9cdb0, -.4f), 2 => (0x2f5d74, 0x2f5d74, -.4f), _ => (0x6d7f5c, 0x54402f, -.42f),
            };
            c.Box(new(0f, 0f, 0f), new(w, h, .06f), sky, 0f);
            c.Box(new(0f, (-h / 2f + line) / 2f, .004f), new(w, line + h / 2f, .06f), ground, 0f);
            foreach (int s in Sides)
            {
                // A heavy gilt frame with a dark inner edge and a rosette on every corner.
                c.Box(new(s * (w + rim) / 2f, 0f, .05f), new(rim, h + rim * 2f, .16f), Gold, .03f);
                c.Box(new(0f, s * (h + rim) / 2f, .05f), new(w + rim * 2f, rim, .16f), Gold, .03f);
                c.Box(new(s * (w / 2f - .012f), 0f, .05f), new(.024f, h, .13f), Wood, 0f);
                c.Box(new(0f, s * (h / 2f - .012f), .05f), new(w, .024f, .13f), Wood, 0f);
                foreach (int t in Sides)
                    c.Oval(new(s * (w + rim) / 2f, t * (h + rim) / 2f, .13f), new(.085f, .085f, .035f), 0xffd273, 16);
            }
            switch (what)
            {
                case 0: // sun, hills and rows of something that was planted by somebody else
                    c.Oval(new(.36f, .5f, .03f), new(.12f, .12f, .006f), 0xffe9a3, 24);
                    c.Oval(new(-.3f, -.14f, .03f), new(.27f, .16f, .006f), 0x7da24c, 24);
                    c.Oval(new(.28f, -.15f, .03f), new(.29f, .12f, .006f), 0x8fb255, 24);
                    c.Box(new(0f, -.43f, .005f), new(w, .62f, .06f), 0xd9b04c, 0f);
                    for (int i = -3; i <= 3; i++)
                        c.Box(new(i * .17f, -.42f, .01f), new(.03f, .62f, .06f), 0xb98d34, 0f, new(0f, 0f, i * 5f));
                    break;
                case 1: // the ring
                    for (int i = 0; i < 3; i++)
                        c.Box(new(0f, .02f - i * .15f, .012f), new(w, .028f, .06f), i == 1 ? 0xe9e2cc : 0xd8432f, 0f);
                    foreach (int s in Sides)
                        c.Box(new(s * .5f, -.2f, .016f), new(.06f, .62f, .06f), 0xe9e2cc, 0f);
                    break;
                case 2: // a blueprint of a drop
                    for (int i = -4; i <= 4; i++)
                    {
                        c.Box(new(i * .14f, 0f, .008f), new(.005f, h, .06f), 0x5688a0, 0f);
                        c.Box(new(0f, i * .17f, .009f), new(w, .005f, .06f), 0x5688a0, 0f);
                    }
                    c.Oval(new(-.38f, .38f, .034f), new(.075f, .085f, .004f), 0xa9dbe6, 20);
                    c.Box(new(-.38f, .45f, .012f), new(.08f, .08f, .05f), 0xa9dbe6, 0f, new(0f, 0f, 45f));
                    break;
                default: // curtains, and a table laid for one
                    foreach (int s in Sides)
                    for (int i = 0; i < 4; i++)
                        c.Box(new(s * (.55f - i * .055f), .1f, .008f + (i % 2) * .006f), new(.06f, h - .2f, .06f), i % 2 == 0 ? 0x7c2430 : 0x9c2f35, 0f);
                    break;
            }
            c.Batch("Canvas and frame");
            c.Finish();
        }

        static void Props(FarmMesh p, int what)
        {
            const float right = 25f, front = 26f; // clear of his lapels
            switch (what)
            {
                case 0: // a sheaf of wheat, held like a stranger's baby
                {
                    var hand = new Vector3(-right - 3f, 142f, front);
                    for (int i = -3; i <= 3; i++)
                    {
                        var top = hand + new Vector3(i * 2.7f, 22f - Mathf.Abs(i) * 1.6f, -3f);
                        p.Tube(0xc79a3a, .55f, hand + new Vector3(-i * 1.6f, -16f, -3f), hand + Vector3.back * 3f, top);
                        for (int k = 0; k < 4; k++)
                            foreach (int s in Sides)
                                p.Oval(top + new Vector3(i * .5f * k + s * 1.2f, k * 2.6f, 0f), new(1f, 2f, .9f), k % 2 == 0 ? 0xf2cf6b : 0xe6b94a, 10, new(0f, 0f, -s * 28f - i * 6f));
                    }
                    MinisterThymeModel.RaisedHand(p, hand);
                    break;
                }
                case 1: // gloves up. The ham is winning
                {
                    var glove = new Vector3(-right, 152f, front);
                    p.Tube(0x14433f, 4.4f, glove + new Vector3(2f, -34f, -4f), glove + new Vector3(0f, -10f, -1f));
                    p.Tube(0xfffae1, 5.2f, glove + new Vector3(0f, -11f, -1f), glove + new Vector3(0f, -6f, 0f));
                    p.Oval(glove, new(8f, 8.6f, 7f), 0xc8392b, 24);
                    p.Oval(glove + new Vector3(5.6f, -1.5f, 5f), new(3.2f, 5f, 3.4f), 0xdc5242, 18, new(0f, 0f, 18f));
                    var ham = new Vector3(right + 1f, 152f, front);
                    p.Tube(0xe9e2cc, 1.2f, ham + Vector3.up * 14f, ham + Vector3.up * 60f);
                    p.Oval(ham, new(9.5f, 12.5f, 7f), 0xd98a78, 26);
                    p.Oval(ham + new Vector3(0f, -2.5f, 3f), new(8f, 8.4f, 5.4f), 0xe9a594, 24);
                    p.Oval(ham + new Vector3(0f, -4.5f, 6.4f), new(4.6f, 4.4f, 2.6f), 0xf6ddcf, 20);
                    p.Oval(ham + new Vector3(0f, -4.5f, 8.6f), new(1.5f, 1.5f, 1f), 0xfff8e6, 14);
                    p.Tube(0xfff8e6, 1.9f, ham + Vector3.up * 10f, ham + Vector3.up * 17f);
                    break;
                }
                case 2: // a glass of it
                {
                    var hand = new Vector3(right, 146f, front);
                    p.Profile(0xcfeaf0, 180f, (152f, .1f, .1f, 0f), (152f, 5f, 5f, 0f), (172f, 6.4f, 6.4f, 0f), (172f, .1f, .1f, 0f));
                    p.Batch("Glass").localPosition = new Vector3(right, -4f, front - 6f);
                    p.Profile(0x6fbdd6, 180f, (153.4f, .1f, .1f, 0f), (153.4f, 4.6f, 5.6f, 0f), (166f, 5.4f, 6.5f, 0f), (166f, .1f, .1f, 0f));
                    p.Batch("Water").localPosition = new Vector3(right, -4f, front - 6f);
                    MinisterThymeModel.RaisedHand(p, hand);
                    break;
                }
                default: // an empty plate, and a very clean fork
                {
                    var plate = new Vector3(right, 142f, front);
                    MinisterThymeModel.RaisedHand(p, plate + new Vector3(0f, -9f, 0f));
                    p.Oval(plate + Vector3.up * 4f, new(11f, 11f, 2f), 0xfff8e6, 30);
                    p.Oval(plate + new Vector3(0f, 4f, 2.2f), new(7.4f, 7.4f, 1f), 0xddd3bb, 26);
                    p.Oval(plate + new Vector3(0f, 4f, 3f), new(6.6f, 6.6f, .7f), 0xfff8e6, 26);
                    var fork = new Vector3(-right, 146f, front);
                    p.Tube(0xc9d2d6, .8f, fork + new Vector3(0f, -8f, 5f), fork + new Vector3(0f, 14f, 5f));
                    p.Box(fork + new Vector3(0f, 15f, 5f), new(5.4f, 2f, 1.4f), 0xc9d2d6, .4f);
                    for (int i = -1; i <= 1; i++)
                        p.Box(fork + new Vector3(i * 2.1f, 19f, 5f), new(.9f, 8f, 1.2f), 0xc9d2d6, .3f);
                    MinisterThymeModel.RaisedHand(p, fork);
                    break;
                }
            }
        }
    }
}
