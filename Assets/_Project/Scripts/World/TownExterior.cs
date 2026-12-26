using System;
using UnityEngine;

namespace ProteinUnderground.World
{
    // These playable spaces keep their original wall and door colliders and property scripts. The rooms you live in are in
    // TownExterior.Garage.cs and TownExterior.LockUp.cs, the jail is in TownExterior.Jail.cs.
    [ExecuteAlways, SelectionBase]
    public sealed partial class TownExterior : GeneratedModel
    {
        public enum Site { Garage, LockUp, DetentionWing }
        public Site site;
        protected override string[] PlaceholderNames => site switch
        {
            Site.Garage => GarageShell,
            Site.LockUp => LockUpShell,
            _ => JailShell
        };
        public static readonly string[] GarageShell = { "Floor", "BackWall", "NorthWall", "SouthWall", "Roof", "FrontStub_N", "FrontStub_S",
            "DoorLintel", "RolledDoor", "Crate_A", "Crate_B", "Crate_C" };
        public static readonly string[] LockUpShell = { "Floor", "BackWall", "NorthWall", "SouthWall", "FrontWall_S", "FrontWall_N", "Lintel",
            "Roof", "Bulb" };
        public void Rebuild() => RebuildModel();
#if UNITY_EDITOR
        bool dirty;
        void OnValidate() => dirty = true;
        void Update() { if (dirty && model) Rebuild(); }
#endif
        const int Cream=0xFFF1C7, Iron=0x294050, Gold=0xFFC354, Glass=0x568193;

        protected override void Sculpt()
        {
#if UNITY_EDITOR
            dirty=false;
#endif
            bool jail=site==Site.DetentionWing, garage=site==Site.Garage;
            var centre = jail ? new Vector3(-47,0,41) : garage ? new Vector3(15,0,0) : new Vector3(11.5f,0,-15);
            float width=jail?18:garage?14:7, depth=jail?16:width;
            float height=jail?4.5f:garage?5:3.2f;
            float door=jail?2.8f:garage?8:1.8f;
            int wall=jail?0x7896A1:garage?0xEBA453:0x64A298;
            int accent=jail?Iron:garage?0xA34031:0x285958;
            for(int i=0;i<4;i++)
            {
                float yaw=(jail?180:-90)+90*i;
                float span=i%2==0?width:depth;
                float radius=(i%2==0?depth:width)/2;
                m.Space(centre+Quaternion.Euler(0,yaw,0)*Vector3.forward*radius,yaw);
                float opening=i==0?door:0;
                for(int s=-1;s<=1;s+=2)
                {
                    float middle=s*(span+opening)/4, panel=(span-opening)/2;
                    // The Detention Wing has a back door in its west wall, between two windows.
                    if(jail && i==1 && s==-1)
                    {
                        float at=Heist.EvidenceRoom.BackDoorZ-centre.z, half=Heist.EvidenceRoom.BackDoorWidth/2+.05f;
                        float top=Heist.EvidenceRoom.BackDoorHeight+.05f;
                        Skin(middle-panel/2,at-half);
                        Skin(at+half,middle+panel/2);
                        m.Box(new(at,(top+height)/2,.016f),new(half*2,height-top,.08f),wall,0);
                    }
                    else Skin(middle-panel/2,middle+panel/2);
                    m.Box(new(s*(span/2-.145f),height/2,.07f),new(.29f,height,.23f),Cream);
                    int count=Mathf.Max(1,Mathf.RoundToInt(panel/3.4f));
                    for(int j=0;j<count;j++)
                    {
                        float x=middle+((j+.5f)/count-.5f)*panel;
                        float y=height*.61f;
                        m.Box(new(x,y,.09f),new(1.94f,1.39f,.158f),Cream);
                        m.Box(new(x,y,.17f),new(1.72f,1.17f,.08f),Glass);
                        m.Box(new(x,y-.74f,.16f),new(2.1f,.14f,.33f),accent);
                        for(int k=-1;k<=1;k++)
                            m.Box(new(x+k*.44f,y,.224f),new(.065f,1.25f,.073f),jail?Iron:Cream,0);
                        m.Box(new(x,y,.22f),new(1.8f,.075f,.08f),jail?Iron:Cream,0);
                    }
                    if(i!=0)continue;
                    float post=s*(door/2+.15f);
                    m.Box(new(post,height/2,.097f),new(.28f,height,.2f),accent);
                    m.Box(new(post,height-.65f,.195f),new(.42f,.51f,.26f),Iron);
                    m.Box(new(post,height-.66f,.292f),new(.33f,.34f,.22f),Gold);
                }
                m.Box(new(0,height-.08f,.093f),new(span+.35f,.19f,.29f),Cream);
                m.Box(new(0,height+.19f,.24f),new(span+.78f,.35f,.34f),accent,.066f);
                m.Box(new(0,height+.41f,.19f),new(span+.9f,.14f,.54f),Iron);
                if(i==0 && garage)
                {
                    m.Box(new(0,4.38f,.03f),new(8,1.14f,.17f),accent);
                    for(int k=-5;k<=5;k++)
                        m.Box(new(k*.64f,4.35f,.15f),new(.27f,.62f,.095f),Gold,.025f,new(0,0,-30));
                }
            }
            m.Space(centre+Vector3.up*height);
            for(int s=-1;s<=1;s+=2)
            {
                m.Box(new(s*width*.24f,.69f,-depth*.15f),new(1.34f,.74f,1.2f),Iron);
                m.Box(new(s*width*.24f,1.08f,-depth*.15f),new(1.54f,.16f,1.43f),accent);
            }
            m.Batch("Street trim");
            if (garage) GarageRoom();
            else if (jail) JailRoom();
            else LockUpRoom();

            void Skin(float from,float to)
            {
                float x=(from+to)/2, size=to-from;
                m.Box(new(x,height/2,.016f),new(size,height,.08f),wall,0);
                m.Box(new(x,.36f,.065f),new(size,.72f,.095f),accent);
                m.Box(new(x,.77f,.119f),new(size,.1f,.082f),Cream);
            }
        }
    }
}
