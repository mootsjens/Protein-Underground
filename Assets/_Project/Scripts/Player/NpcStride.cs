using UnityEngine;

namespace ProteinUnderground.Player
{
    /// <summary>Distances in unscaled rig metres. The planted ankle retreats exactly as far as the root advances.</summary>
    public struct NpcStride
    {
        float travelled, lead, trail;
        int support;

        public float Back(int side)
        {
            if (support == 0) return 0;
            if (side == support) return travelled - lead;
            // Ease the returning foot through toe-off and heel strike.
            float t = travelled / (lead + trail);
            return Mathf.Lerp(lead, -trail, t * t * (3 - 2 * t));
        }

        // A rounded hip arc avoids a sharp bounce when support changes sides.
        public float HipDrop(float legLength)
        {
            if (support == 0) return 0;
            float t = travelled / (lead + trail);
            float reach = Mathf.Lerp(lead, trail, t);
            float depth = legLength - Mathf.Sqrt(legLength * legLength - reach * reach);
            float wave = Mathf.Cos(Mathf.PI * t);
            return depth * (.4f + .6f * wave * wave);
        }
        public float Swing => support == 0 ? 0 : -support * Mathf.Cos(Mathf.PI * travelled / (lead + trail));
        public float Lift(int side)
        {
            if (support == 0 || side == support) return 0;
            float wave = Mathf.Sin(Mathf.PI * travelled / (lead + trail));
            return wave * wave;
        }

        public void Advance(float distance, float speed)
        {
            if (distance <= 0) return;
            float reach = Mathf.Lerp(.19f,.34f,Mathf.InverseLerp(.4f,3.4f,speed));
            if (support == 0)
            {
                support = 1;
                trail = reach;
                // Begin from a neutral stance, with half a step to the first landing.
                lead = reach;
                travelled = lead;
            }
            travelled += distance;
            while (travelled >= lead + trail)
            {
                travelled -= lead + trail;
                support = -support;
                lead = trail;
                trail = reach;
            }
        }
    }
}
