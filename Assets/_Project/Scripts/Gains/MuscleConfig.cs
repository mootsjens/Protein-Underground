using UnityEngine;

namespace ProteinUnderground.Gains
{
    /// <summary>Holds the muscle tuning in the scene, so the player prefab can find it on every peer.</summary>
    public class MuscleConfig : MonoBehaviour
    {
        [SerializeField] MuscleSettings m_Settings;

        static MuscleConfig s_Instance;

        public static MuscleSettings Settings => s_Instance != null ? s_Instance.m_Settings : null;

        void Awake() => s_Instance = this;

        void OnDestroy()
        {
            if (s_Instance == this)
                s_Instance = null;
        }
    }
}
