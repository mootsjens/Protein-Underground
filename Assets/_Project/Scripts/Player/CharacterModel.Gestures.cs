using UnityEngine;

namespace ProteinUnderground.Player
{
    public sealed partial class CharacterModel
    {
        float gestureTime, gestureWeight;
        FlexPose gesture;

        void UpdateGesture()
        {
            bool active = Pose is FlexPose.Wave or FlexPose.FlipOff;
            if (active && gesture != Pose)
            {
                gesture = Pose;
                gestureTime = gestureWeight = 0;
            }
            gestureTime += Time.deltaTime;
            gestureWeight = Mathf.MoveTowards(gestureWeight, active ? 1 : 0, Time.deltaTime*4.5f);
        }

        void GestureArm(int i)
        {
            if (m_Npc && gestureWeight <= 0 && gesture == FlexPose.Relaxed) return;
            var hand = m_Hands[i];
            hand.localRotation = m_RestHands[i];
            if (gestureWeight <= 0) { gesture = FlexPose.Relaxed; return; }
            bool wave = gesture == FlexPose.Wave;
            float weight = Mathf.SmoothStep(0,1,gestureWeight);
            float sway = Mathf.Sin(gestureTime*12);
            var arm = m_Arms[i];
            var elbow = m_Elbows[i];
            var upper = wave ? new Vector3(.9f,.19f,.37f) : new Vector3(.44f,-.38f,.81f);
            var lower = wave ? new Vector3(.12f+.38f*sway,1,.17f) : new Vector3(-.05f,.97f,.25f);
            // Orient each bone toward its child and keep the palm facing the audience for the wave.
            var frame = m_UpperBody.rotation;
            var shoulderTarget = Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.forward,upper),-upper)
                * Quaternion.FromToRotation(elbow.localPosition,Vector3.down);
            arm.localRotation = Quaternion.Slerp(arm.localRotation, shoulderTarget,weight);
            var elbowTarget = Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.forward,lower),-lower)
                * Quaternion.FromToRotation(hand.localPosition,Vector3.down);
            elbow.rotation = Quaternion.Slerp(elbow.rotation,frame*elbowTarget,weight);
            var palm = wave ? Quaternion.Euler(0,0,174-31*sway) : Quaternion.Euler(177,0,9);
            hand.rotation = Quaternion.Slerp(hand.rotation,frame*palm,weight);
            for (int j=0;j<4;j++)
            {
                var digit = m_Fingers[i,j];
                // Digits run from the thumb side to the little finger.
                bool folded = !wave && j!=1;
                digit.localRotation = Quaternion.Slerp(digit.localRotation,
                    folded ? Quaternion.Euler(-146,0,0) : Quaternion.Euler(0,0,wave ? (1.5f-j)*9 : 0),weight);
                digit.localScale = Vector3.Lerp(digit.localScale,new Vector3(1,folded ? .65f : wave ? 1 : 1.15f,1),weight);
            }
        }
    }
}
