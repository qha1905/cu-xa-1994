using HorrorGame.Interaction;
using HorrorGame.Player;
using UnityEngine;

namespace HorrorGame.Puzzles
{
    /// <summary>
    /// Helper interactable placed on each wooden puppet around the altar tray to rotate it 90 degrees per [E] press.
    /// </summary>
    public sealed class AltarPuppetInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private AltarRitualPuzzle ownerPuzzle;
        [SerializeField] private int puppetIndex;

        public string GetInteractionPrompt()
        {
            return ownerPuzzle != null ? ownerPuzzle.GetPuppetPrompt(puppetIndex) : string.Empty;
        }

        public void Interact(FirstPersonController player)
        {
            if (ownerPuzzle != null)
            {
                ownerPuzzle.RotatePuppetFromWorld(puppetIndex);
            }
        }
    }
}
