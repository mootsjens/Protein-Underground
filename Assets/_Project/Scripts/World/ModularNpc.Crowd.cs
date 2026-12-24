using System.Collections.Generic;
using ProteinUnderground.Player;
using UnityEngine;

namespace ProteinUnderground.World
{
    public sealed partial class ModularNpc
    {
        /// <summary>Townspeople who see this player and have nothing more urgent to do, the nearest first.</summary>
        /// <param name="reacting">Also those who are already busy reacting to something.</param>
        internal static List<ModularNpc> Watchers(Transform player, float range, bool reacting = false)
        {
            var found = new List<ModularNpc>();
            var chest = player.position + Vector3.up*1.3f;
            foreach (var npc in FindObjectsByType<ModularNpc>())
            {
                if (!npc.isActiveAndEnabled || !npc.rig || npc.Reacting && !reacting || (npc.transform.position-player.position).sqrMagnitude > range*range
                    || npc.appearance.hat == NpcAppearance.Hat.Officer || npc.TryGetComponent<Law.OfficerNpc>(out _) || npc.TryGetComponent<Sales.StrangerNpc>(out _)
                    || npc.BusyCustomer || npc.UnavailableCitizen || npc.OnSnitchDuty) continue;
                var eye = npc.transform.position + Vector3.up*(1.45f*npc.height);
                // People don't block the view, walls do.
                if (Physics.Linecast(eye,chest,out var hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                    && !hit.transform.IsChildOf(player) && !hit.transform.GetComponentInParent<ModularNpc>()
                    && !hit.transform.GetComponentInParent<PlayerIdentity>()) continue;
                found.Add(npc);
            }
            found.Sort((a,b) => (a.transform.position-player.position).sqrMagnitude.CompareTo((b.transform.position-player.position).sqrMagnitude));
            return found;
        }

        bool OnSnitchDuty => TryGetComponent<Sales.CitizenNpc>(out var citizen) && (citizen.Filming || citizen.Snitching)
            || TryGetComponent<Sales.CustomerNpc>(out var customer) && (customer.Filming || customer.Snitching);
    }
}
