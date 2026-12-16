using UnityEngine;

namespace ProteinUnderground.World
{
    public sealed partial class ModularEstate
    {
        const int Enamel = 0x11645C, Velvet = 0xA2183F, Gilt = 0xFFD273;

        void CeremonialFacade()
        {
            // Keep all ornament above the original footprint and the porch steps.
            m.Space(new(0,0,1.4f));
            m.Profile(Ivory,180,(8,3.36f,3.36f,0),(11.36f,3.36f,3.36f,0),
                (11.62f,3.68f,3.68f,0),(11.84f,3.68f,3.68f,0));
            m.Profile(Enamel,180,(11.83f,3.56f,3.56f,0),(12.83f,3.4f,3.4f,0),
                (13.87f,2.84f,2.84f,0),(14.7f,1.98f,1.98f,0),(15.27f,.74f,.74f,0),(15.31f,.01f,.01f,0));
            m.Profile(Brass,180,(11.72f,3.77f,3.77f,0),(11.96f,3.77f,3.77f,0));
            for(int i=0;i<16;i++)
            {
                float a=i*22.5f;
                var radial=Quaternion.Euler(0,a,0)*Vector3.forward;
                Vector3 At(float y,float r) => Vector3.up*y+radial*r;
                m.Tube(Gilt,.065f,At(11.86f,3.56f),At(12.83f,3.4f),At(13.87f,2.84f),At(14.7f,1.98f),At(15.27f,.74f));
                m.Box(At(10.47f,3.34f),new(.92f,1.78f,.19f),Tile,.08f,new(0,a,0));
                m.Box(At(10.47f,3.44f),new(.67f,1.54f,.08f),Lake,.035f,new(0,a,0));
                m.Box(At(10.47f,3.5f),new(.08f,1.54f,.08f),Brass,.02f,new(0,a,0));
            }
            Finial(15.2f);
            foreach (int s in Sides)
            {
                if (twinTowers)
                {
                    float peak=9.49f+(roof switch { Crown.Chateau=>2.82f, Crown.Copper=>2.2f, Crown.Tuscan=>1.6f, _=>.63f });
                    m.Space(new(6.25f*s,0,.85f));
                    Finial(peak);
                    m.Space(new(6.25f*s,8.05f,6.32f));
                    for(int i=0;i<12;i++)
                    {
                        float a=i*30;
                        m.Box(Quaternion.Euler(0,0,a)*Vector3.up*.77f,new(.08f,.24f,.08f),Brass,.025f,new(0,0,a));
                    }
                }
                m.Space(new(s*3.06f,0,7.26f));
                float height=portico==Entrance.Loggia ? 3.65f : 7.47f;
                foreach(float y in new[]{.85f,1.04f,height-.6f})
                    m.Profile(Brass,180,(y-.07f,.39f,.39f,0),(y+.07f,.39f,.39f,0));
                if(portico==Entrance.Loggia) continue;
                m.Space(new(s*3.06f,0,7.84f));
                m.Box(new(0,6.9f,0),new(1.62f,.13f,.16f),Brass);
                m.Box(new(0,5.53f,0),new(1.23f,2.68f,.09f),Velvet);
                m.Panel(new(-.615f,4.2f,.04f),new(-.01f,3.56f,.04f),new(.01f,3.56f,.04f),new(.615f,4.2f,.04f),Velvet);
                foreach(int t in Sides)
                    m.Tube(Gilt,.037f,new(.53f*t,6.87f,.07f),new(.53f*t,4.24f,.07f),new(0,3.68f,.07f));
                // Gilded broccoli insignia on each standard.
                m.Box(new(0,5.14f,.09f),new(.18f,.59f,.07f),Gilt);
                for(int j=-1;j<=1;j++)
                    m.Oval(new(j*.22f,j==0?5.72f:5.52f,.11f),new(.22f,.24f,.055f),Gilt,12);
            }
            m.Space(Vector3.zero);
            for(int i=0;i<3;i++)
            {
                float d=3.96f-i*.43f;
                m.Box(new(0,.16f*(i+1),5+d/2),new(2.35f,.025f,d),Velvet,0);
                foreach(int s in Sides)
                    m.Box(new(1.07f*s,.16f*(i+1)+.016f,5+d/2),new(.063f,.012f,d),Gilt,0);
            }
            m.Batch("Gilded rotunda and ceremonial entrance");
        }

        void Finial(float y)
        {
            m.Profile(Brass,180,(y,.76f,.76f,0),(y+.23f,.76f,.76f,0),(y+.42f,.34f,.34f,0),
                (y+1.92f,.015f,.015f,0));
            m.Oval(new(0,y+.77f,0),Vector3.one*.42f,Gilt,18);
        }
    }
}
