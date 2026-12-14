using System;

namespace HorrorGame.Core
{
    /// <summary>
    /// Single source of truth for the active PlayerMode and derived cursor/timeScale rules.
    /// </summary>
    public sealed class PlayerModeStateMachine
    {
        private readonly EventBus _eventBus;
        private PlayerMode _returnMode = PlayerMode.Exploring;

        public PlayerMode CurrentMode { get; private set; } = PlayerMode.Exploring;
        public bool CanExplore => CurrentMode == PlayerMode.Exploring;
        public bool ShouldLockCursor => CurrentMode == PlayerMode.Exploring || CurrentMode == PlayerMode.Hiding;
        public bool ShouldHideCursor => CurrentMode == PlayerMode.Exploring || CurrentMode == PlayerMode.Hiding;
        public float TargetTimeScale => CurrentMode == PlayerMode.Paused ? 0f : 1f;

        public PlayerModeStateMachine(EventBus eventBus)
        {
            _eventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
        }

        public bool TrySetMode(PlayerMode targetMode)
        {
            if (CurrentMode == targetMode)
            {
                return false;
            }

            if (!IsValidTransition(CurrentMode, targetMode))
            {
                return false;
            }

            PlayerMode previous = CurrentMode;
            if (targetMode == PlayerMode.ReadingNote || targetMode == PlayerMode.InspectingItem)
            {
                _returnMode = previous;
            }
            else if (targetMode == PlayerMode.Exploring)
            {
                _returnMode = PlayerMode.Exploring;
            }

            CurrentMode = targetMode;
            _eventBus.Publish(new PlayerModeChangedEvent(previous, CurrentMode));
            return true;
        }

        public bool ReturnToPreviousMode()
        {
            if (CurrentMode == PlayerMode.Exploring)
            {
                return false;
            }

            PlayerMode target = (CurrentMode == PlayerMode.ReadingNote || CurrentMode == PlayerMode.InspectingItem)
                ? _returnMode
                : PlayerMode.Exploring;

            return TrySetMode(target);
        }

        public bool TogglePause()
        {
            if (CurrentMode == PlayerMode.Exploring || CurrentMode == PlayerMode.Hiding)
            {
                _returnMode = CurrentMode;
                return TrySetMode(PlayerMode.Paused);
            }

            if (CurrentMode == PlayerMode.Paused)
            {
                return TrySetMode(_returnMode == PlayerMode.Hiding ? PlayerMode.Hiding : PlayerMode.Exploring);
            }

            return false;
        }

        public void ResetToExploring()
        {
            if (CurrentMode == PlayerMode.Exploring)
            {
                _returnMode = PlayerMode.Exploring;
                return;
            }

            PlayerMode previous = CurrentMode;
            _returnMode = PlayerMode.Exploring;
            CurrentMode = PlayerMode.Exploring;
            _eventBus.Publish(new PlayerModeChangedEvent(previous, CurrentMode));
        }

        private bool IsValidTransition(PlayerMode from, PlayerMode to)
        {
            switch (from)
            {
                case PlayerMode.Exploring:
                    return true;
                case PlayerMode.Hiding:
                    return to == PlayerMode.Exploring
                        || to == PlayerMode.Paused;
                case PlayerMode.Paused:
                    return to == PlayerMode.Exploring
                        || to == PlayerMode.Hiding
                        || to == PlayerMode.ReadingNote
                        || to == PlayerMode.InspectingItem;
                case PlayerMode.ViewingInventory:
                    return to == PlayerMode.Exploring
                        || to == PlayerMode.ReadingNote
                        || to == PlayerMode.InspectingItem;
                case PlayerMode.ReadingNote:
                case PlayerMode.InspectingItem:
                    return to == _returnMode || to == PlayerMode.Exploring;
                case PlayerMode.SolvingPuzzle:
                    return to == PlayerMode.Exploring;
                default:
                    return false;
            }
        }
    }
}
