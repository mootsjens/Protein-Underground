using System;
using System.Collections.Generic;
using System.Reflection;
using ProteinUnderground.Player;
using ProteinUnderground.World;
using Unity.Collections;
using UnityEngine;

namespace ProteinUnderground.Editor.Intro
{
    /// <summary>One of the game's people, posed by the film instead of by the clock.</summary>
    abstract class Figure
    {
        protected const BindingFlags Any = IntroStage.Any;
        public Transform Root { get; protected set; }
        public Transform Head { get; protected set; }
        protected Transform Mouth;

        public virtual void Hide() => Root.Show(false);

        protected void Place(Vector3 at, float yaw, float scale)
        {
            Root.Show(true);
            Root.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            Root.localScale = Vector3.one * scale;
        }

        /// <summary>
        /// Solve a two-bone arm for a point in the world. <paramref name="pole"/> is the way the elbow points.
        /// Bones run from the shoulder to <paramref name="elbowAt"/> and from the elbow to <paramref name="wristAt"/>.
        /// </summary>
        protected static void Solve(Transform shoulder, Transform elbow, Vector3 elbowAt, Vector3 wristAt, Vector3 target, Vector3 pole)
        {
            float scale = shoulder.lossyScale.y;
            float a = elbowAt.magnitude * scale, b = wristAt.magnitude * scale;
            var offset = target - shoulder.position;
            float length = Mathf.Clamp(offset.magnitude, Mathf.Abs(a - b) + .002f * scale, (a + b) * .9985f);
            var way = offset.normalized;
            float along = (a * a - b * b + length * length) / (2 * length);
            var side = Vector3.ProjectOnPlane(pole, way).normalized;
            var upper = way * along + side * Mathf.Sqrt(Mathf.Max(0, a * a - along * along));
            var lower = way * length - upper;
            shoulder.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(lower, upper), -upper) * Quaternion.FromToRotation(elbowAt, Vector3.down);
            elbow.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(-upper, lower), -lower) * Quaternion.FromToRotation(wristAt, Vector3.down);
        }

        protected static T Field<T>(object owner, string name) => (T)owner.GetType().GetField(name, Any).GetValue(owner);
    }

    /// <summary>A customer, citizen or vegan: the shared <see cref="CharacterModel"/>, with its own walk, flex, wave, seat and fall.</summary>
    sealed class Person : Figure
    {
        const float Segment = .38f;
        static readonly Type T = typeof(CharacterModel);
        static FieldInfo F(string name) => T.GetField(name, Any);
        static MethodInfo M(string name) => T.GetMethod(name, Any);
        static readonly FieldInfo s_Physique = F("m_Physique"), s_Over = F("m_Overgrowth"), s_Thin = F("m_Thinness"), s_Stride = F("m_Stride"),
            s_Swing = F("m_Swing"), s_Speed = F("m_Speed"), s_Weights = F("m_PoseWeights"), s_GestureTime = F("gestureTime"),
            s_GestureWeight = F("gestureWeight"), s_Gesture = F("gesture"), s_Down = F("m_OfficerDown");
        static readonly MethodInfo s_Grow = M("ApplyGrowth"), s_SwingArm = M("SwingArm"), s_PoseArm = M("PoseArm"), s_SeatPose = M("SeatPose"),
            s_GestureArm = M("GestureArm"), s_Fall = M("OfficerFall"), s_PoseDown = M("PoseDownedOfficer");

        readonly CharacterModel m_Model;
        public readonly float Height;
        readonly float m_StepReach, m_Scrawny;
        public readonly Transform Rig, Body;
        readonly Transform m_Smile;
        readonly Transform[] m_Arms, m_Elbows, m_Hands, m_Legs, m_Knees, m_Ankles, m_Eyes, m_Brows;
        readonly Transform[,] m_Fingers;
        readonly Quaternion[] m_RestHands, m_BrowTurns;
        readonly Vector3[] m_BrowSpots;
        readonly Vector3 m_SmileSpot;
        readonly float m_Offset;
        float m_Size = float.NaN, m_Extra;
        float m_Lean, m_Now;

        /// <param name="like">A name from the game's roster (see <see cref="NpcRosterBuilder"/>).</param>
        public Person(Transform parent, IntroPaint paint, string like, Func<NpcAppearance, NpcAppearance> restyle = null)
        {
            // The roster dresses a component by its name. Borrow one for the clothes only.
            var hanger = new GameObject(like) { hideFlags = HideFlags.DontSave };
            hanger.SetActive(false);
            var npc = hanger.AddComponent<ModularNpc>();
            NpcRosterBuilder.ApplyDefault(npc);
            var look = npc.appearance;
            Height = npc.height;
            UnityEngine.Object.DestroyImmediate(hanger);
            if (restyle != null) look = restyle(look);
            Root = new GameObject("Cast " + like) { hideFlags = HideFlags.DontSave }.transform;
            Root.SetParent(parent, false);
            m_Model = CharacterModel.Create(Root, NpcRosterBuilder.Material, look.Look, npc: look);
            foreach (var part in m_Model.GetComponentsInChildren<Transform>(true)) part.gameObject.hideFlags = HideFlags.DontSave;
            foreach (var skin in m_Model.GetComponentsInChildren<SkinnedMeshRenderer>(true)) Prepare(skin);
            m_Offset = Mathf.Repeat(look.Look.Code * .13f + like.Length * 1.37f, 13);
            m_Scrawny = Field<float>(m_Model, "m_Thinness");
            m_StepReach = Field<float>(m_Model, "m_StepReach");
            Rig = Field<Transform>(m_Model, "m_Rig");
            Body = Field<Transform>(m_Model, "m_UpperBody");
            Head = Field<Transform>(m_Model, "m_Head");
            m_Arms = Field<Transform[]>(m_Model, "m_Arms");
            m_Elbows = Field<Transform[]>(m_Model, "m_Elbows");
            m_Hands = Field<Transform[]>(m_Model, "m_Hands");
            m_Legs = Field<Transform[]>(m_Model, "m_Legs");
            m_Knees = Field<Transform[]>(m_Model, "m_Knees");
            m_Ankles = Field<Transform[]>(m_Model, "m_Ankles");
            m_Eyes = Field<Transform[]>(m_Model, "m_Eyes");
            m_Fingers = Field<Transform[,]>(m_Model, "m_Fingers");
            m_RestHands = Field<Quaternion[]>(m_Model, "m_RestHands");
            m_Smile = Field<Transform>(m_Model, "m_Smile");
            m_SmileSpot = m_Smile.localPosition;
            m_Brows = Field<Transform[]>(m_Model, "m_Brows");
            m_BrowTurns = Field<Quaternion[]>(m_Model, "m_BrowRotations");
            m_BrowSpots = Field<Vector3[]>(m_Model, "m_BrowPositions");
            Mouth = new Sculptor(paint).Oval(Vector3.zero, new(.03f, .02f, .012f), 0x4A141C, 20)
                .Oval(new(0, .011f, .004f), new(.021f, .006f, .009f), 0xFFF4DF, 12).Batch("Open mouth", Head);
            Hide();
        }

        static void Prepare(SkinnedMeshRenderer skin)
        {
            // Many frames are drawn inside one editor tick, so skin again for every one of them.
            skin.forceMatrixRecalculationPerRender = true;
            skin.updateWhenOffscreen = true;
        }

        /// <summary>
        /// The game's muscle, 0 to 1, then steroids beyond that. Below nothing the body gets as thin as the vegans.
        /// </summary>
        public Person Size(float size)
        {
            if (Mathf.Approximately(size, m_Size)) return this;
            bool sculpted = m_Size > 1;
            m_Size = size;
            s_Physique.SetValue(m_Model, Mathf.Clamp01(size));
            s_Over.SetValue(m_Model, Mathf.Max(0, size - 1));
            s_Thin.SetValue(m_Model, Mathf.Max(m_Scrawny, Mathf.Max(0, -size)));
            s_Grow.Invoke(m_Model, null);
            if (size > 1 && !sculpted)
                foreach (var skin in m_Model.GetComponentsInChildren<SkinnedMeshRenderer>(true)) Prepare(skin);
            return this;
        }

        public float Bulk => Mathf.Clamp01(m_Size);

        /// <summary>Standing at ease, breathing and blinking.</summary>
        public Person Stand(Vector3 at, float yaw, float scale, float t) => Walk(at, yaw, scale, t, 0, 0);

        /// <summary>Walking with the game's own gait. <paramref name="gone"/> is the distance covered so far.</summary>
        public Person Walk(Vector3 at, float yaw, float scale, float t, float gone, float speed)
        {
            Place(at, yaw, scale * Height);
            m_Now = t;
            float unit = scale * Height;
            var gait = new Gait(speed / unit, m_StepReach);
            float swing = Mathf.InverseLerp(.04f, .8f, speed / unit);
            float stride = swing == 0 ? 0 : gait.Advance(m_Offset, gone / unit);
            s_Stride.SetValue(m_Model, stride);
            s_Swing.SetValue(m_Model, swing);
            s_Speed.SetValue(m_Model, speed);
            s_Weights.SetValue(m_Model, Vector3.zero);
            s_Down.SetValue(m_Model, false);
            float breath = Mathf.Sin((t + m_Offset) * 1.9f) * (1 - swing);
            float drop = swing * gait.HipDrop(stride);
            float sway = swing * Mathf.Lerp(.018f, .009f, gait.Run) * Mathf.Cos(stride);
            Rig.localRotation = Quaternion.identity;
            Rig.localPosition = new Vector3(sway, -drop, 0);
            float twist = -Mathf.Sin(stride) * swing * 5, roll = -Mathf.Cos(stride) * swing * 1.5f;
            m_Lean = 2 * swing;
            Bend(0, twist, roll, .0035f * breath);
            Head.localRotation = Quaternion.Euler(-.55f * breath - m_Lean * .75f, Mathf.Sin((t + m_Offset) * .72f) * 1.2f - twist * .9f, -.5f - roll * .8f);
            for (int i = 0; i < 2; i++)
            {
                int side = i * 2 - 1;
                Arms(i, Vector3.zero, breath);
                m_Hands[i].localRotation = m_RestHands[i];
                var foot = gait.Step(stride, side);
                // Big legs need a wider stance.
                float wide = .053f + .05f * Mathf.Max(0, m_Size) + .02f * Mathf.Max(0, m_Size - 1);
                Leg(i, foot.Back * swing, foot.Lift * swing, foot.Pitch * swing, Mathf.Lerp(wide, -.012f + .7f * (wide - .053f), swing) - side * sway, drop, swing);
            }
            Face(0);
            return this;
        }

        void Leg(int i, float back, float lift, float pitch, float outward, float drop, float swing)
        {
            int side = i * 2 - 1;
            float down = 2 * Segment - drop - lift;
            var spread = Quaternion.AngleAxis(side * Mathf.Atan2(outward, down) * Mathf.Rad2Deg, Vector3.forward);
            down = Mathf.Sqrt(down * down + outward * outward);
            float length = Mathf.Sqrt(down * down + back * back);
            length = Mathf.Lerp(length, Gait.SoftLength(length, 2 * Segment), swing);
            float half = Mathf.Acos(Mathf.Clamp01(length / (2 * Segment))) * Mathf.Rad2Deg;
            float thigh = Mathf.Atan2(back, down) * Mathf.Rad2Deg - half;
            m_Legs[i].localRotation = spread * Quaternion.Euler(thigh, 0, 0);
            m_Knees[i].localRotation = Quaternion.Euler(2 * half, 0, 0);
            m_Ankles[i].localRotation = Quaternion.Euler(-thigh - 2 * half, 0, 0) * Quaternion.Inverse(spread) * Quaternion.Euler(pitch, 0, 0);
        }

        void Arms(int i, Vector3 flex, float breath)
        {
            int side = i * 2 - 1;
            var gait = new Gait((float)s_Speed.GetValue(m_Model) / Mathf.Max(.01f, Root.localScale.x), m_StepReach);
            var args = new object[] { side, gait, breath, 0f };
            var swing = (Quaternion)s_SwingArm.Invoke(m_Model, args);
            // Lats like these keep the arms away from the body.
            swing = Quaternion.AngleAxis(side * (13 * Mathf.Clamp01(m_Size) + 9 * Mathf.Max(0, m_Size - 1)), Vector3.forward) * swing;
            s_Weights.SetValue(m_Model, flex);
            s_PoseArm.Invoke(m_Model, new object[] { i, side, flex.x + flex.y + flex.z, swing, args[3], .14f });
        }

        /// <summary>The game's flexes: double biceps, lat spread and archer, each 0 to 1.</summary>
        public Person Flex(float biceps, float lats = 0, float archer = 0)
        {
            for (int i = 0; i < 2; i++) Arms(i, new Vector3(biceps, lats, archer), 0);
            return this;
        }

        /// <summary>Bend at the waist.</summary>
        public Person Bend(float lean, float twist = 0, float roll = 0, float rise = 0)
        {
            var waist = Vector3.up * .89f;
            var q = Quaternion.Euler(lean + m_Lean, twist, roll);
            Body.localRotation = q;
            Body.localPosition = waist - q * waist + Vector3.up * rise;
            return this;
        }

        public Person Look(float pitch, float yaw, float roll = 0)
        {
            Head.localRotation = Quaternion.Euler(pitch, yaw, roll);
            return this;
        }

        public Person LookAt(Vector3 point, float most = 65)
        {
            var way = Body.InverseTransformPoint(point) - Head.localPosition;
            Head.localRotation = Quaternion.Euler(Mathf.Clamp(-Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg, -40, 45),
                Mathf.Clamp(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, -most, most), 0);
            return this;
        }

        /// <summary>Mouth 0 to 1, worry -1 (furious) to 1 (heartbroken).</summary>
        public Person Face(float mouth, float worry = 0)
        {
            float blink = Mathf.Clamp01(Mathf.Abs(Mathf.Repeat(m_Now + m_Offset, 3.6f) - 1.8f) * 14);
            for (int i = 0; i < 2; i++)
            {
                m_Eyes[i].localScale = new(1, Mathf.Max(.07f, blink), 1);
                int side = i * 2 - 1;
                m_Brows[i].localRotation = m_BrowTurns[i] * Quaternion.Euler(0, 0, -side * 24 * worry);
                m_Brows[i].localPosition = m_BrowSpots[i] + Vector3.up * (.012f * Mathf.Max(0, worry));
            }
            bool open = mouth > .06f;
            Mouth.Show(open);
            Mouth.localPosition = new Vector3(0, -.08f - .008f * mouth, .107f);
            Mouth.localScale = new Vector3(1.05f - .2f * mouth, .3f + 1.25f * mouth, 1);
            m_Smile.localPosition = m_SmileSpot;
            m_Smile.localScale = open ? Vector3.zero : new Vector3(worry > .3f ? -1 : 1, 1, 1);
            return this;
        }

        public Person Eyes(float open)
        {
            foreach (var eye in m_Eyes) eye.localScale = new(1, open, 1);
            return this;
        }

        public Vector3 Shoulder(int side) => m_Arms[side > 0 ? 1 : 0].position;
        public Transform Hand(int side) => m_Hands[side > 0 ? 1 : 0];
        /// <summary>The middle of the fist.</summary>
        public Vector3 Grip(int side) => Hand(side).TransformPoint(0, -.062f, .024f);

        /// <summary>Put a fist (side 1 is their right) at a point in the world. The pole is in their own directions.</summary>
        public Person Reach(int side, Vector3 target, Vector3 pole, float curl = 1)
        {
            int i = side > 0 ? 1 : 0;
            var wrist = m_Hands[i].localPosition;
            // Aim the grip, not the wrist, by stretching the forearm to the fist.
            Solve(m_Arms[i], m_Elbows[i], m_Elbows[i].localPosition, wrist * (1 + .06f / wrist.magnitude), target, Rig.rotation * pole);
            Fist(side, curl);
            return this;
        }

        public Person Fist(int side, float curl)
        {
            for (int j = 0; j < 4; j++)
            {
                var digit = m_Fingers[side > 0 ? 1 : 0, j];
                digit.localRotation = Quaternion.Euler(-92 * curl, 0, 0);
                digit.localScale = new(1, 1 - .42f * curl, 1);
            }
            return this;
        }

        /// <summary>Both arms up: 90 is straight out, 180 straight up.</summary>
        public Person Raise(int side, float angle, float bend = 15, float curl = .2f)
        {
            int i = side > 0 ? 1 : 0;
            m_Arms[i].localRotation = Quaternion.AngleAxis(side * angle, Vector3.forward) * Quaternion.AngleAxis(side * 80, Vector3.up);
            m_Elbows[i].localRotation = Quaternion.Euler(-bend, 0, 0);
            return Fist(side, curl);
        }

        /// <summary>The game's wave, with the right hand.</summary>
        public Person Wave(float time)
        {
            s_Gesture.SetValue(m_Model, Enum.ToObject(s_Gesture.FieldType, 4));
            s_GestureTime.SetValue(m_Model, time);
            s_GestureWeight.SetValue(m_Model, 1f);
            s_GestureArm.Invoke(m_Model, new object[] { 1 });
            return this;
        }

        /// <summary>On a seat .5 above their feet.</summary>
        public Person Sit()
        {
            s_SeatPose.Invoke(m_Model, null);
            return this;
        }

        /// <summary>The game's fall onto the back. They stay down.</summary>
        public Person Fall(Vector3 away, float elapsed)
        {
            if (elapsed <= 0) return this;
            s_Fall.Invoke(m_Model, new object[] { away, elapsed, 60f });
            T.GetField("m_RoadOffset", Any).SetValue(m_Model, 0f);
            s_PoseDown.Invoke(m_Model, null);
            return this;
        }

        public void Release() => typeof(CharacterModel).GetMethod("ReleaseMeshes", Any).Invoke(m_Model, null);
    }

    /// <summary>Big Ron. His model has a fixed stance, so he acts with his chest, head and arms.</summary>
    sealed class Ron : Figure
    {
        readonly Transform m_Chest;
        readonly Transform[] m_Shoulders, m_Elbows;
        static readonly Vector3 k_Elbow = new(0, -34, 0), k_Fist = new(0, -39, 0), k_Wrist = new(0, -32, 0);
        readonly MeshFilter m_Forearm;
        readonly Mesh m_WithFist, m_WithoutFist;
        readonly Transform m_OpenHand, m_Stump;
        /// <summary>The egg the open hand is made for, in Ron's centimetres: half its width and half its height.</summary>
        public const float EggWide = 6.4f, EggTall = 8.46f;
        /// <summary>From the middle of that egg to the wrist, as the viewer sees it: right, up, front.</summary>
        static readonly Vector3 k_Heel = new(-9.2f, -10.6f, -8.4f);

        public Ron(Transform parent, IntroPaint paint)
        {
            Root = new GameObject("Cast Big Ron") { hideFlags = HideFlags.DontSave }.transform;
            Root.SetParent(parent, false);
            var model = Root.gameObject.AddComponent<BigRonModel>();
            IntroStage.Build(model);
            m_Chest = Field<Transform>(model, "chest");
            Head = Field<Transform>(model, "head");
            m_Shoulders = Field<Transform[]>(model, "shoulders");
            m_Elbows = Field<Transform[]>(model, "elbows");
            Mouth = new Sculptor(paint).Oval(Vector3.zero, new(5.6f, 3.1f, 1.2f), 0x4A141C, 24)
                .Box(new(0, 1.75f, .7f), new(7.4f, 1.5f, 1), 0xFFF4DF, .4f).Box(new(-2.2f, 1.75f, .95f), new(1.4f, 1.5f, .8f), 0xFFBF36, .2f)
                .Oval(new(0, -2, .5f), new(3, 1.1f, .8f), 0xB8504A, 14).Batch("Open mouth", Head);
            m_Forearm = m_Elbows[1].GetComponent<MeshFilter>();
            m_WithFist = m_Forearm.sharedMesh;
            m_WithoutFist = paint.Keep(WithoutFist(m_WithFist));
            m_OpenHand = OpenHand(new Sculptor(paint));
            // Closes the wristband where the fist was.
            m_Stump = new Sculptor(paint).Oval(new(0, -30.5f, 0), new(6.5f, 4.2f, 6.9f), 0xCC8156, 28).Batch("Wrist", m_Elbows[1]).Show(false);
        }

        /// <summary>The forearm up to the wrist. The model itself stays as it is in the game.</summary>
        static Mesh WithoutFist(Mesh whole)
        {
            // The game's mesh can only be read through the editor.
            using var read = UnityEditor.MeshUtility.AcquireReadOnlyMeshData(whole);
            var data = read[0];
            using var points = new NativeArray<Vector3>(data.vertexCount, Allocator.Temp);
            using var normals = new NativeArray<Vector3>(data.vertexCount, Allocator.Temp);
            using var uv = new NativeArray<Vector2>(data.vertexCount, Allocator.Temp);
            using var corners = new NativeArray<int>(data.GetSubMesh(0).indexCount, Allocator.Temp);
            data.GetVertices(points);
            data.GetNormals(normals);
            data.GetUVs(0, uv);
            data.GetIndices(corners, 0);
            // Each oval and sleeve is a loose part. The parts of the fist all have their middle below the wrist.
            var part = new int[points.Length];
            for (int i = 0; i < part.Length; i++) part[i] = i;
            int Part(int i)
            {
                while (part[i] != i) i = part[i] = part[part[i]];
                return i;
            }
            for (int i = 0; i < corners.Length; i += 3)
            {
                part[Part(corners[i + 1])] = Part(corners[i]);
                part[Part(corners[i + 2])] = Part(corners[i]);
            }
            var low = new float[points.Length];
            var high = new float[points.Length];
            Array.Fill(low, float.MaxValue);
            Array.Fill(high, float.MinValue);
            for (int i = 0; i < points.Length; i++)
            {
                int k = Part(i);
                low[k] = Mathf.Min(low[k], points[i].y);
                high[k] = Mathf.Max(high[k], points[i].y);
            }
            var kept = new List<int>();
            for (int i = 0; i < corners.Length; i++)
            {
                int k = Part(corners[i]);
                if (low[k] + high[k] > -66) kept.Add(corners[i]);
            }
            var mesh = new Mesh { name = "Forearm" };
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(kept, 0);
            return mesh;
        }

        /// <summary>
        /// A right hand, palm up, round an egg whose middle is the origin. As the viewer sees it, the fingers come up on the right
        /// and in front, and the thumb on the left.
        /// </summary>
        Transform OpenHand(Sculptor m)
        {
            const int skin = 0xCC8156;
            // A point on the egg: round it (0 faces the viewer, 90 is right), and up from its lowest point (90 is the middle).
            Vector3 Skin(float round, float up, float thick)
            {
                float a = round * Mathf.Deg2Rad, b = up * Mathf.Deg2Rad;
                var way = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                var normal = (way * (Mathf.Sin(b) / EggWide) + Vector3.down * (Mathf.Cos(b) / EggTall)).normalized;
                return way * (EggWide * Mathf.Sin(b)) + Vector3.down * (EggTall * Mathf.Cos(b)) + normal * thick;
            }
            void Digit(float round, float from, float to, float thick, float turn = 0)
            {
                const int steps = 10;
                var path = new Vector3[steps + 1];
                for (int i = 0; i <= steps; i++)
                {
                    float k = i / (float)steps;
                    path[i] = Skin(round + turn * k, Mathf.Lerp(from, to, k), thick * .93f);
                }
                m.Tube(skin, thick, path);
            }
            // The palm, a little hollow, with the ball of the thumb and the heel.
            m.Oval(new(-.6f, -9.9f, -.6f), new(6.3f, 2.9f, 7), skin, 32, new(0, 45, 0));
            m.Oval(new(-5.2f, -8.9f, -.6f), new(3, 2.9f, 5.2f), skin, 24, new(0, 20, 24));
            m.Oval(new(-1.6f, -9.1f, -5.6f), new(3, 2.7f, 5), skin, 24, new(0, 65, 0));
            m.Tube(skin, 5, k_Heel + new Vector3(-1, -.4f, -1.1f), k_Heel, new(-6.2f, -10.6f, -5.6f), new(-3.4f, -10.3f, -3));
            float[] round = { 8, 33, 58, 82 }, reach = { 76, 82, 80, 72 }, thick = { 1.9f, 2, 1.9f, 1.65f };
            for (int i = 0; i < 4; i++) Digit(round[i], 24, reach[i], thick[i]);
            Digit(-82, 34, 84, 2.15f, 16);
            return m.Batch("Open hand", Root).Show(false);
        }

        /// <summary>His right hand holds an egg up in its palm. The middle of the egg is in the world; <paramref name="face"/> looks at the viewer.</summary>
        public Ron Hold(Vector3 egg, Quaternion face, Vector3 pole)
        {
            float cm = m_Elbows[1].lossyScale.y;
            m_Forearm.sharedMesh = m_WithoutFist;
            m_Stump.Show(true);
            m_OpenHand.Show(true).SetPositionAndRotation(egg, face);
            m_OpenHand.localScale = Vector3.one * (cm / Root.lossyScale.y);
            Solve(m_Shoulders[1], m_Elbows[1], k_Elbow, k_Wrist, egg + face * (Sculptor.Flip(k_Heel) * cm), Root.rotation * pole);
            return this;
        }

        // Switching the component off would throw the model away.
        public override void Hide() => Root.position = new Vector3(0, -500, 0);

        public Ron Stand(Vector3 at, float yaw, float scale, float t, float mouth = 0, float lean = 0, float roll = 0)
        {
            Place(at, yaw, scale);
            m_Forearm.sharedMesh = m_WithFist;
            m_OpenHand.Show(false);
            m_Stump.Show(false);
            float breath = Mathf.Sin(t * 1.84f);
            var waist = Vector3.up * 106;
            var q = Quaternion.Euler(lean, 0, roll);
            m_Chest.localRotation = q;
            m_Chest.localPosition = waist - q * waist;
            m_Chest.localScale = Vector3.one * (1 + .003f * breath);
            Look(3 + breath, 0, -3);
            for (int i = 0; i < 2; i++)
            {
                int s = i * 2 - 1;
                m_Shoulders[i].localRotation = Quaternion.Euler(0, 0, s * (21 + breath)) * Quaternion.Euler(6, 0, 0);
                m_Elbows[i].localRotation = Quaternion.Euler(0, 0, -s * 33) * Quaternion.Euler(-31, 0, 0);
            }
            Mouth.Show(mouth > .05f);
            Mouth.localPosition = new Vector3(0, -9.6f - 1.2f * mouth, 13.1f);
            Mouth.localScale = new Vector3(1.05f - .15f * mouth, .35f + .95f * mouth, 1);
            return this;
        }

        public Ron Look(float pitch, float yaw, float roll = 0)
        {
            Head.localRotation = Quaternion.Euler(pitch, yaw, roll);
            return this;
        }

        public Ron Reach(int side, Vector3 target, Vector3 pole)
        {
            int i = side > 0 ? 1 : 0;
            Solve(m_Shoulders[i], m_Elbows[i], k_Elbow, k_Fist, target, Root.rotation * pole);
            return this;
        }

        public Transform Forearm(int side) => m_Elbows[side > 0 ? 1 : 0];
        public Vector3 Fist(int side) => Forearm(side).TransformPoint(k_Fist);
    }

    /// <summary>Minister Basil Thyme, magnifying glass and all.</summary>
    sealed class Thyme : Figure
    {
        readonly Transform m_Model, m_Jacket, m_Eyes, m_Brow, m_GlassHand;
        readonly Transform[] m_Arms = new Transform[2], m_Elbows = new Transform[2], m_Hips, m_Knees, m_Feet;
        static readonly Vector3 k_Elbow = new(0, -32, 0), k_Hand = new(0, -35, 0);
        readonly Quaternion[] m_FootRest = new Quaternion[2];

        public Thyme(Transform parent, IntroPaint paint)
        {
            Root = new GameObject("Cast Minister Thyme") { hideFlags = HideFlags.DontSave }.transform;
            Root.SetParent(parent, false);
            var model = Root.gameObject.AddComponent<MinisterThymeModel>();
            IntroStage.Build(model);
            m_Model = (Transform)typeof(GeneratedModel).GetField("model", Any).GetValue(model);
            m_Jacket = Field<Transform>(model, "jacket");
            Head = Field<Transform>(model, "head");
            m_Eyes = Field<Transform>(model, "eyes");
            m_Brow = Field<Transform>(model, "brow");
            m_Arms[1] = Field<Transform>(model, "sleeve");
            m_Elbows[1] = Field<Transform>(model, "cuff");
            m_GlassHand = Field<Transform>(model, "hand");
            m_Arms[0] = Field<Transform>(model, "freeArm");
            m_Elbows[0] = Field<Transform>(model, "freeElbow");
            m_Hips = Field<Transform[]>(model, "hips");
            m_Knees = Field<Transform[]>(model, "knees");
            m_Feet = Field<Transform[]>(model, "feet");
            for (int i = 0; i < 2; i++) m_FootRest[i] = m_Feet[i].localRotation;
            Mouth = new Sculptor(paint).Oval(Vector3.zero, new(3.9f, 2.5f, 1.2f), 0x4A141C, 24)
                .Box(new(0, 1.35f, .6f), new(5, 1.1f, .9f), 0xFFFAE1, .35f).Batch("Open mouth", Head);
        }

        public override void Hide() => Root.position = new Vector3(0, -500, 20);

        public Thyme Stand(Vector3 at, float yaw, float scale, float t, float mouth = 0, float brow = 0, float lean = 0, float roll = 0)
        {
            Place(at, yaw, scale);
            float breath = Mathf.Sin(t * 2);
            m_Model.localPosition = Vector3.zero;
            for (int i = 0; i < 2; i++)
            {
                m_Hips[i].localRotation = m_Knees[i].localRotation = Quaternion.identity;
                m_Feet[i].localRotation = m_FootRest[i];
            }
            var waist = Vector3.up * 95;
            var q = Quaternion.Euler(lean, 0, roll);
            m_Jacket.localRotation = q;
            m_Jacket.localPosition = waist - q * waist;
            m_Jacket.localScale = Vector3.one;
            Look(-5 + breath, 0, 3);
            float blink = Mathf.Max(0, 1 - Mathf.Abs(Mathf.Repeat(t, 3.8f) - 1.6f) / .1f);
            m_Eyes.localScale = new(1, 1 - .94f * blink, 1);
            m_Brow.localPosition = Vector3.up * (1.7f * brow + .24f * breath);
            m_Arms[0].localRotation = Quaternion.Euler(4, 0, -6);
            m_Elbows[0].localRotation = Quaternion.Euler(-15, 0, 0);
            m_Arms[1].localRotation = Quaternion.Euler(-10, 0, 5);
            m_Elbows[1].localRotation = Quaternion.Euler(-103, 0, 0);
            m_GlassHand.rotation = Root.rotation * Quaternion.Euler(0, 0, 8);
            Mouth.Show(mouth > .05f);
            Mouth.localPosition = new Vector3(0, -11.9f - 1.3f * mouth, 12.2f);
            Mouth.localScale = new Vector3(1.05f - .2f * mouth, .3f + 1.05f * mouth, 1);
            return this;
        }

        public Thyme Look(float pitch, float yaw, float roll = 0)
        {
            Head.localRotation = Quaternion.Euler(pitch, yaw, roll);
            return this;
        }

        public Thyme Reach(int side, Vector3 target, Vector3 pole)
        {
            int i = side > 0 ? 1 : 0;
            Solve(m_Arms[i], m_Elbows[i], k_Elbow, k_Hand, target, Root.rotation * pole);
            if (side > 0) m_GlassHand.rotation = Root.rotation * Quaternion.Euler(0, 0, 8);
            return this;
        }

        public Vector3 Hand(int side) => m_Elbows[side > 0 ? 1 : 0].TransformPoint(k_Hand);

        /// <summary>Lower him onto a seat: 0 stands, 1 sits with his hips this far above his feet.</summary>
        public Thyme Sit(float down, float seat)
        {
            float drop = down * (95 - seat * 100);
            // Thighs forward, shins straight down.
            float thigh = Mathf.Acos(Mathf.Clamp((95 - drop - 54) / 41, -1, 1)) * Mathf.Rad2Deg;
            for (int i = 0; i < 2; i++)
            {
                m_Hips[i].localRotation = Quaternion.Euler(-thigh, (i * 2 - 1) * 7 * down, 0);
                m_Knees[i].localRotation = Quaternion.Euler(thigh, 0, 0);
            }
            m_Model.localPosition = Vector3.down * (drop * .01f);
            return this;
        }
    }
}
