using ProteinUnderground.Law;
using UnityEngine;

namespace ProteinUnderground.Player
{
    public sealed partial class CharacterModel
    {
        Transform m_FakeMoustache;

        /// <summary>The things about a stranger that can be seen. The badge is part of the ordinary outfit.</summary>
        internal void Disguise(Clue clues)
        {
            if ((clues & Clue.Moustache) != 0) FakeMoustache();
            if ((clues & Clue.Boots) != 0) PoliceBoots();
            if ((clues & Clue.Radio) != 0) Radio();
        }

        /// <summary>It keeps slipping, and he keeps hoping nobody noticed.</summary>
        internal void SlipMoustache(float time)
        {
            if (m_FakeMoustache)
                m_FakeMoustache.localRotation = Quaternion.Euler(0, 14, -19 + 5 * Mathf.Sin(time * 1.7f));
        }

        void FakeMoustache()
        {
            var bristle = new Color(.16f, .07f, .04f);
            m_FakeMoustache = Pivot(m_Head, "Fake moustache", new(.006f, -.052f, .134f));
            for (int i = 0; i < 2; i++)
            {
                int side = 2 * i - 1;
                Oval(m_FakeMoustache, "Bristles", bristle, new(side * .031f, 0, 0), new(.076f, .032f, .024f), side * -12);
                Oval(m_FakeMoustache, "Tip", bristle, new(side * .071f, .007f, -.006f), new(.04f, .018f, .017f), side * 32);
            }
            // The tape, on the end that has come loose.
            Oval(m_FakeMoustache, "Tape", Cream, new(.082f, .021f, -.002f), new(.034f, .017f, .006f), 24);
            SlipMoustache(0);
        }

        void PoliceBoots()
        {
            const float ground = Segment - .847f; // from the knee down
            foreach (var knee in m_Knees)
                Shape(knee, "Boot shaft", Ink,
                    new(.066f, ground + .07f, .072f, 0, .004f), new(.071f, ground + .16f, .077f),
                    new(.086f, ground + .27f, .092f), new(.09f, ground + .285f, .096f), new(.087f, ground + .295f, .093f));
            foreach (var ankle in m_Ankles)
            {
                const float sole = 2 * Segment - .847f;
                Oval(ankle, "Boot", Ink, new(0, sole + .062f, .03f), new(.15f, .13f, .275f));
                Oval(ankle, "Toecap", new Color(.27f, .26f, .33f), new(0, sole + .07f, .118f), new(.118f, .098f, .092f));
            }
        }

        void Radio()
        {
            var radio = Pivot(m_UpperBody, "Radio", new(-.078f, 1.225f, .13f));
            radio.localRotation = Quaternion.Euler(0, -14, 5);
            Shape(radio, "Case", Ink, new(.032f, -.055f, .018f), new(.036f, -.05f, .022f), new(.036f, .045f, .022f), new(.031f, .052f, .018f));
            Oval(radio, "Speaker", new Color(.42f, .45f, .47f), new(0, -.014f, .021f), new(.045f, .045f, .008f));
            Oval(radio, "Light", new Color(1f, .16f, .1f), new(.017f, .034f, .021f), new(.013f, .013f, .009f));
            Shape(radio, "Aerial", Ink, new(.006f, .045f, .006f, -.022f), new(.005f, .165f, .005f, -.022f), new(.009f, .17f, .009f, -.022f),
                new(.007f, .183f, .007f, -.022f));
        }
    }
}
