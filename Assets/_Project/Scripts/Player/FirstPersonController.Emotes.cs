using UnityEngine;

namespace ProteinUnderground.Player
{
    public partial class FirstPersonController
    {
        float emoteUntil;
        internal bool Emoting => emoteUntil > 0;
        internal bool CanEmote => IsSpawned && IsOwner && m_Identity && m_Identity.Model
            && !Riding && !TrainingLocked && !SearchLocked && !KnockedDown && !Base.FurnitureMover.Active
            && !(riderHeat && riderHeat.IsBusy) && !(riderMuscle && riderMuscle.IsTraining);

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
            if (m_Identity.Model) m_Identity.Model.ShowInMirror(false);
        }

        void UpdateEmote(bool blocked)
        {
            if (!Emoting) return;
            if (blocked || !CanEmote || Time.time >= emoteUntil ||
                m_Move.ReadValue<Vector2>().sqrMagnitude > .04f || m_Jump.IsPressed() || m_Crouch.IsPressed())
                EndEmote();
        }

        void FrameEmote()
        {
            Vector3 aim = transform.position + Vector3.up * 1.16f;
            Vector3 facing = transform.forward;
            float distance = 0;
            Vector3 best = facing;
            // Prefer a straight-on view, then try either shoulder when facing a wall.
            for (int i=0;i<5;i++)
            {
                float yaw = i==0 ? 0 : (i%2==0 ? 1 : -1)*((i+1)/2)*46;
                var direction = Quaternion.Euler(0,yaw,0)*facing;
                float room = Physics.SphereCast(aim,.19f,direction,out var hit,1.85f,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) ? hit.distance : 1.85f;
                if (room>distance) { best=direction; distance=room; }
                if (distance>=1.6f) break;
            }
            m_Identity.Model.ShowInMirror(distance>.62f);
            if (distance>.62f) WatchSet(aim+best*distance,aim);
        }
    }
}
