using HorrorGame.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HorrorGame.UI
{
    /// <summary>
    /// Thin Unity view for ObjectiveTrackerLogic: renders a subtle top-left objective & witness counter
    /// in Exploring mode and hides during menus/inspection.
    /// </summary>
    public sealed class ObjectiveHUDView : MonoBehaviour
    {
        private GameObject _panelRoot;
        private TMP_Text _objectiveText;
        private TMP_Text _witnessText;
        private ObjectiveTrackerLogic _logic;
        private EventBus _events;

        private void Awake()
        {
            BuildUi();
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                _events = GameManager.Instance.Events;
                _logic = new ObjectiveTrackerLogic(_events);

                if (_events != null)
                {
                    _events.Subscribe<ObjectiveUpdatedEvent>(OnObjectiveUpdated);
                    _events.Subscribe<PlayerModeChangedEvent>(OnModeChanged);
                }

                if (SaveManager.Instance != null)
                {
                    SaveManager.Instance.Register(_logic);
                }

                _logic.PublishCurrent();
                UpdateVisibility(GameManager.Instance.CurrentMode);
            }
        }

        private void OnDestroy()
        {
            if (_events != null)
            {
                _events.Unsubscribe<ObjectiveUpdatedEvent>(OnObjectiveUpdated);
                _events.Unsubscribe<PlayerModeChangedEvent>(OnModeChanged);
            }

            if (SaveManager.Instance != null && _logic != null)
            {
                SaveManager.Instance.Unregister(_logic);
            }

            _logic?.Dispose();
            _logic = null;
        }

        private void OnObjectiveUpdated(ObjectiveUpdatedEvent evt)
        {
            if (_objectiveText != null)
            {
                _objectiveText.text = evt.ObjectiveText;
            }

            if (_witnessText != null)
            {
                _witnessText.text = $"Chứng nhân rối gỗ: {evt.WitnessCount}/{evt.WitnessTotal}";
            }
        }

        private void OnModeChanged(PlayerModeChangedEvent evt)
        {
            UpdateVisibility(evt.CurrentMode);
        }

        private void UpdateVisibility(PlayerMode mode)
        {
            if (_panelRoot != null)
            {
                _panelRoot.SetActive(mode == PlayerMode.Exploring);
            }
        }

        private void BuildUi()
        {
            _panelRoot = new GameObject("ObjectivePanel_HUD");
            _panelRoot.transform.SetParent(transform, false);

            RectTransform rt = _panelRoot.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(24f, -22f);
            rt.sizeDelta = new Vector2(460f, 68f);

            Image bg = _panelRoot.AddComponent<Image>();
            bg.color = new Color(0.05f, 0.05f, 0.06f, 0.56f);
            bg.raycastTarget = false;

            GameObject objGo = new GameObject("ObjectiveText");
            objGo.transform.SetParent(_panelRoot.transform, false);
            RectTransform objRt = objGo.AddComponent<RectTransform>();
            objRt.anchorMin = new Vector2(0f, 0.36f);
            objRt.anchorMax = new Vector2(1f, 0.96f);
            objRt.offsetMin = new Vector2(12f, 0f);
            objRt.offsetMax = new Vector2(-12f, -4f);

            _objectiveText = objGo.AddComponent<TextMeshProUGUI>();
            _objectiveText.fontSize = 16f;
            _objectiveText.fontStyle = FontStyles.Bold;
            _objectiveText.color = new Color(0.94f, 0.90f, 0.80f, 0.95f);
            _objectiveText.alignment = TextAlignmentOptions.TopLeft;
            _objectiveText.textWrappingMode = TextWrappingModes.Normal;
            _objectiveText.raycastTarget = false;

            GameObject witGo = new GameObject("WitnessText");
            witGo.transform.SetParent(_panelRoot.transform, false);
            RectTransform witRt = witGo.AddComponent<RectTransform>();
            witRt.anchorMin = new Vector2(0f, 0.04f);
            witRt.anchorMax = new Vector2(1f, 0.38f);
            witRt.offsetMin = new Vector2(12f, 4f);
            witRt.offsetMax = new Vector2(-12f, 0f);

            _witnessText = witGo.AddComponent<TextMeshProUGUI>();
            _witnessText.fontSize = 14f;
            _witnessText.color = new Color(0.86f, 0.34f, 0.28f, 0.95f);
            _witnessText.alignment = TextAlignmentOptions.BottomLeft;
            _witnessText.raycastTarget = false;
        }
    }
}
