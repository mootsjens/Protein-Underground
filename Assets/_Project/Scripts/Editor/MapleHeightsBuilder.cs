using ProteinUnderground.Sales;
using ProteinUnderground.UI;
using ProteinUnderground.World;
using UnityEditor;
using UnityEngine;
using H = ProteinUnderground.World.ModularHouse;

namespace ProteinUnderground.Editor
{
    // Called by the greybox builder. Lots remain independent, editable scene objects.
    internal static class MapleHeightsBuilder
    {
        public static MapleHeights Build(Transform root, GameObject north, Material lettering)
        {
            north.name = "Wall_N_West";
            north.transform.localScale = new(57.5f,6,1);
            north.transform.localPosition = new(-35.75f,3,64);
            var east = Object.Instantiate(north, north.transform.parent);
            east.name = "Wall_N_East";
            east.transform.localPosition = new(35.75f,3,64);

            var street = new GameObject("Maple Heights").transform;
            street.SetParent(root,false);
            street.localPosition = new(0,0,64);
            var district = street.gameObject.AddComponent<MapleHeights>();
            district.lettering = lettering;
            district.Rebuild();

            // Alternate architectural details while keeping doors on the pavement and driveways clear.
            Lot(street, 1, H.Paint.Honey, H.Wall.Clapboard, H.Roof.ClayGable, H.Window.Shutters,
                H.Door.Cottage, H.Porch.Canopy, H.Garage.Carriage, H.Fence.Picket, true);
            Lot(street, 2, H.Paint.Sky, H.Wall.BoardAndBatten, H.Roof.LowMetal, H.Window.SixPane,
                H.Door.Panelled, H.Porch.Steps, H.Garage.RollUp, H.Fence.Ranch, false);
            Lot(street, 3, H.Paint.Coral, H.Wall.Brick, H.Roof.Gambrel, H.Window.Picture,
                H.Door.Porthole, H.Porch.Veranda, H.Garage.None, H.Fence.GardenWall, true);
            Lot(street, 4, H.Paint.Sage, H.Wall.Stucco, H.Roof.Hip, H.Window.Round,
                H.Door.Craftsman, H.Porch.Gabled, H.Garage.Carport, H.Fence.Picket, false);
            Lot(street, 5, H.Paint.Lavender, H.Wall.HalfTimber, H.Roof.Saltbox, H.Window.Awning,
                H.Door.Panelled, H.Porch.Canopy, H.Garage.RollUp, H.Fence.Ranch, true);
            Lot(street, 6, H.Paint.Teal, H.Wall.Shingles, H.Roof.ClayGable, H.Window.Twin,
                H.Door.Cottage, H.Porch.Veranda, H.Garage.Carriage, H.Fence.GardenWall, false);
            Lot(street, 7, H.Paint.Apricot, H.Wall.Clapboard, H.Roof.Hip, H.Window.Awning,
                H.Door.Craftsman, H.Porch.Gabled, H.Garage.Carport, H.Fence.Picket, true);
            Lot(street, 8, H.Paint.Cranberry, H.Wall.BoardAndBatten, H.Roof.Gambrel, H.Window.Shutters,
                H.Door.Porthole, H.Porch.Veranda, H.Garage.Carriage, H.Fence.Ranch, true);

            var fountain = new GameObject("Fountain");
            fountain.transform.SetParent(street,false);
            fountain.transform.localPosition = new(0,0,53.6f);
            var spot = fountain.AddComponent<MeetingSpot>();
            spot.requiresMapleHeights = true;
            var so = new SerializedObject(spot);
            so.FindProperty("m_DisplayName").stringValue = "Maple Heights fountain";
            so.ApplyModifiedPropertiesWithoutUndo();
            var pin = fountain.AddComponent<MapPin>();
            pin.requiresMapleHeights = true;
            so = new SerializedObject(pin);
            so.FindProperty("m_Label").stringValue = "MAPLE HEIGHTS";
            so.FindProperty("m_Color").colorValue = new Color(1,.66f,.29f);
            so.ApplyModifiedPropertiesWithoutUndo();
            EstateBuilder.Build(root,lettering);
            return district;
        }

        static void Lot(Transform street, int number, H.Paint colour, H.Wall wall, H.Roof roof, H.Window window,
            H.Door door, H.Porch porch, H.Garage garage, H.Fence fence, bool tall)
        {
            int side = number%2 == 1 ? -1 : 1;
            var go = new GameObject(number + " Maple " + (number > 6 ? "Square" : "Avenue"));
            go.transform.SetParent(street,false);
            go.transform.localPosition = number > 6 ? new Vector3(9*side,0,72.5f)
                : new Vector3(16*side,0,14+18*((number-1)/2));
            go.transform.localRotation = Quaternion.Euler(0,number > 6 ? 180 : -90*side,0);
            var h = go.AddComponent<H>();
            h.twoStoreys = tall;
            h.walls = wall;
            h.paint = colour;
            h.roof = roof;
            h.windows = window;
            h.door = door;
            h.porch = porch;
            h.garage = garage;
            h.garageOnLeft = side > 0;
            h.fence = fence;
            h.gutters = (H.Gutter)(number%3+1);
            h.chimney = (H.Chimney)((number-1)%4);
            if (number%3 == 0) h.decorations |= H.Detail.Pennants;
            h.Rebuild();
        }
    }
}
