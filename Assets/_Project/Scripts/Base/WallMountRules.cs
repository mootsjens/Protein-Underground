using UnityEngine;

namespace ProteinUnderground.Base
{
    // The pivot is the back centre of the frame. Local +Z always points into the room.
    public static class WallMountRules
    {
        const float Gap = .006f;
        public static float Snap(float value) => Mathf.Round(value * 10f) * .1f;

        public static bool Aim(Rect walls, Ray ray, float reach, out Vector3 point, out float yaw)
        {
            point = default;
            yaw = 0;
            var o = ray.origin;
            var d = ray.direction;
            if (!walls.Contains(new Vector2(o.x,o.z))) return false;
            float tx = Mathf.Abs(d.x) < .0001f ? float.PositiveInfinity :
                ((d.x > 0 ? walls.xMax : walls.xMin) - o.x) / d.x;
            float tz = Mathf.Abs(d.z) < .0001f ? float.PositiveInfinity :
                ((d.z > 0 ? walls.yMax : walls.yMin) - o.z) / d.z;
            float distance = Mathf.Min(tx,tz);
            if (distance > reach || distance < 0) return false;
            var hit = ray.GetPoint(distance);
            if (tx < tz)
            {
                yaw = d.x > 0 ? 270 : 90;
                point = new Vector3(d.x > 0 ? walls.xMax-Gap : walls.xMin+Gap, Snap(hit.y), Snap(hit.z));
            }
            else
            {
                yaw = d.z > 0 ? 180 : 0;
                point = new Vector3(Snap(hit.x), Snap(hit.y), d.z > 0 ? walls.yMax-Gap : walls.yMin+Gap);
            }
            return true;
        }

        public static PlaceCheck Check(PropertyArea area, Vector2 position, float y, float yaw, Footprint shape, float height)
        {
            if (!FurnitureRules.ValidPose(position,yaw) || !float.IsFinite(y)) return PlaceCheck.Invalid;
            var walls = area.Walls;
            float inset = yaw switch
            {
                0 => position.y - walls.yMin,
                90 => position.x - walls.xMin,
                180 => walls.yMax - position.y,
                270 => walls.xMax - position.x,
                _ => float.PositiveInfinity
            };
            if (Mathf.Abs(inset - Gap) > .001f) return PlaceCheck.NeedsWall;
            if (y - height*.5f < .35f || y + height*.5f > area.WallTop) return PlaceCheck.WallHeight;
            return FurnitureRules.CheckRoom(position,yaw,shape,walls,area.Doors);
        }

        public static bool OverlapVertically(float bottom, float height, float otherBottom, float otherHeight) =>
            bottom < otherBottom+otherHeight && otherBottom < bottom+height;
    }
}
