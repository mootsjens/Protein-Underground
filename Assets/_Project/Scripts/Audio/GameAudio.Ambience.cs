using ProteinUnderground.Days;
using ProteinUnderground.Law;
using ProteinUnderground.Player;
using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.Audio
{
    public partial class GameAudio
    {
        AudioSource m_Ambience;
        AudioClip m_AmbientClip;
        AmbientSynth m_Soundscape;
        DayNightLighting m_Lighting;
        float m_NextProbe, m_AmbientFade;

        void StopAmbience()
        {
            if (m_Ambience && m_Ambience.isPlaying) m_Ambience.Stop();
            m_AmbientFade = m_NextProbe = 0;
        }

        void UpdateAmbience()
        {
            var player = FirstPersonController.Local;
            if (!m_State || !player || !player.IsSpawned)
            {
                StopAmbience();
                return;
            }

            if (!m_Ambience)
            {
                m_Lighting = FindFirstObjectByType<DayNightLighting>();
                m_Ambience = NewSource("Neighbourhood ambience", true);
                m_Ambience.priority = 192;
                m_Soundscape = new AmbientSynth(System.Environment.TickCount);
                // The clip wraps, but the reader's oscillators and event timers continue uninterrupted.
                m_AmbientClip = AudioClip.Create("Neighbourhood", AmbientSynth.Rate*30, 2,
                    AmbientSynth.Rate, true, m_Soundscape.Render);
                m_Ambience.clip = m_AmbientClip;
            }

            if (Time.unscaledTime >= m_NextProbe)
            {
                m_NextProbe = Time.unscaledTime + .15f;
                var p = player.transform.position;
                var day = m_Lighting ? m_Lighting.DaylightLevel :
                    DayNightLighting.Daylight((float)DayRules.HourOfDay(m_State.Now), 6, 20);
                bool covered = Physics.Raycast(p + Vector3.up*1.55f, Vector3.up, 8,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                SetEnvironment(m_Soundscape, p, player.transform.right, day, covered);
                if (m_Lighting)
                {
                    m_Soundscape.Rain = m_Lighting.Conditions.Rain;
                    m_Soundscape.Wind = m_Lighting.Conditions.Wind;
                    m_Soundscape.Thunder = m_Lighting.Thunder;
                }
                if (SewerRules.Below(p)) // running water, and the town far away
                {
                    m_Soundscape.Green = m_Soundscape.Yard = m_Soundscape.Pan = m_Soundscape.Wind = 0;
                    m_Soundscape.Rain *= .15f;
                    m_Soundscape.Thunder *= .4f;
                    m_Soundscape.Water = Mathf.Lerp(.35f, 1f, SewerDirector.Water);
                }
            }

            var heat = PlayerHeat.Local;
            float target = heat && heat.IsSearched ? .35f : UI.PanelState.IsOpen ? .65f : 1;
            m_AmbientFade = Mathf.MoveTowards(m_AmbientFade, target, Time.unscaledDeltaTime*.72f);
            m_Ambience.volume = AudioVolumes.Effective(AudioBus.Ambience)*m_AmbientFade;
            if (!m_Ambience.isPlaying && !AudioListener.pause) m_Ambience.Play();
        }

        // Broad overlapping radii follow the Burrows layout. Only the fountain is close
        // enough to need a directional cue. Pan fades at its centre to avoid a sudden flip.
        static void SetEnvironment(AmbientSynth synth, Vector3 p, Vector3 right, float day, bool covered)
        {
            p.y = 0;
            float Near(float x, float z, float inner, float outer) =>
                Mathf.SmoothStep(0,1,Mathf.InverseLerp(outer,inner,(p-new Vector3(x,0,z)).magnitude));
            float park = Near(-84,0,17,48);
            float farm = Near(30,-150,24,62);
            float gardens = Near(0,116,25,62);
            synth.Day = day;
            synth.Green = Mathf.Max(park, Mathf.Max(farm,gardens*.65f));
            synth.Yard = Near(72,34,10,34);
            synth.Water = Near(0,122,2,17);
            synth.Thick = Progress.ProgressDirector.Has(Progress.UpgradeEffect.ShakeFountain) ? 1 : 0;
            var fountain = new Vector3(0,0,122)-p;
            synth.Pan = .68f*Vector3.Dot(right,fountain)/Mathf.Max(2,fountain.magnitude);
            synth.Shelter = covered ? 1 : 0;
        }
    }
}
