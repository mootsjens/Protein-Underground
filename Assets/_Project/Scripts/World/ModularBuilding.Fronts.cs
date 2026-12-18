using UnityEngine;

namespace ProteinUnderground.World
{
    public sealed partial class ModularBuilding
    {
        void Window(float x,float y,int accent,bool balcony,bool flowers)
        {
            float w = windows==Glazing.Factory ? 1.88f : 1.38f;
            if (windows==Glazing.Arched)
            {
                m.Oval(new(x,y+.64f,.068f),new(.69f,.49f,.06f),Cream,20);
                // A continuous fanlight above the horizontal transom.
                for(int j=0;j<10;j++)
                {
                    Vector3 Edge(int i) => new(x+.58f*Mathf.Cos(i*Mathf.PI/10),y+.77f+.254f*Mathf.Sin(i*Mathf.PI/10),.167f);
                    var left=Edge(j+1);
                    var right=Edge(j);
                    m.Panel(new(left.x,y+.76f,.167f),new(right.x,y+.76f,.167f),right,left,Glass);
                }
                m.Box(new(x,y+.744f,.178f),new(1.23f,.069f,.053f),Cream,0);
            }
            m.Box(new(x,y,.065f),new(w,1.65f,.14f),Cream,0);
            m.Box(new(x,y,.137f),new(w-.19f,1.45f,.058f),Glass,0);
            m.Box(new(x,y+.35f,.169f),new(w-.22f,.71f,.015f),Sky,0);
            m.Box(new(x-.26f,y+.37f,.18f),new(.068f,.56f,.016f),0xC6E4DF,0,new(0,0,-26));
            m.Box(new(x,y,.18f),new(w-.1f,.077f,.06f),Cream,0);
            int count = windows==Glazing.Factory ? 3 : 2;
            for (int i=1;i<count;i++)
                m.Box(new(x+w*((float)i/count-.5f),y,.18f),new(.068f,1.54f,.06f),Cream,0);
            m.Box(new(x,y-.84f,.114f),new(w+.2f,.145f,.31f),Cream);
            if (windows==Glazing.Shutters)
            {
                for(int s=-1;s<=1;s+=2)
                {
                    m.Box(new(x+s*.91f,y,.09f),new(.36f,1.57f,.13f),accent,0);
                    for(int i=0;i<4;i++)
                        m.Box(new(x+s*.91f,y-.51f+i*.34f,.16f),new(.29f,.08f,.06f),Shade(accent,30),0);
                }
            }
            if (balcony)
            {
                m.Box(new(x,y-.94f,.42f),new(2.35f,.18f,1),Cream,.055f);
                m.Box(new(x,y-.29f,.84f),new(2.23f,.1f,.1f),Iron);
                for(int i=-4;i<=4;i++)
                    m.Box(new(x+.27f*i,y-.59f,.84f),new(.06f,.63f,.065f),Iron,0);
                for(int s=-1;s<=1;s+=2)
                    m.Box(new(x+1.08f*s,y-.29f,.46f),new(.08f,.1f,.8f),Iron);
            }
            else if (flowers)
            {
                m.Box(new(x,y-.85f,.3f),new(1.57f,.27f,.37f),Oak,.06f);
                for (int i=-2;i<=2;i++)
                {
                    m.Oval(new(x+.29f*i,y-.67f,.31f),new(.21f,.15f,.17f),i%2==0?0x426E48:0x75A644,8);
                    m.Oval(new(x+.29f*i,y-.61f,.42f),Vector3.one*.092f,i%2==0?Gold:0xE95B55,8);
                }
            }
        }

        void Door(float x,int accent)
        {
            m.Box(new(x,1.33f,.078f),new(1.63f,2.66f,.19f),Cream,.045f);
            m.Box(new(x,1.25f,.18f),new(1.34f,2.5f,.1f),accent);
            m.Box(new(x,1.81f,.24f),new(1.05f,1.04f,.055f),Sky,.022f);
            m.Box(new(x,1.81f,.27f),new(.058f,1.13f,.06f),Cream,0);
            m.Box(new(x,1.81f,.27f),new(1.11f,.06f,.06f),Cream,0);
            for(int s=-1;s<=1;s+=2)
                m.Box(new(x+s*.28f,.64f,.235f),new(.47f,.88f,.055f),Shade(accent,22),.023f);
            m.Oval(new(x+.51f,1.15f,.32f),Vector3.one*.091f,Gold);
            m.Box(new(x,.06f,.17f),new(1.8f,.12f,.43f),Stone);
            AddDoorway(new(x,0,.75f));
        }

        void Lobby(float w,int accent,bool canopy)
        {
            Door(0,accent);
            for(int s=-1;s<=1;s+=2)
            {
                Window(s*w*.296f,1.64f,accent,false,false);
                float x = s*1.03f;
                m.Box(new(x,2.1f,.17f),new(.25f,.52f,.22f),Iron);
                m.Box(new(x,2.1f,.25f),new(.21f,.34f,.19f),0xFFDA76);
            }
            if (!canopy) return;
            m.Box(new(0,2.92f,.55f),new(2.75f,.22f,1.28f),accent,.07f,new(9,0,0));
            for(int s=-1;s<=1;s+=2)
                m.Box(new(s*1.17f,2.61f,.48f),new(.12f,.12f,.99f),Oak,.025f,new(-29,0,0));
        }

        void Workshop(float w,int accent)
        {
            Door(-w*.308f,accent);
            float x = w*.132f, span = w*.52f;
            m.Box(new(x,1.46f,.06f),new(span+.3f,2.92f,.18f),accent);
            for(int i=0;i<10;i++)
                m.Box(new(x,.14f+i*.276f,.14f),new(span,.265f,.12f),i==7?Glass:0x94ABB0,.021f);
            m.Box(new(x,.27f,.223f),new(.63f,.1f,.085f),Iron);
            for(int s=-1;s<=1;s+=2)
                m.Box(new(x+s*span*.43f,3.08f,.11f),new(.3f,.16f,.2f),Gold);
        }

        // Frame the existing Green Leaf counter and awning without covering the cashier or sign.
        void CoopTrim()
        {
            for(int s=-1;s<=1;s+=2)
            {
                m.Box(new(s*1.36f,1.25f,.13f),new(.15f,2.5f,.14f),Cream);
                m.Box(new(s*4.08f,1.5f,.13f),new(.23f,3,.18f),Cream);
                m.Box(new(s*2.65f,.46f,.16f),new(2.35f,.89f,.16f),0x34725B);
                for(int i=-1;i<=1;i++)
                    m.Oval(new(s*2.65f+i*.27f,1.88f,.18f),new(.22f,.52f,.075f),
                        i==0?Cream:0x34725B,12,new(0,0,-i*43));
            }
            m.Box(new(0,2.46f,.16f),new(2.9f,.17f,.21f),Cream);
            for(int i=-3;i<=3;i++)
                m.Oval(new(i*1.2f,3.19f,1.68f),new(.605f,.18f,.064f),i%2==0?Cream:0x75A644,12);
        }

        void Store(float w,int id,int accent,bool canopy)
        {
            int side = id%2==0 ? 1 : -1;
            float shop = side*w*.132f, span = w*.555f;
            m.Box(new(0,1.69f,.01f),new(w-.4f,3.38f,.11f),accent,0);
            Door(-side*w*.31f,Shade(accent,-22));
            m.Box(new(shop,1.55f,.12f),new(span,2.18f,.12f),Cream);
            m.Box(new(shop,1.56f,.19f),new(span-.24f,1.93f,.046f),Glass,0);
            m.Box(new(shop,2.1f,.22f),new(span-.25f,.8f,.03f),Sky,0);
            for (int s=-1;s<=1;s+=2)
            {
                m.Box(new(shop+s*span*.16f,1.55f,.24f),new(.084f,2.08f,.068f),Cream,0);
                m.Box(new(shop+s*span*.29f,1.86f,.243f),new(.11f,1.13f,.022f),0xA9D7D9,0,new(0,0,-26));
            }
            m.Box(new(shop,.48f,.16f),new(span+.16f,.13f,.36f),Cream);
            m.Box(new(shop,1.88f,.25f),new(span,.075f,.06f),Cream,0);
            for(int i=-1;i<=1;i++)
            {
                // The laundrette on the north cross street backs onto its meeting alley.
                float x = shop+i*span*.31f;
                if (id%5==4)
                {
                    m.Box(new(x,1.14f,.24f),new(1,1.07f,.07f),0xD1E5D9,.03f);
                    m.Oval(new(x,1.1f,.282f),new(.4f,.4f,.036f),Slate,16);
                    m.Oval(new(x,1.1f,.307f),new(.303f,.303f,.035f),Sky,14);
                    m.Box(new(x+.3f,1.56f,.29f),new(.19f,.083f,.04f),accent,0);
                }
                else if (id%5==1)
                {
                    m.Box(new(x,.69f,.25f),new(1,.2f,.115f),Oak);
                    m.Oval(new(x,.89f,.27f),new(.46f,.24f,.09f),Gold,12);
                    for(int j=-1;j<=1;j++)
                        m.Box(new(x+.21f*j,.976f,.35f),new(.051f,.2f,.04f),Clay,0,new(0,0,-25));
                }
                else if (id%5==0)
                {
                    for (int j=0;j<5;j++)
                    {
                        float h = .46f + .095f*((id+j+3*i)%4);
                        m.Box(new(x+(j-2)*.185f,.58f+h*.5f,.255f),new(.17f,h,.08f),
                            j%3==0?Gold:j%3==1?Clay:0x6DC5AB,.016f);
                        m.Box(new(x+(j-2)*.185f,.5f+h,.3f),new(.14f,.05f,.015f),Cream,0);
                    }
                }
                else if (id%5==3)
                {
                    m.Oval(new(x,1.2f,.26f),new(.46f,.46f,.075f),Oak,16);
                    m.Oval(new(x,1.2f,.305f),new(.381f,.381f,.062f),Cream,16);
                    m.Box(new(x,1.34f,.37f),new(.043f,.29f,.03f),Iron,0);
                    m.Box(new(x+.08f,1.18f,.37f),new(.23f,.045f,.03f),Iron,0,new(0,0,-23));
                }
                else
                {
                    m.Box(new(x,.845f,.26f),new(.57f,.44f,.105f),Clay);
                    m.Box(new(x,1.03f,.28f),new(.68f,.105f,.12f),Oak);
                    for(int j=-1;j<=1;j++)
                        m.Oval(new(x+j*.185f,1.31f,.27f),new(.155f,.32f,.09f),j==0?0xA1C451:0x669643,10,new(0,0,-39*j));
                }
            }
            if (!canopy) return;
            int stripes = 11;
            float step = (w-.54f)/stripes;
            for (int i=0;i<stripes;i++)
            {
                int ink = i%2==0 ? Shade(accent,24) : Cream;
                float x = (i-5)*step;
                m.Box(new(x,2.99f,.62f),new(step+.005f,.114f,1.26f),ink,.022f,new(19,0,0));
                m.Box(new(x,2.69f,1.2f),new(step,.21f,.082f),ink,.02f);
                m.Oval(new(x,2.61f,1.2f),new(step*.5f,.145f,.045f),ink,10);
            }
        }
    }
}
