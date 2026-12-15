using UnityEngine;

namespace ProteinUnderground.World
{
    public sealed partial class ModularHouse
    {
        void Porthole(float x, float y, float r, float z)
        {
            m.Oval(new(x,y,z), new(r,r,.125f), Ivory, 24);
            m.Oval(new(x,y,z+.086f), new(.81f*r,.81f*r,.11f), Glass, 24);
            for (int i=0;i<2;i++)
                m.Box(new(x,y,z+.19f),new(r*1.65f,.07f,.06f),Cream,.02f,new(0,0,90*i));
        }

        void Glazing(float x, float y, bool lower)
        {
            if (windows == Window.Round) Porthole(x,y,.85f,.13f);
            else
            {
                float w = windows == Window.Picture ? 2.28f : windows == Window.Twin ? 1.94f : 1.5f;
                m.Box(new(x,y,.136f),new(w,1.72f,.145f),Ivory,.049f);
                m.Box(new(x,y,.211f),new(w-.19f,1.51f,.066f),Pine);
                m.Box(new(x,y,.246f),new(w-.28f,1.42f,.038f),Glass);
                m.Box(new(x,y+.37f,.268f),new(w-.3f,.64f,.016f),Sky,0);
                foreach (int s in Sides)
                {
                    m.Box(new(x+s*w*.188f,y+.36f,.28f),new(.062f,.54f,.012f),0xB4DEE0,0,new(0,0,-29));
                    if (windows == Window.Shutters)
                    {
                        float sx = x+s*.99f;
                        m.Box(new(sx,y,.16f),new(.42f,1.69f,.13f),Pine);
                        for (int i=0;i<7;i++)
                            m.Box(new(sx,y-.66f+.22f*i,.23f),new(.34f,.18f,.075f),Sage,.018f,new(-12,0,0));
                    }
                }
                if (windows != Window.Picture)
                {
                    m.Box(new(x,y,.287f),new(windows == Window.Twin ? .19f : .068f,1.5f,.058f),Ivory);
                    if (windows == Window.SixPane)
                    {
                        foreach (int s in Sides)
                            m.Box(new(x,y+s*.24f,.29f),new(w-.22f,.06f,.052f),Ivory);
                    }
                    else m.Box(new(x,y+(windows == Window.Twin ? .31f : 0),.29f),new(w-.22f,.069f,.05f),Ivory);
                }
                if (windows == Window.Awning)
                {
                    for (int i=-3;i<=3;i++)
                    {
                        int fabric = i%2 == 0 ? Clay : Ivory;
                        m.Box(new(x+i*.27f,y+.81f,.44f),new(.27f,.09f,.72f),fabric,.03f,new(19,0,0));
                        m.Oval(new(x+i*.27f,y+.66f,.77f),new(.145f,.14f,.055f),fabric);
                    }
                }
                m.Box(new(x,y-.865f,.207f),new(w+.21f,.14f,.41f),Cream);
            }
            if (!lower || !Has(Detail.Flowers)) return;
            m.Box(new(x,y-.94f,.42f),new(1.5f,.28f,.33f),Wood);
            m.Box(new(x,y-.81f,.42f),new(1.58f,.095f,.39f),Oak);
            for (int i=0;i<7;i++)
            {
                var p = new Vector3(x-.61f+.203f*i,y-.72f+.074f*(i%2),.49f);
                m.Oval(p,new(.15f,.138f,.12f),Leaf,8);
                int petal = i%3 == 0 ? Gold : 0xEF6460;
                for (int j=0;j<5;j++)
                {
                    float angle = j*Mathf.PI*.4f;
                    m.Oval(p+new Vector3(.055f*Mathf.Sin(angle),.055f*Mathf.Cos(angle),.099f),
                        Vector3.one*.05f,petal,6);
                }
                m.Oval(p+Vector3.forward*.145f,Vector3.one*.036f,Ivory,6);
            }
        }

        void Entrance()
        {
            int finish = door switch { Door.Panelled => Wood, Door.Porthole => Clay, Door.Craftsman => Slate, _ => Pine };
            m.Box(new(0,1.38f,.14f),new(1.8f,2.56f,.24f),Ivory,.06f);
            m.Box(new(0,1.34f,.265f),new(1.5f,2.39f,.095f),finish);
            m.Box(new(0,2.62f,.17f),new(1.99f,.145f,.32f),Cream);
            foreach (int s in Sides)
            {
                m.Box(new(.33f*s,.73f,.323f),new(.54f,.83f,.056f),Tint(finish,24));
                if (door == Door.Panelled)
                    m.Box(new(.33f*s,1.84f,.323f),new(.54f,1.1f,.056f),Oak);
            }
            if (door == Door.Porthole) Porthole(0,1.88f,.45f,.32f);
            if (door == Door.Craftsman)
            {
                for (int i=-1;i<=1;i++)
                    m.Box(new(.41f*i,2,.32f),new(.34f,.65f,.052f),Sky);
                m.Box(new(0,1.6f,.375f),new(1.32f,.095f,.16f),Cream);
            }
            if (door == Door.Cottage)
            {
                m.Box(new(0,1.87f,.328f),new(1.15f,.98f,.04f),Sky);
                m.Box(new(0,1.87f,.36f),new(.065f,.99f,.046f),Ivory);
                m.Box(new(0,1.87f,.36f),new(1.18f,.065f,.046f),Ivory);
            }
            m.Oval(new(.59f,1.33f,.397f),Vector3.one*.092f,Gold);
            if (Has(Detail.Pennants))
            {
                for (int i=-3; i<=3; i++)
                {
                    float x=i*.36f, y=2.55f+.019f*i*i;
                    m.Tube(Wood,.016f,new(x-.18f,y-.019f*i,.45f),new(x+.18f,y+.019f*i,.45f));
                    m.Panel(new(x-.16f,y-.019f*i,.45f),new(x-.006f,y-.24f,.46f),
                        new(x+.006f,y-.24f,.46f),new(x+.16f,y+.019f*i,.45f),i%2==0 ? Gold : Clay);
                }
            }
            if (!Has(Detail.Lanterns)) return;
            foreach (int s in Sides)
            {
                m.Box(new(s*1.23f,2.1f,.21f),new(.08f,.12f,.4f),Iron);
                m.Box(new(s*1.23f,1.9f,.37f),new(.25f,.37f,.22f),0xFFCD62,.06f);
                foreach (int t in Sides)
                    m.Box(new(s*1.23f,1.9f+t*.19f,.37f),new(.32f,.075f,.29f),Iron);
            }
        }

        void BuildPorch()
        {
            if (porch == Porch.None) return;
            bool wide = porch == Porch.Veranda;
            float w = wide ? 4.51f : porch == Porch.Steps ? 1.37f : 1.82f;
            float depth = porch == Porch.Steps ? 1 : 2;
            m.Box(new(0,.074f,depth/2),new(2*w,.15f,depth),Wood);
            for (int i=0;i<depth*4;i++)
                m.Box(new(0,.16f,.125f+i*.25f),new(2*w,.048f,.244f),Oak,.01f);
            m.Box(new(0,.07f,depth+.2f),new(2.45f,.14f,.44f),Stone);
            m.Box(new(0,.192f,.79f),new(1.24f,.015f,.66f),Pine,0);
            Block(new(0,.09f,4+depth/2),new(w*2,.18f,depth));
            if (porch == Porch.Steps) return;
            foreach (int s in Sides)
            {
                float x = s*(w-.22f);
                Post(x,1.76f);
                if (!wide) continue;
                Post(1.48f*s,1.76f);
                m.Box(new(2.88f*s,1.09f,1.76f),new(2.83f,.12f,.18f),Ivory);
                for (int i=0;i<9;i++)
                    m.Box(new(s*(1.8f+i*.27f),.63f,1.76f),new(.09f,.88f,.09f),Cream);
                Block(new(2.88f*s,.66f,5.76f),new(2.8f,1,.18f));
            }
            m.Box(new(0,2.75f,1.76f),new(w*2+.1f,.21f,.24f),Ivory);
            if (porch == Porch.Gabled)
            {
                const float peak = 3.36f; // Leave the upper sill clear on two-storey houses.
                m.Panel(new(-1.93f,2.8f,1.83f),new(1.93f,2.8f,1.83f),new(.01f,peak,1.83f),
                    new(-.01f,peak,1.83f),Sage);
                m.Space(new(0,0,5.16f),90);
                foreach (int s in Sides) Pitch(1.12f,0,peak,s*2.03f,2.8f,Pine);
            }
            else Pitch(w+.09f,.04f,3.14f,2.2f,2.82f,Pine);
        }

        void Post(float x,float z)
        {
            m.Box(new(x,1.45f,z),new(.18f,2.7f,.18f),Ivory);
            m.Box(new(x,.45f,z),new(.32f,.74f,.32f),Pine);
            m.Box(new(x,.83f,z),new(.37f,.12f,.37f),Sage);
            m.Box(new(x-Mathf.Sign(x)*.25f,2.42f,z),new(.14f,.86f,.16f),Cream,.02f,
                new(0,0,-Mathf.Sign(x)*45));
            Block(new(x,1.4f,4+z),new(.27f,2.8f,.27f));
        }
    }
}
