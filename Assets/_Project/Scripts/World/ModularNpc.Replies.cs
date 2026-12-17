using ProteinUnderground.Player;
using ProteinUnderground.Sales;
using UnityEngine;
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

        bool Indoors => TryGetComponent<CitizenNpc>(out var citizen) && citizen.AtDoor;

        bool BusyCustomer => TryGetComponent<CustomerNpc>(out var customer)
            && (customer.IsRaging || Runners.RunnerDirector.IsEmployed(customer.CustomerIndex));

        // The host picks a single visible civilian, favouring the person the player is aiming at.
        internal static ModularNpc Listener(Transform source)
        {
            ModularNpc best = null;
            float bestScore = float.PositiveInfinity;
            var eye = source.position + Vector3.up*1.55f;
            foreach (var npc in FindObjectsByType<ModularNpc>())
            {
                if (!npc.isActiveAndEnabled || !npc.rig || npc.audience ||
                    npc.appearance.hat == NpcAppearance.Hat.Officer || npc.TryGetComponent<Law.OfficerNpc>(out _)) continue;
                var point = npc.transform.position + Vector3.up*(1.44f*npc.height - (npc.seated ? .31f : 0));
                var delta = point-eye;
                var direction = Vector3.ProjectOnPlane(delta,Vector3.up).normalized;
                float alignment = Vector3.Dot(source.forward,direction);
                if (delta.sqrMagnitude > 49 || alignment < .88f || Vector3.Dot(npc.rig.NpcFacing,-direction) < .1f) continue;
                float score = delta.magnitude + 30*(1-alignment);
                if (score >= bestScore || npc.BusyCustomer || npc.Indoors) continue;
                if (Physics.Linecast(eye,point,out var hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                    && !hit.transform.IsChildOf(npc.transform)) continue;
                bestScore = score;
                best = npc;
            }
            return best;
        }

        internal void Respond(Transform source, FlexPose pose, bool host)
        {
            audience = source;
            reply = pose;
            replyUntil = Time.time + ReplyDuration;
            if (host && TryGetComponent<NavMeshAgent>(out var agent) &&
                agent.isActiveAndEnabled && agent.isOnNavMesh && !agent.isStopped)
            {
                pausedAgent = agent;
                agent.isStopped = true;
            }
        }

        void UpdateReply()
        {
            if (reply == FlexPose.Relaxed) return;
            if (!audience || !rig || Time.time >= replyUntil || BusyCustomer)
            {
                FinishReply();
                return;
            }
            rig.ReplyTo = audience;
            rig.Pose = reply;
            rig.GestureScowl = reply == FlexPose.FlipOff;
        }

        void FinishReply()
        {
            if (reply == FlexPose.Relaxed) return;
            if (pausedAgent && pausedAgent.isActiveAndEnabled && pausedAgent.isOnNavMesh)
                pausedAgent.isStopped = false;
            pausedAgent = null;
            audience = null;
            reply = FlexPose.Relaxed;
            if (!rig) return;
            rig.ReplyTo = null;
            rig.Pose = FlexPose.Relaxed;
            rig.GestureScowl = false;
        }
    }
}
