using ProteinUnderground.Interaction;
using UnityEngine;

namespace ProteinUnderground.Base
{
    /// <summary>
    /// A flat-pack box from the Bolt &amp; Brick catalogue, left at the door (0.1.17). Built on every machine from the synced
    /// state (<see cref="FurnitureDirector"/>). E opens it into move mode: carry the piece in and put it up where it fits.
    /// </summary>
    public class DeliveryBox : MonoBehaviour, IInteractable
    {
        public Furniture Furniture;

        public bool CanInteract => Furniture != null && FurnitureDirector.Instance != null && !FurnitureMover.Active;

        public string InteractionText => Furniture != null
            ? $"Flat-pack box: {Furniture.DisplayName.ToLowerInvariant()}. Carry it in and put it up"
            : string.Empty;

        public void Interact() => FurnitureMover.Begin(Furniture);
    }
}
