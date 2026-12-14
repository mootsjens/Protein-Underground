using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Interaction;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Powder
{
    public enum AdditiveAnswer : byte
    {
        Bought,
        Found,
        NoCash,
        NoRoom,
        TooFar,
        /// <summary>Someone else was quicker.</summary>
        Gone,
        Invalid,
    }

    /// <summary>Additives (0.1.28), on the host: buying them at the co-op, and finding them around the map.</summary>
    public partial class BlendDirector
    {
        [Header("Additives (0.1.28, set by the setup)")]
        [Tooltip("Where each additive is sold, by its position in the settings (empty: not sold).")]
        [SerializeField] Transform[] m_AdditiveStalls = new Transform[0];
        [Tooltip("Where additives can be found. Only add at the end: saves store the position.")]
        [SerializeField] AdditiveSpot[] m_FindSpots = new AdditiveSpot[0];

        // Per spot: the first day there is something to find. The host is the only writer.
        NetworkList<int> m_FindReady;

        void Awake() => m_FindReady = new NetworkList<int>();

        /// <summary>What the additives in the goods a deal will take do to it.</summary>
        public static AdditiveEffect EffectTaken(ItemStack[] slots, int productIndex, int quantity, double now, int wantedDust) =>
            Ready ? AdditiveRules.Taken(slots, productIndex, quantity, now, wantedDust, Instance.m_Settings) : AdditiveEffect.None;

        /// <summary>How well goods with each additive pass a search, or null.</summary>
        public static float[] SearchFactors => Ready ? AdditiveRules.SearchFactors(Instance.m_Settings) : null;

        public bool IsFindReady(int spot) => IsSpawned && GameState.Instance != null && spot >= 0 && spot < m_FindReady.Count
                                             && GameState.Instance.Day >= m_FindReady[spot];

        public void RequestBuyAdditive(int extra) => BuyAdditiveRpc(extra);
        public void RequestPickUp(int spot) => PickUpRpc(spot);

        [Rpc(SendTo.Server)]
        void BuyAdditiveRpc(int extra, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            AdditiveAnswerRpc(ServerBuyAdditive(sender, extra), extra, 1, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.Server)]
        void PickUpRpc(int spot, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var answer = ServerPickUp(sender, spot, out var extra, out var count);
            AdditiveAnswerRpc(answer, extra, count, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        AdditiveAnswer ServerBuyAdditive(ulong sender, int extra)
        {
            var additive = AdditiveRules.Get(extra, m_Settings);
            if (additive?.Product == null || !additive.InStore || extra > m_AdditiveStalls.Length || m_AdditiveStalls[extra - 1] == null)
                return AdditiveAnswer.Invalid;
            if (!InteractionRules.IsClientInRange(NetworkManager, sender, m_AdditiveStalls[extra - 1].position))
                return AdditiveAnswer.TooFar;
            if (GameState.Instance == null || GameState.Instance.Cash < additive.Product.BuyPrice)
                return AdditiveAnswer.NoCash;
            if (!ServerGive(sender, additive.Product, 1))
                return AdditiveAnswer.NoRoom;
            GameState.Instance.TrySpend(additive.Product.BuyPrice);
            return AdditiveAnswer.Bought;
        }

        AdditiveAnswer ServerPickUp(ulong sender, int spot, out int extra, out int count)
        {
            extra = count = 0;
            if (spot < 0 || spot >= m_FindSpots.Length || m_FindSpots[spot] == null)
                return AdditiveAnswer.Invalid;
            extra = m_FindSpots[spot].Extra;
            var additive = AdditiveRules.Get(extra, m_Settings);
            if (additive?.Product == null)
                return AdditiveAnswer.Invalid;
            if (!InteractionRules.IsClientInRange(NetworkManager, sender, m_FindSpots[spot].transform.position))
                return AdditiveAnswer.TooFar;
            if (!IsFindReady(spot))
                return AdditiveAnswer.Gone;
            count = AdditiveRules.FindAmount(Random.value, m_Settings);
            if (!ServerGive(sender, additive.Product, count))
                return AdditiveAnswer.NoRoom;
            m_FindReady[spot] = AdditiveRules.NextFindDay(GameState.Instance.Day, m_Settings);
            return AdditiveAnswer.Found;
        }

        /// <summary>Puts it in this player's backpack, all or nothing. The crew's first one gets a text from Ron.</summary>
        bool ServerGive(ulong clientId, ProductDefinition product, int count)
        {
            var state = GameState.Instance;
            var backpack = Backpack(clientId);
            if (state == null || backpack == null)
                return false;
            var slots = backpack.Snapshot();
            if (!InventoryRules.TryAdd(slots, state.Catalog.IndexOf(product), count, Spoilage.SpoilTimeForNew(state.Now, product.ShelfLifeDays, backpack.SpoilRate),
                    state.Now, state.Catalog, 0, backpack.UsableSlots))
                return false;
            backpack.ServerApply(slots);
            if (!HasMade(k_GotAdditive))
            {
                m_RecipesMade.Value |= 1 << k_GotAdditive;
                FirstBatchRpc(k_GotAdditive);
            }
            return true;
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void AdditiveAnswerRpc(AdditiveAnswer answer, int extra, int count, RpcParams rpcParams)
        {
            var additive = AdditiveRules.Get(extra, m_Settings);
            var what = additive?.Product != null ? additive.Product.FormatAmount(Mathf.Max(1, count)) : "that";
            var text = answer switch
            {
                AdditiveAnswer.Bought => $"Bought {what}. {additive?.Line}",
                AdditiveAnswer.Found => $"Found {what}! {additive?.Line}",
                AdditiveAnswer.NoCash => "The crew can't afford that.",
                AdditiveAnswer.NoRoom => "No room in your backpack.",
                AdditiveAnswer.TooFar => "Too far away.",
                AdditiveAnswer.Gone => "Nothing left here. Try again in a few days.",
                _ => "That didn't work.",
            };
            var good = answer == AdditiveAnswer.Bought || answer == AdditiveAnswer.Found;
            Audio.GameAudio.PlayLocal(good ? Audio.SoundId.CashOut : Audio.SoundId.DealFailed);
            var hud = FindAnyObjectByType<UI.LawHudController>();
            if (hud != null)
                hud.Push(text, !good);
        }

        // ================================================================ saving (version 17)

        void ServerCaptureFinds(Days.SaveData data)
        {
            data.FindReady.Clear();
            for (var i = 0; i < m_FindReady.Count; i++)
                data.FindReady.Add(m_FindReady[i]);
        }

        /// <summary>Host: spots the save doesn't know are full.</summary>
        void ServerLoadFinds(List<int> saved)
        {
            m_FindReady.Clear();
            for (var i = 0; i < m_FindSpots.Length; i++)
                m_FindReady.Add(saved != null && i < saved.Count ? saved[i] : 0);
        }
    }
}
