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

        [Header("Local lighting preview (Play Mode only)")]
        [SerializeField] bool m_Preview;
        [SerializeField, Range(0, 24)] float m_PreviewHour = 19.5f;

        [SerializeField] WeatherKind m_PreviewWeather;
        public Weather Conditions { get; private set; }
        internal void Splash(Vector3 point,float strength) => m_Field?.Splash(point,strength);
        public float Thunder { get; private set; }
        float m_Flash, m_Sunny;
        RainField m_Field;
        Material m_Sky, m_OriginalSky;
        bool m_WasFoggy;
        FogMode m_FogMode;
        float m_FogDensity;
        Color m_FogColor, m_SkyColor, m_Equator, m_Ground;
        UnityEngine.Rendering.AmbientMode m_AmbientMode;
        int m_LampState = -1;
        float m_Reflections;

        /// <summary>The time of day while nobody is playing yet. The start screen moves it (<see cref="TitleTown"/>).</summary>
        internal float TitleHour { get; set; } = k_MapHour;

        public float Hour { get; private set; }
        public float DaylightLevel { get; private set; }
        public bool LampsOn => m_LampState == 1;

        void OnEnable()
        {
            if (!m_Sun) m_Sun = RenderSettings.sun;
            m_AmbientMode = RenderSettings.ambientMode;
            m_SkyColor = RenderSettings.ambientSkyColor;
            m_Reflections = RenderSettings.reflectionIntensity;
            m_Equator = RenderSettings.ambientEquatorColor;
            m_Ground = RenderSettings.ambientGroundColor;
            m_WasFoggy = RenderSettings.fog;
            m_FogMode = RenderSettings.fogMode;
            m_FogDensity = RenderSettings.fogDensity;
            m_FogColor = RenderSettings.fogColor;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fog = true;
            m_OriginalSky = RenderSettings.skybox;
            var shader = Resources.Load<Shader>("BurrowsSky");
            if (shader && shader.isSupported)
            {
                m_Sky = new Material(shader) { hideFlags = HideFlags.DontSave };
                RenderSettings.skybox = m_Sky;
            }
            if (m_Sun) RenderSettings.sun = m_Sun;
            m_LampState = -1;
            Update();
        }

        void OnDisable()
        {
            m_Field?.Dispose();
            m_Field = null;
            RenderSettings.ambientMode = m_AmbientMode;
            RenderSettings.ambientSkyColor = m_SkyColor;
            RenderSettings.ambientEquatorColor = m_Equator;
            RenderSettings.ambientGroundColor = m_Ground;
            RenderSettings.reflectionIntensity = m_Reflections;
            RenderSettings.fog = m_WasFoggy;
            RenderSettings.fogMode = m_FogMode;
            RenderSettings.fogDensity = m_FogDensity;
            RenderSettings.fogColor = m_FogColor;
            if (m_Sky)
            {
                RenderSettings.skybox = m_OriginalSky;
                Destroy(m_Sky);
            }
        }

        void Update()
        {
            var state = Economy.GameState.Instance;
            bool playing = state && state.IsSpawned;
            double days = playing ? state.Now : 0;
            // It clears up for Protein Liberation Day, and clouds over again afterwards.
            m_Sunny = Mathf.MoveTowards(m_Sunny, playing && LiberationDirector.OnTheDay ? 1 : 0, Time.deltaTime/12);
            Conditions = m_Preview ? Weather.For(m_PreviewWeather) :
                playing ? Weather.Blend(Weather.At(days), Weather.For(WeatherKind.Clear), Mathf.SmoothStep(0,1,m_Sunny)) : Weather.For(WeatherKind.Clear);
            double seconds = m_Preview ? Time.timeAsDouble :
                playing && state.Settings ? days*state.Settings.RealSecondsPerGameDay : 0;
            m_Flash = Weather.Lightning(seconds,out float rumble)*Conditions.Storm;
            Thunder = rumble*Conditions.Storm;
            Apply(m_Preview ? Mathf.Repeat(m_PreviewHour,24) :
                playing ? (float)DayRules.HourOfDay(days) : TitleHour);
            bool below = Application.isPlaying && Sewers.LocalBelow;
            RenderSettings.reflectionIntensity = below ? .06f : m_Reflections;
            if (below) Underground();
            if (!playing && !m_Preview) FromAbove();
        }

        /// <summary>The start screen sees all of the town at once: only a little haze, and no daylight shining in the sea at night.</summary>
        void FromAbove()
        {
            RenderSettings.fogDensity = .0009f;
            RenderSettings.reflectionIntensity = m_Reflections * Mathf.Lerp(.32f,1,DaylightLevel);
        }

        /// <summary>No sun and no sky in the sewers: only lamps, torches and what falls through the grates.</summary>
        void Underground()
        {
            if (m_Sun) m_Sun.intensity = 0;
            RenderSettings.ambientSkyColor = new Color(.085f,.1f,.09f);
            RenderSettings.ambientEquatorColor = new Color(.068f,.08f,.07f);
            RenderSettings.ambientGroundColor = new Color(.045f,.055f,.046f);
            RenderSettings.fogColor = new Color(.012f,.018f,.014f);
            RenderSettings.fogDensity = .034f;
        }

        const float k_MapHour = 10.5f;

        /// <summary>A clear morning for a moment, for the picture on the phone's map, whatever the time, the weather or the place.
        /// Call <see cref="ShowNow"/> before the frame goes on.</summary>
        internal void ShowTown()
        {
            Conditions = Weather.For(WeatherKind.Clear);
            m_Flash = 0;
            Apply(k_MapHour);
            RenderSettings.reflectionIntensity = m_Reflections;
        }

        /// <summary>Back to the real time and weather, or the dark of the sewers.</summary>
        internal void ShowNow() => Update();

        void LateUpdate()
        {
            var player = Player.FirstPersonController.Local;
            if (!player || SewerRules.Below(player.transform.position) || (Conditions.Rain <= 0 && Conditions.Wet <= 0))
            {
                m_Field?.Hide();
                return;
            }
            m_Field ??= new RainField(transform,m_Lamps);
            m_Field.Draw(player.transform.position, Conditions, DaylightLevel, m_Flash, LampsOn);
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

        public static float WindowLevel(float hour, float seed)
        {
            float time = Mathf.Repeat(hour - 12, 24) + 12;
            float Fade(float start) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, start + .16f, time));
            float evening = Fade(18.3f + seed * 1.8f);
            float bedtime = seed < .23f ? 0 : Fade(22.4f + seed * 3.1f);
            float morning = Fade(29.25f + seed * 1.35f);
            return evening * (1 - bedtime * (1 - morning)) * (1 - Fade(31.1f + seed));
        }

        // Each orbit completes its invisible half below the horizon. Both wrap continuously at midnight.
        public static Quaternion Orbit(float hour, float rise, float set, float elevation, float yaw)
        {
            var length = Mathf.Repeat(set - rise, 24f);
            var elapsed = Mathf.Repeat(hour - rise, 24f);
            var phase = elapsed < length ? elapsed / length : 1f + (elapsed - length) / (24f - length);
            return Quaternion.Euler(elevation * Mathf.Sin(phase * Mathf.PI), yaw + (phase - .5f) * 180f, 0);
        }

        void Apply(float hour)
        {
            Hour = hour;
            var day = Daylight(hour, m_SunriseHour, m_SunsetHour);
            DaylightLevel = day;
            var evening = Evening(hour, m_SunriseHour, m_SunsetHour);
            var weather = Conditions;
            var cover = weather.Cloud;
            var sun = Orbit(hour, m_SunriseHour, m_SunsetHour, m_MaxSunElevation, m_SunYaw);
            var moon = Orbit(hour, m_SunsetHour, m_SunriseHour, m_MoonElevation, m_MoonYaw);

            if (m_Sun)
            {
                // Fade the shadow caster out before switching sides, so shadows never sweep across town.
                var solar = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.5f, 1f, day));
                var lunar = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.5f, 0, day));
                var orbit = day > .5f ? sun : moon;
                m_Sun.transform.rotation = Quaternion.Euler(Mathf.Max(5, Mathf.DeltaAngle(0, orbit.eulerAngles.x)), orbit.eulerAngles.y, 0);
                m_Sun.color = day > .5f ? Color.Lerp(m_DayColor, m_EveningColor, evening) : m_NightColor;
                m_Sun.intensity = lunar * m_NightIntensity * 1.65f + solar * Mathf.Lerp(m_DayIntensity, m_EveningIntensity, evening);
            }

            if (m_Sun)
            {
                m_Sun.intensity *= 1 - cover*.74f;
                m_Sun.color = Color.Lerp(m_Sun.color,new Color(.68f,.77f,.92f),cover*.65f);
            }
            RenderSettings.ambientSkyColor = Color.Lerp(m_NightSky * 2.05f, Color.Lerp(m_DaySky, m_EveningSky, evening), day);
            RenderSettings.ambientEquatorColor = Color.Lerp(m_NightEquator * 2.7f, Color.Lerp(m_DayEquator, m_EveningEquator, evening), day);
            RenderSettings.ambientGroundColor = Color.Lerp(m_NightGround * 3.4f, Color.Lerp(m_DayGround, m_EveningGround, evening), day);

            var light = new Color(.86f,.92f,1)*(.28f*m_Flash);
            RenderSettings.ambientSkyColor = RenderSettings.ambientSkyColor*(1-.24f*cover) + light;
            RenderSettings.ambientEquatorColor = RenderSettings.ambientEquatorColor*(1-.18f*cover) + light*.76f;
            var twilight = (1-cover)*evening * Mathf.SmoothStep(0, 1, day * 2.2f);
            var zenith = Color.Lerp(new Color(.043f,.061f,.17f), new Color(.17f,.55f,.88f), day);
            var horizon = Color.Lerp(new Color(.225f,.295f,.49f), new Color(.94f,.94f,.88f), day);
            zenith = Color.Lerp(zenith, new Color(.265f,.204f,.47f), twilight);
            horizon = Color.Lerp(horizon, m_EveningSkyTint + new Color(.11f,.19f,.13f), twilight);
            zenith = Color.Lerp(zenith,Color.Lerp(new Color(.052f,.073f,.14f),new Color(.32f,.41f,.53f),day),cover) + light;
            horizon = Color.Lerp(horizon,Color.Lerp(new Color(.19f,.24f,.36f),new Color(.72f,.78f,.83f),day),cover) + light;
            RenderSettings.fogColor = Color.Lerp(horizon, zenith, .23f);
            RenderSettings.fogDensity = Mathf.Lerp(.007f, .0038f, day) + twilight * .001f + weather.Mist*.032f;
            if (m_Sky)
            {
                m_Sky.SetVector("_Zenith", zenith);
                m_Sky.SetVector("_Horizon", horizon);
                m_Sky.SetVector("_SunDir", sun * Vector3.back);
                m_Sky.SetVector("_MoonDir", moon * Vector3.back);
                m_Sky.SetFloat("_Day", day);
                m_Sky.SetFloat("_Cover",cover);
                m_Sky.SetFloat("_Flash",m_Flash);
                m_Sky.SetFloat("_Twilight", twilight);
                m_Sky.SetFloat("_Brightness", Mathf.Lerp(.78f + m_NightExposure, m_DayExposure, day));
                m_Sky.SetFloat("_Phase", hour * (Mathf.PI / 12f));
            }

            var lit = LampsLit(hour, m_LampsOnHour, m_LampsOffHour) || weather.Storm > .55f || weather.Mist > .72f ? 1 : 0;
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
