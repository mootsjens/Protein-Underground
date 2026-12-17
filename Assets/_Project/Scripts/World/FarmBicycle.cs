using UnityEngine;

namespace ProteinUnderground.World
{
    public sealed class FarmBicycle : GeneratedModel
    {
        const int Rubber=0x312d32, Rim=0xc6c4ac, Paint=0x38877d, Rust=0xa85532, Leather=0x804326;
        protected override string[] PlaceholderNames => System.Array.Empty<string>();
        readonly Transform[] wheels = new Transform[2], pedals = new Transform[2];
        Transform fork, crank, stand;
        float roll;
        public float Phase { get; private set; }
        public void Rebuild() => RebuildModel();

        protected override void Sculpt()
        {
            for (int i=0;i<2;i++)
            {
                for (int j=0;j<32;j++)
                {
                    float a=j*Mathf.PI/16;
                    Vector3 radial=new(0,Mathf.Cos(a),Mathf.Sin(a));
                    Vector3 next=new(0,Mathf.Cos(a+Mathf.PI/16),Mathf.Sin(a+Mathf.PI/16));
                    var overlap=(next-radial)*.022f;
                    m.Tube(Rubber,.032f,radial*.307f-overlap,next*.307f+overlap);
                    m.Tube(Rim,.014f,radial*.279f-overlap,next*.279f+overlap);
                    if(j%2==0) m.Tube(0x737377,.004f,Vector3.zero,radial*.28f);
                }
                m.Oval(Vector3.zero,new(.087f,.042f,.042f),Rim);
                m.Box(new(0,.2f,0),new(.02f,.055f,.079f),0xffae32,.009f);
                wheels[i]=m.Batch("Spoked wheel");
                wheels[i].localPosition=new(0,.34f,i==0 ? -.53f : .53f);
            }
            Vector3 hub=new(0,.32f,.04f), seat=new(0,.78f,-.13f), neck=new(0,.84f,.37f);
            m.Tube(Paint,.033f,seat,hub,neck);
            m.Tube(Paint,.026f,seat,new Vector3(0,.65f,.19f),neck);
            m.Tube(Rust,.035f,hub,Vector3.Lerp(hub,neck,.14f));
            m.Tube(Rim,.021f,seat,new Vector3(0,.87f,-.15f));
            m.Oval(new(0,.87f,-.15f),new(.115f,.042f,.147f),Leather,14);
            m.Oval(new(0,.866f,-.036f),new(.054f,.034f,.119f),Leather);
            for(int s=-1;s<=1;s+=2)
            {
                m.Tube(Paint,.016f,seat,new Vector3(.071f*s,.34f,-.53f),hub);
                m.Tube(Rim,.011f,new Vector3(.055f*s,.34f,-.54f),new Vector3(.072f*s,.724f,-.65f));
                m.Box(new(.06f*s,.728f,-.52f),new(.051f,.025f,.46f),0xbe8549,.007f);
            }
            m.Box(new(0,.681f,-.74f),new(.095f,.072f,.049f),0xe64224);
            m.Box(new(.081f,.338f,-.237f),new(.035f,.1f,.59f),Paint);
            m.Oval(new(.079f,.32f,.04f),new(.033f,.101f,.101f),Rust,16);
            m.Batch("Edda's step-through");
            m.Tube(Rubber,.012f,Vector3.zero,new Vector3(-.23f,-.32f,-.16f));
            stand=m.Batch("Kickstand");
            stand.localPosition=hub;
            for(int i=0;i<2;i++)
            {
                m.Box(Vector3.zero,new(.132f,.026f,.081f),Rubber,.009f);
                pedals[i]=m.Batch("Pedal");
                int s=i*2-1;
                // The crank is built separately below so the pedals stay level.
                pedals[i].localPosition=hub+new Vector3(s*.126f,s*.153f,0);
            }
            for(int s=-1;s<=1;s+=2)
                m.Tube(Rim,.017f,new Vector3(.096f*s,0,0),new Vector3(.096f*s,.153f*s,0));
            crank=m.Batch("Crank");
            crank.localPosition=hub;

            m.Space(new(0,0,-.42f));
            for(int s=-1;s<=1;s+=2)
            {
                m.Tube(Paint,.02f,neck,new Vector3(.065f*s,.34f,.53f));
                m.Tube(Rim,.018f,new Vector3(0,1.124f,.387f),new Vector3(s*.24f,1.124f,.387f),new Vector3(s*.31f,1.124f,.32f));
                m.Box(new(s*.266f,1.124f,.33f),new(.152f,.049f,.052f),Leather,.023f);
                m.Box(new(s*.197f,.909f,.571f),new(.019f,.235f,.284f),0xb67436,.008f);
                for(int j=0;j<5;j++)
                    m.Box(new(0,.81f+j*.047f,.134f*s+.57f),new(.407f,.042f,.022f),j%2==0 ? 0xe2ac61 : 0xcf914c,.008f);
            }
            m.Box(new(0,.79f,.571f),new(.4f,.035f,.28f),Leather);
            foreach(int s in new[]{-1,1})
            {
                m.Box(new(s*.197f,1.037f,.571f),new(.028f,.031f,.302f),0x9d612c,.01f);
                m.Box(new(0,1.037f,.571f+s*.136f),new(.391f,.031f,.028f),0x9d612c,.01f);
                for(int j=0;j<3;j++)
                    m.Box(new(s*.209f,.838f+j*.072f,.571f),new(.01f,.016f,.27f),Leather,0);
            }
            m.Tube(Rim,.019f,neck,new Vector3(0,1.124f,.387f));
            m.Oval(new(.169f,1.162f,.389f),new(.044f,.034f,.044f),0xe6ac3b);
            m.Oval(new(0,.742f,.702f),new(.06f,.06f,.046f),0xffecaa);
            fork=m.Batch("Basket, bell and handlebars");
            fork.localPosition=new(0,0,.42f);
            wheels[1].SetParent(fork,true);
            Pose(0,0,false);
        }

        public Vector3 Grip(int side) => fork.TransformPoint(new(side*.264f,1.14f,-.09f));
        public Vector3 Pedal(int i) => pedals[i].position;

        public void Pose(float metres,float steer,bool riding)
        {
            if (!fork) return;
            roll=Mathf.Repeat(roll+metres/.34f,Mathf.PI*2);
            Phase=Mathf.Repeat(Phase+metres*1.24f,Mathf.PI*2);
            fork.localRotation=Quaternion.Euler(0,steer*19,0);
            crank.localRotation=Quaternion.Euler(Phase*Mathf.Rad2Deg,0,0);
            stand.localRotation=Quaternion.Euler(riding ? 113 : 0,0,0);
            for(int i=0;i<2;i++)
            {
                wheels[i].localRotation=Quaternion.Euler(roll*Mathf.Rad2Deg,0,0);
                pedals[i].localPosition=crank.localPosition+crank.localRotation*new Vector3(.126f,.153f,0)*(i*2-1);
            }
        }
    }
}
