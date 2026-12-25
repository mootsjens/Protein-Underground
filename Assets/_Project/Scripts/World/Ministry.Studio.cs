using UnityEngine;

namespace ProteinUnderground.World
{
    /// <summary>Ministry Television: one big studio with a set, three cameras and an audience that claps when told.</summary>
    public sealed partial class Ministry
    {
        const float StudioWest = -68f, StudioEast = -42f, StudioSouth = 74f, StudioNorth = 100f, StudioCeiling = 6f, StudioRoof = 6.4f;
        const float StudioDoorX = -55f, FireExitZ = 80f;

        /// <summary>On the presenter's desk.</summary>
        public static readonly Vector3 MicPoint = new(StudioDoorX, 1.1f, 78.6f);

        public static bool InStudio(Vector3 p) => p.x > StudioWest + Thick / 2f && p.x < StudioEast && p.z > StudioSouth && p.z < StudioNorth - Thick / 2f && p.y < StudioCeiling;

        void Studio()
        {
            const int brick = 0x3f6b7c, inside = 0x56636e;
            WithDoor(StudioWest, StudioEast, StudioNorth - Thick, StudioNorth, StudioRoof, StudioDoorX, 2f, 2.7f, brick);
            Solid(StudioWest, StudioEast, 0f, StudioRoof, StudioSouth, StudioSouth + Thick, brick);
            WithDoor(StudioWest, StudioWest + Thick, StudioSouth + Thick, StudioNorth - Thick, StudioRoof, FireExitZ, 1.5f, 2.5f, brick);
            Solid(StudioEast - Thick, StudioEast, 0f, StudioRoof, StudioSouth + Thick, StudioNorth - Thick, brick);
            Solid(StudioWest - .3f, StudioEast + .3f, StudioCeiling + .4f, StudioRoof + .4f, StudioSouth - .3f, StudioNorth + .3f, Iron, .05f);
            // Dark cloth on the inside, so nobody sees the bricks on television.
            float w = StudioWest + Thick, e = StudioEast - Thick, s0 = StudioSouth + Thick, n = StudioNorth - Thick;
            m.Box(new((w + e) / 2f, .03f, (s0 + n) / 2f), new(e - w, .04f, n - s0), 0x6a6f74, 0f);
            const float up = StudioRoof;
            m.Box(new((w + e) / 2f, up / 2f, s0 + .02f), new(e - w, up, .04f), inside, 0f);
            m.Box(new(e - .02f, up / 2f, (s0 + n) / 2f), new(.04f, up, n - s0), inside, 0f);
            foreach (var (a, b) in new[] { (s0, FireExitZ - .85f), (FireExitZ + .85f, n) })
                m.Box(new(w + .02f, up / 2f, (a + b) / 2f), new(.04f, up, b - a), inside, 0f);
            m.Box(new(w + .02f, (2.6f + up) / 2f, FireExitZ), new(.04f, up - 2.6f, 1.7f), inside, 0f);
            foreach (var (a, b) in new[] { (w, StudioDoorX - 1.1f), (StudioDoorX + 1.1f, e) })
                m.Box(new((a + b) / 2f, up / 2f, n - .02f), new(b - a, up, .04f), inside, 0f);
            m.Box(new(StudioDoorX, (2.8f + up) / 2f, n - .02f), new(2.2f, up - 2.8f, .04f), inside, 0f);
            m.Batch("Studio walls");
            Frame(MinistryDoorKind.Studio, 0f, 2f, 2.7f, .52f, Gold);
            Frame(MinistryDoorKind.FireExit, 90f, 1.5f, 2.5f, .52f, Red);
            m.Batch("Studio door frames");
            MinistryDoor.Add(model, MinistryDoorKind.Studio, 0f, 1.92f, 2.62f, MeshAt);
            MinistryDoor.Add(model, MinistryDoorKind.FireExit, 90f, 1.4f, 2.42f, MeshAt);
            Sign("FIRE EXIT", new(w + .04f, 2.88f, FireExitZ), -90f, .03f, Cream, Red, Cream);

            StudioFront();
            Set();
            Cameras();
            Audience();
            AirLights();
            MinistryMicrophone.Add(model);
            Lamp(new(-55f, 4.2f, 81.4f), 16f, 45f, k_Warm); // the stage is the brightest place in the building
            foreach (float x in new[] { -62f, -48f })
                Lamp(new(x, 4.2f, 90f), 15f, 28f, k_Warm);
        }

        void StudioFront()
        {
            // The tall bit in the middle carries the Ministry's biggest screen.
            m.Box(new(StudioDoorX, 6.2f, StudioNorth + .12f), new(7.6f, 6.2f, .5f), 0x27485c, .08f);
            m.Box(new(StudioDoorX, 6.1f, StudioNorth + .4f), new(5.3f, 2.9f, .12f), Ink, .04f);
            m.Box(new(StudioDoorX, 6.1f, StudioNorth + .45f), new(4.9f, 2.5f, .08f), Pine, 0f);
            m.Box(new(StudioDoorX, 9.4f, StudioNorth + .12f), new(8f, .3f, .9f), Gold, .05f);
            for (int s = -1; s <= 1; s += 2)
            for (int i = 0; i < 3; i++)
            {
                float x = StudioDoorX + s * (5.6f + i * 2.9f);
                m.Box(new(x, 3.4f, StudioNorth + .06f), new(1.5f, 3.4f, .14f), 0x27485c, .02f);
                m.Box(new(x, 3.4f, StudioNorth + .12f), new(1.2f, 3f, .1f), i == 1 ? 0xd98a3a : 0x5f9a4c, 0f);
            }
            m.Box(new(StudioDoorX, 2.95f, StudioNorth + .7f), new(3.6f, .2f, 1.5f), Gold, .05f);
            // The mast. On clear nights it reaches the duck pond.
            var mast = new Vector3(-47f, StudioRoof + .4f, 82f);
            for (int i = 0; i < 4; i++)
            {
                var foot = Quaternion.Euler(0f, 45f + i * 90f, 0f) * Vector3.forward;
                m.Tube(Red, .09f, mast + foot * 1.7f, mast + foot * .3f + Vector3.up * 9f);
            }
            for (int i = 0; i < 6; i++)
            {
                float half = Mathf.Lerp(1.1f, .25f, i / 6f), y = .8f + i * 1.45f;
                foreach (int s in Sides)
                {
                    m.Box(mast + new Vector3(s * half, y, 0f), new(.07f, .07f, half * 2f), Cream, 0f);
                    m.Box(mast + new Vector3(0f, y, s * half), new(half * 2f, .07f, .07f), Cream, 0f);
                }
            }
            m.Tube(Cream, .05f, mast + Vector3.up * 9f, mast + Vector3.up * 11.6f);
            m.Oval(mast + Vector3.up * 11.7f, Vector3.one * .16f, Red, 10);
            m.Space(mast + new Vector3(-7f, 1.1f, 3f), 0f);
            m.Tube(Iron, .1f, new Vector3(0f, -1.1f, 0f), new Vector3(0f, .1f, 0f));
            m.Oval(new(0f, .7f, .2f), new(1.4f, 1.4f, .3f), Cream, 22, new(-30f, 0f, 0f));
            m.Tube(Iron, .04f, new Vector3(0f, .8f, .3f), new Vector3(0f, 1.4f, 1.3f));
            m.Batch("Studio front and mast");
            Sign("MINISTRY  TELEVISION", new(StudioDoorX, 8.4f, StudioNorth + .37f), 180f, .068f, Cream, Pine, Gold);
            Sign("ONE CHANNEL. NO OFF SWITCH.", new(StudioDoorX, 4.2f, StudioNorth + .37f), 180f, .032f, Cream, Pine, Gold);

            // It shows what every other screen in town shows (PropagandaDisplay looks for the slogan 6.1 m up).
            var screen = new GameObject("Studio screen") { hideFlags = HideFlags.DontSave };
            screen.transform.SetParent(model, false);
            screen.transform.localPosition = new Vector3(StudioDoorX, 0f, StudioNorth);
            var slogan = Letter("STAY WEAK.\nSTAY COMPLIANT.", new(0f, 6.1f, .52f), 180f, .06f, Cream, screen.transform);
            PropagandaDisplay.Add(screen, slogan, 3);
            m.StreetLight(new(StudioDoorX, 2.6f, StudioNorth + 1.6f));
        }

        void Set()
        {
            const float back = StudioSouth + Thick + .7f;
            // The stage and what's behind it: a painted sunrise over a painted field, and him.
            Vector3 stage = new(StudioDoorX, .1f, 77.6f);
            m.Box(stage, new(11f, .2f, 5.4f), 0x7b5a3c, .04f);
            Block(stage, new(11f, .2f, 5.4f));
            Block(new(StudioDoorX, 2.4f, back), new(10.4f, 4.8f, .3f));
            m.Box(new(StudioDoorX, 2.4f, back), new(10.4f, 4.8f, .2f), 0xf3c987, .03f);
            m.Box(new(StudioDoorX, 1.1f, back + .12f), new(10.2f, 1.9f, .04f), 0x86b94c, 0f);
            for (int i = 0; i < 7; i++)
                m.Oval(new(StudioDoorX - 4.5f + i * 1.5f, 2f, back + .13f), new(1.1f, .4f, .03f), i % 2 == 0 ? 0x79ad4a : 0x9ac95d, 16);
            m.Oval(new(StudioDoorX - 3f, 3f, back + .12f), new(1f, 1f, .03f), 0xffe08a, 24);
            for (int i = 0; i < 9; i++)
                m.Box(new Vector3(StudioDoorX - 3f, 3f, back + .115f) + Quaternion.Euler(0f, 0f, i * 40f) * Vector3.up * 1.4f, new(.08f, .5f, .02f), 0xffe08a, 0f, new(0f, 0f, i * 40f));
            Portrait(new(StudioDoorX + 3f, 2.5f, back + .16f), 0f, 0, 1.45f);
            m.Batch("Studio set");
            Sign("GOOD MORNING, CITIZENS", new(StudioDoorX, 4.42f, back + .14f), 180f, .055f, Cream, Pine, Gold);

            // The presenter's desk, a potted sprig and the microphone.
            var desk = new Vector3(StudioDoorX, .2f, 78.6f);
            Block(desk + Vector3.up * .45f, new(3f, .9f, .9f));
            m.Box(desk + Vector3.up * .42f, new(2.9f, .84f, .8f), Pine, .06f);
            m.Box(desk + Vector3.up * .88f, new(3.1f, .08f, 1f), Gold, .03f);
            m.Oval(desk + new Vector3(0f, .45f, .42f), new(.34f, .34f, .03f), Gold, 20);
            m.Tube(Ink, .02f, desk + new Vector3(0f, .92f, 0f), desk + new Vector3(0f, 1.2f, -.12f));
            m.Oval(desk + new Vector3(0f, 1.24f, -.14f), new(.06f, .09f, .06f), 0xd9dfe2, 12);
            m.Tube(0xb0573a, .09f, desk + new Vector3(1.1f, .92f, 0f), desk + new Vector3(1.1f, 1.08f, 0f));
            for (int i = 0; i < 5; i++)
                m.Oval(desk + new Vector3(1.1f + (i - 2) * .05f, 1.26f, 0f), new(.03f, .16f, .05f), Leaf, 8, new(0f, 0f, (2 - i) * 16f));
            m.Batch("Presenter's desk");

            // The weather. Always the same forecast.
            var map = new Vector3(StudioWest + 4.2f, 0f, 76.6f);
            Block(map + Vector3.up * 1.4f, new(3f, 2.8f, .5f));
            m.Box(map + Vector3.up * 1.5f, new(2.9f, 2.2f, .1f), 0x7fb7c4, .03f);
            m.Oval(map + new Vector3(-.3f, 1.65f, .06f), new(.9f, .7f, .02f), 0x9ac95d, 18);
            foreach (int s in Sides)
            {
                m.Oval(map + new Vector3(s * .5f, 1.8f, .1f), new(.3f, .16f, .03f), Cream, 14);
                m.Box(map + new Vector3(s * 1.1f, .3f, 0f), new(.1f, .7f, .4f), Iron, .01f);
            }
            m.Batch("Weather map");
            Sign("DRY SPELLS OF LETTUCE", map + new Vector3(0f, .86f, .07f), 180f, .019f, Ink, Cream, Iron);
        }

        void Cameras()
        {
            foreach (var (x, z, yaw) in new[] { (-55f, 84.2f, 180f), (-59.6f, 83.2f, 160f), (-50.4f, 83.2f, 200f) })
            {
                var at = new Vector3(x, 0f, z);
                Block(at + Vector3.up * .9f, new(1f, 1.8f, 1f));
                m.Space(at, yaw);
                for (int i = 0; i < 3; i++)
                    m.Tube(Iron, .05f, new Vector3(0f, 1.2f, 0f), Quaternion.Euler(0f, i * 120f, 0f) * new Vector3(0f, .06f, .6f));
                m.Box(new(0f, 1.5f, 0f), new(.5f, .5f, .9f), 0x5c6c78, .05f);
                m.Tube(Ink, .16f, new Vector3(0f, 1.5f, .44f), new Vector3(0f, 1.5f, .76f));
                m.Oval(new(0f, 1.5f, .77f), new(.13f, .13f, .02f), 0x86a8b0, 14);
                foreach (int s in Sides)
                    m.Tube(Ink, .15f, new Vector3(-.08f, 1.93f, s * .2f), new Vector3(.08f, 1.93f, s * .2f));
                m.Batch("Studio camera");
            }
            // The countdown hangs over the middle camera, where the presenter looks.
            m.Box(new(-55f, 2.6f, 84f), new(1.7f, .8f, .12f), Ink, .03f);
            m.Tube(Iron, .03f, new Vector3(-55f, 3f, 84f), new Vector3(-55f, StudioRoof, 84f));
            // Lights on a rig, pointed at the stage.
            foreach (float z in new[] { 82f, 87f })
            {
                m.Tube(0x8f9ba1, .05f, new Vector3(-65f, 5.3f, z), new Vector3(-45f, 5.3f, z));
                for (int i = 0; i < 6; i++)
                {
                    float x = -63.4f + i * 3.4f;
                    m.Tube(Ink, .2f, new Vector3(x, 5.1f, z), new Vector3(x, 4.8f, z - .35f));
                    m.Oval(new(x, 4.79f, z - .36f), new(.17f, .1f, .17f), Cream, 12);
                }
            }
            // The control desk: forty sliders, one of which does something.
            var desk = new Vector3(-44.2f, 0f, 84f);
            Block(desk + Vector3.up * .6f, new(1.2f, 1.2f, 5f));
            m.Box(desk + Vector3.up * .45f, new(1.1f, .9f, 4.8f), 0x5c6c78, .04f);
            m.Box(desk + Vector3.up * .95f, new(1.1f, .1f, 4.9f), Ink, .02f);
            for (int i = 0; i < 20; i++)
                m.Box(desk + new Vector3(-.2f + i % 2 * .3f, 1.02f, -2.1f + i * .22f), new(.12f, .04f, .06f), i % 5 == 0 ? Red : i % 3 == 0 ? Gold : Cream, 0f);
            for (int i = 0; i < 4; i++)
            {
                m.Box(new(StudioEast - Thick - .12f, 2.4f, 82.2f + i * 1.25f), new(.2f, .95f, 1.15f), Ink, .03f);
                m.Box(new(StudioEast - Thick - .23f, 2.4f, 82.2f + i * 1.25f), new(.03f, .78f, .98f), i == 2 ? 0x86b94c : 0x4b7f8c, 0f);
            }
            m.Batch("Rig and control desk");
            prompter = Letter("SMILE", new(-55f, 2.6f, 83.92f), 0f, .055f, Gold);
        }

        void Audience()
        {
            foreach (int s in Sides)
            for (int row = 0; row < 3; row++)
            {
                var at = new Vector3(StudioDoorX + s * 4.6f, 0f, 89.6f + row * 2.1f);
                Block(at + Vector3.up * .45f, new(5.6f, .9f, .6f));
                m.Box(at + Vector3.up * .45f, new(5.6f, .1f, .6f), Wood, .02f);
                m.Box(at + new Vector3(0f, .8f, .27f), new(5.6f, .34f, .07f), Wood, .02f);
                for (int i = 0; i < 4; i++)
                    m.Box(at + new Vector3(-2.4f + i * 1.6f, .21f, 0f), new(.1f, .42f, .5f), Iron, 0f);
                // On every seat, instructions.
                for (int i = 0; i < 5; i++)
                    m.Box(at + new Vector3(-2.2f + i * 1.1f, .52f, -.05f), new(.22f, .02f, .3f), Cream, 0f, new(0f, i * 13 % 9 - 4f, 0f));
            }
            m.Batch("Audience");
            Sign("CLAP WHEN HE BREATHES IN", new(StudioDoorX, 3.5f, StudioNorth - Thick - .04f), 0f, .036f, Ink, Gold, Cream);
        }

        void AirLights()
        {
            void Box(Vector3 at, float z)
            {
                m.Box(at, new(1.9f, .56f, .16f), Ink, .03f);
                m.Box(at + new Vector3(0f, 0f, z), new(1.7f, .4f, .06f), 0x5c2320, 0f);
            }
            Vector3 indoors = new(-51.8f, 3.4f, 84f), outdoors = new(StudioDoorX, 3.4f, StudioNorth + .5f);
            Box(indoors, -.07f);
            m.Box(indoors + new Vector3(0f, 0f, .07f), new(1.7f, .4f, .06f), 0x5c2320, 0f); // the audience has to know when to behave
            Box(outdoors, .07f);
            m.Tube(Iron, .03f, indoors + Vector3.up * .2f, new Vector3(indoors.x, StudioRoof, indoors.z));
            m.Batch("On-air boxes");
            Letter("ON AIR", indoors + new Vector3(0f, 0f, -.13f), 0f, .036f, Cream);
            Letter("ON AIR", indoors + new Vector3(0f, 0f, .13f), 180f, .036f, Cream);
            Letter("ON AIR", outdoors + new Vector3(0f, 0f, .13f), 180f, .036f, Cream);
            foreach (int s in Sides)
                m.Box(indoors + new Vector3(0f, 0f, s * .08f), new(1.72f, .42f, .06f), 0xe01808, 0f);
            m.Box(outdoors + new Vector3(0f, 0f, .08f), new(1.72f, .42f, .06f), 0xe01808, 0f);
            airLights = m.Batch("On air", true).gameObject;
            airLights.GetComponent<MeshRenderer>().sharedMaterial.SetColor("_EmissionColor", new Color(1.3f, .06f, .02f)); // red, not lamp-yellow
            airLights.SetActive(false);
        }
    }
}
