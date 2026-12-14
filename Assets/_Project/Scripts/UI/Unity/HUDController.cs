using HorrorGame.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HorrorGame.UI
{
    /// <summary>
    /// Minimalist horror HUD listening passively to EventBus via HUDStateLogic:
    /// Crosshair feedback, Vietnamese interaction prompt, non-blocking fading Toast notifications,
    /// auto-hiding Stamina bar, and low-battery flashing red warning.
    /// </summary>
    public sealed class HUDController : MonoBehaviour
    {
        [Header("Gameplay HUD Root (Hidden outside Exploring)")]
        [SerializeField] private GameObject gameplayHudRoot;

        [Header("Crosshair & Prompt")]
        [SerializeField] private Image crosshairImage;
        [SerializeField] private Sprite defaultCrosshairSprite;
        [SerializeField] private Sprite interactCrosshairSprite;
        [SerializeField] private Color defaultCrosshairColor = new Color(1f, 1f, 1f, 0.7f);
        [SerializeField] private Color interactCrosshairColor = new Color(1f, 0.9f, 0.55f, 1f);
        [SerializeField] private float interactCrosshairScale = 1.35f;
        [SerializeField] private TMP_Text interactionPromptText;

        [Header("Stamina Bar")]
        [SerializeField] private CanvasGroup staminaCanvasGroup;
        [SerializeField] private Image staminaFillImage;
        [SerializeField] private Color staminaNormalColor = new Color(0.92f, 0.92f, 0.88f, 0.9f);
        [SerializeField] private Color staminaExhaustedColor = new Color(0.85f, 0.25f, 0.2f, 0.95f);
        [SerializeField] private float staminaHideDelaySeconds = 0.8f;
        [SerializeField] private float staminaFadeSpeed = 4.0f;

        [Header("Flashlight Battery Indicator")]
        [SerializeField] private Image batteryIconImage;
        [SerializeField] private Image batteryFillImage;
        [SerializeField] private TMP_Text batteryPercentText;
        [SerializeField] private Color batteryNormalColor = new Color(0.95f, 0.92f, 0.78f, 0.95f);
        [SerializeField] private Color batteryWarningColor = new Color(0.95f, 0.18f, 0.15f, 1f);
        [SerializeField] private float batteryBlinkFrequencyHz = 2.5f;

        [Header("Toast Notifications (Visible in all modes)")]
        [SerializeField] private CanvasGroup toastCanvasGroup;
        [SerializeField] private TMP_Text toastText;
        [SerializeField] private float toastFadeOutSeconds = 0.45f;

        private HUDStateLogic _logic;
        private Vector3 _crosshairBaseScale = Vector3.one;
        private int _lastDisplayedBatteryPercent = -1;

        private GameObject _breathBarRoot;
        private Image _breathFillImage;
        private EventBus _breathEvents;
        private bool _isHidingMode;
        private float _normalizedBreath = 1f;
        private bool _isHoldingBreath;
        private bool _isGasping;

        public HUDStateLogic Logic => _logic;

        private void Awake()
        {
            if (crosshairImage != null)
            {
                _crosshairBaseScale = crosshairImage.rectTransform.localScale;
            }

            ConfigureNonBlockingCanvasGroup(toastCanvasGroup);
            ConfigureNonBlockingCanvasGroup(staminaCanvasGroup);
            BuildBreathBar();
            EnsureLogicInitialized();
        }

        private void Start()
        {
            EnsureLogicInitialized();
            if (GameManager.Instance != null && GameManager.Instance.Events != null)
            {
                _breathEvents = GameManager.Instance.Events;
                _breathEvents.Subscribe<PlayerBreathChangedEvent>(OnBreathChanged);
                _breathEvents.Subscribe<PlayerHidingChangedEvent>(OnHidingChanged);
            }

            ApplyToViews();
        }

        private void OnDestroy()
        {
            if (_breathEvents != null)
            {
                _breathEvents.Unsubscribe<PlayerBreathChangedEvent>(OnBreathChanged);
                _breathEvents.Unsubscribe<PlayerHidingChangedEvent>(OnHidingChanged);
                _breathEvents = null;
            }

            _logic?.Dispose();
            _logic = null;
        }

        private void OnBreathChanged(PlayerBreathChangedEvent evt)
        {
            _normalizedBreath = evt.NormalizedBreath;
            _isHoldingBreath = evt.IsHoldingBreath;
            _isGasping = evt.IsGasping;
            ApplyBreathBar();
        }

        private void OnHidingChanged(PlayerHidingChangedEvent evt)
        {
            _isHidingMode = evt.IsHiding;
            ApplyBreathBar();
        }

        private void BuildBreathBar()
        {
            _breathBarRoot = new GameObject("BreathBar_HUD");
            _breathBarRoot.transform.SetParent(transform, false);

            RectTransform rt = _breathBarRoot.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.16f);
            rt.anchorMax = new Vector2(0.5f, 0.16f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(240f, 8f);

            Image bg = _breathBarRoot.AddComponent<Image>();
            bg.color = new Color(0.05f, 0.06f, 0.08f, 0.65f);
            bg.raycastTarget = false;

            GameObject fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(_breathBarRoot.transform, false);
            RectTransform fillRt = fillGo.AddComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = new Vector2(1f, 1f);
            fillRt.offsetMax = new Vector2(-1f, -1f);

            _breathFillImage = fillGo.AddComponent<Image>();
            _breathFillImage.type = Image.Type.Filled;
            _breathFillImage.fillMethod = Image.FillMethod.Horizontal;
            _breathFillImage.color = new Color(0.76f, 0.90f, 1f, 0.95f);
            _breathFillImage.raycastTarget = false;

            _breathBarRoot.SetActive(false);
        }

        private void ApplyBreathBar()
        {
            if (_breathBarRoot == null)
            {
                return;
            }

            bool show = _isHidingMode && (_isHoldingBreath || _isGasping || _normalizedBreath < 0.99f);
            _breathBarRoot.SetActive(show);
            if (show && _breathFillImage != null)
            {
                _breathFillImage.fillAmount = Mathf.Clamp01(_normalizedBreath);
                _breathFillImage.color = _isGasping
                    ? new Color(0.92f, 0.30f, 0.28f, 0.95f)
                    : new Color(0.76f, 0.90f, 1f, 0.95f);
            }
        }

        private void Update()
        {
            if (_logic == null)
            {
                return;
            }

            _logic.Tick(Time.unscaledDeltaTime);
            ApplyToViews();
        }

        private void EnsureLogicInitialized()
        {
            if (_logic == null && GameManager.Instance != null && GameManager.Instance.Events != null)
            {
                _logic = new HUDStateLogic(
                    GameManager.Instance.Events,
                    staminaHideDelaySeconds,
                    staminaFadeSpeed,
                    toastFadeOutSeconds,
                    batteryBlinkFrequencyHz);
            }
        }

        private static void ConfigureNonBlockingCanvasGroup(CanvasGroup group)
        {
            if (group == null)
            {
                return;
            }

            group.interactable = false;
            group.blocksRaycasts = false;
        }

        private void ApplyToViews()
        {
            if (_logic == null)
            {
                return;
            }

            if (gameplayHudRoot != null && gameplayHudRoot != gameObject && gameplayHudRoot.activeSelf != _logic.IsGameplayHudVisible)
            {
                gameplayHudRoot.SetActive(_logic.IsGameplayHudVisible);
            }

            ApplyCrosshairAndPrompt();
            ApplyStamina();
            ApplyBattery();
            ApplyToast();
        }

        private void ApplyCrosshairAndPrompt()
        {
            if (crosshairImage != null)
            {
                bool targeting = _logic.IsTargetingInteractable;
                if (targeting && interactCrosshairSprite != null)
                {
                    crosshairImage.sprite = interactCrosshairSprite;
                }
                else if (!targeting && defaultCrosshairSprite != null)
                {
                    crosshairImage.sprite = defaultCrosshairSprite;
                }

                crosshairImage.color = targeting ? interactCrosshairColor : defaultCrosshairColor;
                crosshairImage.rectTransform.localScale = targeting
                    ? _crosshairBaseScale * interactCrosshairScale
                    : _crosshairBaseScale;
            }

            if (interactionPromptText != null)
            {
                bool showPrompt = _logic.IsTargetingInteractable && !string.IsNullOrEmpty(_logic.PromptText);
                if (interactionPromptText.gameObject.activeSelf != showPrompt)
                {
                    interactionPromptText.gameObject.SetActive(showPrompt);
                }

                if (showPrompt)
                {
                    interactionPromptText.text = _logic.PromptText;
                }
            }
        }

        private void ApplyStamina()
        {
            if (staminaCanvasGroup != null)
            {
                staminaCanvasGroup.alpha = _logic.StaminaAlpha;
            }

            if (staminaFillImage != null)
            {
                staminaFillImage.fillAmount = _logic.StaminaNormalized;
                staminaFillImage.color = _logic.IsStaminaExhausted ? staminaExhaustedColor : staminaNormalColor;
            }
        }

        private void ApplyBattery()
        {
            float normalized = _logic.BatteryPercent / 100f;
            bool warning = _logic.IsBatteryWarningActive;
            Color activeColor = warning
                ? (_logic.IsBatteryWarningBlinkOn ? batteryWarningColor : new Color(batteryWarningColor.r, batteryWarningColor.g, batteryWarningColor.b, 0.25f))
                : batteryNormalColor;

            if (batteryFillImage != null)
            {
                batteryFillImage.fillAmount = normalized;
                batteryFillImage.color = activeColor;
            }

            if (batteryIconImage != null)
            {
                batteryIconImage.color = activeColor;
            }

            if (batteryPercentText != null)
            {
                int displayPercent = Mathf.Clamp(Mathf.FloorToInt(_logic.BatteryPercent + 0.0001f), 0, 100);
                if (displayPercent != _lastDisplayedBatteryPercent)
                {
                    _lastDisplayedBatteryPercent = displayPercent;
                    batteryPercentText.text = displayPercent + "%";
                }
                batteryPercentText.color = activeColor;
            }
        }

        private void ApplyToast()
        {
            if (toastCanvasGroup != null)
            {
                toastCanvasGroup.alpha = _logic.ToastAlpha;
            }

            if (toastText != null)
            {
                toastText.text = _logic.ActiveToastMessage;
            }
        }
    }
}
