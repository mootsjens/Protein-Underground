using ProteinUnderground.Economy;
using UnityEngine;

namespace ProteinUnderground.World
{
    // The duck pond. The ground is flat, so the pond is a low earth bank holding real water: you climb over and wade in.
    public sealed partial class WillowGreen
    {
        const int Mud=0x4B4632, Reed=0x7D9A4A, Bulrush=0x6B4128, Straw=0xE0BC62, Egg=0xDCE8DF;
        const float BankOut=4.4f, BankTop=3.7f, BankFoot=2.85f, BankHeight=.54f;
        /// <summary>The middle of the pond, and the ducks' islet as seen from there.</summary>
        public static readonly Vector3 PondCentre=new(0,0,-11.75f), Islet=new(-.95f,0,.95f);
        const float JettyHalf=.7f, JettyEnd=-1.85f, JettyStart=-4.85f, Deck=.72f;

        static Vector3 Shore(float angle,float radius,float y)
        {
            float r=radius*WillowPond.Lobe(angle);
            return new(Mathf.Sin(angle)*r,y,Mathf.Cos(angle)*r);
        }

        static Vector3 FollowShore(Vector3 p)
        {
            float lobe=WillowPond.Lobe(Mathf.Atan2(p.x,p.z));
            return new(p.x*lobe,p.y,p.z*lobe);
        }

        GameObject PondSolid(string name)
        {
            var go=new GameObject(name){hideFlags=HideFlags.DontSave};
            go.transform.SetParent(model,false);
            go.transform.localPosition=PondCentre;
            return go;
        }

        void PondBlock(string name,Vector3 centre,Vector3 size)
        {
            var box=PondSolid(name).AddComponent<BoxCollider>();
            box.center=centre;
            box.size=size;
        }

        void Pond()
        {
            m.Space(PondCentre);
            m.Profile(Mud,180,FollowShore,(.03f,3.1f,3.1f,0),(.031f,.01f,.01f,0));
            m.Profile(Mud,180,FollowShore,(.44f,3.543f,3.543f,0),(.2f,3.165f,3.165f,0),(0,BankFoot,BankFoot,0));
            m.Profile(Grass,180,FollowShore,(0,BankOut,BankOut,0),(BankHeight*.8f,3.88f,3.88f,0),(BankHeight,BankTop,BankTop,0),
                (.44f,3.543f,3.543f,0));
            for(int i=0;i<34;i++)
            {
                float a=i*Mathf.PI/17;
                if(Mathf.Abs(Mathf.Sin(a))<.3f && Mathf.Cos(a)<0) continue; // the jetty
                m.Oval(Shore(a,3.62f+.07f*(i%3),.46f+.02f*(i%2)),new(.33f+.05f*(i%4),.15f+.03f*(i%3),.24f),
                    i%3==0?0xB9AE98:i%3==1?0x9D9991:0x86877F,12,new(0,a*Mathf.Rad2Deg,0));
            }
            // Bulrushes in the shallows. The open side is left for looking (and walking) in.
            foreach(float side in new[]{.35f,1.15f,2.0f,4.55f,5.3f})
                for(int i=0;i<7;i++)
                {
                    var foot=Shore(side+(i-3)*.055f,2.95f+.17f*(i*5%4),.1f);
                    float h=.95f+.17f*(i*3%5);
                    var lean=new Vector3(.05f*(i%3-1),h,.05f*(i%2));
                    m.Tube(Reed,.018f,foot,foot+lean);
                    if(i%2==0) m.Oval(foot+lean,new(.045f,.15f,.045f),Bulrush,8);
                }
            // The islet with the ducks' nest: out of reach from the bank.
            m.Oval(Islet+Vector3.up*.2f,new(.72f,.42f,.66f),Grass,18);
            m.Oval(Islet+Vector3.up*.16f,new(.86f,.34f,.79f),Mud,18);
            for(int i=0;i<14;i++)
            {
                float a=i*Mathf.PI/7;
                m.Oval(Islet+new Vector3(Mathf.Sin(a)*.29f,.64f,Mathf.Cos(a)*.27f),new(.17f,.06f,.055f),i%2==0?Straw:0xC49A48,8,
                    new(0,a*Mathf.Rad2Deg+12*(i%3),7*(i%2)));
            }
            m.Oval(Islet+Vector3.up*.6f,new(.27f,.045f,.25f),0xC49A48,12);
            for(int i=0;i<5;i++)
                m.Tube(Reed,.017f,Islet+new Vector3(-.42f+.05f*i,.45f,-.32f+.07f*(i%3)),Islet+new Vector3(-.52f+.09f*i,1.15f+.12f*(i%3),-.38f));
            for(int i=0;i<7;i++)
            {
                float a=.75f+i*.82f, r=1.55f+.37f*(i*2%4);
                var p=new Vector3(Mathf.Sin(a)*r+.5f,WillowPond.Level+.012f,Mathf.Cos(a)*r);
                if((p-Islet).magnitude<1.25f || Mathf.Abs(p.x)<1.1f && p.z<-1.3f) continue;
                m.Oval(p,new(.27f+.04f*(i%3),.018f,.25f),i%2==0?Moss:Leaf,14);
                if(i%2==0) for(int k=0;k<5;k++)
                    m.Oval(p+Quaternion.Euler(0,k*72,0)*new Vector3(0,.06f,.055f),new(.045f,.06f,.03f),0xFFA0A1,8,new(28,k*72,0));
            }
            Jetty();
            m.Batch("Duck pond");
            Notice();

            Bank();
            // Taller than an officer can step onto, so they walk around it.
            PondBlock("Duck islet",Islet+Vector3.up*.3f,new(1.05f,.6f,.96f));
            Water();
            Nest();
            Ducks();
        }

        void Jetty()
        {
            for(int i=0;i<10;i++)
                m.Box(new(.012f*(i%3-1),Deck-.05f,JettyStart+.15f+i*.3f),new(JettyHalf*2,.09f,.27f),i%3==0?0x9C5F38:Oak,.02f);
            foreach(int s in Sides)
            {
                m.Box(new(s*.52f,Deck-.16f,(JettyStart+JettyEnd)/2),new(.13f,.14f,3),Bark);
                foreach(float z in new[]{JettyEnd-.12f,-3.3f,JettyStart+.14f})
                {
                    float top=Deck+(z>-2?.42f:.1f);
                    m.Tube(Bark,.075f,new Vector3(s*.7f,0,z),new Vector3(s*.7f,top,z));
                    m.Oval(new(s*.7f,top,z),new(.075f,.025f,.075f),Bark,10); // tubes are open at the ends
                }
            }
            m.Box(new(0,.17f,JettyStart-.22f),new(1.3f,.34f,.42f),Bark,.04f);
            PondBlock("Jetty Planks",new(0,Deck-.07f,(JettyStart+JettyEnd)/2),new(JettyHalf*2,.14f,JettyEnd-JettyStart));
            PondBlock("Jetty Planks step",new(0,.17f,JettyStart-.22f),new(1.3f,.34f,.42f));
        }

        void Notice()
        {
            m.Space(PondCentre+new Vector3(-1.75f,0,-4.75f));
            foreach(int s in Sides) m.Box(new(s*.6f,.75f,0),new(.1f,1.5f,.1f),Pine);
            m.Box(new(0,1.27f,-.03f),new(1.62f,.86f,.07f),Cream,.03f);
            m.Box(new(0,1.62f,-.07f),new(1.54f,.13f,.03f),Pine,.01f);
            m.Batch("Pond notice");
            var go=new GameObject("Pond rules"){hideFlags=HideFlags.DontSave};
            go.transform.SetParent(model,false);
            go.transform.localPosition=PondCentre+new Vector3(-1.75f,1.2f,-4.83f);
            var label=go.AddComponent<TextMesh>();
            label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize=64;
            label.fontStyle=FontStyle.Bold;
            label.characterSize=.0142f;
            label.anchor=TextAnchor.MiddleCenter;
            label.alignment=TextAlignment.Center;
            label.color=new Color(.015f,.07f,.065f);
            label.text="NO FISHING. NO BATHING.\nNO ENJOYING THE VIEW.\nDUCKS ARE STATE EMPLOYEES.\nTHEIR EGGS ARE EVIDENCE.";
            go.GetComponent<MeshRenderer>().sharedMaterial=lettering?lettering:label.font.material;
        }

        void Bank()
        {
            // A ring of ground up and over the bank: walkable slopes on both sides.
            const int steps=40;
            var rings=new[]{(BankOut,0f),(BankTop,BankHeight),(BankFoot,0f)};
            var vertices=new Vector3[steps*3];
            var triangles=new int[steps*12];
            int t=0;
            for(int i=0;i<steps;i++)
                for(int j=0;j<3;j++)
                    vertices[i*3+j]=Shore(i*2*Mathf.PI/steps,rings[j].Item1,rings[j].Item2);
            void Face(int a,int b,int c)
            {
                if(Vector3.Cross(vertices[b]-vertices[a],vertices[c]-vertices[a]).y<0) (b,c)=(c,b);
                triangles[t++]=a; triangles[t++]=b; triangles[t++]=c;
            }
            for(int i=0;i<steps;i++)
                for(int j=0;j<2;j++)
                {
                    int a=i*3+j, b=(i+1)%steps*3+j;
                    Face(a,b,b+1);
                    Face(a,b+1,a+1);
                }
            var mesh=Keep(new Mesh{name="Pond bank",hideFlags=HideFlags.DontSave,vertices=vertices,triangles=triangles});
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            PondSolid("Pond bank").AddComponent<MeshCollider>().sharedMesh=mesh;
        }

        void Water()
        {
            const int steps=64;
            var vertices=new Vector3[steps+1];
            var uv=new Vector2[steps+1];
            var triangles=new int[steps*3];
            for(int i=0;i<steps;i++)
            {
                // A little past the waterline, so the bank cuts the edge cleanly.
                vertices[i+1]=Shore(i*2*Mathf.PI/steps,WillowPond.Radius+.04f,0);
                uv[i+1]=Vector2.right;
                triangles[i*3+1]=i+1;
                triangles[i*3+2]=(i+1)%steps+1;
            }
            var mesh=Keep(new Mesh{name="Pond water",hideFlags=HideFlags.DontSave,vertices=vertices,uv=uv,triangles=triangles});
            mesh.RecalculateBounds();
            var shader=Resources.Load<Shader>("BurrowsWater");
            var material=shader?Keep(new Material(shader){name="Pond water",hideFlags=HideFlags.DontSave}):null;
            var root=PondSolid("Pond");
            var pond=WillowPond.Fill(root.transform,mesh,material);
            // The surface is drawn at the water level. Depth is measured from the bed, so the component sits on the bed.
            for(int i=0;i<vertices.Length;i++) vertices[i].y=WillowPond.Level;
            mesh.vertices=vertices;
            mesh.RecalculateBounds();
            if(!material) pond.GetComponent<MeshRenderer>().enabled=false;
        }

        void Nest()
        {
            var eggs=MeshAt(model);
            for(int i=0;i<5;i++)
                eggs.Oval(Quaternion.Euler(0,i*72,0)*new Vector3(0,.03f,i==0?0:.1f),new(.05f,.05f,.066f),i%2==0?Egg:0xC8DDD6,12,new(0,i*50,0));
            var pile=eggs.Batch("Duck eggs");
            pile.localPosition=PondCentre+Islet+Vector3.up*.65f;
            eggs.Finish();
            EggNest.Add(model,EggNest.DuckNest,PondCentre+Islet+Vector3.up*.7f,new(.9f,.6f,.85f),pile.gameObject);
        }

        void Ducks()
        {
            var root=PondSolid("Ducks").transform;
            var paint=MeshAt(root);
            var ducks=root.gameObject.AddComponent<Flock>();
            var mother=Bird.Duck(paint,root,false);
            ducks.Add(mother,new(1.3f,0,.7f),70);
            ducks.Add(Bird.Duck(paint,root,true),new(-1.7f,0,-.65f),200);
            ducks.Add(Bird.Duck(paint,root,true),new(.7f,0,-.5f),310);
            for(int i=0;i<4;i++)
                ducks.Add(Bird.Duckling(paint,root),new(1.02f-.32f*(i+1),0,.6f-.12f*(i+1)),70,i==0?mother:null);
            paint.Finish();
            ducks.Settle(FlockKind.Ducks);
        }
    }
}
