using ProteinUnderground.Progress;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.AI;

namespace ProteinUnderground.World
{
    // Origin is the old north wall. The opening continues Main Street at its original grade.
    public sealed class MapleHeights : GeneratedModel
    {
        public Material lettering;
        const int Pine = 0x235050, Sage = 0x509282, Ivory = 0xFFF1C7, Gold = 0xFFB536;
        const int Brick = 0xB5533B, Clay = 0xDB6947, Stone = 0xAD9983, Wood = 0x915437;
        const int Iron = 0x354453, Leaf = 0x66934D, Moss = 0x376848, Water = 0x52BABA;
        static readonly int[] Sides = { -1, 1 };
        protected override string[] PlaceholderNames => System.Array.Empty<string>();
        protected override bool HidesPeople => true;
        Transform gate;
        BoxCollider barrier;
        NavMeshObstacle obstacle;
        TextMesh status;
        Transform water, shake;
        Material shakePaint;
        DayNightLighting sky;
        float raise;
        bool wasOpen;
        public void Rebuild() => RebuildModel();

        protected override void Sculpt()
        {
            m.WindowGlass(0xFFDC85, 0);
            Street();
            Plaza();
            m.Batch("Main Street and Maple Square");
            Pour();
            water=m.Batch("Fountain water");
            Shake();
            Garden();
            m.Batch("Maples and park furniture");
            Entrance();
            m.Batch("North arch");
            Gate();
            if (Application.isPlaying) LiberationTable.Add(model, lettering);
            raise = 0;
            wasOpen = false;
            SetOpen(Application.isPlaying && ProgressDirector.MapleHeightsOpen);
        }

        void Update()
        {
            if (!Application.isPlaying || !gate) return;
            bool served = ProgressDirector.Has(UpgradeEffect.ShakeFountain);
            if (served != shake.gameObject.activeSelf)
            {
                shake.gameObject.SetActive(served);
                water.gameObject.SetActive(!served);
            }
            if (served && shakePaint && (sky || (sky = FindAnyObjectByType<DayNightLighting>()))) ShakeFountain.Rain(shakePaint, sky.Conditions.Rain);
            bool open = ProgressDirector.MapleHeightsOpen;
            if (open != wasOpen) SetOpen(open);
            if (raise == (open ? 1 : 0)) return;
            raise = Mathf.MoveTowards(raise, open ? 1 : 0, Time.deltaTime / 1.65f);
            gate.localPosition = Vector3.down * (4.45f * Mathf.SmoothStep(0,1,raise));
            barrier.enabled = !open || raise < .98f;
        }

        void SetOpen(bool open)
        {
            wasOpen = open;
            status.text = open ? "WELCOME  •  MAPLE SQUARE AHEAD" : "LOCKED  •  SUPPLIER RANK REQUIRED";
            status.color = open ? new Color(.68f,1,.74f) : new Color(1,.8f,.37f);
            obstacle.enabled = !open;
            if (!open)
            {
                raise = 0;
                gate.localPosition = Vector3.zero;
                barrier.enabled = true;
            }
        }

        void Block(Vector3 center, Vector3 size)
        {
            var collider = model.gameObject.AddComponent<BoxCollider>();
            collider.center = center;
            collider.size = size;
        }

        void Street()
        {
            m.Box(new(0,.015f,26),new(10,.03f,52),0x3E4045,0);
            m.Box(new(0,.013f,58),new(16,.026f,12),0xB9A68F,0);
            for (int i=0;i<12;i++)
                m.Box(new(0,.034f,2+4*i),new(.125f,.007f,1.82f),0xFFE568,0);
            foreach (int s in Sides)
            {
                m.Box(new(4.66f*s,.034f,26),new(.083f,.006f,52),CreamLine,0);
                for (int i=0;i<32;i++)
                {
                    m.Box(new(6.39f*s,.042f,.99f+i*2),new(2.77f,.084f,1.986f),i%4==0 ? 0xD0C4AC : 0xC9BCA6,.017f);
                    m.Box(new(5.08f*s,.053f,1+i*2),new(.16f,.108f,1.98f),Ivory,.018f);
                }
                Block(new(s*6.4f,.042f,32),new(2.8f,.084f,64));
                m.Box(new(11.9f*s,.017f,62),new(8,.034f,3),Stone,.016f);
            }
            for (int i=-4;i<=4;i++)
            {
                m.Box(new(i,.04f,5.7f),new(.55f,.01f,1.86f),Ivory,0);
                m.Box(new(i,.04f,50),new(.55f,.01f,1.86f),Ivory,0);
            }
        }
        const int CreamLine = 0xE9D6AE;

        void Entrance()
        {
            // The arch and its two piers overlap the ends of the old wall.
            foreach (int s in Sides)
            {
                float x=s*7.25f;
                Block(new(x,3,0),new(1.5f,6,1.85f));
                m.Box(new(x,3,0),new(1.51f,6,1.85f),Brick);
                for(int j=0;j<13;j++)
                    m.Box(new(x,.5f+j*.41f,0),new(1.56f,.398f,1.89f),j%4==1?Clay:Brick);
                foreach(float y in new[]{.37f,4.56f,5.79f})
                    m.Box(new(x,y,0),new(1.89f,.39f,2.09f),Ivory,.064f);
                m.Box(new(x,6.18f,0),new(1.76f,.41f,2),Pine);
                m.Oval(new(x,6.71f,0),Vector3.one*.45f,Gold,16);
                for (int i=0;i<3;i++)
                    m.Box(new(s*(8.13f+1.06f*i),2.1f,-.59f),new(.99f,4.2f-i*.6f,.29f),Pine);
            }
            m.Box(new(0,5.19f,0),new(14.55f,2.08f,.85f),Pine,.11f);
            foreach (float y in new[]{4.21f,6.17f})
                m.Box(new(0,y,0),new(14.24f,.13f,1.02f),Gold,.04f);
            Sign("MAPLE  HEIGHTS",new(0,5.53f,-.46f),.173f);
            status = Sign("",new(0,4.69f,-.46f),.061f);
            Sign("THE  BURROWS",new(0,5.23f,.46f),.165f,180);
            m.StreetLight(new(0,5,-2.4f));
        }

        TextMesh Sign(string message, Vector3 position, float size, float yaw=0)
        {
            var go = new GameObject("Wayfinding") { hideFlags=HideFlags.DontSave };
            go.transform.SetParent(model,false);
            go.transform.localPosition=position;
            go.transform.localRotation=Quaternion.Euler(0,yaw,0);
            var text=go.AddComponent<TextMesh>();
            text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.anchor=TextAnchor.MiddleCenter;
            text.fontSize=64;
            text.fontStyle=FontStyle.Bold;
            text.characterSize=size;
            text.color=new Color(1,.94f,.75f);
            text.text=message;
            go.GetComponent<MeshRenderer>().sharedMaterial=lettering ? lettering : text.font.material;
            return text;
        }

        void Gate()
        {
            for (int i=-17;i<=17;i++)
            {
                m.Box(new(i*.37f,2.08f,0),new(.112f,4.16f,.14f),Iron);
                m.Oval(new(i*.37f,3.53f,0),new(.091f,.16f,.09f),Gold);
            }
            foreach (float y in new[]{.21f,1.02f,3.06f,4.07f})
                m.Box(new(0,y,0),new(13.12f,.18f,.23f),Pine);
            m.Box(new(0,2,0),new(.33f,4,.27f),Iron);
            m.Oval(new(0,2,0),new(.85f,.85f,.19f),Gold,24);
            m.Oval(new(0,2,-.11f),new(.71f,.71f,.18f),Pine,24);
            m.Box(new(0,1.87f,-.32f),new(.63f,.48f,.12f),Gold,.064f);
            m.Tube(Gold,.061f,new(-.21f,2,-.32f),new(-.21f,2.32f,-.32f),new(0,2.44f,-.32f),
                new(.21f,2.32f,-.32f),new(.21f,2,-.32f));
            gate=m.Batch("Retracting gate");
            barrier=gate.gameObject.AddComponent<BoxCollider>();
            barrier.center=new(0,2.1f,0);
            barrier.size=new(13.2f,4.2f,.49f);
            obstacle=gate.gameObject.AddComponent<NavMeshObstacle>();
            obstacle.shape=NavMeshObstacleShape.Box;
            obstacle.center=barrier.center;
            obstacle.size=barrier.size;
            obstacle.carving=true;
        }

        void Plaza()
        {
            var p=new Vector3(0,0,58);
            m.Space(p);
            m.Profile(Stone,180,(.02f,2.84f,2.84f,0),(.19f,2.84f,2.84f,0),(.27f,2.53f,2.53f,0),
                (.69f,2.53f,2.53f,0),(.77f,2.67f,2.67f,0),(.84f,2.67f,2.67f,0),(.84f,2.28f,2.28f,0),(.52f,2.28f,2.28f,0));
            m.Profile(Ivory,180,(.63f,.61f,.61f,0),(1.36f,.29f,.29f,0),(1.69f,1.1f,1.1f,0),
                (1.87f,1.21f,1.21f,0),(1.89f,.1f,.1f,0));
            m.Oval(new(0,2.05f,0),Vector3.one*.35f,Gold,16);
            Block(p+Vector3.up*.5f,new(5.37f,1,5.37f));
            // The rim can be jumped onto, so the centrepiece needs its own volume.
            Block(p+Vector3.up*1.7f,new(1.7f,1.4f,1.7f));
            m.Space(Vector3.zero);
        }

        void Pour()
        {
            m.Space(new(0,0,58));
            m.Oval(new(0,.63f,0),new(2.41f,.07f,2.41f),Water,32);
            for(int i=0;i<8;i++)
            {
                var r=Quaternion.Euler(0,i*45,0);
                m.Tube(Water,.056f,r*new Vector3(0,1.88f,1),r*new Vector3(0,1.89f,1.37f),
                    r*new Vector3(0,1.6f,1.61f),r*new Vector3(0,.65f,1.85f));
            }
        }

        /// <summary>What's in the fountain instead of water once the crew has bought it.</summary>
        void Shake()
        {
            shakePaint = ShakeFountain.Paint();
            if (shakePaint) Keep(shakePaint);
            shake = Part("Fountain shake", model, false, ShadowCastingMode.Off);
            shake.localPosition = new Vector3(0, 0, 58);
            // Its shadow falls from a much coarser copy: it's drawn again for every shadow map, and nobody can tell.
            Part("Shadow", shake, true, ShadowCastingMode.ShadowsOnly);
            shake.gameObject.SetActive(false);

            Transform Part(string name, Transform parent, bool rough, ShadowCastingMode shadow)
            {
                var part = new GameObject(name) { hideFlags = HideFlags.DontSave };
                part.transform.SetParent(parent, false);
                part.AddComponent<MeshFilter>().sharedMesh = Keep(ShakeFountain.Build(rough));
                var renderer = part.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = shakePaint;
                renderer.shadowCastingMode = shadow;
                renderer.enabled = shakePaint;
                return part.transform;
            }
        }

        void Garden()
        {
            foreach(int s in Sides)
            {
                // A continuous boundary prevents approaching the locked district via the farm.
                void Hedge(float start,float end)
                {
                    float mid=(start+end)/2;
                    m.Box(new(26*s,1.86f,mid),new(.53f,3.72f,end-start),Moss);
                    Block(new(26*s,2.6f,mid),new(.56f,5.2f,end-start));
                }
                // Crown Park's gate is in the east one, the Ministry Quarter's in the west one.
                Hedge(-.2f,57.8f);
                Hedge(64.2f,79.2f);
                for(int i=0;i<16;i++)
                    if (i!=12) Tree(23.8f*s,2.7f+4.86f*i,i);
                for(int i=0;i<3;i++) Tree(s*7.86f,18.9f+18*i,i);
                for(int i=0;i<4;i++) Lamp(s*5.47f,10+16*i);
                m.Space(new(s*5.15f,0,58),s*-90);
                foreach(int t in Sides)
                    m.Box(new(t*.89f,.41f,0),new(.14f,.81f,.67f),Iron);
                for(int j=0;j<4;j++)
                    m.Box(new(0,.49f,-.27f+.18f*j),new(2.36f,.11f,.16f),Wood);
                for(int j=0;j<3;j++)
                    m.Box(new(0,.72f+.18f*j,-.31f),new(2.36f,.16f,.1f),Wood);
                Block(new(s*5.15f,.59f,58),new(.88f,1.18f,2.36f));
                m.Space(Vector3.zero);
            }
            m.Box(new(0,1.86f,79),new(52.5f,3.72f,.53f),Moss);
            Block(new(0,2.6f,79),new(52.5f,5.2f,.56f));
            for(int i=-4;i<=4;i++) Tree(i*5.43f,78,i+4);
        }

        void Tree(float x,float z,int i)
        {
            var p=new Vector3(x,0,z);
            float height=4.1f+i%3*.55f;
            m.Tube(Wood,.2f,p,p+Vector3.up*height);
            Block(p+Vector3.up*1.5f,new(.42f,3,.42f));
            int c=i%4==0 ? Clay : i%4==1 ? 0xE7A43C : Leaf;
            m.Oval(p+Vector3.up*(height+.65f),new(1.72f,1.93f,1.78f),c,12);
            foreach(int s in Sides)
                m.Oval(p+new Vector3(.98f*s,height-.38f,s*.31f),new(1.27f,1.4f,1.43f),c,12);
        }

        void Lamp(float x,float z)
        {
            var p = new Vector3(x,0,z);
            m.Tube(Iron,.069f,p,p+Vector3.up*3.3f);
            m.Box(p+Vector3.up*.33f,new(.26f,.66f,.26f),Pine);
            m.Box(p+Vector3.up*3.55f,new(.41f,.6f,.41f),0xFFDC85,.09f);
            foreach(float y in new[]{3.21f,3.88f}) m.Box(p+Vector3.up*y,new(.57f,.12f,.57f),Iron);
            Block(p+Vector3.up*1.65f,new(.2f,3.3f,.2f));
            m.StreetLight(p+Vector3.up*3.17f);
        }

    }
}
