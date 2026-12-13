using System;
using HorrorGame.Core;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// Tracks the active Interactable prompt only in Exploring mode and publishes EventBus updates on change.
    /// </summary>
    public sealed class InteractionTargetTracker
    {
        private readonly EventBus _eventBus;

        public bool HasTarget { get; private set; }
        public string CurrentPrompt { get; private set; } = string.Empty;

        public InteractionTargetTracker(EventBus eventBus)
        {
            _eventBus = eventBus;
        }

        public void UpdateTarget(PlayerMode currentMode, bool hasTarget, string promptText)
        {
            bool effectiveHasTarget = currentMode == PlayerMode.Exploring && hasTarget;
            string effectivePrompt = effectiveHasTarget ? (promptText ?? string.Empty) : string.Empty;

            if (effectiveHasTarget == HasTarget && string.Equals(effectivePrompt, CurrentPrompt, StringComparison.Ordinal))
            {
                return;
            }

            HasTarget = effectiveHasTarget;
            CurrentPrompt = effectivePrompt;
            _eventBus?.Publish(new InteractionPromptChangedEvent(HasTarget, CurrentPrompt));
        }

        public void Clear()
        {
            if (!HasTarget && CurrentPrompt.Length == 0)
            {
                return;
            }

            HasTarget = false;
            CurrentPrompt = string.Empty;
            _eventBus?.Publish(new InteractionPromptChangedEvent(false, string.Empty));
        }
    }
}
