using UnityEngine;

namespace ProteinUnderground.World
{
    public sealed partial class Ministry
    {
        // The Minister's car. It runs on rapeseed oil, and so slowly that he is often overtaken by the seeds.
        void Limousine()
        {
            const int paint = 0x24654D, shade = 0x1B4D3C, light = 0x33795F, trim = 0xE0AC45, chrome = 0xD5DDE0, glass = 0x7FA6B2, glassLight = 0xB6D3D9, tyre = 0x23272B, white = 0xF1EBDC, roof = 0x20272E;
            // Under the skirts.
            m.Box(new(0,.42f,-.05f),new(1.42f,.2f,5.6f),tyre,.03f);
            // Body: a loft from tail to nose.
            Loft(paint,(-2.95f,.5f,.62f,.86f),(-2.9f,.62f,.52f,.98f),(-2.6f,.72f,.5f,1.08f),(-2.05f,.79f,.5f,1.12f),(.55f,.79f,.5f,1.12f),(.85f,.74f,.5f,1.12f),(1.2f,.62f,.52f,1.11f),(2.2f,.5f,.54f,1.06f),(2.72f,.44f,.56f,1.02f));
            // Cabin: posts between large, spotless windows.
            const float back = -2.0f, front = .62f;
            m.Box(new(0,1.27f,(back+front)*.5f),new(1.4f,.36f,front-back-.12f),glass,.03f);
            foreach (int s in Sides)
            {
                for (int i=0;i<4;i++)
                {
                    float z = Mathf.Lerp(back+.05f,front-.07f,i/3f);
                    m.Box(new(s*.71f,1.27f,z),new(.07f,.38f,i==0?.2f:.09f),paint,.018f);
                    if (i<3)
                    {
                        float mid = z+(front-back-.12f)/6f;
                        for (int k=0;k<2;k++) m.Box(new(s*.7035f,1.27f,mid-.1f+k*.13f),new(.004f,.34f,k==0?.07f:.03f),glassLight,0,new(-24,0,0));
                    }
                }
                // Curtains at the back: the people may wave, but not look in.
                for (int k=0;k<4;k++) m.Box(new(s*.7045f,1.28f,back+.2f+k*.055f),new(.012f,.33f,.05f),0xB23A2E,.012f);
                m.Box(new(s*.795f,1.105f,(back+front)*.5f),new(.03f,.045f,front-back+.1f),trim,.012f);
                // Doors, hinged at the wrong end, for a better entrance.
                foreach (float z in new[]{-1.3f,-.42f,.42f}) m.Box(new(s*.7915f,.83f,z),new(.006f,.5f,.012f),shade,0);
                foreach (float z in new[]{-.56f,-.28f}) m.Box(new(s*.81f,.99f,z),new(.03f,.03f,.13f),chrome,.01f);
                // Ministry leaf on the door.
                m.Oval(new(s*.795f,.8f,-.86f),new(.012f,.15f,.15f),white,20);
                m.Oval(new(s*.807f,.8f,-.86f),new(.006f,.115f,.05f),Leaf,14,new(22,0,0));
            }
            for (int e=-1;e<=1;e+=2)
            {
                float z = e<0?back+.05f:front-.045f;
                for (int k=0;k<2;k++) m.Box(new(-.22f+k*.16f,1.28f,z+e*.012f),new(k==0?.09f:.035f,.31f,.004f),glassLight,0,new(0,0,-24));
                m.Box(new(0,1.27f,z),new(.045f,.36f,.025f),paint,.01f);
            }
            // Roof with a parcel rail. There is never anything on it.
            m.Sheet(roof,18,14,(u,v)=>
            {
                float x = (.5f-u)*2, z = v*2-1;
                float edge = Mathf.Sqrt(Mathf.Max(0,1-Mathf.Pow(Mathf.Abs(x),4)))*Mathf.Sqrt(Mathf.Max(0,1-Mathf.Pow(Mathf.Abs(z),6)));
                return new(x*.76f,1.45f+.15f*edge,Mathf.Lerp(back-.08f,front+.02f,v));
            });
            m.Box(new(0,1.45f,(back+front)*.5f-.03f),new(1.54f,.045f,front-back+.12f),paint,.02f);
            // Bonnet: a gold seam, louvres, and a leaf where others have a lady.
            m.Box(new(0,1.078f,1.75f),new(.03f,.022f,1.85f),trim,.008f,new(2.6f,0,0));
            foreach (int s in Sides)
                for (int k=0;k<7;k++) m.Box(new(s*(.585f-k*.0145f),.87f,1.35f+k*.13f),new(.03f,.22f,.045f),k%2==0?light:shade,.012f,new(0,s*7,0));
            m.Oval(new(0,1.09f,2.67f),new(.035f,.025f,.05f),trim,12);
            m.Oval(new(0,1.19f,2.65f),new(.018f,.11f,.055f),trim,14,new(-26,0,0));
            // The grille, modelled on a temple.
            m.Box(new(0,.76f,2.76f),new(.78f,.66f,.12f),chrome,.035f);
            m.Box(new(0,.74f,2.815f),new(.66f,.54f,.04f),tyre,.01f);
            for (int k=-5;k<=5;k++) m.Box(new(k*.055f,.74f,2.836f),new(.022f,.52f,.03f),chrome,.008f);
            m.Panel(new(-.4f,1.08f,2.822f),new(.4f,1.08f,2.822f),new(0,1.2f,2.79f),new(0,1.2f,2.79f),trim);
            m.Panel(new(.4f,1.08f,2.70f),new(-.4f,1.08f,2.70f),new(0,1.2f,2.73f),new(0,1.2f,2.73f),trim);
            foreach (int s in Sides) m.Panel(new(s*.4f,1.08f,s>0?2.822f:2.7f),new(s*.4f,1.08f,s>0?2.7f:2.822f),new(0,1.2f,s>0?2.73f:2.79f),new(0,1.2f,s>0?2.79f:2.73f),chrome);

            foreach (int s in Sides)
            {
                foreach (float z in new[]{-2f,2f})
                {
                    Wheel(new(s*.86f,.4f,z),s);
                    Fender(s,z);
                }
                // Running board from one arch to the other.
                m.Box(new(s*.88f,.33f,0),new(.34f,.06f,2.95f),shade,.02f);
                m.Box(new(s*1.045f,.345f,0),new(.025f,.045f,2.95f),trim,.01f);
                for (int k=0;k<4;k++) m.Box(new(s*(.78f+k*.065f),.363f,0),new(.03f,.012f,2.8f),tyre,.004f);
                // Head and tail lights, and a horn each side.
                m.Tube(chrome,.022f,new(s*.42f,.86f,2.5f),new(s*.62f,.92f,2.6f));
                m.Turn(chrome,new(s*.64f,.94f,2.5f),new(90,0,0),24,(-.12f,.001f),(-.09f,.075f),(0,.145f),(.12f,.16f),(.15f,.16f),(.155f,.14f));
                m.Turn(0xFFF4CF,new(s*.64f,.94f,2.5f),new(90,0,0),24,(.15f,.142f),(.175f,.1f),(.185f,.001f));
                m.Turn(trim,new(s*.36f,.62f,2.86f),new(90,0,0),16,(-.1f,.02f),(0,.025f),(.06f,.045f),(.1f,.085f),(.105f,.075f),(.08f,.001f));
                m.Oval(new(s*.62f,.9f,-2.86f),new(.07f,.09f,.05f),0xC8372C,14,new(0,s*-24,0));
                m.Turn(chrome,new(s*.6f,.9f,-2.8f),new(-90,0,0),18,(0,.1f),(.05f,.1f),(.06f,.085f));
                // Flags on the front wings.
                m.Tube(chrome,.012f,new(s*.9f,.86f,2.35f),new(s*.9f,1.47f,2.35f));
                m.Oval(new(s*.9f,1.48f,2.35f),Vector3.one*.022f,trim,10);
                Flag(s);
            }
            // Bumpers in one long smile.
            foreach (int e in Sides)
            {
                float z = e*3.03f;
                var bar = new Vector3[9];
                foreach (float y in new[]{.4f,.5f})
                {
                    for (int i=0;i<9;i++) { float t = (i-4)/4f; bar[i] = new(t*.98f,y,z-e*.16f*t*t*t*t); }
                    m.Tube(chrome,.036f,bar);
                }
                foreach (int s in Sides)
                {
                    m.Box(new(s*.42f,.45f,z+e*.01f),new(.07f,.24f,.09f),chrome,.03f);
                    m.Box(new(s*.42f,.45f,e*2.85f),new(.06f,.08f,.34f),tyre,.01f);
                }
            }
            // The spare wheel on the boot, in a cover, and the numberplate the lettering hangs on.
            m.Turn(paint,new(0,.86f,-2.86f),new(-90,0,0),30,(-.06f,.32f),(.09f,.33f),(.13f,.3f),(.145f,.2f),(.14f,.001f));
            m.Turn(trim,new(0,.86f,-2.86f),new(-90,0,0),30,(.128f,.305f),(.145f,.29f),(.148f,.26f),(.138f,.255f));
            m.Oval(new(0,.86f,-3.005f),new(.06f,.13f,.012f),Leaf,14,new(0,0,22));
            m.Box(new(0,.72f,3.1f),new(.94f,.34f,.03f),trim,.012f);
            m.Box(new(0,.72f,3.12f),new(.9f,.3f,.04f),white,.012f);
            foreach (int s in Sides) m.Box(new(s*.3f,.6f,3.03f),new(.05f,.2f,.1f),chrome,.012f);

            void Loft(int colour,params (float z,float half,float low,float high)[] cut)
            {
                m.Sheet(colour,28,(cut.Length-1)*4,(u,v)=>
                {
                    float f = v*(cut.Length-1);
                    int i = Mathf.Min((int)f,cut.Length-2);
                    float t = f-i;
                    var (z0,h0,l0,t0) = cut[i]; var (z1,h1,l1,t1) = cut[i+1];
                    float half = Mathf.Lerp(h0,h1,t), low = Mathf.Lerp(l0,l1,t), high = Mathf.Lerp(t0,t1,t), z = Mathf.Lerp(z0,z1,t);
                    // Square shoulders on straight flanks, open below where nobody looks.
                    float a = Mathf.Lerp(-28,208,u)*Mathf.Deg2Rad, c = Mathf.Cos(a), n = Mathf.Sin(a);
                    float x = Mathf.Sign(c)*Mathf.Pow(Mathf.Abs(c),.42f)*half, y = low+(high-low)*Mathf.Clamp01(.28f+.72f*Mathf.Sign(n)*Mathf.Pow(Mathf.Abs(n),.55f));
                    return new(x,y,z);
                });
                var (ze,he,le,te) = cut[0];
                m.Box(new(0,(le+te)*.5f,ze+.06f),new(he*1.9f,te-le,.12f),colour,.05f);
            }
            void Wheel(Vector3 at,int s)
            {
                var axle = new Vector3(0,0,-s*90);
                m.Turn(tyre,at,axle,34,(-.1f,.24f),(-.1f,.34f),(-.075f,.385f),(-.04f,.4f),(.04f,.4f),(.075f,.385f),(.1f,.34f),(.1f,.31f));
                m.Turn(white,at,axle,34,(.1f,.315f),(.104f,.31f),(.1035f,.235f),(.098f,.23f));
                m.Turn(chrome,at,axle,30,(.094f,.235f),(.108f,.225f),(.1f,.205f),(.08f,.19f),(.078f,.12f));
                m.Turn(paint,at,axle,26,(.0785f,.19f),(.086f,.12f));
                for (int k=0;k<8;k++) m.Oval(at+Quaternion.Euler(0,0,0)*new Vector3(s*.088f,Mathf.Sin(k*.7854f)*.152f,Mathf.Cos(k*.7854f)*.152f),new(.012f,.022f,.022f),shade,8);
                m.Turn(chrome,at,axle,22,(.08f,.1f),(.11f,.095f),(.13f,.07f),(.137f,.001f));
                m.Oval(at+new Vector3(s*.137f,0,0),new(.006f,.045f,.02f),trim,12,new(24,0,0));
            }
            void Fender(int s,float z)
            {
                // Sweeps over the wheel and runs out along the running board.
                float dir = z>0?-1:1; // towards the middle of the car
                Vector3 At(float u,float v,float grow)
                {
                    float a = Mathf.Lerp(-12,196,v)*Mathf.Deg2Rad; // from the bumper side, over the top
                    float r = .49f+grow, along = -Mathf.Cos(a)*dir, y = .4f+Mathf.Sin(a)*r;
                    float reach = along*dir>0?.24f*Mathf.InverseLerp(100,196,Mathf.Lerp(-12,196,v)):0;
                    float x = Mathf.Lerp(.68f,1.07f,u), crown = .075f*(1-Mathf.Pow(Mathf.Abs(u*2-1),2.6f));
                    return new(s*x,Mathf.Max(.335f,y+crown*Mathf.Max(0,Mathf.Sin(a))),z+along*(r+reach)+Mathf.Sign(along)*crown*.6f*Mathf.Abs(Mathf.Cos(a)));
                }
                bool flip = s*dir>0;
                m.Sheet(paint,10,30,(u,v)=>At(flip?1-u:u,v,.045f));
                m.Sheet(tyre,10,30,(u,v)=>At(flip?u:1-u,v,0));
                // Rolled edge, in gold.
                var edge = new Vector3[25];
                for (int i=0;i<25;i++) edge[i] = At(1,i/24f,.022f);
                m.Tube(trim,.02f,edge);
                for (int i=0;i<25;i++) edge[i] = At(0,i/24f,.022f);
                m.Tube(paint,.026f,edge);
            }
            void Flag(int s)
            {
                Vector3 At(float u,float v) => new(s*.9f+.022f*Mathf.Sin(u*7+s)*u,1.24f+v*.2f-.02f*u,2.34f-u*.32f);
                m.Sheet(Leaf,10,3,At);
                m.Sheet(Leaf,10,3,(u,v)=>At(1-u,v));
                foreach (int side in Sides) m.Oval(At(.5f,.5f)+new Vector3(side*.004f,0,0),new(.004f,.055f,.03f),Cream,12,new(20,0,0));
            }
        }
    }
}
