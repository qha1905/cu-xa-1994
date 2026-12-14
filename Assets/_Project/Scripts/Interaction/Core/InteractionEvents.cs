namespace HorrorGame.Interaction
{
    public readonly struct InteractionPromptChangedEvent
    {
        public readonly bool HasTarget;
        public readonly string PromptText;

        public InteractionPromptChangedEvent(bool hasTarget, string promptText)
        {
            HasTarget = hasTarget;
            PromptText = promptText ?? string.Empty;
        }
    }

    public readonly struct InspectionStateChangedEvent
    {
        public readonly bool IsInspecting;
        public readonly string DisplayName;
        public readonly string Description;
        public readonly bool CanPickUp;

        public InspectionStateChangedEvent(bool isInspecting, string displayName, string description, bool canPickUp = false)
        {
            IsInspecting = isInspecting;
            DisplayName = displayName ?? string.Empty;
            Description = description ?? string.Empty;
            CanPickUp = canPickUp;
        }
    }
}
