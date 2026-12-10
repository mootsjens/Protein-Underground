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

        public int Id => m_Id;
        public string DisplayName => m_DisplayName;
        public bool Movable => m_Movable;
        public Footprint Footprint => m_Footprint;
        public float Height => m_Height;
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

        void OnEnable() => s_All.Add(this);

        void OnDisable() => s_All.Remove(this);

        /// <summary>Puts it at this ground position and yaw (its height stays).</summary>
        public void SetPose(float x, float z, float yaw)
        {
            transform.SetPositionAndRotation(new Vector3(x, transform.position.y, z), Quaternion.Euler(0f, yaw, 0f));
        }

        /// <summary>Whether someone is using it right now (packing at one of its spots).</summary>
        public bool InUse
        {
            get
            {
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
