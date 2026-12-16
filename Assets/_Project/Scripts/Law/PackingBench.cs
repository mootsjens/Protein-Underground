using ProteinUnderground.Economy;
using ProteinUnderground.Interaction;
using UnityEngine;

namespace ProteinUnderground.Law
{
    /// <summary>
    /// One packing spot on the garage workbench. Using it asks the host for the spot; when it agrees, the
    /// local <see cref="UI.PackingSession"/> opens the packing view. When someone else is packing here, everyone
    /// else sees a little cardboard box hopping on the bench (local presentation from the synced spot owner).
    /// </summary>
    public class PackingBench : MonoBehaviour, IInteractable
    {
        [SerializeField] int m_Spot;
        [Tooltip("Shown and animated while another player packs here.")]
        [SerializeField] Transform m_BusyMarker;
        [Tooltip("Only usable once the crew buys the extra packing spot on the upgrade board.")]
        [SerializeField] bool m_NeedsUpgrade;
        [Tooltip("Hidden until the spot is unlocked (the table top, the label).")]
        [SerializeField] GameObject[] m_UnlockedVisuals = new GameObject[0];
        [Tooltip("A spot on the garage workbench: packs with the empty packaging stored on the bench shelf (0.1.10), not the backpack's.")]
        [SerializeField] bool m_UsesBenchShelf;

        public int Spot => m_Spot;
        public bool UsesBenchShelf => m_UsesBenchShelf;

        /// <summary>
        /// Usable: on furniture you buy (the folding packing table, 0.1.17) once it's bought and put up; otherwise once the
        /// upgrade it needs (if any) is bought.
        /// </summary>
        public bool Unlocked
        {
            get
            {
                if (!m_FurnitureLooked)
                {
                    m_FurnitureLooked = true;
                    m_Furniture = GetComponentInParent<Base.Furniture>(true);
                }
                if (m_Furniture != null && m_Furniture.RequiresUpgrade >= 0)
                    return Base.FurnitureDirector.Instance != null && Base.FurnitureDirector.Owned(m_Furniture.RequiresUpgrade)
                        && Base.FurnitureDirector.Instance.IsPlaced(m_Furniture.Id);
                return !m_NeedsUpgrade || Progress.ProgressDirector.Has(Progress.UpgradeEffect.PackingSpot);
            }
        }

        Base.Furniture m_Furniture;
        bool m_FurnitureLooked;

        public bool CanInteract => Unlocked && DisguiseDirector.Instance != null && DisguiseDirector.Instance.IsSpawned
                                   && InventoryContainer.LocalBackpack != null && !UI.PackingSession.IsPacking;

        public string InteractionText
        {
            get
            {
                var director = DisguiseDirector.Instance;
                var state = GameState.Instance;
                var backpack = InventoryContainer.LocalBackpack;
                if (director == null || state == null || backpack == null)
                    return string.Empty;
                var owner = director.SpotOwner(m_Spot);
                if (owner.HasValue)
                    return "Someone is packing here";
                var slots = backpack.Snapshot();
                var covers = director.CoverProducts(state.Catalog);
                var wrappers = director.WrapperProducts(state.Catalog);
                var wrapperSlots = director.WrapperSlots(m_Spot);
                var storeWrappers = director.StoreWrapperProducts(state.Catalog);
                var next = DisguiseRules.NextWrappable(slots, covers, wrappers, state.Now, wrapperSlots, storeWrappers);
                if (next >= 0)
                {
                    var product = state.Catalog.Get(slots[next].ProductIndex);
                    var coverIndex = DisguiseRules.CoverFor(slots[next].ProductIndex, covers);
                    var cover = director.GetCover(coverIndex);
                    var store = DisguiseRules.UsesStorePackaging(wrapperSlots ?? slots, coverIndex, storeWrappers) && cover?.StoreWrapper != null
                        ? $" (+{director.StorePackBonus})"
                        : string.Empty;
                    var fee = director.PackFeePerStack;
                    var licence = fee > 0 ? $" (licence ${fee} a unit)" : string.Empty;
                    return $"Pack {product?.SaleNameInText} into {cover?.PluralName}{store}{licence}";
                }
                for (var i = 0; i < slots.Length; i++)
                {
                    if (DisguiseRules.CheckWrap(slots, i, covers, wrappers, state.Now, out _, wrapperSlots, storeWrappers) == DisguiseRules.WrapCheck.NeedWrappers)
                        return wrapperSlots != null
                            ? "Packing bench: no packaging on the shelf"
                            : "Packing bench: no packaging";
                }
                return "Packing bench: nothing to pack";
            }
        }

        public void Interact()
        {
            var tooAngry = Gains.PlayerMuscle.LocalDelicateBlock();
            if (tooAngry != null)
            {
                UI.PhoneController.Toast("Too angry", tooAngry, true);
                return;
            }
            UI.PackingSession.Begin(m_Spot);
        }

        void Update()
        {
            if (m_NeedsUpgrade)
            {
                var unlocked = Unlocked;
                foreach (var visual in m_UnlockedVisuals)
                {
                    if (visual != null && visual.activeSelf != unlocked)
                        visual.SetActive(unlocked);
                }
            }
            if (m_BusyMarker == null)
                return;
            var director = DisguiseDirector.Instance;
            var owner = director != null && director.IsSpawned ? director.SpotOwner(m_Spot) : null;
            var mine = owner.HasValue && Unity.Netcode.NetworkManager.Singleton != null && owner.Value == Unity.Netcode.NetworkManager.Singleton.LocalClientId;
            var busy = owner.HasValue && !mine;
            if (m_BusyMarker.gameObject.activeSelf != busy)
                m_BusyMarker.gameObject.SetActive(busy);
            if (!busy)
                return;
            // A box being taped up: hop, turn and squash a little.
            var t = Time.time;
            m_BusyMarker.localPosition = new Vector3(0f, 0.12f + Mathf.Abs(Mathf.Sin(t * 5f)) * 0.08f, 0f);
            m_BusyMarker.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 2f) * 40f, Mathf.Sin(t * 7f) * 6f);
        }
    }
}
