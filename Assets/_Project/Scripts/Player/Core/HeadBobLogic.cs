using System;
using HorrorGame.Core;

namespace HorrorGame.Player
{
    public sealed class HeadBobConfig
    {
        public float WalkFrequency { get; set; } = 10.0f;
        public float WalkAmplitudeY { get; set; } = 0.045f;
        public float WalkAmplitudeX { get; set; } = 0.025f;

        public float SprintFrequency { get; set; } = 14.5f;
        public float SprintAmplitudeY { get; set; } = 0.075f;
        public float SprintAmplitudeX { get; set; } = 0.04f;

        public float CrouchFrequency { get; set; } = 6.5f;
        public float CrouchAmplitudeY { get; set; } = 0.025f;
        public float CrouchAmplitudeX { get; set; } = 0.015f;

        public float ResetSpeed { get; set; } = 8.0f;
    }

    public readonly struct HeadBobStepResult
    {
        public readonly float HorizontalOffset;
        public readonly float VerticalOffset;
        public readonly bool StepTriggered;
        public readonly FootstepSurface Surface;

        public HeadBobStepResult(float horizontalOffset, float verticalOffset, bool stepTriggered, FootstepSurface surface)
        {
            HorizontalOffset = horizontalOffset;
            VerticalOffset = verticalOffset;
            StepTriggered = stepTriggered;
            Surface = surface;
        }
    }

    /// <summary>
    /// Pure C# head-bob oscillator that adapts to walk/sprint/crouch and triggers footsteps at the bottom of each stride.
    /// </summary>
    public sealed class HeadBobLogic
    {
        private const float TwoPi = (float)(Math.PI * 2.0);
        private const float StepPhaseThreshold = (float)(Math.PI * 1.5);

        private readonly HeadBobConfig _config;
        private readonly EventBus _eventBus;

        private float _phase;
        private float _currentX;
        private float _currentY;
        private bool _stepFiredInCycle;

        public HeadBobLogic(HeadBobConfig config = null, EventBus eventBus = null)
        {
            _config = config ?? new HeadBobConfig();
            _eventBus = eventBus;
        }

        public HeadBobStepResult Tick(
            float deltaTime,
            bool isMoving,
            bool isGrounded,
            bool isSprinting,
            bool isCrouching,
            PlayerMode currentMode,
            FootstepSurface surface)
        {
            if (deltaTime <= 0f)
            {
                return new HeadBobStepResult(_currentX, _currentY, false, surface);
            }

            if (currentMode != PlayerMode.Exploring || !isMoving || !isGrounded)
            {
                float maxDelta = _config.ResetSpeed * deltaTime;
                _currentX = MoveTowards(_currentX, 0f, maxDelta);
                _currentY = MoveTowards(_currentY, 0f, maxDelta);
                _phase = 0f;
                _stepFiredInCycle = false;
                return new HeadBobStepResult(_currentX, _currentY, false, surface);
            }

            float frequency;
            float ampY;
            float ampX;

            if (isCrouching)
            {
                frequency = _config.CrouchFrequency;
                ampY = _config.CrouchAmplitudeY;
                ampX = _config.CrouchAmplitudeX;
            }
            else if (isSprinting)
            {
                frequency = _config.SprintFrequency;
                ampY = _config.SprintAmplitudeY;
                ampX = _config.SprintAmplitudeX;
            }
            else
            {
                frequency = _config.WalkFrequency;
                ampY = _config.WalkAmplitudeY;
                ampX = _config.WalkAmplitudeX;
            }

            _phase += deltaTime * frequency;

            bool stepTriggered = false;
            while (_phase >= TwoPi)
            {
                if (!_stepFiredInCycle)
                {
                    stepTriggered = true;
                }
                _phase -= TwoPi;
                _stepFiredInCycle = false;
            }

            if (!_stepFiredInCycle && _phase >= StepPhaseThreshold)
            {
                stepTriggered = true;
                _stepFiredInCycle = true;
            }

            _currentY = (float)Math.Sin(_phase) * ampY;
            _currentX = (float)Math.Cos(_phase * 0.5f) * ampX;

            if (stepTriggered)
            {
                _eventBus?.Publish(new FootstepTriggeredEvent(surface, isSprinting, isCrouching));
            }

            return new HeadBobStepResult(_currentX, _currentY, stepTriggered, surface);
        }

        private static float MoveTowards(float current, float target, float maxDelta)
        {
            if (Math.Abs(target - current) <= maxDelta)
            {
                return target;
            }
            return current + Math.Sign(target - current) * maxDelta;
        }
    }
}
