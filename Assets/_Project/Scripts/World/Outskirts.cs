using System.Collections.Generic;
using UnityEngine;

namespace ProteinUnderground.World
{
    public sealed partial class Outskirts : GeneratedModel
    {
        const int Pine = 0x315952, Sage = 0x527c68, Butter = 0xffda86, Cream = 0xffe7be;
        static readonly string[] Walls = { "Wall_W", "Wall_N_West", "Wall_N_East",
            "Wall_E_North", "Wall_E_South", "Wall_S_West", "Wall_S_East" };
        static readonly string[] Originals = new List<string>(Walls) { "FenceSection" }.ToArray();

        // Follow the country side of the wall from Willow Green to the east of Maple Heights.
        // Each segment faces into the playable area along its local +Z axis.
        static readonly Vector2[] Edge = {
            new(-93,-64), new(-93,-78), new(-44,-86), new(-16,-108), new(1,-139),
            new(-1,-170), new(10,-176), new(53,-176), new(62,-164), new(64,-123),
            new(79,-94), new(93,-74), new(97,-24), new(97,77), new(76,87),
            new(44,86), new(31,76), new(31,64)
        };
        const int Tunnel = 14; // the segment that crosses the rail tunnel

        protected override string[] PlaceholderNames => Originals;
        public void Rebuild() => RebuildModel();

        internal override void AddWalls(List<BoxCollider> into)
        {
            foreach (var id in Walls)
                if (transform.Find(id) is { } wall && wall.TryGetComponent<BoxCollider>(out var box)) into.Add(box);
        }

        protected override void Sculpt()
        {
            foreach (string id in Walls)
            {
                var wall = transform.Find(id);
                if (!wall) continue;
                var size = wall.localScale;
                m.Space(wall.localPosition - Vector3.up * size.y / 2, size.z > size.x ? -90 : 0);
                Rampart(Mathf.Max(size.x, size.z));
                m.Batch(id + " • garden wall");
            }
            Gatehouse();
            Gate();
            Shortcut();
            for (int i = 1; i < Edge.Length; i++)
            {
                if (i == Tunnel) continue;
                Bank(Edge[i-1], Edge[i]);
            }
            // The bank stops at both sides of the old rail tunnel (RailYard.Portal fills the gap).
            Bank(Edge[Tunnel-1], new(92.9f,78.95f));
            Bank(new(83.1f,83.6f), Edge[Tunnel]);
            Bridleway();
        }

        void Rampart(float width)
        {
            int n = Mathf.CeilToInt(width / 8);
            float pitch = (width - 1) / n;
            m.Box(new(0,3,0), new(width,6,1), 0xe6bc89, .08f);
            m.Box(new(0,.68f,0), new(width,1.4f,1.12f), 0xa95f47, .05f);
            m.Box(new(0,1.42f,0), new(width,.18f,1.24f), Cream);
            m.Box(new(0,5.64f,0), new(width,.3f,1.14f), Sage);
            m.Box(new(0,5.96f,0), new(width,.36f,1.44f), Pine, .09f);
            for (int i = 0; i <= n; i++)
            {
                float x = pitch * (i - n * .5f);
                m.Box(new(x,3,0), new(.96f,6.1f,1.32f), 0xc3835d, .07f);
                m.Box(new(x,.69f,0), new(1.14f,1.43f,1.5f), 0x8c5141);
                m.Box(new(x,5.84f,0), new(1.24f,.42f,1.61f), Cream);
                m.Box(new(x,6.16f,0), new(1.39f,.36f,1.78f), Pine,.09f);
                if (i == n) break;
                foreach (int s in new[] { -1, 1 })
                {
                    m.Box(new(x+pitch/2,3.48f,s*.5f),new(pitch-1.42f,3.54f,.08f),0xf1d3a5);
                    for (int j = 0; j < 4; j++)
                        m.Box(new(x+1+j*.78f,.33f+(j%2)*.36f,s*.56f),new(.72f,.29f,.055f),
                            j%2==0 ? 0xcc7a58 : 0x965441,0);
                    if (i%3==0)
                    {
                        m.Box(new(x,4.22f,s*.73f),new(.5f,.93f,.26f), Pine);
                        m.Box(new(x,4.22f,s*.89f),new(.36f,.61f,.19f), Butter);
                        m.Box(new(x,4.67f,s*.84f),new(.68f,.15f,.63f),Pine);
                    }
                    if (i%3==1) continue;
                    for (int j=0;j<5;j++)
                    {
                        float h = .47f + .58f * (1+Mathf.Sin(i*3+j*1.5f));
                        m.Oval(new(x+1+j*.61f,5.92f-h*.45f,s*.62f),new(.65f,h*.74f,.34f),
                            j%2==0 ? 0x558347 : 0x80a64c,8);
                    }
                }
            }
        }

        void Shortcut()
        {
            var fence = transform.Find("FenceSection");
            if (!fence) return;
            foreach (Transform section in fence)
            {
                var size = section.localScale;
                m.Space(fence.localPosition + section.localPosition,section.localEulerAngles.y);
                if (section.name == "Post")
                {
                    m.Box(Vector3.zero,size,Pine);
                    m.Box(new(0,size.y/2,0),new(.31f,.22f,.31f),Butter);
                    continue;
                }
                foreach (int s in new[]{ -1,1 })
                {
                    m.Box(new(0,s*(size.y/2-.1f),0),new(.16f,.2f,size.z),Pine);
                    m.Box(new(0,0,s*(size.z/2-.06f)),new(.12f,size.y,.12f),Sage);
                }
                int bars = Mathf.CeilToInt(size.z/.29f);
                for (int i=1;i<bars;i++)
                    m.Box(new(0,0,size.z*(i/(float)bars-.5f)),new(.08f,size.y,.08f),Pine,0);
            }
            m.Batch("Rail yard • open side gate");
        }

        void Gatehouse()
        {
            m.Space(new(0,0,-64));
            m.Box(new(0,5.49f,0),new(14.6f,.28f,5.4f),Pine,.08f);
            m.Box(new(0,5.69f,0),new(14,.2f,5),Sage);
            foreach (int s in new[]{ -1,1 })
            {
                float x = s*5.5f;
                m.Box(new(x,1.6f,0),new(3.02f,3.21f,3.02f),0xd68a59);
                m.Box(new(x,3.25f,0),new(3.5f,.24f,3.5f),Pine);
                m.Box(new(x-s*1.53f,2,0),new(.1f,1.4f,2.56f),0x375963);
                foreach (int side in new[]{ -1,1 })
                {
                    m.Box(new(x,2,side*1.53f),new(2.62f,1.58f,.12f),Cream);
                    for (int j=-1;j<=1;j++)
                        m.Box(new(x+j*.82f,2,side*1.61f),new(.73f,1.36f,.08f),0x385660);
                    m.Box(new(x,1.18f,side*1.62f),new(2.86f,.16f,.34f),Pine);
                }
            }
            m.Batch("Checkpoint • ticket windows");
        }

        void Bank(Vector2 a, Vector2 b)
        {
            var d = b-a;
            float length = d.magnitude;
            float yaw = -Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg;
            Vector3 start = new(a.x,0,a.y);
            m.Space(start,yaw);
            bool rail = a.x == 97 && b.x == 97;
            // Solid cores overlap at bends and continue below the turf.
            var core = new GameObject(rail ? "Rail fence" : "Rock bank") { hideFlags = HideFlags.DontSave }.transform;
            core.SetParent(model,false);
            core.localPosition = start;
            core.localRotation = Quaternion.Euler(0,yaw,0);
            var box = core.gameObject.AddComponent<BoxCollider>();
            box.center = new(length/2,1.7f,rail ? 0 : -1.1f);
            box.size = new(length+.6f,4,rail ? .3f : 3.2f);

            int n = Mathf.CeilToInt(length / (rail ? 3.2f : 4.3f));
            float pitch = length/n;
            for (int i=0;i<n;i++)
            {
                float x = (i+.5f)*pitch;
                float wave = Mathf.Sin(x*1.8f+a.y);
                if (rail)
                {
                    m.Box(new(x,1.75f,0),new(pitch+.02f,3.5f,.14f),0x436365,0);
                    m.Box(new(i*pitch,1.85f,0),new(.26f,3.8f,.34f),0x263f43);
                    m.Box(new(x,3.45f,0),new(pitch,.23f,.26f),0xe1ab59,0);
                    for (int j=0;j<6;j++)
                        m.Box(new(x+pitch*(j-2.5f)/6,1.7f,.08f),new(.22f,3.34f,.1f),0x537578,0);
                }
                else
                {
                    float h = 4.14f+.55f*wave;
                    m.Box(new(x-.6f,h*.41f,.15f),new(2.37f,h*.98f,1.04f),
                        i%2==0 ? 0xa3937f : 0x8e8174,.36f,new(0,0,5*wave));
                    for (int j=0;j<3;j++)
                        m.Oval(new(x+j*.66f-1.7f,.22f,.88f),new(.64f,.48f+wave*.19f,.49f),
                            j==1 ? 0xb0a38e : 0x786e64,8);
                    m.Box(new(x,h/2-.16f,-1.46f),new(pitch+1,h+.35f,3.86f),i%2==0 ? 0x8e8072 : 0xa0927e,.55f);
                    m.Oval(new(x,h-.04f,-1.78f),new(pitch*.87f,1.1f,2.65f),i%3==0 ? 0x729946 : 0x94b650,10);
                    m.Oval(new(x+.66f,.54f,.23f),new(1.57f,1+wave*.39f,.95f),i%2==0 ? 0x51763c : 0x698c41,8);
                }
                if (i%3==0 && a.y < 76 && a.x > -93)
                    m.Oval(new(x,-1,-23),new(21,12+wave*5,18),i%2==0 ? 0x668967 : 0x799958,12);
                if (a.x == 31) continue;
                Fir(x,-5+wave*2,7+wave*2);
                if (i%2==0 && a.y < 76) Fir(x+2,-10,10-wave*3);
            }
            m.Batch(core.name + " • woodlands");
        }

        void Fir(float x,float z,float h)
        {
            m.Box(new(x,h*.26f,z),new(.55f,h*.54f,.55f),0x624836,0);
            for (int i=0;i<3;i++)
                m.Oval(new(x,h*(.43f+.17f*i),z),new(h*(.26f-.05f*i),h*.29f,h*(.26f-.05f*i)),
                    i==0 ? Pine : i==1 ? 0x407354 : 0x578954,8);
        }

        void Bridleway()
        {
            Vector2[] path = { new(23,-115), new(45,-101), new(65,-80), new(74,-63),
                new(76,-35), new(71,-11), new(74,12), new(73,26), new(68,40), new(64,40) };
            // Share the two edge vertices at every bend so no road surfaces overlap.
            Vector3 left = default, right = default;
            for (int i=0;i<path.Length;i++)
            {
                var dir = (path[Mathf.Min(i+1,path.Length-1)] - path[Mathf.Max(0,i-1)]).normalized;
                Vector3 center = new(path[i].x,.014f,path[i].y);
                Vector3 side = new Vector3(-dir.y,0,dir.x)*1.8f;
                if (i>0) m.Panel(right,left,center+side,center-side,0xc49c63);
                left = center+side;
                right = center-side;
            }
            for (int i=1;i<path.Length;i++)
            {
                var p = path[i-1];
                var d = path[i]-p;
                m.Space(new(p.x,0,p.y),-Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
                for (float x=2;x<d.magnitude;x+=3.7f)
                {
                    float s = Mathf.Sin(x+i) > 0 ? 1 : -1;
                    m.Oval(new(x,.012f,.98f*s),new(.45f,.015f,.16f),0xb18a54,8);
                    m.Oval(new(x,.035f,2.2f*s),new(.32f,.19f,.24f),0xb3ad8d,8);
                    for (int j=0;j<4;j++)
                        m.Oval(new(x+j*.16f,.14f,(2.55f+.14f*(j%2))*s),new(.1f,.29f,.12f),
                            j%2==0 ? 0x528735 : 0x93b33e,6,new(0,0,25-j*15));
                }
            }
            m.Batch("Old rail trail");

            foreach (Vector2 p in new Vector2[] { new(-72,-71), new(-54,-76), new(-32,-78),
                new(-18,-93), new(-3,-107), new(18,-75), new(28,-91), new(44,-74),
                new(55,-111), new(84,-54), new(69,-39), new(83,-14), new(80,4), new(51,74) })
            {
                m.Space(new(p.x,0,p.y));
                for (int j=-1;j<=1;j++)
                {
                    float h = 5.6f+Mathf.Sin(p.x+j)*1.25f;
                    float z = j==0 ? 2 : 0;
                    m.Box(new(j*3,h*.4f,z),new(.65f,h*.8f,.65f),0x684834,.12f);
                    var trunk = model.gameObject.AddComponent<BoxCollider>();
                    trunk.center = new(p.x+j*3,h*.4f,p.y+z);
                    trunk.size = new(.65f,h*.8f,.65f);
                    m.Oval(new(j*3,h,z),new(2.83f,2.85f,2.64f),j==0 ? 0x87a943 : 0x54823d,10);
                    m.Oval(new(j*3+1,h+.94f,z+1),new(2,2.06f,2),j==0 ? 0xb2c34c : 0x76a248,10);
                    m.Oval(new(j*3-.6f,.35f,z),new(1.43f,.83f,1.25f),0x578739,8);
                    for (int k=0;k<5;k++)
                        m.Oval(new(j*3-1.7f+k*.48f,.37f+.22f*(k%2),z+1.09f),new(.15f,.14f,.15f),
                            k%2==0 ? Butter : Cream,6);
                }
            }
            m.Batch("Orchard margins");
        }
    }
}
