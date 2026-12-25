using System;
using ProteinUnderground.Economy;
using ProteinUnderground.Law;
using ProteinUnderground.World;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Regime
{
    /// <summary>
    /// Crew posters, on the regime: which billboards the crew has pasted over (a bit each, synced), and on the host when the
    /// Ministry's painters come to cover each one. The rules are in <see cref="PosterRules"/>; the billboards themselves are
    /// <see cref="PropagandaDisplay"/>s, numbered the same way on every machine.
    /// </summary>
    public partial class RegimeDirector
    {
        const float k_PasteReach = 4.5f;
        const float k_PosterTickSeconds = 2f;

        readonly NetworkVariable<int> m_CrewPosters = new NetworkVariable<int>();

        // Host only: game time each poster gets painted over (index = billboard).
        double[] m_PaintAt;
        double m_LastPosterTick = double.NaN;
        float m_NextPosterTick;

        /// <summary>Raised on the client that tried to paste, with the answer and the billboard.</summary>
        public static event Action<PasteResult, int> PasteAnswered;

        /// <summary>Whether this billboard (see <see cref="PropagandaDisplay.Billboards"/>) carries a crew poster.</summary>
        public static bool IsCrewPoster(int billboard) =>
            Instance != null && Instance.IsSpawned && PosterRules.IsCrew(Instance.m_CrewPosters.Value, billboard);

        /// <summary>Crew posters up right now.</summary>
        public static int CrewPosterCount => Instance != null && Instance.IsSpawned ? PosterRules.Count(Instance.m_CrewPosters.Value) : 0;

        /// <summary>Multiplies how loyal passers-by are to the regime: posters make the street think twice about reporting you.</summary>
        public static float PosterLoyaltyFactor =>
            Instance != null ? PosterRules.LoyaltyFactor(CrewPosterCount, Instance.m_Settings) : 1f;

        /// <summary>The same with everything that softens the street up: crew posters, and strawberry shake from the fountain.</summary>
        public static float StreetLoyaltyFactor => PosterLoyaltyFactor * Progress.ProgressDirector.Factor(Progress.UpgradeEffect.ShakeFountain);

        public void RequestPaste(int billboard) => PasteRpc(billboard);

        [Rpc(SendTo.Server)]
        void PasteRpc(int billboard, RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            PasteAnswerRpc(ServerPaste(sender, billboard), billboard, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams)]
        void PasteAnswerRpc(PasteResult result, int billboard, RpcParams rpcParams) => PasteAnswered?.Invoke(result, billboard);

        PasteResult ServerPaste(ulong sender, int billboard)
        {
            var state = GameState.Instance;
            if (m_Settings == null || state == null || !NetworkManager.ConnectedClients.TryGetValue(sender, out var client) || client.PlayerObject == null)
                return PasteResult.NoSuchBillboard;
            var heat = client.PlayerObject.GetComponentInChildren<PlayerHeat>();
            if (heat != null && heat.IsBusy)
                return PasteResult.Busy;
            var boards = PropagandaDisplay.Billboards;
            var position = client.PlayerObject.transform.position;
            var distance = billboard >= 0 && billboard < boards.Count ? boards[billboard].DistanceTo(position) : float.MaxValue;
            var result = PosterRules.CanPaste(m_CrewPosters.Value, billboard, boards.Count, distance, k_PasteReach, state.Cash, m_Settings);
            if (result != PasteResult.Ok)
                return result;
            if (!state.TrySpend(m_Settings.PosterCost))
                return PasteResult.NotEnoughMoney;

            m_CrewPosters.Value = PosterRules.With(m_CrewPosters.Value, billboard, true);
            var district = HeatDirector.Instance != null ? HeatDirector.Instance.DistrictHeat : 0f;
            m_PaintAt[billboard] = state.Now + PosterRules.PaintHours(UnityEngine.Random.value, district, m_Settings) / 24.0;
            Progress.ProgressDirector.Instance?.ServerAddReputation(m_Settings.PasteReputation);
            ServerResistanceAct(RepealTask.Posters);
            Sales.SalesDirector.ServerMarkAct(sender, Sales.IllegalAct.Pasting);
            if (HeatDirector.Instance != null && heat != null)
                HeatDirector.Instance.ServerAddHeat(heat, m_Settings.PasteHeat);
            // Pasting a poster in front of an officer is the fastest way to meet him.
            foreach (var officer in OfficerNpc.All)
            {
                if (officer != null && officer.IsOnDuty && officer.CanSee(position + Vector3.up * 1.2f))
                    officer.ServerAddSuspicion(sender, 1f);
            }
            Debug.Log($"[Regime] Crew poster up on {boards[billboard].PlaceName} ({CrewPosterCount} up).");
            return PasteResult.Ok;
        }

        void Update()
        {
            if (!IsServer || !IsSpawned || m_Settings == null || GameState.Instance == null || !GameState.Instance.IsSpawned)
                return;
            if (Time.unscaledTime < m_NextPosterTick)
                return;
            m_NextPosterTick = Time.unscaledTime + k_PosterTickSeconds;
            ServerTickPosters(GameState.Instance.Now);
        }

        void ServerTickPosters(double now)
        {
            var mask = m_CrewPosters.Value;
            var hours = double.IsNaN(m_LastPosterTick) || now < m_LastPosterTick ? 0 : Math.Min(12, (now - m_LastPosterTick) * 24.0);
            m_LastPosterTick = now;
            if (mask == 0)
                return;
            if (hours > 0 && HeatDirector.Instance != null)
                HeatDirector.Instance.ServerAddDistrictHeat(PosterRules.HeatPerHour(PosterRules.Count(mask), m_Settings) * (float)hours);

            var boards = PropagandaDisplay.Billboards;
            for (var i = 0; i < PosterRules.MaxPosters; i++)
            {
                if (!PosterRules.IsCrew(mask, i) || now < m_PaintAt[i])
                    continue;
                mask = PosterRules.With(mask, i, false);
                var place = i < boards.Count ? boards[i].PlaceName : "a billboard";
                PaintedOverRpc(PosterRules.PaintedOverText(i, place, m_Settings));
            }
            m_CrewPosters.Value = mask;
        }

        /// <summary>The painters' text on every phone.</summary>
        [Rpc(SendTo.Everyone)]
        void PaintedOverRpc(string text)
        {
            var now = GameState.Instance != null ? GameState.Instance.Now : 0.0;
            UI.PhoneController.PushLocalText("Ministry Painting Dept.", text, now);
        }

        // ---------------------------------------------------------------- saving (version 19)

        void ServerCapturePosters(Days.SaveData data)
        {
            data.CrewPosters = m_CrewPosters.Value;
            data.PosterPaintAt.Clear();
            data.PosterPaintAt.AddRange(m_PaintAt);
        }

        void ServerLoadPosters(Days.SaveData data)
        {
            var mask = data.CrewPosters;
            Array.Clear(m_PaintAt, 0, m_PaintAt.Length);
            for (var i = 0; i < m_PaintAt.Length; i++)
            {
                if (data.PosterPaintAt != null && i < data.PosterPaintAt.Count)
                    m_PaintAt[i] = data.PosterPaintAt[i];
                else
                    mask = PosterRules.With(mask, i, false); // no time saved for it: the painters already came
            }
            m_CrewPosters.Value = mask;
            m_LastPosterTick = double.NaN;
        }
    }
}
