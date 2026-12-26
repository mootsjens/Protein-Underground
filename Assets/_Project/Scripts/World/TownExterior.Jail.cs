using UnityEngine;

namespace ProteinUnderground.World
{
    // The Detention Wing from the inside: a police station that went on one wellness course and never got over it.
    // The Evidence Room next door and its doors and vent belong to Heist.EvidenceRoom; the relief here stays clear of them.
    public sealed partial class TownExterior
    {
        public static readonly string[] JailShell = { "Floor", "Roof", "Wall_N", "Wall_W", "Wall_E", "Wall_S_West", "Wall_S_East", "DoorLintel",
            "CellBars", "Bunk", "Bucket", "FrontDesk", "FilingCabinet", "TipBox" };

        const int JailWall = 0xB8DBB3, PaintLow = 0x5C8C78, PaintHigh = 0xD5E2C2, Rail = 0xE9DFBB, Skirt = 0x35594A, Grime = 0x4E7867, Peel = 0xC4CFA9;
        const int Bar = 0x47565C, BarLight = 0x6B7C83, Brassy = 0xE0A23E, Cabbage = 0x7DB356, LeafDark = 0x3F7A4E, Ink = 0x26333A, Card = 0xF3E8CC;
        const float CellSouth = 42.9f, LobbyWest = -49.3f, JailEast = -38.4f, JailNorth = 48.6f, JailSouth = 33.4f, CellWest = -55.6f, CellEast = -49f;
        const float JailTop = 4.5f, JailFloor = .06f;

        void JailRoom()
        {
            // The shell: the same walls, floor and roof as before, now covered from both sides.
            m.Box(new(-47,.03f,41),new(18,.06f,16),0x808C80,0);
            m.Box(new(-47,4.7f,41),new(18.6f,.4f,16.6f),0x524D4D,0);
            m.Box(new(-47,2.25f,48.8f),new(18,4.5f,.4f),JailWall,0);
            m.Box(new(-38.2f,2.25f,41),new(.4f,4.5f,16),JailWall,0);
            m.Box(new(-52.2f,2.25f,33.2f),new(7.6f,4.5f,.4f),JailWall,0);
            m.Box(new(-41.8f,2.25f,33.2f),new(7.6f,4.5f,.4f),JailWall,0);
            m.Box(new(-47,3.9f,33.2f),new(2.8f,1.2f,.4f),JailWall,0);
            m.Batch("Jail walls");

            Linoleum();
            CellFloor();
            Paintwork(new(0,0,JailNorth),180,-JailEast,-CellEast,0);
            Paintwork(new(0,0,JailNorth),180,-CellEast,-CellWest,0,true);
            Paintwork(new(JailEast,0,0),270,JailSouth,JailNorth,0);
            Paintwork(new(0,0,JailSouth),0,LobbyWest,-48.4f,0);
            Paintwork(new(0,0,JailSouth),0,-45.6f,JailEast,0);
            Paintwork(new(0,0,JailSouth),0,-48.4f,-45.6f,3.3f);
            Paintwork(new(LobbyWest,0,0),90,-37.2f,-JailSouth,0);
            Paintwork(new(LobbyWest,0,0),90,-CellSouth,-38.8f,0);
            Paintwork(new(LobbyWest,0,0),90,-38.8f,-37.2f,2.46f);
            Paintwork(new(0,0,CellSouth),0,CellWest,LobbyWest,0,true);
            Paintwork(new(CellWest,0,0),90,-JailNorth,-CellSouth,0,true);
            Unlit(m.Batch("Jail paint"));

            JailCeiling();
            Noticeboards();
            Scratches();
            Unlit(m.Batch("Jail walls • things on them"));

            CellBars();
            m.Batch("Cell bars");
            Bunk();
            Bucket();
            FrontDesk();
            FilingCabinet();
            TipBox();
            m.Batch("Jail furniture");
            m.Turn(0xFFF2C4,new(-42.42f,1.42f,38.62f),default,14,(0,.001f),(0,.075f),(.012f,.085f));
            for (int i=0;i<4;i++) if (i!=2) Tube(LampSpot(i));
            var glow = m.Batch("Jail lamps",true);
            Unlit(glow);
            glow.GetComponent<MeshRenderer>().sharedMaterial.SetColor("_EmissionColor",new Color(.95f,1.05f,.85f));

            // Straight down, and out before they reach the street.
            var tint = new Color(.93f,1,.86f);
            Glow(new(-42.6f,4.25f,37.2f),tint,5.3f,20,140);
            Glow(new(-43.6f,4.25f,44.4f),tint,5.3f,18,140,LightShadows.None);
            Glow(new(-52.3f,4.3f,45.8f),new Color(.86f,.98f,.95f),5.3f,16,140,LightShadows.None);

            void Tube(Vector3 at)
            {
                for (int e=-1;e<=1;e+=2) m.Turn(0xF2FBE4,at+new Vector3(e*.07f,-.075f,0),new(90,0,0),10,(-.62f,.001f),(-.62f,.022f),(.62f,.022f),(.62f,.001f));
            }
        }

        static Vector3 LampSpot(int i) => new(i%2==0?-46.4f:-41.2f,4.44f,i<2?36.9f:44.2f);

        void Linoleum()
        {
            // Chequered lino, laid by the Mindfulness Unit: two tiles went in the wrong way round and nobody dared say so.
            const float x0 = LobbyWest, x1 = JailEast, z0 = JailSouth, z1 = JailNorth;
            const int nx = 12, nz = 17;
            float w = (x1-x0)/nx, d = (z1-z0)/nz;
            for (int i=0;i<nx;i++)
            for (int j=0;j<nz;j++)
            {
                bool dark = (i+j)%2==0;
                if (i==4&&j==6 || i==8&&j==11) dark = !dark;
                int tone = dark ? ((i*3+j)%5==0?0x5F8672:0x668E79) : ((i+j*2)%7==1?0xCFCDA9:0xDAD8B6);
                Flat(x0+w*i+.006f,z0+d*j+.006f,x0+w*(i+1)-.006f,z0+d*(j+1)-.006f,JailFloor+.0015f,tone);
            }
            m.Blot(new(-40.2f,JailFloor+.0028f,36.2f),Vector3.right,Vector3.forward,.5f,.42f,0x8A6B45,7);
            m.Blot(new(-40.2f,JailFloor+.0036f,36.2f),Vector3.right,Vector3.forward,.4f,.33f,0xCDBF98,7);
            // Door mat.
            m.Box(new(-47,JailFloor+.012f,34.35f),new(2.1f,.02f,1.05f),0x2F4A3D,.008f);
            m.Box(new(-47,JailFloor+.0195f,34.35f),new(1.9f,.01f,.86f),0x456B55,.004f);
            m.Write("NAMASTE",new(-47,JailFloor+.0262f,34.46f),Vector3.left,Vector3.back,.23f,Rail,.17f);
            m.Write("THIS IS THE POLICE",new(-47,JailFloor+.0262f,34.14f),Vector3.left,Vector3.back,.095f,Rail,.16f);
        }

        void Flat(float x0,float z0,float x1,float z1,float y,int colour) => m.Panel(new(x0,y,z0),new(x0,y,z1),new(x1,y,z1),new(x1,y,z0),colour);

        void CellFloor()
        {
            m.Box(new(-52.3f,JailFloor+.002f,45.75f),new(6.6f,.004f,5.7f),0x858A80,0);
            for (int i=1;i<3;i++) m.Box(new(CellWest+i*2.2f,JailFloor+.0044f,45.75f),new(.016f,.002f,5.7f),0x5D645D,0);
            m.Box(new(-52.3f,JailFloor+.0044f,45.7f),new(6.6f,.002f,.016f),0x5D645D,0);
            m.Blot(new(-50.4f,JailFloor+.0052f,47.6f),Vector3.right,Vector3.forward,1.25f,1.0f,0x747C73,5);
            m.Blot(new(-53.2f,JailFloor+.0052f,44.6f),Vector3.right,Vector3.forward,1.7f,.8f,0x7C837A,2);
            // Drain.
            m.Turn(0x3E484A,new(-51.6f,JailFloor+.004f,45.1f),default,20,(0,.15f),(.006f,.145f),(.007f,.12f),(.004f,.001f));
            for (int i=-2;i<=2;i++) m.Box(new(-51.6f+i*.045f,JailFloor+.0095f,45.1f),new(.02f,.004f,.2f-Mathf.Abs(i)*.03f),0x1F2729,0);
        }

        /// <summary>Two colours of institution paint from <paramref name="from"/> to <paramref name="to"/> along the local X, above <paramref name="low"/>.</summary>
        void Paintwork(Vector3 at,float yaw,float from,float to,float low,bool cell=false)
        {
            m.Space(at,yaw);
            float mid=(from+to)*.5f, w=to-from;
            const float dado=1.16f;
            int bottom = cell?0x6E8E7E:PaintLow, top = cell?0xC5D1B4:PaintHigh;
            m.Box(new(mid,(Mathf.Max(low,dado)+JailTop)*.5f,.002f),new(w,JailTop-Mathf.Max(low,dado),.008f),top,0);
            if (low>0) return;
            m.Box(new(mid,dado*.5f,.003f),new(w,dado,.01f),bottom,0);
            m.Box(new(mid,JailFloor+.075f,.012f),new(w,.15f,.028f),Skirt,.007f);
            m.Box(new(mid,JailFloor+.157f,.009f),new(w,.018f,.018f),0x4A7360,.004f);
            m.Box(new(mid,dado,.012f),new(w,.055f,.03f),cell?0xB9BC9C:Rail,.009f);
            // Scuffs low down, and paint that has given up here and there.
            int count = Mathf.FloorToInt(w/1.5f);
            for (int i=0;i<count;i++)
            {
                float n = Mathf.Repeat(Mathf.Sin((i+1)*12.9f+from*3.1f+yaw)*43.7f,1), x = from+w*(i+.25f+n*.5f)/count;
                m.Blot(new(x,.34f+n*.2f,.0086f),Vector3.left,Vector3.up,.34f+n*.3f,.1f+.05f*n,cell?0x5E7B6D:Grime,i);
                if (n<.45f)
                {
                    float y = cell?1.7f+n*3:1.5f+n*4;
                    m.Blot(new(x+.2f,y,.0068f),Vector3.left,Vector3.up,.2f+n*.5f,.16f+n*.35f,cell?0x9FAF92:Peel,i+3);
                    m.Blot(new(x+.2f,y,.0076f),Vector3.left,Vector3.up,.14f+n*.38f,.1f+n*.26f,cell?0x8C8F80:0xB6B9A0,i+3);
                }
            }
        }

        void JailCeiling()
        {
            // Hung ceiling over the lobby. One tile has seen a leak, one has gone.
            const float x0 = LobbyWest, x1 = JailEast, z0 = JailSouth, z1 = JailNorth;
            const int nx = 9, nz = 12;
            float w = (x1-x0)/nx, d = (z1-z0)/nz;
            m.Box(new((x0+x1)/2,JailTop-.004f,(z0+z1)/2),new(x1-x0,.008f,z1-z0),0x5C655C,0);
            for (int i=0;i<nx;i++)
            for (int j=0;j<nz;j++)
            {
                if (i==6&&j==9) continue;
                var c = new Vector3(x0+w*(i+.5f),JailTop-.013f,z0+d*(j+.5f));
                m.Box(c,new(w-.05f,.012f,d-.05f),(i*5+j*3)%11==4?0xBFC5AC:0xCFD5BB,.004f,i==2&&j==7?new(2.2f,0,0):default);
                if (i==7&&j==3) { m.Blot(c+Vector3.down*.0072f,Vector3.left,Vector3.forward,.8f,.7f,0xA48F62,4); m.Blot(c+Vector3.down*.0082f,Vector3.left,Vector3.forward,.6f,.5f,0xB9A97C,4); }
            }
            for (int i=0;i<4;i++)
            {
                var at = LampSpot(i);
                m.Box(at,new(.34f,.07f,1.42f),0xE4E8D6,.016f);
                m.Box(at+Vector3.down*.04f,new(.27f,.02f,1.34f),0xF1F3E4,.006f);
                for (int e=-1;e<=1;e+=2) m.Box(at+new Vector3(0,-.065f,e*.66f),new(.26f,.06f,.05f),0x9DA79D,.01f);
                if (i==2) m.Turn(0x9AA399,at+new Vector3(.07f,-.1f,.06f),new(82,0,0),10,(-.62f,.001f),(-.62f,.022f),(.62f,.022f),(.62f,.001f)); // this one died in office
            }
        }

        void CellBars()
        {
            var old = transform.Find("CellBars");
            if (!old) return;
            // One round bar for every collider, through flat rails.
            foreach (Transform bar in old)
            {
                if (bar.name != "Bar") continue;
                var p = old.localPosition+bar.localPosition;
                m.Turn(Bar,new(p.x,JailFloor,p.z),default,10,(0,.052f),(.018f,.052f),(.03f,.031f),(JailTop-.09f,.031f),(JailTop-.075f,.05f),(JailTop-.06f,.05f));
            }
            foreach (var (y,h) in new[]{(.15f,.085f),(1.25f,.055f),(2.42f,.055f),(4.2f,.085f)})
            {
                m.Box(new((CellWest+CellEast)*.5f,y,43),new(CellEast-CellWest,h,.088f),BarLight,.012f);
                m.Box(new(CellEast,y,(43+JailNorth)*.5f),new(.088f,h,JailNorth-43+.088f),BarLight,.012f);
            }
            m.Box(new(CellEast,2.25f,43),new(.13f,4.38f,.13f),BarLight,.02f); // the corner post

            // The gate in the side you see from the desk. The Ministry walks you in, and forgets where the key is.
            const float a = 44.867f, b = 46.111f, top = 2.42f;
            foreach (float z in new[]{a,b}) m.Box(new(CellEast,(JailFloor+top)*.5f,z),new(.1f,top-JailFloor,.085f),Bar,.014f);
            m.Box(new(CellEast,top,(a+b)*.5f),new(.105f,.09f,b-a+.085f),Bar,.014f);
            m.Box(new(CellEast,.3f,(a+b)*.5f),new(.075f,.07f,b-a),BarLight,.01f);
            foreach (float y in new[]{.55f,2.0f})
            {
                m.Turn(Brassy,new(CellEast+.068f,y-.09f,a),default,12,(0,.001f),(0,.026f),(.055f,.026f),(.058f,.021f),(.063f,.021f),(.066f,.026f),(.18f,.026f),(.18f,.001f));
                m.Box(new(CellEast+.062f,y,a+.12f),new(.012f,.075f,.22f),Brassy,.004f);
            }
            m.Box(new(CellEast,1.24f,b-.13f),new(.115f,.3f,.2f),0x333F44,.018f);
            m.Space(new(CellEast+.0578f,0,b-.13f),90);
            m.Box(new(0,1.24f,.004f),new(.16f,.25f,.012f),Brassy,.005f);
            m.Oval(new(0,1.27f,.011f),new(.018f,.018f,.004f),Ink,12);
            m.Box(new(0,1.235f,.0115f),new(.014f,.05f,.005f),Ink,0);
            for (int i=0;i<4;i++) m.Nail(new((i%2-.5f)*.125f,1.24f+(i/2-.5f)*.21f,.011f),Vector3.forward,.009f,0x8C6428);
            // Plate on the gate.
            m.Space(new(CellEast+.04f,0,(a+b)*.5f-.06f),90);
            m.Box(new(0,1.76f,.012f),new(.66f,.3f,.022f),LeafDark,.01f);
            m.Box(new(0,1.76f,.022f),new(.61f,.25f,.008f),Card,.003f);
            m.Write("CELL 1",new(0,1.805f,.0265f),Vector3.left,Vector3.up,.1f,LeafDark,.18f);
            m.Write("REFLECTION SUITE",new(0,1.695f,.0265f),Vector3.left,Vector3.up,.045f,Ink,.16f,0,.56f);

            // Something to hold the message to the prisoner.
            m.Space(default);
            m.Box(new(-52.3f,3.2f,43.062f),new(2.5f,.62f,.028f),LeafDark,.01f);
            m.Box(new(-52.3f,3.2f,43.074f),new(2.38f,.5f,.012f),0x2C5640,.004f);
            for (int s=-1;s<=1;s+=2) m.Box(new(-52.3f+s*1.05f,3.53f,43.05f),new(.05f,.1f,.05f),BarLight,.01f);
        }

        void Bunk()
        {
            // Folds down from the wall; the chains are for the look of the thing. The head is at the far wall.
            const float cx = -54.8f, cz = 47.4f, y = .44f;
            foreach (float x in new[]{-.74f,.74f}) m.Box(new(cx+x,y-.03f,cz),new(.07f,.09f,2.34f),0x7F8E90,.012f);
            foreach (float z in new[]{-1.15f,0,1.15f}) m.Box(new(cx,y-.03f,cz+z),new(1.5f,.08f,.06f),0x7F8E90,.012f);
            for (int i=0;i<9;i++) m.Box(new(cx,y+.012f,cz-1.0f+i*.25f),new(1.44f,.012f,.13f),0x67767A,.003f);
            for (int s=-1;s<=1;s+=2)
            {
                float z = cz+s*1.12f;
                m.Turn(0x67767A,new(cx+.72f,JailFloor,z),default,12,(0,.045f),(.012f,.045f),(.02f,.025f),(y-.1f,.025f));
                m.Box(new(CellWest+.03f,1.52f,z),new(.03f,.14f,.1f),0x67767A,.006f);
                Chain(new(CellWest+.05f,1.5f,z),new(cx+.74f,y+.03f,z));
            }
            // A thin mattress in prison ticking.
            m.Box(new(cx+.01f,y+.065f,cz),new(1.38f,.095f,2.2f),0xD9D6BC,.038f);
            for (int i=-3;i<=3;i++)
            {
                m.Box(new(cx+.01f+i*.19f,y+.1128f,cz),new(.045f,.002f,2.1f),0x7D93A0,0);
                m.Box(new(cx+.01f+i*.19f,y+.065f,cz-1.1f),new(.045f,.05f,.003f),0x7D93A0,0);
            }
            m.Blot(new(cx+.22f,y+.1145f,cz-.35f),Vector3.right,Vector3.forward,.42f,.3f,0xB9AE83,2);
            // A blanket the size of a towel.
            m.Sheet(0x6F8E6C,26,14,(u,v)=>
            {
                float x = Mathf.Lerp(-.62f,.74f,u), z = Mathf.Lerp(-.42f,-1.02f,v), over = Mathf.Max(0,x-.655f);
                return new(cx+x-over*.62f,y+.128f+.009f*Mathf.Sin(x*11+z*7)+.006f*Mathf.Sin(z*21)-over*2.6f,cz+z);
            });
            foreach (float at in new[]{.1f,.82f})
                m.Sheet(Rail,26,2,(u,v)=>
                {
                    float x = Mathf.Lerp(-.62f,.74f,u), z = Mathf.Lerp(-.42f,-1.02f,at+v*.07f), over = Mathf.Max(0,x-.655f);
                    return new(cx+x-over*.62f+.002f,y+.131f+.009f*Mathf.Sin(x*11+z*7)+.006f*Mathf.Sin(z*21)-over*2.6f,cz+z);
                });
            // The pillow. It has been here longer than you.
            Vector3 Pillow(float u,float v,float lift)
            {
                float p=(u-.5f)*2, q=(v-.5f)*2;
                float edge = Mathf.Sqrt(Mathf.Max(0,1-Mathf.Pow(Mathf.Abs(p),3.4f)))*Mathf.Sqrt(Mathf.Max(0,1-Mathf.Pow(Mathf.Abs(q),3.4f)));
                float sag = lift>0?.03f*Mathf.Exp(-(p*p*5+(q-.25f)*(q-.25f)*4)):0;
                return new(cx-.02f+p*.4f*(1-.05f*q*q),y+.15f+edge*lift-sag,cz+.84f+q*.2f*(1-.06f*p*p));
            }
            m.Sheet(0xEDEAD8,22,16,(u,v)=>Pillow(1-u,v,.07f));
            m.Sheet(0xCFCBB4,22,16,(u,v)=>Pillow(u,v,-.05f));
            // Somebody embroidered how it feels.
            for (int s=-1;s<=1;s+=2) m.Oval(Pillow(.5f+s*.1f,.6f,.07f)+Vector3.up*.003f,new(.014f,.004f,.018f),Ink,8);
            var mouth = new Vector3[9];
            for (int i=0;i<9;i++) { float t=(i-4)/4f; mouth[i] = Pillow(.5f+t*.1f,.36f-.1f*t*t,.07f)+Vector3.up*.003f; }
            m.Tube(Ink,.0045f,mouth);

            void Chain(Vector3 from,Vector3 to)
            {
                int n = Mathf.RoundToInt(Vector3.Distance(from,to)/.062f);
                var turn = Quaternion.LookRotation(to-from);
                for (int i=0;i<n;i++)
                {
                    float t=(i+.5f)/n;
                    var at = Vector3.Lerp(from,to,t)+Vector3.down*(.05f*Mathf.Sin(t*Mathf.PI));
                    var side = turn*(i%2==0?Vector3.right:Vector3.up)*.014f;
                    var along = turn*Vector3.forward*.027f;
                    m.Tube(0x8D9A9C,.0052f,at-along,at-along*.6f+side,at+along*.6f+side,at+along,at+along*.6f-side,at-along*.6f-side,at-along);
                }
            }
        }

        void Bucket()
        {
            var at = new Vector3(-49.7f,JailFloor,48.1f);
            const int tin = 0x9FAEB2, dark = 0x74848A;
            m.Turn(tin,at,default,28,(0,.001f),(0,.138f),(.012f,.142f),(.016f,.136f),(.12f,.156f),(.125f,.163f),(.135f,.163f),(.14f,.158f),
                (.27f,.181f),(.275f,.188f),(.285f,.188f),(.29f,.183f),(.375f,.198f),(.382f,.207f),(.392f,.207f),(.398f,.198f));
            m.Turn(dark,at,default,28,(.398f,.198f),(.395f,.192f),(.02f,.13f),(.02f,.001f));
            m.Turn(0x7FA3A4,at,default,28,(.13f,.149f),(.13f,.001f));
            m.Oval(at+new Vector3(.03f,.133f,-.04f),new(.034f,.006f,.02f),0xA9C9C6,10);
            for (int s=-1;s<=1;s+=2)
            {
                m.Box(at+new Vector3(s*.198f,.33f,0),new(.02f,.09f,.075f),dark,.006f);
                m.Oval(at+new Vector3(s*.212f,.345f,0),new(.013f,.013f,.013f),tin,8);
            }
            // The handle has flopped over to one side.
            var wire = new Vector3[15];
            for (int i=0;i<15;i++) { float a=Mathf.PI*i/14; wire[i] = at+new Vector3(-Mathf.Cos(a)*.215f,.345f+Mathf.Sin(a)*.055f,-Mathf.Sin(a)*.215f); }
            m.Tube(dark,.0065f,wire);
            m.Turn(0xA96B3E,wire[7]+new Vector3(-.05f,0,0),new(0,0,-90),10,(0,.001f),(0,.014f),(.1f,.014f),(.1f,.001f));
            m.Space(at,205);
            m.Box(new(0,.235f,.1765f),new(.2f,.09f,.006f),Card,.002f,new(-6,0,2));
            m.Write("EN SUITE",new(0,.236f,.1812f),Vector3.left,Vector3.up,.034f,Ink,.17f,.3f);
            m.Space(default);
        }

        void FrontDesk()
        {
            // Visitors come from the street door, on the local +Z.
            m.Space(new(-43.5f,0,38.5f),180);
            const int oak = 0x9A5E38, light = 0xB1713F, dark = 0x6B3D27;
            float y0 = JailFloor;
            m.Box(new(0,y0+.05f,.0f),new(2.9f,.1f,.8f),dark,.008f);
            m.Box(new(0,.56f,.36f),new(2.94f,.94f,.1f),oak,.01f);
            for (int s=-1;s<=1;s+=2) m.Box(new(s*1.44f,.56f,-.02f),new(.07f,.94f,.82f),oak,.012f);
            for (int s=-1;s<=1;s+=2) m.Box(new(s*1.4855f,.58f,-.02f),new(.018f,.64f,.56f),light,.007f);
            // Raised panels, and the Ministry's leaf in the middle one.
            for (int i=-2;i<=2;i++)
            {
                float w = i==0?.6f:.46f, x = i==0?0:i*.56f+Mathf.Sign(i)*.05f;
                m.Box(new(x,.58f,.413f),new(w,.66f,.012f),dark,.004f);
                m.Box(new(x,.58f,.419f),new(w-.07f,.59f,.02f),light,.009f);
                m.Box(new(x,.58f,.429f),new(w-.16f,.5f,.01f),oak,.004f);
            }
            m.Turn(Brassy,new(0,.6f,.433f),new(90,0,0),30,(0,.19f),(.008f,.186f),(.012f,.17f),(.008f,.162f),(.008f,.001f));
            Crest(new(0,.6f,.4415f),.13f);
            m.Box(new(0,1.0f,.415f),new(2.9f,.035f,.03f),dark,.008f);
            m.Box(new(0,1.066f,0),new(3.06f,.066f,.93f),dark,.02f);
            m.Box(new(0,1.0985f,0),new(2.98f,.008f,.85f),0x3E6B52,.003f); // a leather top, or something the colour of it
            // The side the officer sits on: two banks of drawers and room for the knees.
            for (int s=-1;s<=1;s+=2)
            {
                m.Box(new(s*1.0f,.57f,-.1f),new(.8f,.92f,.6f),oak,.01f);
                for (int i=0;i<3;i++)
                {
                    float y = .28f+i*.29f;
                    m.Box(new(s*1.0f,y,-.4f),new(.72f,.255f,.03f),light,.01f);
                    m.Tube(Brassy,.009f,new(s*1.0f-.07f,y,-.412f),new(s*1.0f-.07f,y-.005f,-.442f),new(s*1.0f+.07f,y-.005f,-.442f),new(s*1.0f+.07f,y,-.412f));
                }
            }
            const float top = 1.1028f;
            // Bell.
            m.Turn(dark,new(.42f,top,.24f),default,22,(0,.07f),(.014f,.07f),(.02f,.06f),(.02f,.001f));
            m.Turn(Brassy,new(.42f,top+.018f,.24f),default,24,(0,.058f),(.004f,.062f),(.022f,.054f),(.038f,.036f),(.046f,.014f),(.05f,.008f),(.06f,.008f),(.063f,.013f),(.069f,.011f),(.071f,.001f));
            m.Box(new(.42f,top+.016f,.355f),new(.21f,.032f,.05f),Card,.004f,new(-24,0,0));
            m.Write("RING FOR CALM",new(.42f,top+.0268f,.379f),Vector3.left,Quaternion.Euler(-24,0,0)*Vector3.up,.0175f,Ink,.17f);
            // Lamp: a green shade over a brass arm.
            var lamp = new Vector3(-1.08f,top,-.12f);
            m.Turn(Brassy,lamp,default,24,(0,.085f),(.012f,.085f),(.02f,.07f),(.026f,.016f),(.2f,.012f),(.215f,.018f),(.225f,.012f),(.31f,.01f),(.33f,.001f));
            m.Turn(0x3D8A5C,lamp,default,28,(.31f,.145f),(.318f,.147f),(.36f,.125f),(.395f,.08f),(.41f,.03f),(.413f,.001f));
            m.Turn(0xF5EFCB,lamp,default,28,(.392f,.001f),(.392f,.076f),(.357f,.12f),(.312f,.141f));
            m.Oval(lamp+Vector3.up*.42f,new(.014f,.018f,.014f),Brassy,10);
            // The visitors' book with its pen on a string, a stamp, forms in triplicate and a mug.
            for (int s=-1;s<=1;s+=2)
                m.Box(new(s*.105f,top+.012f,.1f),new(.205f,.02f,.28f),Card,.005f,new(0,0,s*4));
            m.Box(new(0,top+.003f,.1f),new(.44f,.006f,.31f),0x8E2F33,.002f);
            for (int i=0;i<6;i++) for (int s=-1;s<=1;s+=2) m.Box(new(s*.11f,top+.0238f,.0f+i*.036f),new(.14f-(i%3)*.02f,.0012f,.004f),0x7E8E95,0,new(0,0,s*4));
            m.Turn(Ink,new(.17f,top+.03f,.03f),new(90,34,0),8,(0,.001f),(.01f,.005f),(.13f,.005f),(.135f,.001f));
            m.Tube(Brassy,.0025f,new(.17f,top+.03f,.03f),new(.25f,top+.004f,.05f),new(.28f,top+.004f,.18f),new(.33f,top+.004f,.23f));
            m.Turn(0x8A4B2B,new(.72f,top,.02f),default,16,(0,.03f),(.02f,.03f),(.024f,.018f),(.045f,.012f),(.07f,.022f),(.088f,.02f),(.096f,.001f));
            m.Box(new(.86f,top+.012f,.06f),new(.13f,.024f,.09f),Ink,.006f);
            m.Box(new(.86f,top+.0245f,.06f),new(.105f,.003f,.066f),0xA8323A,.001f);
            for (int i=0;i<7;i++) m.Box(new(1.2f+Mathf.Sin(i*2.1f)*.006f,top+.004f+i*.0065f,.08f),new(.23f,.006f,.31f),i%3==1?0xDDE6C4:Card,.001f,new(0,-8+Mathf.Sin(i*3.7f)*4,0));
            m.Write("FORM 27B",new(1.2f,top+.0478f,.16f),Quaternion.Euler(0,-8,0)*Vector3.left,Quaternion.Euler(0,-8,0)*Vector3.back,.026f,Ink,.17f);
            m.Turn(Card,new(-.62f,top,.1f),default,20,(0,.036f),(.004f,.04f),(.09f,.04f),(.09f,.034f),(.012f,.033f),(.012f,.001f));
            m.Turn(0x7DA05A,new(-.62f,top,.1f),default,20,(.074f,.034f),(.074f,.001f));
            m.Tube(Card,.007f,new(-.655f,top+.07f,.1f),new(-.69f,top+.066f,.1f),new(-.695f,top+.035f,.1f),new(-.656f,top+.024f,.1f));
            m.Oval(new(-.62f,top+.05f,.14f),new(.014f,.016f,.004f),0x4E9A55,10);
            // Name plate.
            m.Box(new(-.28f,top+.036f,.35f),new(.4f,.07f,.05f),dark,.008f,new(-14,0,0));
            m.Box(new(-.28f,top+.038f,.3745f),new(.36f,.05f,.004f),Brassy,.0015f,new(-14,0,0));
            m.Write("OFFICER IN CHARGE OF CALM",new(-.28f,top+.0385f,.3772f),Vector3.left,Quaternion.Euler(-14,0,0)*Vector3.up,.026f,Ink,.16f,0,.33f);
            m.Space(default);
        }

        /// <summary>The Ministry's leaf, on a local +Z face.</summary>
        void Crest(Vector3 at,float r)
        {
            m.Oval(at,new(r*.42f,r*.92f,r*.06f),LeafDark,16);
            for (int s=-1;s<=1;s+=2)
            {
                m.Oval(at+new Vector3(s*r*.46f,-r*.18f,0),new(r*.26f,r*.62f,r*.05f),Cabbage,14,new(0,0,-s*38));
                m.Oval(at+new Vector3(s*r*.36f,r*.26f,.001f),new(r*.2f,r*.46f,r*.05f),Cabbage,14,new(0,0,-s*30));
            }
            m.Box(at+new Vector3(0,-r*.1f,r*.06f),new(r*.07f,r*1.7f,r*.03f),Card,.001f);
        }

        void FilingCabinet()
        {
            // The third drawer has not shut since the Great Lentil Audit.
            m.Space(new(-38.79f,JailFloor,48),180);
            const int body = 0x6E8F86, face = 0x83A69B, dark = 0x4B665F;
            m.Box(new(0,.035f,-.01f),new(.7f,.07f,.62f),Ink,.006f);
            m.Box(new(0,.9f,-.025f),new(.75f,1.68f,.64f),body,.014f);
            for (int i=0;i<4;i++)
            {
                float y = .29f+i*.405f, open = i==2?.17f:0, lean = i==2?1.6f:0;
                m.Box(new(0,y,.2955f),new(.69f,.392f,.004f),dark,0);
                if (open>0)
                {
                    m.Box(new(0,y-.03f,.3f+open*.5f),new(.62f,.28f,open),dark,.003f);
                    for (int k=0;k<9;k++)
                        m.Box(new(-.26f+k*.065f,y+.13f+.03f*Mathf.Sin(k*2.3f),.31f+open*.45f),new(.055f,.17f,.012f),k%3==0?0xE0B45E:k%3==1?Card:0xC98B5A,.002f,new(k%2==0?-12:9,k*7%11-5,k*5%9-4));
                    m.Box(new(.13f,y+.215f,.42f),new(.2f,.004f,.24f),Card,.001f,new(24,18,5));
                    m.Box(new(-.17f,y+.06f,.495f),new(.17f,.23f,.003f),0xF8F0DA,.001f,new(-8,0,-7));
                }
                m.Box(new(0,y,.309f+open),new(.67f,.375f,.026f),face,.009f,new(0,0,lean));
                m.Box(new(0,y+.075f,.3235f+open),new(.2f,.075f,.006f),dark,.002f,new(0,0,lean));
                m.Box(new(0,y+.075f,.3255f+open),new(.18f,.057f,.006f),Card,.002f,new(0,0,lean));
                m.Write(i switch { 3 => "A TO K", 2 => "KALE", 1 => "L TO Z", _ => "SNACKS" },new(0,y+.075f,.3292f+open),Vector3.left,Vector3.up,.03f,Ink,.17f,0,.16f);
                m.Tube(0xC9D4D3,.0095f,new(-.075f,y-.045f,.32f+open),new(-.075f,y-.05f,.352f+open),new(.075f,y-.05f,.352f+open),new(.075f,y-.045f,.32f+open));
            }
            m.Turn(Brassy,new(.28f,1.68f,.299f),new(90,0,0),14,(0,.017f),(.008f,.015f),(.008f,.001f));
            // On top: files nobody filed, and a cactus. It is thriving.
            m.Box(new(-.14f,1.775f,-.05f),new(.3f,.07f,.38f),0xC98B5A,.006f,new(0,6,0));
            m.Box(new(-.15f,1.83f,-.05f),new(.28f,.045f,.36f),0x6E8FA3,.006f,new(0,-5,0));
            m.Turn(0xB65F3C,new(.22f,1.74f,.05f),default,20,(0,.045f),(.07f,.062f),(.07f,.07f),(.092f,.07f),(.092f,.06f),(.08f,.058f),(.08f,.001f));
            m.Oval(new(.22f,1.885f,.05f),new(.04f,.085f,.04f),LeafDark,12);
            m.Oval(new(.268f,1.9f,.05f),new(.018f,.035f,.018f),0x4E9A55,10,new(0,0,-24));
            m.Oval(new(.22f,1.972f,.05f),new(.016f,.011f,.016f),0xE1658A,10);
            m.Space(default);
        }

        void TipBox()
        {
            // For telling on people. Its back is to the front wall.
            m.Space(new(-44.8f,JailFloor,33.7f));
            const int green = 0x2F7A4C, light = 0x46985F, dark = 0x1F5537;
            m.Box(new(0,.05f,0),new(.56f,.1f,.46f),dark,.012f);
            m.Box(new(0,.56f,0),new(.52f,.94f,.42f),green,.03f);
            for (int s=-1;s<=1;s+=2) m.Box(new(s*.262f,.55f,0),new(.012f,.72f,.28f),light,.005f);
            // A rounded hood.
            m.Sheet(dark,18,2,(u,v)=>{ float a=(u-.5f)*Mathf.PI; return new(Mathf.Sin(a)*.3f,1.0f+Mathf.Cos(a)*.135f,Mathf.Lerp(.25f,-.25f,v)); });
            m.Sheet(light,18,2,(u,v)=>{ float a=(u-.5f)*Mathf.PI, k=v; return new(Mathf.Sin(a)*.3f*k,1.0f+Mathf.Cos(a)*.135f*k,.2495f); });
            m.Box(new(0,1.0f,0),new(.6f,.03f,.5f),dark,.01f);
            // Brass slot with somebody's neighbour halfway through it.
            m.Box(new(0,.9f,.213f),new(.4f,.1f,.022f),Brassy,.007f);
            m.Box(new(0,.905f,.2235f),new(.31f,.026f,.006f),Ink,0);
            m.Box(new(0,.937f,.232f),new(.32f,.036f,.01f),0xC78B2E,.004f,new(-28,0,0));
            m.Box(new(.05f,.9f,.262f),new(.17f,.004f,.1f),Card,.001f,new(17,4,3));
            m.Write("TIPS",new(0,.803f,.2105f),Vector3.left,Vector3.up,.075f,Rail,.19f);
            // Door with the crest and a padlock.
            m.Box(new(0,.43f,.213f),new(.42f,.6f,.018f),dark,.006f);
            m.Box(new(0,.43f,.219f),new(.38f,.56f,.018f),light,.007f);
            m.Turn(Card,new(0,.5f,.2275f),new(90,0,0),26,(0,.125f),(.005f,.12f),(.005f,.001f));
            Crest(new(0,.5f,.2345f),.095f);
            m.Write("TELL US ABOUT",new(0,.325f,.2285f),Vector3.left,Vector3.up,.028f,Card,.17f);
            m.Write("YOUR FRIENDS",new(0,.28f,.2285f),Vector3.left,Vector3.up,.028f,Card,.17f);
            foreach (float y in new[]{.24f,.62f}) m.Turn(Brassy,new(.198f,y-.035f,.226f),default,10,(0,.001f),(0,.011f),(.07f,.011f),(.07f,.001f));
            m.Box(new(-.165f,.51f,.232f),new(.07f,.045f,.012f),0x8F9A9C,.003f);
            m.Tube(0xB9C4C6,.007f,new(-.185f,.485f,.246f),new(-.185f,.52f,.246f),new(-.165f,.535f,.246f),new(-.145f,.52f,.246f),new(-.145f,.485f,.246f));
            m.Box(new(-.165f,.455f,.247f),new(.068f,.062f,.024f),Brassy,.008f);
            m.Box(new(-.165f,.453f,.2595f),new(.009f,.02f,.002f),Ink,0);
            m.Space(default);
        }

        void Noticeboards()
        {
            const float face = .0135f;
            // East wall, opposite the evidence room.
            Poster(new(JailEast,0,36.3f),270,1.15f,1.55f,2.02f,0x2F6A55,()=>
            {
                Leaf(0,.24f,.3f);
                Say("BREATHE IN.",-.2f,.115f,Card); Say("BREATHE OUT.",-.38f,.115f,Card); Say("HANDS UP.",-.57f,.125f,0xF2B632);
            });
            Poster(new(JailEast,0,39.35f),270,1.15f,1.55f,2.02f,0xF0D9A2,()=>
            {
                // A flexed arm, struck out.
                m.Oval(new(.13f,.2f,face+.03f),new(.15f,.1f,.008f),0xE2A076,18,new(0,0,18));
                m.Oval(new(-.12f,.33f,face+.031f),new(.075f,.17f,.008f),0xE2A076,18,new(0,0,14));
                m.Oval(new(.06f,.29f,face+.032f),new(.085f,.075f,.008f),0xD08C62,16);
                m.Oval(new(-.17f,.52f,face+.033f),new(.075f,.07f,.008f),0xE2A076,14);
                m.Turn(0xC0392F,new(0,.3f,face+.034f),new(90,0,0),36,(0,.38f),(.006f,.38f),(.006f,.33f),(0,.33f));
                m.Box(new(0,.3f,face+.039f),new(.7f,.05f,.004f),0xC0392F,0,new(0,0,-42));
                Say("REPORT",-.24f,.11f,0xA8323A); Say("A BICEP",-.41f,.11f,0xA8323A); Say("STAY SOFT. STAY SAFE.",-.6f,.05f,Ink);
            });
            Poster(new(JailEast,0,42.4f),270,1.15f,1.55f,2.02f,0x8FB8AE,()=>
            {
                // One scoop too many.
                m.Turn(0xE9E5D2,new(0,.16f,face+.034f),new(90,0,0),28,(0,.2f),(.008f,.2f),(.008f,.001f));
                m.Box(new(0,.4f,face+.034f),new(.09f,.32f,.01f),0xE9E5D2,.003f,new(0,0,0));
                m.Turn(0xB59C73,new(0,.16f,face+.043f),new(90,0,0),24,(0,.15f),(.006f,.13f),(.01f,.001f));
                Say("ONE SCOOP",-.2f,.1f,0x23423B); Say("TOO MANY IS ONE",-.36f,.07f,0x23423B); Say("SCOOP TOO FAR",-.5f,.085f,0xA8323A);
            });
            // Clock, seven minutes behind the rest of the country.
            m.Space(new(JailEast,0,45.2f),270);
            m.Turn(LeafDark,new(0,2.65f,face-.006f),new(90,0,0),32,(0,.27f),(.04f,.27f),(.05f,.255f),(.05f,.235f),(.035f,.23f));
            m.Turn(Card,new(0,2.65f,face-.006f),new(90,0,0),32,(.034f,.232f),(.034f,.001f));
            for (int i=0;i<12;i++) m.Box(new Vector3(0,2.65f,face+.0285f)+Quaternion.Euler(0,0,i*30)*new Vector3(0,.195f,0),new(i%3==0?.016f:.009f,.045f,.002f),Ink,0,new(0,0,i*30));
            m.Box(new(.045f,2.69f,face+.031f),new(.018f,.13f,.003f),Ink,0,new(0,0,-48));
            m.Box(new(-.06f,2.63f,face+.034f),new(.012f,.19f,.003f),Ink,0,new(0,0,108));
            m.Oval(new(0,2.65f,face+.035f),new(.016f,.016f,.004f),0xA8323A,10);

            // Notice board on the far wall.
            m.Space(new(-43.9f,0,JailNorth),180);
            m.Box(new(0,1.95f,face),new(2.3f,1.25f,.03f),0x8A5A36,.01f);
            m.Box(new(0,1.95f,face+.012f),new(2.18f,1.13f,.014f),0xC9A06A,.003f);
            float cork = face+.021f;
            Note(-.72f,2.08f,.52f,.66f,Card,3);
            m.Oval(new(-.72f,2.2f,cork+.006f),new(.12f,.12f,.006f),Cabbage,18);
            m.Oval(new(-.72f,2.2f,cork+.009f),new(.07f,.09f,.006f),0xA5CF62,14);
            Line("OFFICER OF",-.72f,2.0f,.042f); Line("THE MONTH",-.72f,1.94f,.042f); Line("A CABBAGE. AGAIN.",-.72f,1.85f,.028f);
            Note(-.05f,2.17f,.62f,.42f,0xF2D37A,-2);
            Line("DAYS WITHOUT",-.05f,2.29f,.045f); Line("A PROTEIN INCIDENT",-.05f,2.22f,.034f);
            m.Write("0",new(-.05f,2.09f,cork+.007f),Vector3.left,Vector3.up,.13f,0xA8323A,.2f);
            Note(-.12f,1.62f,.44f,.36f,0xDDEBCB,4);
            Line("GOAT YOGA",-.12f,1.69f,.04f); Line("CANCELLED:",-.12f,1.62f,.034f); Line("GOAT ESCAPED",-.12f,1.56f,.034f);
            Note(.68f,2.0f,.56f,.8f,0xF7F0DC,-3);
            m.Oval(new(.68f,2.17f,cork+.006f),new(.1f,.12f,.005f),0xD59A72,16);
            m.Box(new(.68f,2.265f,cork+.009f),new(.2f,.06f,.006f),Ink,.002f);
            m.Box(new(.68f,2.18f,cork+.011f),new(.17f,.035f,.004f),Ink,.001f);
            m.Oval(new(.68f,1.99f,cork+.005f),new(.18f,.09f,.005f),0x5A6E7A,16);
            Line("WANTED",.68f,1.86f,.07f); Line("FOR HAVING SHOULDERS",.68f,1.77f,.028f); Line("REWARD: ONE TURNIP",.68f,1.7f,.028f);

            // Between the evidence room and the bars.
            Poster(new(LobbyWest,0,41.0f),90,1.0f,1.3f,1.98f,0x3D4F63,()=>
            {
                m.Turn(0xF2B632,new(0,.2f,face+.03f),new(90,0,0),28,(0,.21f),(.007f,.2f),(.007f,.001f));
                for (int s=-1;s<=1;s+=2) m.Box(new(s*.075f,.235f,face+.0385f),new(.06f,.012f,.004f),Ink,.001f);
                var smile = new Vector3[7];
                for (int i=0;i<7;i++) { float t=(i-3)/3f; smile[i]=new(t*.095f,.115f+.045f*t*t,face+.0385f); }
                m.Tube(Ink,.006f,smile);
                Say("YOU ARE NOT",-.14f,.075f,Card); Say("UNDER ARREST.",-.26f,.075f,Card); Say("YOU ARE ON A RETREAT.",-.42f,.047f,0xF2B632);
            });
            m.Space(default);

            void Poster(Vector3 at,float yaw,float w,float h,float y,int paper,System.Action picture)
            {
                m.Space(new(at.x,y,at.z),yaw);
                m.Box(new(0,0,face),new(w+.07f,h+.07f,.03f),0x3A4B44,.01f);
                m.Box(new(0,0,face+.014f),new(w,h,.01f),paper,.002f);
                m.Box(new(0,h*.5f-.02f,face+.0195f),new(w,.018f,.002f),Rail,0);
                m.Box(new(0,-h*.5f+.02f,face+.0195f),new(w,.018f,.002f),Rail,0);
                picture();
            }
            void Say(string text,float y,float height,int colour) => m.Write(text,new(0,y,face+.0212f),Vector3.left,Vector3.up,height,colour,.18f,0,.98f);
            void Leaf(float x,float y,float r)
            {
                m.Turn(Card,new(x,y,face+.0195f),new(90,0,0),32,(0,r),(.004f,r-.01f),(.004f,.001f));
                Crest(new(x,y,face+.026f),r*.76f);
            }
            void Note(float x,float y,float w,float h,int paper,float lean)
            {
                m.Box(new(x,y,cork),new(w,h,.006f),paper,.001f,new(0,0,lean));
                m.Oval(new(x+lean*.004f,y+h*.5f-.035f,cork+.01f),new(.016f,.016f,.014f),lean>0?0xC0392F:0x3F7FA6,10);
            }
            void Line(string text,float x,float y,float height) => m.Write(text,new(x,y,cork+.0062f),Vector3.left,Vector3.up,height,Ink,.17f,0,.5f);
        }

        void Scratches()
        {
            // The tally, scratched next to the bunk by somebody with a spoon and a lot of time.
            const int scratch = 0x5F6D60;
            m.Space(new(CellWest,0,45.2f),90);
            for (int row=0;row<3;row++)
            for (int g=0;g<(row==2?3:5);g++)
            {
                float x = .62f-g*.27f, y = 2.02f-row*.24f;
                bool last = row==2&&g==2;
                for (int i=0;i<(last?2:4);i++) m.Box(new(x-i*.045f,y+Mathf.Sin(i*3+g+row)*.008f,.0072f),new(.0085f,.15f+.012f*Mathf.Sin(i+g*2),.0018f),scratch,0,new(0,0,Mathf.Sin(i*5+g*3+row)*6));
                if (!last) m.Box(new(x-.0675f,y,.0082f),new(.0085f,.225f,.0018f),scratch,0,new(0,0,58));
            }
            m.Write("I MISS EGGS",new(.05f,1.32f,.0072f),Vector3.left,Vector3.up,.09f,scratch,.1f,1);
            m.Space(new(-51.7f,0,JailNorth),180);
            m.Write("RON WAS HERE",new(0,1.72f,.0072f),Vector3.left,Vector3.up,.12f,scratch,.1f,.9f);
            m.Write("RON IS ALWAYS HERE",new(-.08f,1.5f,.0072f),Vector3.left,Vector3.up,.07f,scratch,.1f,.9f);
            m.Space(default);
        }
    }
}
