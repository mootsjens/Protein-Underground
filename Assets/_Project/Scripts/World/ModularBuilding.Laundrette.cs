using ProteinUnderground.Economy;
using UnityEngine;

namespace ProteinUnderground.World
{
    // Suds & Duds, the laundrette on the corner of Main Street and South Street (0.1.31). Wanda washes the crew's dirty cash into
    // clean NutriPay money for a cut. The room sits behind the middle bay of the front elevation, like the commercial premises.
    public sealed partial class ModularBuilding
    {
        public const string LaundretteName = "Suds & Duds";
        /// <summary>Washing machines in the laundrette; keep the same as the laundry director's count.</summary>
        public const int LaundretteMachines = 4;
        const float LaundretteHalf = 5f, LaundretteDepth = 12f;
        const int Mint = 0xBFE6DC, Tile = 0x5FB3A8, Enamel = 0xF4F1EA, Chrome = 0xA7B2B8, Porthole = 0x2D4E66, Bubble = 0xDFF4F6;

        /// <summary>Where Wanda stands behind her counter, in the building's local space (facing +Z, the street).</summary>
        public Vector3 LaundretteCounter => new(0, 0, depth/2 - LaundretteDepth + .75f);

        static Material solidText;
        /// <summary>The font's own material draws through walls; this one, as on the town's other signs, doesn't.</summary>
        internal static Material SolidText(Font font)
        {
            if (solidText) return solidText;
            var shader = Shader.Find("ProteinUnderground/WorldText");
            if (!shader) return font.material;
            return solidText = new Material(shader)
                { name = "Solid lettering", mainTexture = font.material.mainTexture, hideFlags = HideFlags.HideAndDontSave };
        }

        void BuildLaundrette()
        {
            float front = depth/2, h = LaundretteHalf, d = LaundretteDepth;
            var origin = new Vector3(0,0,front);
            void Block(Vector3 centre, Vector3 size)
            {
                var hit = model.gameObject.AddComponent<BoxCollider>();
                hit.center = origin + centre;
                hit.size = size;
            }
            Transform Child(string title, Vector3 pos, float yaw = 0)
            {
                var child = new GameObject(title) { hideFlags = HideFlags.DontSave }.transform;
                child.SetParent(model,false);
                child.localPosition = origin + pos;
                child.localRotation = Quaternion.Euler(0,yaw,0);
                return child;
            }

            // The rest of the block stays solid, upper storeys included.
            Block(new(0,height/2,-(depth+d)/2),new(width,height,depth-d));
            Block(new(0,(height+3.4f)/2,-d/2),new(2*h,height-3.4f,d));
            Block(new(0,3.025f,-.13f),new(2.8f,.75f,.26f));
            for (int s=-1; s<=1; s+=2)
            {
                Block(new(s*(width/2+h)/2,height/2,-d/2),new(width/2-h,height,d));
                Block(new(s*(h+1.4f)/2,1.7f,-.13f),new(h-1.4f,3.4f,.26f));
            }

            // Drums first: each one is its own mesh so it can spin while a wash is in.
            var drums = new Transform[LaundretteMachines];
            for (int i=0; i<LaundretteMachines; i++)
            {
                m.Space(Vector3.zero);
                m.Oval(Vector3.zero,new(.22f,.22f,.02f),Porthole,18);
                m.Box(new(0,0,.03f),new(.36f,.05f,.02f),Bubble,0);
                // Banknotes in the suds.
                m.Box(new(.09f,.08f,.035f),new(.12f,.06f,.01f),0x6FBF5A,0,new(0,0,25));
                m.Box(new(-.1f,-.07f,.035f),new(.12f,.06f,.01f),0x6FBF5A,0,new(0,0,-40));
                m.Oval(new(-.05f,.1f,.035f),new(.05f,.05f,.012f),Bubble,8);
                drums[i] = m.Batch($"Drum {i+1}");
            }

            m.Space(origin);
            // Floor tiles, mint walls, a low ceiling and strip lights.
            m.Box(new(0,.01f,-d/2),new(2*h,.02f,d),Enamel,0);
            for (int x=0; x<10; x++)
                for (int z=0; z<12; z++)
                    if ((x+z)%2==0)
                        m.Box(new(-h+.5f+x,.025f,-.5f-z),new(1,.012f,1),Tile,0);
            m.Box(new(0,3.47f,-d/2),new(2*h,.14f,d),Cream,0);
            m.Box(new(0,1.7f,-d),new(2*h,3.4f,.18f),Mint,0);
            for (int s=-1; s<=1; s+=2)
            {
                m.Box(new(s*h,1.7f,-d/2),new(.18f,3.4f,d),Mint,0);
                m.Box(new(s*(h-.1f),1.1f,-d/2),new(.08f,.08f,d),Tile,0);
            }
            for (float z=2; z<d; z+=4)
            {
                m.Box(new(0,3.36f,-z),new(2.4f,.08f,.2f),Bubble);
                var light = Child("Strip light",new(0,3.1f,-z)).gameObject.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(.85f,.97f,1f);
                light.range = 8;
                light.intensity = 3;
                light.shadows = LightShadows.None;
            }

            // Washing machines along the east wall, doors facing the room.
            for (int i=0; i<LaundretteMachines; i++)
            {
                var at = new Vector3(h-.5f,0,-3.4f-i*1.1f);
                m.Space(origin+at,-90);
                m.Box(new(0,.5f,0),new(.94f,1,.8f),Enamel);
                m.Box(new(0,1.04f,-.02f),new(.96f,.08f,.84f),Chrome);
                m.Box(new(0,.93f,.37f),new(.86f,.12f,.08f),Chrome,0);
                m.Oval(new(.3f,.93f,.41f),new(.04f,.04f,.02f),Clay,8);
                m.Oval(new(0,.52f,.405f),new(.31f,.31f,.03f),Chrome,20);
                m.Box(new(0,.06f,.38f),new(.8f,.08f,.06f),Chrome,0);
                var washer = Child($"Washer {i+1}",at+new Vector3(0,.5f,0),-90);
                var hit = washer.gameObject.AddComponent<BoxCollider>();
                hit.size = new(.94f,1,.8f);
                drums[i].SetParent(washer,false);
                drums[i].localPosition = new(0,.02f,.43f);
                drums[i].localRotation = Quaternion.identity;
                washer.gameObject.AddComponent<WashingMachine>().Configure(i,drums[i]);
                Lettering(washer,$"{i+1}",new(0,.43f,.42f),.03f).color = new Color(.18f,.3f,.4f).linear;
            }

            // Stacked dryers and a row of plastic chairs on the west wall, a folding table down the middle.
            m.Space(origin);
            for (int i=0; i<3; i++)
            {
                float z = -6.2f-i*1.05f;
                for (int level=0; level<2; level++)
                {
                    m.Box(new(-h+.45f,.47f+level*.95f,z),new(.78f,.92f,.98f),Enamel);
                    m.Oval(new(-h+.85f,.5f+level*.95f,z),new(.02f,.27f,.27f),Porthole,16);
                }
            }
            Block(new(-h+.45f,.95f,-7.25f),new(.8f,1.9f,3.2f));
            for (int i=0; i<4; i++)
            {
                float z = -1.9f-i*.85f;
                m.Box(new(-h+.4f,.45f,z),new(.5f,.06f,.5f),0xF2A93B,.03f);
                m.Box(new(-h+.18f,.75f,z),new(.06f,.55f,.5f),0xF2A93B,.03f);
                for (int s=-1; s<=1; s+=2)
                    m.Box(new(-h+.4f,.22f,z+s*.2f),new(.42f,.04f,.04f),Chrome,0);
            }
            m.Box(new(0,.82f,-6),new(1.2f,.06f,3.2f),Enamel);
            for (int s=-1; s<=1; s+=2)
                for (int t=-1; t<=1; t+=2)
                    m.Box(new(s*.52f,.4f,-6+t*1.45f),new(.05f,.8f,.05f),Chrome,0);
            m.Box(new(.25f,.9f,-5.4f),new(.5f,.1f,.4f),0xE4574A,.02f);
            m.Box(new(-.2f,.88f,-6.7f),new(.42f,.06f,.36f),0x7FA6D9,.02f);
            Block(new(0,.45f,-6),new(1.2f,.9f,3.2f));

            // Wanda's counter at the back, with the NutriPay terminal that never questions a deposit.
            m.Box(new(0,.52f,-d+1.6f),new(3.4f,1.04f,.7f),Tile);
            m.Box(new(0,1.07f,-d+1.6f),new(3.55f,.07f,.82f),Enamel);
            m.Box(new(.9f,1.2f,-d+1.6f),new(.28f,.2f,.2f),Iron);
            m.Box(new(.9f,1.27f,-d+1.52f),new(.22f,.1f,.02f),Sky,0);
            m.Box(new(-1,1.17f,-d+1.6f),new(.6f,.12f,.5f),0xD07BAE);
            Block(new(0,.55f,-d+1.6f),new(3.5f,1.1f,.8f));
            // Cream boards for the signs on the back wall.
            m.Box(new(-2.9f,2.5f,-d+.115f),new(2.95f,.56f,.05f),Cream,.01f);
            m.Box(new(2.9f,2.5f,-d+.115f),new(2.2f,.56f,.05f),Cream,.01f);
            m.Box(new(0,2.05f,-d+.115f),new(1.9f,.5f,.05f),Cream,.01f);
            // The fascia over the door.
            m.Box(new(0,3.04f,.18f),new(7.12f,.76f,.39f),Tile,.07f);
            m.Box(new(0,2.69f,.36f),new(7.24f,.076f,.55f),Enamel);
            m.Batch("Laundrette");

            Lettering(model,"SUDS & DUDS LAUNDRETTE",origin+new Vector3(0,3.05f,.39f),.06f);
            // The text shader takes linear colours; without the conversion dark ink comes out pale.
            var ink = new Color(.12f,.32f,.34f).linear;
            Lettering(model,"NO CASH. CASH IS UNHYGIENIC.\nby order of the Cashless Wellness Act",origin+new Vector3(-2.9f,2.5f,-d+.15f),.022f).color = ink;
            Lettering(model,"CLEAN CLOTHES.\nCLEAN CONSCIENCE.",origin+new Vector3(2.9f,2.5f,-d+.15f),.026f).color = ink;
            Lettering(model,"WASH $4  ·  DRY $2\nNO QUESTIONS: FREE",origin+new Vector3(0,2.05f,-d+.15f),.022f).color = new Color(.62f,.2f,.42f).linear;
            foreach (var label in model.GetComponentsInChildren<TextMesh>(true))
                label.GetComponent<MeshRenderer>().sharedMaterial = SolidText(label.font);
            var pin = Child("Street entrance",new(0,0,.7f)).gameObject.AddComponent<UI.MapPin>();
            pin.SetLabel("SUDS & DUDS LAUNDRETTE", new Color(.55f,.93f,.98f));
        }
    }
}
