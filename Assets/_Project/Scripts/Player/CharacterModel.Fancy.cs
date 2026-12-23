using System;
using UnityEngine;
using Style = ProteinUnderground.World.NpcAppearance;

namespace ProteinUnderground.Player
{
    /// <summary>
    /// The good wardrobe: Maple Heights and Crown Park. Jackets, bodices and jewellery are laid over the same torso rings as the
    /// shirt, so they follow every size. Skirts and coat tails are skinned to both legs, so they walk, sit and lift with them.
    /// </summary>
    public sealed partial class CharacterModel
    {
        const float Tau = 2 * Mathf.PI;
        static readonly Color Gold = new(1, .72f, .19f);
        static readonly Color Pearl = new(1, .95f, .86f);
        static readonly Color Satin = new(.2f, .19f, .25f);

        Transform m_Cane;
        float m_CaneReach = .265f; // further out beside a wide skirt
        Color m_HandColour;

        // The shirt, and what a jacket hangs from below the waist. Heights ascend.
        static readonly Ring[] Torso =
        {
            new(.136f, .881f, .092f, maxW: 0.164f, maxD: 0.111f),
            new(.134f, .91f, .092f, maxW: 0.158f, maxD: 0.11f),
            new(.129f, .929f, .088f, .003f, maxW: 0.156f, maxD: 0.107f),
            new(.133f, .942f, .093f, -.002f, maxW: 0.155f, maxD: 0.11f),
            new(.12f, .968f, .082f, maxW: 0.146f, maxD: 0.102f),
            new(.123f, .99f, .087f, .004f, maxW: 0.145f, maxD: 0.103f),
            new(.113f, 1.047f, .078f, maxW: 0.144f, maxD: 0.103f),
            new(.12f, 1.14f, .083f, maxW: 0.179f, maxD: 0.119f),
            new(.128f, 1.18f, .088f, maxW: 0.204f, maxD: 0.122f),
            new(.132f, 1.196f, .09f, maxW: 0.216f, maxD: 0.133f, chest: 0.019f),
            new(.14f, 1.235f, .095f, maxW: 0.235f, maxD: 0.143f, chest: 0.031f),
            new(.157f, 1.285f, .082f, maxW: 0.241f, maxD: 0.133f, rise: 0.008f, chest: 0.017f),
            new(.145f, 1.321f, .069f, maxW: 0.21f, maxD: 0.109f, rise: 0.017f, chest: 0.005f),
            new(.077f, 1.349f, .058f, maxW: 0.113f, maxD: 0.085f, rise: 0.025f),
            new(.053f, 1.356f, .052f, maxW: 0.076f, maxD: 0.073f, rise: 0.025f)
        };
        static readonly Ring CoatHem = new(.158f, .78f, .108f, maxW: .198f, maxD: .134f);
        static readonly Ring CoatHip = new(.15f, .85f, .102f, maxW: .183f, maxD: .122f);

        // ---------------------------------------------------------------- cloth

        /// <summary>A point over the torso at angle <paramref name="phi"/> from the front (positive towards +X), at this growth.</summary>
        Vector3 OnTorso(float phi, float y, float offset, float t)
        {
            Ring At(int i) => i < 0 ? i == -1 ? CoatHip : CoatHem : Torso[Mathf.Min(i, Torso.Length - 1)];
            int upper = -1;
            while (upper < Torso.Length - 1 && At(upper).Height < y) upper++;
            Ring a = At(upper - 1), b = At(upper);
            float k = Mathf.InverseLerp(a.Height, b.Height, y);
            float x = Mathf.Sin(phi), z = Mathf.Cos(phi);
            float chest = z > 0 ? Mathf.Lerp(a.Chest, b.Chest, k) * z : 0;
            float side = Mathf.Abs(x);
            float width = Mathf.LerpUnclamped(Mathf.Lerp(a.Width, b.Width, k), Mathf.Lerp(a.MaxWidth, b.MaxWidth, k), t);
            float depth = Mathf.LerpUnclamped(Mathf.Lerp(a.Depth, b.Depth, k), Mathf.Lerp(a.MaxDepth, b.MaxDepth, k), t);
            float pec = chest * Mathf.Sin(side * Mathf.PI) * t;
            if (m_Overgrowth > 0) // the same separation as the shirt
                pec += m_Overgrowth * chest * (Mathf.Sin(side * Mathf.PI) - .42f * Mathf.Exp(-80 * side * side)) * .52f;
            return new Vector3(x * (width + offset), y + t * Mathf.Lerp(a.Rise, b.Rise, k), z * (depth + offset) + pec);
        }

        /// <summary>A sheet of cloth from a formula: rows go up, columns go round from the front towards +X.</summary>
        Transform Cloth(Transform parent, string label, Color colour, int rows, int columns, Func<int, int, float, Vector3> at, bool grows = true)
        {
            var points = new Vector3[rows * columns];
            void Lay(float t)
            {
                for (int r = 0; r < rows; r++)
                for (int c = 0; c < columns; c++) points[r * columns + c] = at(r, c, t);
            }
            Lay(0);
            var part = CreatePart(parent, label, colour, points, Weave(rows, columns));
            if (!grows) return part;
            var mesh = part.GetComponent<MeshFilter>().sharedMesh;
            m_Growth.Add(t =>
            {
                Lay(t);
                mesh.vertices = points;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
            });
            return part;
        }

        static System.Collections.Generic.List<int> Weave(int rows, int columns)
        {
            var indices = new System.Collections.Generic.List<int>((rows - 1) * (columns - 1) * 6);
            for (int r = 1; r < rows; r++)
            for (int c = 1; c < columns; c++)
            {
                int d = r * columns + c, above = d - 1, right = d - columns, a = right - 1;
                indices.AddRange(new[] { a, d, above, a, right, d });
            }
            return indices;
        }

        /// <summary>Cloth on the torso between two angles per height. The edges turn in, so it reads as thick fabric.</summary>
        Transform Drape(string label, Color colour, float offset, float bottom, float top, Func<float, (float from, float to)> span,
            int columns = 30, int rows = 15) =>
            Cloth(m_UpperBody, label, colour, rows + 2, columns + 2, (r, c, t) =>
            {
                bool hem = r == 0 || r == rows + 1 || c == 0 || c == columns + 1;
                float y = Mathf.Lerp(bottom, top, Mathf.Clamp01((r - 1f) / (rows - 1)));
                var (from, to) = span(y);
                return OnTorso(Mathf.Lerp(from, to, Mathf.Clamp01((c - 1f) / (columns - 1))), y, hem ? .001f : offset, t);
            });

        /// <summary>A jacket front: closed below <paramref name="button"/>, opening to a V at the collar.</summary>
        static Func<float, (float, float)> Open(float button, float v, float closed = .05f, float cutaway = 0) => y =>
        {
            float gap = closed + v * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(button, 1.33f, y))
                + cutaway * Mathf.InverseLerp(button, .8f, y);
            return (gap, Tau - gap);
        };

        /// <summary>A small detail that stays on the chest as it grows.</summary>
        Transform Pin(string label, Color colour, float phi, float y, float offset, Vector3 size, float tilt = 0)
        {
            var part = Oval(m_UpperBody, label, colour, OnTorso(phi, y, offset, 0), size, tilt);
            part.localRotation = Quaternion.Euler(0, phi * Mathf.Rad2Deg, 0) * part.localRotation;
            m_Growth.Add(t => part.localPosition = OnTorso(phi, y, offset, t));
            return part;
        }

        /// <summary>A skirt or coat tails from the hips down. Each half follows its own leg and the middle hangs between them.</summary>
        void Skirt(string label, Color colour, Func<float, (float from, float to)> span, params Ring[] rings) => NarrowSkirt(label, colour, span, .95f, rings);

        /// <param name="between">How much of the width hangs between the legs. A narrow skirt needs less, or the knees come through.</param>
        void NarrowSkirt(string label, Color colour, Func<float, (float from, float to)> span, float between, params Ring[] rings)
        {
            const int columns = 40;
            int rows = rings.Length, sheet = rows * columns;
            Vector3 At(int r, int c, float t)
            {
                var ring = rings[r];
                var (from, to) = span(ring.Height);
                float phi = Mathf.Lerp(from, to, c / (columns - 1f));
                return new Vector3(Mathf.Sin(phi) * Mathf.LerpUnclamped(ring.Width, ring.MaxWidth, t), ring.Height,
                    ring.Z + Mathf.Cos(phi) * Mathf.LerpUnclamped(ring.Depth, ring.MaxDepth, t));
            }
            // Twice the points: the lining shows when they walk or sit.
            var points = new Vector3[sheet * 2];
            var weights = new BoneWeight[points.Length];
            for (int r = 0; r < rows; r++)
            for (int c = 0; c < columns; c++)
            {
                int i = r * columns + c;
                var p = points[i] = points[i + sheet] = At(r, c, 0);
                float leg = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.89f, .74f, p.y));
                float shin = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.53f, .41f, p.y));
                float right = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-between, between, p.x / rings[r].Width));
                // Above the knee the hips share the load. Below it nothing hangs from the hips any more, so four bones are enough.
                weights[i] = weights[i + sheet] = shin > 0
                    ? new BoneWeight
                    {
                        boneIndex0 = 1, weight0 = (1 - right) * (1 - shin), boneIndex1 = 2, weight1 = right * (1 - shin),
                        boneIndex2 = 3, weight2 = (1 - right) * shin, boneIndex3 = 4, weight3 = right * shin
                    }
                    : new BoneWeight
                    {
                        boneIndex0 = 0, weight0 = 1 - leg, boneIndex1 = 1, weight1 = (1 - right) * leg, boneIndex2 = 2, weight2 = right * leg
                    };
            }
            var faces = Weave(rows, columns);
            for (int i = 0, n = faces.Count; i < n; i += 3)
                faces.AddRange(new[] { faces[i] + sheet, faces[i + 2] + sheet, faces[i + 1] + sheet });
            var mesh = new Mesh { name = label, vertices = points, triangles = faces.ToArray() };
            var bones = new[] { m_Rig, m_Legs[0], m_Legs[1], m_Knees[0], m_Knees[1] };
            var bind = new Matrix4x4[bones.Length];
            for (int i = 0; i < 5; i++)
                bind[i] = Matrix4x4.Translate(-(i == 0 ? Vector3.zero : i < 3 ? bones[i].localPosition : bones[i - 2].localPosition + bones[i].localPosition));
            mesh.boneWeights = weights;
            mesh.bindposes = bind;
            mesh.RecalculateNormals();
            m_Meshes.Add(mesh);
            var skin = Pivot(m_Rig, label, Vector3.zero).gameObject.AddComponent<SkinnedMeshRenderer>();
            skin.rootBone = m_Rig;
            skin.bones = bones;
            skin.quality = SkinQuality.Bone4;
            skin.sharedMesh = mesh;
            skin.localBounds = new Bounds(new Vector3(0, .6f, 0), new Vector3(1.7f, 1.7f, 1.7f));
            Paint(skin, colour);
            m_Growth.Add(t =>
            {
                for (int r = 0; r < rows; r++)
                for (int c = 0; c < columns; c++) points[r * columns + c] = points[r * columns + c + sheet] = At(r, c, t);
                mesh.vertices = points;
                mesh.RecalculateNormals();
            });
        }

        static (float, float) AllRound(float y) => (-Mathf.PI, Mathf.PI);

        // ---------------------------------------------------------------- how the body underneath is built

        static bool Bare(Style.Outfit outfit) => outfit is Style.Outfit.SunDress or Style.Outfit.BallGown or Style.Outfit.MaxiDress;

        /// <summary>The arms under each outfit, in the terms the player's clothes use: 0 short sleeves, 1 none, 2 long.</summary>
        static int Sleeves(Style.Outfit outfit) => outfit switch
        {
            <= Style.Outfit.Stripes => (int)outfit,
            Style.Outfit.Polo or Style.Outfit.TieDye => 0,
            Style.Outfit.SunDress or Style.Outfit.BallGown or Style.Outfit.MaxiDress or Style.Outfit.FringeVest => 1,
            _ => 2
        };

        /// <summary>What shows between the lapels.</summary>
        Color Undershirt(in Style style) => style.clothes switch
        {
            <= Style.Outfit.Stripes => style.shirt,
            Style.Outfit.BallGown => m_Skin,
            Style.Outfit.Polo or Style.Outfit.SunDress or >= Style.Outfit.TieDye => style.shirt,
            Style.Outfit.FurCoat => style.accent,
            _ => Cream
        };

        // Straight pressed trousers, or stockings under a dress. No cargo pockets at the opera.
        void DressLeg(Transform leg, Transform knee, int side, Style.Outfit outfit, Color colour)
        {
            if (outfit >= Style.Outfit.TieDye && !Bare(outfit)) BellBottoms(leg, knee, side, colour);
            else if (Bare(outfit))
                Shape(leg, knee, "Stockings", colour,
                    new(.029f, -.765f, .031f, maxW: .034f, maxD: .036f), new(.03f, -.72f, .032f, maxW: .036f, maxD: .038f), new(.034f, -.66f, .036f, maxW: .043f, maxD: .046f),
                    new(.047f, -.56f, .05f, 0, -.006f, maxW: .064f, maxD: .07f), new(.046f, -.48f, .049f, 0, -.005f, maxW: .064f, maxD: .068f),
                    new(.045f, -.39f, .049f, 0, .005f, maxW: .058f, maxD: .064f), new(.053f, -.3f, .058f, maxW: .08f, maxD: .088f),
                    new(.066f, -.19f, .073f, maxW: .1f, maxD: .11f), new(.071f, -.06f, .08f, maxW: .098f, maxD: .11f),
                    new(.059f, .049f, .068f, maxW: .078f, maxD: .086f));
            else
                Shape(leg, knee, "Pressed trousers", colour,
                    new(.054f, -.735f, .062f, maxW: .056f, maxD: .064f), new(.055f, -.69f, .061f, maxW: .058f, maxD: .064f),
                    new(.053f, -.56f, .058f, maxW: .073f, maxD: .081f), new(.054f, -.47f, .058f, 0, -.004f, maxW: .078f, maxD: .083f),
                    new(.054f, -.39f, .06f, 0, .004f, maxW: .069f, maxD: .075f), new(.061f, -.285f, .067f, maxW: .09f, maxD: .096f),
                    new(.067f, -.2f, .075f, maxW: .101f, maxD: .112f), new(.073f, -.095f, .082f, maxW: .103f, maxD: .116f),
                    new(.073f, -.008f, .081f, maxW: .094f, maxD: .106f), new(.059f, .049f, .068f, maxW: .078f, maxD: .086f));
        }

        void BuildShoe(Transform foot, Style.Shoes shoes, Color accent)
        {
            if (shoes == Style.Shoes.Sandals)
            {
                BuildSandal(foot);
                return;
            }
            bool pumps = shoes == Style.Shoes.Pumps;
            var leather = pumps ? accent : shoes == Style.Shoes.Loafers ? WoodBrown * .62f : Ink * 1.5f;
            leather.a = 1;
            if (pumps)
            {
                Shape(foot, "Sole", leather * .7f, new(.041f, 0, .06f, 0, .05f), new(.045f, .012f, .066f, 0, .048f), new(.045f, .02f, .066f, 0, .046f));
                Shape(foot, "Heel", leather * .7f, new(.014f, 0, .014f, 0, -.075f), new(.026f, .05f, .028f, 0, -.07f));
                Shape(foot, "Pump", leather, new(.047f, .016f, .104f, 0, .012f), new(.049f, .036f, .106f, 0, .006f),
                    new(.044f, .062f, .078f, 0, -.022f), new(.036f, .078f, .054f, 0, -.036f));
                Oval(foot, "Instep", m_Skin, new(0, .075f, -.022f), new(.07f, .07f, .1f));
                return;
            }
            Shape(foot, "Sole", Ink, new(.053f, 0, .121f), new(.057f, .008f, .127f), new(.056f, .022f, .125f));
            Shape(foot, "Shoe", leather, new(.054f, .02f, .122f), new(.054f, .043f, .119f), new(.051f, .068f, .098f, 0, -.014f),
                new(.047f, .1f, .07f, 0, -.028f), new(.043f, .125f, .056f, 0, -.033f));
            if (shoes == Style.Shoes.Loafers) Oval(foot, "Penny strap", leather * .7f, new(0, .078f, .038f), new(.088f, .026f, .03f));
            else Oval(foot, "Shine", new Color(.5f, .52f, .6f), new(.015f, .057f, .083f), new(.03f, .012f, .024f), -14);
        }

        // ---------------------------------------------------------------- outfits

        void DressUp(in Style style)
        {
            m_Dressed = style.clothes > Style.Outfit.Stripes;
            var main = style.shirt;
            var dark = Shade(main, .78f);
            var accent = style.accent;
            switch (style.clothes)
            {
                case Style.Outfit.Blazer:
                    Drape("Blazer", main, .016f, .8f, 1.338f, Open(1.06f, .74f, cutaway: .3f));
                    Lapels(dark, 1.06f, .74f);
                    foreach (float y in new[] { .985f, 1.045f }) Pin("Button", Gold, .13f, y, .019f, new(.02f, .02f, .009f));
                    Buttonhole(accent, .66f);
                    Cuffs(main, Cream);
                    break;
                case Style.Outfit.Polo:
                    Pin("Button", Cream, 0, 1.285f, .004f, new(.012f, .012f, .006f));
                    Drape("Jumper", accent, .024f, 1.255f, 1.35f, y => (.5f, Tau - .5f), 26, 7);
                    foreach (int s in Sides)
                    {
                        Drape("Jumper sleeve", accent, .022f, 1.12f, 1.31f, y =>
                        {
                            float middle = s * Mathf.Lerp(.24f, .62f, Mathf.InverseLerp(1.12f, 1.31f, y));
                            return (middle - .17f, middle + .17f);
                        }, 7, 9);
                        Pin("Jumper cuff", Shade(accent, .82f), s * .24f, 1.125f, .022f, new(.05f, .03f, .024f));
                    }
                    Pin("Knot", Shade(accent, .9f), 0, 1.215f, .03f, new(.066f, .05f, .044f));
                    break;
                case Style.Outfit.Cardigan:
                    Drape("Cardigan", main, .015f, .81f, 1.338f, Open(1.12f, .42f, .19f));
                    foreach (int s in Sides)
                    {
                        Drape("Button band", dark, .02f, .815f, 1.335f, Edge(s, Open(1.12f, .42f, .19f), .13f), 4);
                        Pin("Patch pocket", dark, s * .85f, .9f, .014f, new(.085f, .07f, .014f));
                    }
                    for (int i = 0; i < 4; i++) Pin("Button", Pearl, .25f, .87f + i * .072f, .024f, new(.02f, .02f, .01f));
                    Drape("Ribbed hem", dark, .019f, .798f, .83f, Open(1.12f, .42f, .19f), 30, 4);
                    Cuffs(main, dark);
                    break;
                case Style.Outfit.Waistcoat:
                    Drape("Waistcoat", main, .012f, .85f, 1.325f, Open(1.13f, .66f, .03f, .12f));
                    for (int i = 0; i < 4; i++) Pin("Button", Gold, .07f, .925f + i * .058f, .015f, new(.017f, .017f, .008f));
                    for (int i = 0; i < 9; i++)
                        Pin("Watch chain", Gold, .1f + i * .085f, 1 - .028f * Mathf.Sin(i * Mathf.PI / 8), .014f, Vector3.one * .012f);
                    foreach (int s in Sides) Pin("Welt pocket", dark, s * .72f, .985f, .011f, new(.056f, .013f, .01f), -s * 6);
                    ShirtCollar(Cream);
                    Cuffs(Cream, Cream);
                    break;
                case Style.Outfit.DinnerJacket:
                    Drape("Evening waistcoat", accent, .01f, .85f, 1.21f, y =>
                    {
                        float v = 1.3f * Mathf.InverseLerp(1.08f, 1.21f, y);
                        return (v, Tau - v);
                    });
                    for (int i = 0; i < 2; i++) Pin("Stud", Gold, 0, 1.17f + i * .055f, .007f, Vector3.one * .012f);
                    for (int i = 0; i < 3; i++) Pin("Waistcoat button", Gold, 0, .9f + i * .055f, .014f, new(.015f, .015f, .008f));
                    Drape("Tailcoat", main, .019f, .84f, 1.338f, Open(.95f, .55f, .36f, .45f));
                    Lapels(Satin, .97f, .55f, .36f);
                    Skirt("Tails", main, y =>
                    {
                        float from = Mathf.Lerp(2.45f, 1.5f, Mathf.InverseLerp(.4f, .88f, y));
                        return (from, Tau - from);
                    }, new(.118f, .4f, .125f, maxW: .14f, maxD: .16f), new(.14f, .55f, .13f, maxW: .172f, maxD: .165f),
                        new(.157f, .72f, .122f, maxW: .2f, maxD: .152f), new(.164f, .86f, .117f, maxW: .198f, maxD: .137f));
                    Buttonhole(Cream, .84f);
                    Cuffs(main, Cream);
                    break;
                case Style.Outfit.SunDress:
                    Drape("Belt", accent, .007f, .945f, .985f, AllRound, 30, 4);
                    Skirt("Skirt", main, AllRound, new(.235f, .41f, .215f, maxW: .28f, maxD: .255f), new(.225f, .52f, .2f, maxW: .268f, maxD: .24f),
                        new(.2f, .68f, .168f, maxW: .245f, maxD: .208f), new(.168f, .84f, .126f, maxW: .206f, maxD: .154f),
                        new(.131f, .95f, .092f, maxW: .158f, maxD: .111f));
                    Skirt("Skirt border", accent, AllRound, new(.24f, .405f, .22f, maxW: .285f, maxD: .26f),
                        new(.238f, .43f, .218f, maxW: .283f, maxD: .258f), new(.234f, .465f, .212f, maxW: .279f, maxD: .252f));
                    break;
                case Style.Outfit.BallGown:
                    var light = Color.Lerp(main, Color.white, .22f);
                    Drape("Bodice", main, .008f, .93f, 1.25f, AllRound);
                    Drape("Neckline", light, .02f, 1.225f, 1.268f, AllRound, 30, 5);
                    Skirt("Gown", main, AllRound, new(.335f, .075f, .33f, maxW: .37f, maxD: .36f), new(.325f, .2f, .315f, maxW: .36f, maxD: .345f),
                        new(.297f, .4f, .28f, maxW: .335f, maxD: .315f), new(.25f, .62f, .226f, maxW: .294f, maxD: .265f),
                        new(.19f, .82f, .152f, maxW: .23f, maxD: .186f), new(.134f, .955f, .096f, maxW: .162f, maxD: .117f));
                    Skirt("Overskirt", light, y =>
                    {
                        float gap = Mathf.Lerp(1.25f, .2f, Mathf.InverseLerp(.3f, .93f, y));
                        return (gap, Tau - gap);
                    }, new(.33f, .3f, .317f, maxW: .366f, maxD: .352f), new(.297f, .5f, .276f, maxW: .337f, maxD: .314f),
                        new(.248f, .69f, .217f, maxW: .292f, maxD: .259f), new(.192f, .85f, .153f, maxW: .23f, maxD: .186f),
                        new(.142f, .957f, .105f, maxW: .17f, maxD: .126f));
                    Drape("Sash", accent, .012f, .945f, .99f, AllRound, 30, 4);
                    foreach (int s in Sides) Pin("Bow", accent, Mathf.PI + s * .42f, .975f, .035f, new(.12f, .085f, .05f), -s * 18);
                    Pin("Bow knot", Shade(accent, .85f), Mathf.PI, .967f, .035f, new(.045f, .05f, .05f));
                    for (int i = 0; i < 7; i++) Pin("Sequin", Gold, (i - 3) * .27f, 1.13f + .035f * (i % 2), .012f, Vector3.one * .013f);
                    break;
                case Style.Outfit.FurCoat:
                    var fur = Color.Lerp(main, Cream, .72f);
                    Drape("Coat", main, .017f, .86f, 1.335f, Open(1.12f, .5f, .07f));
                    Skirt("Coat skirt", main, y => (.09f, Tau - .09f), new(.236f, .36f, .218f, maxW: .28f, maxD: .258f),
                        new(.218f, .54f, .194f, maxW: .264f, maxD: .234f), new(.192f, .72f, .158f, maxW: .238f, maxD: .196f),
                        new(.15f, .905f, .107f, maxW: .177f, maxD: .127f));
                    Skirt("Fur hem", fur, y => (.05f, Tau - .05f), new(.232f, .33f, .214f, maxW: .276f, maxD: .254f),
                        new(.253f, .352f, .236f, maxW: .297f, maxD: .276f), new(.249f, .39f, .232f, maxW: .293f, maxD: .272f),
                        new(.226f, .41f, .206f, maxW: .27f, maxD: .246f));
                    // A collar of round tufts, from one lapel round the neck to the other.
                    for (int i = 0; i < 21; i++)
                    {
                        float round = Mathf.Lerp(.3f, Tau - .3f, i / 20f);
                        float front = Mathf.Max(0, Mathf.Cos(round));
                        Pin("Fur", i % 2 == 0 ? fur : Shade(fur, .92f), round, 1.325f - .1f * front * front, .022f, new(.092f, .084f, .07f));
                    }
                    for (int i = 0; i < 3; i++) Pin("Button", Gold, .16f, .93f + i * .075f, .021f, new(.025f, .025f, .011f));
                    Cuffs(main, fur, .014f);
                    break;
                default:
                    HippieOutfit(style);
                    break;
            }
            if (style.clothes == Style.Outfit.Blazer || style.clothes == Style.Outfit.DinnerJacket) ShirtCollar(Cream);
            if (style.clothes == Style.Outfit.Polo) ShirtCollar(Shade(main, .86f));
            if (style.gloves && Sleeves(style.clothes) == 1)
                for (int i = 0; i < 2; i++)
                {
                    int s = i * 2 - 1;
                    Shape(m_Arms[i], m_Elbows[i], "Evening glove", Cream,
                        new(.029f, -.525f, .029f, .022f * s, .02f, maxW: .035f, maxD: .035f), new(.028f, -.495f, .029f, .019f * s, .016f, maxW: .038f, maxD: .04f),
                        new(.036f, -.39f, .038f, .012f * s, .002f, maxW: .059f, maxD: .062f), new(.04f, -.342f, .04f, .007f * s, -.014f, maxW: .067f, maxD: .071f),
                        new(.034f, -.279f, .037f, 0, -.027f, maxW: .053f, maxD: .056f), new(.037f, -.24f, .039f, 0, -.024f, maxW: .062f, maxD: .068f),
                        new(.041f, -.232f, .043f, 0, -.022f, maxW: .066f, maxD: .072f));
                }
            Jewellery(style);
            if (style.cane) BuildCane();
            m_CaneReach = style.clothes switch
            {
                Style.Outfit.FurCoat or Style.Outfit.SunDress => .335f,
                Style.Outfit.BallGown => .39f,
                _ => .265f
            };
        }

        bool m_Dressed;
        static readonly int[] Sides = { -1, 1 };

        static Color Shade(Color colour, float by) => new(colour.r * by, colour.g * by, colour.b * by, 1);

        /// <summary>A band along one front edge of an open jacket.</summary>
        static Func<float, (float, float)> Edge(int side, Func<float, (float, float)> front, float width) => y =>
        {
            float gap = front(y).Item1;
            return side > 0 ? (gap - .015f, gap + width) : (-gap - width, -gap + .015f);
        };

        void Lapels(Color colour, float button, float v, float closed = .05f)
        {
            foreach (int s in Sides)
                Drape("Lapel", colour, .025f, button, 1.335f, y =>
                {
                    float up = Mathf.InverseLerp(button, 1.335f, y);
                    // Widest two thirds of the way up, with a notch below the collar.
                    float width = .04f + .34f * Mathf.Sin(Mathf.Min(1, up * 1.25f) * Mathf.PI * .62f) * (up > .8f ? .62f : 1);
                    return Edge(s, Open(button, v, closed), width)(y);
                }, 7, 17);
        }

        void Buttonhole(Color colour, float phi)
        {
            for (int i = 0; i < 5; i++)
                Pin("Buttonhole", colour, phi + .1f * Mathf.Sin(i * Tau / 5), 1.232f + .013f * Mathf.Cos(i * Tau / 5), .03f, new(.021f, .021f, .013f));
            Pin("Buttonhole", Gold, phi, 1.232f, .036f, Vector3.one * .012f);
        }

        void ShirtCollar(Color colour)
        {
            foreach (int s in Sides) Pin("Collar", colour, s * .36f, 1.334f, .013f, new(.066f, .034f, .022f), s * 16);
        }

        void Cuffs(Color sleeve, Color cuff, float puff = 0)
        {
            for (int i = 0; i < 2; i++)
            {
                int s = i * 2 - 1;
                Shape(m_Arms[i], m_Elbows[i], "Cuff", cuff,
                    new(.027f + puff * .8f, -.541f, .027f + puff * .8f, .023f * s, .022f, maxW: .032f + puff, maxD: .031f + puff),
                    new(.03f + puff, -.525f, .031f + puff, .021f * s, .019f, maxW: .037f + puff, maxD: .037f + puff),
                    new(.033f + puff * 1.6f, -.505f, .034f + puff * 1.6f, .02f * s, .018f, maxW: .04f + puff * 1.6f, maxD: .041f + puff * 1.6f),
                    new(.033f + puff, -.48f, .034f + puff, .019f * s, .015f, maxW: .042f + puff, maxD: .043f + puff));
                // One straight sleeve from the shoulder to the cuff, over the short one and the forearm.
                Shape(m_Arms[i], m_Elbows[i], "Tailored sleeve", sleeve,
                    new(.032f, -.497f, .033f, .019f * s, .017f, maxW: .04f, maxD: .041f), new(.036f, -.49f, .037f, .019f * s, .016f, maxW: .044f, maxD: .045f),
                    new(.037f, -.45f, .038f, .016f * s, .011f, maxW: .05f, maxD: .052f), new(.039f, -.39f, .041f, .012f * s, .002f, maxW: .059f, maxD: .062f),
                    new(.042f, -.342f, .044f, .007f * s, -.012f, maxW: .066f, maxD: .07f), new(.042f, -.279f, .046f, 0, -.022f, maxW: .062f, maxD: .068f),
                    new(.046f, -.21f, .051f, 0, -.014f, maxW: .076f, maxD: .086f), new(.0575f, -.147f, .062f, 0, -.001f, maxW: .085f, maxD: .098f),
                    new(.0575f, -.105f, .064f, maxW: .086f, maxD: .097f), new(.0565f, -.045f, .068f, maxW: .098f, maxD: .101f), new(.05f, -.01f, .06f, maxW: .09f, maxD: .094f));
            }
        }

        void Jewellery(in Style style)
        {
            var accent = style.accent;
            switch (style.neck)
            {
                case Style.Neckwear.BowTie:
                    foreach (int s in Sides) Pin("Bow tie", accent, s * .23f, 1.322f, .027f, new(.066f, .046f, .024f), s * 7);
                    Pin("Bow tie knot", Shade(accent, .8f), 0, 1.322f, .034f, new(.027f, .032f, .026f));
                    break;
                case Style.Neckwear.Tie:
                    Drape("Tie", accent, .009f, 1.03f, 1.325f, y =>
                    {
                        float width = Mathf.Lerp(.24f, .11f, Mathf.InverseLerp(1.05f, 1.32f, y));
                        return (-width, width);
                    }, 5);
                    Pin("Tie knot", Shade(accent, .86f), 0, 1.322f, .023f, new(.041f, .036f, .026f));
                    break;
                case Style.Neckwear.Cravat:
                    Pin("Cravat", accent, 0, 1.318f, .018f, new(.1f, .06f, .045f));
                    Pin("Cravat", Shade(accent, .92f), .1f, 1.268f, .013f, new(.074f, .085f, .036f), 10);
                    Pin("Cravat pin", Gold, 0, 1.296f, .036f, Vector3.one * .015f);
                    break;
                case Style.Neckwear.Pearls:
                case Style.Neckwear.GoldChain:
                    bool chain = style.neck == Style.Neckwear.GoldChain;
                    int count = chain ? 30 : 26;
                    for (int i = 0; i < count; i++)
                    {
                        float phi = i * Tau / count;
                        float front = .5f + .5f * Mathf.Cos(phi);
                        float y = 1.349f - (chain ? .15f : .062f) * Mathf.Pow(front, chain ? 5 : 3);
                        Pin(chain ? "Chain" : "Pearl", chain ? Gold : Pearl, phi, y, .023f, Vector3.one * (chain ? .019f : .021f));
                    }
                    if (chain) Pin("Medallion", Gold, 0, 1.175f, .025f, new(.054f, .054f, .016f));
                    break;
                case Style.Neckwear.PeaceBeads:
                    PeaceBeads(style.clothes);
                    break;
            }
        }

        // ---------------------------------------------------------------- heads

        void FancyHat(in Style style)
        {
            var accent = style.accent;
            switch (style.hat)
            {
                case Style.Hat.SunHat:
                    var straw = new Color(.96f, .82f, .53f);
                    Shape(m_Head, "Brim", straw, new(.262f, .064f, .262f), new(.272f, .069f, .272f), new(.262f, .078f, .262f), new(.139f, .098f, .142f), new(.13f, .099f, .133f));
                    Shape(m_Head, "Crown", straw, new(.138f, .078f, .141f), new(.136f, .15f, .139f), new(.112f, .19f, .114f), new(.05f, .204f, .052f));
                    Shape(m_Head, "Ribbon", accent, new(.142f, .092f, .145f), new(.143f, .104f, .146f), new(.14f, .132f, .143f));
                    foreach (int s in Sides) Oval(m_Head, "Ribbon bow", accent, new(.147f, .12f, s * .034f), new(.03f, .05f, .068f), s * 6);
                    break;
                case Style.Hat.FlatCap:
                    var tweed = Shade(style.shirt, .72f);
                    Shape(m_Head, "Band", tweed, new(.131f, .078f, .134f), new(.137f, .09f, .14f), new(.135f, .112f, .139f));
                    var cap = Oval(m_Head, "Crown", tweed, new(0, .134f, .022f), new(.305f, .105f, .335f));
                    cap.localRotation = Quaternion.Euler(9, 0, 0);
                    var peak = Oval(m_Head, "Peak", Shade(tweed, .85f), new(0, .093f, .147f), new(.22f, .024f, .12f));
                    peak.localRotation = Quaternion.Euler(13, 0, 0);
                    Oval(m_Head, "Cap button", Shade(tweed, .85f), new(0, .187f, .014f), new(.026f, .012f, .026f));
                    break;
                case Style.Hat.TopHat:
                    Shape(m_Head, "Brim", Satin, new(.198f, .083f, .208f), new(.206f, .09f, .216f), new(.2f, .099f, .21f), new(.134f, .094f, .137f));
                    Shape(m_Head, "Crown", Satin, new(.135f, .08f, .138f), new(.131f, .16f, .134f), new(.136f, .3f, .139f), new(.143f, .345f, .146f), new(.135f, .352f, .138f));
                    Shape(m_Head, "Hat band", accent, new(.137f, .092f, .14f), new(.137f, .1f, .14f), new(.1365f, .14f, .1395f), new(.133f, .143f, .136f));
                    break;
                case Style.Hat.Tiara:
                    for (int i = 0; i < 11; i++)
                    {
                        float phi = (i - 5) * .235f;
                        float peakHeight = .02f + .05f * Mathf.Pow(Mathf.Cos(phi), 2);
                        var at = new Vector3(Mathf.Sin(phi) * .115f, .135f, -.002f + Mathf.Cos(phi) * .112f);
                        Oval(m_Head, "Tiara", Gold, at, new(.036f, .02f, .02f));
                        Oval(m_Head, "Tiara point", Gold, at + Vector3.up * peakHeight * .5f, new(.013f, peakHeight + .012f, .013f));
                        Oval(m_Head, "Jewel", i == 5 ? accent : Pearl, at + Vector3.up * (peakHeight + .006f), Vector3.one * (i == 5 ? .03f : .017f));
                    }
                    break;
                case Style.Hat.FlowerCrown:
                    FlowerCrown();
                    break;
            }
        }

        void FancyEyewear(in Style style)
        {
            if (style.glasses == Style.Eyewear.TeaShades)
            {
                TeaShades(style.accent);
                return;
            }
            if (style.glasses == Style.Eyewear.Monocle)
            {
                var frame = Pivot(m_Head, "Monocle", new Vector3(.046f, .009f, .133f));
                frame.localRotation = Quaternion.Euler(0, 11, 0);
                Rim(frame, Gold, .036f, .043f);
                for (int i = 0; i < 16; i++)
                {
                    float k = i / 15f;
                    Oval(m_Head, "Monocle chain", Gold, new(.088f + .018f * k, -.004f - .1f * k + .02f * Mathf.Sin(k * Mathf.PI), .118f - .055f * k), Vector3.one * .008f);
                }
                return;
            }
            Oval(m_Head, "Bridge", style.accent, new(0, .015f, .137f), new(.034f, .01f, .009f));
            foreach (int s in Sides)
            {
                var frame = Pivot(m_Head, "Spectacles", new Vector3(.046f * s, .009f, .132f));
                frame.localRotation = Quaternion.Euler(0, s * 11, 0);
                Rim(frame, style.accent, .034f, .042f);
                Oval(frame, "Wing", style.accent, new(s * .038f, .03f, -.001f), new(.05f, .02f, .012f), s * 32);
                var arm = Oval(m_Head, "Temple bar", style.accent, new(.103f * s, .015f, .061f), new(.007f, .009f, .137f));
                arm.localRotation = Quaternion.Euler(0, -s * 14, 0);
            }
        }

        void Rim(Transform frame, Color colour, float inner, float outer) =>
            Revolve(frame, null, "Rim", colour, false, new(inner, -.003f, inner), new(outer, -.003f, outer), new(outer, .003f, outer),
                new(inner, .003f, inner), new(inner, -.003f, inner)).localRotation = Quaternion.Euler(90, 0, 0);

        /// <summary>Hair that hangs from the crown and leaves the face free.</summary>
        void Tresses(string label, float shade, params (float y, float width, float depth, float z, float gap)[] rows)
        {
            const int columns = 26;
            Cloth(m_Head, label, Shade(Hair, shade), rows.Length, columns, (r, c, _) =>
            {
                var (y, width, depth, z, gap) = rows[r];
                float phi = Mathf.Lerp(gap, Tau - gap, c / (columns - 1f));
                // Turn the front edges in towards the cheeks.
                float tuck = c == 0 || c == columns - 1 ? .88f : 1;
                return new Vector3(Mathf.Sin(phi) * width * tuck, y, z + Mathf.Cos(phi) * depth * tuck);
            }, false);
        }

        void FancyHair(Style.Hair style, bool covered)
        {
            switch (style)
            {
                case Style.Hair.SlickBack:
                    if (covered) return;
                    for (int i = -3; i <= 3; i++)
                    {
                        var comb = Oval(m_Head, "Combed back", Shade(Hair, 1 + .09f * (Mathf.Abs(i) % 2)),
                            new(i * .028f, .152f - .004f * i * i, -.01f), new(.056f, .054f, .235f));
                        comb.localRotation = Quaternion.Euler(-6, i * 2.5f, 0);
                    }
                    break;
                case Style.Hair.Bob:
                    Tresses("Bob", 1, (-.118f, .112f, .1f, -.024f, 1.12f), (-.108f, .142f, .13f, -.02f, 1.02f), (-.06f, .148f, .138f, -.016f, 1.02f),
                        (.02f, .14f, .136f, -.012f, 1.05f), (.08f, .134f, .132f, -.01f, .95f), (.13f, .112f, .112f, -.01f, .6f), (.168f, .06f, .06f, -.01f, .2f), (.178f, .004f, .004f, -.01f, 0));
                    if (covered) break;
                    var fringe = new (float y, float width, float depth)[] { (.064f, .112f, .114f), (.066f, .124f, .126f), (.09f, .132f, .13f), (.13f, .115f, .114f), (.168f, .062f, .062f) };
                    Cloth(m_Head, "Fringe", Shade(Hair, 1.06f), fringe.Length, 16, (r, c, _) =>
                    {
                        float phi = Mathf.Lerp(-1.12f, 1.12f, c / 15f);
                        return new Vector3(Mathf.Sin(phi) * fringe[r].width, fringe[r].y, -.008f + Mathf.Cos(phi) * fringe[r].depth);
                    }, false);
                    break;
                case Style.Hair.Waves:
                    Tresses("Waves", .94f, (-.235f, .06f, .036f, -.115f, 1.9f), (-.215f, .112f, .06f, -.1f, 1.75f), (-.15f, .134f, .1f, -.062f, 1.5f), (-.09f, .15f, .13f, -.034f, 1.28f),
                        (-.02f, .14f, .134f, -.02f, 1.18f), (.05f, .143f, .138f, -.014f, 1.08f), (.11f, .124f, .122f, -.01f, .82f), (.16f, .074f, .074f, -.01f, .3f), (.178f, .004f, .004f, -.01f, 0));
                    foreach (int s in Sides)
                    {
                        for (int i = 0; i < 4; i++)
                            Oval(m_Head, "Curl", Shade(Hair, 1.02f + .1f * (i % 2)), new(s * (.132f - .012f * i), -.02f - .052f * i, -.005f - .025f * i), new(.056f, .092f, .066f), s * (i % 2 == 0 ? 16 : -10));
                        if (covered) continue;
                        for (int i = 0; i < 3; i++)
                            Oval(m_Head, "Side sweep", Shade(Hair, 1.05f), new(s * (.03f + .034f * i), .138f - .022f * i, .078f - .021f * i), new(.07f, .056f, .06f), -s * (22 + 16 * i));
                    }
                    break;
                case Style.Hair.Updo:
                    Oval(m_Head, "Nape roll", Shade(Hair, .95f), new(0, .005f, -.118f), new(.15f, .09f, .08f));
                    if (covered) return;
                    for (int i = 0; i < 9; i++)
                    {
                        float turn = i * Tau / 9;
                        Oval(m_Head, "Roll", Shade(Hair, 1 + .07f * (i % 2)), new(Mathf.Sin(turn) * .072f, .168f, -.03f + Mathf.Cos(turn) * .07f), new(.082f, .082f, .082f));
                    }
                    Oval(m_Head, "Chignon", Hair, new(0, .222f, -.036f), new(.158f, .13f, .158f));
                    Oval(m_Head, "Curl on top", Shade(Hair, 1.08f), new(.012f, .275f, -.034f), new(.09f, .06f, .09f));
                    break;
            }
        }

        /// <summary>The waxed ends of a proper moustache, or the point of an imperial.</summary>
        void FancyBeard(Style.Beard beard)
        {
            var colour = Color.Lerp(Hair, m_Skin, .1f);
            if (beard == Style.Beard.Imperial)
                Shape(m_Head, "Beard point", colour, new(.003f, -.222f, .003f, 0, .1f), new(.013f, -.198f, .013f, 0, .103f),
                    new(.027f, -.16f, .024f, 0, .096f), new(.03f, -.126f, .02f, 0, .09f));
            else
                Oval(m_Head, "Full moustache", colour, new(0, -.054f, .118f), new(.09f, .024f, .024f));
            foreach (int s in Sides)
                for (int i = 0; i < 9; i++)
                {
                    float k = i / 8f;
                    Oval(m_Head, "Waxed end", colour, new(s * (.034f + .038f * k), -.058f + .026f * k * k, .114f - .013f * k),
                        Vector3.one * Mathf.Lerp(.024f, .011f, k));
                }
        }

        // ---------------------------------------------------------------- cane

        const float CaneLength = .79f;

        void BuildCane()
        {
            m_Cane = Pivot(m_Rig, "Cane", Vector3.zero);
            Shape(m_Cane, "Stick", WoodBrown * .55f + Color.black, new(.009f, -CaneLength, .009f), new(.011f, -CaneLength + .02f, .011f), new(.012f, -.02f, .012f));
            Shape(m_Cane, "Ferrule", Gold, new(.011f, -CaneLength, .011f), new(.012f, -CaneLength + .035f, .012f));
            Oval(m_Cane, "Knob", Gold, new(0, .008f, 0), new(.046f, .042f, .046f));
            m_Cane.gameObject.SetActive(false);
        }

        // Planted when they stand, swinging a little when they walk. Away while the hand has other plans.
        void CarryCane()
        {
            if (!m_Cane) return;
            bool free = !Umbrella && !m_Seated && sit <= 0 && stretchWeight <= 0 && !ReplyTo && gestureWeight <= 0 && !m_OfficerDown;
            if (m_Cane.gameObject.activeSelf != free) m_Cane.gameObject.SetActive(free);
            if (!free) return;
            float swing = Mathf.Sin(m_Stride) * m_Swing;
            float reach = -m_CaneReach - .07f * m_Physique;
            Grip(0, new Vector3(reach, CaneLength + .035f + .03f * m_Swing, .15f + .05f * swing), m_Cane, 14 * swing);
        }
    }
}
