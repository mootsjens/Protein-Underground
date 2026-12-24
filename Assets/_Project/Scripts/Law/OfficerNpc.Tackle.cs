using Unity.Netcode;
using UnityEngine;
using ProteinUnderground.Player;

namespace ProteinUnderground.Law
{
    internal enum TacklePhase : byte { None, Lunge, Stumble, Rebuffed, Landed }

    public static class TackleRules
    {
        // He leaps at a full run, a little faster than he chases. Nobody is caught before his feet leave the ground.
        public const float Leap = .5f, LeapSpeed = 7.2f, Takeoff = .1f, Grip = .6f;
        public const float SkidSeconds = .3f, Recovery = 1.65f, LandedSeconds = 1.25f, Breather = .5f;
        // How wide his arms catch. Less than Grip, because a sidestep takes a moment to get up to speed.
        public const float Hold = .46f;
        // How far his head and shoulders are ahead of his feet when he is flat out.
        public const float Reach = .85f;

        /// <summary>Seconds until a leap from here gets to them if they keep going the way they're going, or -1 when it can't.</summary>
        public static float SecondsToReach(Vector3 offset, Vector3 velocity)
        {
            offset.y = velocity.y = 0;
            float distance = offset.magnitude;
            if (distance <= Grip) return 0;
            float closing = LeapSpeed - Vector3.Dot(velocity, offset / distance);
            if (closing <= 0) return -1;
            float seconds = (distance - Grip) / closing;
            return seconds <= Leap * .9f ? seconds : -1;
        }

        /// <summary>Where he throws himself. He only half allows for sideways movement, and can't correct it in the air.</summary>
        public static Vector3 Aim(Vector3 offset, Vector3 velocity, float seconds, Vector3 fallback)
        {
            offset.y = velocity.y = 0;
            if (offset.sqrMagnitude < .001f) return fallback;
            var sideways = Vector3.ProjectOnPlane(velocity, offset.normalized);
            return (offset + sideways * (seconds * .5f)).normalized;
        }

        /// <summary>How far he slides on his stomach after a miss. Starts at the speed of the leap.</summary>
        public static float Skid(float elapsed)
        {
            float left = 1 - Mathf.Clamp01(elapsed / SkidSeconds);
            return .5f * LeapSpeed * SkidSeconds * (1 - left * left);
        }

        // A short capsule swept along the committed line, never a radial check behind the officer.
        public static bool Contact(Vector3 offset, Vector3 forward, float step)
        {
            if (Mathf.Abs(offset.y) > .85f) return false;
            offset.y = 0;
            float ahead = Vector3.Dot(offset, forward);
            if (ahead < 0) return false;
            var closest = forward * Mathf.Clamp(ahead, .24f, .24f + step);
            return (offset - closest).sqrMagnitude <= Hold * Hold;
        }

        public static bool Resists(float physique, float roll) => roll < Mathf.Clamp01(physique) * .75f;
    }

    public partial class OfficerNpc
    {
        readonly NetworkVariable<TacklePhase> m_Tackle = new();
        readonly NetworkVariable<double> m_PhaseStart = new();
        Vector3 m_LungeDirection, m_TargetWas, m_TargetVelocity;
        float m_Travelled, m_LeapAgainAt;
        bool m_SeesTarget; // as of the last time he thought about it
        CharacterModel m_TackleModel;

        public bool Tackling => m_Tackle.Value == TacklePhase.Lunge;

        // In the air or on the ground: he has to get up before he can do anything else.
        bool OffHisFeet => m_Tackle.Value is TacklePhase.Lunge or TacklePhase.Stumble or TacklePhase.Rebuffed;

        void SetTackle(TacklePhase phase)
        {
            m_PhaseStart.Value = NetworkManager.ServerTime.Time;
            m_Tackle.Value = phase;
            m_Travelled = 0;
        }

        /// <summary>Host, every frame of a chase: close enough to throw himself at them without breaking stride?</summary>
        void TryTackle()
        {
            if (Mode != OfficerMode.Chase || m_RunnerTarget >= 0 || !m_Target || !m_Target.IsSpawned) return;
            var position = m_Target.transform.position;
            var settings = Settings;
            if (!m_SeesTarget || Time.time < m_LeapAgainAt || !settings || m_Lure != 0 || m_WritingUp.Value || m_Target.IsHidden || m_Target.IsBusy
                || !m_Agent.isOnNavMesh) return;
            var offset = position - transform.position;
            if (!PursuitRules.CanStartTackle(Time.time - m_ChaseStartedAt, offset.magnitude, true, settings)) return;
            float seconds = TackleRules.SecondsToReach(offset, m_TargetVelocity);
            if (seconds < 0 || !ClearViewOf(m_Target)
                || (Days.DayDirector.Instance && Days.DayDirector.Instance.IsSafe(position))) return;
            m_LungeDirection = TackleRules.Aim(offset, m_TargetVelocity, seconds, transform.forward);
            m_Agent.ResetPath();
            m_Agent.velocity = Vector3.zero;
            SetTackle(TacklePhase.Lunge);
        }

        /// <summary>Host: how fast they are really going. After every player has moved, or one slow frame makes a runner
        /// look slow and he leaps too early.</summary>
        void LateUpdate()
        {
            if (!IsSpawned || !IsServer || Mode != OfficerMode.Chase || !m_Target || Time.deltaTime <= 0) return;
            var position = m_Target.transform.position;
            var velocity = (position - m_TargetWas) / Time.deltaTime;
            // A jump that big is a teleport, not running.
            m_TargetVelocity = velocity.sqrMagnitude > 400f ? Vector3.zero
                : Vector3.Lerp(m_TargetVelocity, velocity, 1 - Mathf.Exp(-14 * Time.deltaTime));
            m_TargetWas = position;
        }

        void UpdateTackle()
        {
            if (IsServer && m_Tackle.Value == TacklePhase.None) TryTackle();
            var phase = m_Tackle.Value;
            if (phase == TacklePhase.None) return;
            float elapsed = Mathf.Max(0, (float)(NetworkManager.ServerTime.Time - m_PhaseStart.Value));
            if (!m_TackleModel) m_TackleModel = GetComponentInChildren<CharacterModel>();
            if (m_TackleModel) m_TackleModel.TacklePose(phase, elapsed);
            if (!IsServer) return;
            if (phase == TacklePhase.Lunge) Leap(elapsed);
            else
            {
                if (phase == TacklePhase.Stumble) Glide(TackleRules.Skid(elapsed));
                else if (phase == TacklePhase.Rebuffed) Glide(-.45f * TackleRules.Skid(elapsed));
                if (elapsed >= (phase == TacklePhase.Landed ? TackleRules.LandedSeconds : TackleRules.Recovery))
                {
                    SetTackle(TacklePhase.None);
                    m_LeapAgainAt = Time.time + TackleRules.Breather; // a few steps first
                }
            }
        }

        /// <summary>Host: move to this far along the line of the leap, unless something is in the way.</summary>
        void Glide(float travel)
        {
            float step = travel - m_Travelled;
            m_Travelled = travel;
            if (Mathf.Abs(step) < .0001f || !m_Agent.isOnNavMesh) return;
            var way = m_LungeDirection * Mathf.Sign(step);
            step = Mathf.Abs(step);
            step = Mathf.Min(step, Room(way, step, m_Tackle.Value == TacklePhase.Stumble ? TackleRules.Reach : 0, out _));
            m_Agent.Move(way * step);
        }

        /// <summary>How far he can go before he hits something. A stretched-out body stops short by its own length,
        /// except for the person he is after: that is where his arms go.</summary>
        float Room(Vector3 way, float step, float reach, out bool target)
        {
            target = false;
            if (!Physics.SphereCast(transform.position + Vector3.up * .92f, .31f, way, out var hit, step + reach + .03f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return float.PositiveInfinity;
            target = m_Target && hit.transform.IsChildOf(m_Target.transform);
            return Mathf.Max(0, hit.distance - .03f - (target ? 0 : reach));
        }

        void Leap(float elapsed)
        {
            // Whatever happens to them now, he is already in the air.
            bool reachable = m_Target && m_Target.IsSpawned && !m_Target.IsBusy && !m_Target.IsHidden &&
                !(Days.DayDirector.Instance && Days.DayDirector.Instance.IsSafe(m_Target.transform.position));
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(m_LungeDirection),
                900 * Time.deltaTime);
            float travel = TackleRules.LeapSpeed * Mathf.Min(elapsed, TackleRules.Leap);
            float step = travel - m_Travelled;
            m_Travelled = travel;
            // Test the entire frame's reach, including on a slow host. Don't pass through a wall or another body.
            float room = Room(m_LungeDirection, step, TackleRules.Reach, out bool brushing);
            bool blocked = room < step;
            if (blocked) step = room;
            if (reachable)
            {
                var offset = m_Target.transform.position - transform.position;
                if (TackleRules.Contact(offset, m_LungeDirection, step) && ClearViewOf(m_Target))
                {
                    float close = Mathf.Clamp(Vector3.Dot(offset, m_LungeDirection) - .8f, 0, step);
                    if (close > 0) m_Agent.Move(m_LungeDirection * close);
                    // Right in front of him: he still has to jump first.
                    if (elapsed >= TackleRules.Takeoff) ResolveTackle();
                    return;
                }
            }
            if (step > 0) m_Agent.Move(m_LungeDirection * step);
            // Head first into a wall: he bounces off. Brushing past the person he's after doesn't count.
            if (blocked && !brushing) SetTackle(TacklePhase.Rebuffed);
            else if (elapsed >= TackleRules.Leap) SetTackle(TacklePhase.Stumble);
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
                if (player.TryGetComponent<FirstPersonController>(out var strong)) strong.ShrugOff();
                if (player.IsOwner) UI.PhoneController.Toast("Tackle resisted", "He's off balance. Run!", false);
            }
            else if (player.TryGetComponent<FirstPersonController>(out var controller))
                controller.FallSideways(direction * .55f, true);
        }
    }
}
