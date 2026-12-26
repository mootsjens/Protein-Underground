using UnityEngine;

namespace ProteinUnderground.World
{
    // Where money changes hands, and the board over the gate.
    public sealed partial class StreetPiece
    {
        void Tubs()
        {
            // Dmitri's stock, by his feet: three tubs, no two of them straight.
            Tub(0,0,-6,0xC8402F,"WHEY","2 KG OF SKY");
            Tub(1,.012f,11,0xE8A030,"MORE WHEY","SAME BUT YELLOW");
            Tub(2,-.01f,-15,0x2E8E98,"NOT WHEY","DO NOT LOOK");
            m.Batch("Dmitri's tubs");

            void Tub(int i,float shift,float turn,int colour,string name,string line)
            {
                var at = new Vector3(.75f+shift,i*.4f,.1f+shift*.6f);
                const int body = 0x2A2C38, lid = 0x1D1F29;
                m.Turn(body,at,default,34,(0,.001f),(.004f,.142f),(.016f,.152f),(.03f,.163f),(.045f,.166f),(.285f,.166f),(.302f,.158f),(.312f,.15f));
                m.Turn(colour,at,default,34,(.06f,.1665f),(.062f,.1685f),(.268f,.1685f),(.27f,.1665f));
                m.Turn(Cream,at,default,34,(.074f,.1686f),(.075f,.1692f),(.082f,.1692f),(.083f,.1686f));
                m.Turn(Cream,at,default,34,(.247f,.1686f),(.248f,.1692f),(.255f,.1692f),(.256f,.1686f));
                // Lid: a ribbed ring under a lip, narrower than nothing, wider than the neck.
                m.Turn(lid,at,default,34,(.312f,.158f),(.314f,.171f),(.375f,.171f),(.385f,.166f),(.388f,.15f),(.382f,.143f),(.382f,.001f));
                for (int k=0;k<30;k++)
                {
                    var q = Quaternion.Euler(0,k*12,0);
                    m.Box(at+q*new Vector3(0,.344f,.171f),new(.012f,.05f,.008f),0x353848,.002f,new(0,k*12,0));
                }
                m.Turn(colour,at,default,28,(.3825f,.12f),(.3845f,.118f),(.3845f,.001f));
                var face = Quaternion.Euler(0,turn,0);
                Around(name,at+Vector3.up*.185f,.1695f,name.Length>5?.043f:.066f,Cream,turn);
                Around(line,at+Vector3.up*.118f,.1695f,.019f,lid,turn);
                // Biceps, front and back, so everybody knows what it is.
                for (int s=0;s<2;s++)
                {
                    var q = Quaternion.Euler(0,turn+(s==0?82:-82),0);
                    m.Oval(at+q*new Vector3(0,.16f,.167f),new(.05f,.05f,.006f),Cream,18,new(0,turn+(s==0?82:-82),0));
                    m.Oval(at+q*new Vector3(-.006f,.152f,.172f),new(.03f,.015f,.004f),colour,12,new(0,turn+(s==0?82:-82),12));
                    m.Oval(at+q*new Vector3(.016f,.172f,.172f),new(.011f,.026f,.004f),colour,12,new(0,turn+(s==0?82:-82),0));
                    m.Oval(at+q*new Vector3(.004f,.168f,.1722f),new(.015f,.013f,.004f),colour,12,new(0,turn+(s==0?82:-82),0));
                }
            }
        }

        void Around(string text,Vector3 at,float radius,float height,int colour,float turn)
        {
            for (int i=0;i<text.Length;i++)
            {
                float a = (i-(text.Length-1)*.5f)*height*.92f/radius-turn*Mathf.Deg2Rad;
                var outward = new Vector3(-Mathf.Sin(a),0,Mathf.Cos(a));
                m.Write(text[i].ToString(),at+outward*radius,Vector3.Cross(outward,Vector3.up),Vector3.up,height,colour,.19f);
            }
        }

        void Counter()
        {
            const int wood = 0xA9713F, light = 0xC58B50, dark = 0x74482B, green = 0x5E9E63, stone = 0xF3EDDC, stoneEdge = 0xDDD3BA;
            const float zc = .65f, face = .925f;
            m.Box(new(0,.06f,zc-.02f),new(2.3f,.12f,.45f),dark,.008f);
            m.Box(new(0,.55f,zc),new(2.4f,.88f,.55f),wood,.012f);
            // Seven panels in the shop's green, framed.
            for (int i=0;i<7;i++)
            {
                float x = -1.02f+i*.34f;
                m.Box(new(x,.55f,face+.003f),new(.29f,.72f,.01f),dark,.004f);
                m.Box(new(x,.55f,face+.008f),new(.265f,.695f,.012f),i%2==0?green:stone,.005f);
                for (int k=-1;k<=1;k++) m.Box(new(x+k*.066f,.55f,face+.0145f),new(.007f,.66f,.003f),i%2==0?0x4C8552:stoneEdge,0);
            }
            for (int s=-1;s<=1;s+=2)
            {
                m.Box(new(s*1.203f,.55f,zc),new(.012f,.7f,.42f),light,.006f);
                m.Box(new(s*1.19f,.55f,face+.004f),new(.035f,.88f,.03f),light,.008f);
            }
            // Fern's side: paper bags, more paper bags, and a stool nobody may sit on.
            for (int i=0;i<3;i++)
            {
                float x = -.78f+i*.78f;
                m.Box(new(x,.56f,zc-.276f),new(.7f,.72f,.012f),dark,.005f);
                m.Box(new(x,.56f,zc-.281f),new(.64f,.66f,.012f),0x3E291C,.002f);
                m.Box(new(x,.56f,zc-.287f),new(.66f,.03f,.03f),light,.006f);
                for (int k=0;k<7;k++)
                {
                    float w = .075f, bx = x-.25f+k*.083f;
                    if (i==1&&k>4) continue;
                    m.Box(new(bx,.68f+.01f*(k%3),zc-.29f),new(w,.21f+.02f*(k%3),.016f),k%3==1?0xC9A871:0xD9BC88,.003f,new(0,0,k%4-1.5f));
                    m.Box(new(bx,.315f,zc-.29f),new(w,.16f+.03f*((k+i)%3),.016f),(k+i)%4==0?green:(k+i)%2==0?Cream:0xE0B45E,.003f);
                }
            }
            m.Box(new(0,.965f,face+.006f),new(2.42f,.045f,.035f),light,.01f);
            m.Box(new(0,.135f,face+.004f),new(2.42f,.05f,.03f),light,.01f);
            m.Turn(stone,new(0,.55f,face+.0145f),new(90,0,0),30,(0,.155f),(.012f,.15f),(.012f,.001f));
            m.Turn(green,new(0,.55f,face+.0265f),new(90,0,0),30,(0,.135f),(.003f,.132f),(.003f,.001f));
            m.Oval(new(0,.555f,face+.032f),new(.045f,.09f,.006f),Lime,16,new(0,0,-24));
            m.Box(new(.002f,.55f,face+.038f),new(.006f,.15f,.003f),Cream,0,new(0,0,-24));
            // Terrazzo top.
            m.Box(new(0,1.02f,zc),new(2.55f,.06f,.68f),stone,.018f);
            for (int i=0;i<60;i++)
            {
                float x = -1.24f+2.48f*Mathf.Repeat(i*.7549f,1), z = zc-.31f+.62f*Mathf.Repeat(i*.5698f+.13f,1);
                m.Oval(new(x,1.0502f,z),new(.014f+.006f*(i%3),.0012f,.01f),i%4==0?0x8DB58B:i%4==1?0xD9A577:i%4==2?0xBFB8A3:0x9FB6B4,6,new(0,i*50,0));
            }
            Till(new(.75f,1.05f,.6f));
            Plant(new(-.85f,1.05f,.65f));
            // Something to put your change in, for a good cause.
            m.Turn(0xCFE3E0,new(.27f,1.05f,.78f),default,20,(0,.001f),(0,.05f),(.09f,.052f),(.1f,.042f));
            m.Turn(Coral,new(.27f,1.05f,.78f),default,20,(.098f,.045f),(.112f,.045f),(.114f,.001f));
            m.Box(new(.27f,1.1645f,.78f),new(.034f,.002f,.006f),Ink,0);
            Around("KALE AID",new(.27f,1.1f,.78f),.0535f,.018f,0x2C5640,0);
            m.Batch("GreenLeaf counter");
            m.Box(new(.75f,1.336f,.535f),new(.26f,.1f,.004f),0x1F4A3B,.001f,new(12,0,0));
            Glowing("Till screen",new Color(.05f,.2f,.13f));
        }

        void Till(Vector3 at)
        {
            // Fern types on the -Z side; you see what it costs.
            const int shell = 0x3B4A52, light = 0x566771, key = 0xEDE6D2;
            Vector3 P(float x,float y,float z) => at+new Vector3(x,y,z);
            m.Box(P(0,.045f,0),new(.38f,.09f,.32f),shell,.012f);
            m.Box(P(0,.045f,-.158f),new(.33f,.06f,.014f),light,.005f);
            m.Box(P(0,.045f,-.168f),new(.09f,.014f,.012f),Chrome,.004f);
            m.Oval(P(.135f,.05f,-.168f),new(.009f,.009f,.004f),Brass,10);
            // Sloping keyboard.
            var slope = new Vector3(-19,0,0);
            var q = Quaternion.Euler(slope);
            m.Box(P(0,.112f,-.035f),new(.36f,.05f,.235f),light,.012f,slope);
            for (int r=0;r<4;r++) for (int c=0;c<6;c++)
            {
                bool wide = c==5;
                if (wide&&r%2==1) continue;
                int colour = c==5?(r==0?Coral:0x6FB46A):c==4?0xE8A443:key;
                m.Box(P(0,.112f,-.035f)+q*new Vector3(.128f-c*.05f-(wide?.008f:0),.029f,-.08f+r*.043f+(wide?.021f:0)),new(wide?.05f:.036f,.014f,wide?.075f:.03f),colour,.004f,slope);
            }
            // Customer side: receipt printer and a screen on a neck.
            m.Box(P(-.11f,.135f,.115f),new(.12f,.09f,.075f),shell,.01f);
            m.Sheet(0xFBF8EE,4,8,(u,v)=>P(-.15f+u*.08f,.17f+.075f*v-.03f*v*v,.12f+.035f*v*v+.003f));
            m.Sheet(0xEDE9DC,4,8,(u,v)=>P(-.07f-u*.08f,.17f+.075f*v-.03f*v*v,.12f+.035f*v*v+.002f));
            m.Tube(Chrome,.014f,P(0,.1f,.02f),P(0,.24f,-.03f+.0f));
            m.Box(P(0,.286f,-.072f),new(.3f,.14f,.026f),shell,.01f,new(12,0,0));
            m.Write("GREENLEAF",P(0,.303f,-.0545f+.0f),Vector3.left,Quaternion.Euler(12,0,0)*Vector3.up,.026f,0x9FE0A8,.18f);
            m.Write("$ TOO MUCH",P(0,.268f,-.0605f),Vector3.left,Quaternion.Euler(12,0,0)*Vector3.up,.026f,0xF3E7A8,.18f);
        }

        void Plant(Vector3 at)
        {
            m.Turn(0xE8E0CC,at,default,26,(0,.001f),(0,.062f),(.006f,.066f),(.085f,.088f),(.1f,.092f),(.118f,.092f),(.118f,.08f),(.1f,.078f));
            m.Turn(0x5E9E63,at,default,26,(.035f,.0757f),(.036f,.0772f),(.052f,.0815f),(.053f,.0804f));
            m.Turn(0x4A3524,at,default,20,(.104f,.079f),(.108f,.001f));
            var soil = at+Vector3.up*.105f;
            for (int i=0;i<15;i++)
            {
                float yaw = i*137.5f, t = i/14f;
                Blade(m,soil+Quaternion.Euler(0,yaw,0)*new Vector3(0,0,.018f),yaw,Mathf.Lerp(38,84,t),Mathf.Lerp(.2f,.28f,t),.075f,Mathf.Lerp(.55f,.22f,t),i%3==0?0x6FB04E:i%3==1?0x4F8F45:0x8CC25C,0x3F7A3E);
            }
        }

        void SignBoard()
        {
            // The lettering floats in front of it at -Z, where it always was.
            var board = transform.Find("Board");
            if (!board) return;
            var size = board.localScale;
            var at = board.localPosition;
            const int frame = 0x2C5C47, panel = 0x3B2C22, gold = 0xE0AC45;
            m.Box(at+new Vector3(0,0,.006f),new(size.x+.16f,size.y+.16f,.075f),frame,.02f);
            m.Box(at+new Vector3(0,0,-.034f),new(size.x+.04f,size.y+.04f,.018f),gold,.006f);
            m.Box(at+new Vector3(0,0,-.036f),new(size.x,size.y,.018f),panel,.004f);
            for (int s=-1;s<=1;s+=2)
            {
                for (int k=-1;k<=1;k+=2) m.Oval(at+new Vector3(s*(size.x*.5f+.05f),k*(size.y*.5f+.05f),-.034f),new(.02f,.02f,.012f),gold,10);
                m.Box(at+new Vector3(s*size.x*.3f,size.y*.5f+.1f,.0f),new(.32f,.06f,.06f),frame,.016f);
            }
            m.Oval(at+new Vector3(0,size.y*.5f+.13f,0),new(.13f,.13f,.05f),gold,18);
            m.Oval(at+new Vector3(0,size.y*.5f+.135f,-.045f),new(.045f,.085f,.016f),Lime,12,new(0,0,24));
            // The two signs share their posts, so the low one draws them, up to the roof it hangs from.
            const int metal = 0x3E5A4E;
            float ground = -transform.position.y, roof = 5.05f+ground;
            bool hangs = roof>at.y;
            for (int s=-1;s<=1;s+=2)
            {
                float x = at.x+s*size.x*.36f;
                if (hangs) m.Tube(metal,.022f,new(x,at.y+size.y*.5f,at.z),new(x,roof,at.z));
                else m.Box(new(x,at.y-size.y*.5f-.06f,at.z+.12f),new(.1f,.5f,.1f),metal,.015f);
            }
            if (hangs)
                foreach (Transform post in transform)
                {
                    if (post.name!="Post") continue;
                    var p = post.localPosition;
                    float r = post.localScale.x*.5f, tall = roof-ground;
                    var foot = new Vector3(p.x,ground,p.z);
                    m.Turn(metal,foot,default,16,(0,r*2.1f),(.05f,r*2.1f),(.09f,r*1.5f),(.3f,r*1.35f),(.36f,r*.98f),(tall-.16f,r*.9f),(tall-.13f,r*1.35f),(tall-.06f,r*1.35f),(tall,r*1.9f));
                    m.Turn(gold,foot,default,16,(.37f,r*.98f),(.38f,r*1.2f),(.41f,r*1.2f),(.42f,r*.98f));
                }
            m.Batch("Sign board");
        }
    }
}
