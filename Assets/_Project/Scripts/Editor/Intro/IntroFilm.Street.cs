using UnityEngine;

namespace ProteinUnderground.Editor.Intro
{
    sealed partial class IntroFilm
    {
        const float Giant = 1.25f;
        static float Ss(float a, float b, float t) => Ease.Ss(a, b, t);
        static float Mix(float a, float b, float t) => Mathf.Lerp(a, b, t);
        static Vector3 V(float right, float up, float front) => new(right, up, front);

        void Places(Place shown)
        {
            Show(shown);
            bool street = shown == m_Street;
            foreach (var real in m_RealStreet) real.transform.Away(street || shown == m_Rally && real.name.StartsWith("StreetLamp"));
            foreach (var text in m_TvLettering) text.enabled = false;
            foreach (var light in m_StreetLights) light.enabled = false;
            foreach (var slogan in m_RealSlogans) slogan.transform.Away(true);
        }

        /// <summary>Main Street, this far into the year: 0 before the election, 1 a year after it.</summary>
        void Street(float year, float t, float bend = 0, float hour = 11, bool lamps = false)
        {
            Places(m_Street);
            m_Stage.Sky(hour, Mix(0, .8f, Ss(.1f, .9f, year)));
            foreach (var light in m_StreetLights) light.enabled = lamps;
            foreach (var light in m_ShopLights) light.enabled = true;
            foreach (var flip in m_Flips)
            {
                // A sign turns over like a card.
                const float half = .012f;
                float near = Mathf.Min(Mathf.Abs(year - flip.At), Mathf.Abs(year - flip.Again));
                flip.Turn.localScale = new Vector3(1, Mathf.Clamp(near / half, .02f, 1), 1);
                bool last = year >= flip.Again;
                flip.Old.Show(year < flip.At);
                flip.New.Show(year >= flip.At && !last);
                if (flip.Last) flip.Last.Show(last);
            }
            foreach (var (thing, from, until) in m_Changes) thing.Show(year >= from && year < until);
            foreach (var (plank, at, turn) in m_Planks)
            {
                float k = Ease.Pop(at, year, .02f);
                plank.Show(k > .01f);
                plank.localScale = Vector3.one * Mathf.Max(.01f, k);
                plank.localRotation = turn * Quaternion.Euler(0, 0, 40 * (1 - k));
            }
            for (int i = 0; i < m_LampJoints.Length; i++)
                m_LampJoints[i].localRotation = Quaternion.Euler(0, 0, i is > 1 and < 9 ? bend * 62 / 7 : 0);
            m_DairyDoor.Show(year < Eggs);
            m_NewDairyDoor.Show(year >= Eggs);
            m_NewDairyDoor.localRotation = Quaternion.identity;
            m_DairyDoor.localRotation = Quaternion.identity;
            m_DairyFrame.Show(true);
            m_DairyHole.Show(false);
            float box = Ease.Pop(Box, year, .02f), gate = Ease.Pop(Gate, year, .025f);
            m_SnitchBox.Show(box > .01f);
            m_SnitchBox.Put(2.1f, 0, 1.6f, Mathf.Max(.01f, box));
            m_Checkpoint.Show(gate > .01f);
            m_Checkpoint.Put(-8.8f, 0, 4.2f, Mathf.Max(.01f, gate));
            m_CheckpointBar.localRotation = Quaternion.Euler(0, 0, 2 * Mathf.Sin(t * 2));
            m_Oops.Show(false);
        }

        /// <summary>Two people pressing barbells behind each gym's window.</summary>
        void Lifters(float t, float year)
        {
            for (int i = 0; i < 4; i++)
            {
                bool west = i < 2;
                if (year >= (west ? WestShut : EastShut)) continue;
                float x = west ? West - 2.15f + 2.4f * i : East - .2f + 2.4f * (i - 2);
                var who = m_Folk[i];
                float press = .5f + .5f * Mathf.Sin(t * 3.4f + i * 2);
                who.Size(Mix(1.9f, .4f, year)).Stand(m_Street.At(x, .05f, -1.55f), m_Street.Yaw(i % 2 == 0 ? 8 : -8), 1.12f, t);
                Press(who, m_Barbells[i], press, year);
            }
        }

        void Press(Person who, Transform bar, float up, float strain)
        {
            var root = who.Root;
            float s = root.localScale.y;
            var hands = root.position + root.rotation * new Vector3(0, Mix(1.36f, 1.79f, up) * s, Mix(.3f, .1f, up) * s);
            Lay(bar, hands, root.rotation * Quaternion.Euler(0, 0, 2 * Mathf.Sin(up * 9)), 1.1f);
            foreach (int side in new[] { -1, 1 })
                who.Reach(side, hands + root.rotation * new Vector3(side * .47f * s, 0, 0), new Vector3(side, -.7f, .5f));
            who.Look(Mix(4, -14, up), 0).Face(up > .4f ? .25f * (up - .4f) : 0, -.5f);
        }

        /// <summary>Somebody crossing the picture on the pavement or the road.</summary>
        Person Stroll(Person who, float from, float front, float gone, int way, float speed, float scale, float t) =>
            who.Walk(m_Street.At(from + way * gone, .02f, front), m_Street.Yaw(way * 90), scale, t, gone, speed);

        void LampLean(float t, float bend)
        {
            // He leans on the post, and the post gives.
            float tilt = Mix(9, 25, bend);
            var feet = m_Street.At(3.72f, .02f, 1.62f);
            m_Postman.Size(1.95f).Stand(feet, m_Street.Yaw(-6), Giant, t);
            m_Postman.Root.rotation = m_Postman.Root.rotation * Quaternion.Euler(0, 0, tilt);
            int joint = 5;
            var grip = m_LampJoints[joint].TransformPoint(0, .1f, 0);
            m_Postman.Reach(-1, grip, new Vector3(-.4f, -1, -.2f)).Look(2, bend > .1f ? -20 * bend : 10 * Mathf.Sin(t), -tilt * .6f);
            m_Postman.Reach(1, m_Postman.Root.TransformPoint(.34f, .95f, .06f), new Vector3(1, .2f, -.5f), .8f);
            m_Postman.Face(0, bend > .6f ? .5f : 0);
        }

        // ================================================================ 1. A town full of strong people

        void Town(float t, Line[] lines)
        {
            float cut1 = lines[0].e + .5f, cut2 = lines[1].e + .35f, crash = lines[2].s - .35f;
            if (t < cut1)
            {
                float bend = Ss(2.6f, 3.8f, t);
                Street(0, t, bend);
                Lifters(t, 0);
                LampLean(t, bend);
                // Granny moves house. All of it.
                const float speed = 1.75f;
                float gone = t * speed;
                Stroll(m_Granny.Size(1.75f), -5.6f, 5.4f, gone, 1, speed, 1.34f, t);
                float s = m_Granny.Root.localScale.y;
                foreach (int side in new[] { -1, 1 })
                    m_Granny.Reach(side, m_Granny.Root.TransformPoint(side * .4f, 1.79f, .02f), new Vector3(side, -.3f, .2f), .1f);
                m_Granny.Look(-4, -50 * Ss(1.2f, 1.8f, t) * (1 - Ss(3.6f, 4.2f, t)));
                var hands = (m_Granny.Grip(-1) + m_Granny.Grip(1)) / 2;
                Lay(m_Sofa, hands + Vector3.up * .05f, m_Street.Facing(0) * Quaternion.Euler(0, 0, 2.5f * Mathf.Sin(t * 5)), 1.12f);
                Stroll(m_Folk[7].Size(2), -8.2f, 2.2f, t * 1.25f, 1, 1.25f, Giant, t);
                Stroll(m_Folk[5].Size(1.8f), 2.6f, 3, t * 1.5f, -1, 1.5f, Giant, t);
                Aim(m_Street, V(Mix(-2.2f, 1.6f, t / 4.7f), 2, 13.2f - .7f * t / 4.7f), V(Mix(-1.4f, 1.5f, t / 4.7f), 2.75f, 0), 40);
                Fade(1 - Ss(0, .7f, t), Color.black);
                return;
            }
            if (t < cut2)
            {
                float u = t - cut1, q = Ss(1.15f, 1.85f, u);
                Street(0, t);
                Lifters(t, 0);
                Stroll(m_Folk[8].Size(1.9f), 4.5f, 2, u * 1.5f, -1, 1.5f, Giant, t);
                m_Butcher.Size(2).Stand(m_Street.At(Butcher + .5f, .02f, 1.7f), m_Street.Yaw(0), Giant, t);
                // Two hams, curled like dumbbells.
                for (int i = 0; i < 2; i++)
                {
                    int side = i * 2 - 1;
                    float curl = .5f + .5f * Mathf.Sin(t * 6 + i * Mathf.PI);
                    m_Butcher.Reach(side, m_Butcher.Root.TransformPoint(side * Mix(.62f, .52f, curl), Mix(1.12f, 1.62f, curl), .38f), new Vector3(side * .4f, -1, -.2f));
                    Lay(i == 0 ? m_Hams : m_HamB, m_Butcher.Grip(side) + Vector3.up * .1f, m_Street.Facing(0) * Quaternion.Euler(0, 0, side * (18 - 30 * curl)), 1.7f);
                }
                m_Butcher.Look(0, 6 * Mathf.Sin(t * 6)).Face(.35f + .2f * Mathf.Sin(t * 6), -.2f);
                Aim(m_Street, V(Mix(Mix(1.4f, .2f, u / 1.5f), Butcher + 1.2f, q), 1.75f, Mix(7.4f, 6.4f, q)), V(Mix(Mix(.8f, -.6f, u / 1.5f), Butcher + .3f, q), Mix(1.95f, 1.75f, q), 0), 42);
                return;
            }
            // Kevin leaves the dairy. So does the door.
            float w = t - crash;
            bool out_ = w >= 0;
            Street(0, t);
            float at = Dairy + 1.9f, shake = out_ ? .05f * Mathf.Max(0, 1 - w * 2.4f) * Mathf.Sin(w * 50) : 0;
            if (!out_)
            {
                // Something large is trying the handle.
                float rattle = Mathf.Sin(t * 16) > .2f ? 1 : 0;
                m_DairyDoor.localRotation = Quaternion.Euler(0, 1.8f * rattle * Mathf.Sin(t * 61), 0);
                m_DairyDoor.localPosition += new Vector3(0, 0, .035f * rattle);
                m_DairyFrame.localPosition = new Vector3(0, 0, .02f * rattle);
            }
            else
            {
                m_DairyDoor.Show(false);
                m_DairyFrame.Show(false);
                m_DairyHole.Show(true);
                float step = Ss(0, .85f, w), stride = step * 2.5f, notice = Ss(1.25f, 1.55f, w);
                float walking = w < .85f ? 2.1f : 0;
                m_Kevin.Size(2.1f).Walk(m_Street.At(at - .5f * step, .02f, Mix(.32f, 1.8f, step)), m_Street.Yaw(-4), Giant, t, stride, walking);
                m_Kevin.Look(Mix(-4, 24, notice), Mix(8, 0, notice) + 14 * notice * Mathf.Sin((w - 1.4f) * 3), 0).Face(notice > .5f ? .16f : 0, Mix(-.2f, 1, notice));
                var body = m_Kevin.Root;
                float sway = 2 * Mathf.Sin(t * 6) * (1 - .7f * step);
                Lay(m_DoorFrame, body.TransformPoint(0, .99f, .05f), body.rotation * Quaternion.Euler(3, 0, sway), 1);
                m_DoorFrame.localScale = new Vector3(1.12f, 1, 1);
                m_LooseDoor.Show(true);
                m_LooseDoor.Put(.88f, 0, .06f, 1, new(0, -32 - 14 * Mathf.Sin(t * 5) * Mathf.Exp(-w * .6f), -9 - 5 * Mathf.Sin(t * 5) * Mathf.Exp(-w * .6f)));
                foreach (int side in new[] { -1, 1 })
                    m_Kevin.Reach(side, m_DoorFrame.TransformPoint(side * .84f, -.12f - .05f * side, .15f), new Vector3(side, -.5f, -.4f));
                for (int i = 0; i < m_Chunks.Count; i++)
                {
                    float a = i * 2.4f, pace = 1.6f + 2.2f * Ease.Hash(i);
                    var fly = V(at + Mathf.Cos(a) * (1 + pace * w * .8f), 0, .3f + pace * w * (.6f + Ease.Hash(i + 9)));
                    float up = 1.4f + Mathf.Sin(a) * 1.1f + (1.2f + Mathf.Sin(a)) * w - 4.9f * w * w;
                    bool landed = up < .08f;
                    if (landed) // Stop where it touches the pavement.
                    {
                        float v = 1.2f + Mathf.Sin(a), h = 1.32f + Mathf.Sin(a) * 1.1f;
                        float fall = (v + Mathf.Sqrt(v * v + 19.6f * h)) / 9.8f;
                        fly = V(at + Mathf.Cos(a) * (1 + pace * fall * .8f), 0, .3f + pace * fall * (.6f + Ease.Hash(i + 9)));
                        Lay(m_Chunks[i], m_Street.At(fly.x, .08f, fly.z), Quaternion.Euler(0, i * 50, 0));
                    }
                    else Lay(m_Chunks[i], m_Street.At(fly.x, up, fly.z), Quaternion.Euler(w * 400, i * 50, w * 300));
                }
                for (int i = 0; i < m_Puffs.Count; i++)
                {
                    float k = Mathf.Clamp01(w * 1.15f - i * .03f);
                    if (k >= 1) continue;
                    float side = i / (float)(m_Puffs.Count - 1) * 2 - 1;
                    Lay(m_Puffs[i], m_Street.At(at + side * (1.1f + 1.3f * k), .25f + .7f * Ease.Hash(i + 3) * (.6f + k) , .5f + .9f * k), Quaternion.Euler(0, 0, i * 40 + 60 * k), .6f * Mathf.Sin(Mathf.Pow(k, .45f) * Mathf.PI));
                }
                var oops = m_Oops;
                float pop = Ease.Pop(1.25f, w, .3f);
                oops.Show(pop > .01f);
                oops.Put(at - .5f, 2.95f, 1.9f, Mathf.Max(.01f, pop), new(0, 0, 4));
            }
            float pull = Ss(0, 1.1f, w);
            Aim(m_Street, V(at - 1.6f + shake, 1.6f, Mix(5.6f, 7, pull)), V(at - .4f + shake, Mix(1.45f, 1.72f, pull), 0), 38);
        }

        // ================================================================ 6. A year of the Ministry

        static float YearAt(float t, Line[] lines)
        {
            // The voice sets the pace: each loss lands on its line.
            var keys = new[] { V(0, 0, 0), V(lines[0].s - .1f, .05f, 0), V(lines[0].e + .2f, .125f, 0), V(lines[1].s, .24f, 0), V(lines[1].e + .2f, .3f, 0),
                V(lines[2].s - .5f, .38f, 0), V(lines[2].e + .6f, .6f, 0), V(lines[3].s - 1.2f, .86f, 0), V(lines[3].s, .95f, 0), V(lines[3].e, 1, 0), V(99, 1, 0) };
            for (int i = 1; i < keys.Length; i++)
                if (t < keys[i].x) return Mix(keys[i - 1].y, keys[i].y, Mathf.InverseLerp(keys[i - 1].x, keys[i].x, t));
            return 1;
        }

        void Takeover(float t, Line[] lines)
        {
            float year = YearAt(t, lines), calm = lines[3].e - .2f;
            float hour = 12.2f + 2.6f * Mathf.Sin(t * 1.9f) * (1 - Ss(calm - 2.5f, calm - .8f, t));
            Street(year, t, 0, hour);
            Grade(Mix(8, -42, Ss(.05f, .95f, year)), Mix(0, .4f, year), 6);
            Lifters(t, year);
            // Everybody out for a year's worth of walks.
            float pace = 2.9f, distance = pace * Mathf.Min(t, calm) + .7f * Mathf.Max(0, t - calm);
            for (int i = 0; i < 7; i++)
            {
                if (i >= Mix(7.5f, 4, year)) continue;
                int way = i % 2 == 0 ? 1 : -1;
                float speed = t < calm ? pace : .7f, own = distance * (1 + .07f * (i % 3));
                float x = Mathf.Repeat(i * 5.3f + way * own + 18, 36) - 18;
                float size = Mix(2.1f, -.5f, Mathf.Clamp01(year * 1.05f + (i % 3 - 1) * .06f));
                m_Folk[4 + i].Size(size).Walk(m_Street.At(x, .02f, new[] { 3.6f, 2.6f, 5.4f, 6.4f, 4.6f, 7.2f, 3 }[i]), m_Street.Yaw(way * 90), Mix(Giant, .72f, year), t, own, speed)
                    .Face(0, year * .9f);
            }
            // The Ministry's volunteers multiply.
            float[] spots = { -6.9f, 6.6f, -9.4f, 9.4f, 5.7f, -1.9f };
            for (int i = 0; i < 6; i++)
            {
                float pop = Ease.Pop(.3f + i * .09f, year, .03f);
                if (pop <= .01f) continue;
                var who = m_Vegans[i];
                int inward = spots[i] < 0 ? 1 : -1;
                who.Size(0).Stand(m_Street.At(spots[i], .02f, i < 4 ? 4.4f + .5f * (i % 2) : 2.6f), m_Street.Yaw(inward * 38), 1.12f * pop, t);
                Film(who, i, t, inward);
            }
            // Kevin stands in the middle of it all and gets less.
            float fall = lines[3].e + .75f, gust = Ss(lines[3].e + .35f, lines[3].e + .8f, t);
            m_Kevin.Size(Mix(2.35f, -.65f, Ss(0, 1, year))).Stand(m_Street.At(.35f * gust, .02f, 14), m_Street.Yaw(0), Mix(1.45f, .74f, year), t);
            if (year < .09f) m_Kevin.Flex(Ss(0, .5f, t) * (1 - Ss(.06f, .09f, year)));
            float look = t < calm ? 1 : 0;
            m_Kevin.Look(8 * year, look * 30 * Mathf.Sin(t * 2)).Face(0, Mix(-.2f, 1, Ss(.15f, .6f, year)));
            if (gust > 0 && t < fall) m_Kevin.Bend(-9 * gust, 0, 0).Raise(1, 22 * gust, 14).Raise(-1, 18 * gust, 14);
            m_Kevin.Fall(m_Street.Way(.75f, 0, -.65f), (t - fall) * .8f);
            for (int i = 0; i < m_Streaks.Count; i++)
            {
                float k = Mathf.InverseLerp(0, .8f, t - lines[3].e - .25f - i * .07f);
                if (k <= 0 || k >= 1) continue;
                Lay(m_Streaks[i], m_Street.At(Mix(-2.6f, 2.6f, k), .6f + i * .24f, 14.4f + .1f * i), m_Street.Facing(0), .9f);
                m_Streaks[i].localScale = new Vector3(.9f, .4f, .4f);
                Lay(m_Leaves[i], m_Street.At(Mix(-2.3f, 3, k), .7f + i * .22f + .12f * Mathf.Sin(k * 9 + i), 14.5f), Quaternion.Euler(k * 500, k * 300 + i * 50, 0), .8f);
            }
            float close = Ss(lines[3].s - .5f, lines[3].s + .6f, t);
            Aim(m_Street, V(0, Mix(1.6f, 1.15f, close), Mix(21, 18, close)), V(.15f * close, Mix(2.85f, .74f, close), Mix(0, 14, close)), Mix(44, 31, close));
            if (year > .004f)
            {
                m_DayPane.Show(true);
                m_Day.text = "DAY " + Mathf.Max(1, Mathf.RoundToInt(year * 365));
            }
            Fade(.9f * (1 - t / .25f), Color.white);
        }

        /// <summary>A phone held up towards whatever is going on.</summary>
        void Film(Person who, int i, float t, int inward)
        {
            int side = inward;
            var target = who.Root.TransformPoint(side * .16f, 1.46f + .02f * Mathf.Sin(t * 3 + i), .4f);
            who.Reach(side, target, new Vector3(side * .7f, -1, 0), .7f);
            Lay(m_Phones[i], who.Grip(side) + Vector3.up * .1f * who.Root.localScale.y, who.Root.rotation, 1.25f * who.Root.localScale.y);
            who.Look(4, side * 10).Face(0, -.7f);
            // Click.
            float flash = Mathf.Repeat(t * 1.3f + i * .37f, 2.2f);
            if (flash > .09f || i > 3) return;
            Lay(m_Stars[i], m_Phones[i].position + m_Phones[i].forward * .05f, m_Street.Facing(0), 2.6f);
        }

        // ================================================================ 7. A door, a shutter and an egg

        void Job(float t, Line[] lines)
        {
            const float change = 4;
            float title = lines[1].e + 1.15f;
            if (t < change)
            {
                Street(1, t, 0, 19.75f, true);
                Grade(-14, .25f, 8);
                float at = Dairy + 1.9f;
                bool pulling = t < 2.9f;
                float heave = pulling ? Mathf.Max(0, Mathf.Sin(t * 3.1f + .4f)) : 0, tremble = heave * Mathf.Sin(t * 42);
                float drop = Mathf.Max(0, t - 2.9f);
                m_NewDairyDoor.localPosition += new Vector3(0, 0, .012f * heave * (1 + tremble));
                float slide = Ss(0, .35f, drop);
                m_Kevin.Size(-.65f).Stand(m_Street.At(at + .3f, .04f, Mix(.72f, .95f, slide)), m_Street.Yaw(pulling ? 180 : 180), .76f, t);
                if (pulling)
                {
                    // Everything he has. It isn't much.
                    var knob = m_Street.At(at + .46f, 1.12f, .14f);
                    m_Kevin.Root.rotation = m_Kevin.Root.rotation * Quaternion.Euler(-17 * heave, 0, 0);
                    foreach (int side in new[] { -1, 1 }) m_Kevin.Reach(side, knob + m_Street.Way(-side * .035f, 0, 0), new Vector3(side, -.7f, 0));
                    m_Kevin.Look(-10 + 18 * heave, 34 * Mathf.Sin(t * 1.3f), 4 * tremble).Face(.3f * heave, 1);
                }
                m_Kevin.Fall(m_Street.Way(-.35f, 0, 1), drop);
                if (drop > .5f)
                {
                    m_Kevin.Face(0, 1).Eyes(.09f);
                    for (int i = 0; i < 3; i++)
                    {
                        float a = t * 5 + i * 2.1f;
                        Lay(m_Stars[i], m_Kevin.Head.position + new Vector3(Mathf.Cos(a) * .3f, .32f + .03f * Mathf.Sin(a * 2), Mathf.Sin(a) * .3f), m_Street.Facing(0) * Quaternion.Euler(0, 0, a * 40), .85f);
                    }
                }
                Aim(m_Street, V(at - 2.2f + .12f * t, 1.35f, 5.4f - .12f * t), V(at - .35f, Mix(1.12f, .82f, Ss(2.9f, 3.5f, t)), .3f), 36);
                Fade(1 - t / .35f, Color.black);
                return;
            }
            if (t < title)
            {
                Places(m_Lockup);
                m_Stage.Sky(20.6f, 0);
                Grade(4, .15f, 8);
                float u = t - change, open = Ss(.35f, 1.5f, u) * 2.5f;
                for (int i = 0; i < m_Slats.Count; i++)
                {
                    float y = .11f + i * .2f + open;
                    m_Slats[i].Show(y < 2.42f);
                    m_Slats[i].Put(0, y + .02f, .1f);
                }
                m_Warm.intensity = 12 + 22 * Ss(.35f, 1.4f, u);
                float offer = Ss(lines[0].s - change - .6f, lines[0].s - change - .05f, u), closer = Ss(1.5f, title - change - .3f, u);
                m_Ron.Stand(m_Lockup.At(0, .08f, Mix(-1, -.62f, offer)), m_Lockup.Yaw(0), 1.04f, t, Talk("ron", t), 7 * offer);
                m_Ron.Look(4 + 5 * Talk("ron", t), -4 * offer, -4 + 2 * Mathf.Sin(t * 1.4f));
                m_Ron.Reach(-1, m_Ron.Root.TransformPoint(-.62f, .98f, .12f), new Vector3(-1, .1f, -.4f));
                // His right hand, on the left of the picture, comes out with the egg.
                var rest = m_Ron.Root.TransformPoint(.56f, .92f, .1f);
                var give = m_Lockup.At(-.2f, 1.42f + .012f * Mathf.Sin(t * 2.2f), .7f);
                m_Ron.Reach(1, Vector3.Lerp(rest, give, offer), new Vector3(.8f, -1, 0));
                bool cracked = t > title - .28f;
                float size = 1.45f + (cracked ? .06f : 0);
                Lay(m_Egg, m_Ron.Fist(1) + m_Lockup.Way(0, .145f, .05f), m_Lockup.Facing(0) * Quaternion.Euler(0, 0, cracked ? 6 * Mathf.Sin(t * 60) : 3 * Mathf.Sin(t * 2)), size);
                m_Egg.Show(offer > .02f || open > 1.2f);
                m_Crack.Show(cracked);
                Aim(m_Lockup, V(Mix(.5f, -.12f, closer), Mix(1.35f, 1.64f, closer), Mix(5.2f, 1.34f, closer)), V(Mix(0, -.1f, closer), Mix(1.5f, 1.68f, closer), -1), Mix(38, 40, closer));
                Fade(1 - u / .35f, Color.black);
                return;
            }
            Title(t - title, t - (lines[1].e + 5.4f - .7f));
        }

        void Title(float u, float end)
        {
            Places(m_Title);
            m_Stage.Sky(11, 0);
            Key(m_Title.Way(.35f, -.6f, -1), 1.1f, Color.white);
            m_Rays.Put(0, .3f, -.9f, 1, new(0, 0, u * 14));
            void Word(Transform word, float start, float y, float roll)
            {
                float k = Ease.Pop(start, u, .45f);
                word.Show(k > .01f);
                word.Put(0, y, 0, Mathf.Max(.01f, k), new(0, 0, roll));
            }
            Word(m_Protein, 0, .95f, 1.5f);
            Word(m_Underground, .4f, -.42f, 1.5f);
            Word(m_Gains, .95f, -1.42f, 0);
            float slide = Ss(.3f, .7f, u);
            for (int i = 0; i < 2; i++)
            {
                int s = i * 2 - 1;
                m_TitleBells[i].Show(true);
                m_TitleBells[i].Put(s * Mix(8, 3.86f, slide), .98f, .1f, .68f, new(0, 25 * s + 20 * Mathf.Sin(u * 1.6f), s * (58 + 6 * Mathf.Sin(u * 3))));
            }
            Aim(m_Title, V(0, 0, 7.2f - .1f * u), V(0, 0, 0), 38);
            if (u < .3f) Fade(Mathf.Pow(1 - u / .3f, 3), Color.white);
            else Fade(end / .6f, Color.black);
        }
    }
}
