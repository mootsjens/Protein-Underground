namespace ProteinUnderground.Interaction
{
    /// <summary>
    /// An interactable with a second thing to do: Q on the keyboard, Y / north button on a gamepad.
    /// Like <see cref="IInteractable.Interact"/>, <see cref="InteractSecond"/> runs on the local client only.
    /// </summary>
    public interface ISecondInteractable : IInteractable
    {
        bool CanInteractSecond { get; }

        string SecondInteractionText { get; }

        void InteractSecond();
    }
}
