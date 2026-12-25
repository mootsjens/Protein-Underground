using ProteinUnderground.Progress;
using UnityEngine;
using UnityEngine.AI;

namespace ProteinUnderground.World
{
    public sealed class RailYard : GeneratedModel
    {
        const int Iron = 0x303942, Black = 0x22232b, Steel = 0x819190, Chrome = 0xd1d7c9;
        const int Red = 0xce4031, Wine = 0x832e29, Cream = 0xffedc3, Gold = 0xffb337;
        const int Green = 0x245950, Teal = 0x34746b, Glass = 0x254052, Wood = 0x965536;
        static readonly int[] Sides = { -1, 1 };
        protected override string[] PlaceholderNames => new[] { "Gravel", "RailW", "RailE", "Wagon", "DmitriTruck", "Label" };

        /// <summary>The bricks in the tunnel mouth, the rubble and the buffer stop, with what blocks the way. Gone once the Harbour is open.</summary>
        GameObject seal;

        void Update()
        {
            if (!Application.isPlaying || !seal) return;
            if (seal.activeSelf == ProgressDirector.HarbourOpen) seal.SetActive(!ProgressDirector.HarbourOpen);
        }

        protected override void Sculpt()
        {
            // The original sleepers share a name. Keep the truck and wagon collision proxies.
            foreach (Transform part in transform)
                if (part.name == "Sleeper") HidePlaceholder(part.GetComponent<Renderer>());
            Apron();
            Track();
            Portal();
            Boxcar();
            Depot();
            Truck(transform.Find("DmitriTruck").localPosition);
        }

        // The yard lives outside the Greybox navigation bake.
        void Block(Vector3 center, Vector3 size, bool existingCollider = false)
        {
            var go = new GameObject("Yard obstacle") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(model,false);
            go.transform.localPosition = center;
            var obstacle = go.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = Vector3.zero;
            obstacle.size = size;
            obstacle.carving = true;
            if (existingCollider) return;
            var b = model.gameObject.AddComponent<BoxCollider>();
            b.center = center;
            b.size = size;
        }

        Transform Letter(string text, Vector3 at, float yaw, float size, int colour = Cream)
        {
            var go = new GameObject(text) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(model,false);
            go.transform.SetLocalPositionAndRotation(at, Quaternion.Euler(0,yaw,0));
            var t = go.AddComponent<TextMesh>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = 80;
            t.characterSize = size;
            t.fontStyle = FontStyle.Bold;
            t.anchor = TextAnchor.MiddleCenter;
            t.alignment = TextAlignment.Center;
            t.color = new Color32((byte)(colour>>16),(byte)(colour>>8),(byte)colour,255);
            t.text = text;
            go.GetComponent<MeshRenderer>().sharedMaterial = transform.Find("Label").GetComponent<MeshRenderer>().sharedMaterial;
            return go.transform;
        }

        void Apron()
        {
            m.Oval(new(81,.001f,42),new(9.6f,.025f,17),0xb29670,32);
            m.Oval(new(75,.002f,40),new(8,.021f,3),0xbf9e72,22);
            m.Box(new(81.4f,.009f,45),new(8.8f,.048f,16),0x998e79,0);
            foreach(int s in Sides)
            {
                for(int j=0;j<8;j++)
                    m.Box(new(81.5f+s*2.36f,.036f,38.2f+j*1.89f),new(.12f,.005f,j==4 ? .75f : 1.8f),0xe3c070,0);
                m.Box(new(81.5f+s*1.21f,.037f,45),new(.3f,.005f,14.7f),0x817561,0);
                m.Oval(new(81.5f+s*1.21f,.017f,54),new(.23f,.014f,2.3f),0x957b5e,10);
            }
            for(int i=0;i<72;i++)
            {
                float a = i*2.4f;
                float x = 81+Mathf.Sin(a)*(9.4f+.59f*Mathf.Cos(i));
                float z = 42+Mathf.Cos(a)*16.9f;
                if(x>85.75f || Mathf.Abs(z-40)<3) continue;
                m.Oval(new(x,.012f,z),new(.53f,.026f,.45f),i%2==0 ? 0xb29670 : 0xa98964,8);
                m.Oval(new(x+.3f,.027f,z),new(.16f,.088f,.13f),0x7e7765,6);
            }
            for(int i=0;i<4;i++)
            {
                float x = i%2==0 ? 76.1f : 84.72f;
                float z = i<2 ? 36.1f : 53.8f;
                m.Box(new(x,.53f,z),new(.25f,1.06f,.25f),Gold,.06f);
                m.Box(new(x,.77f,z),new(.254f,.23f,.254f),Iron);
                Block(new(x,.53f,z),new(.25f,1.06f,.25f));
            }
            foreach(float z in new[]{ 25f,56f,64f })
            {
                m.Space(new(93,0,z));
                for(int j=-1;j<=1;j++)
                {
                    float x = j*.85f;
                    m.Oval(new(x,.59f,0),new(.416f,.589f,.416f),j==0 ? Wine : Teal,12);
                    m.Tube(j==0 ? Wine : Teal,.404f,new Vector3(x,0,0),new Vector3(x,1.17f,0));
                    foreach(float h in new[]{ .05f,.36f,.8f,1.16f })
                        m.Oval(new(x,h,0),new(.437f,.058f,.437f),Iron,12);
                }
                Block(new(93,.6f,z),new(2.6f,1.2f,.88f));
            }
            m.Batch("Loading apron • tyre ruts and oil drums");
        }

        void Track()
        {
            m.Space(new(88,0,0));
            m.Box(new(0,0,41),new(4.3f,.1f,74),0x807468);
            foreach (int s in Sides)
            {
                m.Box(new(.7f*s,.16f,41),new(.09f,.16f,74),0x83492f,0);
                m.Box(new(.7f*s,.24f,41),new(.15f,.05f,74),0xad8972,.015f);
            }
            var rng = new System.Random(45);
            for (int i=0;i<92;i++)
            {
                float z = 4.4f+i*.8f;
                m.Box(new(0,.074f,z),new(2.63f,.098f,.27f),i%3==0 ? 0x694333 : 0x533b32,.018f);
                foreach(int s in Sides)
                {
                    m.Box(new(.7f*s,.133f,z),new(.36f,.055f,.21f),Iron,0);
                    float x = s*(1.53f+(float)rng.NextDouble()*.72f);
                    m.Oval(new(x,.046f,z),new(.33f,.08f,.27f),i%2==0 ? 0x9b9082 : 0x635d59,6);
                    if (rng.Next(4)!=0) continue;
                    for (int j=-2;j<=2;j++)
                        m.Oval(new(x+j*.095f,.16f,z+.1f*(j%2)),new(.065f,.29f,.09f),
                            j%2==0 ? 0x809344 : 0xbeba5b,6,new(0,0,-j*18));
                }
            }
            // Weathered plank crossing at the loading bay.
            for (int i=-8;i<=8;i++)
                if (Mathf.Abs(i)!=3)
                    m.Box(new(i*.25f,.12f,41),new(.236f,.21f,4),i%2==0 ? Wood : 0xad7150,.018f);
            m.Batch("Cinder bed and crossing");
        }

        void Portal()
        {
            // Track meets the sloping northern bank just beyond z=80.
            m.Space(new(88,0,78));
            // Room for the tunnel itself, which Harbour builds from here to the sea.
            m.Box(new(0,6.95f,2.15f),new(5.9f,1.14f,4.3f),0x70564a,.14f); // reaches into the ridge, or the sun gets in between
            Bricks(false);
            foreach (int s in Sides)
            {
                m.Box(new(3.95f*s,3.74f,2.15f),new(2.1f,7.52f,4.3f),0x70564a,.14f);
                Block(new(88+4*s,3.75f,80),new(2.2f,7.5f,4.4f));
                m.Box(new(4.72f*s,3.79f,0),new(.92f,7.6f,1.48f),0x834837,.09f);
                m.Box(new(4.72f*s,7.72f,0),new(1.19f,.44f,1.73f),0xd3b089);
                for (int i=0;i<6;i++)
                    m.Box(new(2.87f*s,.3f+i*.6f,-.29f),new(.77f,.58f,.67f),0xc49568);
                m.Oval(new(6.1f*s,2,4.25f),new(3,4.6f,4.1f),0x847666,9);
                for (int j=0;j<8;j++)
                    m.Oval(new(s*(4.7f-j*.52f),7.5f,-.51f),new(.67f,.5f+.5f*Mathf.Sin(j*2+s)+.35f,.55f),
                        j%2==0 ? 0x507035 : 0x789644,8);
            }
            m.Box(new(0,7.52f,1.68f),new(10.6f,.39f,4.4f),0xd1a979,.08f);
            for (int i=-9;i<=9;i++)
            {
                float a = i*Mathf.PI/19;
                m.Box(new(2.87f*Mathf.Sin(a),3.6f+2.87f*Mathf.Cos(a),-.31f),
                    new(.475f,i==0 ? 1.13f : .8f,i==0 ? .91f : .68f),i==0 ? Cream : 0xd9b183,.05f,new(0,0,-a*Mathf.Rad2Deg));
            }
            m.Batch("Burrows tunnel • north portal");
            Seal();
            Signal(85,68);
            Signal(91,13);
        }

        void Bricks(bool inTheMouth)
        {
            for (int row=0;row<14;row++)
            for (int j=-4;j<=4;j++)
            {
                float x = (j+(row%2)*.5f)*1.08f, y = .27f+row*.53f;
                if (new Vector2(x,Mathf.Max(0,y-3.6f)).magnitude<2.9f != inTheMouth) continue;
                int tint = (row+j)%3==0 ? 0x575758 : 0x656667;
                m.Box(new(x,y,-.05f),new(1.06f,.51f,.17f),inTheMouth ? tint : (j%2==0 ? 0x995539 : 0xa46142),.038f);
            }
        }

        void Seal()
        {
            seal = new GameObject("Tunnel seal") { hideFlags = HideFlags.DontSave };
            seal.transform.SetParent(model,false);
            void Shut(Vector3 center, Vector3 size)
            {
                var go = new GameObject("Yard obstacle") { hideFlags = HideFlags.DontSave };
                go.transform.SetParent(seal.transform,false);
                go.transform.localPosition = center;
                go.AddComponent<BoxCollider>().size = size;
                var obstacle = go.AddComponent<NavMeshObstacle>();
                obstacle.shape = NavMeshObstacleShape.Box;
                obstacle.center = Vector3.zero;
                obstacle.size = size;
                obstacle.carving = true;
            }

            m.Space(new(88,0,78));
            m.Box(new(0,3.2f,.12f),new(5.8f,6.4f,.12f),0x4a4a4c,0);
            Bricks(true);
            m.Box(new(0,4.64f,-.24f),new(2.4f,.86f,.18f),Iron);
            Letter("1908",new(88,4.64f,77.64f),0,.075f).SetParent(seal.transform,false);
            Shut(new(88,3.75f,78.4f),new(5.8f,7.5f,1.2f));
            for(int j=0;j<23;j++)
                m.Box(new(3.7f*Mathf.Sin(j*2),.16f+.22f*Mathf.Sin(j),-.62f-(j%5)*.38f),
                    new(.72f,.58f,.68f),j%2==0 ? 0x77706a : 0xa69885,.13f,new(j*7,j*31,17));
            Shut(new(88,.37f,76.65f),new(7.6f,.74f,2.1f));
            foreach(int s in Sides)
                m.Box(new(s*.93f,.74f,-4),new(.2f,1.48f,.26f),Iron);
            m.Box(new(0,1.19f,-4),new(3.19f,.48f,.32f),Wine);
            for(int j=-2;j<=2;j++)
                m.Box(new(j*.63f,1.19f,-4.18f),new(.31f,.46f,.035f),Cream,0,new(0,0,-20));
            Shut(new(88,.75f,74),new(3.2f,1.5f,.38f));
            m.Batch("Burrows tunnel • bricked up").SetParent(seal.transform,false);
            if (Application.isPlaying) seal.SetActive(!ProgressDirector.HarbourOpen);
        }

        void Signal(float x,float z)
        {
            m.Space(new(x,0,z));
            m.Box(new(0,2.48f,0),new(.18f,5,.18f),Cream);
            m.Box(new(0,.66f,0),new(.38f,1.32f,.38f),Iron);
            m.Box(new(0,4.62f,0),new(.9f,1.85f,.37f),Black,.17f);
            foreach(int s in Sides)
            {
                m.Oval(new(0,4.62f+s*.39f,-.2f),new(.28f,.28f,.12f),s>0 ? 0xff5033 : 0x1c3636,14);
                m.Box(new(0,4.95f+s*.39f,-.31f),new(.68f,.08f,.5f),Iron);
            }
            Block(new(x,2.5f,z),new(.39f,5,.39f));
            m.Batch("Stop signal");
        }

        void Wheel(float x, float y, float z, float r, int hub)
        {
            int s = x>0 ? 1 : -1;
            m.Tube(Black,r,new Vector3(x-.15f,y,z),new Vector3(x+.15f,y,z));
            m.Oval(new(x,y,z),new(.21f,r,r),Black,16);
            m.Oval(new(x+s*.17f,y,z),new(.085f,r*.69f,r*.69f),Chrome,16);
            m.Oval(new(x+s*.24f,y,z),new(.056f,r*.46f,r*.46f),hub,14);
            m.Oval(new(x+s*.29f,y,z),new(.041f,r*.21f,r*.21f),Steel,10);
            for(int i=0;i<6;i++)
                m.Oval(new(x+s*.251f,y+r*.54f*Mathf.Sin(i*1.0472f),z+r*.54f*Mathf.Cos(i*1.0472f)),Vector3.one*.032f,Iron,6);
        }

        void Boxcar()
        {
            m.Space(new(88,0,24));
            Block(new(88,1.8f,24),new(2.8f,2.8f,8),true);
            m.Box(new(0,2.36f,0),new(2.76f,2.47f,7.96f),Wine);
            m.Box(new(0,1.08f,0),new(2.96f,.36f,8.17f),Iron);
            m.Box(new(0,3.68f,0),new(3.14f,.36f,8.29f),Iron,.16f);
            for(int j=-6;j<=6;j++)
                m.Box(new(0,3.85f,j*.64f),new(2.97f,.073f,.077f),Steel);
            foreach(int s in Sides)
            {
                for(int j=-5;j<=5;j++)
                    m.Box(new(s*1.38f,2.4f,j*.714f),new(.06f,2.31f,.69f),j%3==0 ? 0xac4f33 : 0x9d422e,.016f);
                for(int j=-3;j<=3;j++)
                    m.Box(new(s*1.43f,2.39f,j*1.3f),new(.15f,2.39f,.12f),Wine);
                m.Box(new(s*1.51f,2.38f,0),new(.12f,2.33f,2.66f),0x673a2c);
                for(int j=-4;j<=4;j++)
                    m.Box(new(s*1.58f,2.38f+j*.246f,0),new(.075f,.226f,2.48f),j%2==0 ? Wood : 0xb66840,.01f);
                foreach(int t in Sides)
                {
                    m.Box(new(s*1.64f,2.38f,0),new(.075f,.13f,3.19f),Iron,.02f,new(t*40,0,0));
                    m.Box(new(s*1.64f,2.38f+t*1.1f,0),new(.09f,.13f,2.81f),Iron);
                    Wheel(s*.74f,.66f,2.67f*t,.42f,Iron);
                    m.Box(new(s*1.06f,.75f,2.67f*t),new(.25f,.27f,1.45f),Iron);
                    m.Box(new(0,2.4f,s*4),new(3.35f,.14f,.11f),0xbc6745,.02f,new(0,0,t*38));
                }
                Letter("B.R.  07",new(88+s*1.55f,2.66f,21.97f),-s*90,.031f);
                m.Box(new(0,.98f,s*4.25f),new(.52f,.3f,.58f),Black);
            }
            m.Batch("Freight 07 • sliding doors");
        }

        void Depot()
        {
            m.Space(new(93.7f,0,41),90);
            m.Box(new(0,.43f,0),new(18,.86f,5),0x885241);
            m.Box(new(0,.93f,0),new(18.3f,.22f,5.23f),0xd5b88d);
            Block(new(93.7f,.52f,41),new(5.2f,1.04f,18.3f));
            for(int j=-8;j<=8;j++)
                m.Box(new(j,.91f,-2.63f),new(.67f,.16f,.052f),Gold,0);
            for(int j=-1;j<=1;j++)
            {
                m.Box(new(j*6,2.81f,1),new(.32f,3.64f,.32f),Green);
                Block(new(94.7f,2.8f,41-j*6),new(.32f,3.6f,.32f));
                m.Box(new(j*6,4.45f,0),new(.25f,.22f,5.7f),Green);
                m.Box(new(j*6,3.78f,.19f),new(.22f,.22f,2.13f),Teal,.03f,new(37,0,0));
            }
            foreach(int s in Sides)
                m.Box(new(0,4.93f,s*1.47f),new(15.6f,.21f,3.18f),Teal,.06f,new(s*14,0,0));
            m.Box(new(0,4.54f,-2.99f),new(15.8f,.32f,.18f),Green);
            m.Box(new(0,4.24f,-3.12f),new(6.95f,1.22f,.2f),Cream);
            m.Box(new(0,4.24f,-3.23f),new(6.77f,1.07f,.1f),Green);
            Letter("OLD RAIL YARD",new(90.39f,4.24f,41),90,.069f);
            for(int i=0;i<7;i++)
            {
                float x = i<4 ? -6.9f+i*1.22f : 3.9f+(i-4)*1.22f;
                float y = 1.63f;
                m.Box(new(x,y,-.7f),new(1.16f,1.18f,1.2f),Wood);
                foreach(int s in Sides)
                {
                    m.Box(new(x+s*.49f,y,-1.33f),new(.12f,1.19f,.09f),0xe1ab6b);
                    m.Box(new(x,y+s*.51f,-1.33f),new(1.12f,.12f,.09f),0xe1ab6b);
                }
                m.Box(new(x,y,-1.33f),new(1.3f,.14f,.1f),0xdc9455,.02f,new(0,0,45));
                Block(new(93,y,41-x),new(1.2f,1.18f,1.16f));
            }
            m.Batch("Goods platform");
        }

        void Truck(Vector3 p)
        {
            m.Space(p);
            Block(p+new Vector3(0,1.72f,1.28f),new(2.83f,3.44f,11.1f),true);
            m.Box(new(0,.65f,1.25f),new(2.24f,.39f,10.97f),Iron,.09f);
            m.Box(new(0,2.16f,0),new(2.62f,2.65f,8.48f),Cream,.16f);
            m.Box(new(0,1.13f,0),new(2.67f,.49f,8.52f),Green,.07f);
            m.Box(new(0,3.43f,0),new(2.68f,.19f,8.52f),Teal,.08f);
            m.Box(new(0,1.67f,5.59f),new(2.53f,2.21f,2.49f),Red,.22f);
            m.Box(new(0,2.93f,5.56f),new(2.67f,.36f,2.65f),Red,.16f);
            m.Box(new(0,2.24f,6.785f),new(2.26f,1.06f,.16f),Iron,.078f);
            m.Box(new(0,2.8f,6.81f),new(2.52f,.14f,.41f),Wine);
            m.Box(new(0,1.59f,6.83f),new(2.45f,.19f,.091f),Cream);
            m.Box(new(0,1.12f,6.86f),new(1.42f,.71f,.13f),Black,.06f);
            for(int j=-2;j<=2;j++)
                m.Box(new(0,1.12f+j*.13f,6.94f),new(1.31f,.056f,.08f),Chrome);
            m.Box(new(0,.57f,6.84f),new(2.7f,.4f,.42f),Steel,.105f);
            m.Box(new(0,.58f,7.06f),new(.87f,.23f,.04f),Gold);
            Letter("WHEY 2 GO",p+new Vector3(0,.58f,7.09f),180,.012f,Black);
            for(int j=-2;j<=2;j++)
                m.Box(new(j*.45f,3.11f,6.51f),new(.22f,.14f,.24f),Gold,.055f);
            foreach(int s in Sides)
            {
                m.Box(new(s*.55f,2.24f,6.86f),new(1.03f,.91f,.08f),Glass);
                m.Box(new(s*.53f,1.93f,6.93f),new(.88f,.042f,.042f),Black,0,new(0,0,-12));
                m.Oval(new(s*.99f,1.14f,6.81f),new(.26f,.26f,.17f),Chrome,14);
                m.Oval(new(s*.99f,1.14f,6.92f),new(.211f,.211f,.104f),0xffe18a,14);
                m.Box(new(s*1.26f,2.23f,5.78f),new(.1f,1,1.65f),Iron);
                m.Box(new(s*1.31f,2.23f,5.78f),new(.054f,.87f,1.53f),Glass);
                m.Box(new(s*1.26f,1.59f,5.63f),new(.08f,.19f,2.28f),Cream);
                m.Box(new(s*1.33f,1.4f,5.09f),new(.08f,.11f,.34f),Iron);
                m.Box(new(s*1.32f,.62f,4.75f),new(.34f,.14f,.62f),Chrome);
                m.Box(new(s*1.51f,2.17f,6.49f),new(.47f,.08f,.1f),Iron);
                m.Box(new(s*1.72f,2.39f,6.49f),new(.24f,.58f,.19f),Iron,.08f);
                m.Box(new(s*1.72f,2.39f,6.38f),new(.18f,.47f,.05f),Steel);
                for(int i=0;i<4;i++)
                {
                    float z = i==3 ? 5.85f : i==2 ? 3.14f : -3.24f+i*1.1f;
                    Wheel(s*1.21f,.52f,z,.52f,Red);
                    m.Box(new(s*1.28f,1.09f,z),new(.37f,.14f,1.14f),i==3 ? Wine : Iron,.065f);
                }
                for(int j=-6;j<=6;j++)
                    m.Box(new(s*1.35f,.96f,j*.62f),new(.04f,.09f,.47f),j%2==0 ? Cream : Red,0);
                m.Box(new(s*1.32f,1.45f,0),new(.052f,.079f,8.31f),Gold);
                m.Box(new(s*1.32f,3.24f,0),new(.052f,.079f,8.31f),Gold);
                // Carrot mascot on the cream enamel flank.
                float badge = -s*2.86f;
                m.Oval(new(s*1.32f,2.34f,badge),new(.066f,.8f,.8f),Green,22);
                m.Oval(new(s*1.39f,2.26f,badge),new(.051f,.53f,.27f),0xff8627,14,new(24,0,0));
                for(int j=-1;j<=1;j++)
                    m.Oval(new(s*1.4f,2.79f,badge+.19f+j*.12f),new(.04f,.22f,.097f),0x9dcb52,10,new(j*42,0,0));
                Letter("DMITRI'S",p+new Vector3(1.342f*s,2.62f,s*.98f),-90*s,.119f,Green);
                Letter("TOTALLY LEGAL VEGETABLE LOGISTICS",p+new Vector3(1.342f*s,1.93f,s*.98f),-90*s,.026f,Wine);
                m.Box(new(s*1.21f,2.17f,-4.29f),new(.15f,2.56f,.16f),Chrome);
                m.Box(new(s*1.05f,.7f,-4.38f),new(.32f,.16f,.09f),Red);
            }
            m.Box(new(0,2.16f,-4.26f),new(2.29f,2.23f,.07f),Iron);
            for(int j=0;j<3;j++)
            {
                m.Box(new(0,1.16f+j*.67f,-4.36f),new(2.35f,.1f,.22f),Steel);
                for(int i=-2;i<=2;i++)
                {
                    int c = j==1 ? Teal : 0xbc7745;
                    m.Box(new(i*.43f,1.48f+j*.67f,-4.37f),new(.4f,.51f,.23f),c);
                    m.Box(new(i*.43f,1.55f+j*.67f,-4.49f),new(.24f,.13f,.028f),Cream);
                }
            }
            m.Box(new(0,.67f,-4.27f),new(2.66f,.27f,.36f),Steel);
            m.Batch("Dmitri • vegetable express");
        }
    }
}
