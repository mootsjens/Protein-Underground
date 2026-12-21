using System.Collections.Generic;
using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.UI
{
    public partial class PackingSession
    {
        // Author the small parts in millimetres. Each moving part shares the unit's palette.
        const int Pine = 0x14534B, Leaf = 0x479C66, Mint = 0x99D6A1, Paper = 0xFFF3D3,
            Honey = 0xFFB541, Red = 0xEB5236, Blue = 0x216289, White = 0xFFFEF3;
        readonly List<Object> m_PackAssets = new();
        FarmMesh art;
        Transform liquid, gauge, band, filmRoll, filmSides;
        Material printMaterial;

        Transform Part(string name, Transform parent)
        {
            var part = art.Batch(name);
            part.SetParent(parent, false);
            part.localScale = Vector3.one * .001f;
            return part;
        }

        Transform Handle(string name, Transform parent, Vector3 position, Vector3 size)
        {
            var t = Pivot(name,parent,position);
            var box = t.gameObject.AddComponent<BoxCollider>();
            box.size = size;
            m_Pickable.Add(box,t);
            return t;
        }

        void Print(Transform parent,string words,Vector3 mm,float width,Color colour,bool flat=false)
        {
            var label = Text(parent,words,mm*.001f,.002f,colour,flat);
            var renderer = label.GetComponent<MeshRenderer>();
            label.characterSize *= width*.001f / Mathf.Max(.0001f,renderer.localBounds.size.x);
            renderer.sharedMaterial = printMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void StartModels()
        {
            art = new FarmMesh(m_Root,m_PackAssets);
            printMaterial = new Material(Shader.Find("ProteinUnderground/WorldText"))
                { mainTexture = m_Font.material.mainTexture };
            m_PackAssets.Add(printMaterial);
            var lamp = Pivot("Workbench light",null,new(-.095f,.45f,-.29f)).gameObject.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = .93f;
            lamp.intensity = m_Cover.Style == Law.PackStyle.Box ? .30f : .16f;
            lamp.color = new Color(1,.96f,.91f);
            lamp.renderMode = LightRenderMode.ForcePixel;

            art.Box(new(0,-4,0),new(572,8,386),0x214443,4);
            art.Box(new(0,-1.5f,0),new(560,4,374),0x417675,1.8f);
            for (int side=-1;side<=1;side+=2)
            {
                art.Box(new(0,.5f,side*178),new(542,.35f,1.5f),0x94BAB0,0);
                art.Box(new(side*270,.5f,0),new(1.5f,.35f,357),0x94BAB0,0);
            }
            for (int i=-25;i<=25;i++)
                art.Box(new(i*10,.5f,165),new(1,.4f,i%5==0?13:6),0xADD4C6,0);
            Part("Non-slip bench mat",m_Root);
        }

        void DrawCarton(Transform carton)
        {
            StartModels();
            m_CartonBody = Pivot("Body",carton,Vector3.zero);
            art.Box(new(0,2,0),new(90,4,90),Paper,1);
            for (int side=-1;side<=1;side+=2)
            {
                art.Box(new(43.5f*side,85,0),new(3,170,88),Leaf,1);
                art.Box(new(0,85,43.5f*side),new(90,170,3),Paper,1);
                art.Box(new(40*side,85,-45),new(6,169,1),Mint,.3f);
            }
            art.Box(new(0,23,-45),new(89,45,1),Pine,.4f);
            art.Box(new(0,45,-46),new(89,3,1),Honey,.2f);
            art.Oval(new(-10,117,-46),new(23,23,1),Honey,24);
            for (int i=-1;i<=1;i++)
                art.Oval(new(-10+i*11,106+Mathf.Abs(i)*4,-47),new(6,13,1),i==0?Pine:Leaf,12,new(0,0,-i*45));
            Part("Printed board",m_CartonBody);
            Print(carton,"SOY",new(-9,71,-47),52,new Color32(4,29,20,255));
            Print(carton,"OAT BLEND",new(-10,29,-47),51,Color.white);
            Print(carton,"1 L",new(-10,11,-47),17,Color.white);
            gauge = Pivot("Measuring window",carton,Vector3.zero);
            art.Box(new(30,85,-47),new(17,170,2),Pine,.7f);
            for (int i=1;i<10;i++) art.Box(new(21,i*17,-49),new(6,1.4f,1),Honey,.2f);
            art.Box(new(29,170*m_Settings.TargetFill,-51),new(31,4,2),Red,.5f);
            Part("Graduations",gauge);
            m_FillBar = Prop(PrimitiveType.Cube,"Fill",gauge,Vector3.zero,Vector3.one,m_MilkMat,false);
            liquid = Prop(PrimitiveType.Cube,"Milk surface",carton,Vector3.zero,Vector3.one,m_MilkMat,false);
            SetFill(0);

            band = Pivot("Crimped closure",carton,new(0,k_CartonH+.008f,-.005f));
            art.Box(default,new(94,11,31),Honey,3);
            for (int i=-2;i<=2;i++)
                art.Box(new(i*15,5,0),new(1,2,29),Paper,.3f);
            for (int i=0;i<6;i++)
            {
                float x = (i-2.5f)*15;
                for(int side=-1;side<=1;side+=2)
                    art.Box(new(x,6,side*4),new(2,1,10),Pine,.3f,new(0,-side*34,0));
            }
            Part("Pressure marks",band);
            band.gameObject.SetActive(false);
            m_LeftFlap = Flap(carton,-1);
            m_RightFlap = Flap(carton,1);
            m_Gable = Pivot("GableHinge",carton,new(0,k_CartonH,.045f));
            var top = Handle("Gable",m_Gable,new(0,.031f,0),new(.09f,.062f,.004f));
            art.Box(default,new(90,62,3),Leaf,1);
            art.Box(new(0,23,-2),new(90,10,1),Mint,.2f);
            for (int i=-1;i<=1;i+=2)
                art.Box(new(i*7,0,-2),new(19,4,1),Paper,.4f,new(0,0,i*32));
            Part("Fold here",top);
            m_Gable.localRotation = Quaternion.Euler(12,0,0);
        }

        Transform Flap(Transform carton,int side)
        {
            var hinge = Pivot(side<0?"LeftFlapHinge":"RightFlapHinge",carton,new(side*.045f,k_CartonH,0));
            var flap = Handle("Side flap",hinge,new(0,.022f,0),new(.004f,.044f,.086f));
            art.Box(default,new(3,44,86),Paper,1);
            art.Box(new(0,19,0),new(3.4f,6,86),Mint,.7f);
            for (int j=-3;j<=3;j++)
                art.Box(new(0,-16,j*11),new(3.5f,1,7),Leaf,.2f);
            Part("Scored paper",flap);
            hinge.localRotation = Quaternion.Euler(0,0,-side*20);
            return hinge;
        }

        void DrawBottle()
        {
            m_Bottle = Handle("MilkBottle",null,k_BottleHome,new(.077f,.22f,.077f));
            art.Profile(0xF9F3E3,180,(-110,0,0,0),(-110,31,31,0),(-108,37,37,0),(-101,39,39,0),
                (44,39,39,0),(56,37,37,0),(71,28,28,0),(81,20,20,0),(105,20,20,0));
            art.Profile(Blue,180,(-79,39.6f,39.6f,0),(21,39.6f,39.6f,0));
            foreach (int y in new[]{-76,16,87})
            {
                float r = y==87?21:40;
                art.Profile(Honey,180,(y,r,r,0),(y+4,r,r,0));
            }
            art.Profile(0xA9DDE5,180,(98,20,20,0),(100,23,23,0),(108,23,23,0),(110,20,20,0),(110,16,16,0),(99,16,16,0));
            art.Oval(new(0,99,0),new(17,2,17),White);
            for(int i=-1;i<=1;i++)
                art.Oval(new(i*12,-54,-38),new(5,10,1),Paper,12,new(0,0,-i*37));
            Part("Dairy bottle",m_Bottle);
            Print(m_Bottle,"MILK",new(0,-18,-40),57,Color.white);
            art.Profile(Blue,180,(0,23,23,0),(9,23,23,0),(10,21,21,0),(10,0,0,0));
            art.Oval(new(0,10,0),new(15,1,15),Honey);
            Part("Bottle cap",m_Root).localPosition = new(-.235f,0,-.046f);

            m_StampTool = Pivot("Stamp",null,Vector3.zero);
            art.Box(default,new(68,32,13),0x482337,3);
            art.Box(new(0,0,-10),new(71,35,10),0xBF7341,3);
            art.Box(new(0,0,-16),new(64,28,3),Red,1);
            art.Oval(new(0,0,-29),new(15,15,19),0x823827,16);
            art.Oval(new(0,0,-42),new(23,21,14),Red,16);
            art.Box(new(0,16,-17),new(57,3,3),Honey,1);
            Part("Rubber stamp",m_StampTool);
            m_StampTool.gameObject.SetActive(false);
        }

        void DrawEggCarton()
        {
            StartModels();
            var tray = Pivot("Pulp tray",null,k_EggCartonPos);
            art.Box(new(0,4,0),new(101,8,264),0x957459,3);
            for(int i=-1;i<=1;i+=2)
            {
                art.Box(new(i*49,12,0),new(5,21,264),0xD8B990,2);
                art.Box(new(0,12,i*130),new(100,21,5),0xD8B990,2);
            }
            for (int row=0;row<6;row++)
            {
                float z = (row-2.5f)*42;
                for(int side=-1;side<=1;side+=2)
                {
                    art.Space(new(side*22.5f,0,z));
                    art.Profile(0xD3B891,180,(7,16,16,0),(23,21,21,0),(25,20,20,0),(25,17,17,0),(10,13,13,0),(9,0,0,0));
                }
                if (row==5) continue;
                art.Space(new(0,0,z+21));
                art.Profile(0xBB9977,180,(7,15,15,0),(31,7,7,0),(33,5,5,0),(33,0,0,0));
            }
            Part("Pressed paper cups",tray);

            Transform shell = null;
            for(int i=0;i<12;i++)
            {
                var home = k_EggCartonPos+new Vector3((i%2-.5f)*.045f,.034f,(i/2-2.5f)*.042f);
                var egg = Handle("Egg",null,home,new(.034f,.041f,.034f));
                if (!shell)
                {
                    art.Profile(0xFFDCAB,180,(-20,0,0,0),(-19,6,6,0),(-15,12,12,0),(-9,15.5f,15.5f,0),
                        (-4,16.5f,16.5f,0),(2,16,16,0),(9,13.5f,13.5f,0),(15,10,10,0),(19,5,5,0),(20,0,0,0));
                    for (int k=0;k<16;k++)
                    {
                        float x = Mathf.Sin(k*2.4f)*Mathf.Sqrt(k)*2.4f, z = Mathf.Cos(k*2.4f)*Mathf.Sqrt(k)*2.4f;
                        art.Oval(new(x,20-(x*x+z*z)*.049f,z),new(.8f,.65f,.8f),0xC58A58,6);
                    }
                    shell = Part("Speckled shell",egg);
                }
                else Instantiate(shell,egg,false).localRotation = Quaternion.Euler(0,137*i,0);
                m_Eggs.Add(egg);
                m_EggHome.Add(home);
            }
        }

        void DrawTub()
        {
            art.Box(new(0,4,0),new(164,8,214),Pine,3);
            for (int side=-1;side<=1;side+=2)
            {
                art.Box(new(79*side,29,0),new(6,57,210),Leaf,2);
                art.Box(new(0,29,104*side),new(162,57,6),Leaf,2);
                art.Box(new(81*side,57,0),new(10,6,218),Pine,2);
                art.Box(new(0,57,106*side),new(170,6,10),Pine,2);
                art.Box(new(0,44,107*side),new(157,6,2),Honey,.7f);
            }
            art.Box(new(0,9,0),new(152,5,202),m_StorePackaging?Paper:Mint,1);
            Part("Rolled tray rim",m_TofuBoxRoot);
            Print(m_TofuBoxRoot,"SILKEN TOFU",new(0,25,-108),115,Color.white);
            for(int i=0;i<12;i++)
            {
                var p = new Vector3((i%3-1)*.045f,0,(i/3-1.5f)*.045f);
                m_Cups.Add(k_TofuBoxPos+p+Vector3.up*.012f);
                var well = Pivot("Egg pocket",m_TofuBoxRoot,p);
                // A square tile with a recessed round centre. The mouth stays flush as the spoon digs.
                var surface = well.gameObject.AddComponent<MeshFilter>();
                surface.sharedMesh = CupMesh(i);
                well.gameObject.AddComponent<MeshRenderer>().sharedMaterial = m_StorePackaging ? m_Tofu : m_Foam;
                well.localPosition += Vector3.up*(m_StorePackaging?k_TofuTop:.024f);
                well.localScale = new(1,m_StorePackaging ? .001f : 1,1);
                if (!m_StorePackaging) continue;
                art.Oval(new(0,-23.8f,0),new(8,1,8),Leaf);
                var tear = Part("Scooped base",well);
                tear.gameObject.SetActive(false);
                for(int j=0;j<12;j++)
                    art.Oval(Quaternion.Euler(0,30*j,0)*Vector3.forward*17,new(1.35f,.6f,1.35f),0xBF9C67,6);
                var guide = Part("Spoon guide",well);
                guide.localPosition = Vector3.up*.0004f;
                m_Hollows.Add((well,tear.gameObject,guide.gameObject));
            }
        }

        Mesh CupMesh(int index)
        {
            const int sides = 32;
            var points = new Vector3[5*sides+1];
            var faces = new int[27*sides];
            float depth = m_StorePackaging ? .024f : .012f;
            points[0] = Vector3.down*depth;
            int n=0;
            for(int j=0;j<sides;j++)
            {
                var dir = Quaternion.Euler(0,j*360f/sides,0)*Vector3.forward;
                int a=j+1, b=(j+1)%sides+1;
                points[a] = dir*.008f - Vector3.up*depth;
                points[a+sides] = dir*.015f - Vector3.up*(depth*.68f);
                points[a+2*sides] = dir*.018f - Vector3.up*(depth*.12f);
                points[a+3*sides] = dir*.020f;
                var edge = dir*(.0225f/Mathf.Max(Mathf.Abs(dir.x),Mathf.Abs(dir.z)));
                if (index%3==0) edge.x += Mathf.Min(0,edge.x)/3;
                if (index%3==2) edge.x += Mathf.Max(0,edge.x)/3;
                if (index<3) edge.z += Mathf.Min(0,edge.z)*.44444f;
                if (index>=9) edge.z += Mathf.Max(0,edge.z)*.44444f;
                points[a+4*sides] = edge;
                faces[n++]=0; faces[n++]=a; faces[n++]=b;
                for(int k=0;k<4;k++,a+=sides,b+=sides)
                {
                    faces[n++]=a; faces[n++]=a+sides; faces[n++]=b;
                    faces[n++]=b; faces[n++]=a+sides; faces[n++]=b+sides;
                }
            }
            var mesh = new Mesh { name="Moulded pocket", vertices=points, triangles=faces };
            mesh.RecalculateNormals();
            m_PackAssets.Add(mesh);
            return mesh;
        }

        void DrawTools()
        {
            m_Cloth = Handle("Cloth",null,m_ClothHome,new(.074f,.009f,.054f));
            art.Box(default,new(74,9,54),Blue,4);
            art.Box(new(0,5,2),new(73,6,44),0x6CBCC3,2);
            for(int s=-1;s<=1;s+=2)
                art.Box(new(25*s,8,2),new(5,1,42),White,.3f);
            Part("Folded towel",m_Cloth);

            m_TofuSlab = Handle("SilkenTofu",null,m_SlabHome,new(.15f,.012f,.20f));
            art.Box(default,new(150,12,200),0xFFF1CA,5);
            for(int i=1;i<120;i++)
            {
                float x=Mathf.Sin(i*2.39f)*68, z=Mathf.Sin(i*8.18f)*92;
                art.Oval(new(x,6,z),new(1+i%3*.4f,.35f,1),i%2==0?0xE7D6AB:White,6);
            }
            Part("Pressed curd",m_TofuSlab);
            m_TofuSlab.gameObject.SetActive(false);

            m_LabelTool = Pivot("Label",null,k_TofuBoxPos+Vector3.up*.1f);
            art.Box(default,new(135,3,95),Pine,1);
            art.Box(new(0,1.6f,6),new(127,1,74),Paper,.4f);
            art.Box(new(0,2,-28),new(127,1,4),Honey,.3f);
            for(int s=-1;s<=1;s+=2)
                art.Oval(new(s*49,2.4f,26),new(6,1,12),Leaf,12,new(0,s*43,0));
            Part("Printed sleeve",m_LabelTool);
            var ink = new Color32(4,29,20,255);
            Print(m_LabelTool,"SILKEN",new(0,3,26),58,ink,true);
            Print(m_LabelTool,"TOFU",new(0,3,-6),96,ink,true);
            Print(m_LabelTool,"EXTRA SOFT",new(0,3,-38),65,Color.white,true);
            m_LabelTool.gameObject.SetActive(false);
            if (m_StorePackaging)
            {
                m_Spoon = Pivot("Spoon",null,k_TofuBoxPos+new Vector3(0,.08f,-.15f));
                art.Profile(0xBCCBDC,180,(-4,0,0,30),(-2,12,17,30),(3,16,22,30),(4,15,21,30),(-1,10,14,30),(-2,0,0,30));
                art.Box(new(0,12,-31),new(11,5,89),0xA1B4BC,2,new(13,0,0));
                art.Box(new(0,17,-52),new(16,9,56),Blue,4,new(13,0,0));
                art.Oval(new(0,25,-71),new(5,2,5),Honey);
                Part("Enamel spoon",m_Spoon);
            }
            filmRoll = Pivot("Wrap dispenser",m_TofuBoxRoot,Vector3.zero);
            art.Profile(0xD5EFF2,180,(-112,14,14,0),(112,14,14,0));
            for (int side=-1;side<=1;side+=2)
            {
                art.Oval(new(0,side*112,0),new(14,2,14),White);
                art.Oval(new(0,side*114,0),new(8,3,8),Blue);
                art.Box(new(0,side*126,0),new(14,24,14),Honey,5);
            }
            Part("Roll",filmRoll).localRotation = Quaternion.Euler(90,0,0);
            filmRoll.gameObject.SetActive(false);
            filmSides = Pivot("Tucked edges",m_TofuBoxRoot,Vector3.zero);
            for (int side=-1;side<=1;side+=2)
            {
                Prop(PrimitiveType.Cube,"Fold",filmSides,new(0,.032f,.112f*side),new(.174f,.064f,.0005f),m_Film,false);
                Prop(PrimitiveType.Cube,"Fold",filmSides,new(.087f*side,.032f,0),new(.0005f,.064f,.224f),m_Film,false);
            }
            filmSides.gameObject.SetActive(false);
            art.Finish();
        }
    }
}
