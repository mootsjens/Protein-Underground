using System.Collections.Generic;
using UnityEngine;

namespace ProteinUnderground.Base
{
    /// <summary>
    /// A piece of furniture in your place (0.1.16): the workbench, the fridge. Hold E on it to pick it up and put it somewhere
    /// else (<see cref="FurnitureMover"/>); the host checks the spot and syncs the new pose to everyone
    /// (<see cref="FurnitureDirector"/>). Everything under this object (packing spots, the bench shelf, labels) moves with it.
    /// </summary>
    public class Furniture : MonoBehaviour
    {
        static readonly List<Furniture> s_All = new List<Furniture>();

        [Tooltip("Stable id, saved with the pose.")]
        [SerializeField] int m_Id;
        [SerializeField] string m_DisplayName = "Furniture";
        [SerializeField] bool m_Movable = true;
        [Tooltip("The floor it covers, in this object's space (x right, y forward). Set by the setup.")]
        [SerializeField] Footprint m_Footprint = new Footprint(Vector2.zero, Vector2.one);
        [Tooltip("How tall it is, for the overlap test.")]
        [SerializeField] float m_Height = 1f;
        [Tooltip("Catalogue entry (index into the progress settings' upgrades) that must be bought first, or -1. Until it's " +
                 "bought the piece is hidden; once bought it waits in a flat-pack box at the door until someone puts it up.")]
        [SerializeField] int m_RequiresUpgrade = -1;
        [Tooltip("Where it stood in the garage before 0.1.17 (x, z, yaw): older saves with progress get it back there.")]
        [SerializeField] bool m_HasLegacyPose;
        [SerializeField] Vector3 m_LegacyPose;

        [Tooltip("Only goes in this place (a property area's name, like \"Garage\"), or anywhere when empty (0.1.23).")]
        [SerializeField] string m_OnlyIn = string.Empty;

        public int Id => m_Id;
        public string OnlyIn => m_OnlyIn;
        public string DisplayName => m_DisplayName;
        public bool Movable => m_Movable;
        public Footprint Footprint => m_Footprint;
        public float Height => m_Height;
        public int RequiresUpgrade => m_RequiresUpgrade;
        public bool HasLegacyPose => m_HasLegacyPose;
        /// <summary>x, z and yaw in the garage before 0.1.17.</summary>
        public Vector3 LegacyPose => m_LegacyPose;
        public Vector2 GroundPosition => new Vector2(transform.position.x, transform.position.z);
        public float Yaw => transform.eulerAngles.y;

        public static IReadOnlyList<Furniture> All => s_All;

        public static Furniture Find(int id)
        {
            foreach (var f in s_All)
                if (f != null && f.m_Id == id)
                    return f;
            return null;
        }

        void Awake()
        {
            if (!s_All.Contains(this))
                s_All.Add(this);
        }

        void OnDestroy() => s_All.Remove(this);

        /// <summary>For a piece built at runtime (the chemist's lab table): what the setup would have filled in.</summary>
        public void Configure(int id, string displayName, Footprint footprint, float height, int requiresUpgrade, string onlyIn = "")
        {
            m_Id = id;
            m_DisplayName = displayName;
            m_Movable = true;
            m_Footprint = footprint;
            m_Height = height;
            m_RequiresUpgrade = requiresUpgrade;
            m_OnlyIn = onlyIn ?? string.Empty;
        }

        /// <summary>Shows or hides the piece (its children), for furniture that's not bought or still in its box.</summary>
        public void SetShown(bool shown)
        {
            foreach (Transform child in transform)
            {
                if (child.gameObject.activeSelf != shown)
                    child.gameObject.SetActive(shown);
            }
            var obstacle = GetComponent<UnityEngine.AI.NavMeshObstacle>();
            if (obstacle != null && obstacle.enabled != shown)
                obstacle.enabled = shown;
        }

        /// <summary>Puts it at this ground position and yaw (its height stays).</summary>
        public void SetPose(float x, float z, float yaw)
        {
            transform.SetPositionAndRotation(new Vector3(x, transform.position.y, z), Quaternion.Euler(0f, yaw, 0f));
        }

        /// <summary>Whether someone is using it right now (packing at one of its spots, or blending).</summary>
        public bool InUse
        {
            get
            {
                if (Powder.BlendDirector.Instance != null && Powder.BlendDirector.Instance.User.HasValue
                    && GetComponentInChildren<Powder.BlenderStation>(true) != null)
                    return true;
                var director = Law.DisguiseDirector.Instance;
                if (director == null)
                    return false;
                foreach (var bench in GetComponentsInChildren<Law.PackingBench>(true))
                {
                    if (director.SpotOwner(bench.Spot).HasValue)
                        return true;
                }
                return false;
            }
        }
    }
}
