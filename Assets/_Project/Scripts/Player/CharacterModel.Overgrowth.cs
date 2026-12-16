using System.Collections.Generic;
using UnityEngine;

namespace ProteinUnderground.Player
{
    public sealed partial class CharacterModel
    {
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

        // Keep the inexpensive original arm for ordinary characters. Build the finer surface
        // once on crossing the cap. Separate renderers avoid switching vertex buffers
        // mid-frame while sharing the same shoulder, elbow and flex animation.
        void RegisterArmDetail(int index,int side,Ring[] contour,bool sleeveless)
        {
            var original=m_Biceps[index];
            SkinnedMeshRenderer detail=null;
            m_Growth.Add(_ =>
            {
                if (m_Overgrowth>0 && !detail)
                {
                    var part=Pivot(original.transform.parent,"Sculpted arm",Vector3.zero);
                    part.gameObject.layer=original.gameObject.layer;
                    detail=part.gameObject.AddComponent<SkinnedMeshRenderer>();
                    detail.rootBone=original.rootBone;
                    detail.bones=original.bones;
                    detail.sharedMesh=SculptArm(contour,side,sleeveless,original.sharedMesh.bindposes);
                    detail.localBounds=original.localBounds;
                    m_Meshes.Add(detail.sharedMesh);
                    Paint(detail,m_Skin);
                    detail.shadowCastingMode=original.shadowCastingMode;
                }
                var desired=m_Overgrowth>0 ? detail : original;
                if (m_Biceps[index]!=desired)
                {
                    desired.SetBlendShapeWeight(0,m_Biceps[index].GetBlendShapeWeight(0));
                    m_Biceps[index].enabled=false;
                    desired.enabled=true;
                    m_Biceps[index]=desired;
                }
                if (m_Overgrowth>0) detail.SetBlendShapeWeight(1,100*m_Overgrowth);
            });
        }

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

        static float Bell(float value,float centre,float spread)
        {
            float t=(value-centre)/spread;
            return Mathf.Exp(-t*t);
        }

        static float Definition(float d,float angle,bool sleeveless)
        {
            float front=Mathf.Cos(angle*Mathf.Deg2Rad);
            float outer=Mathf.Sin(angle*Mathf.Deg2Rad);
            float upper=Mathf.SmoothStep(0,1,(d-(sleeveless?-.025f:.14f))/.035f);
            // Deltoid cap, anterior biceps and posterior triceps with a groove at the side.
            float shoulder=.011f*Bell(d,.014f,.051f)-.005f*Bell(d,.092f,.023f);
            float biceps=.016f*Bell(d,.171f,.052f)*Mathf.Max(0,front);
            float triceps=.012f*Bell(d,.134f,.064f)*Mathf.Max(0,-front);
            float separation=.006f*Bell(d,.17f,.06f)*Bell(front,.2f,.2f);
            // The forearm belly sweeps towards the thumb, narrowing well before the wrist.
            float forearm=.008f*Bell(d,.358f,.066f)*(.56f+.44f*outer)
                -.0035f*Bell(d,.375f,.062f)*Bell(outer,.4f+(d-.34f)*3,.18f);
            return upper*(shoulder+biceps+triceps-separation)+forearm;
        }

        // Hermite interpolation across neighbouring sections rounds off the deltoid
        // and biceps without adding a hard ridge at each original low-poly ring.
        static Vector3 ContourAt(Ring[] rings,int i,float t)
        {
            Vector3 Section(int j)
            {
                Ring r=rings[Mathf.Clamp(j,0,rings.Length-1)];
                return new(r.MaxWidth+.48f*(r.MaxWidth-r.Width),
                    r.MaxDepth+.48f*(r.MaxDepth-r.Depth),r.Z);
            }
            Vector3 a=Section(i-1),b=Section(i),c=Section(i+1),d=Section(i+2);
            return b+.5f*t*(c-a+t*(2*a-5*b+4*c-d+t*(3*(b-c)+d-a)));
        }

        static Mesh SculptArm(Ring[] contour,int side,bool sleeveless,Matrix4x4[] bindposes)
        {
            const int sides=144;
            var rows=new List<(int segment,float blend)>();
            for(int r=0;r<contour.Length-1;r++)
            {
                int n=Mathf.CeilToInt((contour[r+1].Height-contour[r].Height)/.004f);
                for(int j=0;j<n;j++) rows.Add((r,j/(float)n));
            }
            rows.Add((contour.Length-2,1));
            int count=rows.Count*sides;
            var natural=new Vector3[count];
            var grown=new Vector3[count];
            var flexed=new Vector3[count];
            var weights=new BoneWeight[count];
            var indices=new List<int>(count*6);
            var vessels=new List<Vessel>(VeinPaths.Length);
            for(int r=0;r<rows.Count;r++)
            {
                var (segment,t)=rows[r];
                Ring a=contour[segment], b=contour[segment+1];
                float y=Mathf.Lerp(a.Height,b.Height,t);
                float d=-y;
                float rise=Mathf.Lerp(a.Rise,b.Rise,t);
                float w=Mathf.Lerp(a.MaxWidth,b.MaxWidth,t), h=Mathf.Lerp(a.MaxDepth,b.MaxDepth,t);
                var section=ContourAt(contour,segment,t);
                // Tuck the deltoid inside the short sleeve, with room for its seam.
                float clearance=sleeveless ? 0 : .006f*Bell(d,.016f,.076f);
                float x0=Mathf.Lerp(a.X,b.X,t), z0=Mathf.Lerp(a.Z,b.Z,t);
                float lower=Mathf.InverseLerp(.05f,-.05f,y+bindposes[1].m13);
                SampleVessels(d,side,sleeveless,vessels);
                for(int j=0;j<sides;j++)
                {
                    int i=r*sides+j;
                    float theta=j*2*Mathf.PI/sides;
                    float x=Mathf.Cos(theta), z=Mathf.Sin(theta);
                    float angle=Mathf.Atan2(side*x,z)*Mathf.Rad2Deg;
                    float relief=Definition(d,angle,sleeveless)+VeinRelief(vessels,angle,section.x)-clearance;
                    natural[i]=new(x0+x*w,y+rise,z0+z*h);
                    grown[i]=new(x0+x*(section.x+relief),y+1.48f*rise,section.z+z*(section.y+relief));
                    float peak=.021f*Bell(d,.168f,.052f)*Mathf.SmoothStep(0,1,(d-(sleeveless ? .088f : .137f))/.04f);
                    flexed[i]=natural[i]+Vector3.forward*(peak*Mathf.Max(0,z));
                    weights[i]=new BoneWeight{boneIndex0=0,weight0=1-lower,boneIndex1=1,weight1=lower};
                    if(r==0) continue;
                    int next=r*sides+(j+1)%sides;
                    indices.Add(i-sides); indices.Add(i); indices.Add(next);
                    indices.Add(i-sides); indices.Add(next); indices.Add(next-sides);
                }
            }
            int top=count-sides;
            for(int i=1;i<sides-1;i++)
            {
                indices.Add(0); indices.Add(i); indices.Add(i+1);
                indices.Add(top); indices.Add(top+i+1); indices.Add(top+i);
            }
            var mesh=new Mesh { name="Sculpted arm", vertices=natural, triangles=indices.ToArray(),
                bindposes=bindposes, boneWeights=weights };
            mesh.RecalculateNormals();
            var normals=mesh.normals;
            void ShapeDelta(string name,Vector3[] target)
            {
                mesh.vertices=target;
                mesh.RecalculateNormals();
                var delta=mesh.normals;
                for(int i=0;i<count;i++)
                {
                    target[i]-=natural[i];
                    delta[i]-=normals[i];
                }
                mesh.AddBlendShapeFrame(name,100,target,delta,null);
            }
            ShapeDelta("Flex",flexed);
            ShapeDelta("Overgrowth",grown);
            mesh.vertices=natural;
            mesh.normals=normals;
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
