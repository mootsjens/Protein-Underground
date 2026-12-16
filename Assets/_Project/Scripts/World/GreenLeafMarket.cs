using UnityEngine;

namespace ProteinUnderground.World
{
    // Origin at the old co-op frontage, facing local +Z. The centre aisle leads to Fern.
    public sealed class GreenLeafMarket : GeneratedModel
    {
        public Material lettering;
        public static readonly Vector3 Entrance=new(7,0,35.5f);
        public static readonly Vector3 Cashier=new(0,.065f,-7.68f);
        const int Pine=0x18564B, Sage=0x78AC71, Mint=0xA6D59C, Cream=0xFFF3D3,
            Tile=0xBA4B32, Clay=0xDC7344, Gold=0xFFBE45, Oak=0xAE6B3A, Wood=0x744130, Ink=0x293C48;
        static readonly int[] Sides={-1,1};
        protected override string[] PlaceholderNames => System.Array.Empty<string>();
        public void Rebuild()=>RebuildModel();

        void Block(Vector3 center,Vector3 size)
        {
            var b=model.gameObject.AddComponent<BoxCollider>();
            b.center=center;
            b.size=size;
        }

        void Wall(Vector3 p,Vector3 size,int colour)
        {
            m.Box(p,size,colour);
            Block(p,size);
        }

        protected override void Sculpt()
        {
            Wall(new(0,.032f,-5),new(8.6f,.064f,10.2f),Cream);
            for(int i=0;i<10;i++)
                for(int j=0;j<12;j++)
                    m.Box(new((i-4.5f)*.82f,.066f,-.49f-.82f*j),new(.812f,.008f,.812f),
                        (i+j)%2==0?0xEBD7B3:0xFAEBD0,0);
            Wall(new(0,2,-10),new(8.6f,4,.22f),Sage);
            Wall(new(0,4,-5),new(8.72f,.18f,10.44f),Cream);
            Wall(new(0,3.52f,0),new(8.6f,1.02f,.27f),Pine);
            foreach(int s in Sides)
            {
                Wall(new(s*4.2f,2,-5),new(.22f,4,10),Sage);
                for(int i=0;i<14;i++)
                    m.Box(new(s*4.32f,.18f+i*.27f,-5),new(.07f,.265f,10),i%3==1?0x85B879:Sage);
                foreach(float z in new[]{0,-5,-10})
                    m.Box(new(s*4.23f,2,z),new(.38f,4,.36f),Cream);
                // Open glass bays with a solid sill and frame, flanking a step-free entrance.
                float x=s*2.84f;
                Block(new(x,1.56f,0),new(2.87f,3.12f,.27f));
                m.Box(new(x,.43f,0),new(2.89f,.86f,.31f),Pine);
                foreach(float y in new[]{.85f,2.43f,3})
                    m.Box(new(x,y,.03f),new(2.91f,.15f,.36f),Cream);
                foreach(float post in new[]{1.45f,2.84f,4.18f})
                    m.Box(new(post*s,1.86f,0),new(.15f,2.4f,.28f),Cream);
                m.Box(new(1.41f*s,1.55f,0),new(.19f,3.1f,.49f),Gold);
                m.Box(new(x,.65f,.32f),new(2.37f,.4f,.49f),Oak);
                Block(new(x,.44f,.32f),new(2.37f,.86f,.49f));
                for(int j=-3;j<=3;j++)
                {
                    m.Oval(new(x+j*.31f,.93f,.32f),new(.26f,.23f,.22f),Pine);
                    m.Oval(new(x+j*.31f,1.11f,.34f),Vector3.one*.12f,j%2==0?Gold:0xF15258);
                }
                // Gable, tiled overhang and bargeboards.
                m.Space(new(0,0,s>0?0:-10),s>0?0:180);
                m.Panel(new(-4.31f,4,0),new(4.31f,4,0),new(.01f,6.37f,0),new(-.01f,6.37f,0),Mint);
                foreach(int t in Sides)
                    m.Box(new(2.32f*t,5.1f,.51f),new(5.47f,.27f,.24f),Cream,.04f,new(0,0,-t*28));
                m.Space(Vector3.zero);
                m.Box(new(s*2.32f,5.1f,-5),new(5.37f,.24f,11),Tile,.055f,new(0,0,-s*28));
                for(int j=0;j<10;j++)
                    m.Box(new(s*.49f*j,6.48f-.26f*j,-5),new(.19f,.18f,11.05f),Clay,.07f);
                m.Box(new(s*4.68f,3.88f,-5),new(.22f,.27f,11),Pine);
            }
            for(int j=-5;j<=5;j++)
            {
                int cloth=j%2==0?Pine:Cream;
                m.Box(new(j*.76f,3.07f,.78f),new(.762f,.12f,1.66f),cloth,.02f,new(15,0,0));
                m.Box(new(j*.76f,2.76f,1.55f),new(.762f,.32f,.12f),cloth,.055f);
            }
            m.Box(new(0,3.89f,.25f),new(7.24f,1.09f,.22f),Pine,.1f);
            m.Box(new(0,3.89f,.36f),new(6.98f,.91f,.09f),Cream);
            Sign("GREEN LEAF CO-OP",new(0,3.91f,.42f),.092f,Pine);
            foreach(int s in Sides)
                m.Oval(new(s*.32f,5,.11f),new(.31f,.74f,.13f),Pine,18,new(0,0,-s*38));
            m.Batch("Green Leaf cottage");
            Interior();
            m.Batch("Shop fittings");
        }

        void Interior()
        {
            m.Box(new(0,.079f,-1),new(2.63f,.015f,1.39f),Pine);
            for(int j=-3;j<=3;j++) m.Box(new(j*.33f,.089f,-1),new(.035f,.007f,1.15f),Sage);
            m.Box(new(0,2.96f,-9.78f),new(6,.78f,.16f),Pine);
            Sign("Plants. Peace. Compliance.",new(0,2.95f,-9.68f),.053f,Cream);
            foreach(int s in Sides)
            {
                for(int i=0;i<2;i++)
                {
                    float z=-3.19f-i*3.74f;
                    m.Space(new(s*3.59f,0,z),-90*s);
                    m.Box(new(0,1.34f,-.35f),new(3.35f,2.55f,.13f),Wood);
                    foreach(int t in Sides) m.Box(new(t*1.64f,1.34f,0),new(.12f,2.55f,.91f),Oak);
                    for(int j=0;j<5;j++)
                    {
                        float y=.25f+j*.55f;
                        m.Box(new(0,y,0),new(3.34f,.1f,.94f),Oak);
                        if (j==4) break;
                        for(int k=0;k<10;k++)
                        {
                            float x=(k-4.5f)*.31f;
                            int pack=(j+i+k/5)%3;
                            int colour=pack==0?Cream:pack==1?0x7FC396:0xE9BD70;
                            m.Box(new(x,y+.245f,.15f),new(.27f,.39f,.33f),colour);
                            m.Box(new(x,y+.23f,.324f),new(.2f,.13f,.025f),pack==0?Sage:Pine,.01f);
                            m.Box(new(x,y+.454f,.15f),new(.13f,.043f,.19f),Cream);
                        }
                    }
                    m.Space(Vector3.zero);
                    Block(new(s*3.59f,1.34f,z),new(.95f,2.6f,3.46f));
                }
                float bx=1.84f*s;
                Wall(new(bx,.52f,-3.12f),new(1.05f,.9f,2.7f),Oak);
                for(int j=-1;j<=1;j++)
                {
                    float z=-3.12f+j*.87f;
                    m.Box(new(bx,1,z),new(1.1f,.24f,.85f),Wood);
                    for(int k=-1;k<=1;k++)
                        for(int l=-1;l<=1;l++)
                        {
                            var p=new Vector3(bx+k*.31f,1.19f,z+l*.26f);
                            m.Oval(p,Vector3.one*.168f,j==0?Gold:j==s?0xDC4937:Sage,12);
                            m.Oval(p+Vector3.up*.16f,new(.078f,.032f,.045f),Pine,8);
                        }
                }
                m.Box(new(s*2.56f,1.18f,-9.66f),new(1.84f,2.24f,.38f),Mint);
                for(int i=0;i<4;i++)
                {
                    float y=.45f+i*.48f;
                    m.Box(new(s*2.56f,y,-9.42f),new(1.92f,.09f,.62f),Oak);
                    for(int k=-2;k<=2;k++)
                    {
                        float x=s*2.56f+k*.34f;
                        m.Box(new(x,y+.22f,-9.32f),new(.3f,.34f,.29f),i%2==0?Cream:Gold);
                        m.Box(new(x,y+.24f,-9.17f),new(.23f,.15f,.024f),s>0?Pine:Tile,.008f);
                    }
                }
                Block(new(s*2.56f,1.16f,-9.55f),new(1.94f,2.3f,.87f));
            }
            foreach(float z in new[]{-2.4f,-6.22f})
            {
                m.Tube(Ink,.038f,new(0,3.92f,z),new(0,3.39f,z));
                m.Oval(new(0,3.23f,z),new(.45f,.23f,.45f),Pine,18);
                m.Oval(new(0,3.09f,z),new(.32f,.17f,.32f),0xFFDF88,18);
                var go=new GameObject("Pendant light"){hideFlags=HideFlags.DontSave};
                go.transform.SetParent(model,false);
                go.transform.localPosition=new(0,2.91f,z);
                var light=go.AddComponent<Light>();
                light.range=7;
                light.intensity=4;
                light.color=new(1,.87f,.69f);
            }
        }

        void Sign(string text,Vector3 p,float size,int rgb)
        {
            var go=new GameObject("Market lettering"){hideFlags=HideFlags.DontSave};
            go.transform.SetParent(model,false);
            go.transform.localPosition=p;
            go.transform.localRotation=Quaternion.Euler(0,180,0);
            var label=go.AddComponent<TextMesh>();
            label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize=64;
            label.fontStyle=FontStyle.Bold;
            label.characterSize=size;
            label.anchor=TextAnchor.MiddleCenter;
            label.color=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            label.text=text;
            go.GetComponent<MeshRenderer>().sharedMaterial=lettering?lettering:label.font.material;
        }
    }
}
