using UnityEngine;

namespace ProteinUnderground.World
{
    // Fridge, blender corner and crate gym.
    public sealed partial class HideoutPiece
    {
        void Fridge()
        {
            const int enamel = Mint, shade = 0x9CC5B4, inside = 0x33454A;
            for (int x=-1;x<=1;x+=2)
            for (int z=-1;z<=1;z+=2)
                m.Turn(Ink,new(x*.43f,0,z*.29f-.03f),default,14,(.0f,.05f),(.075f,.05f),(.09f,.035f),(.15f,.035f));
            m.Box(new(0,1.06f,-.055f),new(1.08f,1.86f,.77f),enamel,.1f);
            m.Box(new(0,.175f,.3f),new(.94f,.1f,.1f),inside,.012f);
            for (int i=-4;i<=4;i++) m.Box(new(i*.096f,.175f,.352f),new(.055f,.05f,.012f),SteelDark,.005f);
            // Rubber seal, then two padded doors.
            m.Box(new(0,.8f,.337f),new(1.02f,1.09f,.045f),inside,.012f);
            m.Box(new(0,1.66f,.337f),new(1.02f,.52f,.045f),inside,.012f);
            m.Box(new(0,.8f,.4f),new(1.07f,1.13f,.1f),enamel,.045f);
            m.Box(new(0,1.665f,.4f),new(1.07f,.555f,.1f),enamel,.045f);
            m.Box(new(0,.33f,.4505f),new(.93f,.014f,.008f),shade,.003f);
            m.Box(new(0,.365f,.4505f),new(.93f,.014f,.008f),shade,.003f);
            Pull(.86f,1.27f);
            Pull(1.47f,1.73f);
            foreach (float y in new[]{.3f,1.33f,1.425f,1.88f})
            {
                m.Turn(Chrome,new(-.515f,y-.04f,.425f),default,12,(0,.001f),(0,.022f),(.08f,.022f),(.08f,.001f));
                m.Box(new(-.52f,y,.37f),new(.03f,.07f,.1f),Steel,.008f);
            }
            // Badge.
            m.Box(new(-.27f,1.18f,.453f),new(.33f,.085f,.012f),Chrome,.005f);
            m.Box(new(-.27f,1.18f,.459f),new(.305f,.062f,.006f),Cherry,.003f);
            Front("KOLD-ISH",-.27f,1.18f,.4627f,.034f,Cream,.16f);
            // The note. The tape is doing its best.
            m.Box(new(-.06f,1.68f,.4525f),new(.53f,.24f,.005f),Paper,.002f,new(0,0,2));
            Front("DEFINITELY",-.057f,1.733f,.4556f,.066f,0x2E5D34,.18f,.55f,.46f);
            Front("JUST TOFU",-.063f,1.636f,.4556f,.066f,0x2E5D34,.18f,.55f,.42f);
            m.Box(new(.17f,1.797f,.4562f),new(.13f,.034f,.002f),0xE9D28F,0,new(0,0,28));
            m.Box(new(-.285f,1.785f,.4562f),new(.13f,.034f,.002f),0xE9D28F,0,new(0,0,-34));
            // A shopping list, held by a dumbbell, and a carrot for when the Ministry visits.
            m.Box(new(-.27f,.91f,.4525f),new(.2f,.27f,.005f),0xFFFBEA,.002f,new(0,0,-4));
            for (int i=0;i<4;i++)
            {
                Front(i==3?"TOFU?":"KALE",-.265f-i*.002f,.955f-i*.052f,.4556f,.027f,0x3D4B66,.15f,.6f);
                if (i==1) m.Box(new(-.268f,.955f-i*.052f,.4562f),new(.1f,.005f,.001f),Coral,0,new(0,0,6));
            }
            m.Turn(Ink,new(-.27f,1.03f,.466f),new(0,0,90),10,(-.05f,.006f),(.05f,.006f));
            for (int s=-1;s<=1;s+=2)
            {
                m.Turn(Coral,new(-.27f+s*.041f,1.03f,.466f),new(0,0,90),14,(-.009f,.001f),(-.009f,.024f),(.009f,.024f),(.009f,.001f));
                m.Turn(Ink,new(-.27f+s*.058f,1.03f,.466f),new(0,0,90),14,(-.006f,.001f),(-.006f,.017f),(.006f,.017f),(.006f,.001f));
            }
            m.Turn(0xEE7F32,new(.02f,1.02f,.46f),new(0,0,158),12,(-.05f,.012f),(-.045f,.02f),(0,.015f),(.06f,.002f));
            for (int k=-1;k<=1;k++) m.Tube(Leaf,.005f,new(.002f,1.066f,.46f),new(-.012f+k*.02f,1.11f,.462f));
            m.Oval(new(.13f,.62f,.455f),new(.026f,.026f,.012f),Gold,14);
            m.Oval(new(-.02f,.55f,.455f),new(.022f,.022f,.012f),Teal,14);
            m.Batch("Fridge");

            void Pull(float low,float high)
            {
                const float x = .43f;
                foreach (float y in new[]{low,high}) m.Turn(Steel,new(x,y,.44f),new(90,0,0),14,(0,.032f),(.014f,.03f),(.02f,.02f),(.05f,.018f));
                m.Tube(Chrome,.021f,new(x,low-.03f,.488f),new(x,low+.02f,.503f),new(x,(low+high)*.5f,.512f),new(x,high-.02f,.503f),new(x,high+.03f,.488f));
                foreach (float y in new[]{low-.03f,high+.03f}) m.Oval(new(x,y,.488f),new(.023f,.02f,.023f),Chrome,12);
            }
        }

        // Positions are Powder.BlenderLayout: the blending view puts its own milk, powder and scoops on this table.
        void Blender()
        {
            const float top = Powder.BlenderLayout.TableHeight;
            var jug = Powder.BlenderLayout.JugBase;
            var tray = Powder.BlenderLayout.Tray;
            // A second-hand canteen table.
            m.Box(new(.08f,top-.017f,0),new(1.4f,.034f,.66f),0xAEBBC0,.012f);
            m.Box(new(.08f,top-.065f,0),new(1.33f,.07f,.58f),SteelDark,.01f);
            for (int s=-1;s<=1;s+=2)
            for (int e=-1;e<=1;e+=2)
            {
                m.Turn(Night,new(.08f+s*.64f,0,e*.28f),default,12,(0,.032f),(.09f,.032f),(.1f,.022f),(top-.05f,.022f));
                m.Turn(Coral,new(.08f+s*.64f,.1f,e*.28f),default,12,(0,.024f),(.03f,.024f));
            }
            m.Box(new(.08f,.279f,0),new(1.32f,.026f,.6f),0x92A1A8,.01f);
            for (int e=-1;e<=1;e+=2) m.Box(new(.08f,.303f,e*.292f),new(1.3f,.03f,.012f),SteelDark,.004f);
            for (int s=-1;s<=1;s+=2) m.Tube(Night,.011f,new(.08f+s*.62f,.31f,-.285f),new(.08f-s*.62f,.79f,-.285f));
            // Motor block, a little too powerful for this table.
            m.Box(new(jug.x,top+.022f,0),new(.4f,.04f,.37f),Ink,.014f);
            m.Box(new(jug.x,top+.1f,0),new(.36f,.16f,.33f),0xC23B2E,.045f);
            m.Turn(Steel,new(jug.x,top+.17f,0),default,24,(0,.15f),(.012f,.145f),(.02f,.128f),(.03f,.125f),(.03f,.001f));
            m.Box(new(jug.x,top+.1f,.1665f),new(.33f,.135f,.012f),Ink,.005f);
            Front("BLEND-O-MATIC",jug.x,top+.143f,.1733f,.026f,Gold,.19f,0,.29f);
            Front("NOT FOR",jug.x-.062f,top+.098f,.1733f,.017f,Cream,.16f);
            Front("SMOOTHIES",jug.x-.062f,top+.069f,.1733f,.017f,Cream,.16f);
            m.Turn(Chrome,new(jug.x+.115f,top+.075f,.171f),new(90,0,0),20,(0,.036f),(.006f,.036f),(.01f,.031f),(.01f,.001f));
            m.Turn(Coral,new(jug.x+.115f,top+.075f,.18f),new(90,0,0),20,(0,.026f),(.01f,.026f),(.016f,.02f),(.018f,.001f));
            for (int i=-2;i<=2;i++) for (int s=-1;s<=1;s+=2) m.Box(new(jug.x+s*.1795f,top+.1f,i*.04f),new(.006f,.07f,.014f),Ink,.002f);
            m.Tube(Ink,.008f,new(jug.x-.1f,top+.05f,-.16f),new(jug.x-.14f,top+.02f,-.24f),new(jug.x-.1f,top+.012f,-.3f),new(jug.x-.1f,top-.06f,-.335f),new(jug.x-.12f,.5f,-.32f));
            // Drying tray.
            m.Box(new(tray.x,top+.006f,tray.z),new(.34f,.012f,.26f),SteelDark,.004f);
            for (int s=-1;s<=1;s+=2)
            {
                m.Box(new(tray.x+s*.176f,top+.013f,tray.z),new(.014f,.026f,.29f),Chrome,.005f);
                m.Box(new(tray.x,top+.013f,tray.z+s*.138f),new(.36f,.026f,.014f),Chrome,.005f);
            }
            // Heat lamp from a chicken farm, on a bent arm.
            var foot = new Vector3(tray.x+.22f,top,-.22f);
            m.Turn(Ink,foot,default,20,(0,.06f),(.012f,.058f),(.022f,.03f),(.05f,.014f));
            m.Tube(Steel,.011f,foot+Vector3.up*.04f,foot+Vector3.up*.44f,foot+new Vector3(-.012f,.5f,.014f),foot+new Vector3(-.045f,.535f,.055f),foot+new Vector3(-.11f,.55f,.14f),new(tray.x,top+.53f,tray.z),new(tray.x,top+.5f,tray.z));
            m.Oval(foot+Vector3.up*.3f,new(.02f,.024f,.02f),Coral,12);
            m.Turn(Coral,new(tray.x,top+.385f,tray.z),default,26,(.0f,.098f),(-.006f,.104f),(0,.108f),(.03f,.098f),(.062f,.062f),(.08f,.034f),(.12f,.03f),(.126f,.022f),(.126f,.001f));
            m.Turn(Cream,new(tray.x,top+.385f,tray.z),default,26,(.055f,.03f),(.055f,.058f),(.026f,.09f),(0,.098f));
            // Tubs with a grip lid. The colour of the label is the flavour (see BlenderStation).
            for (int i=0;i<4;i++)
            {
                var at = new Vector3(-.35f+i*.28f,.293f,.1f);
                m.Turn(0x30343D,at,default,24,(0,.001f),(0,.088f),(.008f,.098f),(.205f,.098f),(.225f,.086f),(.25f,.086f));
                m.Turn(Coral,at,default,24,(.238f,.09f),(.238f,.101f),(.272f,.101f),(.28f,.094f),(.28f,.001f));
                for (int k=0;k<18;k++)
                {
                    float a = k*20*Mathf.Deg2Rad;
                    m.Box(at+new Vector3(Mathf.Sin(a)*.1015f,.255f,Mathf.Cos(a)*.1015f),new(.01f,.03f,.006f),Cherry,.002f,new(0,k*20,0));
                }
            }
            m.Batch("Blender table");

            for (int i=0;i<4;i++)
                m.Turn(0xFFFFFF,new(-.35f+i*.28f,.293f,.1f),default,24,(.055f,.098f),(.055f,.1015f),(.178f,.1015f),(.178f,.098f));
            var labels = m.Batch("Flavour labels");
            for (int i=0;i<4;i++)
            {
                float x = -.35f+i*.28f;
                Around(new[]{"WHEY","OATS","WHEY","ALSO"}[i],new(x,.427f,.1f),.1024f,.036f,Ink,.2f);
                Around(new[]{"OF LIFE","PROBABLY","TOO MUCH","WHEY"}[i],new(x,.383f,.1f),.1024f,.016f,Ink,.17f);
            }
            NoShadow(m.Batch("Tub print"));

            m.Turn(0xFFC766,new(tray.x,top+.385f,tray.z),default,18,(-.022f,.001f),(-.02f,.022f),(-.004f,.045f),(.016f,.048f),(.036f,.034f),(.05f,.02f));
            Glowing("Heat lamp",new(1.7f,.85f,.25f));

            // The jug shakes with the motor, so it is a part of its own.
            m.Turn(Ink,jug,default,28,(0,.1f),(0,.128f),(.018f,.13f),(.03f,.122f),(.03f,.113f));
            m.Turn(Chrome,jug,default,28,(.03f,.113f),(.03f,.12f),(.038f,.12f),(.038f,.113f));
            m.Turn(Steel,jug,default,14,(.004f,.04f),(.02f,.03f),(.034f,.014f),(.05f,.012f),(.055f,.001f));
            for (int k=0;k<4;k++) m.Box(jug+Quaternion.Euler(0,k*90,0)*new Vector3(.032f,.046f,0),new(.055f,.003f,.016f),Chrome,.001f,new(0,k*90,k%2==0?22:-18));
            m.Turn(Ink,jug,default,28,(.352f,.128f),(.352f,.1335f),(.362f,.1335f),(.362f,.128f));
            m.Tube(Ink,.0135f,jug+new Vector3(-.128f,.318f,0),jug+new Vector3(-.16f,.322f,0),jug+new Vector3(-.183f,.295f,0),jug+new Vector3(-.183f,.14f,0),jug+new Vector3(-.165f,.1f,0),jug+new Vector3(-.112f,.088f,0));
            for (int k=0;k<5;k++) m.Box(jug+new Vector3(.05f,.09f+k*.055f,.1075f+k*.0035f),new(k%2==0?.045f:.028f,.004f,.002f),Cream,0,new(0,24,0));
            var body = m.Batch("Blender jug");
            var vessel = MeshAt(body);
            vessel.Turn(0xFFFFFF,jug,default,28,(.036f,.111f),(.16f,.117f),(.355f,.131f));
            vessel.Turn(0xFFFFFF,jug,default,28,(.355f,.127f),(.16f,.113f),(.036f,.108f));
            var glass = vessel.Batch("Jug glass");
            vessel.Finish();
            NoShadow(glass);
            var old = transform.Find("Jug/Glass");
            if (old) glass.GetComponent<MeshRenderer>().sharedMaterial = old.GetComponent<MeshRenderer>().sharedMaterial;

            var cover = MeshAt(body);
            cover.Turn(Ink,jug,default,28,(.35f,.001f),(.35f,.12f),(.362f,.134f),(.376f,.134f),(.386f,.12f),(.39f,.052f));
            cover.Turn(Coral,jug,default,20,(.388f,.05f),(.41f,.05f),(.418f,.042f),(.418f,.001f));
            var lid = cover.Batch("Jug lid");
            cover.Finish();

            var pivot = new GameObject("Milk") { hideFlags = HideFlags.DontSave }.transform;
            pivot.SetParent(body,false);
            pivot.localPosition = jug;
            var mix = MeshAt(pivot);
            mix.Turn(0xF7F2E0,default,default,24,(.04f,.001f),(.04f,.105f),(.27f,.112f),(.262f,.09f),(.22f,.05f),(.17f,.014f),(.165f,.001f));
            for (int k=0;k<3;k++)
            {
                Vector3 Spiral(float a,float r,float y) => Quaternion.Euler(0,k*120+a,0)*new Vector3(r,y,0);
                mix.Tube(0xD9C9A2,.004f,Spiral(0,.1f,.266f),Spiral(35,.08f,.252f),Spiral(70,.058f,.23f),Spiral(110,.035f,.2f));
            }
            NoShadow(mix.Batch("Milk vortex"));
            mix.Finish();
            pivot.gameObject.SetActive(false);
            if (TryGetComponent<Powder.BlenderStation>(out var station))
                station.Dress(labels.GetComponent<MeshRenderer>(),body,pivot,lid.gameObject);
        }

        void Gym()
        {
            // Two banana crates and a plank. The padding was once a car seat.
            m.Crate(new(0,.052f,0),new(.56f,.33f,1.54f),3,3,false);
            m.Box(new(0,.398f,0),new(.44f,.035f,1.545f),0x9A6535,.008f);
            for (int e=-1;e<=1;e+=2)
            for (int s=-1;s<=1;s+=2) m.Nail(new(s*.17f,.416f,e*.735f),Vector3.up,.014f,Night);
            m.Box(new(0,.458f,-.24f),new(.36f,.085f,1.0f),Coral,.034f);
            m.Box(new(0,.458f,.52f),new(.36f,.085f,.46f),Coral,.034f);
            m.Box(new(0,.458f,.278f),new(.33f,.05f,.05f),Cherry,.01f);
            foreach (float z in new[]{-.5f,.03f,.52f}) m.Turn(Cherry,new(0,.498f,z),default,12,(0,.02f),(.006f,.014f),(.008f,.001f));
            // Tape over the split, naturally.
            m.Box(new(.06f,.5005f,-.24f),new(.2f,.004f,.075f),0xB9BDBB,.0015f,new(0,24,0));
            m.Box(new(.07f,.5025f,-.23f),new(.19f,.004f,.07f),0xCDD0CC,.0015f,new(0,-19,0));
            for (int s=-1;s<=1;s+=2)
            {
                m.Crate(new(s*.75f,.052f,.55f),new(.44f,.845f,.44f),s+5,5,s>0);
                // Cradle on the crate.
                m.Box(new(s*.75f,.907f,.55f),new(.15f,.022f,.16f),SteelDark,.006f);
                for (int e=-1;e<=1;e+=2) m.Box(new(s*.75f,.945f,.55f+e*.045f),new(.09f,.075f,.018f),SteelDark,.006f,new(e*14,0,0));
            }
            m.Write("BANANAS",new(-.75f,.62f,.7755f),Vector3.left,Vector3.up,.055f,0x33261E,.18f,.3f,.27f);
            m.Write("NO REFUNDS",new(.2855f,.23f,0),Vector3.forward,Vector3.up,.07f,0x33261E,.18f,.3f);
            m.Write("NO REFUNDS",new(-.2855f,.23f,0),Vector3.back,Vector3.up,.07f,0x33261E,.18f,.3f);
            Barbell(new(0,.95f,.55f));
            m.Batch("Crate gym");
        }

        void Barbell(Vector3 at)
        {
            var along = new Vector3(0,0,-90);
            m.Turn(Steel,at,along,14,(-.93f,.0165f),(.93f,.0165f));
            foreach (float x in new[]{-.42f,.42f})
                m.Turn(SteelDark,at+Vector3.right*x,along,14,(-.13f,.0165f),(-.128f,.0185f),(.128f,.0185f),(.13f,.0165f));
            for (int s=-1;s<=1;s+=2)
            {
                var way = new Vector3(0,0,-90*s);
                m.Turn(Chrome,at,way,16,(.925f,.0165f),(.925f,.036f),(.945f,.036f),(.945f,.026f),(1.092f,.026f),(1.098f,.02f),(1.098f,.001f));
                // The big one: rim, hollow face, hub.
                m.Turn(Ink,at,way,32,(.95f,.03f),(.95f,.065f),(.956f,.07f),(.956f,.16f),(.948f,.17f),(.948f,.202f),(.954f,.21f),(.992f,.21f),(.998f,.202f),
                    (.998f,.17f),(.99f,.16f),(.99f,.07f),(.996f,.065f),(.996f,.03f));
                m.Turn(Coral,at,way,28,(1f,.03f),(1f,.142f),(1.006f,.15f),(1.032f,.15f),(1.038f,.142f),(1.038f,.115f),(1.031f,.107f),(1.031f,.055f),(1.036f,.05f),(1.036f,.026f));
                m.Turn(Gold,at,way,16,(1.04f,.026f),(1.04f,.043f),(1.064f,.043f),(1.064f,.026f));
                m.Turn(Ink,at+new Vector3(s*1.052f,.05f,0),default,10,(-.01f,.006f),(.012f,.006f),(.012f,.012f),(.024f,.012f),(.024f,.001f));
                foreach (float a in new[]{0f,60,120,180,240,300})
                {
                    var spoke = Quaternion.Euler(a,0,0)*Vector3.up*.115f;
                    m.Oval(at+new Vector3(s*.9905f,0,0)+spoke,new(.003f,.018f,.018f),SteelDark,10);
                }
            }
        }
    }
}
