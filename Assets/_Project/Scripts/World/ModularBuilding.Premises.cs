using ProteinUnderground.Base;
using ProteinUnderground.Sales;
using UnityEngine;

namespace ProteinUnderground.World
{
    public sealed partial class ModularBuilding
    {
        public enum Site { None, Workshop, Hall, Depot, Laundrette, Diner, RationDepot }
        public Site premises;
        /// <summary>A place the crew can buy and furnish (the laundrette, the diner and the ration depot aren't).</summary>
        public bool IsProperty => premises == Site.Workshop || premises == Site.Hall || premises == Site.Depot;
        bool IsEntrance(int face, int bay, int count) => premises != Site.None && face == EntranceFace && bay == EntranceBay(count);
        float HalfRoom => premises == Site.Workshop ? 3.5f : premises == Site.Hall ? 8.5f : 10.5f;
        float MainDepth => premises == Site.Workshop ? 11 : premises == Site.Hall ? 15 : 20;
        bool HasWing => premises == Site.Hall || premises == Site.Depot;
        float TotalDepth => MainDepth + (HasWing ? 7 : 0);
        string Address => premises == Site.Workshop ? "South Street Workshop" : premises == Site.Hall ? "Westside Hall" : "Eastside Depot";
        // Persisted Bolt & Brick slots. Each commercial site is followed by its fit-out.
        int Deed => premises == Site.Workshop ? 13 : premises == Site.Hall ? 14 : 16;

        internal PropertyArea PropertyArea()
        {
            var front = transform.TransformPoint(new Vector3(0,0,depth/2));
            return PlanRoom(front, Address, Deed, HalfRoom, MainDepth, HasWing);
        }

        public static PropertyArea PlanRoom(Vector3 front, string address, int deed, float halfRoom, float mainDepth, bool hasWing)
        {
            float totalDepth = mainDepth + (hasWing ? 7 : 0);
            var room = Rect.MinMaxRect(front.x-halfRoom+.15f,front.z-totalDepth+.15f,front.x+halfRoom-.15f,front.z-.35f);
            var entry = Rect.MinMaxRect(front.x-1.6f, front.z-2.3f, front.x+1.6f, front.z);
            // Keep the training wing and a path to reception clear even before conversion.
            var wing = Rect.MinMaxRect(room.xMin, room.yMin, room.xMax, front.z-mainDepth+.35f);
            var aisle = Rect.MinMaxRect(front.x-1.1f,front.z-mainDepth,front.x+1.1f,front.z);
            return new PropertyArea { Name = address, Room = room, RequiresUpgrade = deed,
                WallFaces = Rect.MinMaxRect(front.x-halfRoom+.09f, front.z-totalDepth+.09f,
                    front.x+halfRoom-.09f, front.z-.26f),
                Doors = hasWing ? new[] { entry, wing, aisle } : new[] { entry } };
        }

        void BuildPremises()
        {
            float front = depth/2, h = HalfRoom, d = TotalDepth;
            int colour = premises == Site.Hall ? 0x136861 : premises == Site.Depot ? 0x48395C : 0xA64532;
            var origin = new Vector3(0,0,front);
            void Block(Vector3 centre, Vector3 size)
            {
                var hit = model.gameObject.AddComponent<BoxCollider>();
                hit.center = origin + centre;
                hit.size = size;
            }
            Transform Child(string title, Vector3 pos)
            {
                var child = new GameObject(title) { hideFlags = HideFlags.DontSave }.transform;
                child.SetParent(model,false);
                child.localPosition = origin + pos;
                return child;
            }
            // Keep the rest of the original city block solid, including its upper storeys.
            Block(new(0,height/2,-(depth+d)/2),new(width,height,depth-d));
            Block(new(0,(height+3.4f)/2,-d/2),new(2*h,height-3.4f,d));
            Block(new(0,3.025f,-.13f),new(2.8f,.75f,.26f));
            m.Space(origin);
            m.Box(new(0,.01f,-d/2), new(2*h,.02f,d),0x948C82,0);
            m.Box(new(0,3.47f,-d/2),new(2*h,.14f,d),Cream,0);
            m.Box(new(0,1.7f,-d),new(2*h,3.4f,.18f),colour,0);
            for(int s=-1;s<=1;s+=2)
            {
                Block(new(s*(width/2+h)/2,height/2,-d/2),new(width/2-h,height,d));
                Block(new(s*(h+1.4f)/2,1.7f,-.13f),new(h-1.4f,3.4f,.26f));
                m.Box(new(s*h,1.7f,-d/2),new(.18f,3.4f,d),0xF1DDBA,0);
                m.Box(new(s*(h-.09f),.51f,-d/2),new(.08f,1.02f,d),colour,0);
                m.Box(new(s*(h-.1f),1.08f,-d/2),new(.1f,.08f,d),Gold,0);
                m.Box(new(s*1.53f,1.36f,.05f),new(.26f,2.72f,.33f),colour);
                m.Box(new(s*2.65f,1.53f,.055f),new(1.7f,1.9f,.19f),Cream);
                m.Box(new(s*2.65f,1.53f,.16f),new(1.49f,1.69f,.1f),Glass);
                m.Box(new(s*2.65f,1.53f,.23f),new(.08f,1.7f,.06f),Gold);
                m.Box(new(s*2.65f,1.53f,.23f),new(1.5f,.08f,.06f),Gold);
                m.Box(new(s*2.65f,.55f,.15f),new(1.87f,.12f,.38f),colour);
            }
            m.Box(new(0,3.04f,.18f),new(7.12f,.76f,.39f),colour,.07f);
            m.Box(new(0,2.69f,.36f),new(7.24f,.076f,.55f),Gold);
            for(float z=2.5f;z<d;z+=5)
            {
                m.Box(new(0,3.31f,-z),new(2*h,.16f,.18f),Iron);
                m.Box(new(0,3.2f,-z),new(3,.08f,.31f),Cream);
                var light = Child("Warm pendant",new(0,3,-z)).gameObject.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1,.87f,.69f);
                light.range = 9;
                light.intensity = 3;
                light.shadows = LightShadows.None;
            }
            m.Batch("Shopfront and interior");
            var sign = Lettering(model,Address.ToUpperInvariant(),origin+new Vector3(0,3.05f,.39f),.064f);
            var shutter = Shutter(origin,Deed,Address,"FOR SALE");
            var pin = Child("Street entrance",new(0,0,.7f)).gameObject.AddComponent<UI.MapPin>();
            GameObject wing = null, partition = null;
            string clubName = premises == Site.Hall ? "Westside Gym" : "Eastside Club";
            if (HasWing)
            {
                partition = Shutter(origin-Vector3.forward*MainDepth,Deed+1,clubName,"OPEN A GYM",h*2);
                wing = Child(clubName,new(0,0,-MainDepth-3.5f)).gameObject;
                var gym = MeshAt(wing.transform);
                RonsOffice.BuildGym(wing.transform,gym);
                gym.Space(Vector3.zero);
                gym.Box(new(0,.025f,0),new(2*h-.25f,.012f,6.95f),Iron,0);
                gym.Box(new(0,.52f,-.45f),new(2.9f,1,.85f),colour);
                gym.Box(new(0,1.05f,-.45f),new(3.03f,.13f,.97f),Oak);
                gym.Box(new(0,.81f,-.014f),new(2.91f,.07f,.04f),Gold);
                gym.Box(new(0,1.29f,-.43f),new(.69f,.39f,.1f),Iron);
                gym.Box(new(0,1.3f,-.37f),new(.57f,.29f,.04f),Sky);
                for (int side=-1; side<=1; side+=2)
                {
                    gym.Box(new(side*4,1.68f,-3.38f),new(7.8f,.14f,.05f),Gold);
                    for (int stripe=0; stripe<3; stripe++)
                        gym.Box(new(side*(2.6f+stripe*.43f),2.49f,-3.35f),new(.24f,.92f,.07f),Cream,.02f,new(0,0,-24));
                    gym.Box(new(side*1.9f,.038f,0),new(.065f,.01f,6.85f),Gold,0);
                }
                gym.Batch("Membership counter");
                gym.Finish();
                var desk = Child("Memberships",new(0,.7f,-MainDepth-3.95f));
                desk.SetParent(wing.transform,true);
                desk.gameObject.AddComponent<BoxCollider>().size = new(3,1.4f,1);
                var reception = desk.gameObject.AddComponent<MembershipDesk>();
                reception.Club = premises == Site.Hall ? MembershipRules.West : MembershipRules.East;
                reception.MainDepth = MainDepth;
                Lettering(wing.transform,"MEMBERSHIPS",new(0,.52f,.005f),.043f);
                Lettering(wing.transform,clubName.ToUpperInvariant(),new(0,2.42f,-3.38f),.088f);
            }
            model.gameObject.AddComponent<PremisesFront>().Setup(Deed,Address,clubName,sign,pin,shutter,partition,wing);
        }

        GameObject Shutter(Vector3 pos, int index, string title, string message, float span=2.8f)
        {
            m.Space(pos);
            float high = span > 3 ? 3.38f : 2.65f;
            m.Box(new(0,high/2,0),new(span,high,.16f),Slate,0);
            for(float y=.13f;y<high;y+=.23f)
                m.Box(new(0,y,.09f),new(span,.034f,.046f),Iron,.01f);
            m.Box(new(0,1.5f,.15f),new(2.44f,.72f,.12f),Clay);
            var door = m.Batch(title+" shutter");
            var hit = door.gameObject.AddComponent<BoxCollider>();
            hit.center = pos + new Vector3(0,high/2,.03f);
            hit.size = new(span,high,.36f);
            // Centre the interaction target on the door rather than the block pivot.
            var target = new GameObject(title+" deed").transform;
            target.SetParent(door,false);
            target.localPosition = pos + new Vector3(0,1.5f,.15f);
            target.gameObject.AddComponent<BoxCollider>().size = new(2.44f,1.6f,.2f);
            target.gameObject.AddComponent<PropertyForSale>().Configure(index,title);
            Lettering(door,message,pos+new Vector3(0,1.5f,.22f),.066f);
            return door.gameObject;
        }

        static TextMesh Lettering(Transform parent,string text,Vector3 pos,float size)
        {
            var go = new GameObject("Enamel lettering");
            go.transform.SetParent(parent,false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0,180,0);
            var label = go.AddComponent<TextMesh>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.anchor = TextAnchor.MiddleCenter;
            label.fontSize = 64;
            label.characterSize = size;
            label.fontStyle = FontStyle.Bold;
            label.text = text;
            label.color = new Color(1,.96f,.78f);
            go.GetComponent<MeshRenderer>().sharedMaterial = SolidText(label.font);
            return label;
        }
    }
}
