using ProteinUnderground.Sales;
using UnityEngine;

namespace ProteinUnderground.Player
{
    // A rank-up: the player seen from outside, and the people who clap, gawp or can't bear to look.
    public sealed partial class CharacterModel
    {
        bool m_OnFilm, m_WasAwed;

        /// <summary>For the owner: show the whole body to their own camera, which is somewhere else for now.</summary>
        internal void Film(bool on)
        {
            if (m_OnFilm == on) return;
            m_OnFilm = on;
            ShowInMirror(false);
        }

        /// <summary>Eyes wide, brows up, mouth open: 0 to 1.</summary>
        float Awe => Mood == DealMood.Gawp ? Between(MoodTime,.02f,.25f,4.4f,4.9f) : 0;

        void Clap(float weight, float t)
        {
            // Everybody has their own rhythm, and the keen ones clap over their heads.
            float beat = t*(3.3f + Mathf.Repeat(m_IdleOffset*.61f,1));
            bool high = Mathf.Repeat(m_IdleOffset*.37f,1) > .6f;
            float open = Mathf.Pow(Mathf.Abs(Mathf.Sin(beat*Mathf.PI)),.8f);
            for (int i = 0; i < 2; i++)
            {
                float side = i*2-1;
                var at = high ? new Vector3(side*(.032f+.13f*open),1.67f,.3f)
                    : new Vector3(side*(.032f+.11f*open),1.19f,.31f+.06f*m_Physique);
                PlaceHand(i,at,new Vector3(side*.95f,high ? -.4f : -1,-.15f),
                    Quaternion.LookRotation(new Vector3(-side,0,.35f*open),new Vector3(0,-.85f,-.5f)),weight);
            }
        }

        // Both hands to the cheeks.
        void HoldFace(float weight)
        {
            for (int i = 0; i < 2; i++)
            {
                float side = i*2-1;
                PlaceHand(i,new Vector3(side*.135f,1.45f,.09f),new Vector3(side,-.8f,.35f),
                    Quaternion.LookRotation(new Vector3(-side,0,-.25f),new Vector3(side*.12f,-1,.1f)),weight);
            }
        }

        // Reach solves in unscaled bone lengths.
        Vector3 Unscaled(Transform arm, Vector3 goal) => arm.position + (goal-arm.position)/m_Rig.lossyScale.y;

        // In the upper body's space, with the palm along +Z and the fingers along -Y of its turn.
        void PlaceHand(int i, Vector3 at, Vector3 pole, Quaternion palm, float weight)
        {
            var arm = m_Arms[i];
            var elbow = m_Elbows[i];
            var hand = m_Hands[i];
            var frame = m_UpperBody.rotation;
            // Move the hand, not the joints: hanging and raised arms are half a turn apart, and the joints would take the long way round.
            var start = hand.position;
            var bend = elbow.position - (arm.position+start)*.5f;
            var upper = arm.rotation;
            var lower = elbow.rotation;
            Reach(arm,elbow,hand,Unscaled(arm,start),bend);
            upper = Quaternion.Inverse(arm.rotation)*upper;
            lower = Quaternion.Inverse(elbow.rotation)*lower;
            // In front of the body on the way.
            var path = Vector3.Lerp(m_UpperBody.InverseTransformPoint(start),at,weight) + Vector3.forward*(.6f*weight*(1-weight));
            Reach(arm,elbow,hand,Unscaled(arm,m_UpperBody.TransformPoint(path)),Vector3.Slerp(bend.normalized,frame*pole.normalized,weight));
            var forearm = elbow.rotation; // turning the upper arm takes it along
            arm.rotation *= Quaternion.Slerp(upper,Quaternion.identity,weight);
            elbow.rotation = forearm * Quaternion.Slerp(lower,Quaternion.identity,weight);
            var wrist = Quaternion.Inverse(elbow.rotation)*frame*palm;
            hand.localRotation = Quaternion.Slerp(hand.localRotation,wrist,weight);
            for (int j = 0; j < 4; j++)
            {
                m_Fingers[i,j].localRotation = Quaternion.Slerp(m_Fingers[i,j].localRotation,Quaternion.identity,weight);
                m_Fingers[i,j].localScale = Vector3.Lerp(m_Fingers[i,j].localScale,Vector3.one,weight);
            }
        }
    }
}
