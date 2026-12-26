using UnityEngine;
using UnityEngine.Rendering;

namespace ProteinUnderground.World
{
    // The roof, the pillars and the barrier of the checkpoint. The solid blocks in the scene stay where they were.
    public sealed partial class Outskirts
    {
        static readonly string[] k_GateBlocks = { "Canopy", "CanopyPillar_W", "CanopyPillar_E", "BarrierArm", "BarrierPost" };

        void Gate()
        {
            var old = transform.Find("Checkpoint");
            if (old)
                foreach (var name in k_GateBlocks)
                    if (old.Find(name) is { } block && block.TryGetComponent<MeshRenderer>(out var drawn)) HidePlaceholder(drawn);

            const int green = 0x4A8A5B, dark = 0x2C5C47, gold = 0xE0AC45, plank = 0xD9C79B, plankDark = 0xC6B283, iron = 0x3A464B;
            m.Space(new(0,0,-64));
            // Boarded underneath, with beams across and a trimmed edge.
            m.Box(new(0,5.28f,0),new(13.9f,.16f,4.9f),0x8D7C57,0);
            for (int i=0;i<16;i++) m.Box(new(0,5.19f,-2.3f+i*.3067f),new(13.8f,.03f,.292f),i%3==1?plankDark:plank,.006f);
            for (int i=-3;i<=3;i++) m.Box(new(i*2.1f,5.12f,0),new(.18f,.16f,4.86f),dark,.02f);
            foreach (int s in new[]{-1,1})
            {
                m.Box(new(0,5.2f,s*2.52f),new(14.1f,.38f,.12f),green,.025f);
                m.Box(new(s*7.02f,5.2f,0),new(.12f,.38f,5.1f),green,.025f);
                m.Box(new(0,5.045f,s*2.57f),new(14.2f,.06f,.08f),gold,.015f);
                m.Box(new(s*7.07f,5.045f,0),new(.08f,.06f,5.18f),gold,.015f);
                // Small leaves hang along the edge, all alike, as leaves should.
                for (int i=0;i<24;i++)
                    m.Oval(new(-6.67f+i*.58f,4.985f,s*2.57f),new(.13f,.09f,.022f),i%2==0?green:dark,10);
            }
            // Pillars: a foot, a shaft with a panel, a capital and two brackets.
            foreach (int s in new[]{-1,1})
            {
                var at = new Vector3(s*6.7f,0,-2.2f);
                m.Box(at+new Vector3(0,.16f,0),new(.62f,.34f,.62f),0x9A8F7D,.03f);
                m.Box(at+new Vector3(0,.38f,0),new(.52f,.12f,.52f),dark,.025f);
                m.Box(at+new Vector3(0,2.62f,0),new(.38f,4.6f,.38f),green,.035f);
                foreach (int f in new[]{-1,1})
                {
                    m.Box(at+new Vector3(0,2.5f,f*.186f),new(.22f,3.5f,.02f),0x5FA070,.008f);
                    m.Box(at+new Vector3(f*.186f,2.5f,0),new(.02f,3.5f,.22f),0x5FA070,.008f);
                }
                foreach (float y in new[]{.55f,4.42f}) m.Box(at+new Vector3(0,y,0),new(.45f,.08f,.45f),gold,.02f);
                m.Box(at+new Vector3(0,4.88f,0),new(.54f,.16f,.54f),dark,.03f);
                m.Tube(dark,.045f,at+new Vector3(-s*.18f,4.1f,0),at+new Vector3(-s*.42f,4.5f,0),at+new Vector3(-s*.95f,5.0f,0));
                m.Tube(dark,.045f,at+new Vector3(0,4.1f,.18f),at+new Vector3(0,4.5f,.42f),at+new Vector3(0,5.0f,.95f));
                // Hazard paint at bumper height. People drive like they eat: slowly, but without looking.
                for (int k=0;k<4;k++) m.Box(at+new Vector3(0,.74f+k*.15f,0),new(.396f,.078f,.396f),k%2==0?0xF2E7CB:0xC0392F,.012f);
            }
            // Lamps in the roof.
            foreach (float x in new[]{-3.15f,0,3.15f})
            {
                m.Turn(iron,new(x,5.045f,.6f),default,20,(-.075f,.21f),(-.06f,.25f),(.02f,.25f),(.04f,.2f));
                for (int k=0;k<2;k++) m.Tube(iron,.009f,new(x-.2f,4.965f,.6f),new(x,4.9f,.6f),new(x+.2f,4.965f,.6f));
                m.Tube(iron,.009f,new(x,4.965f,.4f),new(x,4.9f,.6f),new(x,4.965f,.8f));
            }

            // The barrier. Its motor was sent back for being too strong, so it stays down and people go round.
            var hinge = new Vector3(-3.74f,1.1f,-1);
            m.Box(new(hinge.x,.05f,-1),new(.56f,.1f,.62f),0x9A8F7D,.02f);
            m.Box(new(hinge.x,.5f,-1.17f),new(.36f,.82f,.24f),dark,.03f);
            m.Box(new(hinge.x,.93f,-1.17f),new(.4f,.06f,.28f),gold,.015f);
            foreach (float z in new[]{-1.17f,-.83f}) m.Box(new(hinge.x,.62f,z),new(.24f,1.14f,.08f),0x36705A,.025f);
            m.Turn(gold,new(hinge.x,hinge.y,-1.25f),new(90,0,0),20,(0,.001f),(0,.1f),(.035f,.1f),(.05f,.085f),(.45f,.085f),(.465f,.1f),(.5f,.1f),(.5f,.001f));
            m.Oval(new(hinge.x,hinge.y,-1.256f),new(.035f,.035f,.02f),iron,6);
            m.Box(new(hinge.x,.52f,-1.293f),new(.24f,.3f,.012f),0xF2E7CB,.006f);
            m.Write("STOP",new(hinge.x,.58f,-1.3005f),Vector3.right,Vector3.up,.075f,0xC0392F,.21f,0,.21f);
            m.Write("AND REFLECT",new(hinge.x,.47f,-1.3005f),Vector3.right,Vector3.up,.032f,dark,.18f,0,.21f);
            // Tapered arm in ten bands, reflectors, and a stop at the end to rest on.
            const float a = -3.98f, b = 1.25f;
            for (int i=0;i<10;i++)
            {
                float x0 = Mathf.Lerp(a,b,i/10f), x1 = Mathf.Lerp(a,b,(i+1)/10f), t = (i+.5f)/10;
                m.Box(new((x0+x1)*.5f,1.1f,-1),new(x1-x0,Mathf.Lerp(.2f,.13f,t),Mathf.Lerp(.11f,.08f,t)),i%2==0?0xC8372C:0xF4ECD8,.012f);
                if (i>0&&i%2==1) foreach (int f in new[]{-1,1}) m.Oval(new((x0+x1)*.5f,1.1f,-1+f*Mathf.Lerp(.058f,.043f,t)),new(.04f,.04f,.012f),gold,14);
            }
            m.Oval(new(b,1.1f,-1),new(.035f,.075f,.055f),0xC8372C,14);
            m.Box(new(-3.9f,.83f,-1),new(.13f,.36f,.13f),iron,.02f); // the counterweight hangs under the short end
            m.Box(new(-3.9f,.83f,-1),new(.136f,.05f,.136f),gold,.01f);
            // Little skirt under the arm, so that nobody crawls through with a tub.
            for (int i=0;i<7;i++)
            {
                float x = -2.95f+i*.58f;
                m.Tube(iron,.009f,new(x,1.03f,-1),new(x,.62f,-1));
            }
            m.Tube(iron,.011f,new(-2.95f,.62f,-1),new(.53f,.62f,-1));
            m.Box(new(1.12f,.03f,-1),new(.26f,.06f,.3f),0x9A8F7D,.015f);
            m.Box(new(1.12f,.52f,-1),new(.075f,.98f,.075f),iron,.015f);
            foreach (int f in new[]{-1,1}) m.Box(new(1.12f,1.08f,-1+f*.075f),new(.075f,.2f,.03f),iron,.008f);
            m.Box(new(1.12f,1.0f,-1),new(.075f,.03f,.17f),iron,.006f);
            m.Batch("Checkpoint • roof and barrier");
            m.Space(new(0,0,-64));
            foreach (float x in new[]{-3.15f,0,3.15f}) m.Turn(0xFFF1C9,new(x,5.045f,.6f),default,20,(-.105f,.001f),(-.1f,.1f),(-.08f,.18f),(-.066f,.21f));
            var lamps = m.Batch("Checkpoint • lamps",true);
            var shine = lamps.GetComponent<MeshRenderer>();
            shine.shadowCastingMode = ShadowCastingMode.Off;
            shine.sharedMaterial.SetColor("_EmissionColor",new Color(.9f,.72f,.42f));
        }
    }
}
