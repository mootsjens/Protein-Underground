using ProteinUnderground.Progress;
using ProteinUnderground.World;
using UnityEngine;

namespace ProteinUnderground.Player
{
    /// <summary>
    /// The local player's big moment after a rank-up: flex, and see it from outside with the crowd around you. It waits until they stand
    /// still and nobody is after them. Walking, jumping, crouching or opening anything ends it at once, like every emote.
    /// </summary>
    public partial class FirstPersonController
    {
        float m_MomentUntil, m_MomentFrom, m_StillSince, m_FilmFrom, m_FilmUntil = -1;
        int m_Shot;
        bool m_HasShot;
        Vector3 m_ShotPivot, m_ShotArm;

        /// <summary>A rank-up moment is still to come.</summary>
        internal bool MomentWaiting => Time.time < m_MomentUntil;
        internal bool Celebrating => Emoting && emoteUntil == m_FilmUntil;
        /// <summary>The local player is looking at themselves from outside.</summary>
        internal static bool OnFilm => Local && Local.Celebrating && Time.time - Local.m_FilmFrom >= CelebrationRules.FrontAt;

        internal void AwaitMoment()
        {
            m_MomentFrom = Time.time + .6f; // let the deal and its sounds finish
            m_MomentUntil = Time.time + CelebrationRules.Patience;
        }

        /// <summary>An officer is chasing this player.</summary>
        internal bool Hunted
        {
            get
            {
                foreach (var officer in Law.OfficerNpc.All)
                    if (officer && officer.Pursuing(OwnerClientId)) return true;
                return false;
            }
        }

        void UpdateMoment(bool blocked)
        {
            if (Celebrating)
            {
                if (Hunted) EndEmote();
                else m_Identity.SetPose(Time.time - m_FilmFrom < CelebrationRules.CrowdAt ? FlexPose.DoubleBiceps : FlexPose.LatSpread);
                return;
            }
            if (!MomentWaiting) return;
            if (blocked || !CanEmote || Emoting || !m_Controller.isGrounded || m_Crouching.Value || UI.PhoneController.CameraUp
                || m_Move.ReadValue<Vector2>().sqrMagnitude > .04f || m_Jump.IsPressed() || m_Crouch.IsPressed()
                || Raids.RaidDirector.IsSearching || Hunted)
            {
                m_StillSince = Time.time;
                return;
            }
            if (Time.time < m_MomentFrom || Time.time - m_StillSince < CelebrationRules.StandStill) return;
            m_MomentUntil = 0;
            m_Shot = 0;
            m_HasShot = false;
            m_FilmFrom = Time.time;
            PlayEmote(FlexPose.DoubleBiceps);
            emoteUntil = m_FilmUntil = Time.time + CelebrationRules.Seconds;
            ProgressDirector.Instance?.RequestCrowd();
        }

        /// <summary>After the body has moved. The camera goes back to the eyes by itself on the next frame.</summary>
        internal void FilmMoment()
        {
            if (!IsOwner || !m_Identity || !m_Identity.Model) return;
            float t = Time.time - m_FilmFrom;
            if (!Celebrating || t < CelebrationRules.FrontAt)
            {
                m_Identity.Model.Film(false);
                return;
            }
            int shot = t < CelebrationRules.CrowdAt ? 1 : 2;
            if (shot != m_Shot)
            {
                m_Shot = shot;
                m_HasShot = shot == 1 ? FindShot(0, 70, 2.7f, .95f, 1.4f, .1f) : FindShot(180, 180, 3.4f, 1.95f, 1.3f, .45f);
            }
            m_Identity.Model.Film(m_HasShot);
            if (!m_HasShot) return;
            // Creep in a little and drift round.
            float along = shot == 1 ? Mathf.InverseLerp(CelebrationRules.FrontAt,CelebrationRules.CrowdAt,t)
                : Mathf.InverseLerp(CelebrationRules.CrowdAt,CelebrationRules.Seconds,t);
            WatchSet(m_ShotPivot + Quaternion.Euler(0,Mathf.Lerp(-3,3,along),0)*m_ShotArm*Mathf.Lerp(1,.88f,along),
                m_ShotPivot + Vector3.up*(shot == 2 ? CelebrationRules.BannerRoom : 0));
        }

        /// <summary>Tries the directions round the player, counted in degrees from their nose, and keeps the best one with room for a camera.</summary>
        bool FindShot(float ideal, float reach, float distance, float eye, float pivot, float crowdWeight)
        {
            var middle = transform.position + Vector3.up*pivot;
            var watchers = ModularNpc.Watchers(transform,CelebrationRules.CrowdRange,true);
            float best = 0;
            for (float off = -reach; off <= reach; off += 20)
            {
                // Straight on hides the crowd behind the player, or the player behind their own back.
                if (Mathf.Abs(off) < 12) continue;
                var arm = Quaternion.Euler(0,ideal+off,0)*transform.forward*distance + Vector3.up*(eye-pivot);
                float length = arm.magnitude;
                float room = Physics.SphereCast(middle,.2f,arm/length,out var hit,length,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                    ? hit.distance - .1f : length;
                int seen = 0;
                var from = middle + arm/length*room;
                foreach (var npc in watchers)
                {
                    var to = npc.transform.position + Vector3.up*1.2f - from;
                    if (Vector3.Angle(-arm,to) < 34 && to.sqrMagnitude > 2.25f) seen++;
                }
                float score = CelebrationRules.Score(room,length,off,seen,crowdWeight);
                if (score <= best) continue;
                best = score;
                m_ShotPivot = middle;
                m_ShotArm = arm/length*room;
            }
            return best > 0;
        }
    }
}
