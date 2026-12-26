using ProteinUnderground.Base;
using UnityEngine;

namespace ProteinUnderground.World
{
    // The garage's for-sale shutter, the lab table and the flat-pack cartons.
    public sealed partial class HideoutPiece
    {
        void ForSale()
        {
            const int slat = 0x506078, line = 0x3C495E;
            // Local -Z is the street: turn round, so that +Z is the front.
            m.Space(default,180);
            m.Box(new(0,1.9f,-.02f),new(8,3.8f,.12f),line,0);
            for (int i=0;i<16;i++)
            {
                float y = .24f+i*.2f;
                m.Box(new(0,y+.1f,.055f),new(7.86f,.172f,.036f),i==1||i==14?0xF7A64C:(i&1)==0?slat:0x566780,.013f);
                m.Box(new(0,y+.045f,.076f),new(7.84f,.02f,.012f),line,.004f);
            }
            m.Box(new(0,.13f,.045f),new(7.9f,.2f,.075f),0x243846,.018f);
            m.Box(new(0,.025f,.045f),new(7.9f,.03f,.055f),Ink,.008f);
            m.Box(new(0,3.62f,.045f),new(8,.34f,.12f),0x243846,.022f);
            for (int s=-1;s<=1;s+=2)
            {
                m.Box(new(s*3.945f,1.75f,.055f),new(.11f,3.5f,.1f),0x243846,.014f);
                m.Box(new(s*.9f,.17f,.095f),new(.3f,.045f,.03f),Gold,.01f);
                for (int i=0;i<5;i++) Screw(s*3.945f,.4f+i*.72f,.105f,.018f,Steel);
            }
            // Shut for good, says the padlock.
            m.Tube(Steel,.014f,new(-.05f,.2f,.112f),new(-.05f,.29f,.115f),new(-.03f,.32f,.115f),new(.03f,.32f,.115f),new(.05f,.29f,.115f),new(.05f,.2f,.112f));
            m.Box(new(0,.17f,.115f),new(.17f,.14f,.045f),Brass,.014f);
            m.Turn(Ink,new(0,.175f,.1375f),new(90,0,0),12,(0,.017f),(.001f,.017f),(.001f,.0005f));
            // Dents from a delivery that did not stop in time, and the Ministry's sticker.
            m.Box(new(2.9f,1.3f,.0855f),new(.38f,.27f,.004f),Paper,.0015f,new(0,0,5));
            Front("NOT A GYM",2.9f,1.345f,.0885f,.042f,Cherry,.19f,.2f,.28f);
            Front("KEEP IT THAT WAY",2.9f,1.27f,.0885f,.03f,Ink,.17f,.2f,.28f);
            m.Batch("For-sale shutter");

            // The board hangs on two chains, never quite level.
            m.Space(default,180);
            const float z = .125f;
            var lean = new Vector3(0,0,1.6f);
            var tilt = Quaternion.Euler(lean);
            Vector3 On(float x,float y,float d) => new Vector3(0,1.7f,z)+tilt*new Vector3(x,y,d);
            for (int s=-1;s<=1;s+=2)
            {
                var from = On(s*.95f,.5f,.0f);
                var to = new Vector3(s*.95f,2.96f,z);
                for (int i=0;i<9;i++)
                    m.Box(Vector3.Lerp(from,to,(i+.5f)/9),i%2==0?new(.036f,.09f,.012f):new(.012f,.09f,.036f),Steel,.005f);
                m.Turn(SteelDark,to-Vector3.forward*.05f,new(90,0,0),14,(0,.034f),(.05f,.03f),(.06f,.014f),(.075f,.013f),(.076f,.001f));
            }
            int[] boards = { 0xD8452F, 0xCC3C2A, 0xDE4E37, 0xD0412D };
            for (int i=0;i<4;i++) m.Box(On(0,-.39f+i*.26f,0),new(2.32f,.248f,.034f),boards[i],.008f,lean);
            for (int s=-1;s<=1;s+=2)
            {
                m.Box(On(s*1.16f,0,.006f),new(.1f,1.1f,.052f),Cream,.014f,lean);
                m.Box(On(0,s*.52f,.004f),new(2.4f,.1f,.05f),Cream,.014f,lean);
                for (int e=-1;e<=1;e+=2)
                {
                    var p = On(s*1.16f,e*.52f,.032f);
                    m.Turn(Brass,p,new(90,0,0),14,(0,.026f),(.006f,.023f),(.009f,.012f),(.009f,.001f));
                }
            }
            m.Write("FOR SALE",On(0,.17f,.0185f),tilt*Vector3.left,tilt*Vector3.up,.36f,0xFFF6DF,.2f,.28f,1.95f);
            m.Write("THE BIG GARAGE",On(0,-.18f,.0185f),tilt*Vector3.left,tilt*Vector3.up,.14f,Gold,.19f,.3f,1.7f);
            m.Write("ASK NO QUESTIONS",On(0,-.37f,.0185f),tilt*Vector3.left,tilt*Vector3.up,.075f,0xFFD9C4,.17f,.3f);
            m.Batch("For-sale board");
        }

        void LabTable()
        {
            const int body = 0xA3ADB5, face = 0xC3CBD0, dark = 0x3A4B55, top = 0x2B3540, juice = 0x86E05A, pale = 0xCDEBEA;
            for (int x=-1;x<=1;x+=2)
            for (int z=-1;z<=1;z+=2)
                m.Turn(dark,new(x*.62f,0,z*.27f),default,14,(0,.04f),(.075f,.04f),(.085f,.028f),(.14f,.028f));
            m.Box(new(0,.5f,-.01f),new(1.38f,.76f,.66f),body,.018f);
            m.Box(new(0,.913f,0),new(1.44f,.036f,.74f),top,.012f);
            m.Box(new(0,.965f,-.352f),new(1.42f,.09f,.022f),top,.008f);
            // Three drawers. The middle one never closes.
            for (int i=0;i<3;i++)
            {
                float out_ = i==1?.05f:0, y = .245f+i*.235f;
                m.Box(new(-.44f,y,.322f+out_*.5f),new(.4f,.205f,.022f+out_),face,.009f);
                m.Tube(Chrome,.009f,new(-.52f,y+.02f,.33f+out_),new(-.515f,y+.02f,.355f+out_),new(-.365f,y+.02f,.355f+out_),new(-.36f,y+.02f,.33f+out_));
            }
            m.Box(new(-.44f,.585f,.345f),new(.33f,.022f,.05f),0xF6F1E2,.004f,new(0,6,0));
            // Two doors behind a sign that explains everything.
            for (int s=-1;s<=1;s+=2)
            {
                m.Box(new(.215f+s*.212f,.48f,.325f),new(.41f,.675f,.024f),face,.01f);
                m.Tube(Chrome,.009f,new(.215f+s*.045f,.25f,.334f),new(.215f+s*.045f,.255f,.357f),new(.215f+s*.045f,.35f,.357f),new(.215f+s*.045f,.355f,.334f));
                foreach (float y in new[]{.21f,.75f}) m.Box(new(.215f+s*.4f,y,.34f),new(.024f,.05f,.014f),dark,.004f);
            }
            m.Box(new(.215f,.6f,.343f),new(.76f,.27f,.014f),Gold,.006f,new(0,0,-1.2f));
            m.Box(new(.215f,.6f,.3475f),new(.72f,.23f,.009f),Ink,.003f,new(0,0,-1.2f));
            m.Box(new(.215f,.6f,.3505f),new(.705f,.215f,.006f),Gold,.002f,new(0,0,-1.2f));
            Front("DEFINITELY",.215f,.643f,.3542f,.062f,Ink,.2f,.12f,.6f);
            Front("NOT A LAB",.215f,.555f,.3542f,.062f,Ink,.2f,.12f,.6f);
            for (int s=-1;s<=1;s+=2) Screw(.215f+s*.335f,.6f-s*.007f,.3535f,.011f,Steel);

            // Extractor: two posts from the worktop carry the hood, and the duct comes back down behind it into a bucket of parsley.
            for (int s=-1;s<=1;s+=2)
            {
                m.Turn(dark,new(s*.6f,.93f,-.3f),default,14,(0,.05f),(.012f,.048f),(.02f,.022f),(.85f,.022f));
                m.Box(new(s*.44f,1.745f,-.16f),new(.36f,.03f,.03f),dark,.008f,new(0,s*40,0));
                m.Box(new(s*.6f,1.62f,-.3f),new(.055f,.05f,.055f),Coral,.012f);
            }
            m.Box(new(0,1.765f,-.3f),new(1.2f,.036f,.036f),dark,.01f);
            m.Turn(Steel,new(-.18f,1.66f,.02f),default,32,(0,.31f),(0,.335f),(.045f,.335f),(.055f,.32f),(.19f,.1f),(.21f,.085f),(.25f,.085f));
            m.Turn(dark,new(-.18f,1.66f,.02f),default,32,(.17f,.001f),(.17f,.1f),(.03f,.31f),(0,.312f));
            m.Turn(Coral,new(-.18f,1.66f,.02f),default,32,(.01f,.335f),(.01f,.339f),(.032f,.339f),(.032f,.335f));
            var duct = new Vector3[13];
            for (int i=0;i<13;i++)
            {
                float a = i/12f*Mathf.PI;
                duct[i] = new(-.18f+.33f*(1-Mathf.Cos(a))*.5f,2.02f+.14f*Mathf.Sin(a),Mathf.Lerp(.02f,-.27f,i/12f));
            }
            m.Turn(Chrome,new(-.18f,1.9f,.02f),default,20,(0,.074f),(.12f,.074f));
            m.Tube(Chrome,.074f,duct);
            for (int i=1;i<12;i+=2)
                m.Turn(SteelDark,duct[i],Quaternion.FromToRotation(Vector3.up,duct[i+1]-duct[i-1]).eulerAngles,18,(-.007f,.073f),(-.005f,.08f),(.005f,.08f),(.007f,.073f));
            m.Turn(Chrome,new(.15f,1.26f,-.27f),default,20,(0,.074f),(.76f,.074f));
            foreach (float y in new[]{1.3f,1.55f,1.98f}) m.Turn(SteelDark,new(.15f,y,-.27f),default,20,(0,.073f),(.002f,.081f),(.02f,.081f),(.022f,.073f));
            m.Box(new(.15f,1.1f,-.255f),new(.25f,.33f,.18f),Teal,.025f);
            for (int i=-1;i<=1;i++) m.Box(new(.15f,1.17f+i*.028f,-.163f),new(.17f,.012f,.008f),Ink,.002f);
            Front("PARSLEY",.15f,1.06f,-.1642f,.026f,Cream,.18f,0,.18f);
            Front("SCENT",.15f,1.02f,-.1642f,.026f,Cream,.18f,0,.18f);
            m.Batch("Lab table");

            // Bunsen burner, tripod and the flask that has bubbled since Tuesday.
            var fire = new Vector3(-.4f,.931f,.05f);
            m.Turn(0x3E6CB5,fire,default,18,(0,.055f),(.012f,.052f),(.018f,.018f),(.055f,.015f));
            m.Turn(Brass,fire,default,14,(.03f,.015f),(.03f,.021f),(.042f,.021f),(.042f,.015f));
            for (int k=0;k<3;k++)
            {
                var r = Quaternion.Euler(0,k*120+30,0);
                m.Tube(dark,.006f,fire+r*new Vector3(0,.0f,.1f),fire+r*new Vector3(0,.095f,.07f));
            }
            m.Turn(dark,fire,default,24,(.092f,.055f),(.092f,.078f),(.099f,.078f),(.099f,.055f));
            m.Turn(juice,fire,default,28,(.1f,.001f),(.1f,.075f),(.108f,.096f),(.125f,.105f),(.15f,.098f),(.162f,.09f));
            m.Turn(0xC8F7A8,fire,default,28,(.1615f,.0905f),(.168f,.084f),(.168f,.001f));
            m.Turn(pale,fire,default,28,(.162f,.0915f),(.185f,.074f),(.225f,.036f),(.245f,.03f),(.3f,.028f),(.306f,.036f),(.316f,.036f),(.316f,.022f),(.28f,.02f));
            for (int k=0;k<5;k++) m.Oval(fire+Quaternion.Euler(0,k*70,0)*new Vector3(0,.135f+.007f*(k%3),.099f),Vector3.one*(.007f+.002f*(k%2)),0xD6FFB8,10);
            m.Turn(0x9A6535,fire,default,16,(.306f,.019f),(.335f,.023f),(.337f,.001f));
            m.Tube(pale,.0065f,fire+Vector3.up*.33f,fire+new Vector3(0,.4f,0),fire+new Vector3(.025f,.425f,-.003f),fire+new Vector3(.15f,.43f,-.03f),fire+new Vector3(.22f,.4f,-.05f),fire+new Vector3(.245f,.33f,-.06f),fire+new Vector3(.245f,.2f,-.06f));
            m.Turn(pale,fire+new Vector3(.245f,0,-.06f),default,22,(0,.001f),(0,.058f),(.006f,.062f),(.1f,.024f),(.15f,.021f),(.155f,.027f),(.162f,.027f),(.162f,.016f));
            m.Turn(juice,fire+new Vector3(.245f,0,-.06f),default,22,(.004f,.0615f),(.007f,.0632f),(.045f,.048f),(.046f,.047f));
            // Test tubes in a rack.
            m.Box(new(.42f,.941f,-.08f),new(.42f,.02f,.12f),0x9A6535,.006f);
            m.Box(new(.42f,1.035f,-.08f),new(.42f,.016f,.09f),0x9A6535,.005f);
            for (int s=-1;s<=1;s+=2) m.Box(new(.42f+s*.2f,.985f,-.08f),new(.018f,.1f,.09f),0x81512B,.004f);
            for (int i=0;i<4;i++)
            {
                var at = new Vector3(.28f+i*.095f,.957f,-.08f);
                int fill = new[]{juice,0xF28AB2,0xFFD257,juice}[i];
                float level = .05f+.018f*((i*2)%3);
                m.Turn(fill,at,default,14,(0,.001f),(.006f,.013f),(.018f,.0175f),(level,.0175f),(level,.001f));
                m.Turn(pale,at,default,14,(level,.0178f),(.135f,.0178f),(.137f,.022f),(.142f,.022f),(.142f,.013f),(level+.005f,.013f));
            }
            // A tap that is only there for the look of it, and a tray of "vitamins".
            m.Turn(Chrome,new(.6f,.93f,-.17f),default,16,(0,.03f),(.01f,.028f),(.018f,.014f));
            m.Tube(Chrome,.011f,new(.6f,.94f,-.17f),new(.6f,1.15f,-.17f),new(.6f,1.19f,-.155f),new(.6f,1.205f,-.12f),new(.6f,1.19f,-.085f),new(.6f,1.15f,-.075f));
            m.Box(new(.6f,1.0f,-.145f),new(.016f,.014f,.06f),Coral,.005f);
            m.Turn(Ink,new(.6f,.9315f,-.075f),default,18,(0,.04f),(.001f,.04f),(.001f,.001f));
            m.Box(new(.35f,.938f,.19f),new(.32f,.014f,.2f),0xF1F3EE,.005f);
            for (int s=-1;s<=1;s+=2)
            {
                m.Box(new(.35f+s*.157f,.945f,.19f),new(.01f,.026f,.2f),0xDDE3DF,.004f);
                m.Box(new(.35f,.945f,.19f+s*.097f),new(.32f,.026f,.01f),0xDDE3DF,.004f);
            }
            for (int i=0;i<7;i++)
            {
                var at = new Vector3(.24f+(i%4)*.07f,.953f,.15f+(i/4)*.075f);
                var lie = new Vector3(0,i*53,90);
                m.Turn(i%3==0?Coral:Teal,at,lie,10,(-.022f,.001f),(-.018f,.007f),(-.012f,.009f),(0,.009f));
                m.Turn(Cream,at,lie,10,(0,.009f),(.012f,.009f),(.018f,.007f),(.022f,.001f));
            }
            m.Batch("Lab glassware");
            m.Turn(0x6FB6FF,fire,default,12,(.056f,.001f),(.057f,.011f),(.068f,.013f),(.085f,.006f),(.092f,.001f));
            Glowing("Burner flame",new(.25f,.75f,1.9f));
        }

        void FlatPack()
        {
            const int card = 0xC79A62, light = 0xD6AC74, dark = 0xA97E4B, tape = 0xEBDDB4, print = 0x4A3524;
            const float x = .55f, y = .175f, z = .35f;
            m.Box(default,new(x*2-.004f,y*2-.012f,z*2-.004f),card,.01f);
            // Lid flaps meet in the middle, one a bit proud.
            for (int s=-1;s<=1;s+=2)
                m.Box(new(0,y-.0045f+(s>0?.001f:0),s*z*.5f),new(x*2,.007f,z-.005f),s>0?light:0xCFA46B,.003f,new(s*.35f,0,0));
            m.Box(new(0,y-.0005f,0),new(x*2+.004f,.004f,.085f),tape,.0015f);
            for (int s=-1;s<=1;s+=2)
            {
                m.Box(new(s*(x+.0005f),y-.055f,0),new(.004f,.115f,.085f),tape,.0015f);
                m.Box(new(s*(x+.0005f),y-.115f,.026f),new(.0035f,.03f,.03f),tape,.001f,new(20,0,0));
                m.Box(new(s*(x-.03f),0,z),new(.05f,y*2-.02f,.006f),dark,.002f);
                m.Box(new(s*(x-.03f),0,-z),new(.05f,y*2-.02f,.006f),dark,.002f);
                // Two bands of strapping.
                m.Box(new(s*.33f,0,0),new(.024f,y*2+.004f,z*2+.008f),Teal,.002f);
                m.Box(new(s*.33f,y+.003f,.11f),new(.042f,.009f,.03f),Steel,.003f);
            }
            string what = "";
            if (transform.parent && transform.parent.TryGetComponent<DeliveryBox>(out var box) && box.Furniture) what = box.Furniture.DisplayName;
            for (int side=-1;side<=1;side+=2)
            {
                m.Space(default,side<0?180:0);
                Front("BOLT & BRICK",0,.075f,z-.0005f,.062f,print,.2f,0,.52f);
                Front(what.Length>0?what:"SOMETHING",0,-.005f,z-.0005f,.04f,print,.16f,0,.52f);
                Front("SOME ASSEMBLY, NO REFUNDS",0,-.075f,z-.0005f,.026f,print,.15f,0,.52f);
                foreach (float at in new[]{-.435f,.435f}) Up(new(at,0,z-.0005f),Vector3.left);
                // The end you can see from the street.
                m.Box(new(x+.0005f,-.035f,.16f),new(.006f,.15f,.2f),0xFFFDF2,.001f);
                m.Write("THIS WAY",new(x+.0042f,.005f,.16f),Vector3.forward,Vector3.up,.026f,print,.17f,0,.17f);
                for (int i=0;i<13;i++) m.Box(new(x+.0038f,-.065f,.085f+i*.0125f),new(.001f,.05f,i%3==0?.006f:.003f),Ink,0);
                Up(new(x-.0005f,-.02f,-.17f),Vector3.forward);
            }
            m.Space(default);
            m.Write("BOLT & BRICK",new(0,y+.0032f,.2f),Vector3.left,Vector3.back,.075f,print,.2f,0,.56f);
            m.Batch("Flat-pack carton");

            void Up(Vector3 at,Vector3 right)
            {
                for (int s=-1;s<=1;s+=2)
                {
                    var c = at+right*(.034f*s);
                    m.Panel(c-right*.009f-Vector3.up*.045f,c-right*.009f+Vector3.up*.012f,c+right*.009f+Vector3.up*.012f,c+right*.009f-Vector3.up*.045f,print);
                    m.Panel(c-right*.027f+Vector3.up*.012f,c-right*.0008f+Vector3.up*.052f,c+right*.0008f+Vector3.up*.052f,c+right*.027f+Vector3.up*.012f,print);
                }
                m.Box(at-Vector3.up*.056f,Mathf.Abs(right.x)>.5f?new(.115f,.007f,.001f):new(.001f,.007f,.115f),print,0);
            }
        }
    }
}
