using UnityEngine;

namespace ProteinUnderground.World
{
    // What the ground gives you, and what the last regime left lying about.
    public sealed partial class StreetPiece
    {
        void Hive()
        {
            const int paint = 0xF3E6C0, edge = 0xD9C48F, wood = 0x9A6A3C;
            for (int x=-1;x<=1;x+=2) for (int z=-1;z<=1;z+=2)
                m.Box(new(x*.24f,.06f,z*.19f),new(.055f,.13f,.055f),wood,.008f,new(z*7,0,-x*7));
            m.Box(new(0,.125f,.02f),new(.58f,.03f,.5f),wood,.007f);
            // The landing board.
            m.Box(new(0,.128f,.31f),new(.34f,.018f,.13f),0xB48450,.005f,new(8,0,0));
            // Three lifts, each flaring over the one below it.
            for (int i=0;i<3;i++)
            {
                float y = .14f+i*.215f, h = .225f, lower = .3f, upper = .255f, front = .245f, back = .205f;
                int c = i==1?0xBFD9CE:paint;
                Lift(y,h,lower-.02f*0,upper,front,back,c);
                m.Box(new(0,y+.008f,0),new(lower*2+.012f,.016f,front*2+.012f),edge,.005f);
                if (i==0) continue;
                for (int s=-1;s<=1;s+=2) m.Oval(new(s*.272f,y+h*.5f,0),new(.012f,.016f,.055f),wood,10);
            }
            // The door they fly in by, and the ones that are on duty.
            m.Box(new(0,.178f,.243f),new(.27f,.05f,.02f),0x3A2A1C,.004f);
            m.Box(new(0,.212f,.247f),new(.31f,.022f,.03f),wood,.005f);
            Lintel("BEES. NOT YOURS.",.44f,.2235f);
            Bee(new(-.07f,.148f,.31f),30); Bee(new(.05f,.142f,.34f),-60); Bee(new(.1f,.38f,.232f),160,true); Bee(new(-.16f,.3f,.236f),70,true);
            // Flat tin roof, with a stone so it stays on.
            m.Box(new(0,.8f,0),new(.6f,.05f,.5f),paint,.008f);
            m.Box(new(0,.845f,0),new(.69f,.045f,.59f),0x8FA0A3,.012f);
            m.Box(new(0,.812f,0),new(.672f,.05f,.572f),0x7B8C90,.01f);
            m.Oval(new(.24f,.878f,-.18f),new(.06f,.035f,.05f),0x8A867C,9,new(0,30,5));
            for (int i=0;i<9;i++)
            {
                float x = Mathf.Sin(i*2.4f)*.3f, z = Mathf.Cos(i*3.1f)*.27f;
                Blade(m,new(x,-.01f,z+Mathf.Sign(z)*.05f),i*67,72,.24f+.05f*(i%3),.045f,.2f,0x6F9A45,0x587E38);
            }
            m.Batch("Beehive");

            void Lift(float y,float h,float w0,float w1,float d0,float d1,int c)
            {
                m.Panel(new(-w0,y,d0),new(w0,y,d0),new(w1,y+h,d1),new(-w1,y+h,d1),c);
                m.Panel(new(w0,y,-d0),new(-w0,y,-d0),new(-w1,y+h,-d1),new(w1,y+h,-d1),c);
                m.Panel(new(w0,y,d0),new(w0,y,-d0),new(w1,y+h,-d1),new(w1,y+h,d1),c);
                m.Panel(new(-w0,y,-d0),new(-w0,y,d0),new(-w1,y+h,d1),new(-w1,y+h,-d1),c);
            }
            void Lintel(string text,float y,float z)
            {
                var up = new Vector3(0,.98f,-.18f);
                m.Write(text,new(0,y,z+.009f),Vector3.left,up,.042f,0x4B3826,.17f,.4f,.4f);
            }
            void Bee(Vector3 at,float yaw,bool climbing=false)
            {
                var q = climbing?Quaternion.Euler(-80,0,yaw):Quaternion.Euler(0,yaw,0);
                m.Oval(at,new(.011f,.01f,.017f),0xF2B632,10,q.eulerAngles);
                m.Oval(at+q*new Vector3(0,.0008f,-.006f),new(.0114f,.0104f,.004f),Ink,10,q.eulerAngles);
                m.Oval(at+q*new Vector3(0,.0006f,.004f),new(.0114f,.0104f,.0035f),Ink,10,q.eulerAngles);
                m.Oval(at+q*new Vector3(0,.001f,.017f),new(.008f,.007f,.007f),Ink,8,q.eulerAngles);
                for (int s=-1;s<=1;s+=2) m.Oval(at+q*new Vector3(s*.011f,.01f,-.002f),new(.011f,.0015f,.006f),0xEAF4F4,8,(q*Quaternion.Euler(0,s*24,s*16)).eulerAngles);
            }
        }

        void Locker()
        {
            // On its back since the gym was closed for the public good. The door came off and leans against it.
            const int paint = 0x5F7F8D, inside = 0x3B4F59, chip = 0x83502F;
            const float w = .5f, d = .25f, h = .6f;
            m.Box(new(0,.015f,0),new(w*2,.03f,d*2),inside,.004f);
            for (int s=-1;s<=1;s+=2)
            {
                m.Box(new(0,h*.5f,s*(d-.012f)),new(w*2,h,.024f),paint,.006f);
                m.Box(new(s*(w-.012f),h*.5f,0),new(.024f,h,d*2),paint,.006f);
                m.Box(new(0,h-.012f,s*(d-.03f)),new(w*2-.02f,.022f,.05f),0x6F909E,.006f);
                m.Box(new(s*(w-.03f),h-.012f,0),new(.05f,.022f,d*2-.02f),0x6F909E,.006f);
            }
            m.Box(new(-.22f,h*.5f-.03f,0),new(.014f,h-.1f,d*2-.05f),paint,.003f); // what was once the shelf
            // Leaves and an old towel, so that a tub can stand up in it.
            m.Box(new(.13f,.24f,0),new(.68f,.43f,.44f),0x5A4632,.05f);
            for (int i=0;i<22;i++)
            {
                float x = -.16f+.6f*Mathf.Repeat(i*.7549f,1), z = -.19f+.38f*Mathf.Repeat(i*.5698f+.1f,1);
                m.Oval(new(x,.457f+.012f*(i%3),z),new(.05f,.006f,.028f),i%3==0?0xB4703A:i%3==1?0x8D5B34:0xC99344,8,new(i*13%30-15,i*57,i*29%30-15));
            }
            m.Sheet(0xD8CDB2,14,12,(u,v)=>new(Mathf.Lerp(-.5f,-.29f,u),.6f+.016f+.006f*Mathf.Sin(u*9+v*6)-Mathf.Max(0,v-.62f)*.0f,Mathf.Lerp(.2f,-.2f,v)));
            m.Box(new(-.395f,.607f,0),new(.2f,.012f,.38f),0xBFB292,.005f);
            m.Sheet(0xB2503F,14,2,(u,v)=>new(Mathf.Lerp(-.5f,-.29f,u),.6185f+.006f*Mathf.Sin(u*9+(.2f+v*.1f)*6),Mathf.Lerp(.2f,-.2f,.2f+v*.1f)));
            // Rust along the bottom and where the hinges tore off.
            foreach (var (x,y,sx,sy,n) in new[]{(-.32f,.09f,.36f,.17f,3),(.28f,.07f,.42f,.13f,6),(.05f,.42f,.2f,.13f,2),(.4f,.47f,.16f,.2f,8)})
                for (int s=-1;s<=1;s+=2)
                {
                    var right = s>0?Vector3.left:Vector3.right;
                    m.Blot(new(x,y,s*(d+.0006f)),right,Vector3.up,sx,sy,0x7C6A55,n);
                    m.Blot(new(x,y,s*(d+.0014f)),right,Vector3.up,sx*.66f,sy*.62f,chip,n);
                }
            for (int s=-1;s<=1;s+=2)
            {
                m.Blot(new(s*(w+.0006f),.14f,.04f),s>0?Vector3.forward:Vector3.back,Vector3.up,.34f,.2f,0x7C6A55,4);
                m.Blot(new(s*(w+.0014f),.14f,.04f),s>0?Vector3.forward:Vector3.back,Vector3.up,.2f,.12f,chip,4);
            }
            // The door.
            var lean = Quaternion.Euler(25.5f,0,0);
            Vector3 D(float x,float y,float z) => new Vector3(0,.012f,-.56f)+lean*new Vector3(x,y,z);
            m.Box(D(0,.325f,0),new(.98f,.64f,.022f),0x6F909E,.006f,lean.eulerAngles);
            m.Box(D(0,.325f,-.0125f),new(.9f,.56f,.006f),paint,.003f,lean.eulerAngles);
            for (int i=0;i<5;i++) m.Box(D(.31f,.24f+i*.044f,-.0165f),new(.16f,.014f,.004f),Ink,0,lean.eulerAngles);
            for (int i=0;i<3;i++) m.Box(D(-.36f,.27f+i*.05f,-.0165f),new(.05f,.012f,.004f),Ink,0,lean.eulerAngles);
            m.Box(D(-.05f,.36f,-.0165f),new(.24f,.12f,.004f),Cream,.001f,(lean*Quaternion.Euler(0,0,-4)).eulerAngles);
            m.Write("BIG RON",D(-.05f,.38f,-.019f),Vector3.right,lean*Vector3.up,.042f,Ink,.18f,1);
            m.Write("KEEP OUT",D(-.05f,.33f,-.019f),Vector3.right,lean*Vector3.up,.03f,0xB23A2E,.18f,1);
            m.Blot(D(.12f,.11f,-.0163f),Vector3.right,lean*Vector3.up,.5f,.2f,0x7C6A55,5);
            m.Blot(D(.12f,.11f,-.0171f),Vector3.right,lean*Vector3.up,.32f,.12f,chip,5);
            // Grass has grown round it.
            for (int i=0;i<16;i++)
            {
                float a = i*Mathf.PI/8;
                Blade(m,new(Mathf.Cos(a)*.53f,-.01f,Mathf.Sin(a)*(Mathf.Sin(a)<0?.6f:.28f)),i*83,70,.24f+.06f*(i%3),.045f,.25f,0x7A9A44,0x5F7D37);
            }
            m.Batch("Old gym locker");
        }

        void Drain()
        {
            const int stone = 0x8C8F89, dark = 0x6E726D, iron = 0x2A3034;
            // Four worn kerb stones round an iron grid.
            for (int s=-1;s<=1;s+=2)
            {
                m.Box(new(0,.06f,s*.37f),new(.898f,.12f,.16f),s>0?stone:0x858982,.02f);
                m.Box(new(s*.37f,.06f,0),new(.16f,.118f,.575f),s>0?0x92958E:stone,.02f);
            }
            m.Box(new(0,.03f,0),new(.6f,.05f,.6f),0x11181A,0);
            m.Oval(new(.03f,.057f,-.02f),new(.24f,.004f,.2f),0x2C4C46,20);
            for (int s=-1;s<=1;s+=2)
            {
                m.Box(new(0,.112f,s*.275f),new(.59f,.03f,.045f),iron,.006f);
                m.Box(new(s*.275f,.112f,0),new(.045f,.03f,.59f),iron,.006f);
                m.Box(new(0,.107f,s*.095f),new(.53f,.02f,.026f),iron,.004f);
            }
            for (int i=-3;i<=3;i++) m.Box(new(i*.072f,.114f,0),new(.03f,.024f,.53f),i%2==0?0x353C40:iron,.006f);
            // Ordinary moss, that never went to a gym.
            for (int i=0;i<14;i++)
            {
                float a = i*2.399f, r = .33f+.09f*Mathf.Sin(i*1.7f);
                float x = Mathf.Clamp(Mathf.Cos(a)*r*1.15f,-.42f,.42f), z = Mathf.Clamp(Mathf.Sin(a)*r*1.15f,-.42f,.42f);
                m.Oval(new(x,.117f,z),new(.045f+.012f*(i%3),.011f,.036f+.01f*(i%2)),i%3==0?0x4B6E3C:0x5B8045,9,new(0,i*40,0));
            }
            m.Tube(dark,.004f,new(-.44f,.121f,.32f),new(-.36f,.122f,.35f),new(-.33f,.121f,.31f),new(-.29f,.121f,.33f));
            m.Batch("Drain");
        }

        void Moss()
        {
            // Cushions of it, with small stalks. It hums a little.
            void Cushion(float x,float z,float r,int seed)
            {
                for (int i=0;i<11;i++)
                {
                    float a = i*2.399f+seed, k = i==0?0:r*(.35f+.6f*Mathf.Repeat(i*.37f,1));
                    float size = r*(i==0?.62f:.36f+.1f*(i%3));
                    float y = .125f+r*.34f*(1-k*k/(r*r*1.3f));
                    m.Oval(new(x+Mathf.Cos(a)*k,y,z+Mathf.Sin(a)*k),new(size,size*.62f,size),i%3==0?0x47B862:i%3==1?0x2F9450:0x74D285,9);
                }
                for (int i=0;i<5;i++)
                {
                    float a = i*1.9f+seed*2;
                    var foot = new Vector3(x+Mathf.Cos(a)*r*.45f,.125f+r*.4f,z+Mathf.Sin(a)*r*.45f);
                    var tip = foot+new Vector3(Mathf.Cos(a)*.02f,.05f+.018f*(i%3),Mathf.Sin(a)*.02f);
                    m.Tube(0x49C06E,.0035f,foot,Vector3.Lerp(foot,tip,.6f)+Vector3.up*.006f,tip);
                    m.Oval(tip,new(.01f,.014f,.01f),0xD8FFC2,8);
                }
            }
            Cushion(-.2f,.1f,.13f,1); Cushion(.16f,.2f,.1f,4); Cushion(.1f,-.2f,.15f,7); Cushion(-.17f,-.25f,.07f,2);
            Glowing("Glow moss",new Color(.015f,.13f,.035f));
            var lamp = Part("Moss light",new(0,.4f,0),Quaternion.identity).gameObject.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = new Color(.45f,1,.55f);
            lamp.range = 1.7f;
            lamp.intensity = .3f;
            lamp.shadows = LightShadows.None;
        }

        void Glint()
        {
            // A little four-pointed star. AdditiveSpot turns it and lets it twinkle.
            for (int cross=0;cross<2;cross++)
            for (int half=0;half<2;half++)
            for (int i=0;i<4;i++)
            {
                var face = Quaternion.Euler(0,cross*90,0);
                var spin = face*Quaternion.Euler(0,0,i*90);
                float reach = i%2==0?1.05f:.62f, side = .17f;
                Vector3 tip = spin*new Vector3(0,reach,0), a = spin*new Vector3(-side,side,0), b = spin*new Vector3(side,side,0), mid = face*new Vector3(0,0,half==0?.12f:-.12f);
                if (half==0) { m.Panel(mid,b,tip,tip,Gold); m.Panel(mid,tip,a,a,0xFFF6D8); }
                else { m.Panel(mid,tip,b,b,Gold); m.Panel(mid,a,tip,tip,0xFFF6D8); }
            }
            Glowing("Glint",new Color(1.1f,.85f,.4f));
        }

        void ChemistCrate()
        {
            m.Crate(new(0,-.3f,0),new(.7f,.545f,.5f),3);
            // Straw, and what it is there to protect.
            for (int i=0;i<70;i++)
            {
                float x = -.31f+.62f*Mathf.Repeat(i*.7549f,1), z = -.21f+.42f*Mathf.Repeat(i*.5698f+.2f,1), a = i*2.7f;
                var c = new Vector3(x,.255f+.022f*Mathf.Repeat(i*.27f,1),z);
                var way = new Vector3(Mathf.Cos(a),.12f*Mathf.Sin(i*1.3f),Mathf.Sin(a))*.06f;
                if (Mathf.Abs(c.x)>.27f) way.x *= .4f;
                if (Mathf.Abs(c.z)>.17f) way.z *= .4f;
                m.Tube(i%3==0?0xCFA94F:i%3==1?Straw:0xF0D58A,.005f,c-way,c+Vector3.up*.008f,c+way);
            }
            m.Box(new(0,.248f,0),new(.62f,.012f,.42f),0xCBA551,0);
            Flask(new(-.2f,.245f,.02f),-9,0x9FD8E6); Flask(new(.02f,.255f,-.05f),5,0x8EE06A); Flask(new(.22f,.245f,.03f),12,0xF29BB2);
            foreach (var (x,z,lean,colour) in new[]{(-.08f,.13f,-16,0xF2B632),(-.03f,.14f,7,0x8EE06A),(.12f,.13f,14,0x9FD8E6),(-.27f,-.13f,-12,0xF29BB2)})
                Vial(new(x,.26f,z),lean,colour);
            const int ink = 0x33261E;
            Front("FERNS",0,.075f,.2566f,.12f,ink,.2f,.5f);
            Front("ASK FOR THE OTHER FERNS",0,-.075f,.2566f,.036f,ink,.18f,.4f,.6f);
            m.Batch("Chemist's crate");

            void Flask(Vector3 at,float lean,int brew)
            {
                var turn = new Vector3(0,0,lean);
                m.Turn(0xDCEEF0,at,turn,20,(0,.001f),(0,.062f),(.012f,.07f),(.03f,.066f));
                m.Turn(brew,at,turn,20,(.03f,.0665f),(.085f,.045f));
                m.Turn(0xDCEEF0,at,turn,20,(.085f,.0445f),(.13f,.026f),(.185f,.022f),(.19f,.029f),(.2f,.029f),(.2f,.018f));
                m.Turn(0xA9774A,at,turn,14,(.19f,.017f),(.225f,.021f),(.225f,.001f));
                var q = Quaternion.Euler(turn);
                m.Box(at+q*new Vector3(-.024f,.075f,.049f),new(.008f,.045f,.003f),0xFFFFFF,.001f,(q*Quaternion.Euler(-20,-26,0)).eulerAngles);
            }
            void Vial(Vector3 at,float lean,int brew)
            {
                var turn = new Vector3(8,0,lean);
                m.Turn(brew,at,turn,14,(-.02f,.019f),(.06f,.019f));
                m.Turn(0xDCEEF0,at,turn,14,(.06f,.0188f),(.075f,.012f),(.082f,.012f));
                m.Turn(Steel,at,turn,14,(.08f,.0145f),(.1f,.0145f),(.1f,.001f));
                m.Turn(Cream,at,turn,14,(.012f,.0196f),(.04f,.0196f));
            }
        }

        void LittleLibrary()
        {
            const int wall = 0x4F86A0, dark = 0x33607A, trim = 0xF5E9CC, roof = 0xBF4937, post = 0x8A5B38;
            // Post with a foot, two braces and grass.
            m.Box(new(0,.54f,0),new(.1f,1.08f,.1f),post,.012f);
            m.Box(new(0,.02f,0),new(.24f,.05f,.24f),0x9A978E,.015f);
            for (int s=-1;s<=1;s+=2) m.Tube(0x7A4F30,.016f,new(s*.045f,.83f,0),new(s*.21f,1.06f,0));
            // For those who come up from behind.
            m.Box(new(0,1.3f,-.2025f),new(.46f,.3f,.012f),trim,.005f);
            m.Write("TAKE A BOOK",new(0,1.375f,-.2095f),Vector3.right,Vector3.up,.044f,dark,.2f,0,.4f);
            m.Write("LEAVE A FRIEND",new(0,1.31f,-.2095f),Vector3.right,Vector3.up,.036f,dark,.19f,0,.4f);
            m.Write("THE MINISTRY READS ALONG",new(0,1.225f,-.2095f),Vector3.right,Vector3.up,.02f,0xB23A2E,.18f,0,.4f);
            // The house: 0.6 x 0.45 x 0.4, open at the front.
            m.Box(new(0,1.09f,0),new(.6f,.03f,.4f),dark,.006f);
            m.Box(new(0,1.3f,-.185f),new(.6f,.45f,.03f),wall,.006f);
            for (int s=-1;s<=1;s+=2)
            {
                m.Box(new(s*.285f,1.3f,0),new(.03f,.45f,.4f),wall,.006f);
                for (int i=0;i<4;i++) m.Box(new(s*.3015f,1.14f+i*.105f,0),new(.004f,.008f,.39f),dark,0);
            }
            m.Box(new(0,1.303f,-.165f),new(.54f,.4f,.01f),0x2F4A58,0);
            m.Box(new(0,1.305f,-.02f),new(.54f,.016f,.3f),trim,.004f);
            // Gable and roof.
            for (int s=-1;s<=1;s+=2)
            {
                var z = s*.198f;
                Vector3 a = new(-.3f*s,1.515f,z), b = new(.3f*s,1.515f,z), c = new(0,1.695f,z);
                m.Panel(a,b,c,c,wall);
                m.Box(new(s*.176f,1.622f,0),new(.415f,.028f,.52f),roof,.008f,new(0,0,-s*31));
                for (int i=0;i<3;i++) m.Box(new(s*(.075f+i*.11f),1.696f-i*.066f,0),new(.1f,.012f,.525f),i%2==0?0xD05A45:0xA93F31,.004f,new(0,0,-s*31));
            }
            m.Tube(0x8F342A,.016f,new(0,1.728f,-.262f),new(0,1.728f,.262f));
            m.Box(new(0,1.512f,0),new(.6f,.02f,.4f),dark,.003f);
            // Books: thin ones about lentils, thick ones about patience.
            int[] covers = { 0x5E9A4B,0xE0B45E,0x3F7A8C,0xD9D2BC,0x7FAE5E,0x9B5C7A,0xC98B5A,0x2F6A55 };
            for (int shelf=0;shelf<2;shelf++)
            {
                float x = -.25f, y = shelf==0?1.106f:1.314f;
                for (int i=0;x<.235f;i++)
                {
                    float t = .022f+.012f*Mathf.Repeat(i*.7549f+shelf*.3f,1), h = .125f+.045f*Mathf.Repeat(i*.5698f+shelf*.5f,1);
                    // Leave the middle of the lower shelf to the one that is not approved.
                    if (shelf==0&&x>-.17f&&x<.13f) { x = .135f; continue; }
                    bool tilt = i==5;
                    m.Box(new(x+t*.5f,y+h*.5f,-.045f),new(t-.002f,h,.13f),covers[(i*3+shelf*5)%8],.003f,new(0,0,tilt?-7:0));
                    m.Box(new(x+t*.5f,y+h*.74f,.0205f),new(t-.002f,.008f,.002f),trim,0,new(0,0,tilt?-7:0));
                    x += t+(tilt?.014f:0);
                }
            }
            // Door frame, handle and what it says.
            for (int s=-1;s<=1;s+=2) m.Box(new(s*.272f,1.3f,.2f),new(.045f,.42f,.02f),trim,.006f);
            m.Box(new(0,1.112f,.2f),new(.59f,.045f,.02f),trim,.006f);
            m.Box(new(0,1.488f,.2f),new(.59f,.045f,.02f),trim,.006f);
            m.Oval(new(-.262f,1.3f,.216f),new(.012f,.012f,.012f),Brass,10);
            Front("FREE BOOKS",0,1.585f,.2005f,.052f,trim,.19f,0,.3f);
            Front("APPROVED",0,1.535f,.2005f,.03f,Gold,.18f,0,.3f);
            m.Batch("Little library");
            Pane(model,new(0,1.3f,.197f),.51f,.34f,new Color(.45f,.62f,.66f,.09f));
        }

        void OldBook()
        {
            // Stands with its cover to the glass: about the only one here with a picture on it.
            const float y = -.075f;
            m.Box(new(0,y+.088f,0),new(.142f,.176f,.03f),0xEAD9AE,.002f,new(-6,0,0));
            m.Box(new(0,y+.09f,.0185f),new(.15f,.184f,.006f),0x9C2B22,.003f,new(-6,0,0));
            m.Box(new(0,y+.09f,-.0175f),new(.15f,.184f,.006f),0x9C2B22,.003f,new(-6,0,0));
            m.Box(new(.075f,y+.09f,.0f),new(.006f,.184f,.04f),0x7C211B,.003f,new(-6,0,0));
            var q = Quaternion.Euler(-6,0,0);
            Vector3 On(float a,float b) => new Vector3(0,y+.09f,0)+q*new Vector3(a,b,.022f);
            m.Tube(Gold,.0028f,On(-.045f,.0f),On(.045f,0));
            for (int s=-1;s<=1;s+=2)
            {
                m.Box(On(s*.036f,0),new(.009f,.04f,.004f),Gold,.001f,new(-6,0,0));
                m.Box(On(s*.047f,0),new(.007f,.028f,.004f),Gold,.001f,new(-6,0,0));
            }
            m.Write("MIGHTY MEN",On(0,.058f),Vector3.left,q*Vector3.up,.017f,Gold,.19f,0,.125f);
            m.Write("OF THE OLD DAYS",On(0,-.052f),Vector3.left,q*Vector3.up,.012f,Gold,.19f,0,.125f);
            m.Batch("Old book");
        }
    }
}
