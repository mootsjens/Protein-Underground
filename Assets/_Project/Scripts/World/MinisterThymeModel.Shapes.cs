using UnityEngine;

namespace ProteinUnderground.World
{
    // His shapes, in centimetres. The walking Minister and the paintings of him are made of the same ones, so they always look alike.
    public sealed partial class MinisterThymeModel
    {
        static void SuitShapes(FarmMesh m)
        {
            m.Profile(Coat,180,(90,.1f,.1f,0),(90,14,11.2f,0),(92,14.3f,11,0),(102,13.34f,9.25f,0),
                (113,10,7,0),(121,10.6f,7.55f,0),(137,14.3f,9.1f,0),(144,16,8.9f,0),
                (148,14.6f,7.6f,0),(151,6,6,0),(151,.1f,.1f,0));
            m.Profile(Skin,180,(147,5,5,0),(155,4.35f,4.5f,1),(167,4.8f,5,2),(174,6,6,2));
            m.Profile(Silk,180,(148,7,7,0),(154,5.6f,5.6f,1));
            m.Panel(new(-.2f,120,8),new(.2f,120,8),new(8,149,8.4f),new(-8,149,8.4f),Silk);
            m.Box(new(0,136,9.5f),new(3.2f,20,1.2f),Wine,.55f);
            m.Oval(new(0,146,10),new(2.7f,2.6f,1.8f),Wine,16);
            foreach(int s in Sides)
            {
                m.Oval(new(4*s,148.5f,8.7f),new(2.6f,5.4f,1.2f),Silk,18,new(0,0,-28*s));
                m.Box(new(s*5.8f,133,9.3f),new(4.5f,30,1.32f),Lapel,.5f,new(0,0,-21*s));
                m.Box(new(s*8.7f,145,8.83f),new(5,10,1.42f),Lapel,.4f,new(0,0,32*s));
                m.Box(new(8*s,102,6.9f),new(7.35f,2,1.55f),Lapel,.44f,new(0,27*s,6*s));
            }
            for(int i=0;i<4;i++) m.Oval(new(0,116-i*7,7.52f+i*.94f),new(1.16f,1.16f,.74f),Gold,16);
            // Curved gilt sash follows the chest, with a miniature version of his statue.
            foreach(float d in new[]{-2f,0,2f})
                m.Tube(d==0?0xD88C24:Gold,1.18f,new(-13,143+d,2),new(-12,142+d,6.2f),new(-8,138+d,10.6f),
                    new(0,130+d,11.1f),new(6,124+d,10.8f),new(10,120+d,4),new(10,120+d,0));
            m.Oval(new(9,138,9.3f),new(3.1f,3.6f,1.1f),Wine,20);
            m.Box(new(9,137,10.55f),new(1.12f,2.8f,.76f),Gold);
            for(int j=-1;j<=1;j++) m.Oval(new(9+j*1.2f,j==0?140:139,10.7f),Vector3.one*1.12f,Gold,14);
        }

        static void HeadShapes(FarmMesh m)
        {
            m.Profile(Skin,180,p =>
            {
                float cheek=Mathf.Exp(-((Mathf.Abs(p.x)-7)*(Mathf.Abs(p.x)-7)+(p.y+4)*(p.y+4))*.063f);
                if(p.z>0) p.z+=cheek*1.65f;
                return p;
            },(-21,.1f,.1f,7),(-20,4,5,7),(-17,6.5f,8,5),(-13,8,10,2.6f),
                (-8,9.5f,11,1),(-4,12.5f,12,0),(1,13.2f,13,0),(7,13,13.5f,0),
                (13,12.8f,13,0),(17,10,10,0),(20,.1f,.1f,0));
            m.Oval(new(0,5,-5),new(13.5f,15,10),Hair,32);
            foreach(int s in Sides)
            {
                m.Oval(new(13.2f*s,-2,0),new(3.1f,5,2.3f),Skin,22,new(0,0,-12*s));
                m.Oval(new(14*s,-2,1.74f),new(1.57f,3,.72f),Blush,20);
                m.Oval(new(s*12,7,2),new(2,9,6),Hair,24);
                m.Oval(new(s*12.28f,4,4.4f),new(1.61f,6,2.68f),Silver,22,new(13,0,0));
            }
            m.Oval(new(-3,13,11.3f),new(9,3.1f,3.5f),Hair,28,new(0,-9,11));
            m.Oval(new(-5,12.4f,13.8f),new(5.8f,.72f,.86f),Silver,20,new(0,-12,11));
            m.Oval(new(0,-1,13),new(1.92f,6.46f,2.55f),Skin,28,new(-25,0,0));
            m.Oval(new(0,-5,16),new(2.65f,2.22f,3.5f),Skin,28,new(10,0,0));
            foreach(int s in Sides)
            {
                m.Oval(new(s*1.67f,-6.13f,16.1f),new(.76f,.41f,.8f),Blush,16);
                m.Tube(Hair,.84f,new(0,-7.34f,13),new(2*s,-7.66f,13.12f),new(5*s,-7.85f,12),
                    new(7.55f*s,-7.13f,10),new(8.5f*s,-6.13f,9.3f));
            }
            m.Oval(new(0,-11.91f,12.35f),new(3.67f,.91f,.81f),Blush,24,new(0,0,4));
            m.Tube(Hair,.39f,new(-4.4f,-10.84f,11.04f),new(-2,-11.2f,12.62f),new(.6f,-11.25f,12.96f),
                new(3,-10.82f,12.31f),new(5,-9.94f,11.45f),new(6,-9.09f,10.62f));
            m.Profile(Ink,180,(14.3f,.1f,.1f,0),(14.3f,19.8f,18,0),(15,20,18.2f,0),(15.8f,19.5f,18,0),
                (16,13.7f,13.8f,0),(25,13,13,0),(38,15,14,0),(39,14.6f,13.8f,0),(39,.1f,.1f,0));
            m.Profile(Wine,180,(16,14,14,0),(21,13.8f,13.8f,0));
            m.Profile(Gold,180,(16,14.22f,14.2f,0),(16.9f,14.2f,14.2f,0));
            m.Tube(Gold,.43f,new(10,18,9.8f),new(14,26,9),new(16,37,8));
            for(int i=0;i<5;i++)
            {
                int s=i%2==0?1:-1;
                m.Oval(new(13.5f+i*.7f+s*2,24+i*3.4f,9),new(1.82f,4,1),s>0?0x6EAD49:0x34804D,18,new(0,0,-45*s));
            }
        }

        static void EyeShapes(FarmMesh m)
        {
            foreach(int s in Sides)
            {
                float x=s*5.45f;
                m.Oval(new(x,0,11.96f),new(4.22f,s>0?2.82f:2.28f,1.86f),Silk,26,new(0,s*19,0));
                m.Oval(new(x-.53f*s,.12f,13.57f),new(1.84f,1.99f,.75f),0x627443,22);
                m.Oval(new(x-.53f*s,.11f,14.14f),new(1.27f,1.49f,.48f),Ink,20);
                m.Oval(new(x-.53f*s-.46f,.68f,14.61f),Vector3.one*.41f,Silk,12);
                m.Tube(Hair,.35f,new(s*1.68f,1.02f,13.31f),new(s*4.9f,s>0?2.59f:2.1f,12.99f),
                    new(s*7.5f,1.8f,11.9f),new(s*9.32f,.62f,10));
            }
        }

        static void BrowShapes(FarmMesh m)
        {
            m.Tube(Hair,1.04f,new(-9,7.18f,10),new(-7,7.5f,11.76f),new(-4,6.43f,13.1f),new(-2,5.85f,13.45f));
            m.Tube(Hair,1.03f,new(2,7.24f,13.46f),new(4.6f,8.93f,13),new(7,9.16f,11.66f),new(9.55f,7.65f,9.51f));
        }

        static void SleeveShape(FarmMesh m)
        {
            m.Profile(Coat,180,(-34,3.15f,3.34f,0),(-30,3.56f,3.86f,0),(-9,4.2f,4.8f,0),
                (0,4.62f,5.2f,0),(4,3.76f,3.97f,0),(6,.1f,.1f,0));
        }

        /// <summary>His head and shoulders, cut off at <paramref name="floor"/>. He looks along +Z, with the top of his hat at 226.</summary>
        internal static void Bust(FarmMesh m, float floor, Vector3 tilt, float brows)
        {
            m.Floor = floor;
            SuitShapes(m);
            foreach (int s in Sides)
            {
                m.Space(new(15.64f*s,141,0));
                SleeveShape(m);
            }
            m.Batch("Tailcoat");
            m.Floor = float.NegativeInfinity; // the rest is built around its own joints
            HeadShapes(m);
            var head = m.Batch("Head");
            head.SetLocalPositionAndRotation(new(0,184,3), Quaternion.Euler(tilt));
            EyeShapes(m);
            var eyes = m.Batch("Eyes");
            eyes.SetParent(head, false);
            eyes.localPosition = new(0,1.76f,0);
            BrowShapes(m);
            var brow = m.Batch("Eyebrows");
            brow.SetParent(head, false);
            brow.localPosition = Vector3.up*brows;
        }

        /// <summary>A raised hand in his own cuff, for holding whatever he is painted with.</summary>
        internal static void RaisedHand(FarmMesh m, Vector3 at)
        {
            m.Tube(Coat, 4.2f, at+new Vector3(0,-40,-6), at+new Vector3(0,-9,-1));
            m.Tube(Gold, 4.4f, at+new Vector3(0,-10.4f,-1.2f), at+new Vector3(0,-9.4f,-1));
            m.Tube(Silk, 3.6f, at+new Vector3(0,-9.4f,-1), at+new Vector3(0,-6,0));
            m.Oval(at, new(3.8f,5.4f,3.8f), Skin, 18);
            for (int j = 0; j < 4; j++)
                m.Oval(at+new Vector3(0,-3+j*2.1f,3.2f), new(3.5f,1.2f,1.7f), Skin, 14);
        }
    }
}
