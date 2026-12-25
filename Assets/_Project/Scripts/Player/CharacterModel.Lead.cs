using UnityEngine;

namespace ProteinUnderground.Player
{
    public sealed partial class CharacterModel
    {
        /// <summary>Where the dog on the lead is pulling to (world), or null without a dog. Held in the left hand.</summary>
        internal Vector3? LeadTo;

        internal Vector3 LeadHand => m_Hands[0] ? m_Hands[0].TransformPoint(.02f,-.064f,0) : transform.position + Vector3.up;

        void HoldLead()
        {
            if (LeadTo == null || m_Reacting || ReplyTo || gestureWeight > 0 || Umbrella) return;
            var arm = m_Arms[0];
            var pull = m_Rig.InverseTransformPoint(LeadTo.Value) - m_Rig.InverseTransformPoint(arm.position);
            // A slack lead hangs from a relaxed arm; a tight one pulls it out.
            float tight = Mathf.InverseLerp(.9f,1.9f,new Vector2(pull.x,pull.z).magnitude);
            var rest = new Vector3(-.12f,-.42f,.16f);
            var goal = Vector3.Lerp(rest,pull.normalized*.5f+Vector3.down*.06f,tight*.8f);
            var frame = m_Rig.rotation;
            Reach(arm,m_Elbows[0],m_Hands[0],arm.position+frame*goal,frame*new Vector3(-.6f,-1,-.4f));
            for (int j=0;j<4;j++) m_Fingers[0,j].localRotation = Quaternion.Euler(-80,0,0);
        }
    }
}
