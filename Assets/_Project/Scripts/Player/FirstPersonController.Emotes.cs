using UnityEngine;

namespace ProteinUnderground.Player
{
    public partial class FirstPersonController
    {
        float emoteUntil;

        internal bool Emoting => emoteUntil > 0;
        internal bool CanEmote => IsSpawned && IsOwner && m_Identity && m_Identity.Model
            && !Riding && !HandsFull && !TrainingLocked && !SearchLocked && !KnockedDown && !Base.FurnitureMover.Active
            && !(riderHeat && (riderHeat.IsBusy || riderHeat.IsHidden)) && !(riderMuscle && riderMuscle.IsTraining);

        internal void PlayEmote(FlexPose pose)
        {
            if (!CanEmote || pose == FlexPose.Relaxed) return;
            m_Identity.SetPose(pose);
            emoteUntil = Time.time + 2.8f;
        }

        internal void EndEmote()
        {
            if (!Emoting) return;
            emoteUntil = 0;
            if (!m_Identity) return;
            m_Identity.SetPose(FlexPose.Relaxed);
        }

        void UpdateEmote(bool blocked)
        {
            if (!Emoting) return;
            if (blocked || !CanEmote || Time.time >= emoteUntil ||
                m_Move.ReadValue<Vector2>().sqrMagnitude > .04f || m_Jump.IsPressed() || m_Crouch.IsPressed())
                EndEmote();
        }
    }
}
