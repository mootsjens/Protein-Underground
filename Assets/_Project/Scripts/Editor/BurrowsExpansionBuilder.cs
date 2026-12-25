using ProteinUnderground.UI;
using ProteinUnderground.World;
using UnityEditor;
using UnityEngine;
using House = ProteinUnderground.World.ModularHouse;

namespace ProteinUnderground.Editor
{
    internal static class BurrowsExpansionBuilder
    {
        public const float BillboardZ=50.5f;

        public static void Build(Transform town,Material lettering,GameObject coop=null)
        {
            var green=new GameObject("Willow Green").transform;
            green.SetParent(town,false);
            green.localPosition=WillowGreen.Centre;
            var park=green.gameObject.AddComponent<WillowGreen>();
            park.lettering=lettering;
            park.Rebuild();
            var pin=new SerializedObject(green.gameObject.AddComponent<MapPin>());
            pin.FindProperty("m_Label").stringValue="WILLOW GREEN";
            pin.FindProperty("m_Color").colorValue=new Color(.54f,.91f,.37f);
            pin.ApplyModifiedPropertiesWithoutUndo();

            void Lot(int number,float z,House.Paint paint,House.Roof roof,House.Wall wall,House.Window window,
                House.Porch porch,House.Fence fence,House.Door door)
            {
                var lot=new GameObject(number+" Willow Lane").transform;
                lot.SetParent(green,false);
                lot.localPosition=new(0,0,z);
                lot.localRotation=Quaternion.Euler(0,90,0);
                var home=lot.gameObject.AddComponent<House>();
                home.garage=House.Garage.None;
                home.twoStoreys=number==2 || number==4;
                home.paint=paint;
                home.roof=roof;
                home.walls=wall;
                home.windows=window;
                home.porch=porch;
                home.fence=fence;
                home.door=door;
                home.Rebuild();
            }
            Lot(1,-53,House.Paint.Sage,House.Roof.ClayGable,House.Wall.Clapboard,House.Window.Shutters,
                House.Porch.Gabled,House.Fence.Picket,House.Door.Cottage);
            Lot(2,-36,House.Paint.Apricot,House.Roof.Hip,House.Wall.Brick,House.Window.Twin,
                House.Porch.Steps,House.Fence.GardenWall,House.Door.Panelled);
            Lot(3,36,House.Paint.Sky,House.Roof.LowMetal,House.Wall.BoardAndBatten,House.Window.Awning,
                House.Porch.Veranda,House.Fence.Ranch,House.Door.Craftsman);
            Lot(4,53,House.Paint.Coral,House.Roof.Gambrel,House.Wall.Shingles,House.Window.SixPane,
                House.Porch.Canopy,House.Fence.Picket,House.Door.Porthole);

            if (!coop) coop=new GameObject("GreenLeafCoop");
            coop.transform.SetParent(town,false);
            coop.transform.SetPositionAndRotation(GreenLeafMarket.Entrance,Quaternion.Euler(0,-90,0));
            var market=coop.AddComponent<GreenLeafMarket>();
            market.lettering=lettering;
            market.Rebuild();
        }

        public static void MakeRoom(ModularBuilding block)
        {
            block.depth=15;
            block.transform.localPosition=new(18.75f,0,50.5f);
            block.coop=false;
            block.billboardSide=ModularBuilding.Street.Left;
            block.billboardOffset=0;
        }
    }
}
