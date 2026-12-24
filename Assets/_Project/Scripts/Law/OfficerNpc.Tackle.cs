using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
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

        // A player who joined judges the leap on their own screen, and the host hears about it a little later.
        public const float ClaimSeconds = .7f, ClaimDistance = 3.5f;

        /// <summary>Whether he is still in the air here, on his way from where he took off. The slide after it catches nobody.</summary>
        public static bool InLeap(Vector3 from, Vector3 at, Vector3 direction) =>
            Vector3.Dot(at - from, direction) <= LeapSpeed * Leap;

        /// <summary>Host: could a player who joined have been caught by this leap? They are trusted, so this only turns down leftovers.</summary>
        public static bool Believable(double sinceTakeoff, Vector3 offset)
        {
            offset.y = 0;
            return sinceTakeoff <= Leap + ClaimSeconds && offset.sqrMagnitude <= ClaimDistance * ClaimDistance;
        }

        // What smoothing adds to the round trip, there and back: .31 measured with 90 to 250 ms of it, a bit more on a slow PC.
        const float Smoothing = .36f;

        /// <summary>How much further a player who joined is than the host sees, by the time they see him do what he does now.</summary>
        public static Vector3 Lead(Vector3 velocity, float roundTrip)
        {
            velocity.y = 0;
            return velocity * (Smoothing + Mathf.Clamp(roundTrip, 0, .5f));
        }

        public static bool Resists(float physique, float roll) => roll < Mathf.Clamp01(physique) * .75f;
    }

    public partial class OfficerNpc
    {
        readonly NetworkVariable<TacklePhase> m_Tackle = new();
        readonly NetworkVariable<double> m_PhaseStart = new();
        // The line of the leap, so the player he is after can judge it on their own screen.
        readonly NetworkVariable<Vector3> m_LungeDirection = new();
        readonly NetworkVariable<Vector3> m_LeapFrom = new();
        Vector3 m_TargetWas, m_TargetVelocity;
        float m_Travelled, m_LeapAgainAt;
        double m_LeapStart; // host: the latest leap. On the screen of a player who joined: the latest one judged there.
        float m_LeapSeenAt;
        bool m_CalledIt;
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
            var offset = Expected(position) - transform.position;
            if (!PursuitRules.CanStartTackle(Time.time - m_ChaseStartedAt, offset.magnitude, true, settings)) return;
            float seconds = TackleRules.SecondsToReach(offset, m_TargetVelocity);
            if (seconds < 0 || !ClearViewOf(m_Target)
                || (Days.DayDirector.Instance && Days.DayDirector.Instance.IsSafe(position))) return;
            m_LungeDirection.Value = TackleRules.Aim(offset, m_TargetVelocity, seconds, transform.forward);
            m_Agent.ResetPath();
            m_Agent.velocity = Vector3.zero;
            m_LeapFrom.Value = transform.position;
            SetTackle(TacklePhase.Lunge);
            m_LeapStart = m_PhaseStart.Value;
        }

        float RoundTrip => NetworkManager.NetworkConfig.NetworkTransport.GetCurrentRtt(m_Target.OwnerClientId) / 1000f;

        /// <summary>Host: where the player he is after will be on their own screen, once they see what he does now.
        /// Without this, somebody who joined and keeps walking can never be caught.</summary>
        Vector3 Expected(Vector3 seen)
        {
            if (m_Target.IsOwner) return seen;
            var lead = TackleRules.Lead(m_TargetVelocity, RoundTrip);
            if (lead.sqrMagnitude < .01f || !NavMesh.SamplePosition(seen, out var ground, 1, NavMesh.AllAreas)) return seen;
            // Not through a wall.
            if (NavMesh.Raycast(ground.position, ground.position + lead, out var edge, NavMesh.AllAreas))
                lead = Vector3.ClampMagnitude(lead, edge.distance);
            return seen + lead;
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
            if (!IsServer)
            {
                JudgeLeap(phase);
                return;
            }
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
            var way = m_LungeDirection.Value * Mathf.Sign(step);
            step = Mathf.Abs(step);
            step = Mathf.Min(step, Room(way, step, m_Tackle.Value == TacklePhase.Stumble ? TackleRules.Reach : 0, out _));
            m_Agent.Move(way * step);
        }

        /// <summary>How far he can go before he hits something. A stretched-out body stops short by its own length,
        /// except for the person he is after: that is where his arms go.</summary>
        float Room(Vector3 way, float step, float reach, out bool target)
        {
            target = false;
            if (m_Target && !m_Target.IsOwner) return RoomToExpected(way, step, reach, out target);
            if (!Physics.SphereCast(transform.position + Vector3.up * .92f, .31f, way, out var hit, step + reach + .03f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return float.PositiveInfinity;
            target = m_Target && hit.transform.IsChildOf(m_Target.transform);
            return Mathf.Max(0, hit.distance - .03f - (target ? 0 : reach));
        }

        static readonly RaycastHit[] s_Hits = new RaycastHit[12];

        /// <summary>The same for a player who joined. Their body here is where they were, so he stops at where they should be.</summary>
        float RoomToExpected(Vector3 way, float step, float reach, out bool target)
        {
            target = false;
            float room = float.PositiveInfinity;
            int hits = Physics.SphereCastNonAlloc(transform.position + Vector3.up * .92f, .31f, way, s_Hits, step + reach + .03f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits; i++)
                // Distance 0 is what he is already touching, himself included.
                if (s_Hits[i].distance > 0 && !s_Hits[i].transform.IsChildOf(m_Target.transform))
                    room = Mathf.Min(room, Mathf.Max(0, s_Hits[i].distance - .03f - reach));
            var offset = Expected(m_Target.transform.position) - transform.position;
            offset.y = 0;
            // Already on top of them: he does not fly on past them while the answer is on its way.
            if (offset.sqrMagnitude < .66f * .66f && m_Tackle.Value != TacklePhase.Rebuffed)
            {
                target = true;
                return 0;
            }
            float ahead = Vector3.Dot(offset, way), body = Mathf.Max(0, ahead - .66f);
            if (ahead <= 0 || body > room || (offset - way * ahead).sqrMagnitude > TackleRules.Grip * TackleRules.Grip) return room;
            target = true;
            return body;
        }

        void Leap(float elapsed)
        {
            // Whatever happens to them now, he is already in the air.
            // Somebody who joined is somewhere else by now, and sees him later than we do: they say themselves when he has them.
            bool reachable = m_Target && m_Target.IsOwner && Reachable(m_Target);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(m_LungeDirection.Value),
                900 * Time.deltaTime);
            float travel = TackleRules.LeapSpeed * Mathf.Min(elapsed, TackleRules.Leap);
            float step = travel - m_Travelled;
            m_Travelled = travel;
            // Test the entire frame's reach, including on a slow host. Don't pass through a wall or another body.
            float room = Room(m_LungeDirection.Value, step, TackleRules.Reach, out bool brushing);
            bool blocked = room < step;
            if (blocked) step = room;
            if (reachable)
            {
                var offset = m_Target.transform.position - transform.position;
                if (TackleRules.Contact(offset, m_LungeDirection.Value, step) && ClearViewOf(m_Target))
                {
                    float close = Mathf.Clamp(Vector3.Dot(offset, m_LungeDirection.Value) - .8f, 0, step);
                    if (close > 0) m_Agent.Move(m_LungeDirection.Value * close);
                    // Right in front of him: he still has to jump first.
                    if (elapsed >= TackleRules.Takeoff) ResolveTackle();
                    return;
                }
            }
            if (step > 0) m_Agent.Move(m_LungeDirection.Value * step);
            // Head first into a wall: he bounces off. Brushing past the person he's after doesn't count.
            if (blocked && !brushing) SetTackle(TacklePhase.Rebuffed);
            else if (elapsed >= TackleRules.Leap) SetTackle(TacklePhase.Stumble);
        }

        static bool Reachable(PlayerHeat player) => player.IsSpawned && !player.IsBusy && !player.IsHidden &&
            !(Days.DayDirector.Instance && Days.DayDirector.Instance.IsSafe(player.transform.position));

        /// <summary>On the screen of a player who joined, every frame: does the officer they see get hold of them?
        /// Judging it here gives them as long to step aside as the host has.</summary>
        void JudgeLeap(TacklePhase phase)
        {
            var me = PlayerHeat.Local;
            if (!me || !Pursuing(me.OwnerClientId)) return;
            if (phase == TacklePhase.Lunge && m_LeapStart != m_PhaseStart.Value)
            {
                m_LeapStart = m_PhaseStart.Value;
                m_LeapSeenAt = Time.time;
                m_CalledIt = false;
            }
            // His position arrives a little after his pose, so he can still be flying here once he is said to have landed.
            else if (phase is not (TacklePhase.Lunge or TacklePhase.Stumble)) m_CalledIt = true;
            float seen = Time.time - m_LeapSeenAt;
            if (m_CalledIt || seen < TackleRules.Takeoff || seen > TackleRules.Leap + .3f || !Reachable(me)) return;
            var at = transform.position;
            var direction = m_LungeDirection.Value;
            if (!TackleRules.InLeap(m_LeapFrom.Value, at, direction)
                || !TackleRules.Contact(me.transform.position - at, direction, TackleRules.LeapSpeed * Time.deltaTime)
                || !ClearViewOf(me)) return;
            m_CalledIt = true;
            CaughtRpc(m_LeapStart, me.transform.position);
        }

        /// <summary>The player he leapt at saw him get hold of them. Hearing nothing means they stepped aside.</summary>
        [Rpc(SendTo.Server)]
        void CaughtRpc(double leap, Vector3 where, RpcParams rpc = default)
        {
            if (!m_Target || rpc.Receive.SenderClientId != m_Target.OwnerClientId || leap != m_LeapStart || Mode != OfficerMode.Chase
                || m_Tackle.Value is not (TacklePhase.Lunge or TacklePhase.Stumble) || !Reachable(m_Target)) return;
            var offset = where - transform.position;
            double since = NetworkManager.ServerTime.Time - leap;
            if (!TackleRules.Believable(since, offset) || !TackleRules.Believable(since, where - m_Target.transform.position)) return;
            // Bring him to where they fall: they keep going until they hear they are down.
            offset += m_TargetVelocity * Mathf.Min(RoundTrip, .5f);
            offset.y = 0;
            if (m_Agent.isOnNavMesh) m_Agent.Move(offset - m_LungeDirection.Value * .8f);
            ResolveTackle();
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
                TackleResultRpc(target.NetworkObject, true, m_LungeDirection.Value);
                return;
            }

            // The regular search handles berserk knockdowns and witnessed deals.
            var kind = m_Witnessed.Contains(target.OwnerClientId) ? SearchKind.Witnessed : SearchKind.Patrol;
            if (HeatDirector.Instance.ServerStartSearch(target, this, kind))
            {
                SetTackle(TacklePhase.Landed);
                TackleResultRpc(target.NetworkObject, false, m_LungeDirection.Value);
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
