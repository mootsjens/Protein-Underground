using UnityEngine;
using Style = ProteinUnderground.World.NpcAppearance;

namespace ProteinUnderground.Player
{
    public sealed partial class CharacterModel
    {
        bool m_Seated;
        bool m_Npc;
        float m_IdleOffset;
        Mesh m_OvalMesh;

        internal Transform ReplyTo { get; set; }
        /// <summary>What an NPC holds in their right hand (<see cref="HandProp"/>), or null.</summary>
        internal string NpcItem { get; set; }
        internal Vector3 NpcFacing => m_Rig.forward;

        Renderer[] m_BySize;
        float[] m_Sizes;
        int m_Undrawn, m_SortedAt;

        internal Vector3 Feet => m_Rig.position;

        /// <summary>Parts smaller than this (metres) aren't drawn, nor their shadows: 0 draws everything, infinity nothing.</summary>
        internal float SmallestPart
        {
            set
            {
                if (value <= 0f && m_Undrawn == 0) return;
                // People grow and pick things up, so look again if that happened while they were in full view.
                if (m_Undrawn == 0 && (m_BySize == null || m_SortedAt != transform.hierarchyCount)) SortParts();
                while (m_Undrawn < m_BySize.Length && m_Sizes[m_Undrawn] < value) Draw(m_Undrawn++, false);
                while (m_Undrawn > 0 && m_Sizes[m_Undrawn - 1] >= value) Draw(--m_Undrawn, true);
            }
        }

        void Draw(int part, bool drawn)
        {
            if (m_BySize[part]) m_BySize[part].forceRenderingOff = !drawn;
        }

        void SortParts()
        {
            m_SortedAt = transform.hierarchyCount;
            m_BySize = System.Array.FindAll(GetComponentsInChildren<Renderer>(true), part => !part.forceRenderingOff);
            // Not the world bounds: a part that isn't active yet, like a fist, has none.
            m_Sizes = System.Array.ConvertAll(m_BySize, part => Vector3.Scale(part.localBounds.size, part.transform.lossyScale).magnitude);
            // An eye goes as a whole: without the pupils they'd stare at you with blank white eyes.
            foreach (var eye in m_Eyes)
            {
                var whole = 0f;
                for (var i = 0; i < m_BySize.Length; i++)
                    if (eye && m_BySize[i].transform.IsChildOf(eye)) whole = Mathf.Max(whole, m_Sizes[i]);
                for (var i = 0; i < m_BySize.Length; i++)
                    if (eye && m_BySize[i].transform.IsChildOf(eye)) m_Sizes[i] = whole;
            }
            System.Array.Sort(m_Sizes, m_BySize);
        }

        void AdvanceNpc(Vector3 delta, float distance, float speed, float dt)
        {
            if (Bench || Chat || ReplyTo)
            {
                var look = Bench ? SeatFacing : Vector3.ProjectOnPlane((ReplyTo ? ReplyTo : Chat).position-transform.position,Vector3.up);
                if (look.sqrMagnitude > .001f)
                    m_Rig.rotation = Quaternion.RotateTowards(m_Rig.rotation,Quaternion.LookRotation(look),dt*360);
                m_Stride = m_Swing = m_Speed = 0;
                return;
            }
            if (distance > 1.5f || m_Seated)
            {
                m_Stride = m_Swing = m_Speed = 0;
                m_Rig.localRotation = Quaternion.identity;
                return;
            }
            FollowPace(speed, Mathf.InverseLerp(.04f,.8f,speed / StrideScale), 8, dt);
            m_Stride = m_Swing == 0 ? 0 : GaitNow.Advance(m_Stride, distance / StrideScale);

            // Navigation can turn more slowly than it steers, particularly on a reversal.
            // Face the actual path without changing the networked root or its interaction direction.
            if (distance > .001f || m_Swing == 0)
            {
                var facing = m_Swing == 0 ? transform.rotation : Quaternion.LookRotation(delta);
                m_Rig.rotation = Quaternion.RotateTowards(m_Rig.rotation, facing, 720 * dt);
            }
        }

        // Many small parts share one low-poly sphere. No primitive colliders on the NPC rig.
        Transform NpcOval(Transform parent, string label, Color colour, Vector3 position, Vector3 size, float tilt)
        {
            if (!m_OvalMesh)
            {
                const int sides = 14, rows = 10;
                var normals = new Vector3[(rows + 1) * sides];
                var vertices = new Vector3[normals.Length];
                var triangles = new int[rows * sides * 6];
                int next = 0;
                for (int j = 0; j <= rows; j++)
                for (int i = 0; i < sides; i++)
                {
                    int k = j*sides+i;
                    normals[k] = Quaternion.Euler(90-180f*j/rows,360f*i/sides,0)*Vector3.forward;
                    vertices[k] = normals[k]*.5f;
                    if (j == rows) continue;
                    int b = j*sides+(i+1)%sides;
                    triangles[next++]=k; triangles[next++]=b; triangles[next++]=k+sides;
                    triangles[next++]=b; triangles[next++]=b+sides; triangles[next++]=k+sides;
                }
                m_OvalMesh = new Mesh { name="NPC details", vertices=vertices, normals=normals, triangles=triangles };
                m_Meshes.Add(m_OvalMesh);
            }
            var part = Pivot(parent,label,position);
            part.localRotation = Quaternion.Euler(0,0,tilt);
            part.localScale = size;
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = m_OvalMesh;
            Paint(part.gameObject.AddComponent<MeshRenderer>(),colour);
            return part;
        }

        internal void SetSeated(bool seated)
        {
            m_Seated = seated;
            if (!Application.isPlaying) LateUpdate();
        }

        void SeatPose()
        {
            m_Rig.localPosition = new Vector3(0, -.31f, -.045f);
            for (int i = 0; i < 2; i++)
            {
                float side = 2*i-1;
                m_Legs[i].localRotation = Quaternion.Euler(-80,side*7,0);
                m_Knees[i].localRotation = Quaternion.Euler(80,0,0);
                m_Ankles[i].localRotation = Quaternion.identity;
                m_Arms[i].localRotation = Quaternion.Euler(-18,0,side*10);
                m_Elbows[i].localRotation = Quaternion.Euler(-62,0,0);
            }
        }

        void DressNpc(Style style)
        {
            // Stagger breathing and blinking across a group without touching gameplay RNG.
            m_IdleOffset = Mathf.Repeat(transform.parent.GetSiblingIndex()*1.37f + style.Look.Code*.13f, 13);
            var gold = Gold;
            DressUp(style);
            if (style.hat == Style.Hat.Headband)
                Shape(m_Head,"Headband",style.shirt,
                    new(.128f,.07f,.127f),new(.136f,.074f,.136f),new(.135f,.1f,.135f),new(.126f,.105f,.126f));
            else if (style.hat == Style.Hat.Bucket)
            {
                var canvas = style.shirt * .78f;
                Shape(m_Head,"Crown",canvas,new(.136f,.075f,.139f),new(.137f,.12f,.14f),new(.122f,.197f,.124f),new(.02f,.204f,.02f));
                Shape(m_Head,"Brim",canvas,new(.197f,.048f,.2f),new(.2f,.053f,.203f),new(.138f,.096f,.141f),new(.13f,.098f,.133f));
                Shape(m_Head,"Hat band",Ink,new(.139f,.096f,.142f),new(.14f,.104f,.143f),new(.138f,.118f,.141f));
            }
            else if (style.hat == Style.Hat.Chef)
            {
                Shape(m_Head,"Hat band",Cream,new(.134f,.077f,.137f),new(.138f,.09f,.141f),new(.136f,.19f,.139f),new(.12f,.194f,.123f));
                Oval(m_Head,"Crown",Cream,new(0,.232f,0),new(.32f,.14f,.32f));
                for (int j=0;j<7;j++)
                {
                    float turn = j*2*Mathf.PI/7;
                    Oval(m_Head,"Pleat",Cream*(j%2==0?1:.94f),new(Mathf.Cos(turn)*.1f,.25f,Mathf.Sin(turn)*.1f),new(.145f,.13f,.145f));
                }
            }
            else if (style.hat > Style.Hat.Chef) FancyHat(style);
            else if (style.hat != Style.Hat.None)
            {
                bool minister = style.hat == Style.Hat.Minister;
                bool officer = style.hat == Style.Hat.Officer;
                bool knit = style.hat == Style.Hat.Beanie;
                Color fabric = minister || officer ? Denim : style.shirt * .82f;
                Shape(m_Head, "Crown", fabric,
                    new(.132f,.079f,.135f), new(.138f,.117f,.14f),
                    new(minister ? .128f : .112f,minister ? .3f : .179f,.114f),
                    new(minister ? .122f : .05f, minister ? .31f : .206f,minister ? .11f : .052f));
                Shape(m_Head,"Hat band", knit ? style.shirt : officer ? Ink : Hair,
                    new(.134f,.077f,.136f),new(.14f,.085f,.143f),new(.138f,.108f,.141f));
                if (knit)
                    Oval(m_Head,"Pom",Cream,new(0,.218f,0),Vector3.one*.059f);
                else if (minister)
                {
                    Oval(m_Head,"Brim",Ink,new(0,.079f,0),new(.38f,.025f,.38f));
                    for (int j = 0; j < 3; j++)
                        Oval(m_Head,"Sprig",new Color(.44f,.8f,.28f),new(.115f+j*.013f,.19f+j*.04f,.079f),
                            new(.042f,.086f,.033f),j*21-25);
                }
                else Oval(m_Head,"Visor",officer ? Ink : fabric,new(0,.081f,.137f),new(.235f,.021f,.155f));
                if (officer || minister)
                    Oval(m_Head,"Crest",gold,new(0,.125f,.139f),new(.047f,.058f,.014f));
            }

            if (style.glasses > Style.Eyewear.Shades) FancyEyewear(style);
            else if (style.glasses != Style.Eyewear.None)
            {
                Oval(m_Head,"Bridge",Ink,new(0,.013f,.137f),new(.034f,.008f,.008f));
                for (int i=0;i<2;i++)
                {
                    int side = 2*i-1;
                    var frame = Pivot(m_Head,"Spectacles",new Vector3(.046f*side,.009f,.132f));
                    frame.localRotation = Quaternion.Euler(0,side*11,0);
                    if (style.glasses == Style.Eyewear.Shades)
                    {
                        Oval(frame,"Lens",Ink,Vector3.zero,new(.096f,.074f,.017f));
                        Oval(frame,"Glint",SlateBlue,new(-.016f,.014f,.008f),new(.012f,.03f,.003f),-36);
                    }
                    else
                    {
                        // Revolve a hollow rim in the plane of the face.
                        var rim = Revolve(frame,null,"Rim",Ink,false,
                            new(.035f,-.003f,.035f),new(.041f,-.003f,.041f),
                            new(.041f,.003f,.041f),new(.035f,.003f,.035f),new(.035f,-.003f,.035f));
                        rim.localRotation = Quaternion.Euler(90,0,0);
                    }
                    var arm = Oval(m_Head,"Temple bar",Ink,new(.103f*side,.01f,.061f),new(.007f,.009f,.137f));
                    arm.localRotation = Quaternion.Euler(0,-side*14,0);
                }
            }

            if (style.badge == Style.Badge.None) return;
            bool star = style.badge == Style.Badge.Star;
            var badge = Pivot(m_UpperBody,"Insignia",new(.065f,1.238f,.086f));
            Fit(badge,new(.042f,.008f,.074f),1.14f,1);
            badge.localRotation = Quaternion.Euler(0,18,0);
            Oval(badge,"Medallion",star ? gold : Cream,Vector3.zero,star ? new(.067f,.076f,.014f) : new(.099f,.045f,.014f));
            if (star)
            {
                for (int j=0;j<3;j++)
                    Oval(badge,"Star",WoodBrown,new(0,0,.008f),new(.012f,.052f,.006f),j*60);
            }
            else Oval(badge,"Lettering",Ink,new(0,0,.008f),new(.062f,.009f,.004f));
        }
        static readonly Color SlateBlue = new(.39f,.56f,.66f);
        static readonly Color WoodBrown = new(.52f,.25f,.08f);
    }
}
