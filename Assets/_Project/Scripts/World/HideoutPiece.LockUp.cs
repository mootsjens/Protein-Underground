using UnityEngine;

namespace ProteinUnderground.World
{
    // Bed, rinsing sink, Big Ron's envelope, wage tin and cash drop.
    public sealed partial class HideoutPiece
    {
        void Bed()
        {
            // The pillow is at -X.
            foreach (float x in new[]{-1.05f,1.05f})
            for (int s=-1;s<=1;s+=2)
                m.Turn(Walnut,new(x,0,s*.5f),default,14,(0,.026f),(.1f,.036f),(.14f,.028f),(.16f,.045f),(x<0?1.05f:.62f,.045f),(x<0?1.07f:.64f,.03f),
                    (x<0?1.09f:.66f,.046f),(x<0?1.13f:.7f,.046f),(x<0?1.16f:.73f,.028f),(x<0?1.17f:.74f,.001f));
            // Head and foot: slats between two rails, one of them replaced.
            foreach (float x in new[]{-1.05f,1.05f})
            {
                float high = x<0?.99f:.56f;
                m.Box(new(x,high,0),new(.055f,.1f,.93f),Oak,.018f);
                m.Box(new(x,.32f,0),new(.05f,.13f,.93f),Oak,.014f);
                for (int i=-2;i<=2;i++) m.Box(new(x,(high+.36f)*.5f,i*.175f),new(.026f,high-.38f,.115f),x<0&&i==1?Pine:0x96492E,.008f,new(x<0&&i==1?2.5f:0,0,0));
            }
            for (int s=-1;s<=1;s+=2) m.Box(new(0,.3f,s*.5f),new(2.06f,.15f,.045f),Oak,.014f);
            m.Box(new(0,.33f,0),new(2.04f,.05f,.95f),Walnut,.006f);
            // Mattress with piping and stripes.
            m.Box(new(.0f,.44f,0),new(2.0f,.19f,.93f),Cream,.055f);
            for (int s=-1;s<=1;s+=2)
            {
                foreach (float y in new[]{.375f,.505f}) m.Tube(0x8AA7B4,.008f,new(-.95f,y,s*.459f),new(.95f,y,s*.459f));
                for (int i=0;i<6;i++) m.Box(new(-.93f+i*.12f,.44f,s*.4655f),new(.03f,.09f,.003f),0x8AA7B4,.001f);
            }

            // The blanket hangs over both sides and the foot, with creases where somebody sat.
            Vector3 Drape(float u,float v)
            {
                float x = Mathf.Lerp(-.36f,1.012f,v), s = (u-.5f)*1.5f, side = Mathf.Sign(s), a = Mathf.Abs(s);
                float z, y;
                const float flat = .43f, bend = .06f;
                if (a < flat) { z = a; y = .559f; }
                else if (a < flat+bend*1.57f) { float t=(a-flat)/bend; z = flat+Mathf.Sin(t)*bend; y = .499f+Mathf.Cos(t)*bend; }
                else { float down=a-flat-bend*1.57f; z = flat+bend+.018f*Mathf.Sin(v*23+side)*Mathf.Min(1,down*7); y = .499f-down; }
                float top = Mathf.Clamp01(1-(a-.3f)/.16f);
                y += top*(.010f*Mathf.Sin(x*9+s*5)+.007f*Mathf.Sin(s*15-x*7)+.012f);
                y -= top*.017f*Mathf.Exp(-((x-.45f)*(x-.45f)*9+(s-.13f)*(s-.13f)*22));
                y -= .03f*Mathf.Pow(Mathf.Clamp01((v-.93f)/.07f),2);
                return new(x,y,z*side);
            }
            const int wool = 0x6E9A57;
            m.Sheet(wool,44,34,Drape);
            // A border stripe near the hem.
            foreach (var band in new[]{(.80f,.84f,Cream),(.855f,.93f,Coral),(.945f,.97f,Cream)})
                m.Sheet(band.Item3,44,3,(u,v)=>Drape(u,Mathf.Lerp(band.Item1,band.Item2,v))+Out(u)*.0025f);
            // Turned back at the pillow.
            m.Sheet(0xF3E6C6,44,10,(u,v)=>
            {
                float t = v*Mathf.PI;
                return Drape(u,.0f)+new Vector3(.17f-.2f*Mathf.Cos(t*.5f)+.03f,0,0)+Out(u)*(.004f+.03f*Mathf.Sin(t));
            });
            // Sewn-on patch, and the stitches.
            m.Sheet(Gold,10,10,(u,v)=>Drape(.565f+u*.12f,.46f+v*.14f)+Vector3.up*.006f);
            for (int i=0;i<4;i++)
            {
                float t=(i+.5f)/4;
                foreach (var p in new[]{(.565f,.46f+t*.14f,true),(.685f,.46f+t*.14f,true),(.565f+t*.12f,.46f,false),(.565f+t*.12f,.6f,false)})
                    m.Box(Drape(p.Item1,p.Item2)+Vector3.up*.0085f,p.Item3?new(.008f,.003f,.034f):new(.034f,.003f,.008f),Walnut,0);
            }
            // The pillow keeps the shape of a heavy head.
            Vector3 Down(float u,float v,float lift)
            {
                float a=(u-.5f)*2, b=(v-.5f)*2;
                float edge = Mathf.Sqrt(Mathf.Max(0,1-Mathf.Pow(Mathf.Abs(a),3.2f)))*Mathf.Sqrt(Mathf.Max(0,1-Mathf.Pow(Mathf.Abs(b),3.2f)));
                float pinch = 1-.07f*(a*a*b*b);
                float h = edge*lift;
                if (lift>0) h -= .055f*Mathf.Exp(-(a*a*3.4f+b*b*5))-.004f*Mathf.Sin(a*11+b*4)*edge;
                return new(-.74f+b*.2f*pinch-.02f*edge,.6f+h+(b<0?.03f*-b:0),a*.345f*pinch);
            }
            m.Sheet(0xF7F1E2,26,20,(u,v)=>Down(u,v,.085f));
            m.Sheet(0xDDD3BE,26,20,(u,v)=>Down(1-u,v,-.06f));
            m.Batch("Bed");

            static Vector3 Out(float u)
            {
                float s=(u-.5f)*1.5f;
                float t=Mathf.Clamp01((Mathf.Abs(s)-.43f)/.094f)*Mathf.PI*.5f;
                return new(0,Mathf.Cos(t),Mathf.Sign(s)*Mathf.Sin(t));
            }
        }

        /// <summary>How deep the rinsing basin is; the rinsing view draws its water on it.</summary>
        internal const float BasinFloor = .872f;

        void Sink()
        {
            const int paint = 0x6F9E9B, dark = 0x4B7473, enamel = 0xF2EEE1, shade = 0xD5D2C6;
            // Cupboard: one door left. The other one is holding up a shelf somewhere.
            m.Box(new(0,.075f,-.02f),new(.8f,.13f,.44f),Ink,.008f);
            foreach (float x in new[]{-.43f,.43f}) m.Box(new(x,.485f,0),new(.04f,.71f,.54f),paint,.01f);
            m.Box(new(0,.485f,0),new(.03f,.69f,.5f),dark,.004f);
            m.Box(new(0,.485f,-.255f),new(.84f,.7f,.02f),0x33403F,0);
            m.Box(new(0,.155f,0),new(.84f,.03f,.52f),dark,.006f);
            m.Box(new(0,.805f,.245f),new(.84f,.07f,.05f),paint,.01f);
            m.Box(new(-.215f,.465f,.262f),new(.395f,.6f,.026f),paint,.01f);
            m.Box(new(-.215f,.465f,.2755f),new(.29f,.48f,.008f),dark,.003f);
            m.Box(new(-.215f,.465f,.2775f),new(.265f,.455f,.008f),0x83B2AD,.003f);
            m.Turn(Brass,new(-.055f,.53f,.275f),new(90,0,0),16,(0,.012f),(.016f,.012f),(.022f,.024f),(.034f,.024f),(.04f,.012f),(.04f,.001f));
            foreach (float y in new[]{.24f,.69f}) m.Box(new(-.4f,y,.279f),new(.035f,.05f,.012f),Brass,.004f);
            // Hinges without a door, the drain pipe and the bucket that makes it work.
            foreach (float y in new[]{.24f,.69f}) m.Box(new(.405f,y,.262f),new(.012f,.05f,.03f),Brass,.004f);
            m.Tube(Steel,.028f,new(.1f,.86f,.0f),new(.17f,.7f,.03f),new(.17f,.47f,.05f),new(.185f,.425f,.05f),new(.225f,.41f,.05f),new(.265f,.425f,.05f),
                new(.28f,.47f,.05f),new(.28f,.55f,.04f),new(.29f,.585f,.02f),new(.31f,.6f,-.04f),new(.31f,.6f,-.25f));
            m.Turn(Brass,new(.17f,.6f,.043f),default,16,(0,.028f),(0,.038f),(.045f,.038f),(.045f,.028f));
            m.Turn(Coral,new(.21f,.17f,.08f),default,22,(0,.001f),(0,.075f),(.2f,.1f),(.2f,.108f),(.214f,.108f),(.214f,.098f),(.05f,.07f));
            m.Turn(0x5E90A0,new(.21f,.17f,.08f),default,22,(.15f,.093f),(.15f,.001f));

            // A hollow enamel basin with a chip out of it.
            const float left=-.36f, right=.36f, back=-.215f, front=.195f, rim=.96f;
            m.Box(new(0,.9f,(front+.265f)*.5f),new(.88f,.12f,.265f-front),enamel,.022f);
            m.Box(new(0,.9f,(back-.27f)*.5f),new(.88f,.12f,.27f+back),enamel,.02f);
            for (int s=-1;s<=1;s+=2) m.Box(new(s*.4f,.9f,-.005f),new(.08f,.12f,.5f),enamel,.022f);
            m.Turn(Ink,new(.33f,rim-.0008f,.235f),default,8,(0,.011f),(.0012f,.009f),(.0014f,.001f));
            const float inset = .055f;
            Vector3 A(float x,float z) => new(x,rim-.018f,z);
            Vector3 B(float x,float z) => new(x-Mathf.Sign(x)*inset,BasinFloor,z-Mathf.Sign(z)*inset);
            Wall(new(left,0,back),new(right,0,back));
            Wall(new(right,0,back),new(right,0,front));
            Wall(new(right,0,front),new(left,0,front));
            Wall(new(left,0,front),new(left,0,back));
            m.Panel(B(left,front),B(right,front),B(right,back),B(left,back),enamel);
            m.Turn(Chrome,new(0,BasinFloor,0),default,22,(0,.056f),(.0015f,.054f),(.0015f,.036f),(.0006f,.001f));
            // Tiles behind it, not quite one set.
            m.Box(new(0,1.115f,-.263f),new(.88f,.31f,.018f),0xB9B09C,.004f);
            for (int i=0;i<6;i++)
            for (int j=0;j<2;j++)
                if (i!=5||j!=1) m.Box(new(-.3625f+i*.145f,1.043f+j*.146f,-.254f),new(.137f,.138f,.012f),(i*3+j)%7==2?0x7FB0AE:(i+j)%3==0?0xEFE6CF:0xF7F1E0,.005f);
            // The spout ends straight above where the rinsing view runs its water.
            m.Turn(Chrome,new(0,1.12f,-.248f),new(90,0,0),18,(0,.034f),(.008f,.032f),(.014f,.02f));
            m.Tube(Chrome,.0145f,new(0,1.12f,-.245f),new(0,1.135f,-.236f),new(0,1.17f,-.23f),new(0,1.196f,-.222f),new(0,1.205f,-.213f),new(0,1.198f,-.204f),new(0,1.17f,-.2f),new(0,1.075f,-.2f));
            m.Turn(Brass,new(0,1.056f,-.2f),default,16,(0,.0125f),(0,.019f),(.026f,.019f),(.026f,.012f));
            for (int s=-1;s<=1;s+=2)
            {
                m.Turn(Chrome,new(s*.125f,1.12f,-.248f),new(90,0,0),16,(0,.026f),(.008f,.024f),(.012f,.012f),(.034f,.012f),(.036f,.018f),(.046f,.018f),(.048f,.001f));
                for (int k=0;k<2;k++) m.Box(new(s*.125f,1.12f,-.206f),new(.092f,.017f,.014f),Chrome,.006f,new(0,0,45*s+k*90));
                m.Turn(s<0?Coral:0x3E7FB0,new(s*.125f,1.12f,-.199f),new(90,0,0),12,(0,.01f),(.003f,.008f),(.003f,.001f));
            }
            // Soap and a sponge that has seen protein.
            m.Box(new(.34f,rim+.012f,-.243f),new(.075f,.026f,.04f),Gold,.008f);
            m.Box(new(.34f,rim+.029f,-.243f),new(.075f,.009f,.04f),Leaf,.003f);
            m.Batch("Rinsing sink");

            void Wall(Vector3 p,Vector3 q) => m.Panel(B(p.x,p.z),B(q.x,q.z),A(q.x,q.z),A(p.x,p.z),shade);
        }

        void Envelope()
        {
            // On the wall: everything is turned round, so that +Z is the front.
            m.Space(default,180);
            const int kraft = 0xE0C189, under = 0xCBA768, dark = 0xB08B4E;
            const float z = -.030f;
            // Money looks out at the top.
            m.Box(new(.09f,.165f,z+.006f),new(.27f,.125f,.004f),0x6FA567,.0015f,new(0,0,7));
            m.Box(new(.09f,.165f,z+.0085f),new(.245f,.1f,.003f),0xA9CC95,.001f,new(0,0,7));
            m.Box(new(.03f,.16f,z+.012f),new(.27f,.125f,.004f),0x7DB374,.0015f,new(0,0,-4));
            m.Box(new(.03f,.16f,z+.0145f),new(.245f,.1f,.003f),0xB9D8A4,.001f,new(0,0,-4));
            Front("$",-.055f,.198f,z+.0165f,.036f,0x39693B,.17f);
            Front("$",.115f,.187f,z+.0165f,.036f,0x39693B,.17f);
            // Body with four folded flaps.
            m.Box(new(0,-.005f,z+.022f),new(.5f,.31f,.016f),under,.005f);
            float f = z+.0306f;
            Fold(new(-.25f,-.16f,f),new(-.25f,.15f,f),new(-.03f,-.02f,f+.003f),kraft);
            Fold(new(.25f,.15f,f),new(.25f,-.16f,f),new(.03f,-.02f,f+.003f),kraft);
            Fold(new(.25f,-.16f,f+.002f),new(-.25f,-.16f,f+.002f),new(0,.03f,f+.006f),0xE7CB97);
            Fold(new(-.252f,.152f,f+.004f),new(.252f,.152f,f+.004f),new(0,-.052f,f+.012f),0xF0D8A8);
            m.Box(new(-.126f,.05f,f+.0085f),new(.324f,.004f,.002f),dark,0,new(0,0,-39));
            m.Box(new(.126f,.05f,f+.0085f),new(.324f,.004f,.002f),dark,0,new(0,0,39));
            // Wax seal, pressed with a very large thumb.
            m.Blot(new(0,-.045f,f+.0135f),Vector3.left,Vector3.up,.125f,.125f,0x8E1E30,2);
            m.Turn(Cherry,new(0,-.045f,f+.0125f),new(90,0,0),22,(0,.05f),(.008f,.047f),(.011f,.04f),(.008f,.036f),(.008f,.001f));
            Front("R",0,-.045f,f+.0215f,.042f,0x7A1626,.2f);
            Front("OR ELSE",-.115f,-.127f,f+.0085f,.028f,Walnut,.17f,.5f);
            // Name tag above it, on its own pin.
            m.Box(new(0,.33f,z+.0035f),new(.33f,.115f,.006f),Paper,.002f,new(0,0,-2.5f));
            Front("BIG RON",0,.322f,z+.0072f,.06f,Cherry,.2f,.45f,.27f);
            Pin(0,.373f,z+.006f,Teal);
            Pin(0,.128f,f+.006f,Coral);
            m.Batch("Big Ron envelope");

            void Fold(Vector3 a,Vector3 b,Vector3 tip,int colour) => m.Panel(a,b,tip,tip,colour);
            void Pin(float x,float y,float at,int colour)
            {
                m.Turn(colour,new(x,y,at),new(90,0,0),14,(0,.007f),(.006f,.007f),(.008f,.017f),(.013f,.018f),(.018f,.012f),(.026f,.012f),(.03f,.016f),(.034f,.013f),(.036f,.001f));
            }
        }

        void WageTin()
        {
            m.Space(default,180);
            // Shelf: a floorboard on two brackets.
            m.Box(new(0,1.05f,.1f),new(1,.046f,.29f),Oak,.012f);
            m.Box(new(.1f,1.0735f,.17f),new(.42f,.0012f,.005f),Walnut,0);
            m.Box(new(-.2f,1.0735f,.05f),new(.36f,.0012f,.005f),Walnut,0);
            for (int s=-1;s<=1;s+=2)
            {
                m.Box(new(s*.37f,.94f,-.026f),new(.045f,.2f,.014f),Night,.004f);
                m.Box(new(s*.37f,1.02f,.08f),new(.045f,.014f,.22f),Night,.004f);
                m.Tube(Night,.01f,new(s*.37f,.86f,-.016f),new(s*.37f,.89f,.05f),new(s*.37f,.95f,.12f),new(s*.37f,1.015f,.165f));
                foreach (float y in new[]{.87f,.98f}) Screw(s*.37f,y,-.02f,.009f,Steel);
            }
            // The tin: biscuits, once.
            var at = new Vector3(0,1.073f,.12f);
            m.Turn(Coral,at,default,32,(0,.001f),(0,.112f),(.005f,.12f),(.012f,.12f),(.016f,.115f),(.022f,.12f),(.028f,.115f),(.034f,.119f),
                (.11f,.119f),(.116f,.115f),(.122f,.12f),(.128f,.115f),(.14f,.118f));
            m.Turn(Cream,at,default,32,(.04f,.119f),(.04f,.1212f),(.104f,.1212f),(.104f,.119f));
            Around("WAGES",at+Vector3.up*.072f,.1222f,.036f,Cherry,.2f,.35f);
            m.Turn(Gold,at,default,32,(.136f,.119f),(.136f,.126f),(.139f,.128f),(.158f,.128f),(.163f,.122f),(.165f,.108f),(.161f,.1f),(.165f,.09f),(.168f,.001f));
            m.Box(at+new Vector3(.02f,.1682f,.02f),new(.075f,.0015f,.014f),Ink,0,new(0,20,0));
            m.Tube(Steel,.0065f,at+new Vector3(-.045f,.16f,-.02f),at+new Vector3(-.045f,.19f,-.02f),at+new Vector3(-.03f,.203f,-.02f),
                at+new Vector3(.03f,.203f,-.02f),at+new Vector3(.045f,.19f,-.02f),at+new Vector3(.045f,.16f,-.02f));
            // Small change and an IOU.
            for (int i=0;i<4;i++) m.Turn(i%2==0?Gold:Brass,new(-.27f+.004f*(i%2),1.073f+i*.0085f,.13f),default,18,(0,.024f),(.007f,.024f),(.008f,.021f),(.008f,.001f));
            m.Turn(Gold,new(-.21f,1.073f,.18f),default,18,(0,.024f),(.007f,.024f),(.008f,.021f),(.008f,.001f));
            m.Box(new(.29f,1.0745f,.13f),new(.16f,.003f,.1f),Paper,.001f,new(0,-14,0));
            var lie = Quaternion.Euler(0,-14,0);
            m.Write("IOU",new(.29f,1.0767f,.13f),lie*Vector3.left,lie*Vector3.back,.05f,0x3D4B66,.18f,.5f);
            m.Batch("Wage tin");
        }

        void CashDrop()
        {
            const int green = 0x3F7A4E, deep = 0x2C5A3A, light = 0x5B9A66;
            for (int x=-1;x<=1;x+=2)
            for (int z=-1;z<=1;z+=2)
                m.Turn(Ink,new(x*.23f,0,z*.23f),default,16,(0,.05f),(.075f,.05f),(.085f,.04f),(.12f,.04f));
            m.Box(new(0,.293f,-.015f),new(.6f,.394f,.55f),green,.035f);
            // Door with a frame, three hinges, a dial and a handle.
            m.Box(new(0,.293f,.262f),new(.53f,.325f,.02f),deep,.008f);
            m.Box(new(.006f,.293f,.272f),new(.485f,.285f,.03f),light,.012f);
            m.Box(new(.006f,.293f,.2865f),new(.43f,.23f,.006f),green,.0025f);
            foreach (float y in new[]{.2f,.385f}) m.Turn(Steel,new(.262f,y-.028f,.282f),default,12,(0,.001f),(0,.015f),(.056f,.015f),(.056f,.001f));
            m.Turn(Ink,new(.07f,.305f,.288f),new(90,0,0),28,(0,.062f),(.006f,.06f),(.01f,.05f),(.01f,.001f));
            m.Turn(Chrome,new(.07f,.305f,.297f),new(90,0,0),24,(0,.036f),(.012f,.033f),(.016f,.022f),(.016f,.001f));
            for (int i=0;i<12;i++)
            {
                var spin = Quaternion.Euler(0,0,i*30);
                m.Box(new Vector3(.07f,.305f,.2985f)+spin*new Vector3(0,.0485f,0),new(.0045f,.013f,.0015f),i==0?Coral:Cream,0,new(0,0,i*30));
            }
            m.Turn(Steel,new(-.12f,.305f,.288f),new(90,0,0),16,(0,.026f),(.01f,.024f),(.014f,.013f),(.032f,.013f));
            m.Box(new(-.12f,.305f,.318f),new(.13f,.022f,.014f),Chrome,.007f,new(0,0,-32));
            m.Oval(new(-.12f,.305f,.326f),new(.014f,.014f,.006f),Steel,12);
            foreach (float x in new[]{-.215f,.215f}) foreach (float y in new[]{.17f,.415f}) Screw(x,y,.2895f,.01f,Steel);
            // Slot with a steel lip, worn bright by all that money.
            m.Box(new(0,.492f,0),new(.42f,.012f,.13f),Steel,.005f);
            m.Box(new(0,.499f,0),new(.36f,.008f,.052f),Chrome,.003f);
            m.Box(new(0,.5035f,0),new(.33f,.002f,.026f),Ink,0);
            foreach (float x in new[]{-.19f,.19f}) m.Turn(SteelDark,new(x,.497f,0),default,10,(0,.01f),(.004f,.008f),(.005f,.001f));
            m.Write("CASH ONLY",new(0,.4911f,.14f),Vector3.left,Vector3.back,.05f,Cream,.19f,.12f);
            m.Write("NO KALE",new(0,.4911f,-.13f),Vector3.left,Vector3.back,.036f,0xA8CFA5,.17f,.12f);
            m.Batch("Cash drop");
        }
    }
}
