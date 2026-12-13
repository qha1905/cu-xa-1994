namespace HorrorGame.Player
{
    public enum CrouchInputMode
    {
        Toggle = 0,
        Hold = 1
    }

    public sealed class PlayerLocomotionConfig
    {
        public float WalkSpeed { get; set; } = 3.5f;
        public float SprintSpeed { get; set; } = 6.0f;
        public float CrouchSpeed { get; set; } = 1.8f;

        public float MaxStamina { get; set; } = 100f;
        public float StaminaDrainPerSecond { get; set; } = 25f;
        public float StaminaRegenPerSecond { get; set; } = 20f;
        public float StaminaRegenDelaySeconds { get; set; } = 1.0f;
        public float ExhaustedRecoveryNormalized { get; set; } = 0.2f;

        public CrouchInputMode CrouchMode { get; set; } = CrouchInputMode.Toggle;
        public float StandingHeight { get; set; } = 1.8f;
        public float CrouchingHeight { get; set; } = 1.0f;
        public float StandingCameraY { get; set; } = 1.6f;
        public float CrouchingCameraY { get; set; } = 0.9f;
        public float CrouchTransitionSpeed { get; set; } = 8.0f;

        public float MouseSensitivity { get; set; } = 0.15f;
        public float MinPitch { get; set; } = -85f;
        public float MaxPitch { get; set; } = 85f;
    }
}
