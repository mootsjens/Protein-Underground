using Unity.Netcode;
using UnityEngine;
using ProteinUnderground.Player;

namespace ProteinUnderground.Law
{
    internal enum TacklePhase : byte { None, Windup, Lunge, Stumble, Rebuffed, Landed }

    public static class TackleRules
    {
        public const float Windup = .58f, Lunge = .34f, Travel = 2.25f, Recovery = 1.65f;

        // A short capsule swept along the committed line, never a radial check behind the officer.
        public static bool Contact(Vector3 offset, Vector3 forward, float step)
        {
            if (Mathf.Abs(offset.y) > .85f) return false;
            offset.y = 0;
            float ahead = Vector3.Dot(offset, forward);
            if (ahead < 0) return false;
            var closest = forward * Mathf.Clamp(ahead, .24f, .24f + step);
            return (offset - closest).sqrMagnitude <= .7f * .7f;
        }

        public static bool Resists(float physique, float roll) => roll < Mathf.Clamp01(physique) * .75f;
    }

    public partial class OfficerNpc
    {
        readonly NetworkVariable<TacklePhase> m_Tackle = new();
        readonly NetworkVariable<double> m_PhaseStart = new();
        Vector3 m_LungeDirection;
        float m_Travelled;
        CharacterModel m_TackleModel;

        public bool Tackling => m_Tackle.Value is TacklePhase.Windup or TacklePhase.Lunge;

        void SetTackle(TacklePhase phase)
        {
            m_PhaseStart.Value = NetworkManager.ServerTime.Time;
            m_Tackle.Value = phase;
        }

        void BeginTackle(Vector3 target)
        {
            var line = Vector3.ProjectOnPlane(target - transform.position, Vector3.up);
            m_LungeDirection = line.sqrMagnitude > .001f ? line.normalized : transform.forward;
            m_Agent.ResetPath();
            m_Agent.velocity = Vector3.zero;
            transform.rotation = Quaternion.LookRotation(m_LungeDirection);
            m_Travelled = 0;
            SetTackle(TacklePhase.Windup);
        }

        void UpdateTackle()
        {
            var phase = m_Tackle.Value;
            if (phase == TacklePhase.None) return;
            float elapsed = (float)(NetworkManager.ServerTime.Time - m_PhaseStart.Value);
            if (!m_TackleModel) m_TackleModel = GetComponentInChildren<CharacterModel>();
            if (m_TackleModel) m_TackleModel.TacklePose(phase, elapsed);
            if (!IsServer) return;
            if (phase is TacklePhase.Stumble or TacklePhase.Rebuffed or TacklePhase.Landed)
            {
                if (elapsed >= (phase == TacklePhase.Landed ? .65f : TackleRules.Recovery))
                    SetTackle(TacklePhase.None);
                return;
            }
            if (!m_Target || !m_Target.IsSpawned || m_Target.IsBusy || !m_Agent.isOnNavMesh ||
                (Days.DayDirector.Instance && Days.DayDirector.Instance.IsSafe(m_Target.transform.position)))
            {
                SetTackle(TacklePhase.None);
                return;
            }
            transform.rotation = Quaternion.LookRotation(m_LungeDirection);
            if (phase == TacklePhase.Windup)
            {
                if (elapsed >= TackleRules.Windup) SetTackle(TacklePhase.Lunge);
                return;
            }

            float t = Mathf.Clamp01(elapsed / TackleRules.Lunge);
            float travel = TackleRules.Travel * t * (2 - t);
            float step = travel - m_Travelled;
            m_Travelled = travel;
            var offset = m_Target.transform.position - transform.position;
            // Test the entire frame's reach, including on a slow host. Don't pass through a wall or another body.
            bool blocked = Physics.SphereCast(transform.position + Vector3.up * .92f, .31f, m_LungeDirection,
                out var hit, step + .03f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (blocked) step = Mathf.Max(0, hit.distance - .03f);
            if (TackleRules.Contact(offset, m_LungeDirection, step) && ClearViewOf(m_Target))
            {
                float close = Mathf.Clamp(Vector3.Dot(offset, m_LungeDirection) - .8f, 0, step);
                if (close > 0) m_Agent.Move(m_LungeDirection * close);
                ResolveTackle();
                return;
            }
            if (step > 0) m_Agent.Move(m_LungeDirection * step);
            if (blocked || t >= 1) SetTackle(TacklePhase.Stumble);
        }

        void ResolveTackle()
        {
            var target = m_Target;
            var muscle = target.GetComponent<Gains.PlayerMuscle>();
            var settings = Gains.MuscleConfig.Settings;
            if (muscle && settings && !muscle.IsOutOfControl &&
                TackleRules.Resists(Gains.MuscleRules.Physique(muscle.Muscle, settings), Random.value))
            {
                SetTackle(TacklePhase.Rebuffed);
                TackleResultRpc(target.NetworkObject, true, m_LungeDirection);
                return;
            }

            // The regular search handles berserk knockdowns and witnessed deals.
            var kind = m_Witnessed.Contains(target.OwnerClientId) ? SearchKind.Witnessed : SearchKind.Patrol;
            if (HeatDirector.Instance.ServerStartSearch(target, this, kind))
            {
                SetTackle(TacklePhase.Landed);
                TackleResultRpc(target.NetworkObject, false, m_LungeDirection);
            }
            else if (Mode == OfficerMode.Chase) SetTackle(TacklePhase.Stumble);
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        void TackleResultRpc(NetworkObjectReference target, bool resisted, Vector3 direction)
        {
            if (!target.TryGet(out var player)) return;
            if (resisted)
            {
                if (player.IsOwner) UI.PhoneController.Toast("Tackle resisted", "He's off balance. Run!", false);
            }
            else if (player.TryGetComponent<FirstPersonController>(out var controller))
                controller.FallSideways(direction * .18f, true);
        }
    }
}
