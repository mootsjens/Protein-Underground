using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace ProteinUnderground.Player
{
    // From Toned upwards the simple arms and shirt make way for sculpted ones, with real muscles under the skin.
    // Everybody shares the same few meshes. Only the weights differ: how far they've grown, how juiced and how flexed they are.
    public sealed partial class CharacterModel
    {
        const float SculptFrom = .5f, PrepareFrom = .3f;
        const int FlexShape = 0, OvergrowthShape = 1, GrowShape = 2;
        static readonly Dictionary<string, Mesh> s_SculptedMeshes = new();
        static readonly Dictionary<string, Task<Muscled>> s_Sculpting = new();
        bool m_AwaitingSculpt;

        bool Sculpted => m_Physique - m_Thinness >= SculptFrom;

        /// <summary>Swap <paramref name="simple"/> for a sculpted version once this character is strong enough.</summary>
        void RegisterSculpt(Renderer simple, string label, Color colour, Transform[] bones, Func<Muscled> build, Action<SkinnedMeshRenderer> changed = null)
        {
            SkinnedMeshRenderer detail = null;
            bool firstPerson = m_ConstructingBody;
            m_Growth.Add(_ =>
            {
                if (!detail && m_Physique - m_Thinness >= PrepareFrom && !FindSculpt(label, build, out Mesh _)) m_AwaitingSculpt |= Sculpted;
                if (Sculpted && !detail && FindSculpt(label, build, out var mesh))
                {
                    var part = Pivot(simple.transform.parent, label, Vector3.zero);
                    part.gameObject.layer = simple.gameObject.layer;
                    detail = part.gameObject.AddComponent<SkinnedMeshRenderer>();
                    detail.rootBone = bones[0];
                    detail.bones = bones;
                    detail.sharedMesh = mesh;
                    detail.localBounds = new Bounds(bones.Length > 1 ? bones[1].localPosition :
                        bones[0] == m_UpperBody ? Vector3.up * 1.12f : Vector3.zero, Vector3.one * .96f);
                    bool constructing = m_ConstructingBody;
                    m_ConstructingBody = firstPerson;
                    Shade(detail, colour);
                    m_ConstructingBody = constructing;
                    detail.shadowCastingMode = simple.shadowCastingMode;
                    // Grown while lying on the road: it belongs to the fall as much as the part it replaces.
                    if (m_Parts.Contains(simple)) m_Parts.Add(detail);
                    if (m_InTheWay.Contains(simple)) m_InTheWay.Add(detail);
                }
                if (!detail) return;
                if (detail.enabled != Sculpted || simple.enabled == Sculpted)
                {
                    detail.enabled = Sculpted;
                    simple.enabled = !Sculpted;
                    changed?.Invoke(Sculpted ? detail : null);
                }
                // The first definition is faint, so nobody turns into a statue the moment they reach Toned.
                DeepenShade(detail, colour, Mathf.Lerp(.3f, 1, Mathf.InverseLerp(SculptFrom, .85f, m_Physique - m_Thinness)));
                detail.SetBlendShapeWeight(GrowShape, 100 * Mathf.Clamp01(m_Physique - m_Thinness));
                detail.SetBlendShapeWeight(OvergrowthShape, 100 * m_Overgrowth);
            });
        }

        // The modelling happens on another thread, from well before somebody is strong enough. If it isn't done in time they
        // keep the simple shape a moment longer, because a pause would be more noticeable.
        static bool FindSculpt(string label, Func<Muscled> build, out Mesh mesh)
        {
            if (s_SculptedMeshes.TryGetValue(label, out mesh) && mesh) return true;
            if (!Application.isPlaying)
            {
                s_SculptedMeshes[label] = mesh = SculptMesh(build());
                return true;
            }
            if (!s_Sculpting.TryGetValue(label, out var work)) s_Sculpting[label] = work = Task.Run(build);
            if (!work.IsCompleted) return false;
            s_Sculpting.Remove(label);
            s_SculptedMeshes[label] = mesh = SculptMesh(work.Result);
            return true;
        }

        void FinishSculpting()
        {
            if (!m_AwaitingSculpt) return;
            m_AwaitingSculpt = false;
            ApplyGrowth();
        }

        void SculptArm(int index, int side, Ring[] contour, bool sleeveless, Color? cloth)
        {
            float soft = cloth.HasValue ? HeavyCloth : 0;
            var simple = m_Biceps[index];
            RegisterSculpt(simple, $"Sculpted arm {side} {sleeveless} {m_ViewOnly} {cloth.HasValue}", cloth ?? m_Skin, simple.bones,
                () => ModelMuscles(contour, Muscles(side, 0, 0, soft), Muscles(side, 1, 0, soft), Muscles(side, 0, 1, soft),
                    Limb(side, sleeveless, cloth.HasValue)),
                detail =>
                {
                    var now = detail ? detail : simple;
                    now.SetBlendShapeWeight(FlexShape, m_Biceps[index].GetBlendShapeWeight(FlexShape));
                    m_Biceps[index] = now;
                });
        }

        const float HeavyCloth = .02f;

        static SculptPlan Limb(int side, bool sleeveless, bool cloth) => new()
        {
            Top = -.02f, Reach = .17f, Joint = new Vector3(0, -.279f, -.027f), Side = side,
            Veins = !cloth, Cloth = cloth, Skin = cloth ? .006f : 0, Sleeveless = sleeveless
        };

        void SculptSleeve(Transform arm, int side, Transform sleeve, Renderer trim, Ring[] contour)
        {
            const float soft = .008f;
            RegisterSculpt(sleeve.GetComponent<Renderer>(), $"Sculpted sleeve {side}", m_SleeveColor, new[] { arm },
                () => ModelMuscles(contour, Muscles(side, 0, 0, soft), Muscles(side, 1, 0, soft), Muscles(side, 0, 1, soft),
                    new SculptPlan { Top = -.02f, Reach = .18f, Side = side, Skin = .005f, Cloth = true, Hem = .018f }),
                detail => trim.enabled = !detail);
        }

        void SculptShirt(Transform shirt, Color colour, List<Renderer> stripes, bool heavy)
        {
            RegisterSculpt(shirt.GetComponent<Renderer>(), $"Sculpted shirt {stripes.Count > 0} {heavy}", colour, new[] { m_UpperBody },
                () => ModelMuscles(Torso, TorsoMuscles(0, heavy), TorsoMuscles(1, heavy), null,
                    new SculptPlan { Top = 1.25f, Reach = .36f, Side = 1, Skin = heavy ? .006f : .003f, Cloth = true, Collar = 1.325f, Striped = stripes.Count > 0 }),
                detail => { foreach (var stripe in stripes) stripe.enabled = !detail; });
        }

        // Stripe edges follow the same angular samples as the shirt, even where
        // the chest projects further than the centre seam.
        void FitStripe(Transform torso,Transform stripe)
        {
            var shirt=torso.GetComponent<MeshFilter>().sharedMesh;
            var band=stripe.GetComponent<MeshFilter>().sharedMesh;
            var surface=new List<Vector3>(shirt.vertexCount);
            var edge=new List<Vector3>(band.vertexCount);
            int sides=band.vertexCount/2;
            m_Growth.Add(_ =>
            {
                if (m_Overgrowth<=0) return;
                shirt.GetVertices(surface);
                band.GetVertices(edge);
                for(int i=0;i<edge.Count;i++)
                {
                    float y=edge[i].y;
                    int j=i%sides;
                    while(j+sides<surface.Count-sides && surface[j+sides].y<y) j+=sides;
                    Vector3 a=surface[j],b=surface[j+sides];
                    var p=Vector3.Lerp(a,b,Mathf.InverseLerp(a.y,b.y,y));
                    edge[i]=new(p.x*1.025f,y,p.z*1.025f);
                }
                band.SetVertices(edge);
                band.RecalculateNormals();
                band.RecalculateBounds();
            });
        }

        // ------------------------------------------------------------------ anatomy

        /// <summary>An arm hanging at the side, front towards +Z. <paramref name="over"/> is how far past natural it is.</summary>
        static Sculpt Muscles(int side, float over, float flex, float soft = 0)
        {
            float big = 1 + .33f * over;
            Vector3 At(float x, float y, float z) => new(x * side, y, z);
            Vector3 Size(float x, float y, float z) => new(x * big, y * (1 + .04f * over), z * big);
            Quaternion Lean(float x, float y, float z) => Quaternion.Euler(x, y * side, z * side);
            float bone = 1 + .16f * over;
            var elbow = At(0, -.279f, -.027f);
            return new Sculpt()
                .Limb(At(0, -.03f, 0), elbow, .05f * bone, .036f * bone, 0)
                .Limb(elbow, At(.012f, -.4f, .003f), .036f * bone, .033f * bone, .02f)
                .Limb(At(.012f, -.4f, .003f), At(.022f, -.512f, .02f), .033f * bone, .0248f, .02f)
                // Triceps: the long head behind and the lateral head outside, over one flat tendon.
                .Belly(At(-.014f, -.135f, -.038f), Size(.040f, .098f, .040f), .014f + soft, Lean(4, 0, 0))
                .Belly(At(.030f, -.128f, -.034f), Size(.034f, .078f, .038f), .009f + soft, Lean(4, 0, 6))
                // Biceps, peaking when the elbow bends, and the brachialis squeezed out underneath.
                .Belly(At(.034f, -.198f, .002f), Size(.024f, .058f, .028f), .010f + soft)
                .Belly(At(.004f, -.166f + .010f * flex, .036f + .013f * flex),
                    Size(.044f + .003f * flex, .083f - .018f * flex, .041f + .013f * flex), .008f + soft, Lean(-4, 0, 0))
                // Three heads of the shoulder, running together into one point halfway down the arm.
                .Belly(At(.004f, -.030f, -.034f), Size(.056f, .078f, .047f), .010f + soft, Lean(-12, 0, 10))
                .Belly(At(.002f, -.030f, .036f), Size(.057f, .082f, .047f), .010f + soft, Lean(12, 0, 10))
                .Belly(At(.030f, -.036f, .001f), Size(.056f, .096f, .050f), .009f + soft, Lean(0, 0, 9))
                // Forearm: a thick belly below the elbow that is all tendon by the wrist.
                .Belly(At(-.016f, -.345f, .004f), Size(.036f, .088f, .040f), .012f + soft, Lean(-8, 0, 4))
                .Belly(At(.020f, -.350f, -.026f), Size(.032f, .090f, .032f), .010f + soft, Lean(-14, 0, 4))
                .Belly(At(.036f, -.315f, .004f), Size(.027f, .092f, .031f), .008f + soft, Lean(-7, 0, -5));
        }

        static Sculpt TorsoMuscles(float over, bool heavy)
        {
            float big = 1 + .17f * over, wide = 1 + .19f * over;
            var body = new Sculpt()
                .Belly(new(0, .90f, 0), new(.158f + .014f * over, .17f, .108f + .008f * over), 0)
                .Belly(new(0, 1.16f, -.006f), new(.168f * wide, .215f, .112f * big), .05f)
                // The collarbones keep the top of the chest full, up to the neck.
                .Belly(new(0, 1.288f, .012f), new(.19f * wide, .072f, .094f * big), .045f);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 At(float x, float y, float z) => new(x * side * wide, y, z * big);
                Vector3 Size(float x, float y, float z) => new Vector3(x, y, z) * big;
                body.Belly(At(.128f, 1.155f, -.036f), Size(.075f, .155f, .068f), .03f, Quaternion.Euler(0, 0, -17 * side))
                    // Trapezius from the neck to the shoulder, and the shoulder blades.
                    .Limb(At(.03f, 1.43f, -.024f), At(.185f, 1.318f, -.014f), .043f * big, .054f * big, .035f)
                    .Belly(At(.078f, 1.225f, -.074f), Size(.074f, .092f, .046f), .02f, Quaternion.Euler(0, 0, 12 * side))
                    .Belly(At(.086f, 1.236f, .062f), Size(.104f, .068f, .059f), heavy ? .035f : .022f, Quaternion.Euler(-14, 15 * side, 10 * side));
                for (int row = 0; row < 4 && !heavy; row++)
                    body.Belly(new((.034f + .001f * row) * side, 1.118f - .057f * row, (.0935f - .002f * row) * big),
                        new(.036f, .030f, .019f), .014f, Quaternion.Euler(0, 14 * side, 0));
                body.Belly(new(.112f * side * wide, 1.0f, .034f), new(.036f, .09f, .055f), .024f, Quaternion.Euler(0, 0, -8 * side));
            }
            return body.Crease(new(0, 1.30f, -.137f * big), new(0, .95f, -.118f * big), .014f, .03f)
                .Crease(new(0, 1.27f, .137f * big), new(0, 1.20f, .137f * big), .006f, .02f);
        }

        // ------------------------------------------------------------------ skin

        static readonly float[] k_Stripes = { .95f, 1.05f, 1.15f, 1.25f };
        static bool Striped(float y) => Array.Exists(k_Stripes, from => y > from - .001f && y < from + .033f);

        struct SculptPlan
        {
            /// <summary>Above this height the skin closes over the top like a dome.</summary>
            public float Top;
            /// <summary>No muscle comes further out than this.</summary>
            public float Reach;
            public float Skin, Hem;
            public Vector3? Joint;
            public int Side;
            public bool Veins, Sleeveless, Cloth, Striped;
            /// <summary>From this height the cloth pulls in towards the collar.</summary>
            public float Collar;
        }

        /// <summary>
        /// Every point of the simple shape finds the sculpted skin straight out from the middle of the limb, so thin and strong
        /// bodies are the same mesh and can grow into each other.
        /// </summary>
        static Muscled ModelMuscles(Ring[] contour, Sculpt strong, Sculpt juiced, Sculpt flexed, SculptPlan plan)
        {
            const int sides = Muscled.Sides;
            var rows = new List<(int segment, float blend)>();
            for (int r = 0; r < contour.Length - 1; r++)
            {
                int n = Mathf.Max(1, Mathf.CeilToInt((contour[r+1].Height - contour[r].Height) / (plan.Joint.HasValue ? .0055f : .0075f)));
                for (int j = 0; j < n; j++) rows.Add((r, j / (float)n));
            }
            rows.Add((contour.Length - 2, 1));
            int count = rows.Count * sides;
            var thin = new Vector3[count];
            var grown = new Vector3[count];
            var over = new Vector3[count];
            var flex = new Vector3[count];
            var shade = new Vector2[count];
            var weights = new BoneWeight[count];
            var indices = new List<int>(count * 6);
            Parallel.For(0, rows.Count, r =>
            {
                var (segment, t) = rows[r];
                Ring a = contour[segment], b = contour[segment + 1];
                float y = Mathf.Lerp(a.Height, b.Height, t), full = y + Mathf.Lerp(a.Rise, b.Rise, t);
                float w = Mathf.Lerp(a.MaxWidth, b.MaxWidth, t), h = Mathf.Lerp(a.MaxDepth, b.MaxDepth, t);
                float x0 = Mathf.Lerp(a.X, b.X, t), z0 = Mathf.Lerp(a.Z, b.Z, t);
                float lower = plan.Joint is { } joint ? Mathf.InverseLerp(.05f, -.05f, y - joint.y) : 0;
                var middle = new Vector3(x0, Mathf.Min(full, plan.Top), z0);
                float collar = plan.Collar > 0 ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(plan.Collar, contour[^2].Height + contour[^2].Rise, full)) : 0;
                float hem = plan.Hem > 0 ? Mathf.InverseLerp(plan.Hem, 0, y - contour[0].Height) : 0;
                float skin = plan.Skin + .0022f * Mathf.Clamp01(hem * 4);
                var vessels = new List<Vessel>(VeinPaths.Length);
                if (plan.Veins) SampleVessels(-y, plan.Side, plan.Sleeveless, vessels);
                for (int j = 0; j < sides; j++)
                {
                    int i = r * sides + j;
                    float theta = j * 2 * Mathf.PI / sides;
                    float x = Mathf.Cos(theta), z = Mathf.Sin(theta);
                    var ring = new Vector3(x0 + x * w, full, z0 + z * h);
                    var way = (ring - middle).normalized;
                    thin[i] = new Vector3(x0 + x * Mathf.Lerp(a.Width, b.Width, t), y, z0 + z * Mathf.Lerp(a.Depth, b.Depth, t));
                    float vein = plan.Veins ? VeinRelief(vessels, Mathf.Atan2(plan.Side * x, z) * Mathf.Rad2Deg, w) : 0;
                    grown[i] = strong.Surface(middle, way, plan.Reach, skin);
                    shade[i] = Sculpt.Shade(strong.Openness(grown[i], strong.Normal(grown[i]), plan.Cloth ? .05f : .034f) * (hem > 0 ? .8f : 1),
                        !plan.Cloth ? Sculpt.Paint.Skin : plan.Striped && Striped(y) ? Sculpt.Paint.Stripe : Sculpt.Paint.Cloth);
                    flex[i] = flexed != null ? flexed.Surface(middle, way, plan.Reach, skin) - grown[i] : Vector3.zero;
                    over[i] = juiced.Surface(middle, way, plan.Reach * 1.2f, skin) + way * (.8f * vein);
                    grown[i] += way * (.3f * vein);
                    if (collar > 0)
                    {
                        grown[i] = Vector3.Lerp(grown[i], ring, collar);
                        over[i] = Vector3.Lerp(over[i], ring + .48f * (ring - thin[i]), collar);
                    }
                    weights[i] = new BoneWeight { boneIndex0 = 0, weight0 = 1 - lower, boneIndex1 = plan.Joint.HasValue ? 1 : 0, weight1 = lower };
                }
            });
            for (int i = sides; i < count; i++)
            {
                int next = i - i % sides + (i + 1) % sides;
                indices.Add(i - sides); indices.Add(i); indices.Add(next);
                indices.Add(i - sides); indices.Add(next); indices.Add(next - sides);
            }
            int top = count - sides;
            for (int i = 1; i < sides - 1; i++)
            {
                indices.Add(0); indices.Add(i); indices.Add(i + 1);
                indices.Add(top); indices.Add(top + i + 1); indices.Add(top + i);
            }

            return new Muscled { Thin = thin, Grown = grown, Over = over, Flex = flex, Shading = shade, Weights = weights, Triangles = indices.ToArray(), Joint = plan.Joint };
        }

        sealed class Muscled
        {
            public const int Sides = 72;
            public Vector3[] Thin, Grown, Over, Flex;
            public Vector2[] Shading;
            public BoneWeight[] Weights;
            public int[] Triangles;
            public Vector3? Joint;
        }

        static Mesh SculptMesh(Muscled body)
        {
            var (thin, grown, over, flex) = (body.Thin, body.Grown, body.Over, body.Flex);
            int count = thin.Length;
            var mesh = new Mesh { name = "Sculpted muscles", hideFlags = HideFlags.HideAndDontSave, vertices = thin, triangles = body.Triangles,
                uv = body.Shading, boneWeights = body.Weights };
            mesh.bindposes = body.Joint is { } hinge
                ? new[] { Matrix4x4.identity, Matrix4x4.Translate(-hinge) } : new[] { Matrix4x4.identity };
            Vector3[] NormalsOf(Vector3[] shape)
            {
                mesh.vertices = shape;
                mesh.RecalculateNormals();
                return mesh.normals;
            }
            Vector3[] Less(Vector3[] one, Vector3[] other)
            {
                var delta = new Vector3[count];
                for (int i = 0; i < count; i++) delta[i] = one[i] - other[i];
                return delta;
            }
            // Flex and overgrowth are added on top of a fully grown body.
            var bent = new Vector3[count];
            for (int i = 0; i < count; i++) bent[i] = grown[i] + flex[i];
            var normal = NormalsOf(grown);
            var bentNormal = NormalsOf(bent);
            var overNormal = NormalsOf(over);
            var thinNormal = NormalsOf(thin);
            mesh.AddBlendShapeFrame("Flex", 100, flex, Less(bentNormal, normal), null);
            mesh.AddBlendShapeFrame("Overgrowth", 100, Less(over, grown), Less(overNormal, normal), null);
            mesh.AddBlendShapeFrame("Grow", 100, Less(grown, thin), Less(normal, thinNormal), null);
            mesh.vertices = thin;
            mesh.normals = thinNormal;
            mesh.RecalculateBounds();
            return mesh;
        }

        // ------------------------------------------------------------------ veins

        // Coordinates follow the skin around the arm, measured from the anterior centreline
        // towards the thumb side. Positive distance down the arm is measured from the shoulder.
        // Branches meet a trunk at a shared landmark and narrow towards their distal ends.
        static readonly Vector2[][] VeinPaths =
        {
            new Vector2[] {new(.034f,12),new(.085f,21),new(.124f,24),new(.171f,33),new(.214f,31),
                new(.248f,39),new(.279f,52),new(.323f,45),new(.362f,42),new(.414f,55),new(.463f,48),new(.512f,61)},
            new Vector2[] {new(.075f,-29),new(.111f,-42),new(.15f,-48),new(.186f,-46),new(.231f,-56),new(.276f,-63),
                new(.315f,-55),new(.369f,-42),new(.423f,-46),new(.49f,-67)},
            new Vector2[] {new(.248f,-60),new(.277f,-21),new(.294f,11),new(.314f,27),new(.323f,45)},
            new Vector2[] {new(.294f,11),new(.332f,14),new(.378f,3),new(.416f,8),new(.463f,-12),new(.501f,-18)},
            new Vector2[] {new(.171f,33),new(.187f,49),new(.204f,56),new(.236f,76)},
            new Vector2[] {new(.15f,-48),new(.172f,-65),new(.189f,-71),new(.216f,-92)},
            new Vector2[] {new(.362f,42),new(.385f,66),new(.422f,78),new(.478f,111)},
            new Vector2[] {new(.378f,3),new(.405f,-17),new(.436f,-22),new(.455f,-31)},
            new Vector2[] {new(.085f,21),new(.092f,40),new(.095f,56),new(.115f,74)},
            new Vector2[] {new(.315f,-55),new(.345f,-71),new(.391f,-80),new(.414f,-92),new(.467f,-104)}
        };

        readonly struct Vessel
        {
            public readonly float angle, radius;
            public Vessel(float angle,float radius) { this.angle=angle; this.radius=radius; }
        }

        static void SampleVessels(float d,int side,bool sleeveless,List<Vessel> row)
        {
            row.Clear();
            // The sleeve covers the deltoid. Blend into the skin before reaching its hem.
            float exposed=Mathf.SmoothStep(0,1,(d-(sleeveless ? .034f : .142f))/.022f);
            if (exposed<=0) return;
            for(int k=0;k<VeinPaths.Length;k++)
            {
                var path=VeinPaths[k];
                int last=path.Length-1;
                if (d<path[0].x || d>path[last].x) continue;
                int j=1;
                while (d>path[j].x) j++;
                float t=Mathf.InverseLerp(path[j-1].x,path[j].x,d);
                float a=path[Mathf.Max(0,j-2)].y, b=path[j-1].y;
                float c=path[j].y, e=path[Mathf.Min(last,j+1)].y;
                float angle=b+.5f*t*(c-a+t*(2*a-5*b+4*c-e+t*(3*(b-c)+e-a)));
                // Slight left/right differences share the same warp at each junction.
                angle+=side*(4*Mathf.Sin(d*43)+2*Mathf.Sin(d*81));
                bool trunk=k<2;
                float taper=Mathf.SmoothStep(0,1,(path[last].x-d)/(k==2 ? .005f : .038f))
                    * Mathf.SmoothStep(0,1,(d-path[0].x)/(trunk ? .03f : .006f));
                float calibre=trunk ? .0076f : k<4 ? .0055f : .0045f;
                float pulse=1+.08f*Mathf.Sin(103*d+k);
                row.Add(new Vessel(angle,calibre*exposed*taper*pulse));
            }
        }

        static float VeinRelief(List<Vessel> row,float angle,float radius)
        {
            float height=0;
            foreach(var v in row)
            {
                float distance=Mathf.Abs(Mathf.DeltaAngle(angle,v.angle))*Mathf.Deg2Rad*radius;
                float width=.003f+v.radius;
                if (distance>=width) continue;
                // Round ridge, tangent to skin at both edges. At a fork the two ridges merge.
                float u=distance/width;
                height=Mathf.Max(height,.64f*v.radius*(1-u*u)*(1-u*u));
            }
            return height;
        }
    }
}
