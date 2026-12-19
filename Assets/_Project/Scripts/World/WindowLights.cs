using UnityEngine;

namespace ProteinUnderground.World
{
    // Each address has a repeatable routine on every peer, independent of spawn order.
    internal sealed class WindowLights : MonoBehaviour
    {
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        DayNightLighting clock;
        Material paint;
        Color warmth;
        float seed, last = -1;

        System.Collections.Generic.List<Light> lamps;

        public void Bind(Material material, System.Collections.Generic.List<Light> streetLights)
        {
            clock = FindAnyObjectByType<DayNightLighting>();
            paint = material;
            lamps = streetLights;
            var p = transform.position;
            seed = Mathf.Repeat(p.x * .137f + p.z * .071f, 1f);
            warmth = Color.Lerp(new Color(1.2f,.43f,.095f), new Color(1.05f,.77f,.37f), seed);
            if (lamps != null) warmth = new Color(2.2f,1.35f,.52f);
            LateUpdate();
        }

        void LateUpdate()
        {
            if (!paint) return;
            float level = 0;
            if (clock && clock.isActiveAndEnabled)
                level = lamps != null ? (clock.LampsOn ? 1 : 0) : DayNightLighting.WindowLevel(clock.Hour, seed);
            if (level == last || (level > 0 && level < 1 && Mathf.Abs(level - last) < .002f)) return;
            if (lamps != null)
                foreach (var light in lamps) light.enabled = level > 0;
            paint.SetColor(Emission, warmth * level);
            last = level;
        }
    }
}
