using ProteinUnderground.Player;
using UnityEngine;

namespace ProteinUnderground.World
{
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed partial class MinisterThymeModel : NpcModel
    {
        const int Skin=0xF1B98C, Blush=0xD88765, Hair=0x352530, Ink=0x191D2A, Silver=0xB6A499;
        const int Coat=0x14433F, Lapel=0x297062, Silk=0xFFFAE1, Gold=0xFFBF35, Wine=0x9F2342;
        static readonly int[] Sides={-1,1};
        protected override string[] PlaceholderNames => System.Array.Empty<string>();

        readonly Transform[] hips=new Transform[2], knees=new Transform[2], feet=new Transform[2];
        Transform jacket, head, eyes, brow, sleeve, cuff, hand, freeArm, freeElbow;
        Vector3 previous;
        float phase, stride, idle, pace;
        const float Thigh=41, Shin=44, LegScale=(Thigh+Shin)/76;
        bool placed;

        protected override void Sculpt()
        {
            for(int i=0;i<2;i++) Leg(i,Sides[i]);
            Suit();
            Portrait();
            Arms();
            phase=stride=idle=pace=0;
            placed=false;
            Pose(0,0,0);
        }

        Transform Joint(string label,Transform parent,Vector3 pivot)
        {
            var joint=m.Batch(label);
            joint.SetParent(parent,false);
            joint.localPosition=pivot;
            return joint;
        }

        void Leg(int i,int s)
        {
            m.Profile(Ink,180,(-42,4,4.5f,0),(-38,4.3f,5.1f,.5f),(-24,5.1f,5.5f,0),(-5,4.85f,5.3f,0),(4,4.45f,4.65f,0));
            m.Tube(Lapel,.32f,new(s*4,-40,0),new(s*5.1f,-24,0),new(s*4.8f,-4,0));
            hips[i]=Joint("Pressed trousers",model,new(s*6.1f,95,0));
            m.Profile(Ink,180,(-47,4.7f,5.6f,0),(-44,4.8f,5.6f,0),(-40,3.9f,4.5f,0),
                (-20,4.3f,5.1f,-1),(-5,3.9f,4.4f,0),(0,4.1f,4.7f,0),(4,3.7f,4,0));
            m.Profile(0x323749,180,(-46,4.84f,5.7f,0),(-43,4.87f,5.7f,0));
            knees[i]=Joint("Cuffed trouser leg",hips[i],new(0,-41,0));
            m.Profile(0x30212A,180,(-10,5.2f,13.4f,6),(-8.5f,5.5f,13.7f,6),(-7.8f,5.4f,13.6f,6));
            m.Profile(0x502F2D,180,(-8,5.4f,13.6f,6),(-5,5.3f,13.3f,6),(-3,5,12,5),
                (-1,4.6f,7,1),(2,4.5f,6,0),(5,4.2f,5.5f,0));
            m.Box(new(0,-1,8),new(6.3f,1.1f,3.6f),Gold,.45f,new(24,0,0));
            m.Box(new(0,-.45f,8),new(4,.7f,1.76f),Ink,.28f,new(24,0,0));
            feet[i]=Joint("Buckle loafers",knees[i],new(0,-44,0));
        }

        void Suit()
        {
            SuitShapes(m);
            jacket=m.Batch("Basil · fitted tailcoat, sash and golden broccoli pin");
        }

        void Portrait()
        {
            HeadShapes(m);
            head=Joint("Basil · chin up and crooked smile",jacket,new(0,184,3));
            EyeShapes(m);
            eyes=Joint("Narrowed eyes",head,new(0,1.76f,0));
            BrowShapes(m);
            brow=Joint("The minister's verdict",head,Vector3.zero);
        }

        void Arms()
        {
            foreach(int s in Sides)
            {
                SleeveShape(m);
                var arm=Joint("Tailcoat sleeve",jacket,new(15.64f*s,141,0));
                m.Profile(Coat,180,(-29,3.39f,3.67f,0),(-17,3.44f,3.94f,0),(-3,3.82f,4,0),(1,3.6f,3.7f,0),(3,.1f,.1f,0));
                m.Profile(Gold,180,(-28,3.52f,3.78f,0),(-27,3.52f,3.78f,0));
                m.Profile(Silk,180,(-31,3.14f,3.28f,0),(-28,3.2f,3.36f,0));
                var elbow=Joint("French cuff",arm,new(0,-32,0));
                m.Oval(Vector3.zero,new(3.66f,5.5f,3.84f),Skin,20);
                for(int j=0;j<4;j++)
                    m.Oval(new(-s*1.42f,-3.4f+j*.48f,(j-1.5f)*1.68f),new(2.75f,s>0?2.6f:5.1f,1.08f),Skin,16);
                m.Oval(new(s*-3,0,2.4f),new(1.7f,3.7f,1.85f),Skin,18,new(-31,0,0));
                if(s>0)
                {
                    m.Tube(Hair,1.45f,new(0,-8,0),new(0,11,0));
                    m.Oval(new(0,-8,0),Vector3.one*1.68f,Gold,14);
                    var rim=new Vector3[41];
                    for(int j=0;j<rim.Length;j++)
                    {
                        float a=Mathf.PI*2*j/40;
                        rim[j]=new(Mathf.Sin(a)*8.55f,19+Mathf.Cos(a)*8.55f,0);
                    }
                    m.Tube(Gold,1.06f,rim);
                    m.Tube(Silk,.4f,new(-6,22,0),new(-4.6f,23.9f,0),new(-2.35f,25.16f,0));
                    sleeve=arm;
                    cuff=elbow;
                    hand=Joint("Brass inspection glass",elbow,new(0,-34,0));
                }
                else
                {
                    freeArm=arm;
                    freeElbow=elbow;
                    Joint("Relaxed hand",elbow,new(0,-34,0));
                }
            }
        }

        void LateUpdate()
        {
            if(!Application.isPlaying || !model) return;
            Vector3 delta=transform.position-previous;
            previous=transform.position;
            delta.y=0;
            float distance=placed && delta.sqrMagnitude<1 ? delta.magnitude : 0;
            placed=true;
            float dt=Time.deltaTime;
            if(dt>0)
            {
                // He keeps the shape of his stride while his legs come to rest, like everyone else.
                float speed=distance/dt, wanted=Mathf.InverseLerp(.04f,.8f,speed);
                if(speed>.05f || stride==0) pace=Mathf.Lerp(pace,speed,1-Mathf.Exp(-18*dt));
                stride=Mathf.MoveTowards(stride,wanted,dt*(wanted<stride ? 4 : 8));
            }
            phase=stride==0 ? 0 : new Gait(pace/LegScale).Advance(phase,distance/LegScale);
            idle=stride>.15f ? 0 : idle+Time.deltaTime;
            float t=idle%5.6f;
            float inspect=Mathf.SmoothStep(0,1,(t-.56f)/.86f)*Mathf.SmoothStep(1,0,(t-3)/.85f);
            Pose(inspect,Mathf.Sin(Time.time*2),Mathf.Max(0,1-Mathf.Abs(Time.time%3.8f-1.6f)/.1f));
        }

        // The angle between two sides of a triangle, opposite the third.
        static float Corner(float a,float b,float opposite) =>
            Mathf.Acos(Mathf.Clamp((a*a+b*b-opposite*opposite)/(2*a*b),-1,1));

        void Pose(float inspect,float breath,float blink)
        {
            float swing=Mathf.Sin(phase)*stride;
            // The same gait as everyone else, scaled to his longer legs. He is sculpted in centimetres.
            var gait=new Gait(pace/LegScale);
            float drop=gait.HipDrop(phase)*stride*LegScale;
            for(int i=0;i<2;i++)
            {
                int s=Sides[i];
                var foot=gait.Step(phase,s);
                float back=foot.Back*stride*LegScale*100, down=Thigh+Shin-(drop+foot.Lift*stride*LegScale)*100;
                float reach=Mathf.Sqrt(back*back+down*down);
                reach=Mathf.Lerp(reach,Gait.SoftLength(reach,Thigh+Shin),stride);
                float thigh=(Mathf.Atan2(back,down)-Corner(Thigh,reach,Shin))*Mathf.Rad2Deg;
                float bend=180-Corner(Thigh,Shin,reach)*Mathf.Rad2Deg;
                hips[i].localRotation=Quaternion.Euler(thigh,0,0);
                knees[i].localRotation=Quaternion.Euler(bend,0,0);
                // Long loafers: less tilt keeps the toes out of the pavement.
                feet[i].localRotation=Quaternion.Euler(-thigh-bend+foot.Pitch*.6f*stride,s*9,0);
            }
            model.localPosition=Vector3.down*drop;
            jacket.localRotation=Quaternion.Euler(0,-4*swing,0);
            jacket.localScale=new(1,1+breath*.0024f,1);
            head.localRotation=Quaternion.Euler(-5+inspect*10+breath,-8*inspect,4-10*inspect);
            eyes.localScale=new(1,1-.94f*blink,1);
            brow.localPosition=Vector3.up*(inspect*.9f+breath*.24f);
            freeArm.localRotation=Quaternion.Euler(4+18*swing,0,-6);
            freeElbow.localRotation=Quaternion.Euler(-15+9*Mathf.Sin(phase-.4f)*stride,0,0);
            sleeve.localRotation=Quaternion.Euler(-10-65*inspect-6*swing,0,5);
            cuff.localRotation=Quaternion.Euler(-103+7*inspect,0,-9*inspect);
            hand.rotation=transform.rotation*Quaternion.Euler(0,0,8+17*inspect);
        }
    }
}
