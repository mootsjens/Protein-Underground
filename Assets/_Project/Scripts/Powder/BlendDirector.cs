using System;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.Sales;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Powder
{
    public enum BlendAnswer : byte
    {
        /// <summary>The blender is yours: the view may open.</summary>
        Started,
        /// <summary>The ingredients are in and the licence paid: switch it on.</summary>
        MilkIn,
        /// <summary>The batch is in the backpack (value = units, grade = how good).</summary>
        Made,
        /// <summary>The session is over (left, wandered off, searched, or the day ended).</summary>
        Ended,
        InUse,
        Busy,
        TooFar,
        /// <summary>Not enough fresh ingredients for any recipe (or the one picked).</summary>
        NeedMilk,
        NoCash,
        NoRoom,
        TooFast,
        Invalid,
        /// <summary>Not enough Pump Dust for that dose (0.1.27).</summary>
        NeedDust,
    }

    /// <summary>Who can hear the blender right now.</summary>
    public enum BlendNoise : byte
    {
        Quiet,
        /// <summary>It's after curfew: the neighbours are complaining.</summary>
        Neighbours,
        /// <summary>An officer hears it.</summary>
        Officer,
    }

    /// <summary>
    /// Homemade protein powder (0.1.23) and the other recipes (0.1.24: shakes, bars), owned by the host: who is at the blender,
    /// what goes in and what comes out, the noise and who hears it, and the crew's brand. Clients play the hands-on job locally
    /// (<see cref="UI.BlendSession"/>) and only send requests; the rules are in <see cref="BlendRules"/>.
    /// </summary>
    public partial class BlendDirector : NetworkBehaviour
    {
        const ulong k_Free = ulong.MaxValue;
        const float k_TickSeconds = 0.5f;
        /// <summary>Kept with the recipes made: the crew has made something pink, and had Ron's text for it.</summary>
        const int k_MadePink = 30;
        /// <summary>The same for the first additive bought or found.</summary>
        const int k_GotAdditive = 29;

        [SerializeField] BlendSettings m_Settings;
        [SerializeField] ProductDefinition m_Milk;
        [SerializeField] ProductDefinition m_Powder;
        [SerializeField] BlenderStation m_Station;

        readonly NetworkVariable<ulong> m_User = new NetworkVariable<ulong>(k_Free);
        readonly NetworkVariable<bool> m_Motor = new NetworkVariable<bool>();
        readonly NetworkVariable<BlendNoise> m_Noise = new NetworkVariable<BlendNoise>();
        readonly NetworkVariable<int> m_Flavour = new NetworkVariable<int>();
        readonly NetworkVariable<FixedString128Bytes> m_Brand = new NetworkVariable<FixedString128Bytes>();
        readonly NetworkVariable<int> m_TubsMade = new NetworkVariable<int>();
        readonly NetworkVariable<int> m_RecipesMade = new NetworkVariable<int>();

        BlendRecipe[] m_Recipes;

        // Host only.
        int m_Recipe;
        int m_Dust;
        int m_Added;  // the additive picked for this batch: it sets the grade and the size
        int m_Extra;  // what the goods carry: that, or what was in the ingredients already
        bool m_MilkIn;
        float m_MilkInAt;
        float m_NextTick;

        public static BlendDirector Instance { get; private set; }

        /// <summary>The brand, the flavour or who is blending changed. Fires on every machine.</summary>
        public static event Action Changed;
        /// <summary>The host's answer to this player (answer, tubs, grade).</summary>
        public static event Action<BlendAnswer, int, int> Answered;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Instance = null;
            Changed = null;
            Answered = null;
        }

        public BlendSettings Settings => m_Settings;
        public ProductDefinition Milk => m_Milk;
        public ProductDefinition Powder => m_Powder;
        public ulong? User => m_User.Value != k_Free ? m_User.Value : (ulong?)null;
        public bool MotorRunning => m_Motor.Value;
        public BlendNoise Noise => m_Noise.Value;
        public int FlavourIndex => m_Flavour.Value;
        public PowderFlavour Flavour => m_Settings != null && m_Settings.Flavours.Length > 0
            ? m_Settings.Flavours[BlendRules.CleanFlavour(m_Flavour.Value, m_Settings)] : null;
        public string Brand => m_Brand.Value.Length > 0 ? m_Brand.Value.ToString() : m_Settings != null ? m_Settings.DefaultBrand : string.Empty;
        public int TubsMade => m_TubsMade.Value;
        /// <summary>The crew has named its own brand on Flexlist (a story goal, 0.1.32).</summary>
        public bool HasBrand => m_Brand.Value.Length > 0;

        /// <summary>Everything the blender makes: powder first, then the settings' recipes (0.1.24).</summary>
        public BlendRecipe[] Recipes
        {
            get
            {
                if (m_Recipes == null && m_Settings != null)
                {
                    var list = new System.Collections.Generic.List<BlendRecipe> { BlendRules.PowderRecipe(m_Milk, m_Powder, m_Settings) };
                    foreach (var recipe in m_Settings.Recipes)
                        if (recipe != null && recipe.Product != null)
                            list.Add(recipe);
                    m_Recipes = list.ToArray();
                }
                return m_Recipes ?? new BlendRecipe[0];
            }
        }

        public BlendRecipe GetRecipe(int index) => index >= 0 && index < Recipes.Length ? Recipes[index] : null;

        /// <summary>Whether the crew has made this recipe at least once.</summary>
        public bool HasMade(int recipe) => recipe >= 0 && recipe < 31 && (m_RecipesMade.Value & (1 << recipe)) != 0;
        /// <summary>What the Blender Licensing Law charges for a batch right now.</summary>
        public int Licence => BlendRules.Licence(Regime.RegimeDirector.Modifiers.PackFeePerStack, m_Settings);

        // ================================================================ asked by the rest of the game

        static bool Ready => Instance != null && Instance.IsSpawned && Instance.m_Settings != null;

        public static bool IsHomemade(ProductDefinition product) => product != null && Instance != null && product == Instance.m_Powder;

        /// <summary>Anything the blender makes (powder, shakes, bars): it carries a grade that sets its price.</summary>
        public static bool IsMade(ProductDefinition product)
        {
            if (product == null || Instance == null)
                return false;
            foreach (var recipe in Instance.Recipes)
                if (recipe.Product == product)
                    return true;
            return false;
        }

        /// <summary>The recipe that makes this product, or null.</summary>
        public static BlendRecipe RecipeFor(ProductDefinition product)
        {
            if (product == null || Instance == null)
                return null;
            foreach (var recipe in Instance.Recipes)
                if (recipe.Product == product)
                    return recipe;
            return null;
        }

        /// <summary>Whether this player is at the blender (an officer who walks in on it needs no second look).</summary>
        public static bool IsBlending(ulong clientId) => Ready && Instance.m_User.Value == clientId;

        /// <summary>What the grade (and, for powder, the flavour) adds to or takes off the agreed price; 0 for bought goods.</summary>
        public static int PriceChange(ProductDefinition product, int price, int grade, float extraPercent = 0f) =>
            Ready && IsMade(product) ? BlendRules.PriceChange(price, grade, IsHomemade(product) ? Instance.Flavour : null, Instance.m_Settings, extraPercent) : 0;

        /// <summary>Heat from selling this product, with the flavour's smell and the day's mood (0.1.25) in it.</summary>
        public static float HeatWeight(ProductDefinition product) => product == null ? 1f
            : product.HeatWeight * (Ready && IsHomemade(product) && Instance.Flavour != null ? Instance.Flavour.HeatMultiplier : 1f)
              * Days.DayDirector.HeatFactor(product);

        // ================================================================ life cycle

        public override void OnNetworkSpawn()
        {
            Instance = this;
            m_User.OnValueChanged += OnUserChanged;
            m_Flavour.OnValueChanged += OnFlavourChanged;
            m_Brand.OnValueChanged += OnBrandChanged;
            if (IsServer)
                ServerLoad(null);
            ApplyBrand();
        }

        public override void OnNetworkDespawn()
        {
            m_User.OnValueChanged -= OnUserChanged;
            m_Flavour.OnValueChanged -= OnFlavourChanged;
            m_Brand.OnValueChanged -= OnBrandChanged;
            if (m_Powder != null)
                m_Powder.Brand = null;
            if (Instance == this)
                Instance = null;
        }

        void OnUserChanged(ulong previous, ulong current) => Changed?.Invoke();
        void OnFlavourChanged(int previous, int current) => Changed?.Invoke();
        void OnBrandChanged(FixedString128Bytes previous, FixedString128Bytes current) => ApplyBrand();

        /// <summary>Every machine: the product goes by the crew's name for it everywhere.</summary>
        void ApplyBrand()
        {
            if (m_Powder != null)
                m_Powder.Brand = m_Settings != null && Brand != m_Settings.DefaultBrand ? Brand : null;
            Changed?.Invoke();
        }

        // ================================================================ requests (clients)

        public void RequestStart() => StartRpc();
        public void RequestMilkIn(int recipe, int dust, int extra) => MilkInRpc(recipe, dust, extra);
        public void RequestMotor(bool on) => MotorRpc(on);
        public void RequestFinish(int score) => FinishRpc(score);
        public void RequestEnd() => EndRpc();
        public void RequestBrand(string brand, int flavour) =>
            BrandRpc(BlendRules.CleanName(brand, m_Settings != null ? m_Settings.DefaultBrand : "Powder"), flavour);

        [Rpc(SendTo.Server)]
        void StartRpc(RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            Answer(sender, ServerStart(sender));
        }

        [Rpc(SendTo.Server)]
        void MilkInRpc(int recipe, int dust, int extra, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            Answer(sender, ServerMilkIn(sender, recipe, DustRules.CleanDose(dust), Mathf.Max(0, extra)));
        }

        [Rpc(SendTo.Server)]
        void MotorRpc(bool on, RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId == m_User.Value)
                m_Motor.Value = on && m_MilkIn;
        }

        [Rpc(SendTo.Server)]
        void FinishRpc(int score, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            score = Mathf.Clamp(score, 1, 100);
            var answer = ServerFinish(sender, ref score, out var tubs);
            Answer(sender, answer, tubs, score);
        }

        [Rpc(SendTo.Server)]
        void EndRpc(RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId == m_User.Value)
                ServerEnd();
        }

        [Rpc(SendTo.Server)]
        void BrandRpc(FixedString128Bytes brand, int flavour)
        {
            if (m_Settings == null || !Progress.ProgressDirector.Has(Progress.UpgradeEffect.Blender))
                return;
            m_Brand.Value = BlendRules.CleanName(brand.ToString(), m_Settings.DefaultBrand); // never trust the client's text
            m_Flavour.Value = BlendRules.CleanFlavour(flavour, m_Settings);
        }

        void Answer(ulong clientId, BlendAnswer answer, int tubs = 0, int grade = 0) =>
            AnswerRpc(answer, tubs, grade, RpcTarget.Single(clientId, RpcTargetUse.Temp));

        [Rpc(SendTo.SpecifiedInParams)]
        void AnswerRpc(BlendAnswer answer, int tubs, int grade, RpcParams rpcParams) => Answered?.Invoke(answer, tubs, grade);

        [Rpc(SendTo.Everyone)]
        void FirstBatchRpc(int recipe)
        {
            var text = recipe == k_GotAdditive ? m_Settings?.FirstAdditiveText : recipe == k_MadePink ? m_Settings?.FirstDustText : recipe == 0 ? m_Settings?.FirstBatchText : GetRecipe(recipe)?.FirstBatchText;
            if (GameState.Instance != null && !string.IsNullOrEmpty(text))
                UI.PhoneController.PushLocalText("Big Ron", text, GameState.Instance.Now);
        }

        // ================================================================ host

        bool AtBlender(ulong clientId) =>
            m_Station != null && m_Station.Usable && InteractionRules.IsClientInRange(NetworkManager, clientId, m_Station.transform.position);

        InventoryContainer Backpack(ulong clientId) =>
            NetworkManager.ConnectedClients.TryGetValue(clientId, out var client) && client.PlayerObject != null
                ? HeatDirector.FindBackpack(client.PlayerObject) : null;

        BlendAnswer ServerStart(ulong sender)
        {
            var state = GameState.Instance;
            var player = HeatDirector.FindPlayer(sender);
            var backpack = Backpack(sender);
            if (state == null || player == null || backpack == null || m_Settings == null)
                return BlendAnswer.Invalid;
            if (!AtBlender(sender))
                return BlendAnswer.TooFar;
            if (Gains.PlayerMuscle.ServerBlocksDelicate(sender))
                return BlendAnswer.Busy;
            if (Raids.RaidDirector.IsActive || player.IsBusy || (DisguiseDirector.Instance != null && DisguiseDirector.Instance.IsWrapping(sender)))
                return BlendAnswer.Busy;
            if (m_User.Value != k_Free)
                return m_User.Value == sender ? BlendAnswer.Busy : BlendAnswer.InUse;
            if (FirstMakeable(backpack.Snapshot(), state) < 0)
                return BlendAnswer.NeedMilk;
            m_MilkIn = false;
            m_User.Value = sender;
            return BlendAnswer.Started;
        }

        /// <summary>The first recipe these goods make, or -1.</summary>
        public int FirstMakeable(ItemStack[] slots, GameState state)
        {
            for (var i = 0; i < Recipes.Length; i++)
                if (BlendRules.HasInputs(slots, Recipes[i], state.Catalog, state.Now))
                    return i;
            return -1;
        }

        /// <summary>The cover a recipe comes out in (+1, as stacks store it), or 0.</summary>
        static int MadeCover(BlendRecipe recipe)
        {
            var disguises = DisguiseDirector.Instance;
            if (recipe?.MadeInCover == null || disguises == null)
                return 0;
            for (var i = 0; i < disguises.CoverCount; i++)
                if (disguises.GetCover(i) == recipe.MadeInCover)
                    return i + 1;
            return 0;
        }

        BlendAnswer ServerMilkIn(ulong sender, int recipeIndex, int dust, int extra)
        {
            var state = GameState.Instance;
            var backpack = Backpack(sender);
            var recipe = GetRecipe(recipeIndex);
            if (m_User.Value != sender || m_MilkIn || state == null || backpack == null || recipe == null || (dust > 0 && extra > 0))
                return BlendAnswer.Invalid; // one additive per batch
            if (!AtBlender(sender))
                return BlendAnswer.TooFar;
            var before = backpack.Snapshot();
            var slots = (ItemStack[])before.Clone();
            if (!BlendRules.TryTakeInputs(slots, recipe, state.Catalog, state.Now))
                return BlendAnswer.NeedMilk;
            if (!BlendRules.TryTakeDust(slots, dust, state.Catalog, state.Now, m_Settings)
                || !AdditiveRules.TryTake(slots, extra, state.Catalog, state.Now, m_Settings))
                return BlendAnswer.NeedDust;
            var dose = Math.Max(dust, DustRules.StrongestUsed(before, slots)); // pink powder makes pink bars
            var carried = extra > 0 ? extra : AdditiveRules.Used(before, slots);
            if (!BlendRules.WillFit(slots, recipe, MadeCover(recipe), state.Now, state.Catalog, backpack.UsableSlots, m_Settings,
                    AdditiveRules.Get(extra, m_Settings)?.ExtraUnits ?? 0, dose, carried))
                return BlendAnswer.NoRoom;
            if (!state.TryPayOfficial(Licence)) // the Ministry's licence fee: NutriPay first, then cash
                return BlendAnswer.NoCash;
            backpack.ServerApply(slots);
            m_Recipe = recipeIndex;
            m_Dust = dose;
            m_Added = extra;
            m_Extra = carried;
            m_MilkIn = true;
            m_MilkInAt = Time.time;
            return BlendAnswer.MilkIn;
        }

        BlendAnswer ServerFinish(ulong sender, ref int score, out int tubs)
        {
            tubs = 0;
            var state = GameState.Instance;
            var backpack = Backpack(sender);
            if (m_User.Value != sender || !m_MilkIn || state == null || backpack == null)
                return BlendAnswer.Invalid;
            if (!AtBlender(sender))
                return BlendAnswer.TooFar;
            var recipe = GetRecipe(m_Recipe);
            if (recipe == null)
                return BlendAnswer.Invalid;
            if (Time.time - m_MilkInAt < recipe.MinBatchSeconds)
                return BlendAnswer.TooFast;
            var made = BlendRules.Yield(score, recipe, m_Settings) + (AdditiveRules.Get(m_Added, m_Settings)?.ExtraUnits ?? 0);
            var grade = AdditiveRules.Grade(score, m_Added, m_Settings);
            var cover = MadeCover(recipe);
            var slots = backpack.Snapshot();
            var spoilAt = Spoilage.SpoilTimeForNew(state.Now, recipe.Product.ShelfLifeDays, backpack.SpoilRate);
            if (!InventoryRules.TryAdd(slots, state.Catalog.IndexOf(recipe.Product), made, spoilAt, state.Now, state.Catalog, cover,
                    backpack.UsableSlots, cover > 0 ? score : 0, grade, m_Dust, m_Extra))
                return BlendAnswer.NoRoom;
            backpack.ServerApply(slots);
            if (cover > 0)
                DisguiseDirector.Instance.ServerAddFlagUses(cover - 1, made); // the Ministry counts wrappers like any other packing
            m_MilkIn = false;
            m_Dirty.Value = true; // evidence, until someone wipes it (0.1.30)
            m_Motor.Value = false;
            m_Noise.Value = BlendNoise.Quiet;
            tubs = made;
            score = grade;
            if (m_Recipe == 0)
                m_TubsMade.Value += made;
            if (!HasMade(m_Recipe) && m_Recipe < k_GotAdditive)
            {
                m_RecipesMade.Value |= 1 << m_Recipe;
                FirstBatchRpc(m_Recipe);
            }
            if (m_Dust > 0 && !HasMade(k_MadePink))
            {
                m_RecipesMade.Value |= 1 << k_MadePink;
                FirstBatchRpc(k_MadePink);
            }
            return BlendAnswer.Made;
        }

        void ServerEnd()
        {
            var user = m_User.Value;
            m_User.Value = k_Free;
            m_Motor.Value = false;
            m_Noise.Value = BlendNoise.Quiet;
            if (m_MilkIn)
                m_Dirty.Value = true;
            m_MilkIn = false; // milk already in the jug is wasted
            if (user != k_Free && NetworkManager.ConnectedClients.ContainsKey(user))
                Answer(user, BlendAnswer.Ended);
        }

        void Update()
        {
            if (!IsServer || !IsSpawned || m_User.Value == k_Free || Time.time < m_NextTick)
                return;
            m_NextTick = Time.time + k_TickSeconds;
            var player = HeatDirector.FindPlayer(m_User.Value);
            if (player == null || player.IsBusy || !NetworkManager.ConnectedClients.ContainsKey(m_User.Value) || !AtBlender(m_User.Value))
            {
                ServerEnd();
                return;
            }
            m_Noise.Value = m_Motor.Value ? ServerMakeNoise(player) : BlendNoise.Quiet;
        }

        /// <summary>The motor ran for a tick: officers in earshot come looking, and after curfew the whole street complains.</summary>
        BlendNoise ServerMakeNoise(PlayerHeat player)
        {
            var days = Days.DayDirector.Instance;
            var curfew = days != null && days.IsCurfewNow;
            var heard = false;
            foreach (var officer in OfficerNpc.All)
            {
                if (officer == null || officer.Mode != OfficerMode.Patrol
                    || !BlendRules.Hears(officer.transform.position, m_Station.transform.position, curfew, m_Settings,
                        Regime.RegimeDirector.Modifiers.NoiseMultiplier))
                    continue;
                heard = true;
                officer.ServerAddSuspicion(player.OwnerClientId, m_Settings.SuspicionPerSecond * k_TickSeconds);
            }
            var heat = HeatDirector.Instance;
            if (heard)
                heat?.ServerAddHeat(player, m_Settings.HeatPerSecond * k_TickSeconds);
            if (curfew)
                heat?.ServerAddDistrictHeat(m_Settings.CurfewDistrictHeatPerSecond * k_TickSeconds);
            return heard ? BlendNoise.Officer : curfew ? BlendNoise.Neighbours : BlendNoise.Quiet;
        }

        // ================================================================ saving (host)

        public void ServerCapture(Days.SaveData data)
        {
            data.PowderBrand = Brand;
            data.PowderFlavour = m_Flavour.Value;
            data.PowderTubsMade = m_TubsMade.Value;
            data.RecipesMade = m_RecipesMade.Value;
            ServerCaptureFinds(data);
        }

        /// <summary>Host: the saved brand (version 12); null or an older save starts with the plain label.</summary>
        public void ServerLoad(Days.SaveData data)
        {
            if (!IsServer || m_Settings == null)
                return;
            if (m_User.Value != k_Free)
                ServerEnd();
            m_Brand.Value = BlendRules.CleanName(data?.PowderBrand, m_Settings.DefaultBrand);
            m_Flavour.Value = BlendRules.CleanFlavour(data?.PowderFlavour ?? 0, m_Settings);
            m_TubsMade.Value = Math.Max(0, data?.PowderTubsMade ?? 0);
            // A crew that made powder before 0.1.24 has had Ron's text for it.
            ServerLoadFinds(data?.FindReady);
            m_RecipesMade.Value = (data?.RecipesMade ?? 0) | (m_TubsMade.Value > 0 ? 1 : 0);
        }
    }
}
