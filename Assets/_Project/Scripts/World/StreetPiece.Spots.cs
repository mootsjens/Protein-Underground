using UnityEngine;

namespace ProteinUnderground.World
{
    // Where customers wait. The old blocks stand to the east of the spot, so the front of everything here looks west.
    public sealed partial class StreetPiece
    {
        void Vending()
        {
            var block = transform.Find("Prop");
            var at = block ? block.localPosition : new Vector3(1.5f, 1, 0);
            var turn = (block ? block.localRotation : Quaternion.identity) * Quaternion.Euler(0, 270, 0);
            // A brick keeps it from falling on a customer again.
            m.Box(new(1.17f,.034f,-.32f),new(.13f,.068f,.22f),0xB4573C,.008f,new(0,8,0));
            m.Box(new(1.17f,.034f,.34f),new(.13f,.068f,.22f),0xA44C36,.008f,new(0,-14,0));
            m.Batch("Bricks");
            var whole = m;
            var lean = Part("Vending machine",at,turn);
            m = MeshAt(lean);
            const int red = 0xC64434, dark = 0x8F2C2B, deep = 0x5E2027;
            const float w = .55f, d = .4f;
            // Cabinet: a hollow behind the glass, controls to its right as you face it.
            m.Box(new(0,-.965f,-.01f),new(1.04f,.07f,.7f),Night,.008f);
            m.Box(new(0,0,-d+.03f),new(w*2,1.9f,.06f),dark,.012f);
            m.Box(new(0,.965f,0),new(w*2,.07f,d*2),red,.022f);
            m.Box(new(0,-.64f,0),new(w*2,.6f,d*2),red,.022f);
            m.Box(new(-.37f,.29f,0),new(.36f,1.32f,d*2),red,.02f);
            m.Box(new(.515f,.29f,-.01f),new(.05f,1.32f,d*2-.04f),dark,.008f);
            // Its side has met a lot of boots.
            Vector3 Side(float u,float v)
            {
                float z = Mathf.Lerp(-d+.02f,d-.02f,u), y = Mathf.Lerp(-.9f,.93f,v);
                float dent = .035f*Mathf.Exp(-((z-.1f)*(z-.1f)+(y+.35f)*(y+.35f))*38)+.028f*Mathf.Exp(-((z+.12f)*(z+.12f)*60+(y-.35f)*(y-.35f)*22));
                return new(w+.0035f-dent,y,-z);
            }
            m.Box(new(w-.028f,.01f,0),new(.05f,1.86f,d*2-.06f),deep,.004f);
            m.Sheet(red,22,40,(u,v)=>Side(u,v));
            m.Sheet(red,22,40,(u,v)=>{ var p = Side(1-u,v); return new(-p.x,p.y,p.z); });
            for (int s=-1;s<=1;s+=2) m.Box(new(s*(w+.001f),.93f,0),new(.012f,.05f,d*2-.01f),dark,.004f);
            // Lit header, long since dark.
            m.Box(new(0,.88f,d-.012f),new(1.02f,.17f,.05f),Cream,.012f);
            Front("SNACK-O-MATIC",0,.885f,d+.0135f,.088f,red,.2f,0,.94f);
            // Shelves and spirals with nothing in them.
            m.Box(new(.15f,.24f,-.09f),new(.69f,1.16f,.03f),0x3A3F4B,0);
            for (int r=0;r<4;r++)
            {
                float y = -.25f+r*.27f;
                m.Box(new(.15f,y-.02f,.115f),new(.69f,.016f,.39f),SteelDark,.003f);
                m.Box(new(.15f,y-.028f,.315f),new(.69f,.05f,.012f),Chrome,.003f);
                for (int c=0;c<3;c++)
                {
                    float x = .15f+(c-1)*.215f;
                    var coil = new Vector3[34];
                    for (int i=0;i<34;i++)
                    {
                        float a = i*.88f+c+r;
                        coil[i] = new(x+Mathf.Cos(a)*.068f,y+.078f+Mathf.Sin(a)*.068f,-.06f+i*.0106f);
                    }
                    if (r==1&&c==0) for (int i=22;i<34;i++) coil[i] += new Vector3((i-22)*.004f,-(i-22)*(i-22)*.0004f,0); // this one was pulled
                    m.Tube(0xB9C3C6,.0045f,coil);
                    m.Box(new(x,y-.027f,.3235f),new(.06f,.03f,.003f),Paper,.001f);
                }
            }
            // The last packet in town, stuck since the regime came in.
            m.Box(new(.365f,.255f,.275f),new(.12f,.16f,.045f),Leaf,.014f,new(-24,8,9));
            m.Box(new(.367f,.258f,.3f),new(.08f,.07f,.006f),Cream,.002f,new(-24,8,9));
            m.Oval(new(.24f,-.3f,.2f),new(.012f,.007f,.01f),Ink,8,new(0,30,0)); // something lives here
            m.Box(new(-.165f,.24f,d-.012f),new(.05f,1.2f,.035f),Chrome,.008f);
            m.Box(new(.5f,.24f,d-.012f),new(.05f,1.2f,.035f),Chrome,.008f);
            foreach (float y in new[]{-.345f,.79f}) m.Box(new(.165f,y,d-.012f),new(.7f,.05f,.035f),Chrome,.008f);
            // Cracks run out from where a fist went in.
            var hit = new Vector3(.02f,.42f,d-.0125f);
            float[] rays = { 12,48,83,121,160,205,247,288,331 };
            for (int i=0;i<rays.Length;i++)
            {
                float a = rays[i], length = .13f+.11f*Mathf.Abs(Mathf.Sin(i*2.7f));
                var mid = hit+Quaternion.Euler(0,0,a)*Vector3.right*length;
                var end = mid+Quaternion.Euler(0,0,a+(i%2==0?17:-14))*Vector3.right*length*.6f;
                end.x = Mathf.Clamp(end.x,-.135f,.47f); end.y = Mathf.Clamp(end.y,-.31f,.76f);
                m.Tube(0xF2F8F7,.0021f,hit,mid,end);
                var next = hit+Quaternion.Euler(0,0,rays[(i+1)%rays.Length])*Vector3.right*.085f;
                m.Tube(0xE4EFEE,.0017f,hit+Quaternion.Euler(0,0,a)*Vector3.right*.085f,next);
            }
            // Buttons, coin slot, a tray you can lose an arm in.
            const float px = -.365f, face = d+.001f;
            m.Box(new(px,.3f,face),new(.24f,.62f,.012f),Night,.006f);
            m.Box(new(px,.53f,face+.007f),new(.18f,.075f,.01f),0x21352F,.003f);
            Front("SORRY",px,.53f,face+.0128f,.038f,0x7FBE6A,.17f);
            for (int i=0;i<12;i++)
                if (i!=7) m.Box(new(px+(1-i%3)*.058f,.42f-i/3*.055f,face+.01f),new(.042f,.038f,.014f),i==11?Coral:Paper,.005f,new(0,0,i==4?14:0));
                else m.Box(new(px+(1-i%3)*.058f,.42f-i/3*.055f,face+.0065f),new(.036f,.032f,.002f),0x11151C,0);
            m.Box(new(px-.045f,.13f,face+.009f),new(.06f,.075f,.012f),Chrome,.004f);
            m.Box(new(px-.045f,.135f,face+.0155f),new(.007f,.044f,.002f),Ink,0);
            m.Oval(new(px+.05f,.13f,face+.012f),new(.022f,.022f,.014f),Chrome,14);
            m.Box(new(px,-.0f,face+.003f),new(.15f,.1f,.012f),Night,.01f);
            m.Box(new(.08f,-.6f,face),new(.62f,.22f,.012f),Night,.008f);
            m.Box(new(.08f,-.575f,face+.009f),new(.56f,.13f,.016f),SteelDark,.006f,new(-9,0,0));
            Front("PUSH",.08f,-.575f,face+.0215f,.04f,Chrome,.17f);
            for (int i=0;i<5;i++) m.Box(new(0,-.8f-i*.024f,face-.001f),new(.8f,.01f,.004f),deep,0);
            foreach (var (x,y,sx,sy,n) in new[]{(-.44f,-.36f,.16f,.1f,3),(.42f,-.78f,.2f,.13f,5),(-.2f,-.87f,.24f,.09f,2),(.47f,-.42f,.09f,.16f,7)})
            {
                m.Blot(new(x,y,face-.0004f),Vector3.left,Vector3.up,sx,sy,0xA5492F,n);
                m.Blot(new(x,y,face+.0004f),Vector3.left,Vector3.up,sx*.62f,sy*.6f,Rust,n);
            }
            // The note has been there for longer than the machine worked.
            var tilt = new Vector3(0,0,-5);
            m.Box(new(.2f,.13f,d+.012f),new(.36f,.25f,.003f),Paper,.001f,tilt);
            for (int s=-1;s<=1;s+=2) m.Box(new(.2f+s*.15f,.13f+.12f-s*.013f,d+.0145f),new(.085f,.026f,.002f),0xE4D9A4,0,new(0,0,-s*38));
            Vector3 nr = Quaternion.Euler(tilt)*Vector3.left, nu = Quaternion.Euler(tilt)*Vector3.up;
            var paper = new Vector3(.2f,.13f,d+.0142f);
            m.Write("OUT OF ORDER",paper+nu*.055f,nr,nu,.05f,0xB23A2E,.2f,.5f,.32f);
            m.Write("SO IS THE",paper-nu*.012f,nr,nu,.028f,Ink,.16f,.5f);
            m.Write("GOVERNMENT",paper-nu*.055f,nr,nu,.034f,Ink,.16f,.5f);
            m.Batch("Vending machine");
            m.Finish();
            Pane(lean,new(.165f,.24f,d-.017f),.66f,1.1f,new Color(.45f,.62f,.66f,.1f));
            m = whole;
        }

        void Laundry()
        {
            // 0.9 x 0.8 x 0.9 of soap powder with 0.8 of washing on top.
            m.Space(new(1.4f,0,.5f),270);
            m.Box(new(0,.045f,0),new(.9f,.03f,.88f),0xB98A54,.006f);
            foreach (float x in new[]{-.4f,0,.4f}) m.Box(new(x,.016f,0),new(.08f,.032f,.88f),0x9A6F42,.005f);
            Soap(-.225f,.06f,.22f,.42f,.735f,.42f,0x2F8F8A,0xF7F0DC,"SUDS","NOW WITH LESS SMELL",4);
            Soap(.225f,.06f,.215f,.42f,.735f,.43f,0xE9A53B,0xFFF3D3,"DUDS","GENTLE ON KALE STAINS",-3);
            Soap(-.22f,.06f,-.225f,.43f,.735f,.42f,0xCB4F3C,0xFFF3D3,"SUDS","",1);
            Soap(.23f,.06f,-.225f,.42f,.735f,.42f,0x2F8F8A,0xF7F0DC,"DUDS","",-2);
            m.Batch("Soap powder");

            // A wicker basket.
            m.Space(new(1.4f,0,.5f),270);
            const float y0 = .797f, tall = .42f;
            const int cane = 0xD29A56, shade = 0xAA7440, lip = 0x8A5930;
            float Wide(float t) => Mathf.Lerp(.31f,.385f,t);
            m.Turn(shade,new(0,y0,0),default,30,(0,.001f),(0,.31f),(tall,.378f),(tall,.355f),(.05f,.29f),(.05f,.001f));
            for (int r=0;r<7;r++)
            for (int k=0;k<30;k++)
            {
                // Over one, under one.
                float t = (r+.5f)/7, a = k*12, bulge = (k+r)%2==0?.009f:-.003f;
                var spot = Quaternion.Euler(0,a,0)*new Vector3(0,y0+t*tall,Wide(t)+bulge);
                m.Box(spot,new(Wide(t)*.215f,tall/7*.86f,.014f),(k+r)%2==0?cane:0xBE874A,.006f,new(-10,a,0));
            }
            m.Turn(lip,new(0,y0+tall,0),default,30,(-.02f,.372f),(-.01f,.4f),(.012f,.404f),(.024f,.39f),(.018f,.362f),(-.02f,.36f));
            for (int s=-1;s<=1;s+=2)
                m.Tube(lip,.014f,new(s*.385f,y0+tall,-.1f),new(s*.4f,y0+tall+.075f,-.075f),new(s*.4f,y0+tall+.09f,0),new(s*.4f,y0+tall+.075f,.075f),new(s*.385f,y0+tall,.1f));
            // What did not fit in the machine.
            Cloth(new(-.12f,y0+.43f,.08f),.25f,.13f,0xF3EBD5,3);
            Cloth(new(.15f,y0+.45f,-.05f),.23f,.16f,0x6FA3B8,8);
            Cloth(new(-.06f,y0+.5f,-.14f),.24f,.15f,0xD96A4E,5);
            Cloth(new(.08f,y0+.56f,.1f),.2f,.13f,0x7FAE5E,1);
            Cloth(new(-.02f,y0+.65f,0),.16f,.1f,0xF0C25A,6);
            // A vest over the side, much too large for a citizen in good standing.
            Vector3 Vest(float u,float v,float off)
            {
                float a = Mathf.Lerp(-.36f,.36f,u), drop = v*.52f, over = Mathf.Clamp01(drop/.16f);
                float r2 = .33f+over*.085f-Mathf.Max(0,drop-.16f)*.12f+off+.006f*Mathf.Sin(u*19+v*5)*v;
                return new(Mathf.Sin(a)*r2,y0+tall+.055f-over*over*.03f-Mathf.Max(0,drop-.13f),Mathf.Cos(a)*r2);
            }
            m.Sheet(0xF7F2E4,16,14,(u,v)=>Vest(u,1-v,.004f));
            m.Sheet(0xD9D3C2,16,14,(u,v)=>Vest(1-u,1-v,-.002f));
            m.Sheet(Coral,16,2,(u,v)=>Vest(u,.72f-v*.09f,.0065f));
            // One sock got away.
            m.Oval(new(.3f,.835f-.02f,.36f),new(.03f,.018f,.075f),0xF7F2E4,12,new(0,24,0));
            m.Batch("Laundry basket");

            void Soap(float x,float y,float z,float w,float h,float d,int box,int panel,string brand,string claim,float turn)
            {
                var q = Quaternion.Euler(0,turn,0);
                var c = new Vector3(x,y+h*.5f,z);
                Vector3 P(float a,float b,float e) => c+q*new Vector3(a,b,e);
                m.Box(c,new(w,h,d),box,.01f,new(0,turn,0));
                m.Box(P(0,h*.5f-.045f,0),new(w+.004f,.022f,d+.004f),panel,.003f,new(0,turn,0));
                if (claim=="") return;
                float f = d*.5f;
                m.Turn(panel,P(0,.06f,f),new(90,0,-turn),28,(0,.165f),(.004f,.163f),(.004f,.001f));
                m.Write(brand,P(0,.08f,f+.0055f),q*Vector3.left,Vector3.up,.085f,box,.22f,0,.28f);
                for (int i=0;i<3;i++) m.Oval(P(-.07f+i*.065f,-.03f+(i%2)*.022f,f+.006f),new(.026f+i%2*.008f,.026f+i%2*.008f,.004f),0x9FD3DD,14);
                m.Write(claim,P(0,-.2f,f+.0012f),q*Vector3.left,Vector3.up,.024f,panel,.18f,0,w*.86f);
                m.Write("WASHES WHITER THAN TOFU",P(0,-.25f,f+.0012f),q*Vector3.left,Vector3.up,.024f,panel,.18f,0,w*.86f);
            }
            void Cloth(Vector3 at,float r,float h,int colour,int seed) =>
                m.Sheet(colour,26,12,(u,v)=>
                {
                    float a = -u*Mathf.PI*2, k = Mathf.Sin(v*Mathf.PI*.5f+.0001f);
                    float fold = 1+.13f*Mathf.Sin(a*3+seed)+.07f*Mathf.Sin(a*7+seed*2+v*5);
                    float round = Mathf.Cos(v*Mathf.PI*.5f);
                    return at+new Vector3(Mathf.Cos(a)*r*round*fold,h*k*(1+.1f*Mathf.Sin(a*4+seed+v*7))-.05f,Mathf.Sin(a)*r*round*fold);
                });
        }

        void BinAlley()
        {
            Wheelie(new(1.4f,0,1.5f),272,false);
            Wheelie(new(1.4f,0,.4f),267,true);
            // The bag that did not make it, between the two.
            m.Space(new(1.42f,0,.95f),270);
            Sack(new(0,0,.2f),.145f,.42f,0x2E3336,2);
            m.Batch("Alley bins");

            void Wheelie(Vector3 at,float yaw,bool full)
            {
                m.Space(at,yaw);
                const int green = 0x3F7A52, dark = 0x27493A, tab = 0xEDA739, tyre = 0x24282C;
                const float w = .39f, d = .47f, top = 1.06f;
                float W(float t) => Mathf.Lerp(w*.8f,w,t);
                float D(float t) => Mathf.Lerp(d*.74f,d,t);
                Vector3 P(float x,float t,float z) => new(x*W(t),.09f+t*(top-.09f),z*D(t));
                m.Panel(P(-1,0,1),P(1,0,1),P(1,1,1),P(-1,1,1),green);
                m.Panel(P(1,0,-1),P(-1,0,-1),P(-1,1,-1),P(1,1,-1),green);
                m.Panel(P(1,0,1),P(1,0,-1),P(1,1,-1),P(1,1,1),green);
                m.Panel(P(-1,0,-1),P(-1,0,1),P(-1,1,1),P(-1,1,-1),green);
                m.Box(new(0,.08f,0),new(W(0)*2,.04f,D(0)*2),dark,.01f);
                m.Box(new(0,.8f,.022f+D(.75f)*.0f),new(W(.75f)*2+.03f,.035f,D(.75f)*2+.03f),dark,.012f);
                m.Box(new(0,top,0),new(w*2+.03f,.06f,d*2+.03f),dark,.016f);
                m.Box(new(0,top+.032f,0),new(w*2-.03f,.004f,d*2-.03f),0x15201C,0);
                for (int s=-1;s<=1;s+=2)
                {
                    // Ribs down the front, wheels at the back.
                    for (int i=0;i<2;i++)
                    {
                        float x = s*(.72f+.0f*i);
                        m.Tube(dark,.014f,P(x,.04f,1.0f),P(x,.7f,1.0f));
                    }
                    m.Turn(tyre,new(s*.3f,.12f,-d*.84f),new(0,0,90),20,(-.045f,.001f),(-.045f,.105f),(-.035f,.12f),(.035f,.12f),(.045f,.105f),(.045f,.001f));
                    m.Turn(Steel,new(s*.348f,.12f,-d*.84f),new(0,0,-s*90),14,(0,.055f),(.006f,.05f),(.006f,.001f));
                }
                m.Tube(tyre,.014f,new(-.33f,.12f,-d*.84f),new(.33f,.12f,-d*.84f));
                m.Tube(dark,.018f,new(-.28f,top+.01f,-d-.0f),new(-.28f,top+.04f,-d-.04f),new(.28f,top+.04f,-d-.04f),new(.28f,top+.01f,-d));
                // Label, on the slope of the front.
                float slope = Mathf.Atan2(d-D(0),top-.09f)*Mathf.Rad2Deg;
                var up = Quaternion.Euler(slope,0,0)*Vector3.up;
                var out3 = Quaternion.Euler(slope,0,0)*Vector3.forward;
                var mid = P(0,.47f,1)+out3*.004f;
                m.Box(mid,new(.46f,.38f,.012f),Cream,.006f,new(slope,0,0));
                if (full)
                {
                    m.Write("REFUSE",mid+up*.07f+out3*.0068f,Vector3.left,up,.095f,dark,.2f,0,.4f);
                    m.Write("TO BE WEAK",mid-up*.055f+out3*.0068f,Vector3.left,up,.05f,0xB23A2E,.19f,1.2f,.4f);
                }
                else
                {
                    m.Oval(mid-up*.03f+out3*.008f,new(.075f,.12f,.01f),tab,16,new(slope,0,0));
                    for (int i=-1;i<=1;i++) m.Oval(mid+up*.115f+new Vector3(i*.04f,0,0)+out3*.008f,new(.02f,.055f,.008f),Leaf,10,new(slope,0,-i*28));
                    for (int s=-1;s<=1;s+=2) m.Oval(mid+up*.0f+new Vector3(s*.026f,0,0)+out3*.018f,new(.0095f,.013f,.004f),Ink,8,new(slope,0,0));
                    m.Tube(Ink,.0045f,mid-up*.05f+new Vector3(-.03f,0,0)+out3*.0185f,mid-up*.066f+out3*.0185f,mid-up*.05f+new Vector3(.03f,0,0)+out3*.0185f);
                }
                foreach (var (x,t,sx,n) in new[]{(-.5f,.12f,.22f,3),(.45f,.86f,.16f,6)}) m.Blot(P(x,t,1)+out3*.0022f,Vector3.left,up,sx,.1f,0x35694A,n);
                // Lid: shut on one, on top of far too much on the other.
                float angle = full?-19:0;
                var hinge = new Vector3(0,top+.045f,-d);
                var tip = Quaternion.Euler(angle,0,0);
                Vector3 Dome(float u,float v)
                {
                    float x = (u-.5f)*2, z = v;
                    float rise = .055f*Mathf.Sqrt(Mathf.Max(0,1-x*x*x*x))*Mathf.Sqrt(Mathf.Max(0,1-Mathf.Pow(Mathf.Abs(z*2-1),4)));
                    return hinge+tip*new Vector3(x*(w+.015f),.022f+rise,z*(d*2+.03f)-.01f);
                }
                m.Sheet(green,16,16,(u,v)=>Dome(1-u,v));
                m.Box(hinge+tip*new Vector3(0,.005f,d+.005f),new(w*2+.05f,.035f,d*2+.05f),dark,.012f,new(angle,0,0));
                m.Box(hinge+tip*new Vector3(0,.01f,d*2+.045f),new(.3f,.03f,.045f),tab,.01f,new(angle,0,0));
                if (!full) return;
                Sack(new(-.15f,top-.02f,.17f),.2f,.27f,0x2E3336,5);
                Sack(new(.17f,top-.04f,.2f),.18f,.25f,0x3B4447,9);
                // Somebody ate very well, once.
                m.Turn(0xB9C3C6,new(.02f,top+.07f,.44f),new(70,20,0),16,(0,.001f),(0,.04f),(.09f,.04f),(.09f,.036f),(.01f,.035f),(.01f,.001f));
            }

            void Sack(Vector3 foot,float r,float h,int colour,int seed)
            {
                m.Sheet(colour,24,14,(u,v)=>
                {
                    float a = -u*Mathf.PI*2;
                    float body = v<.72f?Mathf.Sqrt(Mathf.Max(0,1-Mathf.Pow((v/.72f-.42f)/.62f,2))):Mathf.Lerp(.3f,.2f,(v-.72f)/.06f);
                    if (v>.78f) body = Mathf.Lerp(.2f,.42f,(v-.78f)/.22f);
                    float fold = 1+.09f*Mathf.Sin(a*4+seed+v*6)+.05f*Mathf.Sin(a*9+seed*3);
                    return foot+new Vector3(Mathf.Cos(a)*r*body*fold,v*h,Mathf.Sin(a)*r*body*fold);
                });
                m.Turn(0xE0B45E,foot+Vector3.up*(h*.76f),default,12,(-.008f,r*.2f),(-.008f,r*.27f),(.008f,r*.27f),(.008f,r*.2f));
            }
        }
    }
}
