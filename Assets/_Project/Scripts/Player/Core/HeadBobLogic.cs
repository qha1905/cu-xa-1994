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

        public float MinSpeedThreshold { get; set; } = 0.1f;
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
    /// Pure C# head-bob oscillator scaled by actual planar speed and movement posture.
    /// Wraps phase over 4*PI so Cos(phase * 0.5) stays continuous across both left and right strides.
    /// </summary>
    public sealed class HeadBobLogic
    {
        private const float FourPi = (float)(Math.PI * 4.0);
        private const float FirstStepPhase = (float)(Math.PI * 1.5);
        private const float SecondStepPhase = (float)(Math.PI * 3.5);

        private readonly HeadBobConfig _config;
        private readonly EventBus _eventBus;

        private float _phase;
        private float _currentX;
        private float _currentY;
        private bool _firstStepFired;
        private bool _secondStepFired;

        public HeadBobLogic(HeadBobConfig config = null, EventBus eventBus = null)
        {
            _config = config ?? new HeadBobConfig();
            _eventBus = eventBus;
        }

        public HeadBobStepResult Tick(
            float deltaTime,
            float actualPlanarSpeed,
            float referenceSpeed,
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

            if (currentMode != PlayerMode.Exploring || !isGrounded || actualPlanarSpeed < _config.MinSpeedThreshold)
            {
                float maxDelta = _config.ResetSpeed * deltaTime;
                _currentX = CoreMath.MoveTowards(_currentX, 0f, maxDelta);
                _currentY = CoreMath.MoveTowards(_currentY, 0f, maxDelta);
                _phase = 0f;
                _firstStepFired = false;
                _secondStepFired = false;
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

            float speedFactor = referenceSpeed > 0.001f
                ? CoreMath.Clamp(actualPlanarSpeed / referenceSpeed, 0.25f, 1.25f)
                : 1f;

            _phase += deltaTime * frequency * speedFactor;

            bool stepTriggered = false;
            while (_phase >= FourPi)
            {
                if (!_firstStepFired || !_secondStepFired)
                {
                    stepTriggered = true;
                }
                _phase -= FourPi;
                _firstStepFired = false;
                _secondStepFired = false;
            }

            if (!_firstStepFired && _phase >= FirstStepPhase)
            {
                stepTriggered = true;
                _firstStepFired = true;
            }

            if (!_secondStepFired && _phase >= SecondStepPhase)
            {
                stepTriggered = true;
                _secondStepFired = true;
            }

            _currentY = (float)Math.Sin(_phase) * ampY * speedFactor;
            _currentX = (float)Math.Cos(_phase * 0.5f) * ampX * speedFactor;

            if (stepTriggered)
            {
                _eventBus?.Publish(new FootstepTriggeredEvent(surface, isSprinting, isCrouching));
            }

            return new HeadBobStepResult(_currentX, _currentY, stepTriggered, surface);
        }
    }
}
