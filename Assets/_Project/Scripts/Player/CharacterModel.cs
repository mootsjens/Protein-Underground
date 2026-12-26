using System.Collections.Generic;
using ProteinUnderground.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProteinUnderground.Player
{
    // Four choices per feature, two bits each. Physique belongs to PlayerMuscle.
    public enum Feature { Hair, FacialHair, Eyes, Clothes, SkinTone }

    internal enum FlexPose : byte { Relaxed, DoubleBiceps, LatSpread, Archer, Wave, FlipOff }

    internal static class FlexPoses
    {
        public static FlexPose Next(this FlexPose pose) => pose switch
        {
            FlexPose.Relaxed => FlexPose.DoubleBiceps,
            FlexPose.DoubleBiceps => FlexPose.LatSpread,
            FlexPose.LatSpread => FlexPose.Archer,
            _ => FlexPose.Relaxed
        };
    }

    public readonly struct CharacterLook
    {
        public readonly ushort Code;
        public CharacterLook(ushort code) => Code = code;

        public int this[Feature feature] => (Code >> (2 * (int)feature)) & 3;

        public CharacterLook Cycle(Feature feature, int direction)
        {
            var shift = 2 * (int)feature;
            var next = (this[feature] + direction + 4) % 4;
            return new CharacterLook((ushort)((Code & ~(3 << shift)) | (next << shift)));
        }
    }

    /// <summary>The same model is used by the dressing room and every network player. Faces local +Z.</summary>
    public sealed partial class CharacterModel : MonoBehaviour
    {
        Color m_Skin;
        Color Blush => Color.Lerp(m_Skin, new Color(.65f, .23f, .14f), .32f);
        Color Hair = new Color(.19f, .095f, .065f);
        static readonly Color Ink = new Color(.082f, .07f, .10f);
        static readonly Color Cream = new Color(.98f, .94f, .79f);
        static readonly Color Denim = new Color(.16f, .23f, .32f);
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), BaseMap = Shader.PropertyToID("_BaseMap"),
            BaseMapScale = Shader.PropertyToID("_BaseMap_ST");

        readonly List<Mesh> m_Meshes = new List<Mesh>();
        readonly List<(Renderer part, int arm)> m_FirstPersonParts = new();

        internal void ShowInMirror(bool visible)
        {
            visible |= m_Lifting || Bicycle || m_OnFilm;
            if (m_ViewHands)
            {
                m_ViewHands.gameObject.SetActive(!visible && m_RaisedArms != 0 && !Wearer.KnockedDown);
                if (m_Prop) m_Prop.gameObject.SetActive(visible && !Bicycle && !m_Lifting);
                if (!m_Lifting && !Bicycle) PositionLocalBody(visible);
            }
            if (m_OutOfOwnSight) DrawInTheWay(visible);
            foreach (var (part, arm) in m_FirstPersonParts)
                part.shadowCastingMode = visible || (arm != 0 && !(m_OutOfOwnSight && m_FaceDown) && (arm & m_RaisedArms) == 0)
                    ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly;
        }
        readonly List<System.Action<float>> m_Growth = new List<System.Action<float>>();
        float m_Physique;

        public void SetPhysique(float fraction)
        {
            fraction = Mathf.Clamp01(fraction);
            if (fraction == m_Physique)
                return;
            m_Physique = fraction;
            ApplyGrowth();
        }

        // ------------------------------------------------------------------ past the max (steroids)

        float m_Overgrowth;

        /// <summary>How far past the muscle maximum this character is: 0 at or below it, 1 at the juiced limit (steroids).</summary>
        public float Overgrowth => m_Overgrowth;

        /// <summary>Fires on this model when its overgrowth changes: the value is normalized to the configured extra range.</summary>
        public event System.Action<float> OvergrowthChanged;

        public void SetOvergrowth(float amount)
        {
            amount = Mathf.Clamp01(amount);
            if (Mathf.Approximately(amount, m_Overgrowth))
                return;
            m_Overgrowth = amount;
            ApplyGrowth();
            OvergrowthChanged?.Invoke(amount);
        }

        // Clothing and joint positions follow the broader frame. Bare arms have their own sculpt.
        void ApplyGrowth()
        {
            var t = m_Physique + .48f * m_Overgrowth - m_Thinness;
            foreach (var apply in m_Growth)
                apply(t);
            if (m_Undrawn == 0) m_BySize = null; // the sizes have changed
        }

        void Fit(Transform part, Vector3 offset, float width = 1, float depth = 1)
        {
            var start = part.localPosition;
            var scale = part.localScale;
            var end = Vector3.Scale(scale, new Vector3(width, 1, depth));
            m_Growth.Add(t =>
            {
                part.localPosition = start + t * offset;
                part.localScale = Vector3.LerpUnclamped(scale, end, t);
            });
        }
        readonly Transform[] m_Eyes = new Transform[2];
        readonly Transform[] m_Arms = new Transform[2];
        readonly Transform[] m_Legs = new Transform[2];
        readonly Transform[] m_Knees = new Transform[2];
        readonly Transform[] m_Elbows = new Transform[2];
        readonly Transform[,] m_Fingers = new Transform[2, 4];
        readonly SkinnedMeshRenderer[] m_Biceps = new SkinnedMeshRenderer[2];
        internal FlexPose Pose { get; set; }
        Vector3 m_PoseWeights;
        readonly Transform[] m_Ankles = new Transform[2];
        const float Segment = .38f;
        Transform m_Rig;
        Material m_Material;
        Transform m_Head, m_UpperBody;
        bool m_ShadowOnly;
        Vector3 m_LastPosition;
        float m_Stride, m_Swing, m_Speed;

        public static CharacterModel Create(Transform parent, Material material, CharacterLook look, bool shadowOnly = false,
            NpcAppearance? npc = null)
        {
            var root = new GameObject("Character");
            if (npc.HasValue) root.hideFlags = HideFlags.DontSave;
            root.transform.SetParent(parent, false);
            var model = root.AddComponent<CharacterModel>();
            model.m_Material = material;
            model.m_Npc = npc.HasValue;
            model.m_ShadowOnly = shadowOnly;
            model.m_Skin = look[Feature.SkinTone] switch
            {
                0 => new Color(.91f, .66f, .49f),
                1 => new Color(.76f, .46f, .29f),
                2 => new Color(.56f, .30f, .17f),
                _ => new Color(.37f, .19f, .12f),
            };
            model.m_Rig = Pivot(root.transform, "Rig", Vector3.zero);
            model.m_UpperBody = Pivot(model.m_Rig, "Upper body", Vector3.zero);
            if (npc.HasValue) model.Hair = npc.Value.hairColour;
            model.m_HandColour = npc.HasValue && npc.Value.gloves ? Cream : model.m_Skin;
            model.BuildBody(npc.HasValue ? (int)npc.Value.clothes : look[Feature.Clothes], npc);
            model.BuildHead(look, npc);
            if (npc.HasValue) model.DressNpc(npc.Value);
            if (npc.HasValue && npc.Value.scrawny) model.Starve();
            model.m_LastPosition = parent.position;
            return model;
        }

        void OnDisable()
        {
            if (m_ViewHands) m_ViewHands.gameObject.SetActive(false);
            m_RaisedArms = 0; // so they come back up after hiding
            m_ArmLift = 0;
        }

        void OnDestroy()
        {
            if (m_ViewHands) Destroy(m_ViewHands.gameObject);
            if (lifeAssets != null) foreach (var asset in lifeAssets) Destroy(asset);
            ReleaseMeshes();
        }

        internal void ReleaseMeshes()
        {
            foreach (var mesh in m_Meshes)
                if (Application.isPlaying) Destroy(mesh);
                else DestroyImmediate(mesh);
            m_Meshes.Clear();
        }

        static Transform Pivot(Transform parent, string label, Vector3 position)
        {
            var part = new GameObject(label).transform;
            part.SetParent(parent, false);
            part.localPosition = position;
            return part;
        }

        void Paint(Renderer renderer, Color color) => Paint(renderer, color, k_Flat);

        // Sculpted parts carry their own shading: their texture coordinates say how deep in a crease they are.
        void Shade(Renderer renderer, Color color) => Paint(renderer, color, k_ShadeSteps);

        /// <summary>How dark the creases are: 0 as if everything lay in the open, 1 as painted.</summary>
        void DeepenShade(Renderer renderer, Color color, float depth) =>
            renderer.sharedMaterial = Tinted(m_Material, color, Mathf.RoundToInt(Mathf.Clamp01(depth) * k_ShadeSteps));

        const int k_Flat = -1, k_ShadeSteps = 16;
        static readonly Dictionary<(Material paint, Color32 colour, int depth), Material> s_Tinted = new();

        /// <summary>
        /// One material per colour, shared by everybody who wears it. A MaterialPropertyBlock per part would do the same, but keeps the
        /// SRP Batcher from drawing them together, and a person is a hundred parts: the whole town in one view took five times as long.
        /// </summary>
        /// <param name="depth">Of the creases, in steps, or <see cref="k_Flat"/> for a part without them.</param>
        internal static Material Tinted(Material paint, Color colour, int depth)
        {
            if (!paint)
                return paint;
            var key = (paint, (Color32)colour, depth);
            if (s_Tinted.TryGetValue(key, out var tinted) && tinted)
                return tinted;
            tinted = new Material(paint) { name = paint.name + " (tinted)", hideFlags = HideFlags.HideAndDontSave };
            tinted.SetColor(BaseColor, colour);
            if (depth != k_Flat)
            {
                var part = depth / (float)k_ShadeSteps;
                tinted.SetTexture(BaseMap, Sculpt.Shading);
                tinted.SetVector(BaseMapScale, new Vector4(part, 1, .99f * (1 - part), 0));
            }
            return s_Tinted[key] = tinted;
        }

        void Paint(Renderer renderer, Color color, int depth)
        {
            renderer.sharedMaterial = Tinted(m_Material, color, depth);
            if (m_ViewOnly) renderer.shadowCastingMode = ShadowCastingMode.Off;
            if (m_ShadowOnly && !m_ConstructingBody)
            {
                int arm = m_Arms[0] && renderer.transform.IsChildOf(m_Arms[0]) ? 1 :
                    m_Arms[1] && renderer.transform.IsChildOf(m_Arms[1]) ? 2 : 0;
                m_FirstPersonParts.Add((renderer,arm));
                renderer.shadowCastingMode = arm == 0 ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            }
        }

        Transform Oval(Transform parent, string label, Color color, Vector3 position, Vector3 size, float tilt = 0)
        {
            if (m_Npc) return NpcOval(parent, label, color, position, size, tilt);
            var part = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            part.name = label;
            var collider = part.GetComponent<Collider>();
            collider.enabled = false;
            if (Application.isPlaying) Destroy(collider);
            else DestroyImmediate(collider);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = size;
            part.transform.localRotation = Quaternion.Euler(0, 0, tilt);
            Paint(part.GetComponent<Renderer>(), color);
            return part.transform;
        }

        // Offset each cross-section to carry a continuous contour through joints and fabric folds.
        readonly struct Ring
        {
            public readonly float Width, Height, Depth, X, Z;
            public readonly float MaxWidth, MaxDepth, Rise, Chest;
            public Ring(float width, float height, float depth, float x = 0, float z = 0,
                float maxW = 0, float maxD = 0, float rise = 0, float chest = 0)
            {
                Width = width;
                Height = height;
                Depth = depth;
                X = x;
                Z = z;
                MaxWidth = maxW > 0 ? maxW : width;
                MaxDepth = maxD > 0 ? maxD : depth;
                Rise = rise;
                Chest = chest;
            }
        }

        Transform Shape(Transform parent, string label, Color color, params Ring[] rings)
            => Shape(parent, null, label, color, rings);

        Transform Shape(Transform parent, Transform joint, string label, Color color, params Ring[] rings)
            => Revolve(parent, joint, label, color, true, rings);

        Transform Revolve(Transform parent, Transform joint, string label, Color color, bool capped, params Ring[] rings)
        {
            const int sides = 24;
            var vertices = new Vector3[rings.Length * sides];
            var target = System.Array.Exists(rings, r => r.Width != r.MaxWidth || r.Depth != r.MaxDepth)
                ? new Vector3[vertices.Length] : null;
            var indices = new List<int>();
            for (var row = 0; row < rings.Length; row++)
            {
                var ring = rings[row];
                for (var i = 0; i < sides; i++)
                {
                    var angle = i * 2 * Mathf.PI / sides;
                    var index = row * sides + i;
                    var x = Mathf.Cos(angle);
                    var z = Mathf.Sin(angle);
                    vertices[index] = new Vector3(ring.X + x * ring.Width, ring.Height, ring.Z + z * ring.Depth);
                    if (target != null)
                    {
                        // Twin pectoral contours under the fabric with a shallow central groove.
                        var pec = z > 0 ? ring.Chest * Mathf.Sin(Mathf.Abs(x) * Mathf.PI) * z : 0;
                        target[index] = new Vector3(ring.X + x * ring.MaxWidth, ring.Height + ring.Rise,
                            ring.Z + z * ring.MaxDepth + pec);
                    }
                    if (row == 0)
                        continue;
                    var next = row * sides + (i + 1) % sides;
                    indices.AddRange(new[] { index - sides, index, next, index - sides, next, next - sides });
                }
            }
            var top = vertices.Length - sides;
            if (capped)
                for (var i = 1; i < sides - 1; i++)
                    indices.AddRange(new[] { 0, i, i + 1, top, top + i + 1, top + i });
            var part = CreatePart(parent, label, color, vertices, indices, joint);
            if (target != null)
            {
                var mesh = joint == null ? part.GetComponent<MeshFilter>().sharedMesh
                    : part.GetComponent<SkinnedMeshRenderer>().sharedMesh;
                var buffer = new Vector3[vertices.Length];
                // Deepen the separation of the pecs without inflating the waist or the collar.
                bool chest = System.Array.Exists(rings, r => r.Chest > 0);
                m_Growth.Add(t =>
                {
                    for (int i = 0; i < buffer.Length; i++)
                    {
                        buffer[i] = Vector3.LerpUnclamped(vertices[i], target[i], t);
                        if (!chest || m_Overgrowth <= 0) continue;
                        var ring = rings[i / sides];
                        float front = (vertices[i].z-ring.Z)/ring.Depth;
                        if (front <= 0 || ring.Chest <= 0) continue;
                        float lateral = Mathf.Abs(vertices[i].x-ring.X)/ring.Width;
                        float relief = Mathf.Sin(lateral*Mathf.PI) - .42f*Mathf.Exp(-80*lateral*lateral);
                        buffer[i].z += m_Overgrowth * ring.Chest * front * relief * .52f;
                    }
                    mesh.vertices = buffer;
                    mesh.RecalculateNormals();
                    mesh.RecalculateBounds();
                });
            }
            return part;
        }

        Transform CreatePart(Transform parent, string label, Color color, Vector3[] vertices, List<int> indices,
            Transform joint = null)
        {
            var mesh = new Mesh { name = label, vertices = vertices, triangles = indices.ToArray() };
            mesh.RecalculateNormals();
            m_Meshes.Add(mesh);
            var part = Pivot(parent, label, Vector3.zero).gameObject;
            if (joint == null)
            {
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                Paint(part.AddComponent<MeshRenderer>(), color);
            }
            else
            {
                // Blend adjacent rings across the hinge so the sleeve or trousers stay continuous.
                var weights = new BoneWeight[vertices.Length];
                for (int i = 0; i < vertices.Length; i++)
                {
                    var lower = Mathf.InverseLerp(.05f, -.05f, vertices[i].y - joint.localPosition.y);
                    weights[i] = new BoneWeight { boneIndex0 = 0, weight0 = 1 - lower, boneIndex1 = 1, weight1 = lower };
                }
                mesh.bindposes = new[] { Matrix4x4.identity, Matrix4x4.Translate(-joint.localPosition) };
                mesh.boneWeights = weights;
                var skin = part.AddComponent<SkinnedMeshRenderer>();
                skin.rootBone = parent;
                skin.bones = new[] { parent, joint };
                skin.sharedMesh = mesh;
                skin.localBounds = new Bounds(joint.localPosition, Vector3.one * .96f);
                Paint(skin, color);
            }
            return part.transform;
        }

        void BuildBody(int outfit, NpcAppearance? npc)
        {
            var shirt = outfit switch
            {
                0 => new Color(.215f, .21f, .235f),
                1 => new Color(.11f, .54f, .51f),
                2 => new Color(.44f, .31f, .61f),
                _ => Cream,
            };
            var pants = outfit == 2 ? Denim : new Color(.37f, .375f, .245f);
            if (npc.HasValue)
            {
                shirt = npc.Value.shirt;
                pants = npc.Value.trousers;
            }
            var sleeve = shirt;
            var skirted = npc.HasValue && Bare(npc.Value.clothes);
            if (skirted) m_StepReach = npc.Value.clothes == NpcAppearance.Outfit.SunDress ? .8f : .7f;
            if (npc.HasValue)
            {
                if (npc.Value.clothes == NpcAppearance.Outfit.Waistcoat) sleeve = Cream;
                shirt = Undershirt(npc.Value);
            }
            Shape(m_UpperBody, "Neck", m_Skin, new(.075f, 1.292f, .065f, maxW: 0.102f, maxD: 0.087f),
                new(.049f, 1.343f, .046f, maxW: 0.088f, maxD: 0.08f),
                new(.04f, 1.394f, .041f, maxW: 0.072f, maxD: 0.068f), new(.047f, 1.492f, .048f, maxW: 0.06f, maxD: 0.061f));
            m_ConstructingBody = true;
            m_ShirtColor = shirt;
            var torso = Shape(m_UpperBody, "Shirt", shirt, Torso);
            var stripes = new List<Renderer>();
            var ribbing = outfit == 3 ? Denim : shirt * .84f;
            if (npc.HasValue && npc.Value.clothes > NpcAppearance.Outfit.Stripes) ribbing = shirt * .96f;
            Shape(m_UpperBody, "Crew neck", ribbing, new(.072f, 1.322f, .056f, maxW: 0.1f, maxD: 0.078f, rise: 0.02f),
                new(.078f, 1.343f, .062f, maxW: 0.112f, maxD: 0.091f, rise: 0.026f),
                new(.076f, 1.35f, .061f, maxW: 0.103f, maxD: 0.087f, rise: 0.026f),
                new(.055f, 1.36f, .053f, maxW: 0.078f, maxD: 0.075f, rise: 0.024f));
            var waistband = Shape(m_UpperBody, "Shirt hem", ribbing, new(.12f, .873f, .08f, maxW: 0.146f, maxD: 0.096f),
                new(.135f, .875f, .092f, maxW: 0.164f, maxD: 0.111f), new(.137f, .879f, .094f, maxW: 0.166f, maxD: 0.113f),
                new(.136f, .897f, .094f, maxW: 0.162f, maxD: 0.113f));
            // A thick hoodie would otherwise run in and out of its own waistband.
            if (outfit == 2) waistband.localScale = new Vector3(1.045f, 1, 1.06f);
            Shape(m_Rig, "Hips", skirted ? sleeve : pants, new(.018f, .774f, .012f, maxW: 0.019f, maxD: 0.017f),
                new(.088f, .798f, .036f, maxW: 0.109f, maxD: 0.055f),
                new(.118f, .83f, .068f, maxW: 0.151f, maxD: 0.092f),
                new(.14f, .865f, .085f, maxW: 0.174f, maxD: 0.108f),
                new(.129f, .903f, .087f, maxW: 0.155f, maxD: 0.105f));
            if (outfit == 2)
            {
                Fit(Oval(m_UpperBody, "Hood", shirt, new(0, 1.328f, -.054f), new(.239f, .13f, .162f)),
                    new(0, .025f, -.022f), 1.38f, 1.32f);
                Fit(Oval(m_UpperBody, "Pocket", ribbing, new(0, .981f, .072f), new(.162f, .1f, .03f)),
                    new(0, 0, .021f), 1.2f, 1.2f);
            }
            if (outfit == 3)
            {
                foreach (var height in k_Stripes)
                {
                    var width = height < 1 ? .132f : height < 1.1f ? .118f : height < 1.2f ? .128f : .151f;
                    var max = height < 1 ? .155f : height < 1.1f ? .15f : height < 1.2f ? .19f : .242f;
                    var depth = height < 1.1f ? .113f : height < 1.2f ? .13f : .15f;
                    var pec = height > 1.2f ? .031f : 0;
                    var stripe = Shape(m_UpperBody, "Stripe", Denim,
                        new(width, height, .098f, maxW: max, maxD: depth, chest: pec),
                        new(width + .006f, height + .032f, .098f, maxW: max + .018f, maxD: depth, chest: pec));
                    FitStripe(torso, stripe);
                    stripes.Add(stripe.GetComponent<Renderer>());
                }
            }
            // Badges, chains and jackets are fitted to the simple shape.
            if (!npc.HasValue || (npc.Value.clothes <= NpcAppearance.Outfit.Stripes && npc.Value.neck == NpcAppearance.Neckwear.None
                && npc.Value.badge == NpcAppearance.Badge.None)) SculptShirt(torso, shirt, stripes, outfit == 2);
            for (var i = 0; i < 2; i++)
            {
                var side = i * 2 - 1;
                m_ConstructingBody = false;
                BuildArm(i, side, npc.HasValue ? Sleeves(npc.Value.clothes) : outfit, sleeve, outfit == 2,
                npc.HasValue && npc.Value.clothes > NpcAppearance.Outfit.Stripes && Sleeves(npc.Value.clothes) == 2);
                m_ConstructingBody = true;
                BuildLeg(i, side, pants, npc);
                m_ConstructingBody = false;
            }
        }

        void BuildArm(int index, int side, int outfit, Color shirt, bool hood = false, bool tailored = false)
        {
            var arm = m_Arms[index] = Pivot(m_UpperBody, "Arm", new(side * .136f, 1.274f, 0));
            Fit(arm, new(side * .101f, .015f, 0));
            var longSleeve = outfit == 2;
            var fabric = longSleeve ? shirt : m_Skin;
            bool bareView = m_ViewOnly && !longSleeve; // up close, one skin runs over the wrist
            var elbow = m_Elbows[index] = Pivot(arm, "Elbow", new(0, -.279f, -.027f));
            var contour = new Ring[]
            {
                new(.024f, bareView ? -.496f : m_ViewOnly ? -.518f : -.537f, .023f, .023f * side, .022f, maxW: 0.027f, maxD: 0.026f),
                new(.021f, bareView ? -.488f : -.505f, .022f, .02f * side, .018f, maxW: 0.029f, maxD: 0.029f),
                new(.031f, -.39f, .033f, .012f * side, .002f, maxW: 0.051f, maxD: 0.054f),
                new(.035f, -.342f, .035f, .007f * side, -.014f, maxW: 0.059f, maxD: 0.063f),
                new(.031f, -.308f, .031f, .003f * side, -.023f, maxW: 0.052f, maxD: 0.055f),
                new(.026f, -.279f, .029f, 0, -.027f, maxW: 0.042f, maxD: 0.045f),
                new(.028f, -.251f, .03f, 0, -.025f, maxW: 0.048f, maxD: 0.052f),
                new(.033f, -.21f, .035f, 0, -.019f, maxW: 0.067f, maxD: 0.075f),
                new(.037f, -.166f, .04f, 0, -.012f, maxW: 0.077f, maxD: 0.087f),
                new(.039f, -.122f, .043f, 0, -.006f, maxW: 0.071f, maxD: 0.081f),
                new(.042f, -.068f, .046f, maxW: 0.08f, maxD: 0.084f),
                new(.047f, -.01f, .049f, maxW: 0.093f, maxD: 0.095f),
                new(.035f, .026f, .039f, maxW: 0.076f, maxD: 0.078f, rise: 0.015f),
                new(.013f, .04f, .02f, maxW: 0.024f, maxD: 0.036f, rise: 0.03f)
            };
            var armMesh = Shape(arm, elbow, "Forearm and upper arm", fabric, contour);
            m_Biceps[index] = armMesh.GetComponent<SkinnedMeshRenderer>();
            var mesh = m_Biceps[index].sharedMesh;
            var peak = mesh.vertices;
            for (int i = 0; i < peak.Length; i++)
            {
                // Raise the front of the biceps between the sleeve and elbow.
                var v = peak[i];
                var bulge = Mathf.Clamp01(1 - Mathf.Abs(v.y + .17f) / .057f);
                peak[i] = Vector3.forward * (.022f * bulge * Mathf.InverseLerp(-.012f, .028f, v.z));
            }
            mesh.AddBlendShapeFrame("Flex", 100, peak, null, null);
            // Jackets and evening gloves are fitted to the simple arm.
            if (!tailored && (outfit != 1 || m_HandColour == m_Skin)) SculptArm(index, side, contour, outfit == 1, longSleeve ? fabric : null);
            if (outfit != 1)
            {
                var cut = new Ring[] { new(.055f, -.136f, .059f, maxW: 0.081f, maxD: 0.094f),
                new(.054f, -.105f, .06f, maxW: 0.082f, maxD: 0.092f),
                    new(.058f, -.039f, .071f, maxW: 0.1f, maxD: 0.103f),
                new(.056f, .004f, .068f, maxW: 0.098f, maxD: 0.101f),
                new(.046f, .032f, .057f, maxW: 0.081f, maxD: 0.089f, rise: 0.013f),
                    new(.028f, .048f, .036f, maxW: 0.052f, maxD: 0.064f, rise: 0.02f),
                new(.004f, .055f, .008f, maxW: 0.008f, maxD: 0.018f, rise: 0.027f) };
                var set = Shape(arm, "Set-in sleeve", shirt, cut);
                var trim = tailored ? null : Shape(arm, "Sleeve hem", shirt * .87f, new(.056f, -.14f, .061f, maxW: 0.084f, maxD: 0.096f),
                new(.056f, -.121f, .061f, maxW: 0.084f, maxD: 0.096f));
                if (trim && longSleeve)
                {
                    // The sculpted sleeve runs over the shoulder in one piece.
                    m_Growth.Add(_ => set.GetComponent<Renderer>().enabled = trim.GetComponent<Renderer>().enabled = !Sculpted);
                }
                else if (trim)
                {
                    m_SleeveColor = shirt;
                    SculptSleeve(arm, side, set, trim.GetComponent<Renderer>(), cut);
                }
            }
            if (hood && !m_ViewOnly)
                Fit(Oval(m_UpperBody, "Drawstring", Cream, new(side * .03f, 1.271f, .086f), new(.008f, .134f, .01f), side * 6),
                    new(side * .014f, .013f, .064f));

            var hand = Pivot(elbow, "Hand", new Vector3(.022f * side, -.517f, .02f) - elbow.localPosition);
            // Palm faces local +Z. Mirror the digits before turning the thumbs forward.
            hand.localRotation = Quaternion.AngleAxis(-side * 9, Vector3.forward)
                * Quaternion.Euler(-7, -side * 76, 0);
            m_Hands[index] = hand;
            if (bareView)
            {
                var skin = CreatePart(elbow, "Wrist", m_Skin, new Vector3[WristSkin.Sides * WristSkin.Rows], new List<int>(WristSkin.Triangles()));
                var wrist = skin.gameObject.AddComponent<WristSkin>();
                wrist.Bind(skin.GetComponent<MeshFilter>().sharedMesh, hand, side);
                m_Growth.Add(wrist.Grow);
            }
            m_RestHands[index] = hand.localRotation;
            // Strong arms on child-sized hands look silly.
            m_Growth.Add(t => hand.localScale = Vector3.one * (1 + .17f * Mathf.Clamp(t, 0, 1.2f)));
            Shape(hand, "Palm", m_HandColour, new(.03f, -.076f, .014f, 0, .004f),
                new(.036f, -.062f, .019f), new(.033f, -.036f, .021f),
                new(.024f, -.012f, .021f), new(m_ViewOnly ? .016f : .021f, bareView ? -.004f : .01f, m_ViewOnly ? .016f : .021f));
            m_Thumbs[index] = Shape(hand, "Thumb", m_HandColour, new(.004f, -.095f, .005f, side * .038f, .036f),
                new(.011f, -.089f, .011f, side * .039f, .034f),
                new(.012f, -.067f, .013f, side * .039f, .026f),
                new(.017f, -.045f, .016f, side * .025f, .014f),
                new(.011f, -.022f, .01f, side * .014f, .007f));
            for (var finger = 0; finger < 4; finger++)
            {
                var length = finger switch { 0 => .068f, 1 => .075f, 2 => .066f, _ => .051f };
                var curl = .022f + finger * .003f;
                var digit = Shape(hand, "Finger", m_HandColour,
                    new(.004f, -length, .004f, 0, curl),
                    new(.008f, -length + .005f, .009f, 0, curl - .004f),
                    new(.009f, -length * .55f, .01f, 0, .007f),
                    new(.009f, 0, .012f));
                digit.localPosition = new((1.5f - finger) * side * .017f, -.064f, .002f);
                m_Fingers[index, finger] = digit;
            }
        }

        void BuildLeg(int index, int side, Color pants, NpcAppearance? npc)
        {
            var dressed = npc.HasValue && npc.Value.clothes > NpcAppearance.Outfit.Stripes;
            var leg = m_Legs[index] = Pivot(m_Rig, "Leg", new(.064f * side, .847f, 0));
            Fit(leg, new(side * .024f, 0, 0));
            var knee = m_Knees[index] = Pivot(leg, "Knee", Vector3.down * Segment);
            if (dressed) DressLeg(leg, knee, side, npc.Value.clothes, npc.Value.clothes == NpcAppearance.Outfit.MaxiDress ? m_Skin : pants);
            else Shape(leg, knee, "Cargo trousers", pants,
                new(.045f, -.715f, .047f, maxW: 0.046f, maxD: 0.048f),
                new(.046f, -.684f, .047f, maxW: 0.048f, maxD: 0.05f),
                new(.059f, -.676f, .06f, side * .003f, maxW: 0.061f, maxD: 0.062f),
                new(.061f, -.655f, .061f, maxW: 0.064f, maxD: 0.063f),
                new(.051f, -.638f, .056f, -side * .004f, maxW: 0.056f, maxD: 0.061f),
                new(.056f, -.621f, .059f, side * .004f, maxW: 0.065f, maxD: 0.069f),
                new(.049f, -.56f, .055f, maxW: 0.072f, maxD: 0.08f),
                new(.055f, -.475f, .057f, 0, -.006f, maxW: 0.079f, maxD: 0.084f),
                new(.051f, -.427f, .056f, maxW: 0.068f, maxD: 0.072f),
                new(.052f, -.39f, .058f, 0, .008f, maxW: 0.063f, maxD: 0.069f),
                new(.055f, -.35f, .059f, 0, .005f, maxW: 0.072f, maxD: 0.078f),
                new(.061f, -.285f, .066f, maxW: 0.09f, maxD: 0.096f),
                new(.066f, -.216f, .073f, maxW: 0.101f, maxD: 0.112f),
                new(.073f, -.095f, .082f, maxW: 0.103f, maxD: 0.116f),
                new(.073f, -.008f, .081f, maxW: 0.094f, maxD: 0.106f),
                new(.059f, .049f, .068f, maxW: 0.078f, maxD: 0.086f));
            if (!dressed)
            {
                Shape(knee, "Ankle cuff", pants * .84f, new(.046f, Segment - .725f, .048f), new(.048f, Segment - .69f, .049f));
                var pocket = Pivot(leg, "Cargo pocket", new(side * .053f, -.218f, .044f));
                Fit(pocket, new(side * .023f, 0, .026f));
                pocket.localRotation = Quaternion.Euler(0, side * 43, -side * 4);
                Shape(pocket, "Bellows", pants * .91f, new(.031f, -.094f, .013f), new(.046f, -.082f, .024f),
                    new(.048f, .06f, .026f), new(.043f, .077f, .021f));
                Shape(pocket, "Flap", pants * 1.07f, new(.042f, .033f, .027f), new(.051f, .041f, .032f),
                    new(.052f, .078f, .028f), new(.047f, .084f, .021f));
            }
            var ankle = m_Ankles[index] = Pivot(knee, "Ankle", Vector3.down * Segment);
            var foot = Pivot(ankle, "Trainer", new(0, 2 * Segment - .847f, .027f));
            foot.localRotation = Quaternion.Euler(0, side * 7, 0);
            if (npc.HasValue && npc.Value.shoes != NpcAppearance.Shoes.Trainers)
            {
                BuildShoe(foot, npc.Value.shoes, npc.Value.accent);
                return;
            }
            var white = new Color(.94f, .925f, .89f);
            Shape(foot, "Rubber sole", white * .86f, new(.058f, 0, .116f), new(.064f, .009f, .123f),
                new(.064f, .033f, .123f), new(.062f, .04f, .12f));
            Shape(foot, "Canvas", white, new(.061f, .036f, .119f), new(.059f, .061f, .115f),
                new(.055f, .079f, .095f, 0, -.012f), new(.05f, .117f, .071f, 0, -.028f),
                new(.046f, .145f, .058f, 0, -.033f));
            for (var lace = 0; lace < 3; lace++)
                Oval(foot, "Lace", Color.white, new(0, .088f + lace * .014f, .077f - lace * .015f), new(.077f, .01f, .012f));
        }

        void BuildHead(CharacterLook look, NpcAppearance? npc)
        {
            var covered = npc.HasValue && npc.Value.CoversHair;
            m_Head = Pivot(m_UpperBody, "Head", new(0, 1.579f, 0));
            var eyes = look[Feature.Eyes];
            var cheek = eyes == 0 ? .113f : .102f;
            var face = new Ring[] { new(.019f, -.15f, .029f, 0, .038f),
                new(.044f, -.143f, .058f, 0, .03f), new(.071f, -.124f, .079f, 0, .018f),
                new(cheek * .91f, -.095f, .096f, 0, .01f), new(cheek, -.058f, .108f, 0, .005f),
                new(.11f, -.018f, .111f), new(.109f, .013f, .11f), new(.115f, .056f, .114f),
                new(.114f, .092f, .112f), new(.101f, .126f, .097f),
                new(.073f, .148f, .072f), new(.028f, .162f, .029f) };
            Shape(m_Head, "Face", m_Skin, face);
            var beard = npc.HasValue ? (int)npc.Value.facialHair : look[Feature.FacialHair];
            if (beard > 3)
            {
                BuildFacialHair(face, 1);
                if (beard == (int)NpcAppearance.Beard.Imperial) BuildFacialHair(face, 2);
                FancyBeard((NpcAppearance.Beard)beard);
                beard = 0;
            }
            if (beard == 1 || beard == 3)
                BuildFacialHair(face, 1);
            if (beard >= 2)
                BuildFacialHair(face, beard);
            var eyeHeight = eyes switch { 1 => .027f, 2 => .046f, 3 => .035f, _ => .04f };
            var iris = eyes == 2 ? new Color(.2f, .54f, .68f) : new Color(.29f, .16f, .085f);
            for (var i = 0; i < 2; i++)
            {
                var side = i * 2 - 1;
                Oval(m_Head, "Ear", m_Skin, new(side * .112f, -.028f, -.004f), new(.057f, .078f, .037f), -side * 16);
                Oval(m_Head, "Inner ear", Blush, new(side * .121f, -.029f, .01f), new(.029f, .048f, .012f), -side * 15);
                var eye = m_Eyes[i] = Pivot(m_Head, "Eye", new(side * .043f, .01f, .101f));
                eye.localRotation = Quaternion.Euler(0, side * 16, 0);
                Oval(eye, "Upper lid", Blush * .7f, new(0, .003f, 0), new(.054f, eyeHeight + .005f, .022f));
                Oval(eye, "White", new Color(1, .978f, .945f), new(0, 0, .002f), new(.051f, eyeHeight, .024f));
                Oval(eye, "Iris", iris, new(-side * .004f, .001f, .013f), new(.027f, .027f, .008f));
                Oval(eye, "Pupil", Ink, new(-side * .005f, .001f, .016f), new(.018f, .02f, .005f));
                Oval(eye, "Glint", Color.white, new(-side * .005f + .004f, .006f, .019f), Vector3.one * .005f);
                var lift = eyes == 3 && side == 1 ? .013f : 0;
                var brow = Pivot(m_Head, "Brow", new(.044f * side, .05f + lift, .106f));
                var angle = eyes switch { 1 => 19, 2 => -15, 3 => 11 * side, _ => 2 };
                brow.localRotation = Quaternion.Euler(0, side * 24, side * (angle - 90));
                m_Brows[i] = brow;
                m_BrowPositions[i] = brow.localPosition;
                m_BrowRotations[i] = brow.localRotation;
                Shape(brow, "Arch", Hair, new(.004f, -.033f, .004f), new(.008f, -.029f, .008f),
                    new(.009f, -.009f, .008f, side * .002f), new(.008f, .012f, .007f, side * .003f),
                    new(.005f, .027f, .006f, -side * .001f), new(.001f, .038f, .002f, -side * .011f));
            }

            Shape(m_Head, "Nose", Color.Lerp(m_Skin, Blush, .5f),
                new(.009f, -.044f, .008f, 0, .119f), new(.021f, -.038f, .019f, 0, .123f),
                new(.022f, -.029f, .022f, 0, .124f), new(.016f, -.015f, .018f, 0, .115f),
                new(.011f, .012f, .011f, 0, .106f), new(.013f, .038f, .009f, 0, .105f));
            for (var side = -1; side <= 1; side += 2)
                Oval(m_Head, "Nostril", Blush * .48f, new(side * .014f, -.039f, .137f), new(.011f, .005f, .006f));
            var smile = eyes == 1 ? -.003f : eyes == 2 ? .003f : .012f;
            var mouth = Pivot(m_Head, "Smile", new(0, -.076f, .11f));
            m_Smile = mouth;
            mouth.localRotation = Quaternion.Euler(0, 0, -90);
            Shape(mouth, "Lower lip", Blush, new(.001f, -.042f, .002f, -smile, -.009f),
                new(.006f, -.024f, .006f, .004f, -.002f), new(.008f, 0, .008f, .006f),
                new(.006f, .024f, .006f, .004f, -.002f), new(.001f, .042f, .002f, -smile, -.009f));
            Shape(mouth, "Lip line", new Color(.19f,.095f,.065f), new(.001f, -.048f, .002f, -smile, -.008f),
                new(.002f, -.029f, .003f, -.002f, .002f), new(.002f, 0, .003f, 0, .006f),
                new(.002f, .029f, .003f, -.003f, .002f), new(.001f, .048f, .002f, -smile - .003f, -.008f));
            BuildHair(npc.HasValue ? (int)npc.Value.hair : look[Feature.Hair], covered, npc.HasValue && npc.Value.hat == NpcAppearance.Hat.Headband);
        }

        void BuildHair(int style, bool covered, bool band)
        {
            if (style != 3)
            {
                var scalp = style == (int)NpcAppearance.Hair.Mohawk ? Color.Lerp(m_Skin, Shade(Hair, .5f), .62f) : Hair; // shaved sides
                Oval(m_Head, "Hairline", scalp, new(0, .102f, -.02f), new(.25f, .153f, .232f));
                Oval(m_Head, "Nape", scalp, new(0, .038f, -.059f), new(.227f, .221f, .146f));
                for (var side = -1; side <= 1; side += 2)
                    Oval(m_Head, "Temple", scalp, new(.106f * side, .05f, .008f), new(.034f, .137f, .106f), side * -7);
            }
            if (style > (int)NpcAppearance.Hair.Updo) HippieHair((NpcAppearance.Hair)style, covered, band);
            else if (style > 3) FancyHair((NpcAppearance.Hair)style, covered);
            if (covered) return;
            if (style == 0)
            {
                for (var i = 0; i < 5; i++)
                {
                    var lockRoot = Pivot(m_Head, "Sweep", new(.026f - .012f * i, .11f + .013f * i, .093f - .025f * i));
                    lockRoot.localRotation = Quaternion.Euler(3, 0, 111 - i * 6);
                    Shape(lockRoot, "Lock", Hair * (1 + .065f * (i % 3)), new(.008f, -.062f, .012f),
                        new(.03f, -.036f, .032f), new(.036f, .005f, .04f),
                        new(.024f, .054f, .032f, .006f), new(.014f, .083f, .019f, -.001f),
                        new(.002f, .106f, .003f, -.014f));
                }
            }
            else if (style == 1)
            {
                for (var row = 0; row < 4; row++)
                {
                    var count = 18 - row * 4;
                    for (var i = 0; i < count; i++)
                    {
                        var angle = (i + row * .5f) * 2 * Mathf.PI / count;
                        var radius = .116f - row * row * .01f;
                        var center = new Vector3(Mathf.Cos(angle) * radius, .104f + row * .025f, Mathf.Sin(angle) * radius);
                        Oval(m_Head, "Curl", Hair * (.65f + .08f * (i % 3)), center, Vector3.one * (.05f + .005f * (i % 2)));
                    }
                }
            }
            else if (style == 2)
            {
                Oval(m_Head, "Top knot", Hair, new(0, .164f, -.095f), new(.124f, .113f, .131f));
                Oval(m_Head, "Hair tie", Ink, new(0, .137f, -.081f), new(.119f, .028f, .13f));
            }
        }

        // Drape a thin patch over the same cheek and chin sections used by the face.
        void BuildFacialHair(Ring[] face, int style)
        {
            const int columns = 49, rows = 21;
            var vertices = new Vector3[columns * rows];
            var indices = new List<int>();
            for (var col = 0; col < columns; col++)
            {
                var u = 2f * col / (columns - 1) - 1;
                var t = Mathf.Abs(u);
                float angle, bottom, top;
                if (style == 1)
                {
                    angle = u * .51f;
                    top = -.046f - .016f * t * t - .004f * Mathf.Exp(-80 * t * t);
                    bottom = -.062f - .003f * t + .005f * Mathf.Exp(-45 * t * t);
                }
                else if (style == 2)
                {
                    angle = u * .45f;
                    top = -.094f - .017f * t * t;
                    bottom = -.15f + .037f * Mathf.Pow(t, 4);
                }
                else
                {
                    angle = u * 1.54f;
                    top = -.101f + .006f * Mathf.Exp(-70 * t * t)
                        + .037f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.18f, .57f, t))
                        + .052f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.62f, .93f, t));
                    bottom = -.15f + .052f * t * t + .074f * Mathf.Pow(t, 12);
                }
                for (var row = 0; row < rows; row++)
                {
                    var v = (float)row / (rows - 1);
                    var y = Mathf.Lerp(bottom, top, v);
                    var section = 1;
                    while (face[section].Height < y)
                        section++;
                    var a = face[section - 1];
                    var b = face[section];
                    var blend = Mathf.InverseLerp(a.Height, b.Height, y);
                    var edge = Mathf.Min(1 - t, Mathf.Min(v, 1 - v));
                    var thickness = Mathf.Lerp(.0008f, .004f, Mathf.SmoothStep(0, 1, edge * 6));
                    var width = Mathf.Lerp(a.Width, b.Width, blend) + thickness;
                    var depth = Mathf.Lerp(a.Depth, b.Depth, blend) + thickness;
                    var i = row * columns + col;
                    vertices[i] = new(width * Mathf.Sin(angle), y,
                        Mathf.Lerp(a.Z, b.Z, blend) + depth * Mathf.Cos(angle));
                    if (col > 0 && row > 0)
                        indices.AddRange(new[] { i - columns - 1, i - columns, i, i - columns - 1, i, i - 1 });
                }
            }
            var label = style == 1 ? "Moustache" : style == 2 ? "Goatee" : "Full beard";
            CreatePart(m_Head, label, Color.Lerp(Hair, m_Skin, .1f), vertices, indices);
        }

        // Weights are double biceps, lat spread and archer. Blend through the current
        // position even when the player cycles faster than the transition.
        float UpdateFlex()
        {
            var target = Pose switch
            {
                FlexPose.DoubleBiceps => Vector3.right,
                FlexPose.LatSpread => Vector3.up,
                FlexPose.Archer => Vector3.forward,
                _ => Vector3.zero
            };
            m_PoseWeights = Vector3.MoveTowards(m_PoseWeights, target, Time.unscaledDeltaTime * 3.5f);
            return m_PoseWeights.x + m_PoseWeights.y + m_PoseWeights.z;
        }

        void PoseArm(int i, int side, float flex, Quaternion swing, float walkingBend, float relaxedCurl)
        {
            var biceps = m_PoseWeights.x;
            var lats = m_PoseWeights.y;
            var archer = m_PoseWeights.z;
            var extended = side > 0;
            var raise = 99 * biceps + 40 * lats + (extended ? 124 : 83) * archer;
            var twist = 78 * biceps - 70 * lats + (extended ? 30 : 75) * archer;
            var bend = 92 * biceps + 77 * lats + (extended ? 2 : 105) * archer;
            // Rotate the elbow axis with the shoulder so the forearm curls toward the head or waist.
            m_Arms[i].localRotation = Quaternion.Slerp(swing, Quaternion.identity, flex)
                * Quaternion.AngleAxis(side * raise, Vector3.forward)
                * Quaternion.AngleAxis(side * twist, Vector3.up);
            m_Elbows[i].localRotation = Quaternion.Euler(-walkingBend * (1 - flex) - bend, 0, 0);
            var effort = biceps + .45f * lats + (extended ? .15f : 1) * archer;
            m_Biceps[i].SetBlendShapeWeight(0, effort * Mathf.Lerp(22, 100, m_Physique));
            var curl = flex - (extended ? archer : 0) + relaxedCurl * (1 - flex);
            for (int finger = 0; finger < 4; finger++)
            {
                var digit = m_Fingers[i, finger];
                digit.localRotation = Quaternion.Euler(-92 * curl, 0, 0);
                digit.localScale = new(1, 1 - .42f * curl, 1);
            }
            // The thumb closes over the fist as well.
            float fold = flex - (extended ? archer : 0);
            var thumb = m_Thumbs[i];
            thumb.localRotation = Quaternion.Euler(-16 * fold, 0, -side * 38 * fold);
            var joint = new Vector3(side * .014f, -.022f, .007f);
            thumb.localPosition = joint - thumb.localRotation * joint;
        }

        void LateUpdate()
        {
            FinishSculpting();
            var position = transform.parent.position;
            var delta = position - m_LastPosition;
            delta.y = 0;
            var distance = delta.magnitude;
            m_LastPosition = position;
            if (CyclePose() || AnimateWorkout())
            {
                if (Wearer) Wearer.ResetMotion();
                if (m_Prop) m_Prop.Display(null);
                m_Carry = m_ArmLift = 0;
                m_RaisedArms = 0;
                return;
            }
            var dt = Time.deltaTime;
            if (dt > 0)
            {
                // Smooth network position updates and ignore abrupt relocations.
                var speed = distance > 1.5f ? 0 : Mathf.Min(distance / dt, 12);
                if (m_Npc) AdvanceNpc(delta, distance, speed, dt);
                else
                {
                    FollowPace(speed, Mathf.InverseLerp(.08f, 1.2f, speed), 7, dt);
                    if (distance <= 1.5f) AdvancePlayer(delta, distance, dt);
                }
            }
            var gait = GaitNow;
            var run = gait.Run;
            float landing = Wearer ? Wearer.FollowStride(m_Stride,m_Swing,m_Speed,distance,m_Physique) : 0;
            float airborne = Wearer ? Wearer.AirPose : 0;
            var swing = Mathf.Sin(m_Stride);
            var drop = m_Swing * (1 - airborne) * gait.HipDrop(m_Stride) + .115f*landing;
            // Carry the weight over the standing leg.
            var sway = m_Swing * (1 - airborne) * Mathf.Lerp(.018f, .009f, run) * Mathf.Cos(m_Stride);
            m_Rig.localPosition = m_Rig.localRotation * new Vector3(sway, 0, 0) + Vector3.down * (drop + Sink(dt));
            // Keep the feet planted and let the chest lead the idle motion.
            var time = Time.unscaledTime + m_IdleOffset;
            var breath = Mathf.Sin(time * 1.55f) * (1 - m_Swing);
            var waist = Vector3.up * .89f;
            var lean = Mathf.Lerp(2, 6 + 4 * gait.Sprint, run) * m_Swing * m_Ahead + 9*landing + 4*airborne;
            var flex = UpdateFlex();
            UpdateGesture();
            var turn = 17 * m_PoseWeights.z;
            // The shoulders turn against the hips. The head stays on the road ahead.
            var twist = -swing * m_Swing * Mathf.Lerp(5, 9, run);
            var roll = -Mathf.Cos(m_Stride) * m_Swing * 1.5f;
            var torso = Quaternion.Euler(lean - 4 * flex, twist + turn, roll + 6 * m_PoseWeights.z);
            m_UpperBody.localRotation = torso;
            m_UpperBody.localPosition = waist - torso * waist + Vector3.up * (.0035f * breath);
            var blink = Mathf.Clamp01(Mathf.Abs(Mathf.Repeat(time + .7f, 3.6f) - 1.8f) * 14);
            for (var i = 0; i < 2; i++)
            {
                var side = i * 2 - 1;
                m_Eyes[i].localScale = new(1, Mathf.Max(.07f, blink), 1);
                PoseArm(i, side, flex, SwingArm(side, gait, breath, out var bend), bend,
                    Mathf.Lerp(.14f, .5f, run * m_Swing));

                // Solve the two equal leg segments from the ankle target.
                var foot = gait.Step(m_Stride, side);
                var lift = Mathf.Lerp(foot.Lift * m_Swing, .095f + .032f*side, airborne);
                var back = Mathf.Lerp(foot.Back * m_Swing, side*.105f, airborne);
                var pitch = Mathf.Lerp(foot.Pitch * m_Swing, 14, airborne);
                // Feet stand a little apart, and land closer to the middle on the move.
                var outward = Mathf.Lerp(.053f, Mathf.Lerp(-.012f, -.028f, run), m_Swing) + .053f * flex - side * sway;
                // What the knees don't turn towards a sideways step, the whole leg swings out.
                var legTurn = Mathf.Clamp(m_LegTurn, -MaxLegTurn, MaxLegTurn);
                var aside = (m_LegTurn - legTurn) * Mathf.Deg2Rad;
                outward -= side * back * Mathf.Sin(aside);
                back *= Mathf.Cos(aside);
                var down = 2 * Segment - drop - lift;
                var spread = Quaternion.AngleAxis(legTurn, Vector3.up)
                    * Quaternion.AngleAxis(side * Mathf.Atan2(outward, down) * Mathf.Rad2Deg, Vector3.forward);
                down = Mathf.Sqrt(down * down + outward * outward);
                var length = Mathf.Sqrt(down * down + back * back);
                length = Mathf.Lerp(length, Gait.SoftLength(length, 2 * Segment), m_Swing);
                var halfBend = Mathf.Acos(Mathf.Clamp01(length / (2 * Segment))) * Mathf.Rad2Deg;
                var thigh = Mathf.Atan2(back, down) * Mathf.Rad2Deg - halfBend;
                m_Legs[i].localRotation = spread * Quaternion.Euler(thigh, 0, 0);
                m_Knees[i].localRotation = Quaternion.Euler(2 * halfBend, 0, 0);
                m_Ankles[i].localRotation = Quaternion.Euler(-thigh - 2 * halfBend, 0, 0)
                    * Quaternion.Inverse(spread) * Quaternion.Euler(0, legTurn, 0) * Quaternion.Euler(pitch, 0, 0);
            }
            m_Head.localRotation = Quaternion.Euler(-.55f * breath - lean * .75f,
                Mathf.Sin(time * .72f) * 1.2f - twist * .9f - turn * .6f, -.5f - roll * .8f - 4 * m_PoseWeights.z);
            if (m_Seated) SeatPose();
            if (m_Npc) AnimateLife(dt);
            GestureArm(1);
            ApplyPatrolPose();
            ApplyYoga(dt);
            if (m_Npc) ApplyMood();
            if (m_TacklePhase != Law.TacklePhase.None || m_DivePhase != Law.TacklePhase.None) ApplyTackle();
            if (m_OfficerDown) PoseDownedOfficer();
            if (Wearer)
            {
                DrawPlayerHands();
                Wearer.FilmMoment();
            }
            else if (m_Npc && (NpcItem != null || m_Carry > 0)) CarryInWorld(NpcItem);
        }
    }
}
