using System;
using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Gains;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Sales
{
    /// <summary>What one purchase does to a buyer: how much muscle, how long it lasts, how fast it fades.</summary>
    public readonly struct BuyerDose
    {
        public readonly float Gain;
        public readonly float RetentionHours;
        public readonly float FadePerHour;
        /// <summary>Steroids: this dose can take the buyer past <see cref="BuyerGrowth.Max"/>, up to <see cref="BuyerGrowth.Limit"/>.</summary>
        public readonly bool BreaksCap;

        public BuyerDose(float gain, float retentionHours, float fadePerHour, bool breaksCap = false)
        {
            Gain = Mathf.Max(0f, gain);
            RetentionHours = Mathf.Max(0f, retentionHours);
            FadePerHour = Mathf.Max(0f, fadePerHour);
            BreaksCap = breaksCap;
        }

        public static BuyerDose For(ProductDefinition product, int quantity) => product == null
            ? default
            : new BuyerDose(product.BuyerMuscle * Mathf.Max(0, quantity), product.BuyerRetentionHours, product.BuyerFadePerHour, product.BreaksMuscleCap);
    }

    /// <summary>How fast buyers grow, and the retention used for records saved before products had their own.</summary>
    public readonly struct BuyerGrowthRates
    {
        public readonly float PerHour;
        public readonly float LegacyRetentionHours;
        public readonly float LegacyFadePerHour;
        /// <summary>Hidden anger a buyer loses per game hour.</summary>
        public readonly float AngerFadePerHour;

        public BuyerGrowthRates(float perHour, float legacyRetentionHours = 24f, float legacyFadePerHour = 0.5f, float angerFadePerHour = 1f)
        {
            PerHour = Mathf.Max(0.01f, perHour);
            LegacyRetentionHours = Mathf.Max(0f, legacyRetentionHours);
            LegacyFadePerHour = Mathf.Max(0f, legacyFadePerHour);
            AngerFadePerHour = Mathf.Max(0f, angerFadePerHour);
        }

        public static readonly BuyerGrowthRates Default = new BuyerGrowthRates(2f);

        /// <summary>The scene's muscle tuning, or the defaults when there is none (tests, editor previews).</summary>
        public static BuyerGrowthRates Current
        {
            get
            {
                var s = MuscleConfig.Settings;
                return s == null ? Default : new BuyerGrowthRates(s.BuyerGrowthPerHour, angerFadePerHour: s.AngerFadePerHour);
            }
        }
    }

    // One record per buyer. Replicate purchases, then evaluate them against the shared game clock.
    // A purchase raises Target; the buyer grows towards it, keeps it for Retention hours, then fades by Fade per hour.
    // Retention and Fade are the purchases' values blended by how much muscle each one is responsible for.
    [Serializable]
    public struct BuyerGrowth : INetworkSerializable, IEquatable<BuyerGrowth>
    {
        /// <summary>The most muscle protein can give a buyer.</summary>
        public const float Max = 100f;
        /// <summary>The most muscle anything can give a buyer: steroids go past <see cref="Max"/> up to here.</summary>
        public const float Limit = 150f;

        /// <summary>How far past the normal maximum a buyer is: 0 at or below it, 1 at <see cref="Limit"/>. For the juiced look.</summary>
        public static float Overgrowth(float bonus) => Mathf.Clamp01((bonus - Max) / (Limit - Max));

        public int Buyer;
        public float Earned;
        public float Target;
        public double Since;
        public float Retention;
        public float Fade;
        /// <summary>False on records from saves made before products had their own retention.</summary>
        public bool HasRetention;
        /// <summary>Hidden anger (0-100) at <see cref="AngerSince"/>; older saves have none.</summary>
        public float Anger;
        public double AngerSince;

        /// <summary>The buyer's hidden anger now.</summary>
        public float AngerAt(double now, in BuyerGrowthRates r) => Gains.AngerRules.At(Anger, AngerSince, now, r.AngerFadePerHour);

        /// <summary>Makes the buyer angrier (steroids).</summary>
        public void AddAnger(double now, float amount, in BuyerGrowthRates r)
        {
            if (amount <= 0f) return;
            Anger = Gains.AngerRules.Add(Anger, AngerSince, now, r.AngerFadePerHour, amount);
            AngerSince = now;
        }

        // Customer indices are non-negative. Citizens occupy a separate range starting at -1.
        public static int CitizenKey(int index) => ~index;

        public bool IsCustomer => Buyer >= 0;

        float RetentionHours(in BuyerGrowthRates r) => HasRetention ? Retention : r.LegacyRetentionHours;
        float FadePerHour(in BuyerGrowthRates r) => HasRetention ? Fade : r.LegacyFadePerHour;
        double GrowHours(in BuyerGrowthRates r) => Math.Max(0f, Target - Earned) / r.PerHour;

        /// <summary>Game time (days) at which the buyer starts to lose what you sold them.</summary>
        public double ShrinkStartsAt(in BuyerGrowthRates r) => Since + (GrowHours(r) + RetentionHours(r)) / 24d;

        public float At(double now) => At(now, BuyerGrowthRates.Current);

        public float At(double now, in BuyerGrowthRates r)
        {
            double hours = Math.Max(0, now - Since) * 24d;
            double grow = GrowHours(r);
            if (hours <= grow)
                return Mathf.Min(Limit, Earned + (float)hours * r.PerHour);
            float peak = Mathf.Min(Limit, Mathf.Max(Earned, Target));
            double idle = hours - grow - RetentionHours(r);
            return idle <= 0 ? peak : Mathf.Max(0f, peak - (float)idle * FadePerHour(r));
        }

        /// <summary>Whether these gains fade at all once retention runs out.</summary>
        public bool FadesAtAll(in BuyerGrowthRates r) => FadePerHour(r) > 0f;

        /// <summary>Growth still to come from earlier purchases.</summary>
        public float Pending(double now, in BuyerGrowthRates r) =>
            (now - Since) * 24d < GrowHours(r) ? Mathf.Max(0f, Target - At(now, r)) : 0f;

        public void Purchase(double now, in BuyerDose dose) => Purchase(now, dose, BuyerGrowthRates.Current);

        public void Purchase(double now, in BuyerDose dose, in BuyerGrowthRates r)
        {
            if (dose.Gain <= 0) return;
            float current = At(now, r);
            float pending = Pending(now, r);
            // Blend retention by the muscle each source accounts for, so a tub of whey on top of a litre of milk mostly lasts like whey.
            float held = current + pending;
            float total = held + dose.Gain;
            Retention = (RetentionHours(r) * held + dose.RetentionHours * dose.Gain) / total;
            Fade = (FadePerHour(r) * held + dose.FadePerHour * dose.Gain) / total;
            HasRetention = true;
            Earned = current;
            Since = now;
            // Protein stops at Max; only steroids go past it. A juiced buyer keeps what the juice gave them either way.
            Target = Mathf.Max(Mathf.Min(dose.BreaksCap ? Limit : Max, total), Mathf.Min(Limit, held));
        }

        /// <summary>A finished set brings growth that's already on its way forward by <paramref name="hours"/>. It never adds muscle
        /// they haven't bought, and what they have lasts as long as it would have. False when there's nothing to work with.</summary>
        public bool Train(double now, float hours, in BuyerGrowthRates r)
        {
            float current = At(now, r), pending = Pending(now, r);
            float gain = Mathf.Min(pending, Mathf.Max(0, hours) * r.PerHour);
            if (gain <= 0) return false;
            Retention = RetentionHours(r) + gain / r.PerHour;
            Fade = FadePerHour(r);
            HasRetention = true;
            Earned = current + gain;
            Target = current + pending;
            Since = now;
            return true;
        }

        /// <summary>Officers took their supply and put them on a celery plan: lose a share and start fading at once.</summary>
        public void Questioned(double now, float shareLost, in BuyerGrowthRates r)
        {
            float kept = At(now, r) * (1f - Mathf.Clamp01(shareLost));
            Earned = Target = kept;
            Since = now - RetentionHours(r) / 24d;
        }

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Buyer);
            serializer.SerializeValue(ref Earned);
            serializer.SerializeValue(ref Target);
            serializer.SerializeValue(ref Since);
            serializer.SerializeValue(ref Retention);
            serializer.SerializeValue(ref Fade);
            serializer.SerializeValue(ref HasRetention);
            serializer.SerializeValue(ref Anger);
            serializer.SerializeValue(ref AngerSince);
        }

        public bool Equals(BuyerGrowth other) => Buyer == other.Buyer && Earned == other.Earned
            && Target == other.Target && Since == other.Since && Retention == other.Retention
            && Fade == other.Fade && HasRetention == other.HasRetention
            && Anger == other.Anger && AngerSince == other.AngerSince;
    }

    /// <summary>Muscle economy: what big buyers cost you in heat. Pure, so it can be tested.</summary>
    public static class BuyerGrowthRules
    {
        static float Over(float bonus, float threshold) =>
            threshold >= BuyerGrowth.Max ? 0f : Mathf.Clamp01((bonus - threshold) / (BuyerGrowth.Max - threshold));

        /// <summary>District heat per game hour from one buyer with this much muscle from your product. A juiced buyer (past the
        /// maximum, steroids) draws up to twice as much.</summary>
        public static float ConspicuousHeatPerHour(float bonus, Law.HeatSettings s) =>
            s == null ? 0f : Over(bonus, s.ConspicuousBonus) * s.ConspicuousHeatPerHour * (1f + BuyerGrowth.Overgrowth(bonus));

        /// <summary>Chance that a buyer is stopped and questioned over <paramref name="hours"/> game hours.</summary>
        public static float QuestionChance(float bonus, double hours, Law.HeatSettings s)
        {
            if (s == null || hours <= 0) return 0f;
            float perHour = Over(bonus, s.QuestionBonus) * s.QuestionChancePerHour;
            return perHour <= 0 ? 0f : 1f - Mathf.Pow(1f - perHour, (float)hours);
        }
    }

    public partial class SalesDirector
    {
        NetworkList<BuyerGrowth> m_Growth;

        int GrowthIndex(int buyer)
        {
            for (int i = 0; i < m_Growth.Count; i++)
                if (m_Growth[i].Buyer == buyer) return i;
            return -1;
        }

        public float GrowthAt(int buyer, double now)
        {
            int index = GrowthIndex(buyer);
            return index < 0 ? 0 : m_Growth[index].At(now);
        }

        /// <summary>How many of the town's regulars have been jacked on your product, of all there are, met or not.</summary>
        public static (int jacked, int all) Jacked
        {
            get
            {
                var director = Instance;
                if (director == null || !director.IsSpawned)
                    return default;
                var jacked = 0;
                foreach (var state in director.m_CustomerStates)
                    if (ArcRules.IsJacked(state))
                        jacked++;
                return (jacked, director.m_CustomerStates.Count);
            }
        }

        /// <summary>Host: you know every regular, and they're all jacked.</summary>
        public void ServerDebugJackEverybody()
        {
            if (!IsServer || GameState.Instance == null)
                return;
            for (var i = 0; i < m_CustomerStates.Count; i++)
            {
                var state = m_CustomerStates[i];
                state.Known = true;
                state.Size = Math.Max(state.Size, ArcRules.JackedSize);
                m_CustomerStates[i] = state;
            }
            ServerPumpUp();
        }

        /// <summary>Host, Protein Liberation Day: whoever shrank since they were jacked has been doing press-ups for it.</summary>
        internal void ServerPumpUp()
        {
            var now = GameState.Instance.Now;
            for (var i = 0; i < m_CustomerStates.Count; i++)
            {
                if (!ArcRules.IsJacked(m_CustomerStates[i]))
                    continue;
                var index = GrowthIndex(i);
                var growth = index < 0 ? new BuyerGrowth { Buyer = i } : m_Growth[index];
                if (growth.At(now) >= ArcRules.JackedMuscle)
                    continue;
                growth.Earned = growth.Target = ArcRules.JackedMuscle + 5f;
                growth.Since = now;
                if (index < 0) m_Growth.Add(growth);
                else m_Growth[index] = growth;
            }
        }

        // ------------------------------------------------------------------ hidden anger (steroids)

        /// <summary>
        /// Host: a buyer's anger moved to another level (buyer key: a customer index, or <see cref="BuyerGrowth.CitizenKey"/> for a
        /// citizen). Fires when a sale makes them angrier and when they calm down. Nothing listens yet: this is where angry
        /// behaviour goes.
        /// </summary>
        public static event Action<int, Gains.AngerLevel> ServerBuyerAngerChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetAngerStatics() => ServerBuyerAngerChanged = null;

        /// <summary>A buyer's hidden anger now (0-100), on any machine.</summary>
        public float AngerAt(int buyer, double now)
        {
            int index = GrowthIndex(buyer);
            return index < 0 ? 0f : m_Growth[index].AngerAt(now, BuyerGrowthRates.Current);
        }

        public Gains.AngerLevel AngerLevelAt(int buyer, double now) => AngerLevelOf(AngerAt(buyer, now));

        /// <summary>Anger of whoever is being offered to: a customer, a citizen, or 0 for anyone else (officers).</summary>
        public float BuyerAngerOf(IOfferTarget target, double now)
        {
            if (target == null)
                return 0f;
            if (target.CustomerIndex >= 0)
                return AngerAt(target.CustomerIndex, now);
            return target is CitizenNpc citizen ? AngerAt(BuyerGrowth.CitizenKey(citizen.CitizenIndex), now) : 0f;
        }

        /// <summary>Local player: null when they can deal with this buyer, or why not.</summary>
        public static string LocalDealBlock(IOfferTarget target)
        {
            var director = Instance;
            var state = GameState.Instance;
            if (director == null || state == null)
                return null;
            return Gains.PlayerMuscle.LocalDealBlock(director.BuyerAngerOf(target, state.Now));
        }

        static Gains.AngerLevel AngerLevelOf(float anger)
        {
            var s = MuscleConfig.Settings;
            return Gains.AngerRules.LevelFor(anger, s != null ? s.AngerThresholds : Gains.AngerRules.DefaultThresholds);
        }

        /// <param name="vials">Peptides that came with the protein: they add their own muscle and boost the protein's.</param>
        /// <param name="goodsAnger">Hidden anger from what was in the goods (aggressive additives, Pump Dust): see <see cref="RageRules.FromGoods"/>.</param>
        void ServerFeedBuyer(int customer, ProductDefinition product, int quantity, double now, CitizenNpc citizen = null, int vials = 0, float goodsAnger = 0f)
        {
            if (product == null || !product.IsContraband || quantity <= 0 || (customer < 0 && !citizen)) return;
            int buyer = citizen ? BuyerGrowth.CitizenKey(citizen.CitizenIndex) : customer;
            int index = GrowthIndex(buyer);
            var growth = index < 0 ? new BuyerGrowth { Buyer = buyer } : m_Growth[index];
            var rates = BuyerGrowthRates.Current;
            var peptides = vials > 0 && m_Settings != null ? m_Settings.Peptides : null;
            growth.Purchase(now, new BuyerDose(PeptideRules.ProteinMuscle(product, quantity, peptides, vials),
                product.BuyerRetentionHours, product.BuyerFadePerHour, product.BreaksMuscleCap), rates);
            if (peptides != null)
                growth.Purchase(now, BuyerDose.For(peptides, vials), rates);
            var calmBefore = AngerLevelOf(growth.AngerAt(now, rates));
            growth.AddAnger(now, Gains.AngerRules.For(product, quantity) + Gains.AngerRules.For(peptides, vials) + goodsAnger, rates);
            if (index < 0) m_Growth.Add(growth);
            else m_Growth[index] = growth;
            var angerNow = AngerLevelOf(growth.AngerAt(now, rates));
            if (angerNow != calmBefore)
                ServerBuyerAngerChanged?.Invoke(buyer, angerNow);
        }

        /// <summary>Host: a runner or dealer eats one of what they just delivered. They don't order anything themselves while they
        /// work for you, so this is how they grow. It's Ron's treat: nothing goes missing from your stock.</summary>
        internal void ServerStaffMeal(int customer, int productIndex)
        {
            var product = GameState.Instance != null ? GameState.Instance.Catalog.Get(productIndex) : null;
            if (IsServer && product != null && !product.BreaksMuscleCap) // no steroids at work
                ServerFeedBuyer(customer, product, 1, GameState.Instance.Now);
        }

        // Longest catch-up per tick, so sleeping through the night cannot roll a week of questioning at once.
        const double k_MaxGrowthTickHours = 12;
        double m_LastGrowthTick = double.NaN;

        /// <summary>Big buyers heat up the district, the biggest get questioned, and fading customers text you.</summary>
        void ServerTickGrowth(double now)
        {
            if (double.IsNaN(m_LastGrowthTick) || now < m_LastGrowthTick)
            {
                m_LastGrowthTick = now;
                return;
            }
            double hours = (now - m_LastGrowthTick) * 24d;
            if (hours < 0.25) return; // a quarter of a game hour between checks is plenty
            double previous = m_LastGrowthTick;
            m_LastGrowthTick = now;
            hours = Math.Min(hours, k_MaxGrowthTickHours);

            var rates = BuyerGrowthRates.Current;
            var law = Law.HeatDirector.Instance;
            var heat = law != null ? law.Settings : null;
            float districtHeat = 0f;
            for (int i = 0; i < m_Growth.Count; i++)
            {
                var growth = m_Growth[i];
                float bonus = growth.At(now, rates);
                var angerThen = AngerLevelOf(growth.AngerAt(previous, rates));
                var angerNow = AngerLevelOf(growth.AngerAt(now, rates));
                if (angerNow != angerThen)
                    ServerBuyerAngerChanged?.Invoke(growth.Buyer, angerNow); // calming down
                if (growth.IsCustomer && growth.Buyer < m_CustomerStates.Count)
                    ServerMaybeRage(growth.Buyer, angerNow, now, hours);
                districtHeat += BuyerGrowthRules.ConspicuousHeatPerHour(bonus, heat) * (float)hours;

                if (UnityEngine.Random.value < BuyerGrowthRules.QuestionChance(bonus, hours, heat))
                {
                    growth.Questioned(now, heat.QuestionBonusLost, rates);
                    m_Growth[i] = growth;
                    districtHeat += heat.QuestionHeat;
                    if (growth.IsCustomer && growth.Buyer < m_CustomerStates.Count)
                        ServerAddMessage(growth.Buyer, MessageKind.Questioned, 0, 0);
                    continue;
                }

                double shrink = growth.ShrinkStartsAt(rates);
                if (growth.IsCustomer && growth.Buyer < m_CustomerStates.Count && growth.FadesAtAll(rates)
                    && previous < shrink && now >= shrink && bonus >= 5f)
                    ServerAddMessage(growth.Buyer, MessageKind.Shrinking, 0, 0);
            }
            if (districtHeat > 0f && law != null)
                law.ServerAddDistrictHeat(districtHeat);

            // They grew since the last check: their story and their size texts may move on.
            for (int c = 0; c < m_CustomerStates.Count; c++)
            {
                var state = m_CustomerStates[c];
                if (ServerCheckStory(c, ref state))
                    m_CustomerStates[c] = state;
            }
        }

        public void ServerCaptureGrowth(Days.SaveData data)
        {
            foreach (var growth in m_Growth) data.BuyerGrowth.Add(growth);
            data.NextGymInspection = m_NextInspectionDay;
        }

        public void ServerLoadGrowth(List<BuyerGrowth> records, int nextInspection = 0)
        {
            m_InspectedClub.Value = 0;
            m_NextInspectionDay = nextInspection;
            m_Growth.Clear();
            m_LastGrowthTick = double.NaN;
            if (records == null) return;
            foreach (var growth in records) m_Growth.Add(growth);
        }
    }
}
