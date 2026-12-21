using System.Collections.Generic;
using ProteinUnderground.Progress;
using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.Base
{
    // Local presentation on each peer. The existing upgrade mask and pose list own these pieces.
    public sealed class GarageDecor : MonoBehaviour
    {
        const int Ink=0x202736, Brass=0xE8A443, Gold=0xFFCE57, Honey=0xFFF189, Cream=0xFFF0CC;
        const int Oak=0xA85833, Walnut=0x67332B, Coral=0xE15137, Cherry=0xAB2639, Teal=0x24898D;
        readonly List<Object> assets = new();
        FarmMesh m;

        internal static void Install(Transform root, ProgressSettings settings)
        {
            for (int i=0; i<settings.Upgrades.Count; i++)
            {
                var entry = settings.Upgrades[i];
                if (!entry || entry.Effect is not (UpgradeEffect.WallDecor or UpgradeEffect.FloorDecor)) continue;
                bool wall = entry.Effect == UpgradeEffect.WallDecor;
                Vector3 size = entry.Id switch
                {
                    "decor_sunset" => new(1.3f,0.9f,0.09f),
                    "decor_gloves" => new(0.68f,0.9f,0.32f),
                    "decor_trophies" => new(1.35f,0.86f,0.36f),
                    "decor_neon" => new(1.5f,0.78f,0.15f),
                    "decor_plant" => new(0.86f,1.36f,0.86f),
                    "decor_radio" => new(0.86f,0.62f,0.32f),
                    "decor_beanbag" => new(1.24f,0.9f,1.22f),
                    "decor_lamp" => new(0.63f,1.78f,0.63f),
                    _ => default
                };
                if (size == Vector3.zero) continue;
                var go = new GameObject(entry.DisplayName);
                go.transform.SetParent(root,false);
                var piece = go.AddComponent<Furniture>();
                piece.WallMounted = wall;
                var footprint = new Footprint(wall ? new Vector2(0,size.z*.5f) : Vector2.zero, new Vector2(size.x,size.z));
                piece.Configure(100+i,entry.DisplayName,footprint,size.y,i);
                var hit = go.AddComponent<BoxCollider>();
                hit.size = size;
                hit.center = wall ? Vector3.forward*(size.z*.5f) : Vector3.up*(size.y*.5f);
                if (!wall)
                {
                    var obstacle = go.AddComponent<UnityEngine.AI.NavMeshObstacle>();
                    obstacle.shape = UnityEngine.AI.NavMeshObstacleShape.Box;
                    obstacle.size = size;
                    obstacle.center = hit.center;
                    obstacle.carving = true;
                }
                go.AddComponent<GarageDecor>().Build(entry.Id);
                piece.SetShown(false);
            }
        }

        void Build(string id)
        {
            m = new FarmMesh(transform,assets);
            switch (id)
            {
                case "decor_sunset": Sunset(); break;
                case "decor_gloves": Gloves(); break;
                case "decor_trophies": Trophies(); break;
                case "decor_neon": Neon(); break;
                case "decor_plant": Palm(); break;
                case "decor_radio": Radio(); break;
                case "decor_beanbag": Beanbag(); break;
                case "decor_lamp": Lamp(); break;
            }
            if (id == "decor_neon")
                m.Batch(name,true).GetComponent<MeshRenderer>().sharedMaterial.SetColor("_EmissionColor",new Color(.08f,.86f,.72f));
            else m.Batch(name,id == "decor_lamp");
            m.Finish();
            m = null;
        }

        void OnDestroy()
        {
            foreach (var asset in assets) if (asset) Destroy(asset);
        }

        void Glow(Vector3 at, Color color, float range, float power)
        {
            var source = new GameObject("Soft glow").AddComponent<Light>();
            source.transform.SetParent(transform,false);
            source.transform.localPosition = at;
            source.type = LightType.Point;
            source.range = range;
            source.intensity = power;
            source.color = color;
            source.shadows = LightShadows.None;
        }

        void Sunset()
        {
            m.Box(new(0,0,.033f),new(1.3f,.9f,.066f),Walnut,.023f);
            m.Box(new(0,0,.063f),new(1.24f,.84f,.022f),Brass,.009f);
            m.Box(new(0,0,.073f),new(1.215f,.815f,.01f),Cream,0);
            m.Box(new(0,0,.078f),new(1.1f,.7f,.003f),0xEE7966,0);
            m.Oval(new(.21f,.12f,.080f),new(.163f,.163f,.001f),Honey,40);
            void Peak(float x,float y,float r,float z,int color)
            {
                m.Panel(new(x-r,-.175f,z),new(x+r,-.175f,z),new(x+.01f,y,z),new(x-.01f,y,z),color);
            }
            Peak(-.17f,.26f,.38f,.082f,0x654366);
            Peak(.04f,.12f,.35f,.083f,0xAC4550);
            Peak(.35f,.015f,.2f,.084f,0x423C60);
            Peak(-.37f,.04f,.18f,.084f,0x423C60);
            m.Box(new(0,-.26f,.084f),new(1.1f,.18f,.002f),0x285363,0);
            for(int j=0;j<5;j++)
                m.Box(new(.21f+.025f*Mathf.Sin(j*2),-.19f-j*.033f,.086f),new(.27f-j*.045f,.013f,.002f),Gold,0);
        }

        void Gloves()
        {
            m.Box(new(0,.35f,.032f),new(.41f,.185f,.064f),Oak,.026f);
            m.Tube(Brass,.023f,new(0,.34f,.04f),new(0,.34f,.19f),new(0,.39f,.19f));
            for(int s=-1;s<=1;s+=2)
            {
                float x=.155f*s, y=-.23f+.033f*s;
                m.Oval(new(s*.154f,.35f,.066f),new(.018f,.018f,.008f),Gold);
                m.Tube(Cream,.011f,new(0,.37f,.151f),new(x,y+.26f,.143f));
                m.Box(new(x,y+.206f,.155f),new(.204f,.159f,.182f),Cherry,.036f);
                m.Box(new(x,y+.211f,.155f),new(.212f,.071f,.186f),Cream,.018f);
                m.Box(new(x,y+.211f,.25f),new(.08f,.043f,.011f),Ink,.005f);
                m.Oval(new(x,y,.152f),new(.133f,.18f,.14f),Coral,20);
                m.Oval(new(x+s*.096f,y+.042f,.233f),new(.056f,.103f,.069f),Cherry,16,new(0,0,-s*25));
                m.Oval(new(x,y-.045f,.28f),new(.075f,.032f,.01f),0xFD8860);
            }
        }

        void Trophies()
        {
            m.Box(new(0,-.085f,.17f),new(1.35f,.075f,.34f),Oak,.018f);
            m.Box(new(0,-.08f,.337f),new(1.31f,.019f,.012f),Gold,0);
            for (int s=-1;s<=1;s+=2)
            {
                m.Box(new(s*.55f,-.23f,.038f),new(.068f,.32f,.076f),Walnut);
                m.Tube(Brass,.019f,new(s*.55f,-.35f,.045f),new(s*.55f,-.12f,.266f));
                float x=s*.158f;
                m.Tube(s<0?Cherry:Teal,.019f,new(x-.058f,-.12f,.28f),new(x,-.305f,.297f),new(x+.058f,-.12f,.28f));
                m.Oval(new(x,-.341f,.3f),new(.075f,.075f,.017f),s<0?Brass:0xB2C3D6,24);
                m.Oval(new(x,-.341f,.317f),new(.051f,.051f,.007f),s<0?Gold:Cream,24);
                m.Tube(Gold,.015f,new(s*.094f,.18f,.155f),new(s*.184f,.162f,.155f),
                    new(s*.202f,.29f,.155f),new(s*.125f,.29f,.155f));
                for(int j=0;j<3;j++)
                {
                    float y=-.013f+j*.062f;
                    m.Box(new(s*.431f,y,.165f),new(.316f,.059f,.226f),j==1?Teal:Cherry,.008f);
                    m.Box(new(s*.431f,y,.279f),new(.245f,.029f,.004f),Cream,0);
                }
            }
            m.Box(new(0,-.005f,.155f),new(.22f,.08f,.212f),Ink);
            m.Box(new(0,0,.265f),new(.13f,.034f,.012f),Gold,0);
            m.Profile(Brass,180,(.03f,.084f,.084f,.155f),(.07f,.03f,.03f,.155f),(.124f,.032f,.032f,.155f),
                (.18f,.1f,.1f,.155f),(.32f,.137f,.137f,.155f),(.32f,.118f,.118f,.155f),(.2f,.076f,.076f,.155f));
            m.Oval(new(0,.32f,.155f),new(.149f,.021f,.149f),Gold,24);
        }

        void Neon()
        {
            m.Box(new(0,0,.036f),new(1.5f,.78f,.072f),Ink,.034f);
            m.Batch("Midnight enamel");
            for(int s=-1;s<=1;s+=2)
            {
                m.Tube(0xFF499E,.018f,new(-.65f,s*.21f,.093f),new(-.59f,s*.3f,.093f),
                    new(.59f,s*.3f,.093f),new(.65f,s*.21f,.093f));
            }
            m.Batch("Rose tubes",true).GetComponent<MeshRenderer>().sharedMaterial.SetColor("_EmissionColor",new Color(1,.056f,.28f));
            for(int s=-1;s<=1;s+=2)
            {
                for(int j=0;j<2;j++)
                {
                    float x=s*(.354f+j*.126f), h=.19f-.062f*j;
                    m.Box(new(x,0,.11f),new(.098f,2*h,.058f),0x31FFE9,.028f);
                }
            }
            m.Box(new(0,0,.099f),new(1.23f,.052f,.05f),0x74FFEB,.022f);
            Glow(new(0,0,.34f),new Color(1,.17f,.39f),2.5f,1.25f);
        }

        void Palm()
        {
            m.Profile(Oak,180,(0,.151f,.151f,0),(.37f,.218f,.218f,0),(.39f,.226f,.226f,0));
            m.Profile(Cream,180,(.203f,.19f,.19f,0),(.26f,.203f,.203f,0));
            m.Profile(Coral,180,(.33f,.228f,.228f,0),(.39f,.232f,.232f,0),(.404f,.21f,.21f,0));
            m.Oval(new(0,.388f,0),new(.21f,.018f,.21f),Walnut,22);
            for(int j=0;j<12;j++)
            {
                float h=.58f+(j%4)*.155f;
                float spread=.22f-(j%4)*.035f;
                m.Space(Vector3.zero,137.5f*j);
                m.Tube(0x326341,.012f,new(0,.38f,0),new(0,h-.06f,spread*.48f),new(0,h,spread));
                float tilt = j%4*18f;
                m.Oval(new(0,h+.063f,spread+.046f),new(.085f,.039f,.173f),
                    j%3==0?0x86BB46:j%3==1?0x34834A:0x4DA548,14,new(-tilt,0,8));
            }
        }

        void Radio()
        {
            m.Box(new(0,.26f,0),new(.847f,.45f,.29f),Ink,.05f);
            m.Box(new(0,.268f,.14f),new(.81f,.38f,.032f),Teal,.014f);
            m.Tube(Coral,.025f,new(-.248f,.48f,0),new(-.248f,.59f,0),new(.248f,.59f,0),new(.248f,.48f,0));
            for(int s=-1;s<=1;s+=2)
            {
                float x=s*.264f;
                m.Box(new(x,.028f,0),new(.136f,.056f,.21f),Ink);
                m.Oval(new(x,.226f,.148f),new(.134f,.134f,.016f),Brass,28);
                m.Oval(new(x,.226f,.155f),new(.121f,.121f,.017f),Ink,28);
                m.Oval(new(x,.226f,.167f),new(.046f,.046f,.014f),0x5E7692,20);
                m.Oval(new(x,.401f,.153f),new(.032f,.032f,.02f),Cream,18);
                m.Oval(new(s*.061f,.211f,.166f),new(.032f,.032f,.012f),Cream);
            }
            m.Box(new(0,.21f,.157f),new(.229f,.137f,.017f),Ink,0);
            m.Box(new(0,.347f,.158f),new(.221f,.072f,.018f),Gold,0);
            for(int j=-4;j<=4;j++)
                m.Box(new(.022f*j,.354f,.168f),new(.005f,j%2==0?.033f:.017f,.004f),Ink,0);
            for(int j=-2;j<=2;j++)
                m.Box(new(.049f*j,.481f,.085f),new(.041f,.029f,.058f),j==-2?Coral:Cream,.004f);
        }

        void Beanbag()
        {
            // Lower the front and gather the fabric towards the button in the seat.
            m.Profile(0xF07A32,180,p => {
                float fold = .018f*Mathf.Cos(8*Mathf.Atan2(p.x,p.z));
                return new Vector3(p.x*(1+fold),p.y*(1-.65f*p.z),p.z*(1+fold));
            },(.012f,.01f,.01f,0),(.024f,.436f,.428f,0),(.17f,.58f,.56f,0),
                (.32f,.6f,.586f,0),(.49f,.53f,.49f,-.058f),(.63f,.394f,.28f,-.222f),
                (.632f,.295f,.177f,-.243f),(.47f,.286f,.23f,-.081f),(.31f,.016f,.016f,.04f));
            for(int j=0;j<40;j++)
            {
                Vector3 Edge(float a)
                {
                    float r=1+.018f*Mathf.Cos(8*a);
                    return new Vector3(.60f*r*Mathf.Sin(a),.32f*(1-.65f*.586f*Mathf.Cos(a)),.586f*r*Mathf.Cos(a));
                }
                m.Tube(Cream,.009f,Edge(j*Mathf.PI/20),Edge((j+1)*Mathf.PI/20));
            }
            m.Oval(new(0,.32f,.04f),new(.065f,.028f,.065f),Cherry);
        }

        void Lamp()
        {
            m.Oval(new(0,.046f,0),new(.259f,.046f,.259f),Ink,24);
            m.Oval(new(0,.076f,0),new(.184f,.031f,.184f),Brass,24);
            m.Tube(Brass,.024f,new(0,.08f,0),new(0,1.65f,0));
            m.Oval(new(0,1.26f,0),new(.076f,.161f,.076f),Teal,20);
            m.Tube(Walnut,.005f,new(.141f,1.49f,0),new(.141f,1.19f,0));
            m.Oval(new(.141f,1.19f,0),Vector3.one*.025f,Brass);
            m.Profile(Oak,180,(1.342f,.308f,.308f,0),(1.372f,.306f,.306f,0));
            m.Profile(Oak,180,(1.72f,.176f,.176f,0),(1.745f,.17f,.17f,0));
            m.Batch("Brass and walnut");
            m.Oval(new(0,1.464f,0),new(.17f,.124f,.17f),Honey,24);
            m.Profile(Cream,180,(1.366f,.30f,.30f,0),(1.722f,.173f,.173f,0));
            Glow(new(0,1.331f,0),new Color(1,.69f,.39f),4.6f,2.4f);
        }
    }
}
