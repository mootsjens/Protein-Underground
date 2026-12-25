using System.Collections.Generic;
using ProteinUnderground.Economy;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Law
{
    /// <summary>
    /// Throwing banned food to distract officers, host-owned. An officer who sees it land has to go and write it up before doing
    /// anything else. It costs you the goods: they go to the Ministry's evidence.
    /// </summary>
    public partial class HeatDirector
    {
        class Lure
        {
            public int Id;
            public ulong By;
            public ItemStack Stack;
            public Vector3 At;
            public float LandsAt, GoneAt;
            public bool Landed;
        }

        readonly List<Lure> m_Lures = new();
        readonly List<LureSight> m_Sights = new();
        readonly Dictionary<ulong, float> m_NextThrow = new();
        int m_LastLure;

        public void RequestThrow(int slot, Vector3 direction) => ThrowRpc(slot, direction);

        /// <summary>Undisguised banned goods: an officer walks past a tofu box, whatever is in it.</summary>
        public static bool CanThrow(ItemStack stack)
        {
            var contraband = ContrabandMask();
            return !stack.IsEmpty && !stack.IsDisguised && contraband != null && stack.ProductIndex < contraband.Length && contraband[stack.ProductIndex];
        }

        [Rpc(SendTo.Server)]
        void ThrowRpc(int slot, Vector3 direction, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var player = FindPlayer(sender);
            var backpack = player != null ? FindBackpack(player.NetworkObject) : null;
            if (backpack == null || player.IsBusy || player.IsHidden || Heist.HeistDirector.Carrying(player)
                || !(direction.sqrMagnitude > 0.5f && direction.sqrMagnitude < 2f)
                || (m_NextThrow.TryGetValue(sender, out var next) && Time.time < next))
                return;
            var stack = backpack.Get(slot);
            if (!CanThrow(stack))
                return;
            m_NextThrow[sender] = Time.time + HideRules.ThrowCooldown;
            var slots = backpack.Snapshot();
            var thrown = stack;
            thrown.Quantity = 1;
            stack.Quantity--;
            slots[slot] = stack.Quantity > 0 ? stack : ItemStack.Empty;
            backpack.ServerApply(slots);

            var from = player.transform.position + Vector3.up * 1.4f;
            var at = ServerFlight(player.transform, from, direction.normalized, out var seconds);
            var lure = new Lure { Id = ++m_LastLure, By = sender, Stack = thrown, At = at, LandsAt = Time.time + seconds };
            lure.GoneAt = lure.LandsAt + HideRules.LureLiesSeconds;
            m_Lures.Add(lure);
            ServerAddHeat(player, HideRules.ThrowHeat);
            ThrownRpc(lure.Id, thrown.ProductIndex, from, at, seconds);
        }

        /// <summary>Follows the throw through the world: off walls, down to the ground.</summary>
        static Vector3 ServerFlight(Transform thrower, Vector3 from, Vector3 direction, out float seconds)
        {
            const float step = 0.04f;
            var at = from;
            var velocity = direction * HideRules.ThrowSpeed + Vector3.up * 2.5f;
            for (seconds = step; seconds < 3f; seconds += step)
            {
                velocity += Physics.gravity * step;
                var move = velocity * step;
                if (Physics.Raycast(at, move.normalized, out var hit, move.magnitude + 0.05f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    && !hit.transform.IsChildOf(thrower))
                {
                    if (hit.normal.y > 0.6f)
                        return hit.point;
                    at = hit.point + hit.normal * 0.2f;
                    velocity = hit.normal * 1.2f;
                    continue;
                }
                at += move;
            }
            return at;
        }

        void ServerTickLures()
        {
            for (var i = m_Lures.Count - 1; i >= 0; i--)
            {
                var lure = m_Lures[i];
                if (!lure.Landed && Time.time >= lure.LandsAt)
                {
                    lure.Landed = true;
                    m_Sights.Clear();
                    foreach (var officer in OfficerNpc.All)
                        if (officer != null && officer.IsSpawned)
                            m_Sights.Add(officer.ServerSeeLure(lure.Id, lure.At));
                    // Whoever threw it may have left the game while it was in the air.
                    if (HideRules.SawThrough(m_Sights) && FindPlayer(lure.By) != null)
                        SawThroughRpc(RpcTarget.Single(lure.By, RpcTargetUse.Temp));
                }
                if (Time.time < lure.GoneAt)
                    continue;
                m_Lures.RemoveAt(i);
                LureGoneRpc(lure.Id, false);
            }
        }

        internal bool ServerLureThere(int id) => m_Lures.Exists(l => l.Id == id);

        /// <summary>Host: an officer picks it up. False when somebody else already has it.</summary>
        internal bool ServerTakeLure(int id)
        {
            var index = m_Lures.FindIndex(l => l.Id == id);
            if (index < 0)
                return false;
            NoticeRpc(m_Lures[index].By, LawNotice.LureTaken, 0);
            Heist.HeistDirector.ServerRecordSeized(new[] { m_Lures[index].Stack }, null);
            m_Lures.RemoveAt(index);
            LureGoneRpc(id, true);
            return true;
        }

        [Rpc(SendTo.Everyone)]
        void ThrownRpc(int id, int product, Vector3 from, Vector3 to, float seconds)
        {
            var goods = GameState.Instance != null && GameState.Instance.Catalog != null ? GameState.Instance.Catalog.Get(product) : null;
            if (goods != null)
                Player.ThrownFood.Create(id, goods.Id, from, to, seconds);
        }

        /// <summary>Only for whoever threw it.</summary>
        [Rpc(SendTo.SpecifiedInParams)]
        void SawThroughRpc(RpcParams rpcParams) =>
            NoticeReceived?.Invoke(NetworkManager.LocalClientId, LawNotice.LureIgnored, 0);

        [Rpc(SendTo.Everyone)]
        void LureGoneRpc(int id, bool taken) => Player.ThrownFood.Remove(id, taken);
    }
}
