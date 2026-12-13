using System;
using HorrorGame.Core;
using HorrorGame.Inventory;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// Pure C# coordinator for opening a Note in PlayerMode.ReadingNote, archiving a copy in CollectedNotes,
    /// and restoring the previous PlayerMode on close.
    /// </summary>
    public sealed class NoteReadLogic
    {
        private readonly PlayerModeStateMachine _modeMachine;
        private readonly InventoryModel _inventory;
        private readonly EventBus _eventBus;

        public bool IsReading => _modeMachine.CurrentMode == PlayerMode.ReadingNote;

        public NoteReadLogic(PlayerModeStateMachine modeMachine, InventoryModel inventory, EventBus eventBus)
        {
            _modeMachine = modeMachine ?? throw new ArgumentNullException(nameof(modeMachine));
            _inventory = inventory;
            _eventBus = eventBus;
        }

        public bool TryOpenNote(string noteId, string title, string content)
        {
            if (string.IsNullOrWhiteSpace(noteId))
            {
                return false;
            }

            if (!_modeMachine.TrySetMode(PlayerMode.ReadingNote))
            {
                return false;
            }

            _inventory?.TryCollectNote(noteId);
            _eventBus?.Publish(new NoteOpenRequestedEvent(noteId, title ?? string.Empty, content ?? string.Empty));
            return true;
        }

        public bool TryCloseNote()
        {
            if (_modeMachine.CurrentMode != PlayerMode.ReadingNote)
            {
                return false;
            }

            return _modeMachine.ReturnToPreviousMode();
        }
    }
}
