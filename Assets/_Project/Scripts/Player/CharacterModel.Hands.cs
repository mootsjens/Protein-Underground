using UnityEngine;

namespace ProteinUnderground.Player
{
    public sealed partial class CharacterModel
    {
        // Keep the complete world rig for shadows, mirrors, workouts and other players.
        // This small camera-space rig uses the very same arm meshes, joints and growth curves.
        CharacterModel m_ViewHands;
        bool m_ViewOnly, m_ConstructingBody;
        Color m_ShirtColor;
        readonly Transform[] m_Thumbs = new Transform[2];
        FirstPersonController m_Wearer;
        HandProp m_Prop;
        readonly Vector3[] m_WristGoal = new Vector3[2];
        readonly Quaternion[] m_Palm = { Quaternion.identity, Quaternion.identity };
        bool m_HandsReady;
        float m_Carry;

        internal void AttachHands(Camera camera, CharacterLook look)
        {
            if (!camera || !m_ShadowOnly) return;
            var root = Pivot(camera.transform, "First person arms", Vector3.zero);
            // Keep the fingertips within the player's collision capsule even against a wall.
            root.localScale = Vector3.one * .44f;
            var view = m_ViewHands = root.gameObject.AddComponent<CharacterModel>();
            view.enabled = false;
            view.m_ViewOnly = true;
            view.m_Wearer = GetComponentInParent<FirstPersonController>();
            view.m_Tint = new MaterialPropertyBlock();
            view.m_Material = m_Material;
            view.m_Skin = m_Skin;
            view.m_Rig = view.m_UpperBody = root;
            for (int i = 0; i < 2; i++) view.BuildArm(i, 2*i-1, look[Feature.Clothes], m_ShirtColor);
            view.PrepareFist();
            view.m_Prop = Pivot(root, "Held product", Vector3.zero).gameObject.AddComponent<HandProp>();
            ShowInMirror(false);
        }

        // Leave space between the eye and the collar when looking at the feet.
        // Only the owner's visual rig moves. The mirror still uses the world pose.
        void PositionLocalBody(bool mirror)
        {
            var p = m_Rig.localPosition;
            var down = -m_ViewHands.transform.forward.y;
            p.z = mirror ? 0 : -.27f * Mathf.SmoothStep(0,1,Mathf.InverseLerp(.36f,.9f,down));
            m_Rig.localPosition = p;
        }

        // The player sees the palm side of the right hand up close. Bend each
        // cross-section around the knuckles instead of shortening whole fingers.
        System.Action<float> m_FoldDigits;
        float m_Fist;

        void PrepareFist()
        {
            for (int j = 0; j < 4; j++)
            {
                var finger = m_Fingers[1,j];
                if (j == 1) continue;
                float size = j == 3 ? .81f : 1;
                // From fingertip back to the palm, in the plane of the curl.
                BendDigit(finger, new[]
                {
                    new Vector3(0,.022f,.021f)*size,
                    new Vector3(0,.021f,.027f)*size,
                    new Vector3(0,.011f,.034f)*size,
                    new Vector3(0,-.003f,.035f)*size,
                    new Vector3(0,-.012f,.030f)*size,
                    new Vector3(0,-.015f,.022f)*size,
                    new Vector3(0,-.012f,.011f)*size,
                    Vector3.zero
                });
            }
            // The thumb wraps around the outside of the index finger.
            BendDigit(m_Thumbs[1], new Vector3[]
            {
                new(.008f,-.051f,.045f), new(.014f,-.051f,.046f),
                new(.029f,-.048f,.041f), new(.038f,-.042f,.029f),
                new(.037f,-.036f,.020f), new(.027f,-.029f,.012f),
                new(.014f,-.022f,.007f)
            });
        }

        void BendDigit(Transform digit, Vector3[] path)
        {
            var mesh = digit.GetComponent<MeshFilter>().sharedMesh;
            var rest = mesh.vertices;
            var bent = new Vector3[rest.Length];
            var buffer = new Vector3[rest.Length];
            int sides = rest.Length / path.Length;
            for (int row = 0; row < path.Length; row++)
            {
                var centre = (rest[row*sides] + rest[row*sides+sides/2]) * .5f;
                var tangent = path[Mathf.Min(row+1,path.Length-1)] - path[Mathf.Max(row-1,0)];
                var turn = Quaternion.FromToRotation(Vector3.up,tangent);
                float width = digit == m_Thumbs[1] ? .87f : 1;
                for (int k = row*sides; k < (row+1)*sides; k++)
                    bent[k] = path[row] + turn*(rest[k]-centre)*width;
            }
            m_FoldDigits += weight =>
            {
                for (int k = 0; k < buffer.Length; k++)
                    buffer[k] = Vector3.Lerp(rest[k], bent[k], weight);
                mesh.vertices = buffer;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
            };
        }

        void DrawHands(CharacterModel source)
        {
            if (!m_Wearer) return;
            bool visible = !m_Wearer.KnockedDown;
            if (gameObject.activeSelf != visible) gameObject.SetActive(visible);
            if (!visible) { m_HandsReady = false; return; }
            SetPhysique(source.m_Physique);
            SetOvergrowth(source.m_Overgrowth);
            float move = source.m_Swing;
            float run = Mathf.InverseLerp(4.4f, 7.4f, source.m_Speed);
            float breath = Mathf.Sin(Time.time * 1.7f) * .004f;
            float swing = Mathf.Sin(source.m_Stride) * move;
            var pose = source.Pose;
            bool search = FirstPersonController.SearchLocked;
            bool relaxed = pose == FlexPose.Relaxed && !search;
            float reach = Mathf.Sin(Mathf.PI * Mathf.Clamp01((m_Wearer.ReachUntil - Time.time) / .46f));
            var item = relaxed ? m_Wearer.HeldItem() : null;
            bool cash = item == "cash";
            float sip = !cash && Time.time >= m_Wearer.HandOverUntil && m_Wearer.EatUntil > Time.time
                ? Mathf.Sin(Mathf.PI * (m_Wearer.EatUntil-Time.time)/.85f) : 0;
            float give = Mathf.Clamp01((m_Wearer.HandOverUntil - Time.time) / .63f);
            m_Carry = Mathf.MoveTowards(m_Carry, item != null ? 1 : 0, Time.deltaTime * 6);
            m_Prop.Display(item);
            for (int i=0; i<2; i++)
            {
                int side = i*2-1;
                bool right = i==1;
                var wrist = new Vector3(side * (.29f + .023f * m_Physique),
                    -.296f + breath + side*swing*(.027f + run*.054f) + run*.093f,
                    .406f + side*swing*.042f);
                var palm = Quaternion.LookRotation(new Vector3(-side,.18f,-.1f), new Vector3(0,-.24f,-1));
                float curl = .25f + run*.57f;
                bool wave = right && pose == FlexPose.Wave;
                bool rude = right && pose == FlexPose.FlipOff;
                bool holding = right && item != null;
                if (search)
                {
                    wrist = new Vector3(side*.26f, -.023f+breath,.362f);
                    palm = Quaternion.Euler(-8,0,180-side*14);
                    curl = 0;
                }
                else if (wave || rude)
                {
                    float sway = Mathf.Sin(source.gestureTime*12);
                    wrist = wave ? new Vector3(.207f+sway*.044f,-.031f,.386f) : new Vector3(.132f,-.068f,.315f);
                    palm = wave ? Quaternion.Euler(-8,0,177-30*sway) : Quaternion.Euler(182,29,-12);
                    curl = 0;
                }
                else if (pose is FlexPose.DoubleBiceps or FlexPose.LatSpread or FlexPose.Archer)
                {
                    bool pointing = pose == FlexPose.Archer && !right;
                    wrist = pose == FlexPose.LatSpread ? new Vector3(side*.24f,-.175f,.335f)
                        : pointing ? new Vector3(-.157f,.017f,.457f) : new Vector3(side*.239f,.036f,.326f);
                    palm = Quaternion.LookRotation(new Vector3(-side,0,-.6f), pointing ? Vector3.back : Vector3.down);
                    curl = pointing ? .06f : 1;
                }
                else if (holding)
                {
                    float push = Mathf.Sin(give*Mathf.PI);
                    float take = cash ? Mathf.Clamp01((m_Wearer.CashUntil-Time.time)/.94f) : 0;
                    wrist = new Vector3(.216f-.11f*push-.075f*take, -.19f+breath+push*.087f+take*.045f+swing*.014f,
                        .358f+.105f*push+.068f*take);
                    palm = Quaternion.LookRotation(Vector3.up, new Vector3(.45f,0,-1));
                    wrist = Vector3.Lerp(wrist, new Vector3(.094f,-.19f,.235f),sip*sip);
                    curl = .24f;
                }
                else if (relaxed && reach > 0 && (right == (item == null)))
                {
                    wrist = Vector3.Lerp(wrist, new Vector3(side*.085f,-.09f,.435f),reach);
                    palm = Quaternion.Slerp(palm, Quaternion.LookRotation(Vector3.down,Vector3.back),reach);
                    curl = .05f;
                }
                float smooth = m_HandsReady ? 1-Mathf.Exp(-Time.deltaTime*22) : 1;
                m_WristGoal[i] = Vector3.Lerp(m_WristGoal[i],wrist,smooth);
                m_Palm[i] = Quaternion.Slerp(m_Palm[i],palm,smooth);
                var arm = m_Arms[i];
                arm.localPosition = new Vector3(side*(.202f+.035f*m_Physique),-.252f,-.052f);
                var hand = m_Hands[i];
                // Reach solves in unscaled bone lengths. Convert only the goal, preserving the pole direction.
                var delta = m_WristGoal[i] - arm.localPosition;
                Reach(arm,m_Elbows[i],hand,arm.position + transform.rotation*delta,
                    transform.rotation * new Vector3(side*.48f,-1,-.23f));
                hand.rotation = transform.rotation * m_Palm[i];
                m_Biceps[i].SetBlendShapeWeight(0, source.m_Biceps[i].GetBlendShapeWeight(0));
                var thumb = m_Thumbs[i];
                if (right)
                {
                    float next = Mathf.MoveTowards(m_Fist, rude && !search ? 1 : 0, Time.deltaTime*7);
                    if (next != m_Fist)
                    {
                        m_Fist = next;
                        m_FoldDigits(next);
                    }
                }
                var fold = holding || wave || search ? 0 : curl;
                thumb.localRotation = Quaternion.Slerp(thumb.localRotation, Quaternion.Euler(-16*fold,0,-side*38*fold),smooth);
                var baseJoint = new Vector3(side*.014f,-.022f,.007f);
                thumb.localPosition = baseJoint - thumb.localRotation*baseJoint;
                for (int j=0; j<4; j++)
                {
                    var finger = m_Fingers[i,j];
                    float bend = rude && j == 1 ? 16 : -84*curl;
                    finger.localRotation = Quaternion.Slerp(finger.localRotation,
                        Quaternion.Euler(bend,0,wave || search ? (1.5f-j)*side*12 : 0), smooth);
                    float length = rude ? 1 : 1 - .36f*curl;
                    finger.localScale = Vector3.Lerp(finger.localScale,new Vector3(1,length,1),smooth);
                }
                if (holding)
                {
                    var cradle = hand.TransformPoint(new Vector3(0,-.075f,.027f));
                    m_Prop.transform.SetPositionAndRotation(cradle,transform.rotation * Quaternion.Euler(-28*sip*sip,18,0));
                    m_Prop.transform.localScale = Vector3.one * m_Carry;
                }
            }
            m_HandsReady = true;
        }
    }
}
