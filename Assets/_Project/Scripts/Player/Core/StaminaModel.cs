using System;
using HorrorGame.Core;

namespace HorrorGame.Player
{
    /// <summary>
    /// Pure C# stamina state model with sprint drain, 1.0s regen delay, exhausted recovery threshold,
    /// and EventBus notifications.
    /// </summary>
    public sealed class StaminaModel
    {
        private const float PublishEpsilon = 0.05f;

        private readonly EventBus _eventBus;
        private float _regenDelayRemaining;
        private float _lastPublishedStamina;
        private bool _lastPublishedExhausted;

        public float MaxStamina { get; }
        public float DrainPerSecond { get; }
        public float RegenPerSecond { get; }
        public float RegenDelaySeconds { get; }
        public float ExhaustedRecoveryNormalized { get; }

        public float CurrentStamina { get; private set; }
        public float Normalized => MaxStamina > 0f ? CurrentStamina / MaxStamina : 0f;
        public bool IsExhausted { get; private set; }
        public bool IsSprinting { get; private set; }

        public StaminaModel(
            float maxStamina = 100f,
            float drainPerSecond = 25f,
            float regenPerSecond = 20f,
            float regenDelaySeconds = 1.0f,
            float exhaustedRecoveryNormalized = 0.2f,
            EventBus eventBus = null)
        {
            _eventBus = eventBus;
            MaxStamina = Math.Max(1f, maxStamina);
            DrainPerSecond = Math.Max(0f, drainPerSecond);
            RegenPerSecond = Math.Max(0f, regenPerSecond);
            RegenDelaySeconds = Math.Max(0f, regenDelaySeconds);
            ExhaustedRecoveryNormalized = CoreMath.Clamp01(exhaustedRecoveryNormalized);
            CurrentStamina = MaxStamina;
            _lastPublishedStamina = CurrentStamina;
            _lastPublishedExhausted = false;
        }

        public void Tick(float deltaTime, bool wantsToSprint)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            if (wantsToSprint && !IsExhausted && CurrentStamina > 0f)
            {
                CurrentStamina -= DrainPerSecond * deltaTime;
                _regenDelayRemaining = RegenDelaySeconds;

                if (CurrentStamina <= 0f)
                {
                    CurrentStamina = 0f;
                    IsExhausted = true;
                    IsSprinting = false;
                }
                else
                {
                    IsSprinting = true;
                }

                PublishIfChanged();
                return;
            }

            IsSprinting = false;

            if (CurrentStamina >= MaxStamina)
            {
                CurrentStamina = MaxStamina;
                IsExhausted = false;
                PublishIfChanged();
                return;
            }

            float regenTime = deltaTime;
            if (_regenDelayRemaining > 0f)
            {
                if (regenTime <= _regenDelayRemaining)
                {
                    _regenDelayRemaining -= regenTime;
                    return;
                }

                regenTime -= _regenDelayRemaining;
                _regenDelayRemaining = 0f;
            }

            CurrentStamina += RegenPerSecond * regenTime;
            if (CurrentStamina >= MaxStamina)
            {
                CurrentStamina = MaxStamina;
            }

            if (IsExhausted && Normalized >= ExhaustedRecoveryNormalized)
            {
                IsExhausted = false;
            }

            PublishIfChanged();
        }

        private void PublishIfChanged()
        {
            if (_eventBus == null)
            {
                return;
            }

            bool boundaryReached = (CurrentStamina <= 0f && _lastPublishedStamina > 0f)
                                || (CurrentStamina >= MaxStamina && _lastPublishedStamina < MaxStamina);

            if (boundaryReached
                || Math.Abs(CurrentStamina - _lastPublishedStamina) >= PublishEpsilon
                || IsExhausted != _lastPublishedExhausted)
            {
                _lastPublishedStamina = CurrentStamina;
                _lastPublishedExhausted = IsExhausted;
                _eventBus.Publish(new StaminaChangedEvent(CurrentStamina, MaxStamina, IsExhausted));
            }
        }
    }
}
