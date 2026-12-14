namespace HorrorGame.Core
{
    public readonly struct PlayerModeChangedEvent
    {
        public readonly PlayerMode PreviousMode;
        public readonly PlayerMode CurrentMode;

        public PlayerModeChangedEvent(PlayerMode previousMode, PlayerMode currentMode)
        {
            PreviousMode = previousMode;
            CurrentMode = currentMode;
        }
    }

    public readonly struct StaminaChangedEvent
    {
        public readonly float CurrentStamina;
        public readonly float MaxStamina;
        public readonly float Normalized;
        public readonly bool IsExhausted;

        public StaminaChangedEvent(float currentStamina, float maxStamina, bool isExhausted)
        {
            CurrentStamina = currentStamina;
            MaxStamina = maxStamina;
            Normalized = maxStamina > 0f ? currentStamina / maxStamina : 0f;
            IsExhausted = isExhausted;
        }
    }

    public readonly struct FlashlightChangedEvent
    {
        public readonly bool IsOn;
        public readonly float BatteryPercent;
        public readonly bool IsLowBattery;
        public readonly bool IsFlickering;

        public FlashlightChangedEvent(bool isOn, float batteryPercent, bool isLowBattery, bool isFlickering)
        {
            IsOn = isOn;
            BatteryPercent = batteryPercent;
            IsLowBattery = isLowBattery;
            IsFlickering = isFlickering;
        }
    }

    public readonly struct ToastNotificationEvent
    {
        public readonly string Message;
        public readonly float DurationSeconds;

        public ToastNotificationEvent(string message, float durationSeconds = 2.5f)
        {
            Message = message;
            DurationSeconds = durationSeconds;
        }
    }

    public readonly struct ObjectiveUpdatedEvent
    {
        public readonly string ObjectiveText;
        public readonly int WitnessCount;
        public readonly int WitnessTotal;

        public ObjectiveUpdatedEvent(string objectiveText, int witnessCount, int witnessTotal)
        {
            ObjectiveText = objectiveText;
            WitnessCount = witnessCount;
            WitnessTotal = witnessTotal;
        }
    }

    public readonly struct SaveCompletedEvent
    {
        public readonly string SlotName;
        public readonly bool Success;

        public SaveCompletedEvent(string slotName, bool success)
        {
            SlotName = slotName;
            Success = success;
        }
    }

    public readonly struct LoadCompletedEvent
    {
        public readonly string SlotName;
        public readonly bool Success;

        public LoadCompletedEvent(string slotName, bool success)
        {
            SlotName = slotName;
            Success = success;
        }
    }

    public readonly struct PuzzleSolvedEvent
    {
        public readonly string PuzzleId;

        public PuzzleSolvedEvent(string puzzleId)
        {
            PuzzleId = puzzleId ?? string.Empty;
        }
    }
}
