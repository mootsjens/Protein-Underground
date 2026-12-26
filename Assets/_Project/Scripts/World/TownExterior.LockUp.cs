using UnityEngine;

namespace ProteinUnderground.World
{
    // Lock-up 7 from the inside: odd boards, one sheet of tin and a roof that has given up. It has to look poorer than the garage.
    public sealed partial class TownExterior
    {
        static readonly int[] Boards = { 0x7E705E, 0x8C7C66, 0x716553, 0x857257, 0x79705F };
        const int Gap = 0x3A3029, Tin = 0x8C9390, TinDark = 0x6A706E, Rust = 0x86684F, Wet = 0x695D4C, Beam = 0x5E4632;

        void LockUpRoom()
        {
            const float x0 = 8.4f, x1 = 14.6f, z0 = -18.1f, z1 = -11.9f, mid = -15;
            m.Box(new(11.5f,.026f,mid),new(7,.052f,7),0x54483C,0);
            m.Box(new(14.8f,1.6f,mid),new(.4f,3.2f,7),Gap,0);
            m.Box(new(11.5f,1.6f,-11.7f),new(7,3.2f,.4f),Gap,0);
            m.Box(new(11.5f,1.6f,-18.3f),new(7,3.2f,.4f),Gap,0);
            m.Box(new(8.2f,1.6f,-12.8f),new(.4f,3.2f,2.6f),Gap,0);
            m.Box(new(8.2f,1.6f,-17.2f),new(.4f,3.2f,2.6f),Gap,0);
            m.Box(new(8.2f,2.75f,mid),new(.4f,.9f,1.8f),Gap,0);
            m.Box(new(11.5f,3.32f,mid),new(7.5f,.24f,7.5f),0x4B4540,0,new(0,0,2.5f));
            m.Batch("Lock-up walls");

            BrokenFloor();
            Planks(new(11.5f,0,z1),180,-3.1f,3.1f,0,3.2f,1);
            Planks(new(11.5f,0,z0),0,-3.1f,.4f,0,3.2f,2);
            Planks(new(11.5f,0,z0),0,2.45f,3.1f,0,3.2f,8);
            Planks(new(x1,0,mid),270,-3.1f,-2.2f,0,3.36f,3);
            Planks(new(x1,0,mid),270,-.3f,3.1f,0,3.36f,7);
            Planks(new(x0,0,mid),90,-3.1f,-.9f,0,3.2f,4);
            Planks(new(x0,0,mid),90,.9f,3.1f,0,3.2f,5);
            Planks(new(x0,0,mid),90,-.9f,.9f,2.3f,3.2f,6);
            TinSheet(new(x1,0,mid),270,-2.2f,-.3f,3.36f,false);
            TinSheet(new(11.5f,0,z0),0,.4f,2.45f,3.2f,true);
            Damp(new(11.5f,0,z1),180,1.75f,1.25f,1);
            Damp(new(11.5f,0,z1),180,-2.1f,.8f,3);
            Damp(new(11.5f,0,z0),0,-1.1f,1.1f,2);
            Damp(new(x1,0,mid),270,1.7f,1.3f,5);
            Unlit(m.Batch("Lock-up boards"));

            LeakyRoof();
            Pipe();
            HangingBulb();
        }

        void BrokenFloor()
        {
            // Four pours by four different people.
            (float x,float z,float w,float d,int tone)[] pours =
            {
                (9.72f,-16.72f,2.63f,2.75f,0x978873), (12.83f,-16.42f,3.53f,3.35f,0x8C7D69),
                (9.98f,-13.61f,3.15f,3.41f,0x877863), (13.09f,-13.31f,3.01f,2.81f,0x9C8E79)
            };
            foreach (var p in pours) m.Box(new(p.x,.045f,p.z),new(p.w,.03f,p.d),p.tone,.007f);
            m.Box(new(8.2f,.045f,-15),new(.392f,.03f,1.79f),0x6B5137,.007f);
            // Cement patches with trowel marks, and cracks running away from them.
            Patch(10.3f,-15.3f,1.1f,.8f,2);
            Patch(13.2f,-14.05f,.9f,1.15f,5);
            Crack(new(10.75f,0,-15.45f),20,6,1);
            Crack(new(9.85f,0,-15.5f),205,5,2);
            Crack(new(13.25f,0,-14.55f),175,7,3);
            Crack(new(11.1f,0,-12.6f),70,4,5);
            m.Blot(new(11.7f,.0608f,-16.9f),Vector3.right,Vector3.forward,1.15f,.85f,0x776A59,8);
            m.Blot(new(11.74f,.0616f,-16.88f),Vector3.right,Vector3.forward,.78f,.52f,0x665A4B,3);
            Unlit(m.Batch("Lock-up floor"));

            void Patch(float x,float z,float w,float d,int seed)
            {
                m.Blot(new(x,.0607f,z),Vector3.right,Vector3.forward,w,d,0x74675A,seed);
                m.Blot(new(x,.0615f,z),Vector3.right,Vector3.forward,w*.93f,d*.92f,0xB5A78F,seed);
                for (int i=-1;i<=1;i++)
                    m.Box(new(x+i*.07f,.0619f,z+i*d*.2f),new(w*.5f,.0012f,.012f),0x9C8E78,0,new(0,8+i*5,0));
            }
            void Crack(Vector3 at,float heading,int steps,int seed)
            {
                for (int i=0;i<steps;i++)
                {
                    float turn = heading+Mathf.Sin(i*2.7f+seed)*38, length=.2f+.06f*Mathf.Sin(i*1.7f+seed);
                    var way = Quaternion.Euler(0,turn,0)*Vector3.forward;
                    m.Box(at+way*(length*.5f)+Vector3.up*.0606f,new(.016f*(1-i/(steps+1f))+.004f,.0012f,length+.01f),0x4A4036,0,new(0,turn,0));
                    at += way*length;
                }
            }
        }

        // Boards standing upright, no two from the same shed. Local +Z looks into the room.
        void Planks(Vector3 at,float yaw,float from,float to,float low,float high,int seed)
        {
            m.Space(at,yaw);
            float x = from;
            for (int i=0;x<to-.01f;i++)
            {
                float wide = .27f+.055f*Mathf.Sin(i*2.3f+seed*1.9f);
                if (to-x-wide < .14f) wide = to-x;
                int tone = Boards[(i*i+i*2+seed)%Boards.Length];
                float depth = .010f+.003f*((i+seed)%2);
                bool joined = high-low>2 && (i*3+seed)%4==1;
                if (!joined) Board(x,wide,low,high,tone);
                else
                {
                    float cut = 1.05f+.65f*((i+seed)%3);
                    Board(x,wide,low,cut-.005f,tone);
                    Board(x,wide,cut+.005f,high,Boards[(i+seed*3+2)%Boards.Length]);
                }
                x += wide;

                void Board(float left,float w,float a,float b,int rgb)
                {
                    m.Box(new(left+w*.5f,(a+b)*.5f,depth*.5f),new(w-.012f,b-a,depth),rgb,.004f);
                    // A little grain, and nails in pairs.
                    if (b-a>1 && (i*5+seed)%3==0)
                    {
                        m.Box(new(left+w*.33f,(a+b)*.5f+.2f*Mathf.Sin(i),depth+.0002f),new(.006f,(b-a)*.55f,.0012f),rgb-0x161412,0);
                        m.Oval(new(left+w*.62f,a+(b-a)*(.3f+.1f*(i%4)),depth),new(.017f,.03f,.0016f),rgb-0x1E1C18,10);
                    }
                    for (int e=0;e<2;e++)
                    for (int s=-1;s<=1;s+=2)
                        m.Nail(new(left+w*(.5f+s*.27f),e==0?a+.09f:b-.09f,depth-.0026f),Vector3.forward,.009f,0x3C3B3B);
                }
            }
            if (low==0) m.Box(new((from+to)*.5f,.155f,.013f),new(to-from,.19f,.026f),Beam,.007f);
            else m.Box(new((from+to)*.5f,low+.05f,.00725f),new(to-from+.16f,.1f,.0145f),Beam,.004f);
            m.Space(Vector3.zero);
        }

        // Damp that climbs up out of the floor.
        void Damp(Vector3 at,float yaw,float x,float wide,int seed)
        {
            m.Space(at,yaw);
            m.Blot(new(x,.27f,.0137f),Vector3.left,Vector3.up,wide,.5f,0x746855,seed);
            m.Blot(new(x-.03f,.25f,.0144f),Vector3.left,Vector3.up,wide*.74f,.32f,Wet,seed+1);
            m.Space(Vector3.zero);
        }

        // Where the boards ran out: one sheet of corrugated tin from floor to roof.
        void TinSheet(Vector3 at,float yaw,float from,float to,float high,bool lying)
        {
            m.Space(at,yaw);
            float w = to-from-.02f, h = high-.06f, waves = (lying?h:w)/.13f;
            var origin = new Vector3((from+to)*.5f,high*.5f+.03f,.0058f);
            Vector3 On(float x,float y,float lift) => origin+new Vector3(x,y,lift+.0052f*Mathf.Cos((lying?y/h:x/w)*waves*2*Mathf.PI));
            m.Sheet(Tin,lying?2:Mathf.CeilToInt(waves*8),lying?Mathf.CeilToInt(waves*8):2,(u,v)=>On((u-.5f)*w,(v-.5f)*h,0));
            // Rust runs down from the nails.
            for (int i=0;i<14;i++)
            {
                float x = (i%7/6f-.5f)*(w-.16f), y = i%2==0?h*(i<7?.5f:.02f)-.09f:-h*.5f+(i<7?.36f:h*.75f);
                if (lying) y = (Mathf.Round(y/h*waves)/waves)*h; else x = (Mathf.Round(x/w*waves)/waves)*w;
                var p = On(x,y,.0008f);
                m.Box(p-new Vector3(0,.05f,0),new(.018f,.1f+.03f*(i%3),.0014f),Rust,0);
                m.Nail(p-Vector3.forward*.003f,Vector3.forward,.013f,TinDark);
            }
            m.Box(new((from+to)*.5f,.155f,.013f),new(to-from,.19f,.026f),Beam,.007f);
            m.Space(Vector3.zero);
        }

        void LeakyRoof()
        {
            // Everything follows the slope of the old roof: 2.5 degrees up towards the back.
            var tilt = Quaternion.Euler(0,0,2.5f);
            Vector3 Under(float x,float drop,float z) => new Vector3(11.5f,3.32f,-15)+tilt*new Vector3(x,-.12f-drop,z);
            for (int i=0;i<20;i++)
                m.Box(Under(0,.009f,-2.945f+i*.31f),new(6.24f,.018f,.296f),Boards[(i*i+3)%5]-0x0C0C0A,.004f,new(0,0,2.5f));
            foreach (float x in new[]{-2.05f,0,2.05f})
                m.Box(Under(x,.075f,0),new(.11f,.12f,6.2f),Beam,.014f,new(0,0,2.5f));
            // One beam is propped with a plank that is far too thin.
            m.Box(Under(2.05f,.143f,.9f),new(.18f,.03f,.62f),0xB48A55,.008f,new(0,0,2.5f));
            for (int s=-1;s<=1;s+=2) m.Nail(Under(2.05f,.159f,.9f+s*.22f),Vector3.down,.014f,0x3C3B3B);
            // The hole under the patch on the roof: daylight blue tarpaulin, taped.
            m.Box(Under(1.12f,.021f,-1.2f),new(1.2f,.012f,.84f),0x4C7C96,.004f,new(0,0,2.5f));
            for (int s=-1;s<=1;s+=2) m.Box(Under(1.12f+s*.57f,.028f,-1.2f),new(.12f,.006f,.94f),0xA9ADA8,.002f,new(0,0,2.5f));
            for (int s=-1;s<=1;s+=2) m.Box(Under(1.12f,.0285f,-1.2f+s*.4f),new(1.3f,.006f,.1f),0xA9ADA8,.002f,new(0,0,2.5f));
            Unlit(m.Batch("Lock-up roof"));
        }

        void Pipe()
        {
            // Runs along the top of the north wall, above where pictures hang, and drips.
            const float y = 3.02f, z = -11.965f;
            const int copper = 0xA4633D, joint = 0xC07F4B;
            m.Turn(copper,new(8.66f,y,z),new(0,0,-90),12,(0,.032f),(5.94f,.032f));
            foreach (float x in new[]{9.3f,11.2f,13.1f,14.3f})
            {
                m.Turn(joint,new(x-.05f,y,z),new(0,0,-90),12,(0,.03f),(0,.043f),(.1f,.043f),(.1f,.03f));
                m.Box(new(x+.35f,y,-11.93f),new(.03f,.13f,.06f),Beam,.006f);
            }
            m.Turn(0x8FA3A8,new(11.75f,y,z),new(0,0,-90),12,(0,.032f),(.01f,.046f),(.13f,.05f),(.24f,.045f),(.25f,.032f));
            m.Oval(new(11.88f,y-.056f,z),new(.008f,.013f,.008f),0x9DD0DD,10);
        }

        void HangingBulb()
        {
            // The light itself is BulbLight, which was always there.
            var at = new Vector3(11.5f,2.85f,-15);
            m.Turn(0x2C2B2D,new(11.5f,3.03f,-15),Vector3.zero,14,(0,.001f),(0,.055f),(.025f,.06f),(.04f,.03f),(.04f,.001f));
            m.Tube(0x26262A,.0075f,at+Vector3.up*.13f,at+new Vector3(.004f,.17f,0),at+new Vector3(0,.2f,0));
            m.Tube(0x26262A,.007f,new(11.5f,3.045f,-14.95f),new(11.44f,3.1f,-14.8f),new(11.44f,3.11f,-13),new(11.44f,3.1f,-12.2f),new(11.44f,3.03f,-12.02f));
            m.Turn(0xD9CFBC,at,Vector3.zero,16,(.062f,.001f),(.062f,.036f),(.075f,.04f),(.115f,.036f),(.14f,.018f),(.14f,.001f));
            m.Turn(0xC49A45,at,Vector3.zero,16,(.04f,.024f),(.046f,.031f),(.052f,.027f),(.058f,.031f),(.064f,.027f));
            m.Batch("Lock-up fittings");
            m.Turn(0xFFE9B8,at,Vector3.zero,18,(-.07f,.001f),(-.066f,.024f),(-.052f,.046f),(-.028f,.063f),(-.002f,.067f),(.02f,.058f),(.038f,.038f),(.048f,.027f));
            var glass = m.Batch("Lock-up bulb",true);
            Unlit(glass);
            glass.GetComponent<MeshRenderer>().sharedMaterial.SetColor("_EmissionColor",new Color(2.1f,1.55f,.8f));
            Glow(new(11.5f,2.72f,-15),new Color(1,.85f,.64f),4.7f,13,152,LightShadows.None);
        }
    }
}
