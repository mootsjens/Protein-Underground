namespace ProteinUnderground.Interaction
{
    /// <summary>
    /// An interactable that still works with a Ministry crate in your arms (doors, shelves, another crate). Everything else waits
    /// until the crate is on the ground.
    /// </summary>
    public interface IUsableWithFullHands : IInteractable { }
}
