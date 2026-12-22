using System;
using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Progress
{
    /// <summary>
    /// Steroids: the old book in Maple Heights, Big Ron's explanation, the Professor (lab tables and syringes, behind the old rail
    /// yard) and cooking a batch at the lab table in the crew's place. The lab is bought from the Professor and arrives as a
    /// flat-pack box like any Bolt &amp; Brick furniture. The host decides everything with <see cref="SteroidRules"/>.
    /// </summary>
    public partial class ProgressDirector
    {
        /// <summary>The lab table's furniture id (saved with its pose).</summary>
        public const int LabFurnitureId = 20;
        const int k_SyringePack = 2;

        readonly NetworkVariable<int> m_SteroidStep = new NetworkVariable<int>();

        ProductDefinition m_LabItem;

        /// <summary>The Professor's answer to this player's basket, with what he says about it.</summary>
        public static event Action<PurchaseResult, string> ChemistAnswered;
        /// <summary>The host's answer to this player's batch at the lab (doses made when Ok).</summary>
        public static event Action<CookResult, int> Cooked;

        static void ResetSteroidStatics()
        {
            ChemistAnswered = null;
            Cooked = null;
        }

        public SteroidStep SteroidStep => (SteroidStep)m_SteroidStep.Value;

        /// <summary>Whether the old book is out by the fountain (any machine).</summary>
        public static bool BookAvailable
        {
            get
            {
                if (!Ready)
                    return false;
                var blend = Powder.BlendDirector.Instance;
                var progress = new SteroidProgress
                {
                    LoanPaid = Instance.m_LoanPaidOff.Value,
                    Rank = Instance.Rank,
                    OwnsGarage = Has(UpgradeEffect.Garage),
                    OwnsBlender = Has(UpgradeEffect.Blender),
                    HasBrand = blend != null && blend.IsSpawned && blend.HasBrand,
                    MapleHeightsOpen = Instance.m_MapleHeights.Value,
                };
                return SteroidRules.BookAvailable(progress, Instance.m_Settings.PeptidesRank);
            }
        }

        /// <summary>Cooked at the lab table: locked until the crew owns one.</summary>
        public static bool NeedsLab(ProductDefinition product) => Ready && product != null && product == Instance.m_Settings.Steroids;

        public int LabIndex => m_Settings != null && m_Settings.Lab != null ? m_Settings.Upgrades.IndexOf(m_Settings.Lab) : -1;

        public bool OwnsLab => LabIndex >= 0 && Owns(LabIndex);

        // ================================================================ the world (every machine)

        /// <summary>Puts the book, the Professor and the lab table in the scene. They aren't in the scene file, so every machine
        /// builds the same ones here (none of them is a network object).</summary>
        void BuildSteroidWorld()
        {
            if (m_Settings == null || m_Settings.Steroids == null)
                return;
            m_LabItem = ScriptableObject.CreateInstance<ProductDefinition>();
            m_LabItem.name = "LabTableItem";
            m_LabItem.Id = "lab-table";
            m_LabItem.DisplayName = m_Settings.Lab != null ? m_Settings.Lab.DisplayName : "Lab table";
            m_LabItem.UnitName = "table";
            m_LabItem.UnitNamePlural = "tables";
            m_LabItem.ShelfLifeDays = 1000f;
            m_LabItem.UiColor = new Color(0.55f, 0.85f, 0.45f);
            m_LabItem.IsContraband = false;
            SteroidWorld.Build(this, m_Settings, LabIndex);
        }

        // ================================================================ the book and Big Ron

        public void RequestReadBook() => ReadBookRpc();

        public void RequestAskRonAboutSteroids() => AskRonRpc();

        [Rpc(SendTo.Server)]
        void ReadBookRpc(RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            if (m_Settings == null || !InteractionRules.IsClientInRange(NetworkManager, sender, m_Settings.BookPosition))
                return;
            var next = SteroidRules.AfterReading(SteroidStep, BookAvailable);
            if (next == SteroidStep)
                return;
            m_SteroidStep.Value = (int)next;
            var player = HeatDirector.FindPlayer(sender);
            CrewTextRpc(player != null ? player.DisplayName : "Someone",
                "Found a mad old book by the Maple Heights fountain. Strongmen pulling buses, something called \"the juice\". STEROIDS?? Asking Big Ron.");
        }

        [Rpc(SendTo.Server)]
        void AskRonRpc(RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            if (m_Settings == null || (m_RonPoint != null && !InteractionRules.IsClientInRange(NetworkManager, sender, m_RonPoint.position)))
                return;
            var next = SteroidRules.AfterAskingRon(SteroidStep);
            if (next == SteroidStep)
                return;
            m_SteroidStep.Value = (int)next;
            CrewTextRpc("Big Ron", m_Settings.RonSteroidsText);
        }

        // ================================================================ the Professor's shop

        /// <summary>The Professor's list: the lab table (once), then syringes in twos. The order never changes.</summary>
        public List<ShopItem> ChemistItems()
        {
            var items = new List<ShopItem>();
            if (m_Settings == null)
                return items;
            if (m_LabItem != null && m_Settings.Lab != null)
            {
                items.Add(new ShopItem
                {
                    Product = m_LabItem,
                    Section = "FURNITURE (NO QUESTIONS)",
                    Line = m_Settings.Lab.Description,
                    PackSize = 1,
                    Price = m_Settings.Lab.Cost,
                    Left = OwnsLab ? 0 : 1,
                });
            }
            if (m_Settings.Syringes != null)
            {
                items.Add(new ShopItem
                {
                    Product = m_Settings.Syringes,
                    Section = "SUPPLIES",
                    Line = $"Clean, sealed, barely used. {m_Settings.SyringesPerBatch} per batch at the lab.",
                    PackSize = k_SyringePack,
                    Price = m_Settings.Syringes.BuyPrice * k_SyringePack,
                });
            }
            return items;
        }

        public void RequestChemistCheckout(int[] basket) => ChemistCheckoutRpc(basket);

        [Rpc(SendTo.Server)]
        void ChemistCheckoutRpc(int[] basket, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var result = ServerChemistCheckout(sender, basket);
            ChemistAnswerRpc((int)result, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void ChemistAnswerRpc(int result, RpcParams rpcParams) => ChemistAnswered?.Invoke((PurchaseResult)result, ChemistLine((PurchaseResult)result));

        public string ChemistLine(PurchaseResult result)
        {
            switch (result)
            {
                case PurchaseResult.Ok: return m_Settings != null ? m_Settings.ChemistThanksLine : string.Empty;
                case PurchaseResult.NotEnoughMoney: return "\"Science is expensive. Come back richer.\"";
                case PurchaseResult.DailyLimitReached: return "\"You already have a table. One explosion per household.\"";
                case PurchaseResult.BackpackFull: return "\"Your bag is full of... whatever that is. Make room.\"";
                case PurchaseResult.TooFarAway: return "\"Closer. I don't shout about syringes.\"";
                case PurchaseResult.Locked: return m_Settings != null ? m_Settings.ChemistLockedLine : string.Empty;
                default: return "\"Hm? Speak up, the fumes did my ears.\"";
            }
        }

        PurchaseResult ServerChemistCheckout(ulong sender, int[] basket)
        {
            var state = GameState.Instance;
            if (state == null || m_Settings == null)
                return PurchaseResult.InvalidProduct;
            if (!SteroidRules.ChemistDeals(SteroidStep))
                return PurchaseResult.Locked;
            if (!InteractionRules.IsClientInRange(NetworkManager, sender, m_Settings.ChemistPosition))
                return PurchaseResult.TooFarAway;
            var items = ChemistItems();
            if (!ShopRules.IsValid(items, basket))
                return PurchaseResult.InvalidQuantity;
            for (var i = 0; i < items.Count; i++)
            {
                if (items[i].Left >= 0 && basket[i] * items[i].PackSize > items[i].Left)
                    return PurchaseResult.DailyLimitReached;
            }
            var total = ShopRules.Total(items, basket);
            if (total > state.Cash)
                return PurchaseResult.NotEnoughMoney;

            var backpack = FindBackpack(sender);
            ItemStack[] slots = null;
            var buysLab = false;
            for (var i = 0; i < items.Count; i++)
            {
                if (basket[i] <= 0)
                    continue;
                if (items[i].Product == m_LabItem)
                {
                    buysLab = true;
                    continue;
                }
                if (backpack == null)
                    return PurchaseResult.BackpackFull;
                slots ??= backpack.Snapshot();
                var index = state.Catalog.IndexOf(items[i].Product);
                if (index < 0)
                    return PurchaseResult.InvalidProduct;
                if (!InventoryRules.TryAdd(slots, index, basket[i] * items[i].PackSize,
                        Spoilage.SpoilTimeForNew(state.Now, items[i].Product.ShelfLifeDays, backpack.SpoilRate), state.Now, state.Catalog, 0, backpack.UsableSlots))
                    return PurchaseResult.BackpackFull;
            }
            if (!state.TrySpend(total))
                return PurchaseResult.NotEnoughMoney;
            if (slots != null)
                backpack.ServerApply(slots);
            if (buysLab && LabIndex >= 0)
            {
                ServerSetUpgrades(ProgressRules.WithUpgrade(m_Upgrades.Value, LabIndex));
                var buyer = HeatDirector.FindPlayer(sender);
                UpgradeBoughtRpc(LabIndex, buyer != null ? buyer.DisplayName : "Someone");
            }
            return PurchaseResult.Ok;
        }

        // ================================================================ cooking (host)

        public void RequestCook() => CookRpc();

        [Rpc(SendTo.Server)]
        void CookRpc(RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            var result = ServerCook(sender, out var doses);
            CookAnswerRpc(result, doses, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void CookAnswerRpc(CookResult result, int doses, RpcParams rpcParams) => Cooked?.Invoke(result, doses);

        CookResult ServerCook(ulong sender, out int doses)
        {
            doses = 0;
            var state = GameState.Instance;
            var s = m_Settings;
            if (state == null || s == null || s.Steroids == null || s.Syringes == null || s.Whey == null)
                return CookResult.NoLab;
            var furniture = Base.Furniture.Find(LabFurnitureId);
            var placed = furniture != null && Base.FurnitureDirector.Instance != null && Base.FurnitureDirector.Instance.IsPlaced(LabFurnitureId);
            if (!OwnsLab || !placed)
                return CookResult.NoLab;
            if (!InteractionRules.IsClientInRange(NetworkManager, sender, furniture.transform.position))
                return CookResult.TooFar;
            var muscle = Gains.PlayerMuscle.Find(sender);
            if (muscle != null && !muscle.CanDoDelicateWork)
                return CookResult.TooAngry;
            var backpack = FindBackpack(sender);
            if (backpack == null)
                return CookResult.BagFull;
            var catalog = state.Catalog;
            var whey = catalog.IndexOf(s.Whey);
            var syringes = catalog.IndexOf(s.Syringes);
            var steroids = catalog.IndexOf(s.Steroids);
            if (whey < 0 || syringes < 0 || steroids < 0)
                return CookResult.NoLab;
            var slots = backpack.Snapshot();
            var now = state.Now;
            var result = SteroidRules.CanCook(true, Sales.SalesRules.CountFresh(slots, whey, now), Sales.SalesRules.CountFresh(slots, syringes, now),
                s.WheyPerBatch, s.SyringesPerBatch);
            if (result != CookResult.Ok)
                return result;
            if (!Sales.SalesRules.TryTakeFresh(slots, whey, s.WheyPerBatch, now, backpack.SpoilRate, s.Whey.ShelfLifeDays, out _)
                || !Sales.SalesRules.TryTakeFresh(slots, syringes, s.SyringesPerBatch, now, backpack.SpoilRate, s.Syringes.ShelfLifeDays, out _))
                return CookResult.NoWhey;
            if (!InventoryRules.TryAdd(slots, steroids, s.DosesPerBatch, Spoilage.SpoilTimeForNew(now, s.Steroids.ShelfLifeDays, backpack.SpoilRate),
                    now, catalog, 0, backpack.UsableSlots))
                return CookResult.BagFull;
            backpack.ServerApply(slots);
            doses = s.DosesPerBatch;
            Sales.SalesDirector.ServerMarkAct(sender, Sales.IllegalAct.Cooking);
            var player = HeatDirector.FindPlayer(sender);
            if (player != null && HeatDirector.Instance != null && s.CookHeat > 0f)
                HeatDirector.Instance.ServerAddHeat(player, s.CookHeat);
            return CookResult.Ok;
        }

        InventoryContainer FindBackpack(ulong clientId)
        {
            if (!NetworkManager.ConnectedClients.TryGetValue(clientId, out var client) || client.PlayerObject == null)
                return null;
            foreach (var container in client.PlayerObject.GetComponentsInChildren<InventoryContainer>())
            {
                if (container.Kind == ContainerKind.Backpack)
                    return container;
            }
            return null;
        }

        /// <summary>What the lab says about a batch, for the cook.</summary>
        public static string CookText(CookResult result, int doses, ProgressSettings s)
        {
            switch (result)
            {
                case CookResult.Ok: return $"Bubbling, hissing, slightly glowing: {doses} doses of the juice in your bag. You smell like a chemistry exam.";
                case CookResult.NoLab: return "Put the lab table up first.";
                case CookResult.NoWhey: return $"You need {(s != null ? s.WheyPerBatch : 1)} fresh whey in your bag as the base.";
                case CookResult.NoSyringes: return $"You need {(s != null ? s.SyringesPerBatch : 2)} syringes. The Professor sells them.";
                case CookResult.BagFull: return "No room in your bag for the doses.";
                case CookResult.TooFar: return "Get closer to the lab table.";
                case CookResult.TooAngry: return "Your hands are shaking with rage. Chemistry and rage don't mix. Well, they do. Loudly.";
                default: return string.Empty;
            }
        }
    }
}
