using System;
using HorrorGame.Core;

namespace HorrorGame.Player
{
    public readonly struct LocomotionStepResult
    {
        public readonly float LocalMoveVelocityX;
        public readonly float LocalMoveVelocityZ;
        public readonly float Yaw;
        public readonly float Pitch;
        public readonly float CurrentHeight;
        public readonly float CurrentCameraY;
        public readonly bool IsCrouching;
        public readonly bool IsSprinting;
        public readonly bool IsMoving;
        public readonly float PlanarSpeed;
        public readonly float TargetMoveSpeed;

        public LocomotionStepResult(
            float localMoveVelocityX,
            float localMoveVelocityZ,
            float yaw,
            float pitch,
            float currentHeight,
            float currentCameraY,
            bool isCrouching,
            bool isSprinting,
            bool isMoving,
            float planarSpeed,
            float targetMoveSpeed)
        {
            LocalMoveVelocityX = localMoveVelocityX;
            LocalMoveVelocityZ = localMoveVelocityZ;
            Yaw = yaw;
            Pitch = pitch;
            CurrentHeight = currentHeight;
            CurrentCameraY = currentCameraY;
            IsCrouching = isCrouching;
            IsSprinting = isSprinting;
            IsMoving = isMoving;
            PlanarSpeed = planarSpeed;
            TargetMoveSpeed = targetMoveSpeed;
        }
    }

    /// <summary>
    /// Pure C# first-person locomotion logic: look rotation, normalized movement, sprint stamina,
    /// crouch toggle/hold, and continuous ceiling-block protection.
    /// </summary>
    public sealed class PlayerLocomotionLogic
    {
        private const float HeightTolerance = 0.001f;

        private readonly PlayerLocomotionConfig _config;
        private bool _wantsCrouch;

        public StaminaModel Stamina { get; }
        public float Yaw { get; private set; }
        public float Pitch { get; private set; }
        public bool IsCrouching { get; private set; }
        public float CurrentHeight { get; private set; }
        public float CurrentCameraY { get; private set; }
        public bool NeedsCeilingCheck => IsCrouching || CurrentHeight < _config.StandingHeight - HeightTolerance;
        public float MouseSensitivity { get; set; }
        public CrouchInputMode CrouchMode { get; set; }

        public PlayerLocomotionLogic(PlayerLocomotionConfig config = null, EventBus eventBus = null)
        {
            _config = config ?? new PlayerLocomotionConfig();
            MouseSensitivity = _config.MouseSensitivity;
            CrouchMode = _config.CrouchMode;
            CurrentHeight = _config.StandingHeight;
            CurrentCameraY = _config.StandingCameraY;
            Stamina = new StaminaModel(
                _config.MaxStamina,
                _config.StaminaDrainPerSecond,
                _config.StaminaRegenPerSecond,
                _config.StaminaRegenDelaySeconds,
                _config.ExhaustedRecoveryNormalized,
                eventBus);
        }

        public LocomotionStepResult Tick(
            IPlayerInput input,
            float deltaTime,
            PlayerMode currentMode,
            bool isCeilingBlocked)
        {
            if (currentMode != PlayerMode.Exploring || input == null)
            {
                return new LocomotionStepResult(
                    0f,
                    0f,
                    Yaw,
                    Pitch,
                    CurrentHeight,
                    CurrentCameraY,
                    IsCrouching,
                    false,
                    false,
                    0f,
                    _config.WalkSpeed);
            }

            // Look rotation
            Yaw += input.LookX * MouseSensitivity;
            Pitch = CoreMath.Clamp(Pitch - input.LookY * MouseSensitivity, _config.MinPitch, _config.MaxPitch);

            // Crouch intent
            if (CrouchMode == CrouchInputMode.Toggle)
            {
                if (input.CrouchPressedThisFrame)
                {
                    _wantsCrouch = !_wantsCrouch;
                }
            }
            else
            {
                _wantsCrouch = input.CrouchHeld;
            }

            // Enforce ceiling block both while crouched and during partial stand-up transitions
            bool belowStandingHeight = CurrentHeight < _config.StandingHeight - HeightTolerance;
            if (_wantsCrouch)
            {
                IsCrouching = true;
            }
            else
            {
                IsCrouching = (IsCrouching || belowStandingHeight) && isCeilingBlocked;
            }

            // Smooth height & camera Y interpolation
            float targetHeight = IsCrouching ? _config.CrouchingHeight : _config.StandingHeight;
            float targetCameraY = IsCrouching ? _config.CrouchingCameraY : _config.StandingCameraY;
            float maxDeltaHeight = _config.CrouchTransitionSpeed * Math.Max(0f, deltaTime);
            CurrentHeight = CoreMath.MoveTowards(CurrentHeight, targetHeight, maxDeltaHeight);
            CurrentCameraY = CoreMath.MoveTowards(CurrentCameraY, targetCameraY, maxDeltaHeight);

            // Normalized planar movement input
            float moveX = input.MoveX;
            float moveZ = input.MoveY;
            float inputSqrMag = moveX * moveX + moveZ * moveZ;
            bool isMoving = inputSqrMag > 0.0001f;
            if (inputSqrMag > 1f)
            {
                float invMag = 1f / (float)Math.Sqrt(inputSqrMag);
                moveX *= invMag;
                moveZ *= invMag;
            }

            // Sprint & stamina
            bool wantsToSprint = input.SprintHeld && isMoving && !IsCrouching;
            Stamina.Tick(deltaTime, wantsToSprint);

            float speed = IsCrouching
                ? _config.CrouchSpeed
                : (Stamina.IsSprinting ? _config.SprintSpeed : _config.WalkSpeed);

            float velX = moveX * speed;
            float velZ = moveZ * speed;
            float planarSpeed = (float)Math.Sqrt(velX * velX + velZ * velZ);

            return new LocomotionStepResult(
                velX,
                velZ,
                Yaw,
                Pitch,
                CurrentHeight,
                CurrentCameraY,
                IsCrouching,
                Stamina.IsSprinting,
                isMoving,
                planarSpeed,
                speed);
        }

        public void SetOrientation(float yaw, float pitch)
        {
            Yaw = yaw;
            Pitch = CoreMath.Clamp(pitch, _config.MinPitch, _config.MaxPitch);
        }

        public void SetCrouchImmediate(bool crouching)
        {
            _wantsCrouch = crouching;
            IsCrouching = crouching;
            CurrentHeight = crouching ? _config.CrouchingHeight : _config.StandingHeight;
            CurrentCameraY = crouching ? _config.CrouchingCameraY : _config.StandingCameraY;
        }
    }
}
