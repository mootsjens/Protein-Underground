using UnityEngine;
using UnityEngine.Rendering;

namespace ProteinUnderground.World
{
    // The big garage from the inside. Wall art hangs between .35 and 4.6 m, so nothing there stands out more than 1.5 cm.
    public sealed partial class TownExterior
    {
        const int Plaster = 0xDFC29B, PlasterLight = 0xEBD3AF, Block = 0xB5694A, Mortar = 0x7D4737, Steel = 0x35505F, Rivet = 0x5F7F8C;
        const int Slab = 0xA3978A, Joint = 0x655B51, Hazard = 0xEDB13F, Night = 0x232C38, Zinc = 0xA9B4B9;

        void GarageRoom()
        {
            const float x0 = 8.4f, x1 = 21.6f, half = 6.6f;
            // The shell: the same walls, floor and roof as before, now covered from both sides.
            m.Box(new(15,.026f,0),new(14,.052f,14),Joint,0);
            m.Box(new(21.8f,2.5f,0),new(.4f,5,14),Plaster,0);
            m.Box(new(15,5.2f,0),new(14.6f,.4f,14.6f),0x4C4547,0);
            for (int s=-1;s<=1;s+=2)
            {
                m.Box(new(15,2.5f,6.8f*s),new(14,5,.4f),Plaster,0);
                m.Box(new(8.2f,2.5f,5.5f*s),new(.4f,5,3),Plaster,0);
            }
            m.Box(new(8.2f,4.4f,0),new(.4f,1.2f,8),Plaster,0);
            m.Batch("Garage walls");

            Concrete();
            Panelling(new(15,0,half),180,13.2f,-2.2f,2.2f);
            Panelling(new(15,0,-half),0,13.2f,-2.2f,2.2f);
            Panelling(new(x1,0,0),270,13.2f,-2.2f,2.2f);
            Panelling(new(x0,0,5.3f),90,2.6f);
            Panelling(new(x0,0,-5.3f),90,2.6f);
            Mains(new(x0,0,5.42f));
            Unlit(m.Batch("Garage panelling"));

            Roofwork();
            ShutterDrum();
            Unlit(m.Batch("Garage roof steel"));
            StripLights();

            m.Crate(new(20.6f,.052f,-4),new(1,.948f,1),0);
            m.Crate(new(19.4f,.052f,-4.4f),new(1,.948f,1),1);
            m.Crate(new(20.4f,1,-4.2f),Vector3.one,2);
            // Stencilled by someone who thinks inspectors only read the front.
            const int ink = 0x33261E;
            m.Write("KALE",new(19.8965f,1.52f,-4.2f),Vector3.back,Vector3.up,.2f,ink,.2f);
            m.Write("VERY HEAVY KALE",new(19.8965f,1.31f,-4.2f),Vector3.back,Vector3.up,.07f,ink,.18f,0,.74f);
            Arrows(new(19.4f,.55f,-3.8965f),Vector3.left,ink);
            m.Write("THIS SIDE UP",new(19.4f,.31f,-3.8965f),Vector3.left,Vector3.up,.075f,ink,.18f,0,.72f);
            m.Batch("Garage crates");
        }

        static void Unlit(Transform detail) => detail.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

        void Arrows(Vector3 at, Vector3 right, int ink)
        {
            for (int s=-1;s<=1;s+=2)
            {
                var c = at + right*(.11f*s);
                var n = Vector3.Cross(Vector3.up,right);
                m.Panel(c-right*.024f-Vector3.up*.1f, c-right*.024f+Vector3.up*.02f, c+right*.024f+Vector3.up*.02f, c+right*.024f-Vector3.up*.1f, ink);
                m.Panel(c-right*.075f+Vector3.up*.02f, c-right*.002f+Vector3.up*.12f, c+right*.002f+Vector3.up*.12f, c+right*.075f+Vector3.up*.02f, ink);
            }
        }

        void Concrete()
        {
            const float cell = 2.2f;
            int[] tones = { Slab, 0x9C9083, 0xAA9E91 };
            for (int i=0;i<6;i++)
            for (int j=0;j<6;j++)
                m.Box(new(8.4f+cell*(i+.5f),.045f,-6.6f+cell*(j+.5f)),new(cell-.016f,.03f,cell-.016f),tones[(i*2+j*j+i*j)%3],.007f);
            // The sill under the shutter, with worn warning stripes.
            m.Box(new(8.2f,.045f,0),new(.392f,.03f,7.99f),0x7A746F,.006f);
            for (int i=-9;i<=9;i++)
                if ((i*i)%7 != 4) m.Box(new(8.505f,.0605f,i*.42f),new(.13f,.0018f,.2f),Hazard,0);
            // One parking bay. Nobody has ever owned a car.
            for (int s=-1;s<=1;s+=2)
            for (int i=0;i<6;i++)
                if (i!=4 || s<0) m.Box(new(10.05f+i*.96f,.0605f,s*2.7f),new(.8f,.0014f,.075f),0xD9B66B,0);
            // Oil under the bay, and where something was dragged out.
            void Oil(float x,float z,float w,float d,int seed)
            {
                m.Blot(new(x,.0612f,z),Vector3.right,Vector3.forward,w,d,0x8A7C69,seed);
                m.Blot(new(x+.04f,.0622f,z-.03f),Vector3.right,Vector3.forward,w*.62f,d*.6f,0x62574B,seed+3);
            }
            Oil(13.1f,-.62f,.95f,.7f,1);
            Oil(12.3f,.74f,.42f,.5f,4);
            Oil(17.9f,-2.35f,.6f,.46f,6);
            // The drain where four slabs meet.
            m.Box(new(15,.047f,0),new(.56f,.03f,.56f),Rivet,.006f);
            m.Box(new(15,.0555f,0),new(.46f,.016f,.46f),Night,0);
            for (int i=-3;i<=3;i++) m.Box(new(15+i*.062f,.058f,0),new(.026f,.012f,.46f),Zinc,.004f);
            Unlit(m.Batch("Garage floor"));
        }

        // Local +Z looks into the room from the face of the wall.
        void Panelling(Vector3 at, float yaw, float span, params float[] posts)
        {
            m.Space(at,yaw);
            m.Box(new(0,.62f,.001f),new(span,1.16f,.004f),Mortar,0);
            int[] fired = { Block, 0xAE6345, 0xBD7250, 0xA85D42 };
            const float rise = .243f, brick = .52f;
            for (int row=0;row<4;row++)
            {
                float y = .214f+rise*(row+.5f), shift = row%2*brick*.5f;
                for (float x=-span*.5f-shift;x<span*.5f-.02f;x+=brick)
                {
                    float a = Mathf.Max(x,-span*.5f), b = Mathf.Min(x+brick,span*.5f);
                    if (b-a < .05f) continue;
                    int tone = fired[Mathf.Abs(Mathf.RoundToInt((x+at.z)*7.3f)+row*3)%4];
                    m.Box(new((a+b)*.5f,y,.006f),new(b-a-.014f,rise-.014f,.013f),tone,.0045f);
                }
            }
            m.Box(new(0,.13f,.011f),new(span,.155f,.022f),Steel,.006f);
            m.Box(new(0,1.206f,.006f),new(span,.05f,.015f),Steel,.005f);
            // A faded stripe, painted before the money ran out.
            m.Box(new(0,1.37f,.003f),new(span,.09f,.006f),0xCB8650,0);
            m.Box(new(0,1.445f,.003f),new(span,.022f,.006f),0xCB8650,0);
            // Plaster that let go, with the brick showing.
            if (span > 4)
                foreach (float x in new[]{-4.35f,3.7f})
                {
                    float y = x<0?3.62f:2.86f;
                    m.Blot(new(x,y,.0015f),Vector3.left,Vector3.up,.95f,.62f,PlasterLight,(int)at.x);
                    m.Blot(new(x,y,.0028f),Vector3.left,Vector3.up,.78f,.46f,Mortar,(int)at.x);
                    for (int row=-1;row<=1;row++)
                    for (int k=0;k<(row==0?3:2);k++)
                        m.Box(new(x+(k-(row==0?1:.5f))*.215f,y+row*.108f,.004f),new(.2f,.094f,.006f),fired[(k+row+3)%4],.002f);
                }
            foreach (float x in posts) Post(x,.31f);
            if (span > 4) for (int s=-1;s<=1;s+=2) m.Box(new(s*(span*.5f-.05f),2.4f,.007f),new(.1f,4.68f,.014f),Steel,.004f);
            m.Space(Vector3.zero);

            void Post(float x,float wide)
            {
                m.Box(new(x,2.4f,.006f),new(wide,4.68f,.0155f),Steel,.004f);
                for (int s=-1;s<=1;s+=2)
                {
                    m.Box(new(x+s*(wide*.5f-.022f),2.4f,.0095f),new(.03f,4.68f,.0095f),Rivet,.003f);
                    foreach (float y in new[]{.42f,1.02f,2.1f,3.2f,4.3f,4.45f})
                        m.Oval(new(x+s*.078f,y,.009f),new(.017f,.017f,.0055f),Rivet,10);
                }
                m.Box(new(x,.16f,.013f),new(wide+.08f,.22f,.027f),Steel,.006f);
                m.Box(new(x,4.69f,.07f),new(wide+.1f,.15f,.14f),Steel,.012f);
            }
        }

        // Flush in the wall by the door switch, so that a picture can hang over it.
        void Mains(Vector3 at)
        {
            m.Space(at-new Vector3(.0038f,0,0),90);
            m.Box(new(0,1.86f,.005f),new(.56f,.8f,.013f),Rivet,.004f);
            m.Box(new(0,1.86f,.009f),new(.48f,.72f,.0125f),0x7C98A0,.004f);
            for (int s=-1;s<=1;s+=2) m.Box(new(.232f,1.86f+s*.25f,.011f),new(.03f,.09f,.012f),Night,.003f);
            m.Box(new(-.19f,1.86f,.0125f),new(.026f,.11f,.012f),Night,.004f);
            m.Panel(new(-.115f,1.9f,.0157f),new(.115f,1.9f,.0157f),new(.003f,2.1f,.0157f),new(-.003f,2.1f,.0157f),Hazard);
            m.Panel(new(-.02f,1.965f,.0164f),new(.024f,1.98f,.0164f),new(-.002f,2.055f,.0164f),new(-.018f,2.05f,.0164f),Night);
            m.Panel(new(-.004f,1.915f,.0168f),new(.004f,1.917f,.0168f),new(.022f,1.99f,.0168f),new(-.026f,1.975f,.0168f),Night);
            m.Write("MAINS",new(0,1.79f,.0158f),Vector3.left,Vector3.up,.065f,Night,.17f);
            m.Write("PROBABLY",new(0,1.69f,.0158f),Vector3.left,Vector3.up,.042f,Night,.15f);
            // Flat trunking up to where the wall is free, then round pipe along the top.
            m.Box(new(0,3.44f,.006f),new(.045f,2.36f,.0135f),Zinc,.004f);
            for (int i=0;i<4;i++) m.Box(new(0,2.55f+i*.6f,.007f),new(.085f,.03f,.0145f),Rivet,.003f);
            m.Box(new(0,4.68f,.05f),new(.15f,.15f,.1f),Rivet,.014f);
            m.Tube(Zinc,.019f,new(0,4.68f,.06f),new(-1.1f,4.68f,.06f),new(-1.13f,4.68f,.09f),new(-1.13f,4.68f,1.3f),new(-1.13f,4.68f,13.1f));
            m.Space(Vector3.zero);
            for (int i=0;i<7;i++)
                if (i!=2 && i!=4) m.Box(new(9.6f+i*1.9f,4.68f,6.565f),new(.035f,.075f,.07f),Rivet,.006f);
        }

        void Roofwork()
        {
            // Boards over two steel portals and three purlins.
            int[] boards = { 0x7C6654, 0x725D4D, 0x84705D };
            for (int i=0;i<16;i++)
                m.Box(new(15,4.985f,-6.6f+(i+.5f)*.825f),new(13.19f,.03f,.808f),boards[(i*i+i)%3],.006f);
            foreach (float z in new[]{-3.9f,0,3.9f})
            {
                m.Box(new(15,4.915f,z),new(13.2f,.11f,.1f),Steel,.01f);
                m.Box(new(15,4.865f,z),new(13.2f,.02f,.17f),Rivet,.005f);
            }
            foreach (float x in new[]{12.8f,17.2f})
            {
                m.Box(new(x,4.80f,0),new(.055f,.3f,13.2f),Steel,0);
                m.Box(new(x,4.655f,0),new(.27f,.035f,13.2f),Steel,.008f);
                m.Box(new(x,4.945f,0),new(.27f,.035f,13.2f),Steel,.008f);
                for (int k=-5;k<=5;k++)
                for (int s=-1;s<=1;s+=2)
                    m.Box(new(x+s*.075f,4.8f,k*1.2f),new(.1f,.27f,.018f),Rivet,.003f);
                // Corner plates, as on a real portal.
                for (int s=-1;s<=1;s+=2)
                    m.Box(new(x,4.69f,s*6.36f),new(.28f,.12f,.46f),Steel,.012f);
            }
        }

        void ShutterDrum()
        {
            // The part of the shutter that is rolled up, with its motor.
            var along = new Vector3(90,0,0);
            var coil = new (float,float)[28];
            for (int i=0;i<14;i++)
            {
                coil[i*2] = (-3.8f+i*.5429f+.015f,.31f-(i%2)*.0f);
                coil[i*2+1] = (-3.8f+(i+1)*.5429f-.015f,.31f);
            }
            m.Turn(0x506078,new(8.74f,4.5f,0),along,22,coil);
            for (int i=0;i<10;i++)
            {
                float a = i*36*Mathf.Deg2Rad;
                m.Box(new(8.74f+Mathf.Cos(a)*.305f,4.5f+Mathf.Sin(a)*.305f,0),new(.024f,.03f,7.58f),Night,.006f,new(0,0,i*36));
            }
            for (int s=-1;s<=1;s+=2)
            {
                m.Box(new(8.7f,4.5f,s*3.9f),new(.56f,.78f,.05f),Steel,.02f);
                m.Turn(Rivet,new(8.74f,4.5f,s*3.925f),new(90*s,0,0),18,(0,.1f),(.03f,.1f),(.045f,.07f),(.045f,.001f));
                m.Turn(Hazard,new(8.74f,4.5f,s*2.1f),along,22,(-.05f,.318f),(-.05f,.322f),(.05f,.322f),(.05f,.318f));
            }
            m.Box(new(8.72f,4.5f,4.08f),new(.34f,.34f,.24f),Hazard,.05f);
            m.Box(new(8.72f,4.35f,4.08f),new(.2f,.06f,.16f),Night,.02f);
        }

        void StripLights()
        {
            foreach (float x in new[]{10.7f,15,19.3f})
            for (int s=-1;s<=1;s+=2)
            {
                float z = s*2.75f;
                for (int e=-1;e<=1;e+=2) m.Tube(Night,.007f,new(x,4.97f,z+e*.55f),new(x,4.62f,z+e*.55f));
                m.Box(new(x,4.6f,z),new(.24f,.055f,1.56f),Zinc,.018f);
                m.Box(new(x,4.565f,z),new(.17f,.03f,1.5f),0xE9E4D6,.008f);
                for (int e=-1;e<=1;e+=2) m.Box(new(x,4.545f,z+e*.75f),new(.22f,.09f,.045f),Night,.014f);
                // The cage.
                for (int k=-2;k<=2;k++)
                    m.Tube(Night,.0055f,new(x-.115f,4.58f,z+k*.3f),new(x-.115f,4.515f,z+k*.3f),new(x-.06f,4.475f,z+k*.3f),
                        new(x+.06f,4.475f,z+k*.3f),new(x+.115f,4.515f,z+k*.3f),new(x+.115f,4.58f,z+k*.3f));
                foreach (float k in new[]{-.06f,.06f}) m.Tube(Night,.0055f,new(x+k,4.475f,z-.72f),new(x+k,4.475f,z+.72f));
            }
            Unlit(m.Batch("Garage lamp cages"));
            foreach (float x in new[]{10.7f,15,19.3f})
            for (int s=-1;s<=1;s+=2)
            for (int e=-1;e<=1;e+=2)
                m.Turn(0xFFF4DC,new(x+e*.045f,4.525f,s*2.75f),new(90,0,0),10,(-.72f,.001f),(-.72f,.02f),(.72f,.02f),(.72f,.001f));
            var tubes = m.Batch("Garage tubes",true);
            Unlit(tubes);
            tubes.GetComponent<MeshRenderer>().sharedMaterial.SetColor("_EmissionColor",new Color(1.5f,1.28f,.95f));
            // Their reach ends at the walls and the shutter, so no light falls on the street.
            foreach (float x in new[]{12.4f,18f})
            for (int s=-1;s<=1;s+=2)
                Glow(new(x,4.05f,s*2.75f),new Color(1,.89f,.74f),6.2f,9);
            Glow(new(15,4.6f,0),new Color(1,.9f,.76f),8.3f,24,150,LightShadows.None);
        }

        void Glow(Vector3 at, Color colour, float range, float power, float cone = 0, LightShadows shadows = LightShadows.Soft)
        {
            var go = new GameObject("Room light") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(model,false);
            go.transform.localPosition = at;
            var lamp = go.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = colour;
            lamp.range = range;
            lamp.intensity = power;
            lamp.shadows = LightShadows.None;
            if (cone == 0) return;
            // Straight down, wide. Its shadows cost a millisecond a frame where the room is full of things, and a crowded
            // room is grounded by the ambient shading already, so only the front desk of the jail asks for them.
            lamp.type = LightType.Spot;
            lamp.spotAngle = cone;
            lamp.innerSpotAngle = cone * .55f;
            lamp.shadows = shadows;
            lamp.shadowStrength = .75f;
            go.transform.localRotation = Quaternion.Euler(90, 0, 0);
        }
    }
}
