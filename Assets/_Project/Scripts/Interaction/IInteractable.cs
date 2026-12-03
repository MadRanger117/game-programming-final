namespace ZombieEscape
{
    /// <summary>Anything the player can focus with the interaction raycast and use with E.</summary>
    public interface IInteractable
    {
        string Prompt { get; }
        bool CanInteract { get; }
        void Interact(PlayerInteractor who);
    }

    /// <summary>
    /// Dials, knobs, wheels and tuners: E turns one way, the right mouse button the other.
    /// When Repeat is true, holding the button keeps adjusting (used by the radio tuner).
    /// </summary>
    public interface IAdjustable : IInteractable
    {
        void Adjust(int direction);
        bool Repeat { get; }
    }
}
