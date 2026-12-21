using System;
using ProteinUnderground.Interaction;
using UnityEngine;

namespace ProteinUnderground.Economy
{
    /// <summary>Opens a shared container (the garage fridge) in the transfer panel.</summary>
    [RequireComponent(typeof(InventoryContainer))]
    public class StorageInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] string m_Verb = "Open";

        InventoryContainer m_Container;

        public static event Action<InventoryContainer> OpenRequested;

        public string InteractionText => $"{m_Verb} {Container.DisplayName}";
        public bool CanInteract => Container.IsSpawned && Container.Installed && InventoryContainer.LocalBackpack != null;

        InventoryContainer Container => m_Container != null ? m_Container : m_Container = GetComponent<InventoryContainer>();

        /// <summary>Opens a container that isn't a thing in the room: a dealer's bag.</summary>
        public static void Open(InventoryContainer container) => OpenRequested?.Invoke(container);

        public void Interact() => OpenRequested?.Invoke(Container);
    }
}
