using UnityEngine;
using UnityEngine.AI;
using ProteinUnderground.Gains;

namespace ProteinUnderground.World
{
    // Local +Z looks down the approach from Cross Street. Ron can turn independently of the yard.
    public sealed class RonsOffice : GeneratedModel
    {
        const int Plum = 0x352044, Grape = 0x663991, Violet = 0x9252BC, Gold = 0xFFB331;
        const int Butter = 0xFFDD76, Cream = 0xFFF3D6, Red = 0xDA4D39, Coral = 0xFF7D47;
        const int Rubber = 0x262539, Iron = 0x404154, Silver = 0xACBBC8, Tile = 0x676474;
        const int Wood = 0xA45536, Honey = 0xDA8650, Walnut = 0x633534, Teal = 0x246560;
        const int Green = 0x2B8469, Lime = 0xB7D34A;
        DayNightLighting clock;
        readonly Light[] yardLights = new Light[3];

        protected override string[] PlaceholderNames { get; } = new[]
            { "Bin", "BinLid", "Cooler", "CoolerLid", "PlasticChair" };

        protected override void Sculpt()
        {
            Pavement();
            Clubhouse();
            Marquee();
            Desk();
            Landmarks();
            BuildGym(model, m);
            Yard();
            Lamp("Counter light",new(0,2.36f,1.42f),4.8f,2.8f);
            yardLights[0] = Lamp("Marquee light",new(0,4.55f,3.4f),6.4f,9);
            yardLights[1] = Lamp("Bench lights",new(5.65f,2.7f,1.46f),5.3f,5);
            yardLights[2] = Lamp("Rack lights",new(-5.65f,2.7f,1.46f),5.3f,5);
            clock = FindAnyObjectByType<DayNightLighting>();
            SetLights(clock && clock.LampsOn);
        }

        Light Lamp(string label,Vector3 position,float range,float intensity)
        {
            var go = new GameObject(label) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(model,false);
            go.transform.localPosition = position;
            var lamp = go.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = range;
            lamp.intensity = intensity;
            lamp.color = new Color(1,.84f,.64f);
            return lamp;
        }

        void Update()
        {
            if (Application.isPlaying && clock && yardLights[0] && yardLights[0].enabled != clock.LampsOn)
                SetLights(clock.LampsOn);
        }

        void SetLights(bool lit)
        {
            foreach (var lamp in yardLights) lamp.enabled = lit;
        }

        // The original bin, chair, cooler and Ron keep their existing gameplay colliders.
        GameObject Solid(string label, Vector3 center, Vector3 size) => Solid(model, label, center, size);

        static GameObject Solid(Transform model, string label, Vector3 center, Vector3 size)
        {
            var go = new GameObject(label) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(model,false);
            go.transform.localPosition = center;
            go.AddComponent<BoxCollider>().size = size;
            if (!Application.isPlaying) return go;
            var nav = go.AddComponent<NavMeshObstacle>();
            nav.shape = NavMeshObstacleShape.Box;
            nav.size = size;
            nav.carving = true;
            return go;
        }

        void Pavement()
        {
            for (int x=-8;x<=8;x++)
            for (int z=-3;z<=4;z++)
            {
                int colour = Mathf.Abs(x)<=3 && z<=1 ? 0x493754 :
                    x>=4 && z<=2 ? Iron : (x*x+z*3)%5==0 ? 0x736D77 : Tile;
                m.Box(new(x,0,z),new(1,.045f,1),colour,.007f);
            }
            for (int s=-1;s<=1;s+=2)
            {
                m.Box(new(8.46f*s,.026f,.5f),new(.075f,.006f,7.95f),Gold,0);
                m.Box(new(5.15f*s,.026f,4.45f),new(6.65f,.006f,.08f),Gold,0);
                for (int i=0;i<6;i++)
                    m.Box(new(s*(2+i*.3f),.026f,4.14f),new(.15f,.006f,.38f),Gold,0,new(0,32*s,0));
                m.Box(new(s*1.36f,.026f,2.54f),new(.095f,.006f,2.8f),Cream,0);
                for (int i=0;i<3;i++)
                    m.Box(new(s*.40f,.026f,2.15f+.65f*i),new(.94f,.006f,.17f),i==0?Butter:Gold,0,new(0,-s*28,0));
            }
            m.Batch("Painted yard and entrance");
        }

        void Clubhouse()
        {
            // Ribbed steel back, warm timber lining and a striped fabric canopy.
            m.Box(new(0,1.62f,-2.26f),new(7.22f,3.24f,.32f),Plum,.08f);
            Solid("Office wall",new(0,1.62f,-2.19f),new(7.22f,3.24f,.52f));
            for (int i=-17;i<=17;i++)
            {
                m.Box(new(i*.2f,1.62f,-2.44f),new(.09f,3.18f,.08f),Grape);
                m.Box(new(i*.2f,1.61f,-2.07f),new(.196f,3.16f,.115f),i%4==0?0xA65E43:Wood,.014f);
            }
            for (int i=0;i<6;i++)
                m.Box(new(0,.14f+.18f*i,-1.98f),new(7.2f,.17f,.09f),i%2==0?Plum:0x442550);
            m.Box(new(0,1.15f,-1.95f),new(7.18f,.1f,.16f),Gold);
            m.Box(new(0,3.23f,-.77f),new(7.65f,.17f,3.74f),Plum,.06f,new(5,0,0));
            for (int i=-8;i<=8;i++)
            {
                var c = i%2==0 ? Grape : Violet;
                m.Box(new(i*.45f,3.34f,-.77f),new(.454f,.13f,3.78f),c,.055f,new(5,0,0));
                m.Box(new(i*.45f,3.06f,1.11f),new(.451f,.3f,.13f),c,.055f);
                m.Oval(new(i*.45f,2.94f,1.11f),new(.225f,.105f,.064f),c,16);
            }
            m.Box(new(0,3.22f,1.12f),new(7.8f,.11f,.17f),Gold);
            for (int s=-1;s<=1;s+=2)
            {
                for(int k=0;k<2;k++)
                {
                    float z = k==0?.82f:-2.09f;
                    float x = 3.49f*s;
                    m.Box(new(x,1.59f,z),new(.21f,3.18f,.21f),Plum);
                    m.Box(new(x,.28f,z),new(.33f,.54f,.33f),Grape,.06f);
                    foreach (float y in new[]{.54f,2.65f,2.78f})
                        m.Box(new(x,y,z),new(.255f,.075f,.255f),Gold);
                    if (k==0) Solid("Awning post",new(x,1.55f,z),new(.27f,3.1f,.27f));
                }
                m.Box(new(s*3.49f,2.73f,.48f),new(.13f,1,.16f),Grape,.04f,new(-43,0,0));
                m.Box(new(3.49f*s,3,-.6f),new(.22f,.18f,3.12f),Plum);
                m.Box(new(s*1.85f,3.09f,-.67f),new(1.63f,.12f,.42f),Cream,.05f,new(5,0,0));
            }
            // Central sunrise and two lightning bolts frame the man himself.
            m.Box(new(0,2,-1.96f),new(2.84f,2.19f,.13f),Plum,.06f);
            m.Oval(new(0,2.02f,-1.88f),new(.94f,.94f,.04f),Gold,40);
            for (int i=0;i<6;i++)
                m.Box(new(0,1.23f+i*.17f,-1.83f),new(2.32f,.14f-i*.018f,.025f),i<3?Grape:Red,0);
            foreach (int s in new[]{-1,1})
            {
                m.Box(new(s*1.39f,2,-1.85f),new(.06f,2.16f,.07f),Gold);
                m.Box(new(s*1.09f,2.29f,-1.8f),new(.13f,.6f,.05f),Cream,.02f,new(0,0,-s*29));
                m.Box(new(s*1.09f,2.04f,-1.8f),new(.4f,.12f,.05f),Cream);
                m.Box(new(s*1.09f,1.79f,-1.8f),new(.13f,.6f,.05f),Cream,.02f,new(0,0,-s*29));
            }
            m.Batch("Ron’s office · covered terrace");
        }

        void Marquee()
        {
            m.Space(new(0,3.98f,.63f));
            m.Box(Vector3.zero,new(6.5f,1.48f,.37f),Plum,.18f);
            m.Box(new(0,0,.15f),new(6.38f,1.37f,.16f),Gold,.075f);
            m.Box(new(0,0,.21f),new(6.23f,1.2f,.12f),Grape,.055f);
            foreach (int s in new[]{-1,1})
            {
                m.Box(new(s*3.73f,0,0),new(1.4f,.21f,.24f),Gold,.08f);
                for(int j=0;j<3;j++)
                    m.Box(new(s*(3.38f+.33f*j),0,0),new(.33f,1.75f-.42f*j,.52f),j==1?Violet:Plum,.13f);
            }
            // Raised, hand-lettered block capitals, read from local +Z.
            string[] letters = {
                "0008 0858 5855 5544 4404 4453 5351 5140 4000",
                "0050 2028 0858", "5848 4818 1807 0701 0110 1050 5054 5424",
                "0008 0858 5854 5404 2450", "0110 1040 4051 5157 5748 4818 1807 0701",
                "0008 0850 5058", "3826", "5818 1807 0705 0514 1444 4453 5351 5140 4000"
            };
            float[] starts = {0,7,14,24,31,38,44,49};
            for(int i=0;i<letters.Length;i++)
            foreach(var seg in letters[i].Split(' '))
            {
                Vector3 Point(int k) => new((27-starts[i]-(seg[k]-'0'))*.096f,(seg[k+1]-'4')*.102f,.34f);
                var a=Point(0); var b=Point(2); var d=b-a;
                m.Box((a+b)/2,new(d.magnitude+.124f,.154f,.19f),i<3?Butter:Cream,.043f,
                    new(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg));
            }
            m.Batch("Big Ron’s · barbell marquee");
        }

        void Desk()
        {
            // A pair of shelves for the cups and a cabinet of ledgers behind the desk.
            for(int s=-1;s<=1;s+=2)
            {
                float x=s*2.41f;
                m.Box(new(x,1.97f,-1.935f),new(1.78f,1.51f,.14f),Walnut);
                for(int row=0;row<3;row++)
                    m.Box(new(x,1.29f+.69f*row,-1.794f),new(1.88f,.08f,.48f),Honey);
                foreach(int edge in new[]{-1,1})
                    m.Box(new(x+.87f*edge,1.99f,-1.79f),new(.09f,1.42f,.41f),Honey);
                for(int i=-1;i<=1;i++)
                {
                    m.Space(new(x+i*.51f,2.02f,-1.73f));
                    Cup(i==0?Gold:i==s?Silver:Honey,i==0?1:.78f);
                }
                m.Space(Vector3.zero);
                for(int j=-4;j<=4;j++)
                {
                    int c = j%3==0?Teal:j%2==0?Red:Grape;
                    float h=.48f+(j*j%3)*.06f;
                    m.Box(new(x+.17f*j,1.33f+h/2,-1.72f),new(.16f,h,.31f),c,.017f);
                    m.Box(new(x+.17f*j,1.62f,-1.56f),new(.104f,.18f,.02f),Cream,.009f);
                    m.Oval(new(x+.17f*j,1.415f,-1.559f),Vector3.one*.029f,Gold);
                }
            }
            m.Space(new(-2.16f,0,-.58f));
            Solid("Loan desk",new(-2.16f,.48f,-.58f),new(2.02f,.96f,.91f));
            m.Box(new(0,.45f,0),new(1.88f,.85f,.78f),Walnut,.06f);
            for(int j=-6;j<=6;j++)
                m.Box(new(.14f*j,.47f,.39f),new(.134f,.75f,.085f),Wood,.02f);
            m.Box(new(0,.12f,0),new(1.97f,.14f,.88f),Plum);
            m.Box(new(0,.88f,0),new(2,.085f,.9f),Gold);
            m.Box(new(0,.965f,0),new(2.1f,.12f,.98f),Honey,.052f);
            m.Box(new(0,.49f,.452f),new(1.56f,.48f,.09f),Gold);
            m.Box(new(0,.49f,.486f),new(1.51f,.43f,.06f),Plum);
            m.Box(new(0,.49f,.53f),new(.97f,.06f,.04f),Butter);
            for(int s=-1;s<=1;s+=2)
            for(int j=0;j<2;j++)
                m.Box(new(s*(.3f+j*.09f),.49f,.54f),new(.075f,.31f-j*.1f,.06f),Butter);
            for(int s=-1;s<=1;s+=2)
            {
                var rot = new Vector3(0,0,-s*6);
                m.Box(new(.16f*s,1.06f,0),new(.32f,.075f,.42f),Teal,.018f,rot);
                m.Box(new(.16f*s,1.1f,0),new(.3f,.045f,.39f),Cream,.014f,rot);
                for(int j=-3;j<=3;j++)
                    m.Box(new(.16f*s,1.124f,.044f*j),new(.203f,.006f,.009f),Iron,0,rot);
            }
            m.Box(new(.42f,1.041f,.07f),new(.025f,.025f,.27f),Plum,.012f,new(0,24,0));
            // Chunky push-button telephone.
            m.Box(new(-.68f,1.112f,.04f),new(.43f,.17f,.36f),Red,.055f);
            for(int x=-1;x<=1;x++)
            for(int z=-1;z<=1;z++)
                m.Box(new(-.68f+x*.068f,1.204f,.087f+.058f*z),new(.055f,.025f,.046f),Cream,.01f);
            m.Box(new(-.68f,1.3f,-.067f),new(.45f,.09f,.109f),Plum);
            foreach(int s in new[]{-1,1})
                m.Box(new(-.68f+s*.18f,1.266f,-.067f),new(.13f,.15f,.16f),Plum,.05f);
            m.Space(new(-1.38f,1.025f,-.58f));
            Cup(Gold,1.16f);
            m.Batch("Trophy shelves and loan desk");
        }

        void Cup(int c,float k)
        {
            m.Box(new(0,.053f,0),new(.28f,.106f,.23f),Plum);
            m.Box(new(0,.055f,.117f),new(.17f,.052f,.016f),Gold);
            m.Profile(c,180,(.1f,.113f,.1f,0),(.14f,.046f,.046f,0),(.22f*k,.036f,.036f,0),
                (.27f*k,.114f,.114f,0),(.37f*k,.146f,.146f,0),(.5f*k,.16f,.16f,0),(.51f*k,.01f,.01f,0));
            foreach(int s in new[]{-1,1})
                m.Tube(c,.021f,new(.12f*s,.43f*k,0),new(.214f*s,.44f*k,0),new(.204f*s,.35f*k,0),new(.1f*s,.28f*k,0));
        }

        void Landmarks()
        {
            m.Space(new(-.2f,0,-.9f),-12);
            m.Box(new(0,.48f,0),new(.66f,.108f,.63f),Cream,.05f);
            m.Box(new(0,.55f,0),new(.62f,.11f,.58f),Grape,.051f);
            for(int i=-2;i<=2;i++)
                m.Box(new(i*.125f,.88f,-.3f),new(.094f,.81f,.085f),Cream,.04f,new(-8,0,0));
            m.Box(new(0,1.25f,-.35f),new(.71f,.18f,.13f),Cream,.06f);
            foreach(int s in new[]{-1,1})
            {
                m.Box(new(s*.33f,.74f,0),new(.095f,.084f,.65f),Cream);
                m.Box(new(s*.33f,.61f,.21f),new(.084f,.26f,.084f),Cream);
                foreach (int d in new[]{-1,1})
                    m.Box(new(s*.27f,.25f,.25f*d),new(.086f,.5f,.085f),Cream,.027f,new(-d*9,0,s*8));
            }

            m.Space(new(1.9f,0,.6f));
            m.Box(new(0,.68f,0),new(1.58f,1.1f,.97f),Teal,.094f);
            for(int i=-3;i<=3;i++)
                m.Box(new(.205f*i,.66f,.492f),new(.065f,.87f,.072f),Green);
            m.Box(new(0,1.16f,0),new(1.65f,.135f,1.05f),Green);
            m.Box(new(0,1.27f,-.14f),new(1.69f,.114f,1.12f),Rubber,.053f,new(-12,0,0));
            for(int i=-2;i<=2;i++)
                m.Box(new(i*.29f,1.33f,-.14f),new(.113f,.079f,.95f),Iron,.03f,new(-12,0,0));
            m.Box(new(0,.81f,.54f),new(.64f,.26f,.062f),Cream);
            for(int i=-2;i<=2;i++)
                m.Box(new(i*.107f,.81f,.575f),new(.063f,.216f,.015f),Coral,.005f,new(0,0,-24));
            foreach(int s in new[]{-1,1})
            foreach(int d in new[]{-1,1})
                m.Oval(new(.64f*s,.14f,.32f*d),new(.081f,.123f,.123f),Rubber,16);

            m.Space(new(-1.1f,0,.4f));
            m.Box(new(0,.244f,0),new(.62f,.435f,.44f),0x2F78A2,.06f);
            m.Box(new(0,.469f,0),new(.66f,.107f,.476f),Cream);
            m.Box(new(0,.37f,.23f),new(.133f,.17f,.062f),Cream);
            m.Box(new(0,.36f,.267f),new(.072f,.07f,.019f),Iron);
            m.Profile(Violet,180,(.52f,.06f,.06f,0),(.79f,.085f,.085f,0));
            m.Profile(Gold,180,(.78f,.089f,.089f,0),(.83f,.09f,.09f,0),(.845f,.01f,.01f,0));
            m.Box(new(.034f,.85f,0),new(.07f,.05f,.073f),Plum);
            m.Batch("Ron’s chair, dumpster and cooler");
        }

        internal static void BuildGym(Transform model, FarmMesh m)
        {
            GameObject Solid(string label, Vector3 center, Vector3 size) => RonsOffice.Solid(model, label, center, size);

            m.Space(new(5.67f,0,-.6f));
            m.Box(new(0,.042f,0),new(3.5f,.039f,4.44f),Rubber,.017f);
            var bench = Solid("Bench press",new(5.67f,.25f,-.6f),new(.59f,.5f,2.06f));
            var supports = Solid("Barbell rack",new(5.67f,.68f,-1.13f),new(2.79f,1.36f,.48f));
            supports.transform.SetParent(bench.transform,true);
            foreach(int s in new[]{-1,1})
            {
                m.Box(new(s*1.65f,.065f,0),new(.052f,.01f,4.31f),Gold,0);
                m.Box(new(0,.12f,s*.75f),new(.93f,.12f,.22f),Iron);
                m.Box(new(0,.26f,s*.75f),new(.2f,.21f,.18f),Silver);
                m.Box(new(s*.85f,.14f,-.53f),new(.19f,.16f,1.22f),Iron);
                m.Box(new(s*.85f,.73f,-.53f),new(.154f,1.32f,.16f),Grape);
                for(int i=0;i<7;i++)
                    m.Oval(new(.85f*s,.45f+i*.117f,-.45f),Vector3.one*.029f,Rubber);
                m.Box(new(.85f*s,1.04f,-.44f),new(.14f,.1f,.36f),Gold);
            }
            m.Box(new(0,.315f,0),new(.39f,.094f,2),Iron);
            m.Box(new(0,.414f,-.29f),new(.5f,.16f,1.47f),Red,.067f);
            m.Box(new(0,.414f,.76f),new(.5f,.16f,.56f),Red,.067f);
            m.Box(new(0,.516f,.81f),new(.51f,.061f,.29f),Cream);
            m.Box(new(-.257f,.367f,.81f),new(.055f,.35f,.29f),Cream);
            m.Space(new(-6.31f,0,-.91f));
            var rack = Solid("Free weights",new(-6.31f,.62f,-.91f),new(2.72f,1.24f,.94f));
            for(int j=0;j<2;j++)
            {
                float y=.44f+j*.49f,z=.18f-.36f*j;
                m.Box(new(0,y,z),new(2.72f,.105f,.54f),Iron);
                m.Box(new(0,y,z+.26f),new(2.74f,.073f,.067f),Gold);
                for(int k=-1;k<=1;k++)
                    if(j==0 || k==0) Bar(k*.86f,y+.225f-.036f*j,z,.39f,.17f-.036f*j);
            }
            foreach(int s in new[]{-1,1})
            {
                m.Box(new(s*1.32f,.56f,0),new(.12f,1.14f,.12f),Grape,.03f,new(-28,0,0));
                m.Box(new(s*1.32f,.102f,0),new(.22f,.16f,1.05f),Plum);
            }
            m.Batch("Outdoor gym · bench, bumper plates and dumbbells");
            var bar = TrainingWeight(true);
            bar.localPosition = new(5.67f,1.115f,-.957f);
            bench.AddComponent<YardGym>().Install(Exercise.BenchPress,bar);
            var bells = new Transform[2];
            for (int i=0;i<2;i++)
            {
                bells[i] = TrainingWeight(false);
                bells[i].localPosition = new(-6.31f+(i*2-1)*.86f,1.092f,-1.09f);
            }
            rack.AddComponent<YardGym>().Install(Exercise.DumbbellCurl,bells);

            // Keep one grip pivot for the hand rig. Each child is one complete load, in picker order.
            Transform TrainingWeight(bool barbell)
            {
                var pivot = new GameObject(barbell ? "Olympic bar" : "Dumbbell") { hideFlags = HideFlags.DontSave }.transform;
                pivot.SetParent(model, false);
                for (int load = 0; load < YardGym.LoadCount; load++)
                {
                    int colour = load switch { 0 => Teal, 1 => Violet, 2 => Gold, _ => Red };
                    int count = barbell ? load : load + 1;
                    float radius = barbell ? .248f : .079f + .016f * load;
                    float width = barbell ? .092f : .036f;
                    float start = barbell ? .992f : .091f;
                    float end = start + width * count;
                    Disc(0, start * 2, barbell ? .022f : .019f, Silver);
                    foreach (int side in new[] { -1, 1 })
                    {
                        if (barbell)
                        {
                            Disc(side * 1.17f, .42f, .038f, Silver);
                            Disc(side * .965f, .05f, .065f, Iron);
                            Disc(side * .39f, .18f, .023f, Iron);
                        }
                        for (int plate = 0; plate < count; plate++)
                        {
                            float x = side * (start + (plate + .5f) * width);
                            Disc(x, width * .98f, radius, Rubber);
                            Disc(x, width * .62f, radius * 1.012f, colour);
                        }
                        if (count > 0)
                        {
                            Disc(side * end, .008f, radius * .82f, colour);
                            Disc(side * (end + .005f), .009f, radius * .62f, Iron);
                        }
                        Disc(side * (end + .018f), .028f, barbell ? .055f : .032f, count == 0 ? Teal : Silver);
                    }
                    var kind = barbell ? Exercise.BenchPress : Exercise.DumbbellCurl;
                    var variant = m.Batch(YardGym.Weight(kind, load));
                    variant.SetParent(pivot, false);
                    variant.gameObject.SetActive(load == YardGym.Standard);
                }
                return pivot;
            }

            // Revolve a bevelled plate around the grip's X axis.
            void Disc(float x, float width, float radius, int colour)
            {
                float a = x - width / 2, b = x + width / 2;
                float edge = Mathf.Min(width * .23f, radius * .12f);
                float rim = radius - edge;
                m.Profile(colour, 180, p => new Vector3(p.y, -p.x, p.z),
                    (a,0,0,0), (a,rim,rim,0), (a+edge,radius,radius,0),
                    (b-edge,radius,radius,0), (b,rim,rim,0), (b,0,0,0));
            }

            void Bar(float x,float y,float z,float w,float r)
            {
                m.Box(new(x,y,z),new(2*w,.043f,.043f),Silver,.021f);
                foreach(int s in new[]{-1,1})
                for(int j=0;j<3;j++)
                {
                    float d = r*(1-.1f*j);
                    m.Oval(new(x+s*(w-r*(.99f-.33f*j)),y,z),new(.26f*r,d,d),j==1?Grape:Rubber,24);
                }
            }
        }

        void Yard()
        {
            // Leave the alley open behind the office and on both sides of the training pads.
            foreach(int s in new[]{-1,1})
            {
                float x=5.78f*s;
                m.Space(new(x,0,-2.28f));
                Solid("Slatted fence",new(x,.98f,-2.28f),new(4.4f,1.96f,.2f));
                for(int j=0;j<10;j++)
                    m.Box(new(0,.16f+j*.197f,0),new(4.36f,.183f,.154f),j%3==0?Honey:Wood,.024f);
                foreach(int d in new[]{-1,1})
                    m.Box(new(d*2.1f,1.06f,0),new(.16f,2.12f,.21f),Plum);
                m.Box(new(0,2.06f,0),new(4.46f,.127f,.245f),Plum);
                m.Box(new(0,1.7f,.09f),new(4.28f,.08f,.052f),Butter);
                m.Space(Vector3.zero);
                foreach(int j in new[]{0,1})
                {
                    var p = new Vector3(s*(j==0?7.91f:7.59f),0,j==0?-2.22f:3.47f);
                    m.Box(p+Vector3.up*1.71f,new(.118f,3.42f,.118f),Iron);
                    m.Oval(p+Vector3.up*3.44f,Vector3.one*.109f,Gold);
                    Planter(p);
                    m.Space(Vector3.zero);
                }
                Garlands(s,false);
            }
            m.Batch("String lights and palms");
            for (int i=-8;i<=8;i++)
                m.Oval(new(i*.45f,2.97f,1.174f),Vector3.one*.043f,Butter,12);
            foreach (int s in new[]{-1,1})
            {
                for (int j=0;j<3;j++)
                    m.Oval(new(2.93f*s,3.98f+.33f*(j-1),.92f),Vector3.one*.063f,Butter);
                Garlands(s,true);
            }
            m.Batch("Filament bulbs",true);
        }

        void Garlands(int s,bool bulbs)
        {
            var corner = new Vector3(7.59f*s,3.4f,3.47f);
            Garland(new(3.46f*s,3.24f,.9f),corner,bulbs);
            Garland(corner,new(7.91f*s,3.4f,-2.22f),bulbs);
        }

        void Garland(Vector3 a,Vector3 b,bool bulbs)
        {
            var line = new Vector3[13];
            for(int i=0;i<=12;i++)
            {
                float t=i/12f;
                line[i]=Vector3.Lerp(a,b,t)-Vector3.up*(2.1f*t*(1-t));
                if(i%2==0) continue;
                if (bulbs) m.Oval(line[i]-Vector3.up*.187f,new(.081f,.103f,.081f),i%4==1?Butter:Cream,14);
                else m.Box(line[i]-Vector3.up*.063f,new(.072f,.13f,.072f),Rubber);
            }
            if (!bulbs) m.Tube(Rubber,.018f,line);
        }

        void Planter(Vector3 p)
        {
            Solid("Palm tub",p+Vector3.up*.38f,new(.79f,.76f,.79f));
            m.Space(p);
            m.Profile(Grape,180,(.025f,.304f,.304f,0),(.66f,.45f,.45f,0));
            m.Profile(Gold,180,(.57f,.457f,.457f,0),(.68f,.46f,.46f,0),(.69f,.409f,.409f,0));
            m.Oval(new(0,.67f,0),new(.43f,.08f,.43f),Walnut,18);
            for(int j=0;j<19;j++)
            {
                m.Space(p,j*137.5f);
                var h=.49f+.12f*(j%5);
                m.Oval(new(0,.67f+h*.71f,.35f),new(.14f,h,.08f),j%3==0?Lime:j%3==1?Green:Teal,
                    12,new(55-j%5*9,0,0));
            }
        }
    }
}
