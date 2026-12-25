using ProteinUnderground.Progress;
using UnityEngine;
using UnityEngine.AI;

namespace ProteinUnderground.World
{
    // The west gate is centred on Maple Square's east path.
    public sealed class CrownPark : GeneratedModel
    {
        public Material lettering;
        const int Pine=0x164D4A, Gold=0xFFB938, Cream=0xFFF0C8, Hedge=0x316747,
            Ink=0x243345, Stone=0xBEA588;
        protected override string[] PlaceholderNames => System.Array.Empty<string>();
        protected override bool HidesPeople => true;
        Transform gate;
        BoxCollider barrier;
        NavMeshObstacle obstacle;
        TextMesh status;
        float travel;
        bool open;
        public void Rebuild() => RebuildModel();

        void Block(Vector3 p, Vector3 size)
        {
            var box=model.gameObject.AddComponent<BoxCollider>();
            box.center=p;
            box.size=size;
        }

        void Boundary(Vector3 p,Vector3 size)
        {
            m.Box(p,size,Hedge,.19f);
            Block(p+Vector3.up,size+Vector3.up*2);
        }

        protected override void Sculpt()
        {
            m.WindowGlass(0xFFDA79, 0);
            Boundary(new(35,1.9f,23.5f),new(70.6f,3.8f,.68f));
            Boundary(new(35,1.9f,-23.5f),new(70.6f,3.8f,.68f));
            Boundary(new(70,1.9f,0),new(.68f,3.8f,47));
            Boundary(new(0,1.9f,20.5f),new(.65f,3.8f,6));
            m.Box(new(-5,.022f,0),new(10,.044f,3),Stone);
            m.Box(new(25.5f,.025f,0),new(51,.05f,8),0x505057);
            for(int i=0;i<14;i++) m.Box(new(1.5f+i*3,.056f,0),new(1.6f,.01f,.1f),Cream,0);
            foreach(int s in new[]{-1,1})
            {
                for(int i=0;i<26;i++)
                    m.Box(new(1+2*i,.04f,s*4.75f),new(1.985f,.08f,1.5f),Cream,.02f);
                for(int i=0;i<3;i++)
                {
                    float x=4+i*22;
                    var p=new Vector3(x,0,s*7.5f);
                    Block(p+Vector3.up*1.35f,new(.7f,2.7f,.7f));
                    m.Tube(0x845331,.34f,p,p+Vector3.up*3.64f);
                    for(int j=0;j<3;j++)
                        m.Oval(p+Vector3.up*(3.4f+j*1.33f),new(1.75f-j*.34f,1.43f,1.75f-j*.34f),j%2==0?0x468155:0x659748,14);
                    var lamp=new Vector3(x,0,s*4.17f);
                    m.StreetLight(lamp + Vector3.up * 3.1f);
                    m.Tube(Ink,.093f,lamp,lamp+Vector3.up*3.37f);
                    m.Box(lamp+Vector3.up*.4f,new(.39f,.8f,.39f),Pine);
                    m.Oval(lamp+Vector3.up*3.49f,Vector3.one*.37f,0xFFDA79,16);
                    for(int k=0;k<2;k++)
                        m.Box(lamp+Vector3.up*(3.18f+k*.62f),new(.62f,.11f,.62f),Gold);
                    Block(lamp+Vector3.up*1.6f,new(.28f,3.2f,.28f));
                }
            }
            BroccoliMonument();
            m.Space(Vector3.zero);
            foreach(int s in new[]{-1,1})
            {
                float z=s*3.48f;
                Block(new(0,2.6f,z),new(1.34f,5.2f,1.26f));
                m.Box(new(0,2.6f,z),new(1.34f,5.2f,1.26f),Cream);
                for(int i=0;i<10;i++)
                    m.Box(new(0,.26f+i*.51f,z),new(1.4f,.48f,1.31f),Stone);
                foreach(float y in new[]{.5f,3.62f,5.12f})
                    m.Box(new(0,y,z),new(1.64f,.31f,1.53f),Cream);
                m.Oval(new(0,5.73f,z),Vector3.one*.46f,Gold,16);
            }
            m.Box(new(0,4.46f,0),new(.91f,1.72f,6.6f),Pine,.12f);
            foreach(float y in new[]{3.66f,5.26f}) m.Box(new(0,y,0),new(1,.12f,6.6f),Gold);
            Sign("CROWN  PARK",4.78f,.096f);
            status=Sign("",4.06f,.041f);
            m.Batch("Kingpin arch");
            for(int i=-9;i<=9;i++)
            {
                float z=i*.303f;
                m.Box(new(0,1.79f,z),new(.12f,3.58f,.09f),Ink);
                m.Oval(new(0,3.21f,z),new(.1f,.16f,.1f),Gold);
            }
            foreach(float y in new[]{.25f,2.87f,3.5f}) m.Box(new(0,y,0),new(.2f,.15f,5.84f),Gold);
            m.Oval(new(0,1.84f,0),new(.21f,.93f,.93f),Pine,24);
            m.Tube(Gold,.075f,new(-.24f,1.54f,-.47f),new(-.24f,2.13f,-.57f),new(-.24f,1.89f,-.25f),
                new(-.24f,2.33f,0),new(-.24f,1.89f,.25f),new(-.24f,2.13f,.57f),new(-.24f,1.54f,.47f),new(-.24f,1.54f,-.47f));
            gate=m.Batch("Crown gate");
            barrier=gate.gameObject.AddComponent<BoxCollider>();
            barrier.center=new(0,1.8f,0);
            barrier.size=new(.44f,3.6f,5.9f);
            obstacle=gate.gameObject.AddComponent<NavMeshObstacle>();
            obstacle.shape=NavMeshObstacleShape.Box;
            obstacle.center=barrier.center;
            obstacle.size=barrier.size;
            obstacle.carving=true;
            travel=0;
            SetOpen(Application.isPlaying && ProgressDirector.CrownParkOpen);
        }

        void BroccoliMonument()
        {
            m.Space(new(48,0,0));
            Block(new(48,1,0),new(3.1f,2,3.1f));
            m.Profile(Cream,180,(.04f,2,2,0),(.26f,2,2,0),(.35f,1.64f,1.64f,0),(.59f,1.64f,1.64f,0));
            m.Box(new(0,.93f,0),new(1.7f,1.26f,1.7f),Pine);
            m.Box(new(0,1.58f,0),new(1.94f,.19f,1.94f),Cream);
            m.Batch("Crown Avenue and pedestal");

            // Keep the polished finish local to the sculpture, including its branching stalk.
            m.Space(new(48,1.67f,0));
            m.Profile(Gold,180,(0,.61f,.61f,0),(.18f,.64f,.64f,0),(1.17f,.49f,.49f,0),
                (1.72f,.46f,.46f,0),(2.38f,.62f,.62f,0),(3.25f,.27f,.27f,0));
            for(int i=0;i<8;i++)
            {
                var outward=Quaternion.Euler(0,45*i,0)*Vector3.forward;
                Vector3 At(float y,float r) => Vector3.up*y+outward*r;
                m.Tube(i%2==0?0xFFCA49:0xECA027,.215f,At(.78f,.29f),At(1.55f,.3f),
                    At(1.94f,.46f),At(2.47f,1.21f),At(2.97f,1.48f));
                Floret(At(3.1f+.12f*(i%2),1.46f),.88f,i);
            }
            for(int i=0;i<5;i++)
                Floret(new Vector3(0,3.8f,0)+Quaternion.Euler(0,72*i,0)*Vector3.forward*.82f,.93f,i+8);
            Floret(new(0,4.18f,0),.82f,13);
            var statue=m.Batch("Golden Broccoli").GetComponent<MeshRenderer>();
            var polish=new MaterialPropertyBlock();
            polish.SetFloat("_Metallic",.48f);
            polish.SetFloat("_Smoothness",.63f);
            statue.SetPropertyBlock(polish);
        }

        void Floret(Vector3 p,float size,int seed)
        {
            int baseGold=seed%2==0 ? 0xE5981B : 0xF5AA23;
            m.Oval(p,new(size,.82f*size,size),baseGold,16);
            for(int j=0;j<16;j++)
            {
                float y=(j+.5f)/16;
                float radial=Mathf.Sqrt(1-y*y);
                var offset=Quaternion.Euler(0,j*137.5f+seed*43,0)*new Vector3(0,y*.76f,radial);
                int shade=j<6 ? baseGold : j<12 ? 0xFFC642 : 0xFFDC71;
                m.Oval(p+offset*(size*.88f),Vector3.one*(size*(.29f+.035f*(j%3))),shade,10);
            }
        }

        TextMesh Sign(string message,float y,float size)
        {
            var go=new GameObject("Crown Park sign"){hideFlags=HideFlags.DontSave};
            go.transform.SetParent(model,false);
            go.transform.localPosition=new(-.49f,y,0);
            go.transform.localRotation=Quaternion.Euler(0,90,0);
            var t=go.AddComponent<TextMesh>();
            t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.anchor=TextAnchor.MiddleCenter;
            t.fontSize=64;
            t.fontStyle=FontStyle.Bold;
            t.characterSize=size;
            t.text=message;
            go.GetComponent<MeshRenderer>().sharedMaterial=lettering ? lettering : t.font.material;
            return t;
        }

        void SetOpen(bool value)
        {
            open=value;
            status.text=open ? "WELCOME  TO  CROWN  AVENUE" : "LOCKED  •  KINGPIN  REQUIRED";
            status.color=open ? new Color(.65f,1,.76f) : new Color(1,.78f,.3f);
            obstacle.enabled=!open;
            barrier.enabled=true;
        }

        void Update()
        {
            if (!Application.isPlaying || !gate) return;
            if (open!=ProgressDirector.CrownParkOpen) SetOpen(!open);
            if (travel==(open?1:0)) return;
            travel=open ? Mathf.MoveTowards(travel,1,Time.deltaTime/1.6f) : 0;
            gate.localPosition=Vector3.down*(3.9f*Mathf.SmoothStep(0,1,travel));
            barrier.enabled=travel<.98f;
        }
    }
}
