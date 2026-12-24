using System.Collections.Generic;
using UnityEngine;

namespace ProteinUnderground.Player
{
    // The player's own fists, up close: one solid piece instead of a palm with loose fingers.
    // Built once for everybody. Fingers point down, the palm faces +Z and the thumb of the right hand is on +X.
    public sealed partial class CharacterModel
    {
        sealed class Knuckles
        {
            public Mesh Fist, Finger, Nail;
        }

        static readonly Knuckles[] s_Knuckles = new Knuckles[2];
        // Where the middle finger bends: knuckle, middle joint and last joint.
        static readonly Vector3[] k_MiddleJoints = { new(.0085f,-.075f,-.002f), new(.0088f,-.119f,-.002f), new(.0086f,-.147f,-.0005f) };
        static readonly Vector3 k_MiddleTip = new(.0082f,-.167f,.002f);

        readonly GameObject[] m_Fists = new GameObject[2];
        GameObject m_MiddleFinger;
        readonly Transform[] m_MiddleBones = new Transform[3];
        readonly List<Renderer>[] m_OpenHand = new List<Renderer>[2];

        enum HandShape : byte { Open, Fist, Rude }
        readonly HandShape[] m_Grip = new HandShape[2];

        void PrepareFists()
        {
            for (int i = 0; i < 2; i++)
            {
                m_OpenHand[i] = new List<Renderer>(m_Hands[i].GetComponentsInChildren<Renderer>());
                var shapes = s_Knuckles[i] is { } ready && ready.Fist ? ready : s_Knuckles[i] = ModelKnuckles(i * 2 - 1);
                var fist = Pivot(m_Hands[i], "Fist", Vector3.zero);
                Clad(fist.gameObject, shapes.Fist, m_HandColour);
                Clad(Pivot(fist, "Thumbnail", Vector3.zero).gameObject, shapes.Nail, NailColour);
                (m_Fists[i] = fist.gameObject).SetActive(false);
                if (i == 0) continue;

                var rude = Pivot(m_Hands[1], "Middle finger", Vector3.zero);
                Clad(Pivot(rude, "Thumbnail", Vector3.zero).gameObject, shapes.Nail, NailColour);
                for (int j = 0; j < 3; j++)
                    m_MiddleBones[j] = Pivot(j == 0 ? rude : m_MiddleBones[j-1], "Joint",
                        j == 0 ? k_MiddleJoints[0] : k_MiddleJoints[j] - k_MiddleJoints[j-1]);
                var skin = rude.gameObject.AddComponent<SkinnedMeshRenderer>();
                skin.rootBone = rude;
                skin.bones = new[] { rude, m_MiddleBones[0], m_MiddleBones[1], m_MiddleBones[2] };
                skin.sharedMesh = shapes.Finger;
                skin.localBounds = new Bounds(new Vector3(0,-.07f,.01f), Vector3.one * .28f);
                Shade(skin, m_HandColour);
                (m_MiddleFinger = rude.gameObject).SetActive(false);
            }
        }

        Color NailColour => Color.Lerp(m_HandColour, new Color(1, .86f, .8f), .5f);

        void Clad(GameObject part, Mesh mesh, Color colour)
        {
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            Shade(part.AddComponent<MeshRenderer>(), colour);
        }

        void SetGrip(int i, HandShape shape)
        {
            if (m_Grip[i] == shape) return;
            m_Grip[i] = shape;
            foreach (var part in m_OpenHand[i]) part.enabled = shape == HandShape.Open;
            m_Fists[i].SetActive(shape == HandShape.Fist);
            if (i == 1) m_MiddleFinger.SetActive(shape == HandShape.Rude);
        }

        /// <summary>0 tucked away with the others, 1 straight up. A little more than 1 bends it back.</summary>
        void RaiseMiddleFinger(float up)
        {
            float fold = Mathf.Max(0, 1 - up), over = Mathf.Max(0, up - 1);
            m_MiddleBones[0].localRotation = Quaternion.Euler(-80 * fold + 34 * over, 0, 0);
            m_MiddleBones[1].localRotation = Quaternion.Euler(-100 * fold + 14 * over, 0, 0);
            m_MiddleBones[2].localRotation = Quaternion.Euler(-52 * fold, 0, 0);
        }

        // ------------------------------------------------------------------ modelling

        static Knuckles ModelKnuckles(int side)
        {
            var result = new Knuckles
            {
                Fist = HandMesh(ModelHand(false), side, null),
                Nail = NailMesh(side)
            };
            if (side > 0) result.Finger = HandMesh(ModelHand(true), side, StraightFinger());
            return result;
        }

        static Sculpt FoldedFinger(float x, float knuckle, float size)
        {
            // Out from the knuckle, back down the front, and the tip tucked into the palm.
            var a = new Vector3(x, knuckle, -.003f);
            var b = new Vector3(x * .97f, knuckle - .006f * size, .036f * size);
            var c = new Vector3(x * .92f, knuckle + .021f * size, .041f * size);
            var d = new Vector3(x * .88f, knuckle + .036f * size, .025f * size);
            float r = .0098f * size;
            return new Sculpt().Limb(a, b, r * 1.12f, r * 1.02f, 0).Limb(b, c, r * 1.03f, r * .98f, .003f)
                .Limb(c, d, r * .97f, r * .86f, .003f)
                .Belly(Vector3.Lerp(b, c, .5f) + Vector3.forward * .0022f, new Vector3(.0088f, .0098f, .009f) * size, .004f)
                .Crease(new(b.x - .012f, b.y + .001f, b.z + .0112f * size), new(b.x + .012f, b.y + .001f, b.z + .0112f * size), .0007f, .0022f)
                .Crease(new(c.x - .012f, c.y + .0035f, c.z + .0098f * size), new(c.x + .012f, c.y + .0035f, c.z + .0098f * size), .0007f, .0022f);
        }

        static Sculpt StraightFinger()
        {
            Vector3 a = k_MiddleJoints[0], b = k_MiddleJoints[1], c = k_MiddleJoints[2], d = k_MiddleTip;
            // Nearly straight sides, with a soft pad on the palm side of every bone.
            var finger = new Sculpt().Limb(a, b, .0122f, .0112f, 0).Limb(b, c, .0112f, .0101f, .002f).Limb(c, d, .0101f, .0086f, .002f)
                .Belly(Vector3.Lerp(a, b, .55f) + Vector3.forward * .0026f, new Vector3(.0106f, .018f, .0102f), .006f)
                .Belly(Vector3.Lerp(b, c, .5f) + Vector3.forward * .0022f, new Vector3(.0099f, .0125f, .0093f), .006f)
                .Belly(Vector3.Lerp(c, d, .6f) + Vector3.forward * .0018f, new Vector3(.0093f, .0135f, .0087f), .006f);
            foreach (var joint in new[] { b, c })
                finger.Crease(new(joint.x - .006f, joint.y, joint.z + .0108f), new(joint.x + .006f, joint.y, joint.z + .0108f), .0005f, .0022f);
            return finger;
        }

        static readonly Vector3 k_ThumbJoint = new(.0245f,-.052f,.0545f), k_ThumbTip = new(-.0035f,-.056f,.0575f);

        static Sculpt ModelHand(bool rude)
        {
            var hand = new Sculpt().Limb(new(0,.002f,0), new(0,-.008f,0), .0188f, .0195f, 0);
            for (int j = 0; j < 4; j++)
            {
                float x = (1.5f - j) * .0172f;
                hand.Limb(new(x * .45f,-.008f,0), new(x,-.071f + .0022f * Mathf.Abs(j - 1),-.004f), .0165f, .0128f, .008f);
            }
            // The ball of the thumb and the heel of the hand, with the palm hollow between them.
            hand.Belly(new(.021f,-.031f,.013f), new(.0155f,.027f,.0165f), .010f, Quaternion.Euler(0, 0, 16))
                .Belly(new(-.019f,-.031f,.009f), new(.0135f,.027f,.014f), .010f, Quaternion.Euler(0, 0, -7))
                // Tendons of the wrist.
                .Limb(new(.003f,-.004f,.0135f), new(.003f,-.014f,.0155f), .0042f, .004f, .006f)
                .Limb(new(-.006f,-.004f,.0125f), new(-.005f,-.014f,.015f), .0038f, .0035f, .006f)
                .Crease(new(-.02f,.0005f,.0205f), new(.02f,-.002f,.0205f), .0006f, .003f)
                .Crease(new(-.02f,.0055f,.0205f), new(.02f,.0035f,.0205f), .0005f, .003f);
            for (int j = 0; j < 4; j++)
            {
                if (rude && j == 1) continue;
                float x = (1.5f - j) * .0178f;
                hand.Join(FoldedFinger(x, -.073f + (j == 3 ? .0055f : j == 0 ? .002f : 0), j == 3 ? .84f : j == 2 ? .97f : 1), .0024f);
            }
            if (rude) hand.Join(StraightFinger(), .006f);
            // The thumb locks across the folded fingers.
            var thumb = new Sculpt().Limb(new(.024f,-.020f,.012f), new(.0375f,-.0415f,.033f), .0145f, .0118f, 0)
                .Limb(new(.0375f,-.0415f,.033f), k_ThumbJoint, .0118f, .0108f, .006f)
                .Limb(k_ThumbJoint, k_ThumbTip, .0108f, .0089f, .003f)
                .Belly(Vector3.Lerp(k_ThumbJoint, k_ThumbTip, .62f), new(.0155f,.0108f,.0096f), .004f, Quaternion.Euler(0, 0, 8))
                .Crease(new(.0265f,-.064f,.0645f), new(.0245f,-.041f,.0655f), .0006f, .002f);
            return hand.Join(thumb, .0035f);
        }

        // Points are modelled for the right hand and mirrored for the left.
        static Mesh HandMesh(Sculpt hand, int side, Sculpt middle)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            hand.Wrap(new(-.05f,middle != null ? -.186f : -.1f,-.03f), new(.058f,.036f,.076f), .0017f, vertices, triangles);
            var mesh = new Mesh { name = middle != null ? "Middle finger" : "Fist", hideFlags = HideFlags.HideAndDontSave };
            Finish(mesh, hand, vertices, triangles, side);
            if (middle == null) return mesh;

            var weights = new BoneWeight[vertices.Count];
            for (int i = 0; i < weights.Length; i++)
            {
                var p = vertices[i];
                // How far along the finger, counted in joints.
                float along = middle.Distance(p) > .0035f || p.y > k_MiddleJoints[0].y + .004f ? 0
                    : Mathf.InverseLerp(k_MiddleJoints[0].y + .004f, k_MiddleJoints[0].y - .008f, p.y)
                    + Mathf.InverseLerp(k_MiddleJoints[1].y + .006f, k_MiddleJoints[1].y - .006f, p.y)
                    + Mathf.InverseLerp(k_MiddleJoints[2].y + .005f, k_MiddleJoints[2].y - .005f, p.y);
                int bone = Mathf.Min(2, Mathf.FloorToInt(along));
                weights[i] = new BoneWeight { boneIndex0 = bone, weight0 = 1 - (along - bone), boneIndex1 = bone + 1, weight1 = along - bone };
            }
            mesh.boneWeights = weights;
            mesh.bindposes = new[]
            {
                Matrix4x4.identity, Matrix4x4.Translate(-k_MiddleJoints[0]),
                Matrix4x4.Translate(-k_MiddleJoints[1]), Matrix4x4.Translate(-k_MiddleJoints[2])
            };
            return mesh;
        }

        static void Finish(Mesh mesh, Sculpt body, List<Vector3> vertices, List<int> triangles, int side)
        {
            var normals = new Vector3[vertices.Count];
            var shade = new Vector2[vertices.Count];
            for (int i = 0; i < normals.Length; i++)
            {
                normals[i] = body.Normal(vertices[i]);
                shade[i] = Sculpt.Shade(body.Openness(vertices[i], normals[i], .009f), Sculpt.Paint.Skin);
            }
            if (side < 0)
            {
                for (int i = 0; i < normals.Length; i++)
                {
                    vertices[i] = Vector3.Scale(vertices[i], new Vector3(-1,1,1));
                    normals[i].x *= -1;
                }
                triangles.Reverse();
            }
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.normals = normals;
            mesh.uv = shade;
            mesh.RecalculateBounds();
        }

        static Mesh NailMesh(int side)
        {
            var turn = Quaternion.Euler(-13, 4, 8);
            var nail = new Sculpt().Belly(Vector3.Lerp(k_ThumbJoint, k_ThumbTip, .84f) + new Vector3(0,-.0022f,.0082f),
                new(.0072f,.0058f,.0021f), 0, turn);
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            nail.Wrap(new(-.014f,-.07f,.055f), new(.016f,-.044f,.074f), .0011f, vertices, triangles);
            var mesh = new Mesh { name = "Thumbnail", hideFlags = HideFlags.HideAndDontSave };
            Finish(mesh, nail, vertices, triangles, side);
            return mesh;
        }
    }
}
