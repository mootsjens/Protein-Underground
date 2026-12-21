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

        public void Interact() => OpenRequested?.Invoke(Container);
    }
}
