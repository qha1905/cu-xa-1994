using System;
using System.Collections.Generic;
using HorrorGame.Core;

namespace HorrorGame.Player
{
    /// <summary>
    /// Pure C# flashlight battery, low-battery flicker, mode-gating, recharge, and persistence model.
    /// </summary>
    public sealed class FlashlightModel : ISaveable
    {
        public const float DefaultRechargeAmount = 50f;
        public const float MaxBatteryPercent = 100f;

        private readonly EventBus _eventBus;
        private float _flickerClock;

        public string UniqueId { get; }
        public float DrainPerSecond { get; }
        public float LowBatteryThreshold { get; }
        public float BatteryPercent { get; private set; }
        public bool IsOn { get; private set; }
        public bool IsLowBattery => BatteryPercent > 0f && BatteryPercent < LowBatteryThreshold;
        public bool IsFlickering => IsOn && IsLowBattery;
        public float CurrentIntensityMultiplier { get; private set; }

        public FlashlightModel(
            float initialBatteryPercent = MaxBatteryPercent,
            float drainPerSecond = 2.5f,
            float lowBatteryThreshold = 20f,
            EventBus eventBus = null,
            string uniqueId = "player_flashlight")
        {
            _eventBus = eventBus;
            UniqueId = string.IsNullOrWhiteSpace(uniqueId) ? "player_flashlight" : uniqueId;
            DrainPerSecond = Math.Max(0f, drainPerSecond);
            LowBatteryThreshold = Clamp(lowBatteryThreshold, 0f, MaxBatteryPercent);
            BatteryPercent = Clamp(initialBatteryPercent, 0f, MaxBatteryPercent);
            IsOn = false;
            CurrentIntensityMultiplier = 0f;
        }

        public bool TryToggle(PlayerMode currentMode)
        {
            if (currentMode != PlayerMode.Exploring)
            {
                return false;
            }

            if (!IsOn && BatteryPercent <= 0f)
            {
                return false;
            }

            IsOn = !IsOn;
            UpdateIntensityMultiplier();
            PublishState();
            return true;
        }

        public void Tick(float deltaTime, PlayerMode currentMode)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            if (!IsOn)
            {
                CurrentIntensityMultiplier = 0f;
                return;
            }

            if (currentMode != PlayerMode.Exploring)
            {
                // Freeze battery drain outside Exploring.
                return;
            }

            float previousBattery = BatteryPercent;
            BatteryPercent = Clamp(BatteryPercent - DrainPerSecond * deltaTime, 0f, MaxBatteryPercent);

            if (BatteryPercent <= 0f)
            {
                BatteryPercent = 0f;
                IsOn = false;
                CurrentIntensityMultiplier = 0f;
                PublishState();
                return;
            }

            if (IsLowBattery)
            {
                _flickerClock += deltaTime;
            }

            UpdateIntensityMultiplier();

            if (Math.Abs(BatteryPercent - previousBattery) > 0.0001f)
            {
                PublishState();
            }
        }

        public bool TryRecharge(float amount = DefaultRechargeAmount)
        {
            if (amount <= 0f || BatteryPercent >= MaxBatteryPercent)
            {
                return false;
            }

            BatteryPercent = Clamp(BatteryPercent + amount, 0f, MaxBatteryPercent);
            UpdateIntensityMultiplier();
            PublishState();
            return true;
        }

        public void SetBatteryPercent(float percent)
        {
            BatteryPercent = Clamp(percent, 0f, MaxBatteryPercent);
            if (BatteryPercent <= 0f)
            {
                IsOn = false;
            }
            UpdateIntensityMultiplier();
            PublishState();
        }

        public string CaptureStateJson()
        {
            var data = new Dictionary<string, object>
            {
                { "batteryPercent", BatteryPercent },
                { "isOn", IsOn }
            };
            return SimpleJson.Serialize(data);
        }

        public void RestoreStateJson(string stateJson)
        {
            Dictionary<string, object> data = SimpleJson.DeserializeObject(stateJson);
            BatteryPercent = Clamp(SimpleJson.GetFloat(data, "batteryPercent", MaxBatteryPercent), 0f, MaxBatteryPercent);
            bool savedOn = SimpleJson.GetBool(data, "isOn", false);
            IsOn = savedOn && BatteryPercent > 0f;
            _flickerClock = 0f;
            UpdateIntensityMultiplier();
            PublishState();
        }

        private void UpdateIntensityMultiplier()
        {
            if (!IsOn || BatteryPercent <= 0f)
            {
                CurrentIntensityMultiplier = 0f;
                return;
            }

            if (!IsLowBattery)
            {
                CurrentIntensityMultiplier = 1f;
                return;
            }

            // Deterministic unstable flicker curve below 20% battery.
            double wave =
                Math.Sin(_flickerClock * 23.0) * 0.50 +
                Math.Sin(_flickerClock * 53.0) * 0.30 +
                Math.Sin(_flickerClock * 97.0) * 0.20;

            float normalized = (float)((wave + 1.0) * 0.5);
            CurrentIntensityMultiplier = normalized < 0.22f
                ? 0.08f
                : 0.35f + normalized * 0.65f;
        }

        private void PublishState()
        {
            _eventBus?.Publish(new FlashlightChangedEvent(IsOn, BatteryPercent, IsLowBattery, IsFlickering));
        }

        private static float Clamp(float value, float min, float max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }
}
