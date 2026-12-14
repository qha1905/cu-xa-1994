using System;
using HorrorGame.Core;

namespace HorrorGame.Player
{
    /// <summary>
    /// Pure C# breath model used while hiding: holding Space silences breathing up to ~5s,
    /// depleting to 0 triggers IsGasping (loud noise) until recovered past GaspRecoveryThreshold.
    /// </summary>
    public sealed class BreathModel
    {
        public const float DefaultDrainPerSecond = 0.20f;
        public const float DefaultRecoverPerSecond = 0.28f;
        public const float GaspRecoveryThreshold = 0.35f;

        private readonly EventBus _eventBus;
        private readonly float _drainPerSecond;
        private readonly float _recoverPerSecond;
        private float _lastPublishedBreath = 1f;
        private bool _lastPublishedHolding;
        private bool _lastPublishedGasping;

        public float NormalizedBreath { get; private set; } = 1f;
        public bool IsHoldingBreath { get; private set; }
        public bool IsGasping { get; private set; }

        public BreathModel(
            EventBus eventBus = null,
            float drainPerSecond = DefaultDrainPerSecond,
            float recoverPerSecond = DefaultRecoverPerSecond)
        {
            _eventBus = eventBus;
            _drainPerSecond = drainPerSecond > 0f ? drainPerSecond : DefaultDrainPerSecond;
            _recoverPerSecond = recoverPerSecond > 0f ? recoverPerSecond : DefaultRecoverPerSecond;
        }

        public void Tick(float deltaTime, bool isHiding, bool holdBreathHeld)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            if (isHiding && holdBreathHeld && !IsGasping)
            {
                IsHoldingBreath = true;
                NormalizedBreath = CoreMath.Clamp(NormalizedBreath - _drainPerSecond * deltaTime, 0f, 1f);
                if (NormalizedBreath <= 0f)
                {
                    NormalizedBreath = 0f;
                    IsHoldingBreath = false;
                    IsGasping = true;
                }
            }
            else
            {
                IsHoldingBreath = false;
                NormalizedBreath = CoreMath.Clamp(NormalizedBreath + _recoverPerSecond * deltaTime, 0f, 1f);
                if (IsGasping && NormalizedBreath >= GaspRecoveryThreshold)
                {
                    IsGasping = false;
                }
            }

            PublishIfChanged();
        }

        public void Reset()
        {
            NormalizedBreath = 1f;
            IsHoldingBreath = false;
            IsGasping = false;
            PublishIfChanged(force: true);
        }

        private void PublishIfChanged(bool force = false)
        {
            bool changed = force
                || IsHoldingBreath != _lastPublishedHolding
                || IsGasping != _lastPublishedGasping
                || Math.Abs(NormalizedBreath - _lastPublishedBreath) >= 0.01f;

            if (!changed)
            {
                return;
            }

            _lastPublishedBreath = NormalizedBreath;
            _lastPublishedHolding = IsHoldingBreath;
            _lastPublishedGasping = IsGasping;
            _eventBus?.Publish(new PlayerBreathChangedEvent(NormalizedBreath, IsHoldingBreath, IsGasping));
        }
    }
}
