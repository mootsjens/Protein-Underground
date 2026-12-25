using System;
using UnityEngine;

namespace ProteinUnderground.World
{
    // The origin is at ground level, in the middle of the 10 x 8 main building.
    // Each elevation is drawn facing local +Z, just like Edda's cottage.
    [ExecuteAlways, SelectionBase, AddComponentMenu("Protein Underground/Modular House")]
    public sealed partial class ModularHouse : GeneratedModel
    {
        public enum Wall { Clapboard, BoardAndBatten, Brick, Stucco, HalfTimber, Shingles }
        public enum Roof { ClayGable, LowMetal, Gambrel, Hip, Saltbox }
        public enum Window { Shutters, SixPane, Picture, Round, Awning, Twin }
        public enum Door { Cottage, Panelled, Porthole, Craftsman }
        public enum Garage { None, Carriage, RollUp, Carport }
        public enum Porch { None, Steps, Canopy, Gabled, Veranda }
        public enum Paint { Honey, Sage, Sky, Coral, Lavender, Milk, Cranberry, Teal, Apricot, Denim }
        public enum Gutter { None, Copper, White, Charcoal }
        public enum Chimney { None, Brick, Stone, IronFlue }
        public enum Fence { None, Picket, Ranch, GardenWall }
        [Flags] public enum Detail { None = 0, Lanterns = 1, Flowers = 2, Mailbox = 4, Shrubs = 8, Pennants = 16 }

        [Header("House")]
        public bool twoStoreys = true;
        public Wall walls;
        public Paint paint;
        public Roof roof;
        public Window windows;
        public Door door;
        [Header("Extensions")]
        public Porch porch = Porch.Canopy;
        public Garage garage = Garage.Carriage;
        public bool garageOnLeft;
        [Header("Finishing touches")]
        public Gutter gutters = Gutter.Copper;
        public Chimney chimney = Chimney.Brick;
        public Fence fence = Fence.Picket;
        public Detail decorations = Detail.Flowers | Detail.Lanterns | Detail.Mailbox | Detail.Shrubs;

        const int Ivory = 0xFFF1C7, Cream = 0xEBD4A0, Pine = 0x235050, Sage = 0x509282;
        const int Glass = 0x467489, Sky = 0x78ABBA, Gold = 0xFFBC35, Iron = 0x344052;
        const int Wood = 0x995B38, Oak = 0xB97945, Brick = 0xAC4235, Clay = 0xCF553A, Slate = 0x39576B;
        const int Stone = 0x98887B, Leaf = 0x568D47, Moss = 0x366541;
        static readonly int[] Colours = { 0xE9B865, 0x89AB84, 0x88B7CE, 0xD77B60, 0xAE99C5,
            0xF1DFBA, 0xAC4D52, 0x458989, 0xEBA573, 0x577390 };
        static readonly int[] Sides = { -1, 1 };
        public static Color32 Swatch(Paint value)
        {
            int c = Colours[(int)value];
            return new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);
        }

        protected override string[] PlaceholderNames => Array.Empty<string>();
        protected override bool HidesPeople => true;
        float Height => twoStoreys ? 6 : 3.25f;
        int Side => garageOnLeft ? -1 : 1;
        bool Has(Detail item) => (decorations & item) != 0;
        int colour, light, shade;
        static int Tint(int rgb, int delta)
        {
            int Channel(int shift) => Mathf.Clamp(((rgb >> shift) & 255) + delta, 0, 255) << shift;
            return Channel(16) | Channel(8) | Channel(0);
        }

        /// <summary>Apply configuration changes made by placement scripts.</summary>
        public void Rebuild() => RebuildModel();

#if UNITY_EDITOR
        // Mesh creation must happen outside Unity's serialization callback.
        bool dirty;
        void OnValidate() => dirty = true;
        void Update()
        {
            if (dirty && model) Rebuild();
        }
#endif

        protected override void Sculpt()
        {
            m.WindowGlass(Glass, Sky);
#if UNITY_EDITOR
            dirty = false;
#endif
            // Duplicating the root can copy transient renderers without the generator's
            // non-serialized ownership list. Discard those copies before making new parts.
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i);
                if (child == model || !child.TryGetComponent<HouseGeometry>(out _)) continue;
                child.gameObject.SetActive(false);
                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }
            model.gameObject.AddComponent<HouseGeometry>();
            colour = Colours[(int)paint];
            light = Tint(colour, 14);
            shade = Tint(colour, -23);
            Block(new(0, Height / 2, 0), new(10.2f, Height, 8.2f));
            foreach (int s in Sides)
            {
                m.Space(new(0, 0, 4 * s), s > 0 ? 0 : 180);
                Elevation(10, s > 0, false);
                m.Space(new(5 * s, 0, 0), 90 * s);
                Elevation(8, false, garage != Garage.None && Side == s);
            }
            m.Space(Vector3.zero);
            foreach (int x in Sides)
            foreach (int z in Sides)
                m.Box(new(x * 5, Height / 2, z * 4), new(.29f, Height, .29f), Ivory);
            m.Batch("Painted walls and windows");
            BuildRoof();
            m.Batch("Roof and rainwater fittings");
            m.Space(new(0, 0, 4));
            Entrance();
            BuildPorch();
            m.Batch("Entrance");
            if (garage != Garage.None) BuildGarage();
            Garden();
            m.Batch("Garden and extensions");
        }

        /// <summary>The front door, on the porch side.</summary>
        public void AddDoorways(System.Collections.Generic.List<Doorway> into) =>
            into.Add(Doorway.Local(transform, new Vector3(0, 0, 4.25f), Vector3.forward, true));

        void Block(Vector3 center, Vector3 size)
        {
            var box = model.gameObject.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
        }

        void Elevation(float width, bool front, bool attached)
        {
            m.Box(new(0, Height / 2, -.11f), new(width, Height, .22f), colour, 0);
            m.Box(new(0, .17f, .02f), new(width, .34f, .2f), Stone);
            if (twoStoreys) m.Box(new(0, 3.08f, .062f), new(width, .16f, .18f), Cream);
            m.Box(new(0, Height - .11f, .04f), new(width, .24f, .24f), Ivory);
            float h = Height - .45f;
            if (walls == Wall.Clapboard)
            {
                int rows = Mathf.CeilToInt(h / .3f);
                float step = h / rows;
                for (int i = 0; i < rows; i++)
                    m.Box(new(0, .32f + (i+.5f)*step, .019f), new(width, step+.018f, .075f),
                        i%3 == 0 ? light : colour, .016f, new(-6,0,0));
            }
            else if (walls == Wall.BoardAndBatten || walls == Wall.HalfTimber)
            {
                int count = walls == Wall.BoardAndBatten ? (int)(width * 2) : width == 10 ? 3 : 2;
                int trim = walls == Wall.BoardAndBatten ? light : Wood;
                for (int i = 1; i < count; i++)
                    m.Box(new(width*(i/(float)count-.5f), Height/2, .04f), new(.115f, Height, .11f), trim);
                if (walls == Wall.HalfTimber)
                {
                    foreach (int s in Sides)
                    for (int level = 0; level < (twoStoreys ? 2 : 1); level++)
                        m.Box(new(s*(width/2-.49f), 2.37f+level*2.82f, .043f),
                            new(.15f, 1.6f, .1f), Wood, .02f, new(0,0,-s*36));
                    m.Box(new(0, Height-.27f,.04f), new(width,.15f,.12f), Wood);
                }
            }
            else if (walls == Wall.Stucco)
            {
                foreach (int s in Sides)
                for (int i = 0; i < (int)(Height/.4f); i++)
                    m.Box(new(s*(width/2-.23f), .21f+.4f*i,.03f), new(i%2==0?.64f:.44f,.38f,.12f), Cream);
            }
            else
            {
                bool brick = walls == Wall.Brick;
                int rows = Mathf.CeilToInt(h / (brick ? .235f : .34f));
                float step = h / rows, span = brick ? .66f : .45f;
                for (int row = 0; row < rows; row++)
                for (float x = -width/2 - row%2 * span/2; x < width/2; x += span)
                {
                    float a = Mathf.Max(x,-width/2), b = Mathf.Min(x+span,width/2);
                    if (b-a < .06f) continue;
                    int tone = (row*7 + Mathf.RoundToInt(x/span)) % 5;
                    m.Box(new((a+b)/2,.32f+(row+.5f)*step,.03f), new(b-a-.018f,step-.015f,.058f),
                        tone == 0 ? light : tone == 1 ? shade : colour, 0, new(brick ? 0 : -8,0,0));
                }
            }
            int bays = width == 10 ? 3 : 2;
            for (int i = 0; i < bays; i++)
            {
                float x = (i - (bays-1)*.5f) * (bays == 3 ? 3.2f : 3.9f);
                if (!attached && !(front && i == 1)) Glazing(x, 1.64f, true);
                if (twoStoreys) Glazing(x, 4.57f, false);
            }
        }
    }
}
