using HorrorGame.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HorrorGame.UI
{
    /// <summary>
    /// Thin Unity view for SubtitleLogic: displays bottom-center Vietnamese subtitles
    /// with a semi-transparent backdrop, automatically hiding when empty or paused.
    /// </summary>
    public sealed class SubtitleHUDView : MonoBehaviour
    {
        private readonly SubtitleLogic _logic = new SubtitleLogic();
        private GameObject _panelRoot;
        private TMP_Text _subtitleText;
        private EventBus _events;
        private bool _isPaused;

        private void Awake()
        {
            BuildUi();
            _panelRoot.SetActive(false);
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                _events = GameManager.Instance.Events;
                if (_events != null)
                {
                    _events.Subscribe<SubtitleRequestedEvent>(OnSubtitleRequested);
                    _events.Subscribe<PlayerModeChangedEvent>(OnModeChanged);
                }

                _isPaused = GameManager.Instance.CurrentMode == PlayerMode.Paused;
            }
        }

        private void OnDestroy()
        {
            if (_events != null)
            {
                _events.Unsubscribe<SubtitleRequestedEvent>(OnSubtitleRequested);
                _events.Unsubscribe<PlayerModeChangedEvent>(OnModeChanged);
            }
        }

        private void Update()
        {
            if (!_isPaused)
            {
                _logic.Tick(Time.deltaTime);
            }

            RefreshView();
        }

        private void OnSubtitleRequested(SubtitleRequestedEvent evt)
        {
            _logic.Enqueue(evt.Speaker, evt.Text, evt.DurationSeconds, evt.Interrupt);
            RefreshView();
        }

        private void OnModeChanged(PlayerModeChangedEvent evt)
        {
            _isPaused = evt.CurrentMode == PlayerMode.Paused;
            if (evt.CurrentMode == PlayerMode.ReadingNote || evt.CurrentMode == PlayerMode.ViewingInventory)
            {
                _logic.Clear();
            }

            RefreshView();
        }

        private void RefreshView()
        {
            if (_panelRoot == null)
            {
                return;
            }

            bool show = !_isPaused && _logic.HasActiveSubtitle;
            _panelRoot.SetActive(show);
            if (show && _subtitleText != null)
            {
                string speaker = _logic.CurrentSpeaker;
                _subtitleText.text = string.IsNullOrEmpty(speaker)
                    ? _logic.CurrentText
                    : $"<color=#E6B86A><b>{speaker}:</b></color> {_logic.CurrentText}";
            }
        }

        private void BuildUi()
        {
            _panelRoot = new GameObject("SubtitlePanel_HUD");
            _panelRoot.transform.SetParent(transform, false);

            RectTransform rt = _panelRoot.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 36f);
            rt.sizeDelta = new Vector2(820f, 76f);

            Image bg = _panelRoot.AddComponent<Image>();
            bg.color = new Color(0.03f, 0.03f, 0.04f, 0.68f);
            bg.raycastTarget = false;

            GameObject txtGo = new GameObject("SubtitleText");
            txtGo.transform.SetParent(_panelRoot.transform, false);
            RectTransform txtRt = txtGo.AddComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = new Vector2(18f, 8f);
            txtRt.offsetMax = new Vector2(-18f, -8f);

            _subtitleText = txtGo.AddComponent<TextMeshProUGUI>();
            _subtitleText.fontSize = 20f;
            _subtitleText.color = new Color(0.96f, 0.94f, 0.89f, 1f);
            _subtitleText.alignment = TextAlignmentOptions.Center;
            _subtitleText.textWrappingMode = TextWrappingModes.Normal;
            _subtitleText.raycastTarget = false;
        }
    }
}
