namespace ProteinUnderground.Interaction
{
    /// <summary>
    /// Something the local player can look at and use with the interact button.
    /// <see cref="Interact"/> runs on the local client only (for example to open a panel);
    /// anything that changes the game goes to the host as a request.
    /// </summary>
    public interface IInteractable
    {
        /// <summary>Verb and name for the prompt, for example "Talk to Granny Edda".</summary>
        string InteractionText { get; }

        bool CanInteract { get; }

        void Interact();
    }
}
