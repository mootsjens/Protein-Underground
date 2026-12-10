using UnityEngine;

namespace ProteinUnderground.Player
{
    /// <summary>
    /// Spawn points near the player's garage, one per player slot. Only the host reads these
    /// to decide where each player starts.
    /// </summary>
    public class PlayerSpawnPoints : MonoBehaviour
    {
        [SerializeField] Transform[] m_Points = new Transform[0];

        static PlayerSpawnPoints s_Instance;

        void OnEnable() => s_Instance = this;

        void OnDisable()
        {
            if (s_Instance == this)
                s_Instance = null;
        }

        public void SetPoints(Transform[] points) => m_Points = points;

        public static bool TryGet(int slot, out Vector3 position, out float yaw)
        {
            var instance = s_Instance != null ? s_Instance : FindAnyObjectByType<PlayerSpawnPoints>();
            if (instance == null || instance.m_Points.Length == 0)
            {
                position = new Vector3(slot * 1.5f, 0.1f, 0f);
                yaw = 0f;
                return false;
            }

            var point = instance.m_Points[Mathf.Abs(slot) % instance.m_Points.Length];
            position = point.position;
            yaw = point.eulerAngles.y;
            return true;
        }
    }
}
