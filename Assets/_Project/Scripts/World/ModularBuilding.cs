using System;
using UnityEngine;

namespace ProteinUnderground.World
{
    // Urban blocks use the house palette, with independent street and service elevations.
    [ExecuteAlways, SelectionBase, AddComponentMenu("Protein Underground/Modular Building")]
    public sealed partial class ModularBuilding : GeneratedModel
    {
        [Flags] public enum Street { None=0, Front=1, Right=2, Back=4, Left=8 }
        public enum Frontage { Shops, Apartments, Workshops, Mixed }
        public enum Finish { Masonry, PaintedBoards, Plaster, Timber }
        public enum Skyline { Stepped, Gables, Cornice, Mansard }
        public enum Glazing { Sash, Shutters, Arched, Factory }
        public enum Trim { Pine, Cranberry, Navy, Ochre, Plum }
        public enum Rooftop { Chimneys, WaterTower, Vents, None }

        [Header("Lot in metres")]
        [Range(7,48)] public float width = 16;
        [Range(7,48)] public float depth = 12;
        [Range(6,24)] public float height = 10;
        public Street streets = Street.Front;
        [Header("Architecture")]
        public Frontage frontage = Frontage.Mixed;
        public Finish finish;
        public Skyline roof;
        public Glazing windows;
        public Rooftop rooftop;
        public ModularHouse.Paint paint = ModularHouse.Paint.Honey;
        public ModularHouse.Paint secondary = ModularHouse.Paint.Sage;
        public Trim trim;
        public bool flowerBoxes = true;
        public bool balconies = true;
        [Range(0,99)] public int variation;
        [Header("Existing street fixtures")]
        [Tooltip("Leave the first nine metres of the west wall clear for Fern's counter.")]
        public bool coop;
        [Tooltip("Local X on the east or west elevation to leave free of projecting canopies.")]
        public Street billboardSide;
        public float billboardOffset;

        static readonly int[] Inks = { 0x205951, 0xA43942, 0x324961, 0xB45C27, 0x623D59 };
        const int Cream = 0xFFF1C7, Gold = 0xFFC354, Stone = 0x90847C, Slate = 0x39576B,
            Iron = 0x2B3A49, Glass = 0x396779, Sky = 0x79B1BE, Oak = 0xBA7546, Clay = 0xBC4F37;
        static int Paint(ModularHouse.Paint tone)
        {
            var c = ModularHouse.Swatch(tone);
            return (c.r << 16) | (c.g << 8) | c.b;
        }
        static int Shade(int colour, int delta)
        {
            int Channel(int shift) => Mathf.Clamp(((colour >> shift) & 255) + delta,0,255);
            return (Channel(16)<<16) | (Channel(8)<<8) | Channel(0);
        }
        protected override string[] PlaceholderNames => Array.Empty<string>();
        protected override bool HidesPeople => true;
        public void Rebuild() => RebuildModel();
#if UNITY_EDITOR
        bool dirty;
        void OnValidate() => dirty = true;
        void Update() { if (dirty && model) Rebuild(); }
#endif
        protected override void Sculpt()
        {
            m.WindowGlass(Glass, Sky);
#if UNITY_EDITOR
            dirty = false;
#endif
            for (int i = transform.childCount-1; i >= 0; i--)
            {
                var child = transform.GetChild(i);
                if (child == model || !child.TryGetComponent<HouseGeometry>(out _)) continue;
                child.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }
            model.gameObject.AddComponent<HouseGeometry>();
            width = Mathf.Clamp(width,7,48);
            depth = Mathf.Clamp(depth,7,48);
            height = Mathf.Clamp(height,6,24);
            if (premises == Site.None)
            {
                var body = model.gameObject.AddComponent<BoxCollider>();
                body.center = Vector3.up * (height/2);
                body.size = new(width,height,depth);
            }
            else if (premises == Site.Laundrette) BuildLaundrette();
            else if (premises == Site.Diner) BuildDiner();
            else if (premises == Site.RationDepot) BuildRationDepot();
            else BuildPremises();
            var cap = model.gameObject.AddComponent<BoxCollider>();
            cap.center = Vector3.up * (height+.15f);
            cap.size = new(width*1.02f,.3f,depth*1.02f);

            for (int i=0; i<4; i++)
            {
                var face = (Street)(1<<i);
                float span = i%2==0 ? width : depth;
                float radius = (i%2==0 ? depth : width)/2;
                var turn = Quaternion.Euler(0,i*90,0);
                int bays = Mathf.Max(1,Mathf.RoundToInt(span/8.8f));
                float bay = span/bays;
                for (int j=0;j<bays;j++)
                {
                    float x = (j+.5f)*bay-span/2;
                    m.Space(turn * new Vector3(x,0,radius),i*90);
                    bool sign = (billboardSide & face)!=0 && Mathf.Abs(x-billboardOffset)<bay/2+3.2f;
                    bool shop = coop && face==Street.Left && j==0;
                    Elevation(bay,variation+i*7+j,(streets & face)!=0,sign,shop, IsEntrance(i,j,bays));
                }
                m.Batch(face + " elevation");
            }
            RoofDeck();
            m.Batch("Roof and fittings");
        }

        enum Ground { Lobby, Store, Workshop }

        Ground Front(int id, bool street)
        {
            bool retail = frontage==Frontage.Shops || (frontage==Frontage.Mixed && id%3!=1);
            if (street && retail) return Ground.Store;
            return frontage==Frontage.Workshops || (!street && id%3==1) ? Ground.Workshop : Ground.Lobby;
        }

        /// <summary>The ground-floor door of every bay, where Store, Workshop and Lobby draw it.</summary>
        public void AddDoorways(System.Collections.Generic.List<Doorway> into)
        {
            for (int i=0; i<4; i++)
            {
                var face = (Street)(1<<i);
                float span = i%2==0 ? width : depth;
                float radius = (i%2==0 ? depth : width)/2;
                var turn = Quaternion.Euler(0,i*90,0);
                int bays = Mathf.Max(1,Mathf.RoundToInt(span/8.8f));
                float bay = span/bays;
                for (int j=0;j<bays;j++)
                {
                    if (IsEntrance(i,j,bays)) continue;
                    if (coop && face==Street.Left && j==0) continue; // Fern's counter, not a door
                    int id = variation+i*7+j;
                    var kind = Front(id,(streets & face)!=0);
                    float door = kind == Ground.Store ? -(id%2==0 ? 1 : -1)*bay*.31f
                        : kind == Ground.Workshop ? -bay*.308f : 0;
                    float x = (j+.5f)*bay-span/2 + door;
                    // Apartment lobbies are homes; shop and workshop doors are errands.
                    into.Add(Doorway.Local(transform,turn*new Vector3(x,0,radius+.2f),turn*Vector3.forward,kind == Ground.Lobby));
                }
            }
        }

        void Elevation(float w, int id, bool street, bool sign, bool shop, bool entrance)
        {
            int wall = Paint(id%2==0 ? paint : secondary);
            int accent = Inks[((int)trim + id%3)%Inks.Length];
            float baseY = shop ? 4.04f : 3.56f;
            int floors = Mathf.Max(1,Mathf.RoundToInt((height-baseY)/2.95f));
            float rise = (height-baseY)/floors;
            if (entrance)
            {
                m.Box(new(0,(height+2.65f)/2,-.13f),new(w,height-2.65f,.26f),wall,0);
                // The shops on Main Street have real windows there, and build them themselves.
                if (!IsShopfront) for (int side=-1; side<=1; side+=2)
                    m.Box(new(side*(w+2.8f)/4,1.325f,-.13f),new((w-2.8f)/2,2.65f,.26f),wall,0);
            }
            else m.Box(new(0,height/2,-.13f),new(w,height,.26f),wall,0);
            if (finish==Finish.PaintedBoards)
            {
                for(float y=baseY+.2f;y<height;y+=.36f)
                    m.Box(new(0,y,.009f),new(w,.037f,.03f),Shade(wall,-29),0);
            }
            if (finish==Finish.Masonry)
            {
                for(int row=0; row<(height-baseY)/.42f; row++)
                {
                    float x = ((id+row*7)%13-6)*w/16;
                    m.Box(new(x,baseY+.22f+row*.42f,.012f),new(.61f,.21f,.035f),Shade(wall,row%3==0?18:-15),0);
                }
            }
            if (shop) CoopTrim();
            else if (!entrance)
            {
                m.Box(new(0,.23f,.035f),new(w,.46f,.14f),Stone);
                var kind = Front(id,street);
                if (kind == Ground.Store) Store(w,id,accent,!sign);
                else if (kind == Ground.Workshop) Workshop(w,accent);
                else Lobby(w,accent,street && !sign);
            }
            for (int s=-1; s<=1; s+=2)
            {
                float x = s*(w/2-.11f);
                m.Box(new(x,height/2,.038f),new(.21f,height,.145f),finish==Finish.Timber ? Oak : Cream);
                if (finish==Finish.Masonry && !shop)
                    for(int j=0;j<7;j++)
                        m.Box(new(x-s*.08f,.27f+j*.5f,.115f),new(j%2==0?.39f:.28f,.44f,.12f),Cream,.018f);
            }
            m.Box(new(0,baseY,.06f),new(w,.17f,.23f),Cream);
            if (!shop) m.Box(new(0,baseY-.15f,.07f),new(w,.13f,.18f),accent);
            int panes = Mathf.Max(2,Mathf.RoundToInt(w/3.05f));
            for(int floor=0;floor<floors;floor++)
            {
                float y = baseY+(floor+.5f)*rise;
                if (floor>0 && finish==Finish.Timber)
                    m.Box(new(0,y-rise/2,.05f),new(w,.14f,.12f),Oak,0);
                for(int k=0;k<panes;k++)
                {
                    float x = w*((k+.5f)/panes-.5f);
                    bool fancy = street && !(sign && floor==0);
                    Window(x,y,accent,fancy && balconies && (floor+id)%3==0 && k==panes/2,
                        fancy && flowerBoxes && floor==0 && (k+id)%2==0);
                    if (finish==Finish.Timber && k>0)
                        m.Box(new(x-w/(2*panes),y,.04f),new(.12f,rise,.12f),Oak,0);
                }
            }
            Crown(w,id,wall,accent,street);
        }
    }
}
