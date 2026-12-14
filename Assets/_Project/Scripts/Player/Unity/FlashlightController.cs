using HorrorGame.Core;
using UnityEngine;

namespace HorrorGame.Player
{
    /// <summary>
    /// Thin Unity MonoBehaviour adapter for FlashlightModel: toggles with F, plays switch SFX,
    /// drives URP Light intensity/flicker, freezes drain outside Exploring, and persists battery via SaveManager.
    /// </summary>
    public sealed class FlashlightController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private Light flashlightLight;

        [Header("Battery Settings")]
        [SerializeField, Range(0f, 100f)] private float initialBatteryPercent = 100f;
        [SerializeField] private float drainPerSecond = 2.5f;
        [SerializeField, Range(1f, 50f)] private float lowBatteryThreshold = 20f;
        [SerializeField] private float rechargeAmount = FlashlightModel.DefaultRechargeAmount;
        [SerializeField] private float baseLightIntensity = 3.5f;

        [Header("Audio")]
        [SerializeField] private AudioClip toggleSfx;
        [SerializeField] private AudioClip emptyClickSfx;
        [SerializeField] private AudioClip rechargeSfx;

        [Header("Persistence")]
        [SerializeField] private string saveUniqueId = "player_flashlight";

        public FlashlightModel Model { get; private set; }
        public bool IsOn => Model != null && Model.IsOn;
        public float BatteryPercent => Model != null ? Model.BatteryPercent : 0f;
        public float RechargeAmount => rechargeAmount;

        private void Awake()
        {
            if (playerController == null)
            {
                playerController = GetComponentInParent<FirstPersonController>();
            }

            if (flashlightLight == null)
            {
                flashlightLight = GetComponentInChildren<Light>();
            }

            if (flashlightLight != null && baseLightIntensity <= 0f)
            {
                baseLightIntensity = flashlightLight.intensity;
            }

            EventBus events = GameManager.Instance != null ? GameManager.Instance.Events : null;
            Model = new FlashlightModel(
                initialBatteryPercent,
                drainPerSecond,
                lowBatteryThreshold,
                events,
                saveUniqueId);

            ApplyLightState();
        }

        private void Start()
        {
            if (Model != null && GameManager.Instance != null && GameManager.Instance.Events != null)
            {
                GameManager.Instance.Events.Publish(
                    new FlashlightChangedEvent(Model.IsOn, Model.BatteryPercent, Model.IsLowBattery, Model.IsFlickering));
            }
        }

        private void OnEnable()
        {
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.Register(Model);
            }
        }

        private void OnDisable()
        {
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.Unregister(Model);
            }
        }

        private void Update()
        {
            if (Model == null)
            {
                return;
            }

            PlayerMode currentMode = GameManager.Instance != null
                ? GameManager.Instance.CurrentMode
                : PlayerMode.Exploring;

            IPlayerInput input = playerController != null ? playerController.Input : null;
            if (input != null && input.FlashlightPressedThisFrame
                && (currentMode == PlayerMode.Exploring || currentMode == PlayerMode.Hiding))
            {
                if (Model.TryToggle(currentMode))
                {
                    if (AudioManager.Instance != null)
                    {
                        AudioManager.Instance.PlaySfx2D(toggleSfx);
                    }
                }
                else if (Model.BatteryPercent <= 0f)
                {
                    if (AudioManager.Instance != null)
                    {
                        AudioManager.Instance.PlaySfx2D(emptyClickSfx != null ? emptyClickSfx : toggleSfx, 0.7f, 0.85f);
                    }
                    if (GameManager.Instance != null && GameManager.Instance.Events != null)
                    {
                        GameManager.Instance.Events.Publish(new ToastNotificationEvent("Đèn pin đã hết pin."));
                    }
                }
            }

            Model.Tick(Time.deltaTime, currentMode);
            ApplyLightState();
        }

        public bool TryRechargeBattery(float amount = -1f)
        {
            if (Model == null)
            {
                return false;
            }

            float charge = amount > 0f ? amount : rechargeAmount;
            bool recharged = Model.TryRecharge(charge);
            if (recharged)
            {
                PlayRechargeFeedback();
            }
            return recharged;
        }

        public void PlayRechargeFeedback()
        {
            if (AudioManager.Instance != null && rechargeSfx != null)
            {
                AudioManager.Instance.PlaySfx2D(rechargeSfx);
            }
            ApplyLightState();
        }

        private void ApplyLightState()
        {
            if (flashlightLight == null || Model == null)
            {
                return;
            }

            flashlightLight.enabled = Model.IsOn;
            flashlightLight.intensity = baseLightIntensity * Model.CurrentIntensityMultiplier;
        }
    }
}
