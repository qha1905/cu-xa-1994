using HorrorGame.Core;
using HorrorGame.Interaction;
using TMPro;
using UnityEngine;

namespace HorrorGame.UI
{
    /// <summary>
    /// Minimalist overlay shown during 3D inspection (PlayerMode.InspectingItem):
    /// displays red item title at top-left and rotation/pickup controls at bottom-right.
    /// </summary>
    public sealed class InspectionOverlayUI : MonoBehaviour
    {
        [SerializeField] private GameObject overlayRoot;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text controlsText;

        private bool _subscribed;

        private void Awake()
        {
            SetVisible(false);
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void Start()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void OnInspectionStateChanged(InspectionStateChangedEvent evt)
        {
            if (!evt.IsInspecting)
            {
                SetVisible(false);
                return;
            }

            if (titleText != null) titleText.text = evt.DisplayName;
            if (descriptionText != null) descriptionText.text = evt.Description;
            if (controlsText != null)
            {
                controlsText.text = evt.CanPickUp
                    ? "[Chuột trái] Xoay   ·   [Cuộn] Thu phóng   ·   [E] Nhặt   ·   [ESC] Bỏ xuống"
                    : "[Chuột trái] Xoay   ·   [Cuộn] Thu phóng   ·   [E / ESC] Đóng";
            }

            SetVisible(true);
        }

        private void SetVisible(bool visible)
        {
            if (overlayRoot != null && overlayRoot != gameObject && overlayRoot.activeSelf != visible)
            {
                overlayRoot.SetActive(visible);
            }
        }

        private void Subscribe()
        {
            if (_subscribed || GameManager.Instance == null || GameManager.Instance.Events == null)
            {
                return;
            }

            GameManager.Instance.Events.Subscribe<InspectionStateChangedEvent>(OnInspectionStateChanged);
            _subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!_subscribed)
            {
                return;
            }

            if (GameManager.Instance != null && GameManager.Instance.Events != null)
            {
                GameManager.Instance.Events.Unsubscribe<InspectionStateChangedEvent>(OnInspectionStateChanged);
            }
            _subscribed = false;
        }
    }
}
