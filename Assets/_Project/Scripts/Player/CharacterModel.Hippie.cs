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
        const float Scrawny = .42f;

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
                Oval(m_Head, "Hollow cheek", Color.Lerp(m_Skin, Blush * .8f, .4f), new(s * .074f, -.074f, .07f), new(.032f, .06f, .034f), s * 14);
            }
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
                    Skirt("Maxi skirt", main, AllRound, Hang(.09f), Hang(.28f), Hang(.47f), Hang(.66f), Hang(.82f), Hang(.955f));
                    Skirt("Tier", accent, AllRound, Hang(.085f, .005f), Hang(.13f, .008f), Hang(.17f, .004f));
                    Skirt("Tier", Color.Lerp(accent, Cream, .5f), AllRound, Hang(.33f, .004f), Hang(.36f, .007f), Hang(.39f, .004f));
                    Skirt("Tier", accent, AllRound, Hang(.55f, .004f), Hang(.6f, .007f), Hang(.65f, .004f));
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
            float hem = .93f - .15f * Mathf.Pow(Mathf.Abs(z), 1.5f); // points at the front and back
            float grown = t * Mathf.Min(1, down * 8);
            float fold = .012f * down * Mathf.Cos(phi * 6);
            float width = .07f + .215f * (1 - Mathf.Pow(inside, 7)) + .1f * grown + fold + offset;
            float depth = .064f + .115f * (1 - Mathf.Pow(inside, 5)) + .045f * grown + fold + offset;
            return new Vector3(x * width, Mathf.LerpUnclamped(1.352f, hem, down) + .02f * t * inside, z * depth);
        }

        void PonchoBand(string label, Color colour, float top, float bottom, float offset)
        {
            int rows = Mathf.Max(3, Mathf.CeilToInt((bottom - top) * 18));
            Cloth(m_UpperBody, label, colour, rows, 49, (r, c, t) => OnPoncho(Mathf.Lerp(bottom, top, r / (rows - 1f)), c * Tau / 48, offset, t));
        }

        /// <summary>The maxi dress at a height, a little further out for the tiers.</summary>
        static Ring Hang(float y, float offset = 0)
        {
            float down = Mathf.InverseLerp(.955f, .09f, y);
            float width = Mathf.Lerp(.133f, .222f, Mathf.Pow(down, .8f)) + offset;
            float depth = Mathf.Lerp(.094f, .205f, Mathf.Pow(down, .8f)) + offset;
            return new Ring(width, y, depth, maxW: width + .04f, maxD: depth + .035f);
        }

        // Straight to the knee, then a great deal of trouser. Offset outwards, so the two hems don't run into each other.
        void BellBottoms(Transform leg, Transform knee, int side, Color colour) =>
            Shape(leg, knee, "Bell-bottoms", colour,
                new(.074f, -.745f, .112f, side * .022f, .01f, maxW: .076f, maxD: .114f), new(.071f, -.7f, .102f, side * .02f, .006f, maxW: .073f, maxD: .105f),
                new(.061f, -.61f, .078f, side * .011f, maxW: .071f, maxD: .09f), new(.053f, -.52f, .06f, side * .004f, maxW: .073f, maxD: .082f),
                new(.053f, -.45f, .057f, 0, -.004f, maxW: .076f, maxD: .081f), new(.053f, -.39f, .058f, 0, .004f, maxW: .068f, maxD: .074f),
                new(.06f, -.285f, .066f, maxW: .09f, maxD: .096f), new(.067f, -.2f, .075f, maxW: .101f, maxD: .112f),
                new(.073f, -.095f, .082f, maxW: .103f, maxD: .116f), new(.073f, -.008f, .081f, maxW: .094f, maxD: .106f),
                new(.059f, .049f, .068f, maxW: .078f, maxD: .086f));

        void BuildSandal(Transform foot)
        {
            Shape(foot, "Cork sole", new Color(.72f, .52f, .32f), new(.05f, 0, .119f), new(.054f, .008f, .124f), new(.053f, .026f, .122f));
            Shape(foot, "Foot", m_Skin, new(.044f, .024f, .106f), new(.045f, .038f, .104f), new(.04f, .058f, .08f, 0, -.018f),
                new(.034f, .095f, .05f, 0, -.036f), new(.031f, .15f, .037f, 0, -.036f));
            for (int i = 0; i < 5; i++)
                Oval(foot, "Toe", m_Skin, new((i - 2) * .018f, .036f, .1f - .006f * Mathf.Abs(i - 2)), new(.019f, .02f, .034f));
            Oval(foot, "Strap", Suede, new(0, .046f, .045f), new(.1f, .036f, .034f));
            Oval(foot, "Strap", Suede, new(0, .066f, -.005f), new(.092f, .04f, .03f));
        }

        // ---------------------------------------------------------------- beads, flowers and tinted glasses

        void PeaceBeads()
        {
            for (int i = 0; i < 28; i++)
            {
                float phi = i * Tau / 28;
                float y = 1.349f - .16f * Mathf.Pow(.5f + .5f * Mathf.Cos(phi), 5);
                Pin("Bead", i % 3 == 0 ? Petals[i % Petals.Length] : WoodBrown, phi, y, .024f, Vector3.one * .021f);
            }
            Pin("Peace sign", Gold, 0, 1.155f, .026f, new(.07f, .07f, .012f));
            Pin("Peace sign", Ink, 0, 1.155f, .032f, new(.008f, .06f, .006f));
            foreach (int s in Sides) Pin("Peace sign", Ink, s * .085f, 1.143f, .031f, new(.008f, .036f, .006f), s * 45);
        }

        void FlowerCrown()
        {
            for (int i = 0; i < 12; i++)
            {
                float turn = i * Tau / 12;
                var at = new Vector3(Mathf.Sin(turn) * .127f, .102f, -.006f + Mathf.Cos(turn) * .126f);
                Oval(m_Head, "Leaf", new Color(.3f, .6f, .24f), at + Vector3.down * .012f, new(.05f, .022f, .05f));
                Oval(m_Head, "Flower", Petals[i % Petals.Length], at, new(.052f, .044f, .052f));
                Oval(m_Head, "Flower heart", i % Petals.Length == 1 ? WoodBrown : Gold, at + new Vector3(Mathf.Sin(turn), .25f, Mathf.Cos(turn)) * .023f, Vector3.one * .018f);
            }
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

        void HippieHair(Style.Hair style, bool covered)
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
                        var strand = Oval(m_Head, "Dreadlock", Shade(Hair, .9f + .12f * (Mathf.Abs(i) % 2)), new(i * .032f, .165f - .005f * i * i, -.012f), new(.036f, .04f, .22f));
                        strand.localRotation = Quaternion.Euler(-5, i * 4, 0);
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
                    Tresses("Long hair", .94f, (-.36f, .108f, .05f, -.1f, 1.62f), (-.3f, .122f, .064f, -.094f, 1.55f), (-.2f, .134f, .092f, -.066f, 1.36f), (-.1f, .138f, .12f, -.036f, 1.16f),
                        (-.02f, .134f, .13f, -.02f, 1.08f), (.05f, .138f, .135f, -.014f, 1), (.11f, .124f, .122f, -.01f, .7f), (.16f, .074f, .074f, -.01f, .16f), (.178f, .004f, .004f, -.01f, 0));
                    // The old colour is still growing out, or the new one ran out.
                    Tresses("Dipped ends", 1.5f, (-.385f, .1f, .044f, -.102f, 1.66f), (-.36f, .113f, .055f, -.1f, 1.6f), (-.3f, .127f, .069f, -.094f, 1.53f), (-.245f, .13f, .08f, -.081f, 1.45f));
                    break;
            }
        }
    }
}
