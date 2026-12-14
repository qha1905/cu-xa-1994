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

    public readonly struct SubtitleRequestedEvent
    {
        public readonly string Speaker;
        public readonly string Text;
        public readonly float DurationSeconds;
        public readonly bool Interrupt;

        public SubtitleRequestedEvent(string speaker, string text, float durationSeconds = 3.5f, bool interrupt = false)
        {
            Speaker = speaker ?? string.Empty;
            Text = text ?? string.Empty;
            DurationSeconds = durationSeconds;
            Interrupt = interrupt;
        }
    }

    public readonly struct RotaryPhoneRingingEvent
    {
        public readonly string PhoneId;
        public readonly int CallIndex;

        public RotaryPhoneRingingEvent(string phoneId, int callIndex)
        {
            PhoneId = phoneId ?? string.Empty;
            CallIndex = callIndex;
        }
    }

    public readonly struct PlayerHidingChangedEvent
    {
        public readonly bool IsHiding;
        public readonly string HidingSpotId;

        public PlayerHidingChangedEvent(bool isHiding, string hidingSpotId)
        {
            IsHiding = isHiding;
            HidingSpotId = hidingSpotId ?? string.Empty;
        }
    }

    public readonly struct PlayerBreathChangedEvent
    {
        public readonly float NormalizedBreath;
        public readonly bool IsHoldingBreath;
        public readonly bool IsGasping;

        public PlayerBreathChangedEvent(float normalizedBreath, bool isHoldingBreath, bool isGasping)
        {
            NormalizedBreath = normalizedBreath;
            IsHoldingBreath = isHoldingBreath;
            IsGasping = isGasping;
        }
    }

    public enum StalkerState
    {
        Dormant = 0,
        Patrol = 1,
        Investigate = 2,
        Chase = 3,
        Cooldown = 4
    }

    public readonly struct StalkerStateChangedEvent
    {
        public readonly StalkerState PreviousState;
        public readonly StalkerState CurrentState;

        public StalkerStateChangedEvent(StalkerState previousState, StalkerState currentState)
        {
            PreviousState = previousState;
            CurrentState = currentState;
        }
    }

    public readonly struct PlayerCaughtByStalkerEvent
    {
        public readonly string StalkerId;

        public PlayerCaughtByStalkerEvent(string stalkerId)
        {
            StalkerId = stalkerId ?? string.Empty;
        }
    }

    public readonly struct LanternReleasedEvent
    {
    }
}
