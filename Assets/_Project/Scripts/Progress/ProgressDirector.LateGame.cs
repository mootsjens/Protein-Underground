using ProteinUnderground.Regime;
using ProteinUnderground.Sales;
using ProteinUnderground.World;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Progress
{
    /// <summary>What the late upgrades do by themselves, on the host: the word when one is bought, Radio Gains, and people who notice the
    /// statue. Also where the crew has put that statue. The numbers and the words are in <see cref="LateGameRules"/>, the places in
    /// <see cref="StatueSpots"/>.</summary>
    public partial class ProgressDirector
    {
        // An index into StatueSpots.All. Host writes, saved.
        readonly NetworkVariable<int> m_StatueSpot = new NetworkVariable<int>();
        float m_NextAdmirer;

        /// <summary>Somebody moved the statue (spot, who). Fires on every machine.</summary>
        public static event System.Action<int, string> StatueMoved;

        /// <summary>Where the crew's statue stands, or will once they buy it.</summary>
        public static int StatueSpot => Ready ? Instance.m_StatueSpot.Value : 0;

        /// <summary>Anybody in the crew can move it, for free, as often as they like.</summary>
        public void RequestMoveStatue(int spot) => MoveStatueRpc(spot);

        [Rpc(SendTo.Server)]
        void MoveStatueRpc(int spot, RpcParams rpcParams = default)
        {
            var mover = Law.HeatDirector.FindPlayer(rpcParams.Receive.SenderClientId);
            if (mover == null || !Has(UpgradeEffect.CrewStatue) || spot == m_StatueSpot.Value || !StatueSpots.Available(spot, TownAreas.IsOpen))
                return;
            m_StatueSpot.Value = spot;
            StatueMovedRpc(spot, mover.DisplayName);
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        void StatueMovedRpc(int spot, string mover) => StatueMoved?.Invoke(spot, mover);

        void ServerAnnounce(UpgradeEffect effect)
        {
            var (sender, text) = LateGameRules.Announcement(effect, RegimeDirector.CrewBrand());
            if (!string.IsNullOrEmpty(sender))
                CrewTextRpc(sender, text);
        }

        /// <summary>Host, at the end of a day and before the Ministry decides anything: Radio Gains has been on all day.</summary>
        public void ServerOnDayEnded(int endedDay)
        {
            if (!IsServer || !Has(UpgradeEffect.PirateRadio))
                return;
            if (RegimeDirector.Instance != null)
                RegimeDirector.Instance.ServerAddResistance(LateGameRules.RadioResistance);
            if (LateGameRules.RadioTexts(endedDay))
                CrewTextRpc(LateGameRules.RadioStation, LateGameRules.RadioLine(Random.Range(0, 1000)));
        }

        /// <summary>Host: now and then somebody near the statue looks up at it, as long as a player is there to see that.</summary>
        void ServerAdmireStatue()
        {
            if (Time.time < m_NextAdmirer || !Has(UpgradeEffect.CrewStatue) || CrewStatue.Instance == null || !CrewStatue.Instance.IsUp)
                return;
            m_NextAdmirer = Time.time + 2f;
            var statue = CrewStatue.Instance.transform;
            var seen = false;
            foreach (var player in Law.PlayerHeat.All)
                seen |= player != null && Vector3.Distance(player.transform.position, statue.position) < LateGameRules.StatueRange * 2f;
            if (!seen)
                return;
            foreach (var npc in ModularNpc.Watchers(statue, LateGameRules.StatueRange))
            {
                if (!npc.TryGetComponent<NetworkObject>(out var body) || !body.IsSpawned || Random.value < .3f)
                    continue;
                var mood = LateGameRules.StatueMood(SalesDirector.Believes(npc), SalesDirector.OfficerNear(npc.transform.position), Random.value);
                if (SalesDirector.Instance)
                    SalesDirector.Instance.ServerHush(npc, DealReactions.Seconds(mood) + 1f);
                AdmireRpc(body.NetworkObjectId, mood, (byte)Random.Range(0, 60));
                m_NextAdmirer = Time.time + Random.Range(LateGameRules.StatueMinSeconds, LateGameRules.StatueMaxSeconds);
                return;
            }
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        void AdmireRpc(ulong who, DealMood mood, byte line)
        {
            if (CrewStatue.Instance != null && NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(who, out var body)
                && body.TryGetComponent<ModularNpc>(out var npc))
                npc.React(mood, null, LateGameRules.StatueLine(mood, line), CrewStatue.Instance.transform, .15f, IsServer);
        }
    }
}
