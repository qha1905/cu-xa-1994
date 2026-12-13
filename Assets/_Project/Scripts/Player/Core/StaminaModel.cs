using System;

namespace HorrorGame.Player
{
    /// <summary>
    /// Pure C# stamina state model with sprint drain, 1.0s regen delay, and exhausted recovery threshold.
    /// </summary>
    public sealed class StaminaModel
    {
        public float MaxStamina { get; }
        public float DrainPerSecond { get; }
        public float RegenPerSecond { get; }
        public float RegenDelaySeconds { get; }
        public float ExhaustedRecoveryNormalized { get; }

        public float CurrentStamina { get; private set; }
        public float Normalized => MaxStamina > 0f ? CurrentStamina / MaxStamina : 0f;
        public bool IsExhausted { get; private set; }
        public bool IsSprinting { get; private set; }

        private float _regenDelayRemaining;

        public StaminaModel(
            float maxStamina = 100f,
            float drainPerSecond = 25f,
            float regenPerSecond = 20f,
            float regenDelaySeconds = 1.0f,
            float exhaustedRecoveryNormalized = 0.2f)
        {
            MaxStamina = Math.Max(1f, maxStamina);
            DrainPerSecond = Math.Max(0f, drainPerSecond);
            RegenPerSecond = Math.Max(0f, regenPerSecond);
            RegenDelaySeconds = Math.Max(0f, regenDelaySeconds);
            ExhaustedRecoveryNormalized = Clamp01(exhaustedRecoveryNormalized);
            CurrentStamina = MaxStamina;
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
                return;
            }

            IsSprinting = false;

            if (CurrentStamina >= MaxStamina)
            {
                CurrentStamina = MaxStamina;
                IsExhausted = false;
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
        }

        public void SetStamina(float stamina, bool isExhausted = false)
        {
            CurrentStamina = Math.Max(0f, Math.Min(MaxStamina, stamina));
            IsExhausted = isExhausted || CurrentStamina <= 0f;
            if (!IsExhausted)
            {
                _regenDelayRemaining = 0f;
            }
            IsSprinting = false;
        }

        private static float Clamp01(float v)
        {
            if (v < 0f) return 0f;
            if (v > 1f) return 1f;
            return v;
        }
    }
}
