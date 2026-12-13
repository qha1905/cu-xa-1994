using HorrorGame.Core;
using HorrorGame.Inventory;
using HorrorGame.Player;
using UnityEngine;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// World Note adapter that enters PlayerMode.ReadingNote, saves a copy into CollectedNotes,
    /// plays the optional open sound, and publishes NoteOpenRequestedEvent for NoteUI.
    /// </summary>
    public sealed class NoteInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private NoteData noteData;
        [SerializeField] private string promptOverride;

        public string GetInteractionPrompt()
        {
            if (!string.IsNullOrWhiteSpace(promptOverride))
            {
                return promptOverride;
            }

            return noteData != null
                ? "[E] Đọc " + noteData.Title
                : "[E] Đọc tài liệu";
        }

        public void Interact(FirstPersonController player)
        {
            if (noteData == null || GameManager.Instance == null || GameManager.Instance.ModeStateMachine == null)
            {
                return;
            }

            InventoryModel inventoryModel = null;
            if (player != null && player.InventoryManager != null)
            {
                player.InventoryManager.RegisterNoteData(noteData);
                inventoryModel = player.InventoryManager.Model;
            }

            var reader = new NoteReadLogic(
                GameManager.Instance.ModeStateMachine,
                inventoryModel,
                GameManager.Instance.Events);

            if (reader.TryOpenNote(noteData.NoteId, noteData.Title, noteData.Content))
            {
                if (AudioManager.Instance != null && noteData.OpenSfx != null)
                {
                    AudioManager.Instance.PlaySfx2D(noteData.OpenSfx);
                }
            }
        }
    }
}
