using System.Threading.Tasks;
using ProteinUnderground.Days;
using ProteinUnderground.Law;
using ProteinUnderground.Player;
using ProteinUnderground.Sales;
using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.Audio
{
    // Music that follows this player's own trouble: friends in a co-op game each hear their own chase.
    public partial class GameAudio
    {
        // Made once per run, in the background: it takes a few seconds, and the main menu shouldn't wait for it.
        static Task<short[][]> s_MusicLayers;

        ReactiveMusic m_Reactive;
        AudioClip m_ReactiveClip;
        readonly EscapeWatch m_EscapeWatch = new();
        bool m_MusicFailed, m_GotAway;

        void StartMusic()
        {
            if (s_MusicHushed)
                return;
            if (m_ReactiveClip != null)
                StartLoop(m_Music, SoundId.MusicLoop, m_ReactiveClip);
            else if (m_MusicFailed)
                StartLoop(m_Music, SoundId.MusicLoop);
            // Otherwise UpdateMusic starts it as soon as the layers are ready.
        }

        void PrepareMusic()
        {
            if (m_ReactiveClip != null || m_MusicFailed)
                return;
            s_MusicLayers ??= Task.Run(SoundSynth.MusicLayers);
            if (!s_MusicLayers.IsCompleted)
                return;
            if (s_MusicLayers.IsFaulted)
            {
                Debug.LogWarning($"[GameAudio] No reactive music, playing the plain tune instead: {s_MusicLayers.Exception}");
                m_MusicFailed = true;
            }
            else
            {
                m_Reactive = new ReactiveMusic(s_MusicLayers.Result);
                // The clip wraps, but the stream behind it just carries on.
                m_ReactiveClip = AudioClip.Create("Reactive music", ReactiveMusic.Rate * 60, 1, ReactiveMusic.Rate, true, m_Reactive.Render);
            }
            StartMusic();
        }

        void ReleaseMusic()
        {
            if (m_ReactiveClip != null)
                Destroy(m_ReactiveClip);
        }

        void UpdateMusic()
        {
            PrepareMusic();
            if (m_Reactive == null)
                return;
            var local = PlayerHeat.Local;
            var player = FirstPersonController.Local;
            if (m_State == null || local == null || player == null)
            {
                m_EscapeWatch.Reset();
                m_GotAway = false;
                m_Reactive.Night = m_Reactive.Threat = 0f;
                m_Reactive.Hidden = false;
                m_Reactive.Level = 1f;
                return;
            }

            m_Reactive.Night = 1f - (m_Lighting != null ? m_Lighting.DaylightLevel
                : DayNightLighting.Daylight((float)DayRules.HourOfDay(m_State.Now), 6f, 20f));

            var threat = 0f;
            var chased = !local.IsBusy && ChaseThreat(local, player.transform.position, out threat);
            if (m_EscapeWatch.Step(Time.deltaTime, chased, local.IsBusy))
            {
                m_Reactive.PlayEscape();
                m_GotAway = true;
            }
            // Once you've got away the heartbeat stops, even if you stay in the bin.
            if (chased || !local.IsHidden)
                m_GotAway = false;
            m_Reactive.Threat = threat;
            m_Reactive.Hidden = local.IsHidden && !m_GotAway;
            m_Reactive.Level = local.IsBusy ? 0.4f : 1f;
        }

        /// <summary>Whether anyone is after this player, and how threatening the worst of them is.</summary>
        static bool ChaseThreat(PlayerHeat local, Vector3 position, out float threat)
        {
            threat = 0f;
            var id = local.OwnerClientId;
            var chased = false;
            var officers = OfficerNpc.All;
            for (var i = 0; i < officers.Count; i++)
            {
                var officer = officers[i];
                if (officer == null || !officer.IsSpawned)
                    continue;
                var distance = Vector3.Distance(position, officer.transform.position);
                if (officer.Pursuing(id))
                {
                    chased = true;
                    threat = Mathf.Max(threat, MusicRules.Threat(distance, officer.LookingForPlayer));
                }
                else if (officer.Mode == OfficerMode.Patrol && officer.Alert >= MusicRules.SuspiciousFrom && distance < MusicRules.SuspiciousRange)
                    threat = Mathf.Max(threat, MusicRules.Suspicious);
            }
            // The buyer who just tore off his moustache. Until then the music doesn't give him away.
            var stranger = StrangerNpc.Instance;
            if (stranger != null && stranger.Closing(id))
            {
                chased = true;
                threat = Mathf.Max(threat, MusicRules.Threat(Vector3.Distance(position, stranger.transform.position), false));
            }
            return chased;
        }
    }
}
