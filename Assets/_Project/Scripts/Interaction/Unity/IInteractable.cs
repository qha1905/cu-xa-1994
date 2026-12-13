using HorrorGame.Player;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// Contract for any world Interactable targeted by the player crosshair in PlayerMode.Exploring.
    /// </summary>
    public interface IInteractable
    {
        string GetInteractionPrompt();
        void Interact(FirstPersonController player);
    }
}
