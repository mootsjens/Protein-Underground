using UnityEngine;

namespace ProteinUnderground.Editor.Intro
{
    sealed partial class IntroFilm
    {
        // ================================================================ 2. The campaign

        void Campaign(float t, Line[] lines)
        {
            if (t < lines[1].s - .25f) { RonRally(t, lines); return; }
            Places(m_Stall);
            m_Stage.Sky(12.5f, .75f);
            Key(m_Stall.Way(.35f, -1.5f, -.8f), 1.25f);
            Grade(-12, .55f, 4);
            bool vote = t > lines[2].s - .15f;
            float u = t - (lines[1].s - .25f), rise = Ss(lines[2].s - .15f, lines[2].s + .1f, t);
            float[] spots = { -2.35f, -1.68f, -1, 1.22f, 1.88f, 2.5f };
            for (int i = 0; i < 6; i++)
            {
                var who = m_Vegans[i];
                int inward = i < 3 ? 1 : -1;
                who.Size(0).Stand(m_Stall.At(spots[i], 0, -.15f - .22f * (i % 2)), m_Stall.Yaw(inward * 14), 1, t);
                if (vote)
                {
                    foreach (int side in new[] { -1, 1 }) who.Raise(side, Mix(12, 158 + 9 * Mathf.Sin(t * 12 + i + side), rise), 12);
                    who.Look(-6, 0).Face(.35f + .25f * Mathf.Sin(t * 12 + i), -.1f);
                }
                else Hope(who, i, u, t, inward);
            }
            // A wave to the crowd there might have been, then a hand for anyone at all.
            float greet = Pulse(.5f, 2.1f, u), offer = Pulse(2.6f, 4.3f, u) * (1 - rise);
            m_Thyme.Stand(m_Stall.At(-.08f, 0, .02f), m_Stall.Yaw(0), 1.04f, t, Talk("thyme", t), vote ? 1 : .2f, 3 + 6 * offer);
            m_Thyme.Look(-6 - 6 * rise + 4 * Talk("thyme", t), (16 * Mathf.Sin(t * 1.5f) * (1 - offer) - 8 * offer) * (1 - rise), 4 + 5 * offer);
            var idle = Vector3.Lerp(m_Stall.At(.42f, 1.02f, .42f), m_Stall.At(.66f + .13f * Mathf.Sin(t * 11), 1.98f, .3f), greet);
            idle = Vector3.Lerp(idle, m_Stall.At(.3f, 1.66f + .05f * Mathf.Sin(t * 7), .86f), offer);
            // One finger to the sky, for less.
            m_Thyme.Reach(-1, Vector3.Lerp(idle, m_Stall.At(.42f, 2.06f, .22f), rise), new Vector3(-1, -.6f, 0));
            // The audience.
            float start = lines[2].e + .3f, hop = Mathf.Clamp01((t - start) / .45f), away = Mathf.Clamp01((t - start - .45f) / 1.14f);
            bool flying = t > start + .45f;
            var ground = V(2.45f, .02f, 1.75f);
            var bowl = V(1.28f, .98f, .95f);
            var at = flying ? Vector3.Lerp(bowl, V(3.7f, 3.4f, 2.4f), away * away * .4f + away * .6f) : Vector3.Lerp(ground, bowl, hop) + Vector3.up * (.5f * Mathf.Sin(hop * Mathf.PI));
            float turn = flying ? 78 : t > start - .2f ? -80 : -62 + 26 * Mathf.Sin(t * 1.1f);
            Lay(m_Pigeon, m_Stall.At(at.x, at.y, at.z), m_Stall.Facing(turn) * Quaternion.Euler(flying ? -24 : 0, 0, 0), 1.45f);
            bool flap = t > start;
            for (int i = 0; i < 2; i++)
            {
                int s = i * 2 - 1;
                m_PigeonWings[i].localRotation = flap ? Quaternion.Euler(0, 0, -s * (10 + 50 * Mathf.Sin(t * 42))) : Quaternion.Euler(0, s * 72, s * 74);
            }
            float peck = flap ? 0 : Mathf.Max(0, Mathf.Sin(t * 5.5f)) * (Mathf.Sin(t * 1.3f) > 0 ? 1 : 0);
            m_PigeonHead.localPosition = new Vector3(0, .36f - .1f * peck, .17f + .05f * peck + (flap ? 0 : .015f * Mathf.Sin(t * 9)));
            m_PigeonHead.localRotation = Quaternion.Euler(40 * peck, 0, 0);
            m_StolenCelery.Show(flying);
            m_StallCelery.Show(!flying);
            Aim(m_Stall, V(Mix(-.5f, .35f, u / 7.8f), 1.72f, 7.6f - 1.15f * u / 7.8f), V(.1f, 1.5f, 0), 41);
        }

        static float Pulse(float from, float to, float t) => Ss(from, from + .35f, t) * (1 - Ss(to - .35f, to, t));

        /// <summary>Six people waiting for a crowd, each in their own way.</summary>
        void Hope(Person who, int i, float u, float t, int inward)
        {
            float pitch = 2 + 2 * Mathf.Sin(t * 3 + i), yaw = inward * 24, roll = 0;
            void Arm(int side, float up, float height, float swing) =>
                who.Raise(side, Mix(10, height + swing * Mathf.Sin(t * 13 + i), up), Mix(10, 24, up));
            switch (i)
            {
                case 0: // Nods along. Nobody has said anything yet.
                    pitch += 11 * Mathf.Sin(u * 8) * Pulse(.4f, 1.9f, u);
                    yaw = Mix(yaw, 0, Pulse(2.3f, 4.2f, u));
                    break;
                case 1: // Waves at the far end of the street.
                    float hello = Pulse(1, 2.9f, u);
                    if (hello > 0) Arm(1, hello, 148, 15);
                    yaw = Mix(yaw, -32, hello);
                    break;
                case 2: // Looks for the crowd, first one way, then the other.
                    yaw = 42 * Mathf.Sin(u * 1.7f);
                    break;
                case 3: // A small, brave wave.
                    float brave = Pulse(2.4f, 4.1f, u);
                    if (brave > 0) Arm(-1, brave, 112, 11);
                    yaw = Mix(yaw, 6, brave);
                    break;
                case 4: // Has seen the audience.
                    float seen = Pulse(1.5f, 4.6f, u);
                    yaw = Mix(yaw, 34, seen);
                    pitch += 16 * seen;
                    roll = 9 * seen;
                    break;
                case 5: // Shrugs.
                    float shrug = Pulse(2.9f, 3.9f, u);
                    if (shrug > 0) foreach (int side in new[] { -1, 1 }) who.Raise(side, Mix(10, 34, shrug), Mix(10, 75, shrug));
                    yaw = Mix(yaw, 0, Pulse(.8f, 2.4f, u) + shrug);
                    break;
            }
            who.Look(pitch, yaw, roll);
        }

        void RonRally(float t, Line[] lines)
        {
            Places(m_Rally);
            m_Stage.Sky(16.9f, 0);
            Grade(12, .1f, 8);
            Key(m_Rally.Way(-.55f, -.6f, -.75f), 1.35f);
            float bounce = .06f * Mathf.Sin(t * 5), mouth = Talk("ron", t), up = Ss(lines[0].e - .35f, lines[0].e + .15f, t);
            const float s = 1.35f, floor = 1.12f;
            m_Ron.Stand(m_Rally.At(0, floor, 0), m_Rally.Yaw(0), s, t, mouth);
            m_Ron.Look(-2 + 6 * mouth, 12 * Mathf.Sin(t * .9f), -3);
            for (int i = 0; i < 2; i++)
            {
                int side = i * 2 - 1; // his right is on the left of the picture
                m_Ron.Reach(side, m_Rally.At(-side * 1.02f, floor + Mix(2.62f, 2.92f, up) + bounce, .12f), new Vector3(side, -.5f, .2f));
                var fist = m_Ron.Fist(side);
                var bench = i == 0 ? m_BenchR : m_BenchL;
                float wobble = 4 * Mathf.Sin(t * 5 + side);
                Lay(bench, fist + Vector3.up * .13f, m_Rally.Facing(0) * Quaternion.Euler(0, 0, wobble), 1.15f);
                var rider = i == 0 ? m_Folk[2] : m_Folk[6];
                const float small = .6f;
                rider.Size(.3f).Stand(fist + Vector3.up * (.23f - .52f * small) + m_Rally.Way(0, 0, .02f), m_Rally.Yaw(0), small, t).Sit();
                foreach (int arm in new[] { -1, 1 }) rider.Raise(arm, 150 + 18 * Mathf.Sin(t * 8 + side), 14);
                rider.Look(-6, 0).Face(.5f + .3f * Mathf.Sin(t * 8 + side), .1f);
            }
            // The voters, from behind, with their opinion of him in the air.
            float[] x = { -4.3f, -2.75f, 2.7f, 4.35f, -3.6f, 3.55f, -1.55f, 1.6f };
            float[] z = { 6.6f, 7.1f, 7.1f, 6.6f, 4.7f, 4.7f, 5.3f, 5.3f };
            int[] who = { 0, 1, 3, 4, 5, 7, 8, 9 };
            for (int i = 0; i < x.Length; i++)
            {
                var fan = m_Folk[who[i]];
                float hop = Mathf.Abs(Mathf.Sin(t * 4.5f + i));
                fan.Size(1.8f + .1f * (i % 3)).Stand(m_Rally.At(x[i], .05f * hop, z[i]), m_Rally.Yaw(180), 1.12f, t);
                int arm = i % 2 == 0 ? 1 : -1;
                fan.Raise(arm, 152 + 10 * Mathf.Sin(t * 4.5f + i), 34 - 30 * hop, 1).Look(-12, 0);
                Hold(m_Bells[i], fan, arm, m_Rally.Facing(8 * Mathf.Sin(t * 6 + i)), 1.1f);
            }
            float k = t / 4.6f;
            Aim(m_Rally, V(Mix(-1.1f, .5f, k), 2.35f, Mix(12.6f, 10.9f, k)), V(0, 3.75f, 0), 38);
        }

        // ================================================================ 3. Election day

        void Vote(float t, Line[] lines)
        {
            float first = lines[0].e + .35f, second = first + 2.35f;
            if (t < first)
            {
                Places(m_Hall);
                m_Stage.Sky(11, 0);
                Key(m_Hall.Way(.45f, -.75f, -.8f), 1.1f);
                foreach (var booth in m_Booths) booth.Show(true);
                int[] who = { 0, 5, 1 };
                for (int i = 0; i < 3; i++)
                {
                    float wobble = 1.7f * Mathf.Sin(t * (7 + i) + i);
                    m_Booths[i].Put((i - 1) * 3.6f, 0, 0, 1, new(0, 0, wobble));
                    var voter = m_Folk[who[i]];
                    voter.Size(2.05f).Stand(m_Hall.At((i - 1) * 3.6f, .01f, .02f), m_Hall.Yaw(0), 1.3f, t);
                    voter.Bend(4, 0, -wobble).Look(26 + 3 * Mathf.Sin(t * 5 + i), 10 * Mathf.Sin(t * 2.3f + i * 2)).Face(0, .8f);
                    // Elbows out: there is nowhere else for them.
                    foreach (int side in new[] { -1, 1 })
                        voter.Reach(side, voter.Root.TransformPoint(side * .2f, 1.06f + .02f * Mathf.Sin(t * 9 + side), .36f), new Vector3(side, .15f, 0));
                }
                Aim(m_Hall, V(0, 1.75f, 9.1f - .35f * t), V(0, 1.95f, 0), 37);
                return;
            }
            if (t < second)
            {
                float u = t - first;
                Places(m_Desk);
                m_Stage.Sky(11, 0);
                Key(m_Desk.Way(.5f, -.7f, -.9f), 1.15f);
                float snap = Ss(.35f, .42f, u), press = Ss(.75f, 1, u), lift = Ss(1.45f, 1.9f, u);
                bool pressed = u > .98f;
                m_PencilTip.Show(u < 1.05f);
                m_Pencil.Show(u < 1.05f);
                // It touches the paper and gives up.
                float write = .05f * Mathf.Sin(u * 30) * (1 - snap);
                m_PencilTip.Put(.98f + write, .72f - .35f * snap * u, .2f, 1.15f, new(-14, 0, -24 - 40 * snap));
                m_Pencil.Put(.98f + write + 1.5f * snap * (u - .3f), .72f + (snap > 0 ? 2.2f * (u - .35f) - 5 * (u - .35f) * (u - .35f) : 0), .2f + .5f * snap, 1.15f, new(-14, 0, -24 - 260 * Mathf.Max(0, u - .35f)));
                float pop = Ease.Pop(.38f, u, .2f) * (1 - Ss(.95f, 1.1f, u));
                m_Snap.Show(pop > .01f);
                m_Snap.Put(2.75f, 1.75f, .3f, Mathf.Max(.01f, pop), new(0, 0, -8));
                m_Print.Show(pressed);
                m_Print.Put(.86f, .72f, .02f, 1, new(0, 0, 4));
                float shake = u > 1 && u < 1.2f ? .03f * Mathf.Sin(u * 90) : 0;
                float y = Mix(Mix(-5.2f, .72f, press), -5.6f, lift), depth = Mix(.75f, -.42f, Ss(.9f, 1, u)) + 1.1f * Ss(1.4f, 1.55f, u);
                m_Thumb.Put(.88f + .5f * lift, y, depth, 1, new(Mix(-8, 0, press), 0, 4));
                float jolt = u > .98f ? .05f * Mathf.Max(0, 1 - (u - .98f) * 5) * Mathf.Sin(u * 80) : 0;
                Aim(m_Desk, V(.1f, .1f + jolt, 8.2f - .25f * u), V(.1f, -.1f + jolt, 0), 39);
                return;
            }
            {
                float u = t - second;
                Places(m_Hall);
                m_Stage.Sky(11, 0);
                Key(m_Hall.Way(.45f, -.75f, -.8f), 1.1f);
                foreach (var booth in m_Booths) booth.Show(false);
                Lay(m_RonBox, m_Hall.At(-1.35f, 0, 0), m_Hall.Facing(0) * Quaternion.Euler(0, 0, .5f * Mathf.Sin(t * 18)), 1.55f);
                Lay(m_ThymeBox, m_Hall.At(1.75f, 0, .1f), m_Hall.Facing(-6), 1.1f);
                // A heap in the box, a mess on the floor and more on the way.
                for (int i = 0; i < 45; i++)
                {
                    var sheet = m_Ballots[i];
                    if (i % 23 == 22) continue;
                    float h = Ease.Hash(i), g = Ease.Hash(i + 70);
                    if (i < 20) Lay(sheet, m_Hall.At(-1.35f + (h - .5f) * 1.5f, 1.72f + .42f * g * (1 - Mathf.Abs(h - .5f) * 1.6f), (Ease.Hash(i + 20) - .5f) * .9f), m_Hall.Facing(0) * Quaternion.Euler(-50 * g, 60 * (h - .5f), 140 * (g - .5f)), 1.15f);
                    else if (i < 32) Lay(sheet, m_Hall.At(-3.4f + h * 4.4f, .02f + .01f * (i - 20), .9f + 1.1f * g), m_Hall.Facing(0) * Quaternion.Euler(-90, h * 360, 0), 1.15f);
                    else
                    {
                        float fall = Mathf.Repeat(u * .8f + (i - 32) / 12f, 1), wide = 1.7f * (1 - fall);
                        Lay(sheet, m_Hall.At(-1.35f + Mathf.Sin(i * 2.1f) * wide + .15f * Mathf.Sin(fall * 9 + i), Mix(4.9f, 1.85f, fall), .1f + .5f * Mathf.Cos(i * 1.7f) * (1 - fall)), m_Hall.Facing(0) * Quaternion.Euler(fall * 300 + i * 30, fall * 200, fall * 240 + i * 50), 1.15f);
                    }
                }
                Lay(m_Ballots[22], m_Hall.At(1.62f, 1.3f, .1f), m_Hall.Facing(0) * Quaternion.Euler(-8, 0, 8), .95f);
                Lay(m_Leaves[0], m_Hall.At(1.98f, 1.26f, .12f), m_Hall.Facing(0) * Quaternion.Euler(0, 0, -14 + 5 * Mathf.Sin(t * 2)), 1.9f);
                Aim(m_Hall, V(Mix(-.5f, .35f, u / 3.2f), 1.7f, Mix(6.9f, 6.3f, u / 3.2f)), V(.05f, 1.55f, 0), 38);
            }
        }

        // ================================================================ 4. How to win an election

        void Night()
        {
            Places(m_Count);
            m_Stage.Sky(23, 0);
            Key(m_Count.Way(-.5f, -.7f, -.6f), .32f, new Color(.55f, .68f, 1));
            Grade(6, .55f, 8);
            m_CountTable.Show(false);
            m_Compost.Show(false);
            m_CountDecor.Show(true);
            m_Fine.transform.parent.Show(false);
            foreach (var (sheet, _) in m_Sheets) sheet.Show(false);
            m_RoomLight.intensity = 9;
            m_FaceLight.intensity = 0;
        }

        void Shine(Vector3 from, Vector3 at, bool beam = true)
        {
            Lay(m_Torch, from, Quaternion.LookRotation(at - from));
            m_Beam.Show(beam);
        }

        void Cheat(float t, Line[] lines)
        {
            Night();
            if (t < 4.4f) Compost(t);
            else if (t < 7.9f) Stamping(t, t - 4.4f);
            else if (t < 14) FourVoters(t, lines);
            else Caught(t, t - 14, lines);
            if (t < .5f) Fade(1 - Ss(0, .5f, t), Color.black);
        }

        void Compost(float t)
        {
            m_Compost.Show(true);
            m_Compost.Put(1.95f, 0, .1f);
            float tip = Ss(1.2f, 2, t);
            var sage = m_Vegans[0];
            sage.Size(0).Stand(m_Count.At(-.35f, 0, .1f), m_Count.Yaw(62), 1.05f, t).Bend(Mix(-6, 12, tip));
            // Tip the ballots over the edge and shake out the last ones.
            float shake = tip > .9f ? .035f * Mathf.Sin(t * 22) * (1 - Ss(3.2f, 3.7f, t)) : 0;
            var hold = m_Count.At(Mix(.33f, .84f, tip), Mix(1.12f, 1.87f, Ss(1, 1.65f, t)) + shake, .16f);
            const float s = .72f;
            var turn = m_Count.Facing(0) * Quaternion.Euler(0, 0, Mix(0, 128, tip));
            Lay(m_RonBox, hold - turn * new Vector3(0, .5f * s, 0), turn, s);
            foreach (int side in new[] { -1, 1 })
                sage.Reach(side, m_RonBox.TransformPoint(side > 0 ? new Vector3(.3f, .06f, .44f) : new Vector3(.3f, .06f, -.44f)), new Vector3(side, -1, 0), .5f);
            sage.LookAt(m_Count.At(1.7f, 1.1f, .1f)).Face(tip > .5f ? .25f : 0, -.8f);
            var mouth = m_RonBox.TransformPoint(0, 1.1f, 0);
            for (int i = 0; i < 45; i++)
            {
                if (i == 22) continue;
                var sheet = m_Ballots[i];
                float h = Ease.Hash(i), w = (t - 1.5f - i * .05f) / .55f;
                if (w <= 0)
                {
                    if (i > 11) continue;
                    // Still in the box, sticking out of the slot.
                    Lay(sheet, m_RonBox.TransformPoint(((i * 41 % 100) / 100f - .5f) * .8f, 1.08f + .06f * h, (h - .5f) * .3f), turn * Quaternion.Euler(12 * h, 0, 50 * (h - .5f)), .72f);
                    continue;
                }
                if (w >= 1) continue;
                var into = m_Count.At(1.85f + (h - .5f) * 1.2f, 1.1f, .1f + (Ease.Hash(i + 5) - .5f) * .6f);
                Lay(sheet, Vector3.Lerp(mouth + turn * new Vector3((Ease.Hash(i + 31) - .5f) * .5f, 0, 0), into, w) + Vector3.up * (.1f * Mathf.Sin(w * Mathf.PI)), m_Count.Facing(0) * Quaternion.Euler(w * 300 + i * 40, w * 160, w * 200), 1);
            }
            // The Minister lights the way and keeps his gloves clean.
            m_Thyme.Stand(m_Count.At(-2.15f, 0, .35f), m_Count.Yaw(58), 1.05f, t, Talk("thyme", t), .7f, 5);
            m_Thyme.Look(4 + 5 * Talk("thyme", t), Mix(-34, 6, Ss(.2f, .9f, t)), 3);
            var hand = m_Count.At(-1.52f, 1.32f + .012f * Mathf.Sin(t * 3), .68f);
            m_Thyme.Reach(-1, hand, new Vector3(-.4f, -1, 0));
            Shine(m_Thyme.Hand(-1), Vector3.Lerp(m_Count.At(.1f, 1.45f, .1f), m_Count.At(1.35f, 1.15f, .1f), Ss(.9f, 1.8f, t)));
            Aim(m_Count, V(Mix(-.6f, .25f, t / 4.4f), 1.55f, 6.4f - .13f * t), V(-.1f, 1.5f, 0), 38);
        }

        void Stamping(float t, float u)
        {
            m_CountTable.Show(true);
            m_RoomLight.intensity = 7;
            m_FaceLight.intensity = 9;
            m_FaceLight.transform.Put(-1.3f, 2.5f, 2);
            const float beat = .58f, gap = .92f;
            int n = Mathf.FloorToInt(u / beat);
            float f = u / beat - n;
            float down = f < .28f ? Ss(0, .22f, f) : 1 - Ss(.3f, .7f, f), slide = Ss(.62f, 1, f);
            for (int i = 0; i < m_Sheets.Count; i++)
            {
                int k = i - 6;
                var (sheet, mark) = m_Sheets[i];
                sheet.Show(true);
                sheet.Put((k - slide) * gap, .9f, .42f, 1, new(-90, 0, 0));
                mark.Show(k < 0 || k == 0 && f > .24f);
            }
            var willow = m_Vegans[3];
            willow.Size(0).Stand(m_Count.At(.05f, .05f, -.72f), m_Count.Yaw(0), 1.12f, t).Bend(Mix(6, 24, down));
            var stamp = m_Count.At(Mix(.5f, .02f, down), Mix(1.34f, .93f, down), Mix(.25f, .47f, down));
            Lay(m_Stamp, stamp, m_Count.Facing(0) * Quaternion.Euler(Mix(-14, 0, down), 0, Mix(-22, 0, down)), 1.35f);
            willow.Reach(1, stamp + Vector3.up * .36f, new Vector3(1, -.1f, -.3f)).Reach(-1, stamp + Vector3.up * .3f, new Vector3(-1, -.1f, -.3f));
            willow.Look(Mix(4, -6, down), 6 * Mathf.Sin(u * 2)).Face(down > .7f ? .4f : 0, -.9f);
            Pane("VOTES FOR THYME", (6 + n * 1163 + (f > .24f ? 1163 : 0)).ToString("N0", System.Globalization.CultureInfo.InvariantCulture));
            float jolt = f > .22f && f < .42f ? .018f * Mathf.Sin(f * 90) * (1 - (f - .22f) * 5) : 0;
            Aim(m_Count, V(Mix(-.35f, .3f, u / 3.5f), 2.35f + jolt, 3.5f), V(0, 1.27f + jolt, 0), 42);
        }

        void Pane(string title, string number)
        {
            m_Pane.Show(true);
            if (m_PaneTitle.text != title)
            {
                m_PaneTitle.text = title;
                IntroPaint.Fit(m_PaneTitle, .055f, .95f);
            }
            m_PaneNumber.text = number;
        }

        void FourVoters(float t, Line[] lines)
        {
            float again = lines[2].s - .25f;
            float[] starts = { 7.9f, 9, again, 11.8f };
            int k = t < 9 ? 0 : t < again ? 1 : t < 11.8f ? 2 : 3;
            float s = t - starts[k], drop = Ss(.35f, .7f, s), pop = Ease.Pop(0, s, .3f);
            m_RoomLight.intensity = 12;
            m_FaceLight.intensity = 9;
            m_FaceLight.transform.Put(-.6f, 2.5f, 3.2f);
            m_FaceLight.range = 8;
            var river = m_Vegans[1];
            // A spin between disguises.
            float spin = k == 0 ? 0 : 360 * (1 - Ss(0, .3f, s));
            river.Size(0).Stand(m_Count.At(-1.15f, 0, .1f), m_Count.Yaw(24 + spin), 1.08f, t);
            float mouth = Talk("river", t);
            river.Look(-3 + 5 * mouth, 14 - 26 * Ss(.75f, 1, s) * (1 - Ss(2.2f, 2.4f, s)), 3 * Mathf.Sin(t * 3)).Face(mouth, -.3f);
            m_Disguises[k].Show(true);
            m_Disguises[k].localScale = Vector3.one * Mathf.Max(.01f, pop);
            Lay(m_VoteBox, m_Count.At(.12f, 0, .15f), m_Count.Facing(0), .98f);
            var slot = m_Count.At(.02f, 1.24f, .2f);
            var chest = m_Count.At(-.62f, 1.32f, .55f);
            var hand = Vector3.Lerp(chest, slot, drop);
            river.Reach(-1, hand, new Vector3(-.6f, -1, 0), .6f);
            if (s < .82f) Lay(m_Ballots[22], hand + Vector3.up * Mix(.12f, -.12f, Ss(.68f, .8f, s)), m_Count.Facing(0) * Quaternion.Euler(0, 0, 8), .8f);
            river.Reach(1, river.Root.TransformPoint(.3f, .98f, .05f), new Vector3(1, 0, -.6f), .8f);
            var zephyr = m_Vegans[5];
            float tick = Ss(.75f, .85f, s) * (1 - Ss(1, 1.1f, s));
            zephyr.Size(0).Stand(m_Count.At(1.55f, 0, .1f), m_Count.Yaw(-26), 1.02f, t);
            var board = zephyr.Root.TransformPoint(-.04f, 1.12f, .32f);
            zephyr.Reach(-1, zephyr.Root.TransformPoint(-.18f, 1.04f, .3f), new Vector3(-1, -1, 0), .6f).Reach(1, zephyr.Root.TransformPoint(.05f + .03f * tick, 1.17f + .05f * tick * Mathf.Sin(t * 30), .39f), new Vector3(1, -.6f, 0), .7f);
            Lay(m_Clipboard, board, zephyr.Root.rotation * Quaternion.Euler(-18, 0, 0), 1.05f);
            float nod = Ss(.9f, 1.1f, s) * (1 - Ss(1.7f, 1.9f, s));
            zephyr.Look(Mix(18, 2, nod) + 7 * nod * Mathf.Sin(t * 10), 12 * nod).Face(0, -.2f);
            if (k > 0 && s > .75f)
            {
                var fine = m_Fine.transform.parent;
                fine.Show(true);
                fine.Put(1.55f, 2.17f, .25f, Mathf.Max(.01f, Ease.Pop(.75f, s, .25f)));
            }
            Pane("BALLOTS CAST BY RIVER", (311 + k - (s < .75f ? 1 : 0)).ToString());
            Aim(m_Count, V(Mix(-.3f, .2f, (t - 7.9f) / 6), 1.5f, 5.35f - .05f * (t - 7.9f)), V(.12f, 1.4f, 0), 36);
        }

        void Caught(float t, float u, Line[] lines)
        {
            m_CountDecor.Show(false);
            m_RoomLight.intensity = 5;
            m_FaceLight.range = 6;
            m_FaceLight.intensity = 4.5f;
            m_FaceLight.transform.Put(-.7f, 1.95f, 1.7f);
            float seen = Ss(.1f, .35f, u), wink = Ss(lines[3].s + 1.2f, lines[3].s + 1.6f, t), cover = Ss(lines[3].e + .35f, lines[3].e + .85f, t);
            float mouth = Talk("thyme", t);
            m_Vegans[2].Size(0).Stand(m_Count.At(-.98f, 0, -.75f), m_Count.Yaw(18), 1, t).Look(0, 6).Face(0, -.9f);
            m_Vegans[0].Size(0).Stand(m_Count.At(1, 0, -.75f), m_Count.Yaw(-18), 1, t).Look(0, -6).Face(0, -.9f);
            m_Thyme.Stand(m_Count.At(0, 0, 0), m_Count.Yaw(0), 1, t, mouth, wink, 4 * seen);
            m_Thyme.Look(Mix(6, -3, seen) + 4 * mouth, Mix(-44, 0, seen) + 5 * Mathf.Sin(t * 1.6f) * seen, Mix(8, -3, seen));
            m_Thyme.Reach(1, m_Count.At(-.3f, 1.12f, .3f), new Vector3(1, -1, 0));
            // The leaf comes up from below and lands on the lens.
            var low = m_Count.At(.35f, 1.05f, .4f);
            m_Thyme.Reach(-1, Vector3.Lerp(low, m_Count.At(.12f, 1.66f, .62f), cover), new Vector3(-1, -.6f, 0));
            float close = Ss(.1f, 2.4f, u);
            Aim(m_Count, V(Mix(.12f, 0, seen), 1.73f, Mix(2.5f, 1.95f, close)), V(0, 1.78f, 0), 38);
            if (cover <= 0) return;
            m_Leaf.Show(true);
            float smack = cover >= 1 ? .03f * Mathf.Exp(-(t - lines[3].e - .85f) * 6) * Mathf.Sin((t - lines[3].e) * 40) : 0;
            m_Leaf.Put(Mix(2.6f, 0, cover), Mix(-3.2f, 0, cover), .3f, Mix(.8f, 1.12f, cover) + smack, new(0, 0, Mix(-50, 4, cover)));
        }

        // ================================================================ 5. The result

        void Result(float t, Line[] lines)
        {
            float second = lines[1].s - 1.7f;
            if (t < second) Screen(t, lines);
            else Chair(t, t - second, lines);
        }

        void Screen(float t, Line[] lines)
        {
            Places(m_Square);
            m_Stage.Sky(18.9f, 0);
            Grade(8, .15f, 8);
            float count = Ss(.25f, 1.5f, t), end = lines[0].e;
            bool hush = t > end;
            m_BarRon.localScale = new Vector3(Mathf.Max(.02f, .035f * count), 1, 1);
            m_BarThyme.localScale = new Vector3(Mathf.Max(.02f, 1.8f * count), 1, 1);
            m_ScoreRon.text = Mathf.RoundToInt(6 * count).ToString();
            m_ScoreThyme.text = Mathf.RoundToInt(9412 * count).ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
            float turnout = Ease.Pop(1.9f, t);
            m_Turnout.Show(turnout > .01f);
            m_Turnout.Put(0, 5.38f, .09f, Mathf.Max(.01f, turnout), new(0, 0, 2));
            float[] x = { -3.1f, -1.75f, .15f, 1.95f, 3.2f, -2.5f, -.75f, 1.15f, 2.6f, -3.9f };
            float[] z = { 6.4f, 6.9f, 7.2f, 6.9f, 6.3f, 4.6f, 4.9f, 5, 4.5f, 4.3f };
            for (int i = 0; i < x.Length; i++)
            {
                var fan = m_Folk[i];
                float low = Ss(end + .1f + .05f * i, end + .75f + .05f * i, t), hop = hush ? 0 : Mathf.Abs(Mathf.Sin(t * 4.5f + i)) * (1 - Ss(end - .4f, end, t));
                fan.Size(1.85f).Stand(m_Square.At(x[i], .05f * hop, z[i]), m_Square.Yaw(180), 1.22f, t);
                int arm = i % 2 == 0 ? 1 : -1;
                float up = Mix(150 + 12 * Mathf.Sin(t * 9 + i) * (hush ? 0 : 1), 10, low);
                if (i == 2) up = 158; // the last one to understand
                fan.Raise(arm, Mathf.Max(up, 22), Mix(20, 8, low), i == 2 && t > end + .75f ? .1f : 1).Look(Mix(-16, 14, i == 2 ? low * .2f : low), 0);
                if (i == 2)
                {
                    float fall = Mathf.Clamp01((t - end - .75f) / .45f);
                    var hand = fan.Grip(arm);
                    var floor = m_Square.At(1, .16f, z[i] + .3f);
                    float bounce = t > end + 1.2f ? .12f * Mathf.Abs(Mathf.Sin((t - end - 1.2f) * 11)) * Mathf.Exp(-(t - end - 1.2f) * 5) : 0;
                    var at = new Vector3(Mix(hand.x, floor.x, fall), Mix(hand.y, floor.y, fall * fall) + bounce, Mix(hand.z, floor.z, fall));
                    Lay(m_Bell, at, m_Square.Facing(0) * Quaternion.Euler(0, 0, -fall * 160), 1.15f);
                }
                else Hold(m_Bells[i], fan, arm, m_Square.Facing(10 * Mathf.Sin(t * 6 + i)), .95f);
            }
            // Follow the only sound in town down to the ground.
            float drop = Ss(end + .72f, end + 1.25f, t);
            Aim(m_Square, V(0, Mix(1.75f, 1.35f, drop), Mix(13.2f, 11.4f, Ss(0, end, t))), V(Mix(0, .4f, drop), Mix(4.55f, 1.02f, drop), Mix(0, 6, drop)), Mix(36, 40, drop));
        }

        void Chair(float t, float u, Line[] lines)
        {
            Places(m_Throne);
            m_Stage.Sky(11, 0);
            Key(m_Throne.Way(.4f, -.75f, -.85f), 1.15f, new Color(1, .95f, .85f));
            Grade(8, 0, 8);
            float mouth = Talk("thyme", t), down = Ss(.2f, .75f, u), order = Ss(lines[2].s - .2f, lines[2].s + .2f, t);
            float[] x = { -2.85f, -2.15f, -1.45f, 1.45f, 2.15f, 2.85f };
            for (int i = 0; i < 6; i++)
            {
                var who = m_Vegans[i];
                int inward = i < 3 ? 1 : -1;
                float hop = (1 - order) * Mathf.Abs(Mathf.Sin(t * 5 + i));
                who.Size(0).Stand(m_Throne.At(x[i], .02f + .07f * hop, .1f + .3f * (i % 2)), m_Throne.Yaw(inward * Mix(22, 34, order)), 1, t);
                foreach (int side in new[] { -1, 1 })
                    who.Raise(side, Mix(156 + 12 * Mathf.Sin(t * 10 + i + side), 9, order), Mix(14, 20, order));
                who.LookAt(m_Throne.At(0, 1.5f, .3f)).Face((1 - order) * (.4f + .3f * Mathf.Sin(t * 10 + i)), -.1f);
            }
            float settle = .03f * Mathf.Sin(Mathf.Clamp01((u - .7f) / .4f) * Mathf.PI);
            m_Thyme.Stand(m_Throne.At(0, .02f, Mix(.8f, .24f, down)), m_Throne.Yaw(0), 1.05f, t, mouth, .5f + .5f * Mathf.Sin(t * 2), -5 * down + 5 * order);
            m_Thyme.Sit(down, .7f - settle);
            m_Thyme.Look(-4 + 5 * mouth, 9 * Mathf.Sin(t * .8f) * (1 - order), 4 - 3 * order);
            // Hands on the armrests. One of them has something to say to you.
            var rest = m_Throne.At(.62f, 1.14f, .5f);
            var point = m_Throne.At(.4f, 1.72f + .04f * Mathf.Sin(t * 9) * mouth, .72f);
            m_Thyme.Reach(-1, Vector3.Lerp(Vector3.Lerp(m_Throne.At(.45f, 1.05f, .9f), rest, down), point, order), new Vector3(-1, -.7f, -.1f));
            m_Thyme.Reach(1, Vector3.Lerp(m_Throne.At(-.45f, 1.05f, .9f), m_Throne.At(-.6f, 1.16f, .5f), down), new Vector3(1, -.7f, -.1f));
            float push = Ss(1.2f, 9, u);
            Aim(m_Throne, V(0, Mix(1.6f, 1.62f, push), Mix(7.4f, 5.35f, push)), V(0, Mix(1.72f, 1.55f, push), 0), 37);
        }
    }
}
