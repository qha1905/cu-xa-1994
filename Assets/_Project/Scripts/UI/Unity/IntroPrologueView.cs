using HorrorGame.Core;
using HorrorGame.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HorrorGame.UI
{
    /// <summary>
    /// Thin Unity view for IntroPrologueLogic: displays an atmospheric opening prologue
    /// introducing Hải, Bé Út, and the 1994 Cư Xá Bến Sen mystery on New Game.
    /// </summary>
    public sealed class IntroPrologueView : MonoBehaviour, ISaveable
    {
        private readonly IntroPrologueLogic _logic = new IntroPrologueLogic("dt_intro_prologue");
        private FirstPersonController _player;
        private GameObject _panelRoot;
        private CanvasGroup _canvasGroup;
        private TMP_Text _headerText;
        private TMP_Text _bodyText;
        private TMP_Text _hintText;
        private bool _fadingOut;

        public string UniqueId => _logic.UniqueId;

        private void Awake()
        {
            BuildUi();
            _panelRoot.SetActive(false);
        }

        private void Start()
        {
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.Register(this);
            }

            _player = FindFirstObjectByType<FirstPersonController>();

            // Small delay check: if SaveSystem already restored IsCompleted=true, TryStart returns false.
            if (!_logic.IsCompleted && _logic.TryStart())
            {
                _panelRoot.SetActive(true);
                _canvasGroup.alpha = 1f;
                SetPlayerControlEnabled(false);
                RefreshSlide();
            }
        }

        private void OnDestroy()
        {
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.Unregister(this);
            }
            SetPlayerControlEnabled(true);
        }

        private void Update()
        {
            if (_fadingOut)
            {
                _canvasGroup.alpha -= Time.deltaTime * 1.4f;
                if (_canvasGroup.alpha <= 0f)
                {
                    _fadingOut = false;
                    _panelRoot.SetActive(false);
                    SetPlayerControlEnabled(true);
                    PublishOpeningObjectiveHint();
                }
                return;
            }

            if (!_logic.IsActive)
            {
                return;
            }

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                _logic.Skip();
                BeginFadeOut();
                return;
            }

            bool advancePressed = (Keyboard.current != null &&
                                   (Keyboard.current.spaceKey.wasPressedThisFrame ||
                                    Keyboard.current.enterKey.wasPressedThisFrame)) ||
                                  (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);

            if (advancePressed)
            {
                _logic.Advance();
            }
            else
            {
                _logic.Tick(Time.deltaTime);
            }

            if (_logic.IsCompleted || !_logic.IsActive)
            {
                BeginFadeOut();
            }
            else
            {
                RefreshSlide();
            }
        }

        private void RefreshSlide()
        {
            IntroSlide slide = _logic.CurrentSlide;
            if (_headerText != null) _headerText.text = slide.Header;
            if (_bodyText != null) _bodyText.text = slide.Body;
        }

        private void BeginFadeOut()
        {
            _fadingOut = true;
            SetPlayerControlEnabled(true);
        }

        private void SetPlayerControlEnabled(bool enabled)
        {
            if (_player != null)
            {
                _player.enabled = enabled;
            }
        }

        private static void PublishOpeningObjectiveHint()
        {
            GameManager.Instance?.Events?.Publish(new SubtitleRequestedEvent(
                "Hải",
                "Lá thư nặc danh từ Phòng 301 và cuốn nhật ký của mẹ đang ở trên bàn... Mình nên xem qua trước.",
                5.5f,
                true));
        }

        public string CaptureStateJson()
        {
            return _logic.CaptureStateJson();
        }

        public void RestoreStateJson(string stateJson)
        {
            _logic.RestoreStateJson(stateJson);
            if (_logic.IsCompleted)
            {
                _fadingOut = false;
                if (_panelRoot != null) _panelRoot.SetActive(false);
                SetPlayerControlEnabled(true);
            }
        }

        private void BuildUi()
        {
            _panelRoot = new GameObject("IntroPrologue_Overlay");
            _panelRoot.transform.SetParent(transform, false);

            RectTransform rt = _panelRoot.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            _canvasGroup = _panelRoot.AddComponent<CanvasGroup>();
            Image bg = _panelRoot.AddComponent<Image>();
            bg.color = new Color(0.015f, 0.015f, 0.02f, 0.96f);
            bg.raycastTarget = true;

            // Header (Location / Character / Year)
            GameObject headerGo = new GameObject("PrologueHeader", typeof(RectTransform));
            headerGo.transform.SetParent(_panelRoot.transform, false);
            RectTransform hRt = headerGo.GetComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0.15f, 0.56f);
            hRt.anchorMax = new Vector2(0.85f, 0.66f);
            hRt.offsetMin = Vector2.zero;
            hRt.offsetMax = Vector2.zero;
            _headerText = headerGo.AddComponent<TextMeshProUGUI>();
            _headerText.fontSize = 26f;
            _headerText.fontStyle = FontStyles.Bold;
            _headerText.color = new Color(0.88f, 0.68f, 0.34f, 1f);
            _headerText.alignment = TextAlignmentOptions.Center;
            _headerText.raycastTarget = false;

            // Story Body
            GameObject bodyGo = new GameObject("PrologueBody", typeof(RectTransform));
            bodyGo.transform.SetParent(_panelRoot.transform, false);
            RectTransform bRt = bodyGo.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.14f, 0.32f);
            bRt.anchorMax = new Vector2(0.86f, 0.55f);
            bRt.offsetMin = Vector2.zero;
            bRt.offsetMax = Vector2.zero;
            _bodyText = bodyGo.AddComponent<TextMeshProUGUI>();
            _bodyText.fontSize = 28f;
            _bodyText.color = new Color(0.96f, 0.95f, 0.92f, 1f);
            _bodyText.alignment = TextAlignmentOptions.Center;
            _bodyText.textWrappingMode = TextWrappingModes.Normal;
            _bodyText.raycastTarget = false;

            // Controls Hint
            GameObject hintGo = new GameObject("PrologueHint", typeof(RectTransform));
            hintGo.transform.SetParent(_panelRoot.transform, false);
            RectTransform hiRt = hintGo.GetComponent<RectTransform>();
            hiRt.anchorMin = new Vector2(1f, 0f);
            hiRt.anchorMax = new Vector2(1f, 0f);
            hiRt.pivot = new Vector2(1f, 0f);
            hiRt.anchoredPosition = new Vector2(-42f, 34f);
            hiRt.sizeDelta = new Vector2(460f, 36f);
            _hintText = hintGo.AddComponent<TextMeshProUGUI>();
            _hintText.fontSize = 18f;
            _hintText.color = new Color(0.76f, 0.74f, 0.70f, 0.8f);
            _hintText.alignment = TextAlignmentOptions.Right;
            _hintText.text = "[Space / Chuột trái] Tiếp tục  ·  [ESC] Bỏ qua";
            _hintText.raycastTarget = false;
        }
    }
}
