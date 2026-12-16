using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Progress
{
    /// <summary>Shows a white coat of spilled whey on a dusty player (local presentation of the host's dust list).</summary>
    public class PlayerDust : NetworkBehaviour
    {
        [SerializeField] GameObject m_Coat;

        float m_NextCheck;

        public override void OnNetworkSpawn()
        {
            if (m_Coat != null && IsOwner)
            {
                // Players do not see their own body, only its shadow; the same goes for the coat.
                foreach (var coatRenderer in m_Coat.GetComponentsInChildren<Renderer>(true))
                    coatRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            }
        }

        void Update()
        {
            if (m_Coat == null || !IsSpawned || Time.unscaledTime < m_NextCheck)
                return;
            m_NextCheck = Time.unscaledTime + 0.25f;
            var dusty = ProgressDirector.IsDusty(OwnerClientId);
            if (m_Coat.activeSelf != dusty)
                m_Coat.SetActive(dusty);
        }
    }
}
