using HorrorGame.Core;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// Pure C# logic coordinating entering/exiting a hiding spot and clamping narrow peek angles.
    /// </summary>
    public sealed class HidingSpotLogic
    {
        public const float MaxPeekYaw = 25f;
        public const float MaxPeekPitch = 15f;

        private readonly EventBus _eventBus;

        public string SpotId { get; }
        public bool IsPlayerInside { get; private set; }
        public float PeekYawOffset { get; private set; }
        public float PeekPitchOffset { get; private set; }

        public HidingSpotLogic(string spotId, EventBus eventBus = null)
        {
            SpotId = string.IsNullOrWhiteSpace(spotId) ? "hiding_spot" : spotId;
            _eventBus = eventBus;
        }

        public bool TryEnter()
        {
            if (IsPlayerInside)
            {
                return false;
            }

            IsPlayerInside = true;
            PeekYawOffset = 0f;
            PeekPitchOffset = 0f;
            _eventBus?.Publish(new PlayerHidingChangedEvent(true, SpotId));
            return true;
        }

        public bool TryExit()
        {
            if (!IsPlayerInside)
            {
                return false;
            }

            IsPlayerInside = false;
            PeekYawOffset = 0f;
            PeekPitchOffset = 0f;
            _eventBus?.Publish(new PlayerHidingChangedEvent(false, SpotId));
            return true;
        }

        public void ApplyPeekLookDelta(float deltaYaw, float deltaPitch)
        {
            if (!IsPlayerInside)
            {
                return;
            }

            PeekYawOffset = CoreMath.Clamp(PeekYawOffset + deltaYaw, -MaxPeekYaw, MaxPeekYaw);
            PeekPitchOffset = CoreMath.Clamp(PeekPitchOffset - deltaPitch, -MaxPeekPitch, MaxPeekPitch);
        }
    }
}
