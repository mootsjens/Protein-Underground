using ProteinUnderground.Player;
using ProteinUnderground.Sales;
using UnityEngine;
using Unity.Netcode;
using UnityEngine.AI;

namespace ProteinUnderground.World
{
    public sealed partial class ModularNpc
    {
        const float ReplyDuration = 2.25f;
        Transform audience;
        FlexPose reply;
        float replyUntil;
        NavMeshAgent pausedAgent;
        bool greeting, replying, greetedNearby;
        float greetAfter;

        // Called on the host at the existing half-second buyer update. One greeting per encounter.
        void CheckRecognition(SalesDirector sales, int key, double now)
        {
            if (!rig || replying || Reacting || UnavailableCitizen || BusyCustomer
                || !TryGetComponent<NetworkObject>(out var body) || !body.IsSpawned) return;
            var memory = sales.MemoryOf(key);
            bool friendly = memory.Friendly(now);
            if (!friendly && !memory.Upset(now)) return;
            bool nearby = false;
            foreach (var client in sales.NetworkManager.ConnectedClientsList)
            {
                var player = client.PlayerObject;
                if (!player) continue;
                var delta = player.transform.position - transform.position;
                if (delta.sqrMagnitude > 100) continue;
                nearby = true;
                if (greetedNearby || Time.time < greetAfter || delta.sqrMagnitude > 25 || Vector3.Dot(rig.NpcFacing, delta.normalized) < .35f
                    || !player.TryGetComponent<PlayerIdentity>(out var identity) || identity.Pose != FlexPose.Relaxed) continue;
                var eye = transform.position + Vector3.up * (1.45f * height);
                if (Physics.Linecast(eye, player.transform.position + Vector3.up * 1.45f, out var hit,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(player.transform)) continue;
                identity.ServerRecognizedBy(body, friendly);
                return;
            }
            if (!nearby) greetedNearby = false;
        }

        bool UnavailableCitizen => TryGetComponent<CitizenNpc>(out var citizen) && (citizen.AtDoor || citizen.Fleeing);

        bool BusyCustomer => TryGetComponent<CustomerNpc>(out var customer)
            && (customer.InsideHome || customer.Answering || customer.IsRaging || customer.Lifting || !LiberationDirector.OnTheDay && Runners.RunnerDirector.IsEmployed(customer.CustomerIndex));

        /// <summary>Not indoors, in a doorway or up to something that can't wait.</summary>
        internal bool OutAndAbout => !BusyCustomer && !UnavailableCitizen;

        // The host picks a single visible civilian, favouring the person the player is aiming at.
        internal static ModularNpc Listener(Transform source)
        {
            ModularNpc best = null;
            float bestScore = float.PositiveInfinity;
            var eye = source.position + Vector3.up*1.55f;
            foreach (var npc in FindObjectsByType<ModularNpc>())
            {
                if (!npc.isActiveAndEnabled || !npc.rig || npc.Reacting || (npc.replying && !npc.greeting) ||
                    npc.appearance.hat == NpcAppearance.Hat.Officer || npc.TryGetComponent<Law.OfficerNpc>(out _)) continue;
                var point = (npc.rig.Bench ? npc.rig.SeatPoint : npc.transform.position)
                    + Vector3.up*(1.44f*npc.height - (npc.seated || npc.rig.Bench ? .31f : 0));
                var delta = point-eye;
                var direction = Vector3.ProjectOnPlane(delta,Vector3.up).normalized;
                float alignment = Vector3.Dot(source.forward,direction);
                if (delta.sqrMagnitude > 49 || alignment < .88f || Vector3.Dot(npc.rig.NpcFacing,-direction) < .1f) continue;
                float score = delta.magnitude + 30*(1-alignment);
                if (score >= bestScore || npc.BusyCustomer || npc.UnavailableCitizen) continue;
                if (Physics.Linecast(eye,point,out var hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                    && !hit.transform.IsChildOf(npc.transform)) continue;
                bestScore = score;
                best = npc;
            }
            return best;
        }

        internal void Respond(Transform source, FlexPose pose, bool host, bool unsolicited)
        {
            if (Reacting) return; // busy with what they just bought
            greeting = unsolicited;
            replying = true;
            greetedNearby = true;
            greetAfter = Time.time + (unsolicited ? 15f : 5f);
            audience = source;
            reply = pose;
            replyUntil = Time.time + ReplyDuration;
            if (host) StandStill();
        }

        void StandStill()
        {
            if (!TryGetComponent<NavMeshAgent>(out var agent) || !agent.isActiveAndEnabled || !agent.isOnNavMesh || agent.isStopped) return;
            pausedAgent = agent;
            agent.isStopped = true;
        }

        void WalkOn()
        {
            if (pausedAgent && pausedAgent.isActiveAndEnabled && pausedAgent.isOnNavMesh)
                pausedAgent.isStopped = false;
            pausedAgent = null;
        }

        void UpdateReply()
        {
            if (!replying) return;
            if (!audience || !rig || Time.time >= replyUntil || BusyCustomer)
            {
                FinishReply();
                return;
            }
            rig.ReplyTo = audience;
            rig.Pose = reply;
            rig.GestureScowl = reply == FlexPose.FlipOff || (greeting && reply == FlexPose.Relaxed);
        }

        void FinishReply()
        {
            if (!replying) return;
            WalkOn();
            replying = false;
            audience = null;
            reply = FlexPose.Relaxed;
            if (!rig) return;
            rig.ReplyTo = null;
            rig.Pose = FlexPose.Relaxed;
            rig.GestureScowl = false;
        }
    }
}
