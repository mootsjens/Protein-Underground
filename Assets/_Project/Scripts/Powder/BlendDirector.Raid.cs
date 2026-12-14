using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Powder
{
    /// <summary>The blender in a raid (0.1.30): every batch leaves it dirty, and a dirty or running blender is evidence. Wiping it is quick.</summary>
    public partial class BlendDirector
    {
        readonly NetworkVariable<bool> m_Dirty = new NetworkVariable<bool>();

        /// <summary>There's white powder all over it.</summary>
        public bool IsDirty => m_Dirty.Value;
        /// <summary>Something an officer would point at: somebody is at it, it's running, or it's dirty.</summary>
        public bool IsEvidence => m_Dirty.Value || m_Motor.Value || m_User.Value != k_Free;
        public bool IsIn(int place) => m_Station != null && m_Station.Usable && Raids.RaidDirector.InPlace(m_Station.transform.position, place);
        public Vector3 StationPosition => m_Station != null ? m_Station.transform.position : Vector3.zero;

        public void RequestWipe() => WipeRpc();

        [Rpc(SendTo.Server)]
        void WipeRpc(RpcParams rpcParams = default)
        {
            var sender = rpcParams.Receive.SenderClientId;
            if (!m_Dirty.Value || m_User.Value != k_Free || Raids.RaidDirector.IsSearching || !AtBlender(sender))
                return;
            m_Dirty.Value = false;
            WipedRpc();
        }

        [Rpc(SendTo.Everyone)]
        void WipedRpc() => Audio.GameAudio.Instance?.PlayAt(Audio.SoundId.Glug, StationPosition);

        public void ServerSetDirty(bool dirty)
        {
            if (IsServer)
                m_Dirty.Value = dirty;
        }

        /// <summary>Host: the squad is in. Stops whoever is blending; true when the blender gives the crew away (they leave it clean).</summary>
        public bool ServerSeizeBlender(int place)
        {
            if (!IsServer || !IsIn(place) || !IsEvidence)
                return false;
            if (m_User.Value != k_Free)
                ServerEnd();
            m_Dirty.Value = false;
            return true;
        }
    }
}
