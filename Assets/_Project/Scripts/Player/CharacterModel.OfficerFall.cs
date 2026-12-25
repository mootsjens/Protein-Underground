using UnityEngine;

namespace ProteinUnderground.Player
{
    public sealed partial class CharacterModel
    {
        bool m_OfficerDown, m_DownFromDive;
        float m_DownElapsed, m_DownRemaining, m_RoadOffset;
        Vector3 m_Away;

        internal void OfficerFall(Vector3 away, float elapsed, float remaining)
        {
            if (!m_OfficerDown)
            {
                m_PushUntil = 0;
                m_DownFromDive = m_DivePhase is Law.TacklePhase.Lunge or Law.TacklePhase.Stumble;
                EndReaction();
                // Baked navigation can be several centimetres above the rendered pavement.
                var origin = transform.position;
                m_RoadOffset = Physics.Raycast(origin + Vector3.up*.32f, Vector3.down, out var hit,
                    .7f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    ? Mathf.Clamp(hit.point.y - origin.y, -.2f, .15f) / transform.lossyScale.y : 0;
            }
            m_OfficerDown = true;
            m_Away = away;
            m_DownElapsed = Mathf.Max(0, elapsed);
            m_DownRemaining = Mathf.Max(0, remaining);
        }

        internal void EndOfficerFall()
        {
            m_OfficerDown = false;
            m_Rig.localRotation = Quaternion.identity;
            m_Rig.localPosition = Vector3.zero;
            m_Stride = m_Speed = m_Swing = 0;
        }

        // Play from the replicated clock so joining mid-fall shows the current pose.
        void PoseDownedOfficer()
        {
            float span = m_DownElapsed + m_DownRemaining;
            if (span <= 0 || m_Away.sqrMagnitude < .01f) return;
            float landing = Mathf.Min(.62f, span * .29f);
            float recovery = Mathf.Min(1.4f, span * .55f);
            float t = Mathf.Clamp01(m_DownElapsed / landing);
            float up = Mathf.Clamp01(1 - m_DownRemaining / recovery);
            float Ease(float a,float b,float x) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
            float weight = Ease(0,m_DownFromDive ? .55f : .25f,t) * (1 - Ease(.78f,1,up));
            float kick = Mathf.Sin(Mathf.PI*t);
            float bounce = Mathf.Sin(Mathf.PI* Mathf.InverseLerp(.76f,1,t));
            float recline = Ease(.05f,.78f,t) * (1 - Ease(.02f,.51f,up));
            float seated = Ease(.04f,.46f,up) * (1 - Ease(.58f,1,up));
            float down = Ease(.12f,.76f,t) * (1 - Ease(.41f,.98f,up));
            float dazed = Ease(.66f,1,t) * (1 - Ease(0,.3f,up));
            float breath = Mathf.Sin(3.7f*m_DownElapsed)*dazed;

            // Rotate only the visual skeleton. The agent and its network transform stay on the path.
            var facing = Quaternion.Inverse(transform.rotation) * Quaternion.LookRotation(-m_Away);
            m_Rig.localRotation = Quaternion.Slerp(m_Rig.localRotation, facing, weight);
            float pelvis = .847f - .69f*down - .029f*dazed + .055f*bounce + .006f*breath;
            float shift = -.32f * Ease(0,.79f,t) * (1 - Ease(.38f,.93f,up));
            m_Rig.localPosition = Vector3.Lerp(m_Rig.localPosition,
                Vector3.up*(pelvis-.847f + down*m_RoadOffset) + m_Rig.localRotation*Vector3.forward*shift, weight);
            // Out of a leap he is thrown back, clear of the chest he ran into.
            if (m_DownFromDive) m_Rig.position += m_Away * (.42f * Ease(0,.3f,t) * (1 - Ease(.38f,.93f,up)));

            var hip = Vector3.up*.847f;
            var torso = Quaternion.Euler(-88*recline + 28*seated + 5*bounce + breath,
                7*seated, 4*kick - 4*seated);
            m_UpperBody.localRotation = Quaternion.Slerp(m_UpperBody.localRotation,torso,weight);
            m_UpperBody.localPosition = Vector3.Lerp(m_UpperBody.localPosition,hip - torso*hip,weight);
            m_Head.localRotation = Quaternion.Slerp(m_Head.localRotation,
                Quaternion.Euler(11*kick + 14*seated + 4*dazed, -14*dazed, 7*dazed),weight);

            for(int i=0;i<2;i++)
            {
                int side = 2*i-1;
                m_Eyes[i].localScale = Vector3.Lerp(m_Eyes[i].localScale,new(1,.09f,1),dazed);
                // Flail on impact, settle beside the torso, then brace and reach forward to rise.
                float spread = 8 + 46*kick + (24+side*6)*dazed + 13*seated;
                var arm = Quaternion.Euler(-56*kick + 17*seated,0,side*spread);
                m_Arms[i].localRotation = Quaternion.Slerp(m_Arms[i].localRotation,arm,weight);
                m_Elbows[i].localRotation = Quaternion.Slerp(m_Elbows[i].localRotation,
                    Quaternion.Euler(-10 - 39*kick - 21*seated,0,0),weight);

                // Solve both legs from the moving hips to the heels. Draw the feet in before standing.
                float reach = (.68f + .045f*side)*Ease(.13f,.83f,t)*(1 - Ease(.16f,.68f,up));
                float heel = .087f + .028f*recline + (.24f+.065f*side)*kick;
                float drop = pelvis - heel;
                float length = Mathf.Sqrt(reach*reach + drop*drop);
                float bend = Mathf.Acos(Mathf.Clamp01(length/(2*Segment)))*Mathf.Rad2Deg;
                float thigh = -Mathf.Atan2(reach,drop)*Mathf.Rad2Deg - bend;
                var leg = Quaternion.Euler(thigh,side*(5+8*down),0);
                m_Legs[i].localRotation = Quaternion.Slerp(m_Legs[i].localRotation,leg,weight);
                m_Knees[i].localRotation = Quaternion.Slerp(m_Knees[i].localRotation,
                    Quaternion.Euler(2*bend,0,0),weight);
                m_Ankles[i].localRotation = Quaternion.Slerp(m_Ankles[i].localRotation,
                    Quaternion.Euler(-thigh-2*bend-72*recline,0,0),weight);
            }
        }
    }
}
