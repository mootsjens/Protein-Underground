using UnityEngine;

namespace ProteinUnderground.World
{
    public sealed partial class ModularBuilding
    {
        void Crown(float w,int id,int wall,int accent,bool street)
        {
            float y = height+.23f;
            m.Box(new(0,height-.18f,.08f),new(w,.18f,.31f),accent);
            m.Box(new(0,y-.18f,.02f),new(w,.34f,.48f),Cream,.064f);
            if (roof==Skyline.Gables && street)
            {
                float peak = w*.236f;
                float half = w*.5f;
                float pitch = Mathf.Atan2(peak,half)*Mathf.Rad2Deg;
                float span = Mathf.Sqrt(half*half+peak*peak);
                for (int s=-1;s<=1;s+=2)
                {
                    float z=s>0?.05f:-2.72f;
                    m.Panel(new(-s*half,y-.02f,z),new(s*half,y-.02f,z),
                        new(s*.04f,y+peak,z),new(-s*.04f,y+peak,z),wall);
                    m.Box(new(s*w*.25f,y+peak*.5f,-1.24f),new(span+.1f,.27f,3.38f),
                        id%2==0?Clay:Slate,.052f,new(0,0,-s*pitch));
                    m.Box(new(s*w*.25f,y+peak*.5f,.45f),new(span+.13f,.21f,.16f),Cream,.04f,new(0,0,-s*pitch));
                }
                m.Oval(new(0,y+.74f,.08f),new(.52f,.52f,.12f),Cream,20);
                m.Oval(new(0,y+.74f,.16f),new(.413f,.413f,.09f),Glass,20);
                for(int j=0;j<2;j++)
                    m.Box(new(0,y+.74f,.25f),new(.86f,.07f,.05f),Cream,.015f,new(0,0,j*90));
            }
            else if (roof==Skyline.Stepped && street)
            {
                for(int j=0;j<3;j++)
                {
                    float span = w*(.86f-.21f*j);
                    m.Box(new(0,y+.18f+j*.38f,-.09f),new(span,.4f,.39f),wall);
                    m.Box(new(0,y+.34f+j*.38f,-.09f),new(span+.1f,.11f,.49f),Cream);
                }
                m.Box(new(0,y+.52f,.15f),new(.51f,.51f,.11f),accent,.035f,new(0,0,45));
            }
            else if (roof==Skyline.Mansard)
            {
                m.Box(new(0,y+.69f,-.65f),new(w,1.54f,1.14f),Slate,.042f,new(-19,0,0));
                m.Box(new(0,y+1.42f,-.84f),new(w,.19f,1.45f),Iron);
                if (!street) return;
                for(int s=-1;s<=1;s+=2)
                {
                    m.Box(new(s*w*.23f,y+.58f,.03f),new(1.32f,1.14f,.62f),Cream);
                    m.Box(new(s*w*.23f,y+.61f,.36f),new(1.03f,.83f,.09f),Glass);
                    m.Box(new(s*w*.23f,y+.61f,.41f),new(.07f,.83f,.04f),Cream,0);
                    m.Box(new(s*w*.23f,y+1.17f,.01f),new(1.54f,.18f,.92f),accent);
                }
            }
            else
            {
                m.Box(new(0,y+.15f,-.12f),new(w,.42f,.35f),wall);
                m.Box(new(0,y+.39f,-.12f),new(w,.16f,.54f),accent);
                for(int j=-3;j<=3;j++)
                    m.Box(new(j*w*.13f,y-.56f,.13f),new(.23f,.32f,.23f),Cream);
            }
        }

        void RoofDeck()
        {
            float y=height+.29f;
            m.Box(new(0,height+.13f,0),new(width+.14f,.32f,depth+.14f),Slate);
            if (rooftop==Rooftop.WaterTower)
            {
                m.Space(new(width*.08f,y,depth*.04f));
                for(int i=0;i<4;i++)
                    m.Box(new(i%2==0?-1:1,1,i<2?-1:1),new(.21f,2,.21f),Iron);
                m.Box(new(0,1.96f,0),new(3.7f,.22f,3.7f),Iron);
                m.Profile(Oak,180,(2,1.74f,1.74f,0),(5.25f,1.74f,1.74f,0));
                for(int j=0;j<3;j++)
                    m.Profile(Iron,180,(2.3f+j*1.26f,1.8f,1.8f,0),(2.44f+j*1.26f,1.8f,1.8f,0));
                m.Profile(Clay,180,(5.2f,2,2,0),(5.35f,2,2,0),(6.25f,.01f,.01f,0));
            }
            else if (rooftop!=Rooftop.None)
            {
                for(int i=-1;i<=1;i+=2)
                {
                    m.Space(new(i*width*.22f,y,-i*depth*.16f));
                    if (rooftop==Rooftop.Vents)
                    {
                        m.Box(new(0,.52f,0),new(2.3f,1.1f,1.5f),Stone,.09f);
                        for(int j=0;j<4;j++) m.Box(new(0,.23f+j*.18f,.76f),new(1.92f,.09f,.07f),Iron);
                        m.Box(new(0,1.09f,0),new(2.43f,.13f,1.65f),Slate);
                    }
                    else
                    {
                        m.Box(new(0,1.28f,0),new(1.15f,2.56f,.85f),Clay);
                        m.Box(new(0,2.56f,0),new(1.38f,.24f,1.06f),Cream);
                        for(int s=-1;s<=1;s+=2)
                            m.Box(new(s*.32f,2.9f,0),new(.38f,.58f,.38f),Iron,.07f);
                    }
                }
            }
        }
    }
}
