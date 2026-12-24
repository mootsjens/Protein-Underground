using System.Collections;
using System.Collections.Generic;
using ProteinUnderground.Player;
using ProteinUnderground.Sales;
using ProteinUnderground.World;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Progress
{
    /// <summary>
    /// The crowd at a rank-up. Each player flexes when they have a moment (<see cref="FirstPersonController"/>) and tells the host, who
    /// picks the people nearby that see it. Only for show: nothing is saved and no rule depends on it.
    /// </summary>
    public partial class ProgressDirector
    {
        // Host: players who still have a moment coming. One flex per rank, whatever a client sends.
        readonly HashSet<ulong> m_MomentsOwed = new();
        float m_ApplauseUntil;

        void ServerRankUp(int rank)
        {
            foreach (var id in NetworkManager.ConnectedClientsIds)
                m_MomentsOwed.Add(id);
            RankUpRpc(rank);
        }

        /// <summary>The local player has started flexing.</summary>
        internal void RequestCrowd() => CrowdRpc();

        [Rpc(SendTo.Server)]
        void CrowdRpc(RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            if (m_MomentsOwed.Remove(sender))
                StartCoroutine(ServerGatherCrowd(sender));
        }

        IEnumerator ServerGatherCrowd(ulong clientId)
        {
            var seen = new HashSet<ModularNpc>();
            // Twice: the buyer may still be putting the goods away the first time, and people walk round the corner.
            for (var round = 0; round < 2; round++)
            {
                yield return new WaitForSeconds(round == 0 ? .1f : 1.4f);
                if (!IsSpawned || !NetworkManager.ConnectedClients.TryGetValue(clientId, out var client) || !client.PlayerObject
                    || !client.PlayerObject.TryGetComponent<PlayerIdentity>(out var player) || player.Pose == FlexPose.Relaxed)
                    yield break;
                ServerWatch(player, seen, round == 0);
            }
        }

        void ServerWatch(PlayerIdentity player, HashSet<ModularNpc> seen, bool first)
        {
            var ids = new List<ulong>();
            var moods = new List<byte>();
            foreach (var npc in ModularNpc.Watchers(player.transform, CelebrationRules.CrowdRange))
            {
                if (seen.Count >= CelebrationRules.MostWatchers)
                    break;
                if (!npc.TryGetComponent<NetworkObject>(out var body) || !body.IsSpawned || !seen.Add(npc))
                    continue;
                var mood = CelebrationRules.Reaction(SalesDirector.Believes(npc), SalesDirector.OfficerNear(npc.transform.position), Random.value);
                ids.Add(body.NetworkObjectId);
                moods.Add((byte)mood);
                if (SalesDirector.Instance)
                    SalesDirector.Instance.ServerHush(npc, CelebrationRules.NoticesAfter(ids.Count) + DealReactions.Seconds(mood) + 1f);
            }
            if (first || ids.Count > 0)
                WatchRpc(player.NetworkObjectId, ids.ToArray(), moods.ToArray(), (byte)Random.Range(0, 60), first);
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        void WatchRpc(ulong playerId, ulong[] ids, byte[] moods, byte line, bool first)
        {
            var spawned = NetworkManager.SpawnManager.SpawnedObjects;
            if (!spawned.TryGetValue(playerId, out var player))
                return;
            int count = 0, claps = 0;
            void Watch(ModularNpc npc, DealMood mood)
            {
                var words = first && count < CelebrationRules.MostSpeakers ? DealReactions.Line(mood, line + count) : null;
                npc.React(mood, null, words, player.transform, CelebrationRules.NoticesAfter(count), IsServer);
                count++;
                if (mood == DealMood.Clap) claps++;
            }
            for (var i = 0; i < ids.Length && i < moods.Length; i++)
                if (spawned.TryGetValue(ids[i], out var body) && body.TryGetComponent<ModularNpc>(out var npc))
                    Watch(npc, (DealMood)moods[i]);
            // People who always stand in the same spot are part of the scenery, without a network identity. Everybody finds the same ones.
            if (first)
                foreach (var npc in ModularNpc.Watchers(player.transform, CelebrationRules.CrowdRange))
                    if (count < CelebrationRules.MostWatchers && !npc.TryGetComponent<NetworkObject>(out _))
                        Watch(npc, CelebrationRules.Reaction(false, SalesDirector.OfficerNear(npc.transform.position), npc.appearance.Shape % 3 == 0 ? 1f : 0f));
            // Latecomers join the applause that is already going.
            if (claps > 0 && Time.time > m_ApplauseUntil)
            {
                m_ApplauseUntil = Time.time + 4f;
                Audio.GameAudio.Applaud(player.transform.position + Vector3.up, claps);
            }
        }

        // ---------------------------------------------------------------- development builds

        /// <summary>Host: the moment again, with a few citizens brought along to see it. Reputation stays the same.</summary>
        public void ServerTestRankUp()
        {
            var me = FirstPersonController.Local;
            if (!IsServer || !me)
                return;
            var brought = 0;
            foreach (var citizen in CitizenNpc.All)
            {
                if (brought >= 5)
                    break;
                var way = Quaternion.Euler(0f, -50f + 25f * brought, 0f) * me.transform.forward;
                if (citizen && citizen.ServerFreeToFilm && citizen.ServerDebugBring(me.transform.position + way * (3.4f + brought % 2), me.transform.position))
                    brought++;
            }
            ServerRankUp(Mathf.Max(1, Rank));
        }
    }
}
