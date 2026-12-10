using ProteinUnderground.Days;
using UnityEngine;

namespace ProteinUnderground.World
{
    /// <summary>
    /// Moves one directional light with the game clock: a white sun by day, an orange sunset, and a dim blue moon
    /// at night, when the street lamps come on. Ambient light and the sky follow. Nothing is baked; every peer
    /// works it out from the synced clock. Presentation only.
    /// </summary>
    public class DayNightLighting : MonoBehaviour
    {
        [SerializeField] Light m_Sun;
        [SerializeField] float m_SunriseHour = 6f;
        [SerializeField] float m_SunsetHour = 20f;
        [SerializeField] float m_LampsOnHour = 19.5f;
        [SerializeField] float m_LampsOffHour = 6.5f;
        [SerializeField] float m_MaxSunElevation = 62f;
        [SerializeField] float m_SunYaw = -40f;
        [SerializeField] float m_MoonElevation = 38f;
        [SerializeField] float m_MoonYaw = 140f;

        [Header("Light colour and intensity")]
        [SerializeField] Color m_DayColor = new Color(1f, 0.96f, 0.88f);
        [SerializeField] float m_DayIntensity = 1.15f;
        [SerializeField] Color m_EveningColor = new Color(1f, 0.52f, 0.22f);
        [SerializeField] float m_EveningIntensity = 0.85f;
        [SerializeField] Color m_NightColor = new Color(0.36f, 0.46f, 0.85f);
        [SerializeField] float m_NightIntensity = 0.2f;

        [Header("Ambient (sky, horizon, ground)")]
        [SerializeField] Color m_DaySky = new Color(0.62f, 0.68f, 0.78f);
        [SerializeField] Color m_DayEquator = new Color(0.52f, 0.53f, 0.52f);
        [SerializeField] Color m_DayGround = new Color(0.3f, 0.29f, 0.26f);
        [SerializeField] Color m_EveningSky = new Color(0.55f, 0.42f, 0.42f);
        [SerializeField] Color m_EveningEquator = new Color(0.62f, 0.38f, 0.24f);
        [SerializeField] Color m_EveningGround = new Color(0.22f, 0.16f, 0.13f);
        [SerializeField] Color m_NightSky = new Color(0.1f, 0.13f, 0.27f);
        [SerializeField] Color m_NightEquator = new Color(0.07f, 0.09f, 0.18f);
        [SerializeField] Color m_NightGround = new Color(0.03f, 0.035f, 0.06f);

        [Header("Sky")]
        [SerializeField] float m_DayExposure = 1.3f;
        [SerializeField] float m_NightExposure = 0.12f;
        [SerializeField] Color m_EveningSkyTint = new Color(0.9f, 0.45f, 0.3f);

        [Header("Street lamps")]
        [SerializeField] Light[] m_Lamps;
        [SerializeField] Renderer[] m_Bulbs;
        [SerializeField] Material m_BulbOn;
        [SerializeField] Material m_BulbOff;

        Material m_Sky, m_OriginalSky;
        Color m_OriginalSkyTint;
        bool m_HasSkyTint, m_HasExposure;
        int m_LampState = -1;

        public float Hour { get; private set; }
        public bool LampsOn => m_LampState == 1;

        void OnEnable()
        {
            if (m_Sun == null)
                m_Sun = RenderSettings.sun;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            m_OriginalSky = RenderSettings.skybox;
            if (m_OriginalSky != null)
            {
                // Our own copy, so the clock never edits the skybox asset.
                m_Sky = new Material(m_OriginalSky) { name = m_OriginalSky.name + " (day-night)" };
                m_HasExposure = m_Sky.HasProperty("_Exposure");
                m_HasSkyTint = m_Sky.HasProperty("_SkyTint");
                if (m_HasSkyTint)
                    m_OriginalSkyTint = m_Sky.GetColor("_SkyTint");
                RenderSettings.skybox = m_Sky;
            }
            if (m_Sun != null)
                RenderSettings.sun = m_Sun;
            m_LampState = -1;
            Apply(CurrentHour());
        }

        void OnDisable()
        {
            if (m_Sky != null)
            {
                RenderSettings.skybox = m_OriginalSky;
                Destroy(m_Sky);
                m_Sky = null;
            }
        }

        void Update() => Apply(CurrentHour());

        static float CurrentHour()
        {
            var state = Economy.GameState.Instance;
            // In the menu, before a game: a bright late morning.
            return state != null && state.IsSpawned ? (float)DayRules.HourOfDay(state.Now) : 10.5f;
        }

        /// <summary>0 at night, 1 in full day, easing over an hour around sunrise and sunset.</summary>
        public static float Daylight(float hour, float sunrise, float sunset) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(sunrise - 0.5f, sunrise + 0.75f, hour)) *
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(sunset + 0.5f, sunset - 0.75f, hour));

        /// <summary>How orange the light is: rises through the late afternoon, peaks at sunset, plus a softer dawn.</summary>
        public static float Evening(float hour, float sunrise, float sunset)
        {
            var dusk = Mathf.InverseLerp(sunset - 3f, sunset - 0.5f, hour) * Mathf.InverseLerp(sunset + 0.75f, sunset - 0.25f, hour);
            var dawn = Mathf.InverseLerp(sunrise - 0.5f, sunrise + 0.25f, hour) * Mathf.InverseLerp(sunrise + 1.5f, sunrise + 0.25f, hour);
            return Mathf.Clamp01(Mathf.Max(Mathf.SmoothStep(0f, 1f, dusk), 0.6f * Mathf.SmoothStep(0f, 1f, dawn)));
        }

        public static bool LampsLit(float hour, float on, float off) => on > off ? hour >= on || hour < off : hour >= on && hour < off;

        void Apply(float hour)
        {
            Hour = hour;
            var day = Daylight(hour, m_SunriseHour, m_SunsetHour);
            var evening = Evening(hour, m_SunriseHour, m_SunsetHour);

            if (m_Sun != null)
            {
                var t = Mathf.InverseLerp(m_SunriseHour, m_SunsetHour, hour);
                var sunElevation = Mathf.Lerp(-6f, m_MaxSunElevation, Mathf.Sin(t * Mathf.PI));
                var sunYaw = m_SunYaw + Mathf.Lerp(-80f, 80f, t);
                var sun = Quaternion.Euler(Mathf.Max(sunElevation, 4f), sunYaw, 0f);
                var moon = Quaternion.Euler(m_MoonElevation, m_MoonYaw, 0f);
                m_Sun.transform.rotation = Quaternion.Slerp(moon, sun, day);

                var dayColor = Color.Lerp(m_DayColor, m_EveningColor, evening);
                var dayIntensity = Mathf.Lerp(m_DayIntensity, m_EveningIntensity, evening);
                m_Sun.color = Color.Lerp(m_NightColor, dayColor, day);
                m_Sun.intensity = Mathf.Lerp(m_NightIntensity, dayIntensity, day);
            }

            RenderSettings.ambientSkyColor = Color.Lerp(m_NightSky, Color.Lerp(m_DaySky, m_EveningSky, evening), day);
            RenderSettings.ambientEquatorColor = Color.Lerp(m_NightEquator, Color.Lerp(m_DayEquator, m_EveningEquator, evening), day);
            RenderSettings.ambientGroundColor = Color.Lerp(m_NightGround, Color.Lerp(m_DayGround, m_EveningGround, evening), day);

            if (m_Sky != null)
            {
                if (m_HasExposure)
                    m_Sky.SetFloat("_Exposure", Mathf.Lerp(m_NightExposure, m_DayExposure, day));
                if (m_HasSkyTint)
                    m_Sky.SetColor("_SkyTint", Color.Lerp(m_OriginalSkyTint, m_EveningSkyTint, evening * day));
            }

            var lit = LampsLit(hour, m_LampsOnHour, m_LampsOffHour) ? 1 : 0;
            if (lit == m_LampState)
                return;
            m_LampState = lit;
            if (m_Lamps != null)
                foreach (var lamp in m_Lamps)
                    if (lamp != null)
                        lamp.enabled = lit == 1;
            var material = lit == 1 ? m_BulbOn : m_BulbOff;
            if (m_Bulbs != null && material != null)
                foreach (var bulb in m_Bulbs)
                    if (bulb != null)
                        bulb.sharedMaterial = material;
        }
    }
}
