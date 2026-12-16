using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    /// <summary>
    /// Handing goods over: every sale (a regular's order or a street offer) starts with the player dragging the goods from their
    /// bag into the buyer's. While that's going on the host counts them as dealing, and an officer who sees it gets suspicious fast
    /// and, once he gets to them, jails them if they carry anything illegal (<see cref="Law.SearchKind.Witnessed"/>).
    /// </summary>
    public partial class SalesDirector
    {
        // Host only: who is handing goods over, until when (real time) without news from them.
        static readonly Dictionary<ulong, float> s_HandingOver = new Dictionary<ulong, float>();

        /// <summary>Host: whether this player is in the middle of a handover.</summary>
        public static bool IsHandingOver(ulong clientId) =>
            s_HandingOver.TryGetValue(clientId, out var until) && Time.time < until;

        /// <summary>Local: the handover screen opened (true) or closed (false).</summary>
        public void RequestHandover(bool handing) => HandoverRpc(handing);

        [Rpc(SendTo.Server)]
        void HandoverRpc(bool handing, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            if (!handing)
            {
                s_HandingOver.Remove(sender);
                return;
            }
            var law = Law.HeatDirector.Instance;
            var timeout = law != null && law.Settings != null ? law.Settings.HandoverTimeoutSeconds : 30f;
            s_HandingOver[sender] = Time.time + timeout;
        }

        /// <summary>Host: the goods changed hands (or the sale fell through): the handover is over.</summary>
        static void ServerEndHandover(ulong clientId) => s_HandingOver.Remove(clientId);
    }
}
