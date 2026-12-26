using System;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Economy
{
    /// <summary>
    /// Host-owned shared game state: the game clock, the team's dirty cash and its clean NutriPay money
    /// (the Cashless Wellness Act, see <see cref="MoneyRules"/>).
    /// The clock is synced as an anchor (game time at a server time) so it advances smoothly on
    /// every peer without sending a value each frame.
    /// </summary>
    public class GameState : NetworkBehaviour
    {
        [SerializeField] GameSettings m_Settings;
        [SerializeField] ProductCatalog m_Catalog;

        readonly NetworkVariable<double> m_AnchorDays = new NetworkVariable<double>();
        readonly NetworkVariable<double> m_AnchorServerTime = new NetworkVariable<double>();
        readonly NetworkVariable<bool> m_Stopped = new NetworkVariable<bool>();
        readonly NetworkVariable<int> m_Cash = new NetworkVariable<int>();
        readonly NetworkVariable<int> m_Clean = new NetworkVariable<int>();
        readonly NetworkVariable<int> m_ProgrammeSeed = new NetworkVariable<int>();

        public static GameState Instance { get; private set; }

        public GameSettings Settings => m_Settings;
        public ProductCatalog Catalog => m_Catalog;
        /// <summary>Dirty cash: what deals earn, and what black-market people take.</summary>
        public int Cash => m_Cash.Value;
        /// <summary>Clean NutriPay money: what legal shops, property, licences and the Ministry take.</summary>
        public int Clean => m_Clean.Value;
        public int Total => m_Cash.Value + m_Clean.Value;
        /// <summary>Drawn when the host starts: the order of the Ministry's films this game.</summary>
        public int ProgrammeSeed => m_ProgrammeSeed.Value;
        public float CashSurcharge => m_Settings != null ? m_Settings.CashSurcharge : 0.5f;
        /// <summary>The most the crew can pay at a legal shop: clean money, and cash after the surcharge.</summary>
        public int LegalPower => MoneyRules.LegalPower(Clean, Cash, CashSurcharge);
        /// <summary>What the crew can spend on something legal (true) or black-market (false).</summary>
        public int PowerFor(bool legal) => legal ? LegalPower : Cash;
        public event Action<int, int> CashChanged;
        public event Action<int, int> CleanChanged;

        /// <summary>Game time in days since Day 1, 00:00.</summary>
        public double Now
        {
            get
            {
                if (!IsSpawned || NetworkManager == null)
                    return m_Settings != null ? m_Settings.StartGameTime : 0;
                if (m_Stopped.Value)
                    return m_AnchorDays.Value;
                var elapsed = NetworkManager.ServerTime.Time - m_AnchorServerTime.Value;
                return m_AnchorDays.Value + Math.Max(0, elapsed) / SecondsPerDay;
            }
        }

        public int Day => GameClock.DayNumber(Now);

        double SecondsPerDay => m_Settings != null ? Math.Max(1f, m_Settings.RealSecondsPerGameDay) : 1200;

        void Awake() => Instance = this;

        public override void OnNetworkSpawn()
        {
            Instance = this;
            m_Cash.OnValueChanged += OnCashChanged;
            m_Clean.OnValueChanged += OnCleanChanged;
            if (IsServer)
            {
                m_Stopped.Value = false;
                m_AnchorDays.Value = m_Settings != null ? m_Settings.StartGameTime : 7.0 / 24.0;
                m_AnchorServerTime.Value = NetworkManager.ServerTime.Time;
                m_ProgrammeSeed.Value = UnityEngine.Random.Range(1, int.MaxValue);
                m_Cash.Value = m_Settings != null ? m_Settings.StartingCash : 100;
                m_Clean.Value = m_Settings != null ? m_Settings.StartingClean : 0;
            }
        }

        public override void OnNetworkDespawn()
        {
            m_Cash.OnValueChanged -= OnCashChanged;
            m_Clean.OnValueChanged -= OnCleanChanged;
        }

        public override void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            base.OnDestroy();
        }

        void OnCashChanged(int previous, int current) => CashChanged?.Invoke(previous, current);
        void OnCleanChanged(int previous, int current) => CleanChanged?.Invoke(previous, current);

        /// <summary>Server only. Takes dirty cash from the team (black-market prices); false (and no change) when there isn't enough.</summary>
        public bool TrySpend(int amount)
        {
            if (!IsServer || amount < 0 || amount > m_Cash.Value)
                return false;
            m_Cash.Value -= amount;
            return true;
        }

        /// <summary>Server only. Adds dirty cash.</summary>
        public void AddCash(int amount)
        {
            if (IsServer && amount > 0)
                m_Cash.Value += amount;
        }

        /// <summary>Server only. Adds clean NutriPay money.</summary>
        public void AddClean(int amount)
        {
            if (IsServer && amount > 0)
                m_Clean.Value += amount;
        }

        /// <summary>Server only. Pays a legal price: clean money first, the rest in cash at the surcharge. False (and no change) when
        /// the crew can't cover it. <paramref name="payment"/> says how much cash went, so the caller can add the heat.</summary>
        public bool TrySpendLegal(int amount, out LegalPayment payment)
        {
            payment = default;
            if (!IsServer || !MoneyRules.TryLegal(amount, m_Clean.Value, m_Cash.Value, CashSurcharge, out payment))
                return false;
            if (payment.Clean > 0)
                m_Clean.Value -= payment.Clean;
            if (payment.Dirty > 0)
                m_Cash.Value -= payment.Dirty;
            return true;
        }

        public float CashRefusedHeat => m_Settings != null ? m_Settings.CashRefusedHeat : 50f;

        /// <summary>Whether a legal shopkeeper will take cash from this player at all (not with the cops on their back).</summary>
        public bool TakesCashFrom(Law.PlayerHeat player) => player == null || MoneyRules.TakesCash(player.Heat, CashRefusedHeat);

        /// <summary>What this player can spend at a legal shop: all of it, or only the NutriPay money when the shopkeeper won't take their cash.</summary>
        public int LegalPowerFor(Law.PlayerHeat player) => MoneyRules.LegalPower(Clean, Cash, CashSurcharge, TakesCashFrom(player));

        /// <summary>Server only. A legal price paid for by one player: as <see cref="TrySpendLegal(int, out LegalPayment)"/>, but the
        /// shopkeeper refuses cash from a player with too much heat, and any cash taken adds a little heat (the shop has to report it).</summary>
        public LegalPayResult TrySpendLegal(int amount, ulong payer)
        {
            if (!IsServer || !MoneyRules.TryLegal(amount, m_Clean.Value, m_Cash.Value, CashSurcharge, out var payment))
                return LegalPayResult.NotEnough;
            var player = Law.HeatDirector.FindPlayer(payer);
            if (payment.UsedCash && !TakesCashFrom(player))
                return LegalPayResult.CashRefused;
            TrySpendLegal(amount, out payment);
            if (payment.UsedCash)
            {
                var heat = Law.HeatDirector.Instance;
                if (heat != null && player != null)
                    heat.ServerAddHeat(player, MoneyRules.CashHeat(payment.Dirty, m_Settings != null ? m_Settings.CashPaymentHeat : 3f));
            }
            return LegalPayResult.Ok;
        }

        /// <summary>Server only. A fine: the Ministry takes clean money first, then cash, never more than there is. Returns what it took.</summary>
        public int PayOfficial(int amount)
        {
            if (!IsServer)
                return 0;
            var payment = MoneyRules.Official(amount, m_Clean.Value, m_Cash.Value);
            m_Clean.Value -= payment.Clean;
            m_Cash.Value -= payment.Dirty;
            return payment.Clean + payment.Dirty;
        }

        /// <summary>Server only. Bail and other official fees that must be paid in full; false (and no change) when there isn't enough.</summary>
        public bool TryPayOfficial(int amount)
        {
            if (!IsServer || amount < 0 || amount > Total)
                return false;
            PayOfficial(amount);
            return true;
        }

        /// <summary>Server only. Takes dirty cash without paying for anything (a raid seizing it, a machine loading it). Returns what it took.</summary>
        public int TakeCash(int amount)
        {
            if (!IsServer || amount <= 0)
                return 0;
            var taken = Math.Min(amount, m_Cash.Value);
            m_Cash.Value -= taken;
            return taken;
        }

        /// <summary>Server only. Sets the clock and the team's money from a saved game.</summary>
        public void ServerLoad(double gameTime, int cash, int clean = 0)
        {
            if (!IsServer)
                return;
            m_Stopped.Value = false;
            m_AnchorDays.Value = gameTime;
            m_AnchorServerTime.Value = NetworkManager.ServerTime.Time;
            m_Cash.Value = Math.Max(0, cash);
            m_Clean.Value = Math.Max(0, clean);
        }

        /// <summary>Server only. The clock stands still (true), or goes on from where it stood (false). Players keep moving:
        /// only what goes by the game's time waits (orders, stock, the sun).</summary>
        public void ServerStopClock(bool stopped)
        {
            if (!IsServer || stopped == m_Stopped.Value)
                return;
            m_AnchorDays.Value = Now;
            m_AnchorServerTime.Value = NetworkManager.ServerTime.Time;
            m_Stopped.Value = stopped;
        }

        /// <summary>Server only. Jumps the clock forward (debug and later: sleeping).</summary>
        public void AdvanceTime(double days)
        {
            if (!IsServer || days <= 0)
                return;
            m_AnchorDays.Value = Now + days;
            m_AnchorServerTime.Value = NetworkManager.ServerTime.Time;
        }
    }

    /// <summary>Formatting for the game clock (pure, testable).</summary>
    public static class GameClock
    {
        public static int DayNumber(double gameTime) => (int)Math.Floor(gameTime) + 1;

        static readonly string[] s_Weekdays = { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" };

        /// <summary>0 for Monday. Day 1 (the calendar day 0) is a Monday.</summary>
        public static int WeekdayIndex(int calendarDay) => (calendarDay % 7 + 7) % 7;
        public static string Weekday(int calendarDay) => s_Weekdays[WeekdayIndex(calendarDay)];

        public static string Format(double gameTime)
        {
            var day = DayNumber(gameTime);
            // A hair of tolerance, so 07:00 exactly (as a double) never shows as 06:59.
            var minutes = Math.Min(24 * 60 - 1, (int)Math.Floor((gameTime - Math.Floor(gameTime)) * 24 * 60 + 1e-6));
            return $"Day {day}  {minutes / 60:00}:{minutes % 60:00}";
        }
    }
}
