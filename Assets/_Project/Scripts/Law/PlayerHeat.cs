using System;
using System.Collections.Generic;
using ProteinUnderground.Player;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Law
{
    /// <summary>
    /// One player's standing with the law, on the player prefab: personal heat, whether they are being
    /// searched and whether they are in jail. The host writes every value (through <see cref="HeatDirector"/>);
    /// the owner moves itself when the host asks (movement is owner-authoritative).
    /// </summary>
    public partial class PlayerHeat : NetworkBehaviour
    {
        static readonly List<PlayerHeat> s_All = new List<PlayerHeat>();

        readonly NetworkVariable<float> m_Heat = new NetworkVariable<float>();
        readonly NetworkVariable<bool> m_Jailed = new NetworkVariable<bool>();
        readonly NetworkVariable<double> m_ReleaseAt = new NetworkVariable<double>();
        readonly NetworkVariable<int> m_JailLine = new NetworkVariable<int>();
        readonly NetworkVariable<bool> m_Searched = new NetworkVariable<bool>();
        readonly NetworkVariable<Vector3> m_SearcherPosition = new NetworkVariable<Vector3>();
        readonly NetworkVariable<double> m_SearchStartedAt = new NetworkVariable<double>();
        readonly NetworkVariable<int> m_SearchLine = new NetworkVariable<int>();
        readonly NetworkVariable<SearchKind> m_SearchKind = new NetworkVariable<SearchKind>();

        PlayerIdentity m_Identity;
        bool m_GestureNoticed;

        // Keep looking during the animation, but only dispatch once per gesture.
        internal void ServerCheckGesture()
        {
            if (!m_Identity) m_Identity = GetComponent<PlayerIdentity>();
            if (!m_Identity || m_Identity.Pose != FlexPose.FlipOff)
            {
                m_GestureNoticed = false;
                return;
            }
            if (m_GestureNoticed || IsBusy) return;
            if (Days.DayDirector.Instance && Days.DayDirector.Instance.IsSafe(transform.position)) return;
            m_GestureNoticed = OfficerNpc.ServerNoticeGesture(this);
        }

        public static IReadOnlyList<PlayerHeat> All => s_All;
        public static PlayerHeat Local { get; private set; }

        public float Heat => m_Heat.Value;
        public bool IsJailed => m_Jailed.Value;
        public double ReleaseAt => m_ReleaseAt.Value;
        public int JailLine => m_JailLine.Value;
        public bool IsSearched => m_Searched.Value;
        public Vector3 SearcherPosition => m_SearcherPosition.Value;
        /// <summary>Server time (real seconds) the current search started.</summary>
        public double SearchStartedAt => m_SearchStartedAt.Value;
        public int SearchLine => m_SearchLine.Value;
        public SearchKind SearchKind => m_SearchKind.Value;
        public bool IsBusy => m_Jailed.Value || m_Searched.Value;

        public string DisplayName
        {
            get
            {
                if (m_Identity == null)
                    m_Identity = GetComponent<PlayerIdentity>();
                var name = m_Identity != null ? m_Identity.DisplayName.Value.ToString() : string.Empty;
                return string.IsNullOrWhiteSpace(name) ? $"Player {OwnerClientId + 1}" : name;
            }
        }

        /// <summary>Raised on every peer when any player's heat, search or jail state changes.</summary>
        public static event Action Changed;

        /// <summary>Host only: a player object is about to go (they left, or the session is ending).</summary>
        public static event Action<PlayerHeat> ServerDespawning;

        public override void OnNetworkSpawn()
        {
            if (!s_All.Contains(this))
                s_All.Add(this);
            if (IsOwner)
                Local = this;
            m_Heat.OnValueChanged += OnFloatChanged;
            m_Jailed.OnValueChanged += OnBoolChanged;
            m_Searched.OnValueChanged += OnBoolChanged;
            m_Hideout.OnValueChanged += OnHideoutChanged;
            Changed?.Invoke();
        }

        public override void OnNetworkDespawn()
        {
            // Before anything is torn down, so the host can still read their backpack and position (autosave).
            if (IsServer)
                ServerDespawning?.Invoke(this);
            s_All.Remove(this);
            if (Local == this)
            {
                Local = null;
                FirstPersonController.SearchLocked = false;
            }
            m_Heat.OnValueChanged -= OnFloatChanged;
            m_Jailed.OnValueChanged -= OnBoolChanged;
            m_Searched.OnValueChanged -= OnBoolChanged;
            m_Hideout.OnValueChanged -= OnHideoutChanged;
            Changed?.Invoke();
        }

        void OnFloatChanged(float previous, float current) => Changed?.Invoke();

        void OnBoolChanged(bool previous, bool current)
        {
            if (IsOwner)
                FirstPersonController.SearchLocked = m_Searched.Value;
            Changed?.Invoke();
        }

        void Update()
        {
            // While searched, the owner's camera keeps facing the officer.
            if (IsOwner && m_Searched.Value && FirstPersonController.Local != null)
                FirstPersonController.Local.FaceTowards(m_SearcherPosition.Value + Vector3.up * 1.6f, 6f * Time.deltaTime);
        }

        // ---------------------------------------------------------------- host writes

        public void ServerSetHeat(float heat)
        {
            if (IsServer)
                m_Heat.Value = HeatRules.Clamp(heat);
        }

        public void ServerStartSearch(Vector3 officerPosition, SearchKind kind, int line)
        {
            if (!IsServer)
                return;
            ServerHide(HideRules.Nowhere); // out you come
            m_SearcherPosition.Value = officerPosition;
            m_SearchKind.Value = kind;
            m_SearchLine.Value = line;
            m_SearchStartedAt.Value = NetworkManager.ServerTime.Time;
            m_Searched.Value = true;
        }

        public void ServerEndSearch()
        {
            if (IsServer)
                m_Searched.Value = false;
        }

        public void ServerJail(double releaseAt, int line)
        {
            if (!IsServer)
                return;
            ServerHide(HideRules.Nowhere);
            m_ReleaseAt.Value = releaseAt;
            m_JailLine.Value = line;
            m_Jailed.Value = true;
        }

        public void ServerRelease()
        {
            if (IsServer)
                m_Jailed.Value = false;
        }

        /// <summary>Host asks the owner to move (owner-authoritative movement).</summary>
        [Rpc(SendTo.Owner)]
        public void TeleportRpc(Vector3 position, float yaw)
        {
            if (FirstPersonController.Local != null && FirstPersonController.Local.NetworkObject == NetworkObject)
                FirstPersonController.Local.TeleportTo(position, yaw);
        }
    }
}
