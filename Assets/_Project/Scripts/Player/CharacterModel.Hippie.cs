using UnityEngine;
using Style = ProteinUnderground.World.NpcAppearance;

namespace ProteinUnderground.Player
{
    /// <summary>
    /// The Ministry's keenest supporters: dyed hair, hippie clothes and no muscle whatsoever. Built from the same cloth and
    /// torso rings as the rest of the wardrobe (see the Fancy part).
    /// </summary>
    public sealed partial class CharacterModel
    {
        const float Scrawny = .65f;

        /// <summary>How far below no muscle at all: the body's growth simply runs backwards.</summary>
        float m_Thinness;

        static readonly Color Suede = new(.55f, .33f, .17f);
        static readonly Color[] Petals = { new(.98f, .36f, .5f), new(1, .82f, .25f), new(.98f, .97f, .92f), new(.62f, .42f, .9f), new(1, .55f, .2f) };

        void Starve()
        {
            m_Thinness = Scrawny;
            foreach (int s in Sides)
            {
                Oval(m_Head, "Eye bag", Color.Lerp(m_Skin, Blush * .7f, .55f), new(s * .045f, -.02f, .101f), new(.046f, .013f, .014f), s * 6);
                // The arms shrink faster than the shoulders they hang from.
                var arm = m_Arms[(s + 1) / 2];
                m_Growth.Add(_ => arm.localPosition += Vector3.right * (s * .052f * m_Thinness));
            }
            // Hollow cheeks: pull the face in below the cheekbones, and any beard with it.
            foreach (Transform part in m_Head)
            {
                if (part.name is not ("Face" or "Full beard" or "Goatee" or "Moustache") || !part.TryGetComponent<MeshFilter>(out var filter)) continue;
                var points = filter.sharedMesh.vertices;
                for (int i = 0; i < points.Length; i++)
                    if (points[i].y < 0) points[i].x *= 1 - .17f * Mathf.Exp(-Mathf.Pow((points[i].y + .085f) / .04f, 2));
                filter.sharedMesh.vertices = points;
                filter.sharedMesh.RecalculateNormals();
            }
            m_UpperBody.Find("Neck").localScale = new Vector3(.82f, 1, .74f); // or it shows through the shirt
            ApplyGrowth();
        }

        // ---------------------------------------------------------------- clothes

        void HippieOutfit(in Style style)
        {
            var main = style.shirt;
            var accent = style.accent;
            switch (style.clothes)
            {
                case Style.Outfit.TieDye:
                    // Wobbly rings from the middle of the chest, and the same on the back.
                    var dyes = new[] { accent, Color.Lerp(main, Color.white, .6f), Petals[1], Color.Lerp(accent, main, .5f), Petals[0] };
                    foreach (float middle in new[] { 0, Mathf.PI })
                        for (int i = 0; i < dyes.Length; i++) DyeRing(dyes[i], middle, i * .042f, i * .042f + .032f);
                    break;
                case Style.Outfit.Poncho:
                    var light = Color.Lerp(accent, Cream, .55f);
                    PonchoBand("Poncho", main, 0, 1, 0);
                    PonchoBand("Lining", Shade(main, .7f), 0, 1, -.003f, true);
                    PonchoBand("Woven band", accent, .34f, .46f, .004f);
                    PonchoBand("Woven band", light, .5f, .56f, .004f);
                    PonchoBand("Woven band", accent, .74f, .88f, .004f);
                    // One zigzag strip: every other point hangs down.
                    Cloth(m_UpperBody, "Fringe", light, 2, 121, (r, c, t) => OnPoncho(r == 0 ? c % 2 == 0 ? 1.15f : 1.01f : .985f, c * Tau / 120, .003f, t));
                    break;
                case Style.Outfit.FringeVest:
                    var front = Open(1.02f, .5f, .3f);
                    Drape("Suede vest", Suede, .014f, .86f, 1.335f, front);
                    Cloth(m_UpperBody, "Vest fringe", Suede * .82f + Color.black * .18f, 2, 91, (r, c, t) =>
                    {
                        float y = r == 1 ? .872f : c % 2 == 0 ? .79f : .85f;
                        var (from, to) = front(.872f);
                        return OnTorso(Mathf.Lerp(from, to, c / 90f), y, .017f, t);
                    });
                    foreach (int s in Sides)
                    {
                        Patch(s * .62f, 1.2f, Petals[s > 0 ? 1 : 3]);
                        Patch(s * .8f, .96f, s > 0 ? accent : Petals[4]);
                    }
                    Patch(Mathf.PI, 1.17f, Petals[0]);
                    break;
                case Style.Outfit.MaxiDress:
                    Drape("Rope belt", accent, .008f, .95f, .975f, AllRound, 30, 4);
                    NarrowSkirt("Maxi skirt", main, AllRound, .5f, Hang(.085f), Hang(.13f), Hang(.17f), Hang(.33f), Hang(.36f), Hang(.39f),
                        Hang(.55f), Hang(.6f), Hang(.65f), Hang(.8f), Hang(.9f), Hang(.955f)); // every tier's rows, so they bend together
                    NarrowSkirt("Tier", accent, AllRound, .5f, Hang(.085f, .005f), Hang(.13f, .008f), Hang(.17f, .004f));
                    NarrowSkirt("Tier", Color.Lerp(accent, Cream, .5f), AllRound, .5f, Hang(.33f, .004f), Hang(.36f, .007f), Hang(.39f, .004f));
                    NarrowSkirt("Tier", accent, AllRound, .5f, Hang(.55f, .004f), Hang(.6f, .007f), Hang(.65f, .004f));
                    break;
            }
        }

        void DyeRing(Color colour, float middle, float inner, float outer) =>
            Cloth(m_UpperBody, "Tie-dye", colour, 3, 37, (r, c, t) =>
            {
                float turn = -c * Tau / 36;
                float reach = Mathf.Lerp(inner, outer, r / 2f) * (1 + .13f * Mathf.Sin(turn * 7 + outer * 40));
                float y = Mathf.Clamp(1.12f + reach * Mathf.Sin(turn), .9f, 1.335f);
                return OnTorso(middle + reach * Mathf.Cos(turn) / .13f, y, .0035f, t);
            });

        /// <summary>A sewn-on flower.</summary>
        void Patch(float phi, float y, Color colour)
        {
            for (int i = 0; i < 5; i++)
                Pin("Patch", colour, phi + .13f * Mathf.Sin(i * Tau / 5), y + .018f * Mathf.Cos(i * Tau / 5), .017f, new(.025f, .025f, .01f));
            Pin("Patch", Cream, phi, y, .021f, new(.018f, .018f, .01f));
        }

        /// <summary>A point on the poncho: <paramref name="down"/> runs from the neck (0) to the hem (1).</summary>
        static Vector3 OnPoncho(float down, float phi, float offset, float t)
        {
            float x = Mathf.Sin(phi), z = Mathf.Cos(phi);
            float inside = Mathf.Clamp01(1 - down);
            float hem = 1.03f - .17f * Mathf.Pow(Mathf.Abs(z), 1.5f); // points at the front and back
            float grown = t * Mathf.Min(1, down * 8);
            float fold = .012f * down * Mathf.Cos(phi * 6);
            float width = .07f + .175f * (1 - Mathf.Pow(inside, 7)) + .1f * grown + fold + offset;
            float depth = .064f + .118f * (1 - Mathf.Pow(inside, 5)) + .045f * grown + fold + offset;
            return new Vector3(x * width, Mathf.LerpUnclamped(1.352f, hem, down) + .02f * t * inside, z * depth);
        }

        void PonchoBand(string label, Color colour, float top, float bottom, float offset, bool inside = false)
        {
            int rows = Mathf.Max(3, Mathf.CeilToInt((bottom - top) * 18));
            Cloth(m_UpperBody, label, colour, rows, 49, (r, c, t) => OnPoncho(Mathf.Lerp(bottom, top, r / (rows - 1f)), (inside ? 48 - c : c) * Tau / 48, offset, t));
        }

        /// <summary>The maxi dress at a height, a little further out for the tiers.</summary>
        static Ring Hang(float y, float offset = 0)
        {
            float down = Mathf.InverseLerp(.955f, .09f, y);
            float width = Mathf.Lerp(.14f, .205f, Mathf.Pow(down, .8f)) + offset;
            float depth = Mathf.Lerp(.1f, .2f, Mathf.Pow(down, .8f)) + offset;
            return new Ring(width, y, depth, maxW: width + .02f, maxD: depth + .02f);
        }

        // Straight to the knee, then a great deal of trouser. Offset outwards, so the two hems don't run into each other.
        void BellBottoms(Transform leg, Transform knee, int side, Color colour) =>
            Shape(leg, knee, "Bell-bottoms", colour,
                new(.074f, -.745f, .112f, side * .022f, .01f, maxW: .076f, maxD: .114f), new(.071f, -.7f, .102f, side * .02f, .006f, maxW: .073f, maxD: .105f),
                new(.061f, -.61f, .078f, side * .011f, maxW: .076f, maxD: .096f), new(.053f, -.52f, .06f, side * .004f, maxW: .083f, maxD: .092f),
                new(.053f, -.45f, .057f, 0, -.004f, maxW: .083f, maxD: .09f), new(.053f, -.39f, .058f, 0, .004f, maxW: .08f, maxD: .086f),
                new(.06f, -.285f, .066f, maxW: .1f, maxD: .108f), new(.067f, -.2f, .075f, maxW: .112f, maxD: .124f),
                new(.073f, -.095f, .082f, maxW: .103f, maxD: .116f), new(.073f, -.008f, .081f, maxW: .094f, maxD: .106f),
                new(.059f, .049f, .068f, maxW: .078f, maxD: .086f));

        void BuildSandal(Transform foot)
        {
            Shape(foot, "Cork sole", new Color(.72f, .52f, .32f), new(.05f, 0, .119f), new(.054f, .008f, .124f), new(.053f, .026f, .122f));
            Shape(foot, "Foot", m_Skin, new(.044f, .024f, .106f), new(.045f, .038f, .104f), new(.04f, .058f, .08f, 0, -.018f),
                new(.034f, .095f, .05f, 0, -.036f), new(.031f, .15f, .037f, 0, -.036f));
            for (int i = 0; i < 5; i++)
                Oval(foot, "Toe", m_Skin, new((i - 2) * .018f, .036f, .1f - .006f * Mathf.Abs(i - 2)), new(.019f, .02f, .034f));
            Oval(foot, "Strap", Suede, new(0, .045f, .045f), new(.104f, .08f, .028f));
            Oval(foot, "Strap", Suede, new(0, .06f, -.007f), new(.1f, .126f, .028f));
        }

        // ---------------------------------------------------------------- beads, flowers and tinted glasses

        /// <summary>A point on a long string of beads round the neck: 0 is the pendant, half a turn the nape. Lies on whatever they wear.</summary>
        Vector3 OnString(Style.Outfit clothes, float phi, float t)
        {
            bool poncho = clothes == Style.Outfit.Poncho;
            float low = Mathf.Pow(.5f + .5f * Mathf.Cos(phi), 3);
            float at = poncho ? Mathf.Lerp(.09f, .36f, low) : 1.334f - .17f * low;
            Vector3 Surface(float angle, float offset) => poncho ? OnPoncho(at, angle, offset, t) : OnTorso(angle, at, offset, t);
            float half = Surface(Mathf.PI / 2, 0).x;
            float angle = Mathf.Asin(Mathf.Clamp(Mathf.Sin(phi) * Mathf.Min(.084f, half) / half, -1, 1));
            return Surface(Mathf.Cos(phi) < 0 ? Mathf.PI - angle : angle, clothes == Style.Outfit.FringeVest ? .017f : .009f);
        }

        void PeaceBeads(Style.Outfit clothes)
        {
            const int beads = 30;
            for (int i = 1; i < beads; i++)
            {
                float phi = i * Tau / beads;
                var bead = Oval(m_UpperBody, "Bead", i % 3 == 0 ? Petals[i / 3 % Petals.Length] : WoodBrown, OnString(clothes, phi, 0), Vector3.one * .02f);
                m_Growth.Add(t => bead.localPosition = OnString(clothes, phi, t));
            }
            var pendant = Pivot(m_UpperBody, "Peace sign", OnString(clothes, 0, 0));
            m_Growth.Add(t => pendant.localPosition = OnString(clothes, 0, t));
            Oval(pendant, "Medallion", Gold, new(0, -.032f, 0), new(.07f, .07f, .014f));
            Oval(pendant, "Peace sign", Ink, new(0, -.032f, .006f), new(.008f, .06f, .006f));
            foreach (int s in Sides) Oval(pendant, "Peace sign", Ink, new(s * .011f, -.044f, .006f), new(.008f, .036f, .006f), s * 45);
        }

        void FlowerCrown()
        {
            const int flowers = 10;
            for (int i = 0; i < flowers; i++)
            {
                float turn = i * Tau / flowers;
                var outwards = new Vector3(Mathf.Sin(turn), .3f, Mathf.Cos(turn)).normalized;
                var at = new Vector3(Mathf.Sin(turn) * .132f, .098f, -.008f + Mathf.Cos(turn) * .13f);
                Blossom(m_Head, Petals[i % Petals.Length], at, Quaternion.LookRotation(outwards), i % 2 == 0 ? .043f : .035f);
                Oval(m_Head, "Flower heart", i % Petals.Length == 1 ? WoodBrown : Gold, at + outwards * .009f, Vector3.one * .021f);
                turn += Tau / flowers / 2;
                Oval(m_Head, "Leaf", new Color(.3f, .6f, .24f), new(Mathf.Sin(turn) * .128f, .092f, -.008f + Mathf.Cos(turn) * .126f), new(.04f, .024f, .04f));
            }
        }

        /// <summary>Five round petals in one piece, facing its own +Z.</summary>
        void Blossom(Transform parent, Color colour, Vector3 at, Quaternion facing, float size)
        {
            const int edge = 40;
            var points = new Vector3[edge * 2 + 2];
            var faces = new System.Collections.Generic.List<int>();
            points[edge * 2] = new(0, 0, size * .12f);
            points[edge * 2 + 1] = new(0, 0, -size * .2f);
            for (int i = 0; i < edge; i++)
            {
                float turn = i * Tau / edge;
                var rim = new Vector3(Mathf.Cos(turn), Mathf.Sin(turn)) * (size * (.5f + .5f * Mathf.Sqrt(Mathf.Abs(Mathf.Cos(turn * 2.5f)))));
                points[i] = rim * .6f + Vector3.forward * (size * .2f);
                points[edge + i] = rim;
                int next = (i + 1) % edge;
                faces.AddRange(new[] { edge * 2, i, next, i, edge + i, edge + next, i, edge + next, next, edge * 2 + 1, edge + next, edge + i });
            }
            var flower = CreatePart(parent, "Flower", colour, points, faces);
            flower.localPosition = at;
            flower.localRotation = facing;
        }

        void TeaShades(Color tint)
        {
            Oval(m_Head, "Bridge", Gold, new(0, .015f, .138f), new(.034f, .007f, .008f));
            foreach (int s in Sides)
            {
                var frame = Pivot(m_Head, "Spectacles", new Vector3(.046f * s, .007f, .134f));
                frame.localRotation = Quaternion.Euler(0, s * 11, 0);
                Oval(frame, "Tinted lens", tint, Vector3.zero, new(.076f, .076f, .012f));
                Oval(frame, "Glint", Color.Lerp(tint, Color.white, .7f), new(-.014f, .015f, .006f), new(.011f, .026f, .003f), -36);
                Rim(frame, Gold, .036f, .041f);
                var arm = Oval(m_Head, "Temple bar", Gold, new(.103f * s, .012f, .061f), new(.006f, .007f, .137f));
                arm.localRotation = Quaternion.Euler(0, -s * 14, 0);
            }
        }

        // ---------------------------------------------------------------- hair

        void HippieHair(Style.Hair style, bool covered, bool band)
        {
            switch (style)
            {
                case Style.Hair.Dreads:
                    const int locks = 17;
                    for (int i = 0; i < locks; i++)
                    {
                        float phi = Mathf.Lerp(1.2f, Tau - 1.2f, i / (locks - 1f));
                        float x = Mathf.Sin(phi) * .118f, z = -.012f + Mathf.Cos(phi) * .116f;
                        float end = -.2f - .035f * (i * 2 % 3);
                        Shape(m_Head, "Dreadlock", Shade(Hair, .86f + .12f * (i % 3)),
                            new(.007f, end, .007f, x * 1.2f, z * 1.12f), new(.016f, end + .022f, .016f, x * 1.21f, z * 1.13f),
                            new(.018f, end * .55f, .018f, x * 1.25f, z * 1.17f), new(.017f, end * .2f, .017f, x * 1.2f, z * 1.14f),
                            new(.02f, .04f, .02f, x * 1.08f, z * 1.05f), new(.015f, .115f, .015f, x * .82f, z * .82f));
                        if (i % 3 == 1) Oval(m_Head, "Hair bead", i % 2 == 0 ? Gold : Cream, new(x * 1.22f, end + .05f, z * 1.14f), new(.042f, .024f, .042f));
                    }
                    if (covered) break;
                    for (int i = -3; i <= 3; i++)
                    {
                        var strand = Oval(m_Head, "Dreadlock", Shade(Hair, .9f + .12f * (Mathf.Abs(i) % 2)), new(i * .032f, .165f - .005f * i * i, -.012f), new(.036f, .04f, .19f));
                        strand.localRotation = Quaternion.Euler(-2, i * 4, 0);
                    }
                    break;
                case Style.Hair.Mohawk:
                    if (covered) break;
                    for (int i = 0; i < 10; i++)
                    {
                        float lean = Mathf.Lerp(48, -118, i / 9f);
                        var up = Quaternion.Euler(lean, 0, 0);
                        float height = .17f - .045f * Mathf.Abs(i - 3.5f) / 5.5f;
                        var spike = Oval(m_Head, "Mohawk", Shade(Hair, i % 2 == 0 ? 1 : 1.18f), new Vector3(0, .03f, -.012f) + up * Vector3.up * .175f, new(.04f, height, .062f));
                        spike.localRotation = up;
                    }
                    break;
                case Style.Hair.SpaceBuns:
                    foreach (int s in Sides)
                    {
                        for (int i = 0; i < 3; i++)
                            Oval(m_Head, "Loose strand", Shade(Hair, 1 + .08f * i), new(s * (.112f + .004f * i), .02f - .05f * i, .045f - .012f * i), new(.03f, .085f, .034f), -s * 5);
                        if (covered) continue;
                        var bun = new Vector3(s * .096f, .188f, -.022f);
                        Oval(m_Head, "Bun", Hair, bun, new(.112f, .104f, .112f));
                        Oval(m_Head, "Bun twist", Shade(Hair, 1.16f), bun + new Vector3(s * .012f, .024f, .012f), new(.08f, .072f, .08f));
                        Oval(m_Head, "Hair tie", Petals[1], new(s * .078f, .146f, -.018f), new(.08f, .024f, .08f), -s * 26);
                    }
                    break;
                case Style.Hair.Curtains:
                    Tresses("Crown", .94f, (.045f, .132f, .128f, -.006f, 1.02f), (.075f, .127f, .124f, -.004f, .95f), (.11f, .123f, .121f, -.004f, .7f),
                        (.16f, .074f, .074f, -.006f, .16f), (.178f, .004f, .004f, -.006f, 0));
                    // Long, wavy and never cut. The ends are still an older colour.
                    const int strands = 17;
                    var ends = Color.Lerp(Hair, Petals[1], .55f);
                    for (int i = 0; i < strands; i++)
                    {
                        float phi = Mathf.Lerp(1.02f, Tau - 1.02f, i / (strands - 1f));
                        float tip = -.36f - .03f * (i * 2 % 3), dip = -.24f - .022f * (i * 5 % 4);
                        Ring Along(float y, float reach, float thick)
                        {
                            float turn = phi + .07f * Mathf.Sin(y * 34 + i * 1.9f) * Mathf.InverseLerp(.05f, -.12f, y);
                            return new(thick, y, thick * .8f, Mathf.Sin(turn) * reach, -.01f + Mathf.Cos(turn) * reach);
                        }
                        var lockRings = new System.Collections.Generic.List<Ring> { Along(dip, .139f, .027f), Along(-.2f, .143f, .029f), Along(-.15f, .143f, .029f),
                            Along(-.1f, .142f, .029f), Along(-.05f, .139f, .029f), Along(0, .135f, .028f), Along(.04f, .126f, .026f) };
                        if (band || covered) lockRings.Add(Along(.068f, .114f, .02f)); // tucked under it
                        else lockRings.AddRange(new[] { Along(.08f, .118f, .026f), Along(.12f, .097f, .025f), Along(.155f, .06f, .022f), Along(.178f, .02f, .008f) });
                        Shape(m_Head, "Long lock", Shade(Hair, .88f + .1f * (i * 2 % 3)), lockRings.ToArray());
                        Shape(m_Head, "Dipped end", Shade(ends, .9f + .08f * (i * 2 % 3)), Along(tip, .128f, .003f), Along(tip + .025f, .131f, .015f), Along(-.315f, .135f, .023f), Along(dip + .004f, .139f, .0285f));
                    }
                    break;
            }
        }
    }
}
