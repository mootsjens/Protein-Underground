using ProteinUnderground.Economy;
using Unity.Netcode;
using UnityEngine;

namespace ProteinUnderground.Bench
{
    /// <summary>
    /// The garage bench shelf (0.1.10): a shared <see cref="InventoryContainer"/> under the workbench that holds empty
    /// packaging only (silken tofu, rinsed oat-milk cartons and kale bags since 0.1.12). The garage workbench packs with the packaging stored
    /// here, not with what is in the packer's backpack, so the bench is only usable once someone has stocked it.
    /// The host writes the slots (moves, packing); clients send requests through the container.
    /// </summary>
    [RequireComponent(typeof(InventoryContainer))]
    public class BenchShelf : NetworkBehaviour
    {
        [SerializeField] BenchShelfSettings m_Settings;

        InventoryContainer m_Container;

        public static BenchShelf Instance { get; private set; }

        public BenchShelfSettings Settings => m_Settings;
        public InventoryContainer Container => m_Container != null ? m_Container : m_Container = GetComponent<InventoryContainer>();

        void Awake() => Instance = this;

        public override void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
            base.OnDestroy();
        }
    }
}
