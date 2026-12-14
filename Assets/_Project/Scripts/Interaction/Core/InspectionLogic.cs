using System;
using HorrorGame.Core;

namespace HorrorGame.Interaction
{
    public readonly struct InspectionRotationStep
    {
        public readonly float YawDelta;
        public readonly float PitchDelta;

        public InspectionRotationStep(float yawDelta, float pitchDelta)
        {
            YawDelta = yawDelta;
            PitchDelta = pitchDelta;
        }
    }

    /// <summary>
    /// Pure C# controller for 3D Inspectable rotation, clamped zoom, and PlayerMode lifecycle.
    /// </summary>
    public sealed class InspectionLogic
    {
        private readonly PlayerModeStateMachine _modeMachine;
        private readonly EventBus _eventBus;
        private readonly float _minZoomDistance;
        private readonly float _maxZoomDistance;
        private readonly float _defaultZoomDistance;
        private readonly float _rotationSpeed;
        private readonly float _zoomSpeed;

        public bool IsInspecting { get; private set; }
        public bool CanPickUpCurrent { get; private set; }
        public float Yaw { get; private set; }
        public float Pitch { get; private set; }
        public float ZoomDistance { get; private set; }
        public string CurrentDisplayName { get; private set; } = string.Empty;
        public string CurrentDescription { get; private set; } = string.Empty;

        public InspectionLogic(
            PlayerModeStateMachine modeMachine,
            EventBus eventBus = null,
            float minZoomDistance = 0.45f,
            float maxZoomDistance = 1.6f,
            float defaultZoomDistance = 0.95f,
            float rotationSpeed = 0.35f,
            float zoomSpeed = 0.15f)
        {
            _modeMachine = modeMachine ?? throw new ArgumentNullException(nameof(modeMachine));
            _eventBus = eventBus;
            _minZoomDistance = Math.Max(0.1f, minZoomDistance);
            _maxZoomDistance = Math.Max(_minZoomDistance, maxZoomDistance);
            _defaultZoomDistance = CoreMath.Clamp(defaultZoomDistance, _minZoomDistance, _maxZoomDistance);
            _rotationSpeed = Math.Max(0.01f, rotationSpeed);
            _zoomSpeed = Math.Max(0.01f, zoomSpeed);
            ZoomDistance = _defaultZoomDistance;
        }

        public bool TryBeginInspection(string displayName, string description, bool canPickUp = false)
        {
            if (IsInspecting)
            {
                return false;
            }

            if (!_modeMachine.TrySetMode(PlayerMode.InspectingItem))
            {
                return false;
            }

            IsInspecting = true;
            CanPickUpCurrent = canPickUp;
            Yaw = 0f;
            Pitch = 0f;
            ZoomDistance = _defaultZoomDistance;
            CurrentDisplayName = displayName ?? string.Empty;
            CurrentDescription = description ?? string.Empty;

            _eventBus?.Publish(new InspectionStateChangedEvent(true, CurrentDisplayName, CurrentDescription, CanPickUpCurrent));
            return true;
        }

        public InspectionRotationStep ApplyRotationDelta(float deltaX, float deltaY)
        {
            if (!IsInspecting)
            {
                return default;
            }

            float yawDelta = deltaX * _rotationSpeed;
            float pitchDelta = deltaY * _rotationSpeed;
            Yaw += yawDelta;
            Pitch += pitchDelta;
            return new InspectionRotationStep(yawDelta, pitchDelta);
        }

        public void ApplyZoomDelta(float scrollDelta)
        {
            if (!IsInspecting || Math.Abs(scrollDelta) <= 0.0001f)
            {
                return;
            }

            ZoomDistance = CoreMath.Clamp(ZoomDistance - scrollDelta * _zoomSpeed, _minZoomDistance, _maxZoomDistance);
        }

        public bool TryEndInspection()
        {
            if (!IsInspecting)
            {
                return false;
            }

            ClearActiveState();
            _modeMachine.ReturnToPreviousMode();
            _eventBus?.Publish(new InspectionStateChangedEvent(false, string.Empty, string.Empty, false));
            return true;
        }

        public bool HandleExternalModeChanged(PlayerMode newMode)
        {
            if (!IsInspecting || newMode == PlayerMode.InspectingItem)
            {
                return false;
            }

            ClearActiveState();
            _eventBus?.Publish(new InspectionStateChangedEvent(false, string.Empty, string.Empty, false));
            return true;
        }

        private void ClearActiveState()
        {
            IsInspecting = false;
            CanPickUpCurrent = false;
            CurrentDisplayName = string.Empty;
            CurrentDescription = string.Empty;
        }
    }
}
