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
        public bool WallMounted { get; internal set; }
        public string OnlyIn => m_OnlyIn;
        public bool Reinforced => m_Id == 1 && Progress.ProgressDirector.Has(Progress.UpgradeEffect.ReinforcedBench);
        public string DisplayName => Reinforced ? "Reinforced workbench" : m_DisplayName;
        public bool Movable => m_Movable;
        public Footprint Footprint => m_Footprint;
        public float Height => m_Height;
        public int RequiresUpgrade => m_RequiresUpgrade >= 0 ? m_RequiresUpgrade : HideoutRules.StarterUpgrade(m_Id);
        public bool Available => RequiresUpgrade < 0 || (FurnitureDirector.Instance != null
            && FurnitureDirector.Owned(RequiresUpgrade) && FurnitureDirector.Instance.IsPlaced(Id));
        internal Vector2 DefaultPosition => m_HasMoved ? new Vector2(m_DefaultPosition.x,m_DefaultPosition.z) : GroundPosition;
        internal float DefaultYaw => m_HasMoved ? m_DefaultRotation.eulerAngles.y : Yaw;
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

        Vector3 m_DefaultPosition;
        Quaternion m_DefaultRotation;
        bool m_HasMoved;

        void Awake()
        {
            if (!s_All.Contains(this))
                s_All.Add(this);
        }

        Transform m_Frame;
        List<Object> m_FrameAssets;

        void OnDestroy()
        {
            s_All.Remove(this);
            ReleaseFrame();
        }

        void ReleaseFrame()
        {
            if (m_Frame) Destroy(m_Frame.gameObject);
            if (m_FrameAssets == null) return;
            foreach (var asset in m_FrameAssets) Destroy(asset);
            m_FrameAssets = null;
            m_Frame = null;
        }

        void FitFrame()
        {
            if (!Reinforced)
            {
                if (m_Frame) ReleaseFrame();
                return;
            }
            if (m_Frame) return;
            m_FrameAssets = new List<Object>();
            var art = new World.FarmMesh(transform, m_FrameAssets);
            const int steel = 0x294654, trim = 0xe6ad48;
            for (int side = -1; side <= 1; side += 2)
            {
                art.Box(new(side*.438f,.95f,0),new(.032f,.084f,1.79f),steel,.006f);
                art.Box(new(side*.452f,.966f,0),new(.009f,.012f,1.74f),trim,.002f);
                art.Box(new(0,.95f,side*.88f),new(.9f,.084f,.032f),steel,.006f);
                for (int end = -1; end <= 1; end += 2)
                {
                    float x = side*.413f, z = end*.85f;
                    art.Box(new(x,.47f,z),new(.08f,.92f,.09f),steel,.008f);
                    art.Box(new(x,.032f,z),new(.082f,.064f,.092f),0x182933,.006f);
                    art.Box(new(x,.080f,z),new(.082f,.018f,.092f),trim,.003f);
                    art.Box(new(side*.453f,.936f,z),new(.012f,.024f,.024f),0xbacdd2,.004f);
                }
            }
            m_Frame = art.Batch("Reinforced steel frame");
            art.Finish();
        }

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

        /// <summary>What <see cref="SetShown"/> was last told, for a model that is built later.</summary>
        public bool Shown { get; private set; } = true;

        /// <summary>Shows or hides the piece (its children), for furniture that's not bought or still in its box.</summary>
        public void SetShown(bool shown)
        {
            Shown = shown;
            if (m_Id == 1) FitFrame();
            // The fridge and loose board have their interaction colliders on the network root.
            foreach (var hit in GetComponents<Collider>()) hit.enabled = shown;
            foreach (Transform child in transform)
            {
                // The workbench shelf must stay spawned so its inventory can be saved and synced.
                if (child.TryGetComponent<Bench.BenchShelf>(out _))
                {
                    foreach (var hit in child.GetComponents<Collider>()) hit.enabled = shown;
                    continue;
                }
                if (child.gameObject.activeSelf != shown)
                    child.gameObject.SetActive(shown);
            }
            var obstacle = GetComponent<UnityEngine.AI.NavMeshObstacle>();
            if (obstacle != null && obstacle.enabled != shown)
                obstacle.enabled = shown;
        }

        /// <summary>Only mounted decorations move vertically.</summary>
        public void SetPose(float x, float z, float yaw, float mountY = 0f)
        {
            // Runtime-built pieces may still be positioned after Awake.
            if (!m_HasMoved)
            {
                m_DefaultPosition = transform.position;
                m_DefaultRotation = transform.rotation;
                m_HasMoved = true;
            }
            transform.SetPositionAndRotation(new Vector3(x, WallMounted ? mountY : transform.position.y, z), Quaternion.Euler(0f, yaw, 0f));
        }

        internal void RestoreDefault()
        {
            if (!m_HasMoved) return;
            transform.SetPositionAndRotation(m_DefaultPosition, m_DefaultRotation);
            m_HasMoved = false;
        }

        /// <summary>Whether someone is using it right now (packing at one of its spots, or blending).</summary>
        public bool InUse
        {
            get
            {
                if (Raids.RaidDirector.IsSearching && Available)
                    foreach (var storage in GetComponentsInChildren<Economy.InventoryContainer>(true))
                        if (Raids.RaidDirector.Blocks(storage)) return true;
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
