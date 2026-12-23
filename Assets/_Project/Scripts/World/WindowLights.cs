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

        // A house with citizens in it: dark in the early evening until one of them gets home. Only looks at synced facts.
        readonly System.Collections.Generic.List<Sales.CitizenNpc> residents = new();
        Vector3 frontDoor;
        bool isHouse;
        float shown, nextLook;
        bool someoneIn;

        public void Bind(Material material, System.Collections.Generic.List<Light> streetLights)
        {
            clock = FindAnyObjectByType<DayNightLighting>();
            paint = material;
            lamps = streetLights;
            var p = transform.position;
            seed = Mathf.Repeat(p.x * .137f + p.z * .071f, 1f);
            warmth = Color.Lerp(new Color(1.2f,.43f,.095f), new Color(1.05f,.77f,.37f), seed);
            if (lamps != null) warmth = new Color(2.2f,1.35f,.52f);
            if (lamps == null && GetComponentInParent<ModularHouse>() is { } house)
            {
                var doors = new System.Collections.Generic.List<Doorway>();
                house.AddDoorways(doors);
                isHouse = doors.Count > 0;
                if (isHouse) frontDoor = doors[0].Position;
            }
            LateUpdate();
        }

        float WithResidents(float level)
        {
            if (!Sales.CitizenRoutine.ComingHome(clock.Hour))
            {
                shown = level;
                return level;
            }
            if (Time.time >= nextLook)
            {
                nextLook = Time.time + .5f;
                residents.RemoveAll(who => !who);
                if (residents.Count == 0)
                    foreach (var who in Sales.CitizenNpc.All)
                        if (who && who.IsSpawned && who.TryGetHome(out var door) && (door - frontDoor).sqrMagnitude < 1) residents.Add(who);
                someoneIn = residents.Exists(who => who.AtHome);
            }
            float wanted = Sales.CitizenRoutine.WindowLevel(clock.Hour, residents.Count > 0, someoneIn);
            return shown = wanted < 0 ? level : Mathf.MoveTowards(shown, wanted, Time.deltaTime * 2.5f);
        }

        void LateUpdate()
        {
            if (!paint) return;
            float level = 0;
            if (clock && clock.isActiveAndEnabled)
                level = lamps != null ? (clock.LampsOn ? 1 : 0) : DayNightLighting.WindowLevel(clock.Hour, seed);
            if (isHouse && clock && clock.isActiveAndEnabled) level = WithResidents(level);
            if (level == last || (level > 0 && level < 1 && Mathf.Abs(level - last) < .002f)) return;
            if (lamps != null)
                foreach (var light in lamps) light.enabled = level > 0;
            paint.SetColor(Emission, warmth * level);
            last = level;
        }
    }
}
