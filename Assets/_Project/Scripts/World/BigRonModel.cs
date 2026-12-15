using ProteinUnderground.Player;
using UnityEngine;

namespace ProteinUnderground.World
{
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class BigRonModel : NpcModel
    {
        const int Skin = 0xCC8156, Warm = 0xB16145, Hair = 0x30202A, Fade = 0x51363A;
        const int Purple = 0x783BA2, Violet = 0x55287D, Plum = 0x311F4C, White = 0xFFF4DF;
        const int Gold = 0xFFBF36, Brass = 0xBB6923, Ink = 0x1E1929, Lens = 0x27304A;
        protected override string[] PlaceholderNames { get; } = new[]
            { "Body", "Stripe_L", "Stripe_R", "Head", "Shades", "Chain", "Medallion" };

        Transform head, chest;
        readonly Transform[] shoulders = new Transform[2], elbows = new Transform[2];
        float greeting;
        bool nearby;

        protected override void Sculpt()
        {
            Legs();
            Torso();
            Face();
            for (int i = 0; i < 2; i++) Arm(i, i * 2 - 1);
            nearby = false;
            greeting = 5;
            Pose(0, 0, 0);
        }

        void Legs()
        {
            m.Profile(Violet,180,(89,7,9,0),(94,19,16,0),(103,24,18,0),(111,21,16,0));
            foreach (int s in new[] { -1, 1 })
            {
                m.Space(new(s*16,0,s*3),s*13);
                // A wide stance, tapered track pants and heavy high tops.
                m.Profile(White,180,(0,7,15,5),(1,8.8f,17,5),(4,9,17,5),(5,8.8f,16.8f,5));
                m.Profile(Plum,180,(4,8.6f,16.5f,5),(6,8.8f,16.8f,5),(9,8.5f,15,4),
                    (12,8,11,1),(18,7.6f,9,0),(20,6.6f,8,0));
                m.Oval(new(0,7,14),new(8.4f,3.4f,7.7f),White,24);
                for (int j=0;j<4;j++)
                    m.Box(new(0,10+j*1.8f,14-j*1.6f),new(10,1.3f,1.9f),White,.6f,new(38,0,0));
                m.Box(new(8*s,10,1),new(1.1f,3,12),Gold,.5f,new(-22,0,0));
                m.Space(new(s*16,0,s*3));
                m.Profile(Plum,180,(16,7.6f,8.6f,0),(21,7.8f,8.7f,0));
                m.Profile(Violet,180,p => p + Vector3.left * (s*5*Mathf.SmoothStep(0,1,(p.y-59)/40)),
                    (20,7.7f,9,0),(22,9.2f,10,0),(26,8.3f,9,0),
                    (40,10,12,-1),(49,9,10,1),(53,9.5f,11,1),(57,9.4f,11,1),
                    (72,13,15,1),(84,14,16,0),(95,13,15,0),(101,10,12,0),(104,.1f,.1f,0));
                m.Tube(White,1.45f,new(8*s,21,0),new(9.9f*s,40,-1),new(9.4f*s,54,1),
                    new(11.7f*s,73,1),new(10.6f*s,84,0),new(8.1f*s,95,0),new(6*s,101,0));
            }
            m.Space(Vector3.zero);
            m.Profile(Plum,180,(104,24.3f,18.5f,0),(111,23,18,0));
            m.Box(new(0,107.5f,18),new(10,6,2),Gold,.94f);
            m.Box(new(0,107.5f,19),new(7,3.4f,1),Plum,.45f);
            m.Batch("Heavyweight · track pants and trainers");
        }

        static Vector3 Singlet(Vector3 p)
        {
            if (p.z <= 0) return p;
            float x = Mathf.Abs(p.x);
            float pec = Mathf.SmoothStep(0,1,(p.y-141)/9) * Mathf.SmoothStep(1,0,(p.y-158)/11);
            p.z += pec * Mathf.SmoothStep(0,1,x/10) * Mathf.SmoothStep(1,0,(x-17)/14) * 5;
            p.y -= 6*Mathf.SmoothStep(0,1,(p.y-155)/18)*Mathf.SmoothStep(1,0,x/21);
            return p;
        }

        void Torso()
        {
            m.Profile(Purple,180,Singlet,(109,22,17,0),(112,23,17.5f,0),(115,22,17,0),(122,21,17,0),
                (131,23,18,0),(141,29,20,0),(145,31,21,0),(149,33,22,0),(154,34,22,0),(160,34,21,0),
                (166,31,18,0),(170,22,14,0),(173,12,10,0),(173,1,1,0));
            m.Profile(Violet,180,(110,23.2f,18,0),(113,23.3f,18,0));
            m.Profile(Skin,180,(162,16,13,0),(171,17,13,0),(177,12,11,1),(190,10,10,2));
            foreach (int s in new[] { -1, 1 })
            {
                m.Oval(new(14*s,169,-2),new(18,7.4f,12),Skin,28,new(0,0,-20*s));
                m.Tube(Purple,5,new(17*s,155,12),new(19*s,160,15),new(21*s,167,10),new(21*s,170,0),
                    new(20*s,168,-10),new(18*s,160,-14),new(17*s,155,-11));
                m.Tube(White,1.25f,new(22*s,140,9),new(25*s,151,16),new(25*s,160,17),new(26*s,167,10),
                    new(26*s,170,0),new(25*s,168,-10),new(24*s,162,-14),new(22*s,157,-15));
                m.Tube(Gold,1.15f,new(0,149,24),new(8*s,154,24.8f),new(14*s,161,23),
                    new(15*s,167,17),new(14*s,173,11),new(13*s,177,1),new(11*s,177,-6),new(0,175,-13));
                for (int j=1;j<=5;j++)
                    m.Oval(new(s*j*1.5f,149+j,24+j*.16f),new(1.65f,1.15f,1.3f),Gold,12,new(0,0,34*s));
            }
            // Gold dumbbell medallion.
            m.Space(new(0,0,-1.2f));
            m.Oval(new(0,143,23),new(7,7,2),Brass,36,new(11,0,0));
            m.Oval(new(0,143,24),new(6.6f,6.6f,1.5f),Gold,36,new(11,0,0));
            m.Box(new(0,143,25.6f),new(10,1.3f,.8f),Plum,.35f);
            foreach (int s in new[] { -1, 1 })
            {
                m.Box(new(3*s,143,25.6f),new(1.55f,6,1),Plum,.44f,new(11,0,0));
                m.Box(new(4.6f*s,143,25.6f),new(1,3.5f,.9f),Plum,.4f,new(11,0,0));
            }
            chest = m.Batch("Ron · singlet and gold");
        }

        void Arm(int i, int s)
        {
            // Local -Y runs from shoulder to elbow and again from elbow to wrist.
            m.Profile(Skin,180,(-40,2,3,0),(-38,6,6,0),(-34,7.3f,8,0),(-30,8.5f,10,0),
                (-27,9.5f,12.4f,1),(-24,10.6f,14.5f,2.1f),(-20,11.4f,15.4f,2.6f),
                (-17,11.3f,14.6f,2.1f),(-13,10.7f,13.1f,1),(-9,11,12,0),
                (-4,13,14,0),(2,13.5f,14,0),(8,11.5f,12,0),(12,7,8,0),(13,.1f,.1f,0));
            shoulders[i] = m.Batch("Deltoid and upper arm");
            shoulders[i].SetParent(chest,false);
            shoulders[i].localPosition = new(s*33,161,0);

            m.Profile(Skin,180,(-32,5,5,0),(-26,5.8f,6,0),(-16,8.5f,9,0),(-10,9.2f,10,0),
                (-5,8.6f,9,0),(0,7.5f,8,0),(5,5,5,0),(7,.1f,.1f,0));
            m.Profile(Plum,180,(-32,6.6f,7,0),(-31,7,7.5f,0),(-24,7.2f,7.6f,0),(-23,6.5f,7,0));
            m.Profile(White,180,(-29,7.2f,7.65f,0),(-27,7.3f,7.7f,0));
            if (s < 0)
            {
                m.Oval(new(0,-28,7),new(5,5,1.9f),Gold,24);
                m.Oval(new(0,-28,8),new(4,4,1.2f),Ink,24);
                m.Tube(Gold,.47f,new(-1,-25,9.2f),new(0,-28,9.3f),new(2,-27,9.3f));
            }
            m.Oval(new(0,-37,0),new(6,8,7.2f),Skin,24);
            for (int j=0;j<4;j++)
                m.Oval(new(-2*s,-41+j*.5f,(j-1.5f)*3.25f),new(4.4f,4.1f,1.98f),Skin,18,new(0,0,-s*13));
            m.Oval(new(-5*s,-36,4),new(2.5f,5.1f,3.2f),Skin,20,new(-24,0,-s*22));
            elbows[i] = m.Batch("Forearm and fist");
            elbows[i].SetParent(shoulders[i],false);
            elbows[i].localPosition = new(0,-34,0);
        }

        void Face()
        {
            m.Profile(Skin,180,(-17,1,1,4),(-16.5f,7,7,4),(-15,11,10,2),(-11,13,12,1),
                (-5,13.4f,13,0),(1,13,13,0),(8,13.1f,13,0),(13,11,11,0),(16,6,7,0),(16.5f,.1f,.1f,0));
            m.Profile(Fade,180,(6,13.2f,13.1f,0),(10,13.4f,13,0),(14,12.7f,12,0),(15,1,1,0));
            m.Profile(Hair,180,(10,13.3f,13,0),(13,14.5f,14,0),(16,14.8f,14,0),
                (18,13.6f,13,0),(19,9,10,0),(19.1f,.1f,.1f,0));
            for (int j=-4;j<=4;j++)
                m.Oval(new(j*2.72f,15.4f,11-.32f*j*j),new(3.5f,3.65f,4.3f),Hair,20,new(14,0,-28));
            m.Oval(new(0,3,-6),new(13,13,9),Fade,28);
            foreach (int s in new[] { -1, 1 })
            {
                m.Oval(new(s*13.1f,-1,0),new(3.1f,4.5f,2.6f),Skin,22,new(0,0,-s*15));
                m.Oval(new(s*14,-1,2),new(1.6f,2.7f,.9f),Warm,18);
                m.Oval(new(s*12.15f,4,3),new(1.3f,6,3.5f),Fade,20);
                float lift = s > 0 ? 1.3f : 0;
                m.Tube(Hair,1.08f,new(1.6f*s,5.5f+lift,13),new(6*s,6.6f+lift,12.1f),
                    new(8.4f*s,6.5f+lift,10.5f),new(10*s,5.8f+lift,8.7f));
                m.Tube(Gold,.48f,new(11*s,2,12),new(13.7f*s,2,6),new(14*s,1.8f,0));
                m.Space(new(6.2f*s,.65f,13.15f),s*17);
                m.Box(Vector3.zero,new(10.9f,7.9f,2.2f),Gold,1.08f,new(0,0,s*8));
                m.Box(new(0,0,.62f),new(10.3f,7.25f,2),Lens,.96f,new(0,0,s*8));
                m.Box(new(0,-1.5f,1.31f),new(9.4f,3.3f,.68f),Ink,.31f,new(0,0,s*8));
                m.Box(new(2,1.22f,1.65f),new(.75f,3.1f,.18f),0x808BA9,.08f,new(0,0,-32));
                m.Box(new(.65f,1.22f,1.65f),new(.29f,3,.18f),0x808BA9,.08f,new(0,0,-32));
                m.Space(Vector3.zero);
            }
            m.Oval(new(14,-4.2f,2.2f),Vector3.one*1.21f,Gold,16);
            m.Tube(Gold,.56f,new(-1.4f,1,15),new(0,1.4f,15.5f),new(1.4f,1,15));
            m.Oval(new(0,-2.7f,13.65f),new(3.25f,2.54f,3.56f),Skin,26);
            m.Oval(new(0,-9.1f,12.7f),new(6.6f,2.35f,.95f),Hair,28,new(0,0,9));
            m.Oval(new(0,-8.8f,13.2f),new(5.84f,1.56f,.74f),White,26,new(0,0,9));
            m.Box(new(3.6f,-8.27f,13.85f),new(1.45f,1.95f,.52f),Gold,.25f,new(0,0,9));
            foreach (int s in new[] { -1, 1 })
            {
                m.Oval(new(3.7f*s,-6.14f+.45f*s,13),new(4.6f,1.9f,1.6f),Hair,24,new(0,14*s,-s*15+7));
                m.Oval(new(7.4f*s,-7.63f+.72f*s,11.2f),new(1.35f,3.2f,1.46f),Hair,22,new(15,0,s*31));
            }
            m.Oval(new(0,-14.1f,11.38f),new(3.9f,2.45f,1.14f),Fade,22);
            head = m.Batch("Ron · high top, gold shades and grin");
            head.SetParent(chest,false);
            head.localPosition = new(0,193,4);
        }

        void LateUpdate()
        {
            if (!Application.isPlaying || !model) return;
            var player = FirstPersonController.Local;
            var offset = player ? transform.InverseTransformPoint(player.transform.position) : Vector3.back;
            bool facing = offset.z > 0 && Mathf.Abs(offset.x) < offset.z * 1.6f;
            if (!player || offset.sqrMagnitude > 49) nearby = false;
            if (!nearby && facing && offset.sqrMagnitude < 25)
            {
                nearby = true;
                greeting = 0;
            }
            greeting += Time.deltaTime;
            float flex = Mathf.SmoothStep(0,1,greeting/.65f)*Mathf.SmoothStep(1,0,(greeting-1.85f)/.74f);
            float nod = Mathf.Sin(Mathf.Clamp01((greeting-.6f)/.52f)*Mathf.PI);
            Pose(flex,nod,Mathf.Sin(Time.time*1.84f));
        }

        void Pose(float flex, float nod, float breath)
        {
            chest.localScale = new(1+.006f*breath,1+.003f*breath,1+.012f*breath);
            head.localRotation = Quaternion.Euler(7+nod*12+breath,flex*12,-4-5*flex);
            for (int i=0;i<2;i++)
            {
                int s = i*2-1;
                float lift = i == 1 ? flex : 0;
                shoulders[i].localRotation = Quaternion.Euler(0,0,s*(21+lift*78+breath))
                    * Quaternion.Euler(6-lift*12,s*lift*81,0);
                elbows[i].localRotation = Quaternion.Euler(0,0,-s*33*(1-lift))
                    * Quaternion.Euler(-31-lift*78,0,0);
            }
        }
    }
}
