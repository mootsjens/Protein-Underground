using UnityEngine;

namespace ProteinUnderground.World
{
    public sealed partial class ModularHouse
    {
        void BuildGarage()
        {
            float x = Side * 7.4f;
            m.Space(new(x,0,0));
            m.Box(new(0,.025f,5.13f),new(4.4f,.053f,6.55f),Stone);
            m.Box(new(0,.04f,.45f),new(4.78f,.085f,6.7f),Stone);
            // A shallow shed roof tucks under a bungalow's side eave.
            m.Space(new(x,0,.45f),Side*90);
            Pitch(3.61f,-2.47f,3.03f,2.72f,2.7f,Slate);
            m.Space(new(x,0,.45f));
            foreach (int s in Sides)
            foreach (int t in Sides)
            {
                m.Box(new(s*2.26f,1.39f,t*3.28f),new(.24f,2.78f,.24f),Ivory);
                if (garage == Garage.Carport)
                {
                    m.Box(new(s*2.26f,.32f,t*3.28f),new(.35f,.62f,.35f),Pine);
                    Block(new(x+s*2.26f,1.39f,.45f+t*3.28f),new(.32f,2.78f,.32f));
                }
            }
            m.Box(new(0,2.68f,3.28f),new(4.76f,.24f,.27f),Cream);
            if (garage == Garage.Carport)
            {
                Block(new(x,2.84f,.45f),new(4.8f,.25f,6.84f));
                return;
            }
            Block(new(x,1.37f,.45f),new(4.8f,2.74f,6.78f));
            m.Box(new(0,1.35f,0),new(4.77f,2.7f,6.67f),shade);
            foreach (int s in Sides)
            {
                m.Space(new(x,0,.45f+s*3.335f),s==1 ? 0 : 180);
                float inner = -2.38f * Side * s;
                m.Panel(new(-2.38f,2.69f,0),new(2.38f,2.69f,0),
                    new(2.38f,inner>0?3.01f:2.73f,0),new(-2.38f,inner<0?3.01f:2.73f,0),Cream);
            }
            m.Space(new(x,0,.45f));
            foreach (int s in Sides)
                m.Box(new(s*1.99f,1.34f,3.4f),new(.2f,2.61f,.2f),Ivory);
            for (int i=0;i<11;i++)
                m.Box(new(Side*2.39f, .15f+i*.235f,0),new(.081f,.225f,6.5f),colour);
            if (garage == Garage.RollUp)
            {
                for (int i=0;i<10;i++)
                    m.Box(new(0,.2f+i*.244f,3.39f),new(3.84f,.237f,.12f),Cream);
                for (int i=-2;i<=2;i++)
                    m.Box(new(i*.72f,2.14f,3.46f),new(.59f,.29f,.07f),Glass);
                m.Box(new(0,.47f,3.49f),new(.6f,.086f,.12f),Iron);
            }
            else
            {
                foreach (int s in Sides)
                {
                    for (int i=0;i<6;i++)
                        m.Box(new(s*(.16f+i*.319f),1.34f,3.4f),new(.312f,2.52f,.14f),Oak);
                    foreach (int t in Sides)
                        m.Box(new(.96f*s,1.34f,3.49f),new(.13f,2.89f,.086f),Wood,.02f,new(0,0,t*36));
                    m.Oval(new(s*.18f,1.33f,3.53f),Vector3.one*.09f,Iron);
                }
            }
        }

        void Garden()
        {
            m.Space(Vector3.zero);
            for (int i=0;i<5;i++)
                m.Box(new(0,.019f,4.52f+i*.89f),new(2.49f,.045f,.86f),0xC9AC85,.018f);
            if (Has(Detail.Shrubs))
            {
                foreach (int s in Sides)
                for (int i=0;i<4;i++)
                {
                    float z = porch == Porch.Veranda ? 6.59f : 5.39f;
                    m.Oval(new(s*(2.19f+i*.72f),.38f,z),new(.59f,.46f+.11f*(i%2),.53f),i%2==0?Leaf:Moss,12);
                }
            }
            if (Has(Detail.Mailbox))
            {
                float x = -Side*1.88f;
                m.Box(new(x,.62f,7.36f),new(.17f,1.24f,.17f),Wood);
                m.Box(new(x,1.28f,7.36f),new(.58f,.47f,.84f),Pine,.14f);
                m.Box(new(x,1.29f,7.78f),new(.48f,.37f,.063f),Sage);
                m.Box(new(x,1.37f,7.82f),new(.31f,.056f,.031f),Iron);
                m.Box(new(x+.31f,1.53f,7.37f),new(.06f,.49f,.075f),Clay);
                m.Box(new(x+.31f,1.71f,7.46f),new(.06f,.14f,.25f),Clay);
                Block(new(x,.72f,7.36f),new(.46f,1.44f,.64f));
            }
            if (fence == Fence.None) return;
            foreach (int s in Sides)
            {
                bool drive = garage != Garage.None && Side == s;
                float edge = drive ? 10.85f : 6.17f;
                float stop = drive ? 5.18f : edge;
                FenceRun(new(s*(stop+1.53f)/2,0,8),stop-1.53f,false);
                FenceRun(new(s*edge,0,1.63f),12.74f,true);
                if (drive) FenceRun(new(s*10.34f,0,8),1.02f,false);
            }
        }

        void FenceRun(Vector3 center,float length,bool side)
        {
            m.Space(center,side ? 90 : 0);
            Block(center+Vector3.up*.55f,side ? new(.21f,1.1f,length) : new(length,1.1f,.21f));
            bool stone = fence == Fence.GardenWall;
            int posts = Mathf.CeilToInt(length/2.5f);
            for (int i=0;i<=posts;i++)
            {
                float x = length*(i/(float)posts-.5f);
                if (side && i==0) continue;
                m.Box(new(x,.62f,0),new(.2f,1.24f,.2f),fence==Fence.Ranch ? Wood : Ivory);
                m.Box(new(x,1.25f,0),new(.27f,.13f,.27f),stone ? Clay : Cream);
            }
            if (stone)
            {
                m.Box(new(0,.45f,0),new(length,.9f,.22f),Brick);
                m.Box(new(0,.95f,0),new(length,.14f,.3f),Clay);
            }
            else
            {
                foreach (float y in new[]{.34f,.86f})
                    m.Box(new(0,y,0),new(length,.15f,.1f),fence==Fence.Ranch ? Oak : Cream);
                if (fence == Fence.Picket)
                {
                    int n = Mathf.CeilToInt(length/.32f);
                    for (int i=0;i<n;i++)
                        m.Box(new(length*((i+.5f)/n-.5f),.56f,.083f),new(.176f,1.04f,.095f),Ivory,.032f);
                }
            }
        }
    }
}
