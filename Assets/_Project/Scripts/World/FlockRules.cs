using UnityEngine;

namespace ProteinUnderground.World
{
    public enum FlockKind { Hens, Ducks }

    /// <summary>Where birds may go, and which way they run. Hens in farm space, ducks from the middle of the pond.</summary>
    public static class FlockRules
    {
        /// <summary>The hen yard: in front of the henhouse, short of the barn.</summary>
        public static readonly Rect Yard = Rect.MinMaxRect(34.2f, -157.5f, 43.4f, -150.4f);
        /// <summary>In front of the little door they sleep behind.</summary>
        public static readonly Vector3 HenDoor = new(38.94f, .03f, -158.2f);
        const float SwimOut = 2.65f, IsletReach = 1.2f, JettyReach = 1.05f, JettyTip = -1.55f;

        public static Vector3 Keep(FlockKind kind, Vector3 p)
        {
            if (kind == FlockKind.Hens)
                return new(Mathf.Clamp(p.x, Yard.xMin, Yard.xMax), p.y, Mathf.Clamp(p.z, Yard.yMin, Yard.yMax));
            var flat = Vector2.ClampMagnitude(new Vector2(p.x, p.z), SwimOut);
            p = new(flat.x, p.y, flat.y);
            // Around the jetty: out through whichever side is nearer.
            if (Mathf.Abs(p.x) < JettyReach && p.z < JettyTip)
            {
                float side = JettyReach - Mathf.Abs(p.x), tip = JettyTip - p.z;
                if (tip < side) p.z = JettyTip;
                else p.x = p.x < 0 ? -JettyReach : JettyReach;
            }
            var islet = new Vector2(p.x - WillowGreen.Islet.x, p.z - WillowGreen.Islet.z);
            if (islet.magnitude < IsletReach)
            {
                islet = (islet.sqrMagnitude < .0001f ? new Vector2(1, -1) : islet).normalized * IsletReach;
                p.x = WillowGreen.Islet.x + islet.x;
                p.z = WillowGreen.Islet.z + islet.y;
            }
            return p;
        }

        /// <summary>Somewhere a few steps away from whoever is coming. In a corner the bird slips past sideways.</summary>
        public static Vector3 Escape(FlockKind kind, Vector3 from, Vector3 threat, float distance)
        {
            var away = from - threat;
            away.y = 0;
            away = away.sqrMagnitude < .0001f ? Vector3.forward : away.normalized;
            var best = from;
            float score = float.MinValue;
            foreach (int yaw in new[] { 0, 35, -35, 75, -75, 115, -115 })
            {
                var goal = Keep(kind, from + Quaternion.Euler(0, yaw, 0) * away * distance);
                var gap = goal - threat;
                gap.y = 0;
                var ran = goal - from;
                ran.y = 0;
                float value = gap.magnitude + .6f * ran.magnitude - Mathf.Abs(yaw) * .002f;
                if (value <= score) continue;
                score = value;
                best = goal;
            }
            return best;
        }

        /// <summary>Hens go in at dusk. Ducks sleep on the water.</summary>
        public static bool Bedtime(float hour) => hour >= 20.3f || hour < 6.2f;
    }
}
