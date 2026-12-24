using System;
using System.Collections.Generic;
using ProteinUnderground.World;
using UnityEngine;
using A = ProteinUnderground.World.NpcAppearance;

namespace ProteinUnderground.Editor.Intro
{
    sealed partial class IntroFilm
    {
        Ron m_Ron;
        Thyme m_Thyme;
        Person m_Kevin, m_Granny, m_Postman, m_Butcher;
        /// <summary>Sage, River, Kale, Willow, Clover and Zephyr.</summary>
        readonly Person[] m_Vegans = new Person[6];
        readonly List<Person> m_Folk = new();
        /// <summary>Props that belong to no set. Hidden at the start of every frame.</summary>
        readonly List<Transform> m_Loose = new();

        Transform Loose(Transform prop)
        {
            m_Loose.Add(prop);
            return prop.Show(false);
        }

        T Cast<T>(T figure) where T : Figure
        {
            m_Cast.Add(figure);
            return figure;
        }

        void BuildCast()
        {
            var root = m_Stage.Root;
            m_Ron = Cast(new Ron(root, m_Paint));
            m_Thyme = Cast(new Thyme(root, m_Paint));
            Person New(string name, Func<A, A> restyle = null) => Cast(new Person(root, m_Paint, name, restyle));
            m_Kevin = New("Customer_kevin");
            m_Granny = New("Customer_mildred");
            m_Postman = New("Citizen_4", a => { a.shirt = NpcRosterBuilder.Colour(0x3E7CB1); a.trousers = NpcRosterBuilder.Colour(0x26406B); return a; });
            m_Butcher = New("Customer_gary", a => { a.shirt = NpcRosterBuilder.Colour(0xF6F1E4); a.hat = A.Hat.Chef; a.glasses = A.Eyewear.None; return a; });
            for (int i = 0; i < 6; i++) m_Vegans[i] = New("Citizen_" + (14 + i));
            foreach (var name in new[] { "Customer_brock", "Citizen_1", "Customer_serenity", "Citizen_3", "Customer_priya", "Citizen_9", "Customer_terry",
                         "Citizen_7", "Citizen_8", "Customer_dolores", "Citizen_6", "Citizen_2" })
                m_Folk.Add(New(name));

            // The butcher's apron follows his chest.
            m.Slab(0xC8372F, .02f, new(-.13f, .3f), new(.13f, .3f), new(.24f, .02f), new(.24f, -.42f), new(-.24f, -.42f), new(-.24f, .02f));
            m_Apron = m.Batch("Apron", m_Butcher.Body);
            BuildProps();
        }

        Transform m_Apron, m_Sofa, m_Hams, m_HamB, m_DoorFrame, m_LooseDoor, m_BenchL, m_BenchR, m_Pigeon, m_PigeonHead, m_Torch, m_Beam, m_Clipboard,
            m_RonBox, m_ThymeBox, m_VoteBox, m_Stamp, m_Leaf, m_Egg, m_Crack, m_Bell, m_StolenCelery;
        readonly Transform[] m_PigeonWings = new Transform[2], m_Phones = new Transform[6], m_Disguises = new Transform[4];
        readonly List<Transform> m_Ballots = new(), m_Chunks = new(), m_Puffs = new(), m_Bells = new(), m_Leaves = new(), m_Stars = new(), m_Streaks = new();
        Light m_TorchLight;

        void Dumbbell(float size, int plates = 0x2B2937)
        {
            m.Tube(0xACBBC8, .022f * size, new(-.17f * size, 0, 0), new(.17f * size, 0, 0));
            foreach (int s in new[] { -1, 1 })
                for (int i = 0; i < 2; i++)
                    m.Lathe(new(s * (.13f + .05f * i) * size, 0, 0), i == 0 ? plates : 0xFFB331, new(0, 0, 90),
                        (-.022f * size, 0), (-.022f * size, (.105f - .025f * i) * size), (.022f * size, (.105f - .025f * i) * size), (.022f * size, 0));
        }

        void Barbell()
        {
            m.Tube(0xACBBC8, .022f, new(-1.05f, 0, 0), new(1.05f, 0, 0));
            foreach (int s in new[] { -1, 1 })
                for (int i = 0; i < 3; i++)
                    m.Lathe(new(s * (.74f + .085f * i), 0, 0), i == 1 ? 0xDA4D39 : 0x2B2937, new(0, 0, 90),
                        (-.036f, 0), (-.036f, .3f - .055f * i), (.036f, .3f - .055f * i), (.036f, 0));
        }

        Transform BallotBox(string name, int ink)
        {
            m.Box(new(0, .5f, 0), new(1.2f, 1, .8f), 0xB98048, .03f).Box(new(0, 1.02f, 0), new(1.28f, .1f, .88f), 0x8A5C2E, .03f)
                .Box(new(0, 1.075f, 0), new(.72f, .02f, .16f), 0x1E1929, 0).Box(new(0, .5f, .41f), new(.98f, .5f, .02f), 0xFFF6E0, .01f);
            var box = Loose(m.Batch("Ballot box " + name, m_Stage.Root));
            m_Paint.Text(box, name, new(0, .5f, .43f), .25f, ink, .86f);
            return box;
        }

        void BuildProps()
        {
            var root = m_Stage.Root;
            // A wine-red sofa with a ginger cat that couldn't care less.
            const int wine = 0x9F2342, plush = 0xB83A58, cat = 0xE8963A;
            m.Box(new(0, .22f, 0), new(2.2f, .3f, .85f), wine, .08f).Box(new(0, .62f, -.34f), new(2.2f, .75f, .22f), wine, .1f);
            foreach (int s in new[] { -1, 1 })
            {
                m.Box(new(s * 1.08f, .45f, .02f), new(.26f, .5f, .9f), plush, .12f).Box(new(s * .5f, .42f, .06f), new(.96f, .18f, .68f), plush, .08f);
                foreach (int f in new[] { -1, 1 }) m.Box(new(s * .95f, .03f, f * .3f), new(.08f, .12f, .08f), 0x5A3A22, .01f);
            }
            m.Oval(new(.35f, .62f, .1f), new(.27f, .15f, .16f), cat, 18).Oval(new(.6f, .76f, .16f), new(.12f, .11f, .11f), cat, 16)
                .Oval(new(.64f, .73f, .27f), new(.05f, .035f, .03f), 0xFFF1D6, 12);
            foreach (int s in new[] { -1, 1 })
                m.Oval(new(.6f + s * .06f, .87f, .14f), new(.03f, .06f, .02f), cat, 8).Oval(new(.6f + s * .045f, .78f, .265f), new(.015f, .02f, .01f), 0x1E1929, 8);
            m_Sofa = Loose(m.Batch("Sofa", root));

            Transform Ham(string name)
            {
                m.Oval(new(0, .16f, 0), new(.13f, .2f, .12f), 0xC24A42, 20).Oval(new(0, .2f, .045f), new(.085f, .13f, .09f), 0xE58A7D, 16)
                    .Tube(0xFFF1D6, .026f, new(0, .02f, 0), new(0, -.14f, 0)).Oval(new(0, -.16f, 0), new(.05f, .035f, .04f), 0xFFF1D6, 12);
                return Loose(m.Batch(name, root));
            }
            m_Hams = Ham("Ham");
            m_HamB = Ham("Other ham");

            // The dairy's door frame, worn as a necklace.
            foreach (int s in new[] { -1, 1 }) m.Box(new(s * .84f, 0, 0), new(.17f, 2.4f, .24f), 0xFFF1C7, .03f);
            m.Box(new(0, 1.2f, 0), new(1.85f, .18f, .26f), 0xFFF1C7, .03f).Box(new(0, -1.17f, 0), new(1.7f, .08f, .24f), 0xFFF1C7, .02f);
            m_DoorFrame = Loose(m.Batch("Door frame", root));
            DoorLeaf(0x3E7CB1);
            m_LooseDoor = Loose(m.Batch("Loose door", m_DoorFrame));

            Transform Bench(string name)
            {
                m.Box(new(0, 0, 0), new(1.05f, .07f, .32f), 0x2B2937, .02f).Box(new(0, .05f, 0), new(1, .06f, .3f), 0xDA4D39, .025f);
                foreach (int s in new[] { -1, 1 }) m.Box(new(s * .42f, -.16f, 0), new(.05f, .3f, .26f), 0x404154, .01f);
                return Loose(m.Batch(name, root));
            }
            m_BenchL = Bench("Bench");
            m_BenchR = Bench("Other bench");

            // The whole audience.
            const int grey = 0x8391A6, dark = 0x5C6880;
            m.Oval(new(0, .2f, 0), new(.13f, .12f, .21f), grey, 20).Oval(new(0, .19f, -.24f), new(.075f, .03f, .14f), dark, 12, new(-12, 0, 0))
                .Oval(new(0, .27f, .14f), new(.09f, .12f, .09f), 0x5FA58C, 16);
            foreach (int s in new[] { -1, 1 })
                m.Tube(0xD9705A, .012f, new(s * .05f, .1f, .02f), new(s * .05f, .01f, .03f)).Box(new(s * .05f, .01f, .06f), new(.06f, .015f, .08f), 0xD9705A, 0);
            m_Pigeon = Loose(m.Batch("Pigeon", root));
            m.Oval(new(0, .05f, .02f), new(.075f, .08f, .08f), dark, 16).Oval(new(0, .035f, .12f), new(.02f, .018f, .05f), 0xFFB331, 10);
            foreach (int s in new[] { -1, 1 }) m.Oval(new(s * .065f, .065f, .05f), new(.018f, .024f, .024f), 0xF58C26, 10).Oval(new(s * .076f, .065f, .055f), new(.01f, .013f, .013f), 0x1E1929, 8);
            m_PigeonHead = m.Batch("Pigeon head", m_Pigeon).Put(0, .36f, .17f);
            for (int i = 0; i < 2; i++)
            {
                int s = i * 2 - 1;
                m.Oval(new(s * .16f, 0, -.04f), new(.19f, .02f, .12f), dark, 14).Oval(new(s * .28f, 0, -.07f), new(.12f, .015f, .08f), 0x46506A, 12);
                m_PigeonWings[i] = m.Batch("Wing", m_Pigeon).Put(s * .1f, .26f, 0);
            }
            CelerySticks(0, .0f);
            m_StolenCelery = m.Batch("Stolen celery", m_PigeonHead).Put(0, .02f, .15f, .8f, new(0, 0, 90));

            // Torch, with a beam you can see.
            m.Lathe(Vector3.zero, 0x2B2937, new(90, 0, 0), (-.16f, 0), (-.16f, .026f), (.02f, .026f), (.06f, .045f), (.1f, .045f))
                .Lathe(Vector3.zero, 0xFFB331, new(90, 0, 0), (.07f, .048f), (.1f, .048f));
            m_Torch = Loose(m.Batch("Torch", root));
            m.Lathe(Vector3.zero, 0xFFF2B8, new(90, 0, 0), (.1f, .04f), (9, 2.45f));
            m_Beam = m.Batch("Beam", m_Torch, m_Paint.Veil(new Color(1, .93f, .6f, .055f), true));
            m_Beam.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            m_TorchLight = new GameObject("Torchlight") { hideFlags = HideFlags.DontSave }.AddComponent<Light>();
            m_TorchLight.transform.SetParent(m_Torch, false);
            m_TorchLight.transform.localPosition = Vector3.forward * .12f;
            m_TorchLight.type = LightType.Spot;
            m_TorchLight.spotAngle = 46;
            m_TorchLight.innerSpotAngle = 26;
            m_TorchLight.range = 14;
            m_TorchLight.intensity = 45;
            m_TorchLight.color = new Color(1, .93f, .7f);
            m_TorchLight.shadows = LightShadows.Soft;

            m.Box(Vector3.zero, new(.3f, .4f, .02f), 0x8A5C2E, .01f).Box(new(0, -.01f, .012f), new(.25f, .33f, .006f), 0xFFF6E0, 0).Box(new(0, .19f, .015f), new(.1f, .03f, .02f), 0xACBBC8, .005f);
            for (int i = 0; i < 4; i++)
                m.Box(new(.03f, .1f - .07f * i, .017f), new(.13f, .014f, .003f), 0x9AA39A, 0).Tube(0x3D9152, .008f, new(-.1f, .1f - .07f * i, .02f), new(-.083f, .08f - .07f * i, .02f), new(-.05f, .125f - .07f * i, .02f));
            m_Clipboard = Loose(m.Batch("Clipboard", root));

            m_RonBox = BallotBox("RON", 0x783BA2);
            m_ThymeBox = BallotBox("THYME", 0x24654D);
            m_VoteBox = BallotBox("VOTES", 0x1E1929);

            m.Lathe(Vector3.zero, 0x7C4A2A, default, (.05f, .035f), (.2f, .03f), (.25f, .06f), (.31f, .06f), (.34f, 0)).Box(new(0, .03f, 0), new(.42f, .08f, .2f), 0x7C4A2A, .02f)
                .Box(new(0, -.015f, 0), new(.4f, .02f, .18f), 0xC8372F, 0);
            m_Stamp = Loose(m.Batch("Stamp", root));

            for (int i = 0; i < 46; i++)
            {
                bool ron = i % 23 != 22;
                m.Box(Vector3.zero, new(.3f, .4f, .008f), 0xFFFDF0, 0).Box(new(-.05f, .1f, .006f), new(.12f, .02f, .004f), 0x9A9A9A, 0).Box(new(-.05f, -.06f, .006f), new(.12f, .02f, .004f), 0x9A9A9A, 0);
                float y = ron ? .1f : -.06f;
                m.Box(new(.08f, y, .007f), new(.1f, .018f, .004f), 0xC8372F, 0, new(0, 0, 45)).Box(new(.08f, y, .007f), new(.1f, .018f, .004f), 0xC8372F, 0, new(0, 0, -45));
                m_Ballots.Add(Loose(m.Batch("Ballot", root)));
            }
            for (int i = 0; i < 18; i++)
            {
                m.Box(Vector3.zero, new(.16f + .1f * Ease.Hash(i), .12f, .1f), i % 3 == 0 ? 0xFFF1C7 : i % 3 == 1 ? 0xC97BA0 : 0xA85F82, .02f);
                m_Chunks.Add(Loose(m.Batch("Rubble", root)));
            }
            for (int i = 0; i < 10; i++)
            {
                m.Oval(Vector3.zero, Vector3.one * .5f, i % 2 == 0 ? 0xEFE3D0 : 0xDDCDB6, 18).Oval(new(.32f, -.1f, .05f), Vector3.one * .33f, 0xF7EEDF, 16);
                m_Puffs.Add(Loose(m.Batch("Dust", root)));
            }
            for (int i = 0; i < 14; i++)
            {
                Dumbbell(1.25f, i % 2 == 0 ? 0x2B2937 : 0x55287D);
                m_Bells.Add(Loose(m.Batch("Dumbbell", root)));
            }
            Dumbbell(1.6f, 0xDA4D39);
            m_Bell = Loose(m.Batch("The dumbbell", root));
            for (int i = 0; i < 8; i++)
            {
                m.Oval(Vector3.zero, new(.05f, .11f, .008f), i % 2 == 0 ? 0x6EAD49 : 0x34804D, 12);
                m_Leaves.Add(Loose(m.Batch("Leaf", root)));
            }
            for (int i = 0; i < 4; i++)
            {
                m.Tube(0xFFFFFF, .012f, new(-.5f, 0, 0), new(-.15f, .05f, 0), new(.2f, -.02f, 0), new(.5f, .03f, 0));
                m_Streaks.Add(Loose(m.Batch("Breeze", root, m_Paint.Veil(new Color(1, 1, 1, .6f)))));
            }
            for (int i = 0; i < 4; i++)
            {
                m.Slab(0xFFC93C, .02f, Star(5, .08f, .035f));
                m_Stars.Add(Loose(m.Batch("Star", root, m_Paint.Glow)));
            }

            // Phones for the vegans, screens towards their owners.
            for (int i = 0; i < 6; i++)
            {
                m.Box(Vector3.zero, new(.095f, .18f, .014f), 0x203441, .006f).Box(new(0, 0, -.008f), new(.082f, .16f, .002f), 0x9FE3F2, 0)
                    .Oval(new(-.022f, .06f, .009f), new(.012f, .012f, .004f), 0x9FE3F2, 12);
                m_Phones[i] = Loose(m.Batch("Phone", root));
            }

            Disguises();

            // A cabbage leaf the size of the lens, in units of the picture's half height.
            var edge = new Vector2[40];
            for (int i = 0; i < edge.Length; i++)
            {
                float a = -i * Mathf.PI * 2 / edge.Length;
                float r = 1 + .06f * Mathf.Sin(a * 9) + .03f * Mathf.Sin(a * 17);
                edge[i] = new(Mathf.Sin(-a) * 2.45f * r, Mathf.Cos(a) * 1.75f * r);
            }
            m.Slab(0x6EAD49, .01f, edge);
            for (int i = 0; i < edge.Length; i++) edge[i] *= .93f;
            m.Space(new(0, 0, .008f)).Slab(0x86C35C, .01f, edge).Space(Vector3.zero);
            m.Tube(0xDDEEB8, .06f, new(-.2f, -1.7f, .02f), new(0, 0, .02f), new(.12f, 1.5f, .02f));
            foreach (int s in new[] { -1, 1 })
                for (int i = 0; i < 5; i++)
                {
                    float y = -1.1f + i * .5f;
                    m.Tube(0xDDEEB8, .022f, new(y * .08f, y, .02f), new(s * .9f, y + .38f, .02f), new(s * 1.95f, y + .55f, .02f));
                }
            m_Leaf = Loose(m.Batch("Cabbage leaf", m_Hud, m_Flat));

            m.Oval(Vector3.zero, new(.062f, .082f, .062f), 0xFFF1DC, 28);
            m_Egg = Loose(m.Batch("The egg", root));
            m.Tube(0x3A2418, .0028f, new(-.052f, .012f, .035f), new(-.036f, .03f, .049f), new(-.02f, .006f, .06f), new(-.002f, .028f, .0605f), new(.014f, .004f, .061f), new(.032f, .026f, .051f), new(.052f, .01f, .034f))
                .Tube(0x3A2418, .0022f, new(-.002f, .028f, .0605f), new(.006f, .05f, .05f), new(-.002f, .064f, .039f)).Tube(0x3A2418, .0022f, new(-.02f, .006f, .06f), new(-.026f, -.018f, .057f), new(-.014f, -.032f, .056f));
            m_Crack = m.Batch("Crack", m_Egg);
        }

        static Vector2[] Star(int points, float outer, float inner)
        {
            var outline = new Vector2[points * 2];
            for (int i = 0; i < outline.Length; i++)
            {
                float a = i * Mathf.PI / points;
                outline[i] = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * (i % 2 == 0 ? outer : inner);
            }
            return outline;
        }

        void DoorLeaf(int colour, float width = 1.2f, float height = 2.28f)
        {
            // Hinge at x = 0.
            m.Box(new(.62f, 0, 0), new(width, height, .09f), colour, .03f).Box(new(.62f, .52f, .05f), new(.84f, .86f, .03f), 0x79B1BE, .02f)
                .Box(new(.62f, .52f, .07f), new(.05f, .88f, .03f), 0xFFF1C7, 0).Box(new(.62f, .52f, .07f), new(.86f, .05f, .03f), 0xFFF1C7, 0)
                .Box(new(.62f, -.6f, .05f), new(.84f, .75f, .03f), 0x5795C8, .02f).Oval(new(1.08f, -.08f, .1f), Vector3.one * .055f, 0xFFC354, 14);
        }

        void CelerySticks(float x, float lean)
        {
            m.Tube(0xB7DB7C, .026f, new(x, 0, 0), new(x + lean, .34f, 0));
            foreach (int s in new[] { -1, 0, 1 })
                m.Oval(new(x + lean * 1.2f + s * .05f, .4f - .02f * Mathf.Abs(s), 0), new(.05f, .075f, .03f), s == 0 ? 0x6EAD49 : 0x3D8A45, 10, new(0, 0, -s * 30));
        }

        /// <summary>River's four voters. The mohawk goes straight through the hats, which fools Zephyr completely.</summary>
        void Disguises()
        {
            var head = m_Vegans[1].Head;
            void Moustache(int colour, float width, float drop)
            {
                foreach (int s in new[] { -1, 1 })
                    m.Oval(new(s * width * .45f, -.052f - drop * .3f, .128f - width * .1f), new(width * .55f, .022f, .02f), colour, 14, new(0, 0, -s * 14))
                        .Oval(new(s * width, -.055f - drop * .1f, .105f - width * .2f), new(.02f, .024f, .015f), colour, 10, new(0, 0, s * 30));
            }
            Moustache(0x6B4A32, .055f, .02f);
            m_Disguises[0] = m.Batch("Moustache", head);

            Moustache(0x1E1929, .105f, 0);
            m.Lathe(new(0, .11f, -.01f), 0x1E1929, new(-6, 0, 0), (0, .2f), (.012f, .205f), (.02f, .15f), (.03f, .135f), (.17f, .135f), (.21f, .1f), (.225f, 0))
                .Lathe(new(0, .11f, -.01f), 0x9F2342, new(-6, 0, 0), (.025f, .139f), (.07f, .139f));
            m_Disguises[1] = m.Batch("Bowler and handlebar", head);

            const int snow = 0xEFECE4;
            m.Oval(new(0, -.16f, .085f), new(.105f, .12f, .06f), snow, 20).Oval(new(0, -.27f, .1f), new(.07f, .13f, .045f), snow, 18).Oval(new(0, -.37f, .105f), new(.03f, .09f, .03f), snow, 14);
            Moustache(0xFFFFFF, .075f, .05f);
            m.Lathe(new(0, .085f, -.01f), 0x3E7CB1, new(-8, 0, 0), (0, .16f), (.03f, .15f), (.5f, .02f), (.52f, 0)).Oval(new(0, .62f, -.09f), Vector3.one * .045f, 0xFFC93C, 14);
            m_Disguises[2] = m.Batch("Beard and pointed hat", head);

            Moustache(0xC9602F, .09f, .03f);
            m.Lathe(new(0, .1f, -.01f), 0xD9A655, new(-8, 0, 0), (0, .29f), (.012f, .295f), (.02f, .16f), (.14f, .125f), (.17f, .09f), (.175f, 0))
                .Lathe(new(0, .1f, -.01f), 0x9F2342, new(-8, 0, 0), (.02f, .163f), (.06f, .152f));
            m_Disguises[3] = m.Batch("Straw hat and ginger moustache", head);
            foreach (var disguise in m_Disguises) disguise.Show(false);
        }

        // ---------------------------------------------------------------- small helpers for props in the world

        static void Lay(Transform prop, Vector3 at, Quaternion turn, float scale = 1)
        {
            prop.Show(true);
            prop.SetPositionAndRotation(at, turn);
            prop.localScale = Vector3.one * scale;
        }

        /// <summary>A dumbbell or a phone in somebody's fist.</summary>
        static void Hold(Transform prop, Person who, int side, Quaternion turn, float scale = 1) => Lay(prop, who.Grip(side), turn, scale);
    }
}
