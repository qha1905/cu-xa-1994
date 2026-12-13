using System;
using System.Collections.Generic;
using HorrorGame.Core;

namespace HorrorGame.Horror
{
    /// <summary>
    /// Pure C# fluorescent-light flicker generator with remote power toggle and ISaveable power persistence.
    /// </summary>
    public sealed class FlickerLogic : ISaveable
    {
        private readonly Random _random;
        private readonly Action _onRestored;

        private float _holdTimer;
        private float _targetIntensity;

        public string UniqueId { get; }
        public bool IsPowered { get; private set; }
        public float MinIntensity { get; }
        public float MaxIntensity { get; }
        public float MinHoldDuration { get; }
        public float MaxHoldDuration { get; }
        public float CurrentNormalizedIntensity { get; private set; }

        public FlickerLogic(
            string uniqueId = "flicker_light",
            bool startsPowered = true,
            float minIntensity = 0.15f,
            float maxIntensity = 1.0f,
            float minHoldDuration = 0.04f,
            float maxHoldDuration = 0.35f,
            int seed = 1994,
            Action onRestored = null)
        {
            UniqueId = string.IsNullOrWhiteSpace(uniqueId) ? "flicker_light" : uniqueId;
            MinIntensity = CoreMath.Clamp01(minIntensity);
            MaxIntensity = CoreMath.Clamp(maxIntensity, MinIntensity, 1f);
            MinHoldDuration = Math.Max(0.01f, minHoldDuration);
            MaxHoldDuration = Math.Max(MinHoldDuration, maxHoldDuration);
            _random = new Random(seed);
            _onRestored = onRestored;

            SetPowerState(startsPowered);
        }

        public void SetPowerState(bool isPowered)
        {
            IsPowered = isPowered;
            if (!IsPowered)
            {
                CurrentNormalizedIntensity = 0f;
                _targetIntensity = 0f;
                _holdTimer = 0f;
                return;
            }

            CurrentNormalizedIntensity = MaxIntensity;
            PickNextTarget();
        }

        public float Tick(float deltaTime)
        {
            if (!IsPowered)
            {
                CurrentNormalizedIntensity = 0f;
                return 0f;
            }

            if (deltaTime <= 0f)
            {
                return CurrentNormalizedIntensity;
            }

            _holdTimer -= deltaTime;
            if (_holdTimer <= 0f)
            {
                CurrentNormalizedIntensity = _targetIntensity;
                PickNextTarget();
            }

            return CurrentNormalizedIntensity;
        }

        public string CaptureStateJson()
        {
            var data = new Dictionary<string, object>
            {
                { "isPowered", IsPowered }
            };
            return SimpleJson.Serialize(data);
        }

        public void RestoreStateJson(string stateJson)
        {
            Dictionary<string, object> data = SimpleJson.DeserializeObject(stateJson);
            bool savedPowered = SimpleJson.GetBool(data, "isPowered", IsPowered);
            SetPowerState(savedPowered);
            _onRestored?.Invoke();
        }

        private void PickNextTarget()
        {
            double tIntensity = _random.NextDouble();
            _targetIntensity = MinIntensity + (float)tIntensity * (MaxIntensity - MinIntensity);

            double tHold = _random.NextDouble();
            _holdTimer = MinHoldDuration + (float)tHold * (MaxHoldDuration - MinHoldDuration);
        }
    }
}
