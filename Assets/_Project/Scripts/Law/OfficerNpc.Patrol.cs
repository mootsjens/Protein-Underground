using ProteinUnderground.Player;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Law
{
    public partial class OfficerNpc
    {
        const float WarningSeconds = 1.5f;
        const float ReactionSeconds = 1.65f;
        const float SecondWarningSeconds = 1.8f; // 1.14 s voice line and a beat to step aside.
        enum Push { Ordinary, Resisted, Heavy }
        PlayerHeat m_Blocker;
        float m_WarnAt, m_PushAt, m_ResumeAt;
        bool m_HoldingPatrol, m_FollowUp;

        public static bool ResistsShove(float strengthFraction, float roll)
        {
            const float guaranteed = .8f;
            return strengthFraction >= guaranteed || roll < Mathf.Clamp01(strengthFraction / guaranteed);
        }

        public static void EnsureHitbox(GameObject officer)
        {
            if (!officer.TryGetComponent<CapsuleCollider>(out var capsule))
                capsule = officer.AddComponent<CapsuleCollider>();
            capsule.center = Vector3.up * .9f;
            capsule.height = 1.8f;
            capsule.radius = .35f;
            capsule.isTrigger = false;
            capsule.enabled = true;
        }

        public static bool BlocksPath(Vector3 offset, Vector3 forward)
        {
            if (Mathf.Abs(offset.y) > .8f) return false;
            offset.y = 0;
            float ahead = Vector3.Dot(offset, forward);
            return ahead > .05f && ahead < 1.3f && (offset - forward * ahead).sqrMagnitude < .72f * .72f;
        }

        void CancelReaction()
        {
            if (!m_FollowUp) return;
            m_FollowUp = false;
            if (IsSpawned && IsServer) CalmDownRpc();
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        void CalmDownRpc()
        {
            var model = GetComponentInChildren<CharacterModel>();
            if (model) model.EndReaction();
        }

        void ReleasePatrol()
        {
            if (m_HoldingPatrol && m_Agent && m_Agent.isOnNavMesh && Mode != OfficerMode.Search && Mode != OfficerMode.Down)
                m_Agent.isStopped = false;
            m_HoldingPatrol = false;
            CancelReaction();
            m_Blocker = null;
            m_ResumeAt = 0;
        }

        void CheckPatrolPath()
        {
            if (Mode != OfficerMode.Patrol || !m_Agent.isOnNavMesh || !m_Agent.hasPath)
            {
                ReleasePatrol();
                return;
            }
            if (Time.time < m_ResumeAt || m_WritingUp.Value) return;
            var forward = Vector3.ProjectOnPlane(m_Agent.steeringTarget - transform.position, Vector3.up).normalized;
            PlayerHeat nearest = null;
            float best = float.PositiveInfinity;
            foreach (var player in PlayerHeat.All)
            {
                if (!player || !player.IsSpawned || player.IsBusy || player.IsHidden) continue;
                var offset = player.transform.position - transform.position;
                if (!BlocksPath(offset, forward) || offset.sqrMagnitude >= best) continue;
                var chest = Vector3.up * .85f;
                if (Physics.Linecast(transform.position + chest, player.transform.position + chest,
                    out var hit, ~0, QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(player.transform)) continue;
                nearest = player;
                best = offset.sqrMagnitude;
            }
            if (!nearest)
            {
                ReleasePatrol();
                return;
            }
            if (!m_HoldingPatrol)
            {
                m_HoldingPatrol = true;
                m_Agent.isStopped = true;
                m_Agent.velocity = Vector3.zero;
            }
            Face(nearest.transform.position);
            if (nearest != m_Blocker)
            {
                CancelReaction();
                m_Blocker = nearest;
                m_WarnAt = Time.time + .2f; // Let someone crossing the street pass.
                m_PushAt = float.PositiveInfinity;
            }
            if (!nearest.TryGetComponent<FirstPersonController>(out var controller) || controller.KnockedDown ||
                (nearest.TryGetComponent<Gains.PlayerMuscle>(out var muscle) && muscle.IsTraining))
            {
                CancelReaction();
                m_Blocker = null;
                return;
            }
            if (Time.time >= m_WarnAt)
            {
                m_WarnAt = float.PositiveInfinity;
                m_PushAt = Time.time + (m_FollowUp ? SecondWarningSeconds : WarningSeconds);
                WarnRpc(nearest.OwnerClientId, m_FollowUp);
            }
            if (Time.time < m_PushAt) return;
            var side = Vector3.Cross(Vector3.up, forward);
            if (Vector3.Dot(nearest.transform.position - transform.position, side) < 0) side = -side;
            var motion = controller.ClearSide(side);
            if (motion.sqrMagnitude < .01f)
            {
                m_PushAt = Time.time + .25f;
                return;
            }
            // Roll once on the host. Only this same uninterrupted obstruction earns a follow-up.
            var settings = Gains.MuscleConfig.Settings;
            float strength = muscle && settings ? Gains.MuscleRules.Physique(muscle.Muscle, settings) : 0;
            if (!m_FollowUp && ResistsShove(strength, Random.value))
            {
                m_FollowUp = true;
                m_WarnAt = Time.time + ReactionSeconds;
                m_PushAt = float.PositiveInfinity;
                ShoveRpc(nearest.OwnerClientId, Vector3.zero, Push.Resisted);
                return;
            }
            ShoveRpc(nearest.OwnerClientId, motion, m_FollowUp ? Push.Heavy : Push.Ordinary);
            m_FollowUp = false;
            m_Blocker = null;
            m_ResumeAt = Time.time + .48f;
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        void WarnRpc(ulong player, bool angry)
        {
            Audio.GameAudio.Instance?.OfficerMove(transform.position + Vector3.up * 1.55f, angry);
            if (angry)
            {
                var model = GetComponentInChildren<CharacterModel>();
                if (model) model.ShoutAgain();
            }
            if (PlayerHeat.Local && PlayerHeat.Local.OwnerClientId == player)
                UI.PhoneController.Toast(DisplayName, angry ? "I said MOVE!" : "MOVE!", true);
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        void ShoveRpc(ulong player, Vector3 motion, Push result)
        {
            var model = GetComponentInChildren<CharacterModel>();
            if (model) model.PushForward(result == Push.Heavy, result == Push.Resisted);
            if (result == Push.Resisted)
            {
                if (PlayerHeat.Local && PlayerHeat.Local.OwnerClientId == player)
                    UI.PhoneController.Toast("Held your ground", "Step aside before the next shove!", true);
                return;
            }
            foreach (var target in PlayerHeat.All)
                if (target && target.OwnerClientId == player && target.TryGetComponent<FirstPersonController>(out var controller))
                    controller.FallSideways(motion);
        }
    }
}
