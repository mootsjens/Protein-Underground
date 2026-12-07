using System;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Economy
{
    /// <summary>
    /// Host-owned shared game state: the game clock and the team's dirty cash.
    /// The clock is synced as an anchor (game time at a server time) so it advances smoothly on
    /// every peer without sending a value each frame.
    /// </summary>
    public class GameState : NetworkBehaviour
    {
        [SerializeField] GameSettings m_Settings;
        [SerializeField] ProductCatalog m_Catalog;

        readonly NetworkVariable<double> m_AnchorDays = new NetworkVariable<double>();
        readonly NetworkVariable<double> m_AnchorServerTime = new NetworkVariable<double>();
        readonly NetworkVariable<int> m_Cash = new NetworkVariable<int>();

        public static GameState Instance { get; private set; }

        public GameSettings Settings => m_Settings;
        public ProductCatalog Catalog => m_Catalog;
        public int Cash => m_Cash.Value;
        public event Action<int, int> CashChanged;

        /// <summary>Game time in days since Day 1, 00:00.</summary>
        public double Now
        {
            get
            {
                if (!IsSpawned || NetworkManager == null)
                    return m_Settings != null ? m_Settings.StartGameTime : 0;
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
            if (IsServer)
            {
                m_AnchorDays.Value = m_Settings != null ? m_Settings.StartGameTime : 7.0 / 24.0;
                m_AnchorServerTime.Value = NetworkManager.ServerTime.Time;
                m_Cash.Value = m_Settings != null ? m_Settings.StartingCash : 100;
            }
        }

        public override void OnNetworkDespawn() => m_Cash.OnValueChanged -= OnCashChanged;

        public override void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            base.OnDestroy();
        }

        void OnCashChanged(int previous, int current) => CashChanged?.Invoke(previous, current);

        /// <summary>Server only. Takes money from the team; false (and no change) when there isn't enough.</summary>
        public bool TrySpend(int amount)
        {
            if (!IsServer || amount < 0 || amount > m_Cash.Value)
                return false;
            m_Cash.Value -= amount;
            return true;
        }

        /// <summary>Server only.</summary>
        public void AddCash(int amount)
        {
            if (IsServer && amount > 0)
                m_Cash.Value += amount;
        }

        /// <summary>Server only. Sets the clock and the team's cash from a saved game.</summary>
        public void ServerLoad(double gameTime, int cash)
        {
            if (!IsServer)
                return;
            m_AnchorDays.Value = gameTime;
            m_AnchorServerTime.Value = NetworkManager.ServerTime.Time;
            m_Cash.Value = Math.Max(0, cash);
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

        public static string Format(double gameTime)
        {
            var day = DayNumber(gameTime);
            // A hair of tolerance, so 07:00 exactly (as a double) never shows as 06:59.
            var minutes = Math.Min(24 * 60 - 1, (int)Math.Floor((gameTime - Math.Floor(gameTime)) * 24 * 60 + 1e-6));
            return $"Day {day}  {minutes / 60:00}:{minutes % 60:00}";
        }
    }
}
