using UnityEngine;

namespace ProteinUnderground.World
{
    // The local origin is the centre of the green. East is towards Main Street.
    public sealed class WillowGreen : GeneratedModel
    {
        const int Grass=0x86AC58, Pine=0x275451, Mint=0x4E957F, Honey=0xEDA739,
            Oak=0xAF6D3C, Bark=0x78452F, Cream=0xFFF0CA, Brick=0xC0573B, Iron=0x354350,
            Gravel=0xDFC095, Moss=0x396F47, Leaf=0x689840, Lake=0x439FAE;
        static readonly int[] Sides={-1,1};
        public Material lettering;
        DayNightLighting clock;
        readonly System.Collections.Generic.List<Light> lights=new();
        protected override string[] PlaceholderNames => System.Array.Empty<string>();
        public void Rebuild()=>RebuildModel();

        void Block(Vector3 center,Vector3 size)
        {
            var box=model.gameObject.AddComponent<BoxCollider>();
            box.center=center;
            box.size=size;
        }

        protected override void Sculpt()
        {
            lights.Clear();
            clock=FindAnyObjectByType<DayNightLighting>();
            Street();
            Welcome();
            m.Batch("West street and garden paths");
            Pavilion();
            Pond();
            m.Batch("Bandstand and duck pond");
            foreach(int s in Sides)
            {
                for(int i=0;i<6;i++) Tree(-9,(-55+i*8)*s,i);
                Tree(-8,5*s,1);
                Tree(-7.8f,16*s,2);
                Tree(7,17*s,3);
                Tree(7,3.8f*s,4);
                Bench(3.4f,5*s,1);
                Bench(-4.5f,5*s,-1);
                Garden(7.76f,10*s);
                Garden(-8.15f,10*s);
                for(int j=0;j<5;j++) Lamp(10.5f,s*(4+j*12));
                Lamp(-3.8f,s*17);
                m.Batch("Trees and park furniture");
            }
        }

        void Street()
        {
            // Cross streets used to terminate at x=-60. Both now lead into the green.
            m.Box(new(15,.018f,0),new(8,.036f,116),0x474851,0);
            for(int i=-14;i<=14;i++)
                if(Mathf.Abs(Mathf.Abs(i*4)-25)>4)
                    m.Box(new(15,.04f,i*4),new(.12f,.008f,1.86f),0xFFDA72,0);
            foreach(int s in Sides)
            {
                m.Box(new(21.5f,.017f,25*s),new(5,.034f,8),0x474851,0);
                for(int i=0;i<9;i++)
                    m.Box(new(20,.047f,25*s+i*.83f-3.3f),new(1.65f,.01f,.4f),Cream,0);
                m.Box(new(4,2.9f,64*s),new(32.6f,5.8f,.8f),Moss,.17f);
                Block(new(4,3,64*s),new(32.6f,6,.8f));
                for(int i=0;i<30;i++)
                {
                    float z=s*(1+2*i);
                    m.Box(new(9.76f,.044f,z),new(2.48f,.088f,1.99f),i%3==0?0xDBCAAA:0xD8C4A2,.02f);
                    if(Mathf.Abs(z-25*s)>4)
                        m.Box(new(20,.04f,z),new(2,.08f,1.99f),0xD8C4A2,.02f);
                }
            }
            m.Box(new(-.8f,.012f,0),new(18.6f,.024f,40),Grass,0);
            m.Box(new(0,.024f,6.85f),new(3,.048f,26.3f),Gravel,0);
            m.Box(new(0,.024f,-16.85f),new(3,.048f,6.3f),Gravel,0);
            m.Box(new(-11,1.25f,0),new(1.24f,2.5f,127),Moss,.19f);
            Block(new(-11,1.25f,0),new(1.24f,2.5f,127));
            for(int i=-21;i<=21;i++)
                m.Oval(new(-11,2.49f,i*3),new(.79f,.53f,1.76f),Leaf,10);
            foreach(int z in new[]{-18,0,18})
                m.Box(new(.5f,.029f,z),new(16,.058f,2.55f),Gravel,0);
            m.Box(new(-6,.022f,0),new(2.2f,.044f,36),Gravel,0);
            foreach(int s in Sides)
            {
                m.Box(new(0,.027f,s*5.95f),new(12,.054f,1.92f),Gravel,0);
                m.Box(new(5.8f,.022f,s*9),new(2,.044f,18),Gravel,0);
            }
        }

        void Pavilion()
        {
            m.Space(new(0,0,12));
            m.Profile(Brick,180,(.03f,3.5f,3.5f,0),(.17f,3.5f,3.5f,0),(.18f,.01f,.01f,0));
            m.Profile(Oak,180,(.16f,3.3f,3.3f,0),(.27f,3.3f,3.3f,0),(.27f,.01f,.01f,0));
            Block(new(0,.126f,12),new(5.95f,.25f,5.95f));
            for(int i=0;i<8;i++)
            {
                var p=Quaternion.Euler(0,22.5f+45*i,0)*Vector3.forward*2.94f;
                m.Box(p+Vector3.up*1.77f,new(.2f,3.16f,.2f),Cream);
                foreach(float h in new[]{.56f,3.06f}) m.Box(p+Vector3.up*h,new(.34f,.52f,.34f),Pine);
                Block(p+new Vector3(0,1.7f,12),new(.3f,3.4f,.3f));
                m.Tube(Honey,.07f,p*1.26f+Vector3.up*3.55f,p*.85f+Vector3.up*4.1f,Vector3.up*5.36f);
            }
            m.Profile(Pine,180,(3.22f,.01f,.01f,0),(3.22f,3.85f,3.85f,0),(3.52f,3.85f,3.85f,0));
            m.Profile(Mint,180,(3.51f,3.86f,3.86f,0),(4.1f,2.5f,2.5f,0),(5.35f,.06f,.06f,0));
            m.Profile(Cream,180,(3.31f,3.9f,3.9f,0),(3.46f,3.9f,3.9f,0));
            m.Oval(Vector3.up*5.46f,Vector3.one*.24f,Honey,16);
            m.Oval(Vector3.up*2.97f,Vector3.one*.34f,0xFFD97B,16);
            m.Space(Vector3.zero);
        }

        void Pond()
        {
            m.Space(new(0,0,-10));
            m.Oval(new(0,.03f,0),new(4.34f,.1f,3.52f),Lake,40);
            for(int i=0;i<30;i++)
            {
                float a=i*12*Mathf.Deg2Rad;
                m.Oval(new(4.25f*Mathf.Sin(a),.16f,3.48f*Mathf.Cos(a)),new(.57f,.3f,.46f),
                    i%3==0?0xB9AE98:0x9D9991,12,new(0,i*12,0));
            }
            // Follow the curved banks with short strips so the corners of the path stay clear.
            for(int i=-3;i<=3;i++)
                Block(new(0,.24f,-10+i),new(9*Mathf.Sqrt(1-i*i/14f),.48f,1.05f));
            for(int i=0;i<3;i++)
            {
                var p=new Vector3(-1.5f+i*1.32f,.18f,.55f-i*.52f);
                m.Oval(p,new(.49f,.27f,.31f),Cream,16);
                m.Oval(p+new Vector3(.27f,.33f,0),Vector3.one*.24f,i==2?Pine:Honey,16);
                m.Oval(p+new Vector3(.51f,.29f,0),new(.16f,.06f,.12f),0xFF9134);
                foreach(int s in Sides) m.Oval(p+new Vector3(.37f,.38f,.19f*s),Vector3.one*.036f,Iron);
                m.Oval(p+new Vector3(-.85f,-.065f,0),new(.45f,.013f,.06f),0x9CD9CE);
            }
            for(int i=0;i<7;i++)
            {
                var p=new Vector3(Mathf.Sin(i*1.7f)*2.9f,.14f,Mathf.Cos(i*1.7f)*2.35f);
                m.Oval(p,new(.39f,.03f,.31f),Moss);
                if(i%2==0) m.Oval(p+Vector3.up*.11f,new(.17f,.11f,.17f),0xFFA0A1);
            }
            m.Space(Vector3.zero);
        }

        void Tree(float x,float z,int index)
        {
            Vector3 p=new(x,0,z);
            float h=3.4f+index%3*.67f;
            m.Tube(Bark,.32f,p,p+Vector3.up*h);
            Block(p+Vector3.up*1.6f,new(.65f,3.2f,.65f));
            foreach(int s in Sides)
            {
                m.Tube(Bark,.15f,p+Vector3.up*2,p+new Vector3(s*1.1f,h,0));
                m.Oval(p+new Vector3(s*1.09f,h+.47f,.28f*s),new(1.54f,1.58f,1.62f),index%3==0?0xD57C3C:Moss,14);
            }
            m.Oval(p+Vector3.up*(h+1.56f),new(2.16f,2.28f,2.06f),index%3==0?Honey:Leaf,16);
        }

        void Garden(float x,float z)
        {
            m.Box(new(x,.18f,z),new(1.27f,.36f,3.38f),Brick,.08f);
            Block(new(x,.32f,z),new(1.27f,.64f,3.38f));
            for(int i=0;i<8;i++)
            {
                var p=new Vector3(x,.44f,z-1.4f+i*.4f);
                m.Oval(p,new(.54f,.36f,.37f),Leaf);
                foreach(int s in Sides) m.Oval(p+new Vector3(.19f*s,.32f,.08f*s),Vector3.one*.14f,
                    i%2==0?Cream:s>0?Honey:0xDE4E63);
            }
        }

        void Bench(float x,float z,int side)
        {
            m.Space(new(x,0,z),-side*90);
            foreach(int s in Sides) m.Box(new(s*.92f,.37f,0),new(.13f,.73f,.69f),Pine);
            for(int j=0;j<4;j++) m.Box(new(0,.52f,-.3f+j*.2f),new(2.54f,.11f,.18f),Oak);
            for(int j=0;j<3;j++) m.Box(new(0,.76f+.19f*j,-.34f),new(2.54f,.16f,.11f),Oak);
            Block(new(x,.59f,z),new(.82f,1.18f,2.54f));
            m.Space(Vector3.zero);
        }

        void Lamp(float x,float z)
        {
            var p=new Vector3(x,0,z);
            m.Tube(Iron,.09f,p,p+Vector3.up*3.22f);
            m.Oval(p+Vector3.up*3.42f,Vector3.one*.33f,0xFFE3A0,16);
            m.Box(p+Vector3.up*3.13f,new(.52f,.14f,.52f),Pine);
            Block(p+Vector3.up*1.6f,new(.2f,3.2f,.2f));
            if (!Application.isPlaying) return;
            var go=new GameObject("Park lamp"){hideFlags=HideFlags.DontSave};
            go.transform.SetParent(model,false);
            go.transform.localPosition=p+Vector3.up*3.06f;
            var lamp=go.AddComponent<Light>();
            lamp.range=9;
            lamp.intensity=4;
            lamp.color=new(1,.77f,.49f);
            lamp.enabled=clock && clock.LampsOn;
            lights.Add(lamp);
        }

        void Update()
        {
            if (!clock || lights.Count==0 || lights[0].enabled==clock.LampsOn) return;
            foreach(var lamp in lights) lamp.enabled=clock.LampsOn;
        }

        void Welcome()
        {
            m.Space(new(8,0,0),90);
            foreach(int s in Sides)
            {
                m.Box(new(1.94f*s,1.81f,0),new(.22f,3.62f,.22f),Pine);
                m.Box(new(1.94f*s,.44f,0),new(.53f,.88f,.53f),Brick);
                m.Oval(new(1.94f*s,3.77f,0),Vector3.one*.19f,Honey);
                Block(new(8,1.82f,1.94f*s),new(.51f,3.64f,.51f));
            }
            m.Box(new(0,3.12f,0),new(4.35f,.96f,.28f),Cream,.09f);
            m.Box(new(0,3.12f,.14f),new(4.18f,.79f,.14f),Pine,.055f);
            var go=new GameObject("Park sign"){hideFlags=HideFlags.DontSave};
            go.transform.SetParent(model,false);
            go.transform.localPosition=new(8.22f,3.12f,0);
            go.transform.localRotation=Quaternion.Euler(0,-90,0);
            var label=go.AddComponent<TextMesh>();
            label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize=64;
            label.fontStyle=FontStyle.Bold;
            label.characterSize=.066f;
            label.anchor=TextAnchor.MiddleCenter;
            label.color=new Color(1,.94f,.76f);
            label.text="WILLOW GREEN";
            go.GetComponent<MeshRenderer>().sharedMaterial=lettering?lettering:label.font.material;
            m.Space(Vector3.zero);
        }
    }
}
