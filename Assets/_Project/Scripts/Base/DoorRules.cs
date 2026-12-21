using System;
using UnityEngine;

namespace ProteinUnderground.Base
{
    public static class DoorRules
    {
        public static int PropertyMask(int mask, int count) => mask & ((1 << Math.Clamp(count,0,30)) - 1);

        public static bool HeldByRaid(int area, int target, Raids.RaidPhase phase, double secondsLeft) =>
            area >= 0 && target == area && (phase == Raids.RaidPhase.Search || phase == Raids.RaidPhase.Leaving ||
                (phase == Raids.RaidPhase.Warning && secondsLeft <= 3));

        public static bool ShouldOpen(bool available, bool wanted, bool forced, bool occupied, bool wasOpen) =>
            available && (wanted || forced || (wasOpen && occupied));

        // Use the nearest point along the opening, including the ends of a wide garage.
        public static float DistanceSquared(Vector3 local, float width)
        {
            float x = Math.Max(0, Math.Abs(local.x)-width*.5f);
            return x*x + local.z*local.z;
        }

        public static bool Near(Vector3 local, float width, float radius) =>
            local.y > -1 && local.y < 3 && DistanceSquared(local,width) <= radius*radius;

        public static bool InSweep(Vector3 local, float width, bool outside)
        {
            float z = outside ? local.z : -local.z;
            if (z < -.35f || local.x < -width*.5f-.35f || local.y < -1 || local.y > 3) return false;
            float x = local.x + width*.5f;
            return x*x+z*z <= (width+.35f)*(width+.35f);
        }

        // A full-height shutter retracts slat by slat into the housing.
        public static float Exposed(float height, float fraction) => height*(1-Math.Clamp(fraction,0,1));
    }
}
