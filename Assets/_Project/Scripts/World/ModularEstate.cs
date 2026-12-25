using UnityEngine;

namespace ProteinUnderground.World
{
    [ExecuteAlways, SelectionBase, AddComponentMenu("Protein Underground/Modular Estate")]
    public sealed partial class ModularEstate : GeneratedModel
    {
        public enum Finish { Limestone, Peach, Seafoam, Rose, Bluebell, Amber, Pearl, Juniper }
        public enum Crown { Chateau, Tuscan, Terrace, Copper }
        public enum Entrance { Temple, Loggia, Royal }
        public enum Glass { French, Fanlight, Picture }
        public enum Garden { Roses, Cypress, Urns }
        [Tooltip("Unique ceremonial facade for the residence at 5 Crown Avenue.")]
        public bool villainResidence;
        public Finish walls;
        public Crown roof;
        public Entrance portico;
        public Glass windows;
        public Garden garden;
        public bool twinTowers, balconies = true, garage, garageOnLeft;

        static readonly int[] Paint = { 0xE7C998,0xEF9F76,0x8BC3AE,0xD78384,0x88AACA,0xE9AC4F,0xF4E9CF,0x42847B };
        static readonly int[] Tiles = { 0x394762,0xB4412B,0x304852,0x237671 };
        static readonly int[] Sides = { -1,1 };
        const int Ivory=0xFFF1CE, Stone=0xCBAF90, Brass=0xFFB735, Ink=0x243446, Oak=0x833E2A,
            Lake=0x33617C, Sky=0x81C2D4, Moss=0x27634B, Leaf=0x619D47;
        int Body => villainResidence ? 0x235458 : Paint[(int)walls];
        int Tile => villainResidence ? 0x182D40 : Tiles[(int)roof];
        protected override string[] PlaceholderNames => System.Array.Empty<string>();
        protected override bool HidesPeople => true;
        public void Rebuild() => RebuildModel();
#if UNITY_EDITOR
        bool dirty;
        void OnValidate() => dirty = true;
        void Update() { if (dirty && model) Rebuild(); }
#endif
        /// <summary>The double doors under the portico. Nobody lets themselves into the Minister's.</summary>
        public void AddDoorways(System.Collections.Generic.List<Doorway> into)
        {
            if (!villainResidence)
                into.Add(Doorway.Local(transform, new Vector3(0, 0, 5.3f), Vector3.forward, true));
        }

        void Block(Vector3 centre, Vector3 size)
        {
            var box = model.gameObject.AddComponent<BoxCollider>();
            box.center = centre;
            box.size = size;
        }

        protected override void Sculpt()
        {
            m.WindowGlass(Lake, Sky);
#if UNITY_EDITOR
            dirty = false;
#endif
            foreach (var copy in GetComponentsInChildren<HouseGeometry>(true))
            {
                if (copy.transform.parent != transform || copy.transform == model) continue;
                copy.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(copy.gameObject);
                else DestroyImmediate(copy.gameObject);
            }
            model.gameObject.AddComponent<HouseGeometry>();
            Shell(0,0,8,10,7.8f);
            foreach (int side in Sides)
            {
                float x = 6.25f*side;
                float h = twinTowers ? 9.25f : 7.35f;
                Shell(x,.85f,4.5f,10.3f,h);
                m.Space(new(x,0,6));
                bool drive = garage && (garageOnLeft ? -1 : 1) == side;
                if (drive) CoachDoor();
                else Window(0,2.05f);
                Window(0,5.6f);
                if (balconies) Balcony(3.63f,3.7f,1);
                if (twinTowers)
                {
                    m.Oval(new(0,8.05f,.05f),new(.68f,.68f,.14f),Ivory,20);
                    m.Oval(new(0,8.05f,.16f),new(.51f,.51f,.1f),Lake,20);
                    foreach(int a in new[]{0,90})
                        m.Box(new(0,8.05f,.27f),new(1,.08f,.06f),Brass,.02f,new(0,0,a));
                }
                m.Space(new(side*8.5f,0,.85f),side*90);
                foreach(int i in new[]{-1,0,1})
                    foreach(float y in new[]{2.05f,5.6f}) Window(i*3.15f,y);
                m.Space(new(x,0,-4.3f),180);
                Window(0,2.05f);
                Window(0,5.6f);
                m.Space(new(0,0,-5),180);
                Window(side*2,2.05f);
                Window(side*2,5.6f);
                m.Space(Vector3.zero);
                Yard(side,drive);
            }
            m.Batch("Pavilions and gardens");
            Portico();
            m.Batch("Grand entrance");
            if (villainResidence) CeremonialFacade();
        }

        void Shell(float x,float z,float width,float depth,float h)
        {
            m.Space(new(x,0,z));
            Block(new(x,h/2,z),new(width,h,depth));
            m.Box(new(0,h/2,0),new(width,h,depth),Body,.08f);
            foreach(float y in new[]{.25f,3.65f,h-.2f})
                m.Box(new(0,y,0),new(width+.29f,y<1?.5f:.25f,depth+.29f),y<1?Stone:Ivory);
            foreach(int a in Sides)
                foreach(int b in Sides)
                {
                    m.Box(new(a*(width/2-.17f),h/2,b*(depth/2-.17f)),new(.5f,h,.5f),Ivory);
                    for(int i=0;i<6;i++)
                        m.Box(new(a*(width/2-.17f),.73f+i*.48f,b*(depth/2-.17f)),new(.63f,.43f,.63f),Stone);
                }
            m.Box(new(0,h,0),new(width+.68f,.25f,depth+.68f),Ivory);
            m.Box(new(0,h+.17f,0),new(width+.81f,.13f,depth+.81f),Tile);
            float rise = roof switch { Crown.Chateau => 2.82f, Crown.Copper => 2.2f, Crown.Tuscan => 1.6f, _ => .63f };
            float top = roof == Crown.Terrace ? .96f : roof == Crown.Chateau ? .54f : .14f;
            float w = width/2+.36f, d = depth/2+.36f;
            Vector3 Corner(int a,int b,float t) =>
                new(a*w*Mathf.Lerp(1,top,t),h+.22f+t*rise,b*d*Mathf.Lerp(1,top,t));
            foreach(int s in Sides)
            {
                m.Panel(Corner(-s,s,0),Corner(s,s,0),Corner(s,s,1),Corner(-s,s,1),Tile);
                m.Panel(Corner(s,s,0),Corner(s,-s,0),Corner(s,-s,1),Corner(s,s,1),Tile);
                foreach(int t in Sides)
                    m.Tube(Tile,.096f,Corner(s,t,0),Corner(s,t,1));
                for(int i=1;i<6;i++)
                {
                    float f=i/6f;
                    m.Tube(Tile,.047f,Corner(-1,s,f),Corner(1,s,f));
                    m.Tube(Tile,.047f,Corner(s,-1,f),Corner(s,1,f));
                }
            }
            m.Box(new(0,h+.24f+rise,0),new(2*w*top+.19f,.18f,2*d*top+.19f),roof==Crown.Terrace?Ivory:Tile);
            if (twinTowers && x!=0)
                m.Oval(new(0,h+rise+.54f,0),Vector3.one*.32f,Brass,16);
        }

        void Window(float x,float y)
        {
            Vector3 p = new(x,y,.11f);
            m.Box(p,new(2.18f,2.52f,.22f),Ivory,.09f);
            m.Box(p+new Vector3(0,0,.12f),new(1.85f,2.23f,.09f),Ink);
            m.Box(p+new Vector3(0,0,.18f),new(1.7f,2.08f,.07f),Lake);
            m.Box(p+new Vector3(0,.59f,.22f),new(1.7f,.87f,.04f),Sky);
            if (windows!=Glass.Picture)
            {
                m.Box(p+new Vector3(0,0,.25f),new(.09f,2.2f,.08f),Ivory);
                m.Box(p+new Vector3(0,.14f,.25f),new(1.8f,.09f,.08f),Ivory);
            }
            if (windows==Glass.Fanlight)
            {
                m.Oval(p+new Vector3(0,.91f,.02f),new(1.09f,.66f,.12f),Ivory,18);
                m.Oval(p+new Vector3(0,.91f,.15f),new(.9f,.51f,.11f),Lake,18);
                for(int a=-60;a<=60;a+=30)
                    m.Box(p+new Vector3(0,.91f,.3f),new(.057f,1,.05f),Brass,.02f,new(0,0,a));
            }
            m.Box(p+new Vector3(0,-1.24f,.08f),new(2.44f,.19f,.55f),Ivory);
        }

        void Balcony(float y,float width,float depth)
        {
            m.Box(new(0,y,depth/2),new(width,.24f,depth),Ivory);
            for(int i=0;i<=16;i++)
                m.Box(new(width*(i/16f-.5f),y+.58f,depth),new(.065f,1,.08f),Ink);
            m.Box(new(0,y+1.09f,depth),new(width+.16f,.11f,.16f),Brass);
            foreach(int s in Sides)
                m.Box(new(s*width/2,y+1.09f,depth/2),new(.12f,.11f,depth),Brass);
        }

        void CoachDoor()
        {
            m.Box(new(0,1.62f,.12f),new(3.86f,3.24f,.22f),Ivory);
            for(int i=0;i<7;i++)
                m.Box(new(0,.21f+.43f*i,.25f),new(3.53f,.425f,.14f),Oak);
            for(int i=-2;i<=2;i++)
                m.Box(new(i*.66f,2.39f,.35f),new(.54f,.31f,.09f),Sky);
        }

        void Portico()
        {
            m.Space(new(0,0,5));
            Window(0,5.72f);
            foreach(int s in Sides)
            {
                Window(s*2.58f,5.72f);
                Window(s*2.58f,2.08f);
                m.Box(new(s*.67f,1.87f,.17f),new(1.32f,3.1f,.31f),Ink);
                m.Box(new(s*.67f,1.87f,.34f),new(1.14f,2.88f,.12f),Oak);
                m.Box(new(s*.67f,2.43f,.42f),new(.86f,1.31f,.08f),Brass);
                m.Box(new(s*.67f,2.43f,.47f),new(.73f,1.18f,.06f),Lake);
                m.Box(new(s*.67f,1.04f,.43f),new(.86f,.95f,.06f),0xAA5536);
                m.Oval(new(s*.19f,1.52f,.55f),Vector3.one*.11f,Brass);
            }
            float h = portico==Entrance.Loggia ? 3.65f : 7.47f;
            if (portico!=Entrance.Temple) Balcony(3.65f,6.7f,2.62f);
            foreach(int s in Sides)
            {
                float x=s*3.06f;
                m.Space(new(x,0,7.26f));
                m.Profile(Ivory,180,(.35f,.48f,.48f,0),(.74f,.48f,.48f,0),(.89f,.32f,.32f,0),
                    (h-.53f,.25f,.25f,0),(h-.35f,.46f,.46f,0),(h,.46f,.46f,0));
                m.Box(new(0,h-.18f,0),new(.91f,.12f,.91f),Brass);
                Block(new(x,h/2,7.26f),new(.78f,h,.78f));
            }
            m.Space(new(0,0,5));
            if (portico!=Entrance.Loggia)
            {
                m.Box(new(0,h,1.44f),new(7.48f,.47f,3.04f),Ivory);
                m.Box(new(0,h+.24f,1.44f),new(7.64f,.15f,3.15f),Brass);
                if (portico==Entrance.Temple)
                {
                    m.Panel(new(-3.8f,h+.3f,2.95f),new(3.8f,h+.3f,2.95f),new(.01f,h+1.93f,2.95f),new(-.01f,h+1.93f,2.95f),Body);
                    foreach(int s in Sides)
                        m.Box(new(s*1.94f,h+1.13f,1.5f),new(4.36f,.24f,3.4f),Ivory,.05f,new(0,0,-23*s));
                    m.Oval(new(0,h+.9f,3),new(.47f,.47f,.14f),Brass,20);
                }
            }
            for(int i=0;i<3;i++)
            {
                float d=3.96f-i*.43f;
                Vector3 size=new(7.43f-i*.24f,.16f,d);
                m.Box(new(0,.08f+i*.16f,d/2),size,Ivory);
                Block(new(0,.08f+i*.16f,5+d/2),size);
            }
        }

        void Yard(int s,bool drive)
        {
            if (s<0) m.Box(new(0,.026f,10),new(3.76f,.052f,3),Stone);
            if (drive) m.Box(new(s*6.25f,.027f,8.75f),new(4.1f,.054f,5.5f),Stone);
            else
            {
                m.Box(new(s*6.3f,.56f,10.7f),new(7.6f,1.12f,1),Moss,.28f);
                Block(new(s*6.3f,.56f,10.7f),new(7.6f,1.12f,1));
                for(int i=0;i<9;i++)
                {
                    var p = new Vector3(s*(3.1f+i*.79f),1.08f,10.7f);
                    m.Oval(p,new(.56f,.32f,.49f),Leaf);
                    if(garden==Garden.Roses)
                        m.Oval(p+Vector3.up*.3f,Vector3.one*.19f,i%2==0?0xF95068:Ivory);
                }
            }
            foreach(float x in new[]{2.4f,9.35f})
            {
                var p=new Vector3(s*x,0,10.7f);
                m.Box(p+Vector3.up*.68f,new(.74f,1.36f,.74f),Ivory);
                m.Box(p+Vector3.up*1.35f,new(.92f,.17f,.92f),Stone);
                float h = garden==Garden.Cypress ? 1.48f : .56f;
                m.Oval(p+Vector3.up*(1.41f+h),new(.63f,h,.63f),garden==Garden.Urns?Brass:Moss,14);
                Block(p+Vector3.up*.75f,new(.76f,1.5f,.76f));
            }
        }
    }
}
