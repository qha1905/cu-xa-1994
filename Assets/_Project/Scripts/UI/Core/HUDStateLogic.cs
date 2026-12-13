using System;
using System.Collections.Generic;
using HorrorGame.Core;
using HorrorGame.Interaction;

namespace HorrorGame.UI
{
    /// <summary>
    /// Pure C# HUD presentation state reacting to EventBus updates: crosshair/prompt,
    /// auto-hiding Stamina bar, FIFO fading Toast queue, and low-battery warning blink.
    /// </summary>
    public sealed class HUDStateLogic : IDisposable
    {
        private readonly EventBus _eventBus;
        private readonly float _staminaHideDelaySeconds;
        private readonly float _staminaFadeSpeed;
        private readonly float _toastFadeOutSeconds;
        private readonly float _batteryBlinkFrequencyHz;

        private readonly Queue<ToastNotificationEvent> _toastQueue = new Queue<ToastNotificationEvent>();
        private ToastNotificationEvent _currentToast;
        private bool _hasActiveToast;
        private float _toastElapsed;

        private float _staminaFullTimer;
        private float _batteryBlinkClock;
        private bool _disposed;

        public PlayerMode CurrentMode { get; private set; } = PlayerMode.Exploring;
        public bool IsGameplayHudVisible => CurrentMode == PlayerMode.Exploring;

        public bool IsTargetingInteractable { get; private set; }
        public string PromptText { get; private set; } = string.Empty;

        public float StaminaNormalized { get; private set; } = 1f;
        public bool IsStaminaExhausted { get; private set; }
        public float StaminaAlpha { get; private set; }

        public bool IsFlashlightOn { get; private set; }
        public float BatteryPercent { get; private set; } = 100f;
        public bool IsBatteryWarningActive { get; private set; }
        public bool IsBatteryWarningBlinkOn { get; private set; }

        public string ActiveToastMessage { get; private set; } = string.Empty;
        public float ToastAlpha { get; private set; }

        public HUDStateLogic(
            EventBus eventBus,
            float staminaHideDelaySeconds = 0.8f,
            float staminaFadeSpeed = 4.0f,
            float toastFadeOutSeconds = 0.45f,
            float batteryBlinkFrequencyHz = 2.5f)
        {
            _eventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
            _staminaHideDelaySeconds = Math.Max(0f, staminaHideDelaySeconds);
            _staminaFadeSpeed = Math.Max(0.1f, staminaFadeSpeed);
            _toastFadeOutSeconds = Math.Max(0.05f, toastFadeOutSeconds);
            _batteryBlinkFrequencyHz = Math.Max(0.25f, batteryBlinkFrequencyHz);

            _eventBus.Subscribe<PlayerModeChangedEvent>(OnPlayerModeChanged);
            _eventBus.Subscribe<InteractionPromptChangedEvent>(OnInteractionPromptChanged);
            _eventBus.Subscribe<StaminaChangedEvent>(OnStaminaChanged);
            _eventBus.Subscribe<FlashlightChangedEvent>(OnFlashlightChanged);
            _eventBus.Subscribe<ToastNotificationEvent>(OnToastNotification);
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _eventBus.Unsubscribe<PlayerModeChangedEvent>(OnPlayerModeChanged);
            _eventBus.Unsubscribe<InteractionPromptChangedEvent>(OnInteractionPromptChanged);
            _eventBus.Unsubscribe<StaminaChangedEvent>(OnStaminaChanged);
            _eventBus.Unsubscribe<FlashlightChangedEvent>(OnFlashlightChanged);
            _eventBus.Unsubscribe<ToastNotificationEvent>(OnToastNotification);
        }

        public void Tick(float unscaledDeltaTime)
        {
            if (unscaledDeltaTime <= 0f)
            {
                return;
            }

            TickStaminaVisibility(unscaledDeltaTime);
            TickToastQueue(unscaledDeltaTime);
            TickBatteryBlink(unscaledDeltaTime);
        }

        private void TickStaminaVisibility(float dt)
        {
            bool shouldShow = StaminaNormalized < 0.999f || IsStaminaExhausted;
            if (shouldShow)
            {
                _staminaFullTimer = 0f;
                StaminaAlpha = CoreMath.MoveTowards(StaminaAlpha, 1f, _staminaFadeSpeed * dt);
                return;
            }

            if (StaminaAlpha <= 0f)
            {
                return;
            }

            if (_staminaFullTimer < _staminaHideDelaySeconds)
            {
                float remainingDelay = _staminaHideDelaySeconds - _staminaFullTimer;
                if (dt <= remainingDelay)
                {
                    _staminaFullTimer += dt;
                    return;
                }

                _staminaFullTimer = _staminaHideDelaySeconds;
                dt -= remainingDelay;
            }

            StaminaAlpha = CoreMath.MoveTowards(StaminaAlpha, 0f, _staminaFadeSpeed * dt);
        }

        private void TickToastQueue(float dt)
        {
            if (!_hasActiveToast)
            {
                TryPromoteNextToast();
                return;
            }

            _toastElapsed += dt;
            float holdDuration = Math.Max(0.1f, _currentToast.DurationSeconds);
            float totalDuration = holdDuration + _toastFadeOutSeconds;

            if (_toastElapsed < holdDuration)
            {
                ToastAlpha = 1f;
                return;
            }

            if (_toastElapsed < totalDuration)
            {
                float fadeProgress = (_toastElapsed - holdDuration) / _toastFadeOutSeconds;
                ToastAlpha = CoreMath.Clamp01(1f - fadeProgress);
                return;
            }

            _hasActiveToast = false;
            ActiveToastMessage = string.Empty;
            ToastAlpha = 0f;
            TryPromoteNextToast();
        }

        private void TickBatteryBlink(float dt)
        {
            if (!IsBatteryWarningActive)
            {
                _batteryBlinkClock = 0f;
                IsBatteryWarningBlinkOn = false;
                return;
            }

            _batteryBlinkClock += dt * _batteryBlinkFrequencyHz;
            IsBatteryWarningBlinkOn = Math.Sin(_batteryBlinkClock * Math.PI * 2.0) >= 0.0;
        }

        private void TryPromoteNextToast()
        {
            if (_toastQueue.Count == 0)
            {
                return;
            }

            _currentToast = _toastQueue.Dequeue();
            _hasActiveToast = true;
            _toastElapsed = 0f;
            ActiveToastMessage = _currentToast.Message ?? string.Empty;
            ToastAlpha = 1f;
        }

        private void OnPlayerModeChanged(PlayerModeChangedEvent evt)
        {
            CurrentMode = evt.CurrentMode;
        }

        private void OnInteractionPromptChanged(InteractionPromptChangedEvent evt)
        {
            IsTargetingInteractable = evt.HasTarget;
            PromptText = evt.HasTarget ? (evt.PromptText ?? string.Empty) : string.Empty;
        }

        private void OnStaminaChanged(StaminaChangedEvent evt)
        {
            StaminaNormalized = CoreMath.Clamp01(evt.Normalized);
            IsStaminaExhausted = evt.IsExhausted;
            if (StaminaNormalized < 0.999f || IsStaminaExhausted)
            {
                _staminaFullTimer = 0f;
            }
        }

        private void OnFlashlightChanged(FlashlightChangedEvent evt)
        {
            IsFlashlightOn = evt.IsOn;
            BatteryPercent = CoreMath.Clamp(evt.BatteryPercent, 0f, 100f);
            IsBatteryWarningActive = evt.IsLowBattery || BatteryPercent <= 0f;
        }

        private void OnToastNotification(ToastNotificationEvent evt)
        {
            if (string.IsNullOrWhiteSpace(evt.Message))
            {
                return;
            }

            _toastQueue.Enqueue(evt);
            if (!_hasActiveToast)
            {
                TryPromoteNextToast();
            }
        }
    }
}
