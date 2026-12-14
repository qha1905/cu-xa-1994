using HorrorGame.Core;
using HorrorGame.Inventory;
using HorrorGame.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HorrorGame.UI
{
    /// <summary>
    /// Scrollable Vietnamese Note viewer using TMPro.
    /// Closes via UI button or E/ESC through IPlayerInput and returns to the prior PlayerMode (Exploring or Paused).
    /// </summary>
    public sealed class NoteUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private GameObject notePanelRoot;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text contentText;
        [SerializeField] private ScrollRect contentScrollRect;
        [SerializeField] private Image illustrationImage;
        [SerializeField] private Button closeButton;

        private bool _isOpen;
        private int _openedFrame = -1;
        private bool _subscribed;

        public bool IsOpen => _isOpen;

        private void Awake()
        {
            if (closeButton != null)
            {
                closeButton.onClick.AddListener(CloseNote);
            }

            SetPanelVisible(false);
        }

        private void OnEnable()
        {
            SubscribeEvents();
        }

        private void Start()
        {
            SubscribeEvents();
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(CloseNote);
            }
        }

        private void Update()
        {
            if (!_isOpen || Time.frameCount == _openedFrame)
            {
                return;
            }

            IPlayerInput input = playerController != null ? playerController.Input : null;
            if (input == null)
            {
                return;
            }

            if (input.PauseOrBackPressedThisFrame || input.InteractPressedThisFrame)
            {
                CloseNote();
            }
        }

        public void CloseNote()
        {
            if (!_isOpen)
            {
                return;
            }

            _isOpen = false;
            SetPanelVisible(false);

            if (GameManager.Instance != null && GameManager.Instance.CurrentMode == PlayerMode.ReadingNote)
            {
                GameManager.Instance.ReturnToPreviousMode();
            }
        }

        private void OnNoteOpenRequested(NoteOpenRequestedEvent evt)
        {
            if (titleText != null)
            {
                titleText.text = evt.Title;
            }

            if (contentText != null)
            {
                contentText.text = evt.Content;
            }

            Sprite illustration = null;
            if (playerController != null && playerController.InventoryManager != null)
            {
                NoteData data = playerController.InventoryManager.GetNoteData(evt.NoteId);
                if (data != null)
                {
                    illustration = data.Illustration;
                }
            }

            bool hasIllustration = illustration != null && illustrationImage != null;
            if (illustrationImage != null)
            {
                illustrationImage.gameObject.SetActive(hasIllustration);
                if (hasIllustration)
                {
                    illustrationImage.sprite = illustration;
                    illustrationImage.preserveAspect = true;
                }
            }

            if (contentScrollRect != null)
            {
                contentScrollRect.gameObject.SetActive(!hasIllustration);
            }

            _isOpen = true;
            _openedFrame = Time.frameCount;
            SetPanelVisible(true);

            if (!hasIllustration && contentScrollRect != null)
            {
                Canvas.ForceUpdateCanvases();
                contentScrollRect.verticalNormalizedPosition = 1f;
            }
        }

        private void OnPlayerModeChanged(PlayerModeChangedEvent evt)
        {
            if (_isOpen && evt.CurrentMode != PlayerMode.ReadingNote)
            {
                _isOpen = false;
                SetPanelVisible(false);
            }
        }

        private void SetPanelVisible(bool visible)
        {
            if (notePanelRoot == null)
            {
                return;
            }

            if (notePanelRoot == gameObject)
            {
                Debug.LogWarning("[NoteUI] notePanelRoot should reference a child panel GameObject rather than the NoteUI controller itself.", this);
                return;
            }

            if (notePanelRoot.activeSelf != visible)
            {
                notePanelRoot.SetActive(visible);
            }
        }

        private void SubscribeEvents()
        {
            if (_subscribed || GameManager.Instance == null || GameManager.Instance.Events == null)
            {
                return;
            }

            GameManager.Instance.Events.Subscribe<NoteOpenRequestedEvent>(OnNoteOpenRequested);
            GameManager.Instance.Events.Subscribe<PlayerModeChangedEvent>(OnPlayerModeChanged);
            _subscribed = true;
        }

        private void UnsubscribeEvents()
        {
            if (!_subscribed)
            {
                return;
            }

            if (GameManager.Instance != null && GameManager.Instance.Events != null)
            {
                GameManager.Instance.Events.Unsubscribe<NoteOpenRequestedEvent>(OnNoteOpenRequested);
                GameManager.Instance.Events.Unsubscribe<PlayerModeChangedEvent>(OnPlayerModeChanged);
            }
            _subscribed = false;
        }
    }
}
