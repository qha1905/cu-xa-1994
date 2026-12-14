using System.Collections.Generic;
using HorrorGame.Core;
using HorrorGame.Interaction;
using HorrorGame.Inventory;
using HorrorGame.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HorrorGame.UI
{
    /// <summary>
    /// Pause menu activated by ESC in Exploring mode. Provides Resume, Save/Load, CollectedNotes browser
    /// (re-opening NoteUI), Inventory browser (launching 3D InspectionSystem), 3-channel audio & mouse
    /// sensitivity sliders (persisted via PlayerPrefs), Back navigation to MainPanel, and Quit.
    /// </summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        private enum SubPanel
        {
            Main = 0,
            CollectedNotes = 1,
            Inventory = 2,
            Settings = 3
        }

        [Header("Player Reference")]
        [SerializeField] private FirstPersonController playerController;

        [Header("Root & Sub-Panels")]
        [SerializeField] private GameObject pauseRoot;
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private GameObject notesPanel;
        [SerializeField] private GameObject inventoryPanel;
        [SerializeField] private GameObject settingsPanel;

        [Header("Navigation & Action Buttons")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button saveButton;
        [SerializeField] private Button loadButton;
        [SerializeField] private Button notesTabButton;
        [SerializeField] private Button inventoryTabButton;
        [SerializeField] private Button settingsTabButton;
        [SerializeField] private Button[] backToMainButtons;
        [SerializeField] private Button quitButton;

        [Header("CollectedNotes List")]
        [SerializeField] private Transform notesListContainer;
        [SerializeField] private Button noteEntryPrefab;
        [SerializeField] private TMP_Text notesEmptyText;

        [Header("Inventory List")]
        [SerializeField] private Transform inventoryListContainer;
        [SerializeField] private Button inventoryEntryPrefab;
        [SerializeField] private TMP_Text inventoryEmptyText;
        [SerializeField] private TMP_Text itemDescriptionText;

        [Header("Settings Sliders")]
        [SerializeField] private Slider masterVolumeSlider;
        [SerializeField] private Slider sfxVolumeSlider;
        [SerializeField] private Slider ambientVolumeSlider;
        [SerializeField] private Slider mouseSensitivitySlider;
        [SerializeField] private TMP_Text mouseSensitivityValueText;

        private readonly List<GameObject> _spawnedNoteEntries = new List<GameObject>();
        private readonly List<GameObject> _spawnedInventoryEntries = new List<GameObject>();

        private SubPanel _activePanel = SubPanel.Main;
        private bool _subscribed;
        private int _lastModeExitFrame = -1;

        private void Awake()
        {
            WireButtons();
            WireSliders();
            SetPauseVisible(false);
        }

        private void OnEnable()
        {
            SubscribeEvents();
        }

        private void Start()
        {
            SubscribeEvents();
            SyncSlidersFromSettings();
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
            UnwireButtons();
            UnwireSliders();
        }

        private void Update()
        {
            if (GameManager.Instance == null || playerController == null || playerController.Input == null)
            {
                return;
            }

            if (!playerController.Input.PauseOrBackPressedThisFrame)
            {
                return;
            }

            // Avoid toggling PauseMenu on the exact frame ESC was consumed to close NoteUI, Inspection, or Padlock.
            if (Time.frameCount == _lastModeExitFrame)
            {
                return;
            }

            PlayerMode mode = GameManager.Instance.CurrentMode;
            if (mode == PlayerMode.Exploring)
            {
                GameManager.Instance.TogglePause();
            }
            else if (mode == PlayerMode.Paused)
            {
                if (_activePanel != SubPanel.Main)
                {
                    ShowMainPanel();
                }
                else
                {
                    GameManager.Instance.TogglePause();
                }
            }
        }

        public void ShowMainPanel()
        {
            SetActiveSubPanel(SubPanel.Main);
        }

        public void ShowCollectedNotesPanel()
        {
            SetActiveSubPanel(SubPanel.CollectedNotes);
            RebuildCollectedNotesList();
        }

        public void ShowInventoryPanel()
        {
            SetActiveSubPanel(SubPanel.Inventory);
            RebuildInventoryList();
        }

        public void ShowSettingsPanel()
        {
            SetActiveSubPanel(SubPanel.Settings);
            SyncSlidersFromSettings();
        }

        public void OnResumeClicked()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.TrySetMode(PlayerMode.Exploring);
            }
        }

        public void OnSaveClicked()
        {
            if (SaveManager.Instance == null)
            {
                return;
            }

            bool saved = SaveManager.Instance.SaveGame();
            PublishToast(saved ? "Đã lưu trò chơi." : "Lưu trò chơi thất bại.");
            RefreshLoadButtonState();
        }

        public void OnLoadClicked()
        {
            if (SaveManager.Instance == null)
            {
                return;
            }

            bool loaded = SaveManager.Instance.LoadGame();
            PublishToast(loaded ? "Đã tải bản lưu." : "Chưa có bản lưu nào.");
        }

        public void OnQuitClicked()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnPlayerModeChanged(PlayerModeChangedEvent evt)
        {
            bool returnedFromOverlayMode =
                evt.PreviousMode == PlayerMode.ReadingNote ||
                evt.PreviousMode == PlayerMode.InspectingItem ||
                evt.PreviousMode == PlayerMode.SolvingPuzzle ||
                evt.PreviousMode == PlayerMode.ViewingInventory;

            if (returnedFromOverlayMode)
            {
                _lastModeExitFrame = Time.frameCount;
            }

            if (evt.CurrentMode == PlayerMode.Paused)
            {
                SetPauseVisible(true);
                RefreshLoadButtonState();
                SyncSlidersFromSettings();

                if (evt.PreviousMode == PlayerMode.Exploring)
                {
                    SetActiveSubPanel(SubPanel.Main);
                }
                else
                {
                    SetActiveSubPanel(_activePanel);
                    if (_activePanel == SubPanel.CollectedNotes)
                    {
                        RebuildCollectedNotesList();
                    }
                    else if (_activePanel == SubPanel.Inventory)
                    {
                        RebuildInventoryList();
                    }
                }
            }
            else
            {
                SetPauseVisible(false);
            }
        }

        private void SetPauseVisible(bool visible)
        {
            if (pauseRoot == null)
            {
                return;
            }

            if (pauseRoot == gameObject)
            {
                Debug.LogWarning("[PauseMenu] pauseRoot should reference a child panel GameObject rather than the PauseMenu controller itself.", this);
                return;
            }

            if (pauseRoot.activeSelf != visible)
            {
                pauseRoot.SetActive(visible);
            }
        }

        private void SetActiveSubPanel(SubPanel panel)
        {
            _activePanel = panel;
            if (mainPanel != null) mainPanel.SetActive(panel == SubPanel.Main);
            if (notesPanel != null) notesPanel.SetActive(panel == SubPanel.CollectedNotes);
            if (inventoryPanel != null) inventoryPanel.SetActive(panel == SubPanel.Inventory);
            if (settingsPanel != null) settingsPanel.SetActive(panel == SubPanel.Settings);
        }

        private void RefreshLoadButtonState()
        {
            if (loadButton != null && SaveManager.Instance != null)
            {
                loadButton.interactable = SaveManager.Instance.HasSave();
            }
        }

        private void RebuildCollectedNotesList()
        {
            ClearEntries(_spawnedNoteEntries);

            InventoryManager inv = playerController != null ? playerController.InventoryManager : null;
            IReadOnlyList<string> noteIds = inv != null && inv.Model != null
                ? inv.Model.CollectedNoteIds
                : null;

            bool hasNotes = noteIds != null && noteIds.Count > 0;
            if (notesEmptyText != null)
            {
                notesEmptyText.gameObject.SetActive(!hasNotes);
                if (!hasNotes)
                {
                    notesEmptyText.text = "Chưa thu thập tài liệu nào.";
                }
            }

            if (!hasNotes || notesListContainer == null || noteEntryPrefab == null)
            {
                return;
            }

            for (int i = 0; i < noteIds.Count; i++)
            {
                string noteId = noteIds[i];
                NoteData noteData = inv.GetNoteData(noteId);
                string label = noteData != null ? noteData.Title : noteId;

                Button entry = Instantiate(noteEntryPrefab, notesListContainer);
                entry.gameObject.SetActive(true);
                _spawnedNoteEntries.Add(entry.gameObject);

                TMP_Text labelText = entry.GetComponentInChildren<TMP_Text>();
                if (labelText != null)
                {
                    labelText.text = label;
                }

                NoteData capturedNote = noteData;
                string capturedId = noteId;
                entry.onClick.AddListener(() => OpenCollectedNote(capturedId, capturedNote));
            }
        }

        private void OpenCollectedNote(string noteId, NoteData noteData)
        {
            if (GameManager.Instance == null || GameManager.Instance.ModeStateMachine == null)
            {
                return;
            }

            InventoryModel model = playerController != null && playerController.InventoryManager != null
                ? playerController.InventoryManager.Model
                : null;

            var reader = new NoteReadLogic(GameManager.Instance.ModeStateMachine, model, GameManager.Instance.Events);
            string title = noteData != null ? noteData.Title : noteId;
            string content = noteData != null ? noteData.Content : string.Empty;

            if (reader.TryOpenNote(noteId, title, content))
            {
                if (AudioManager.Instance != null && noteData != null && noteData.OpenSfx != null)
                {
                    AudioManager.Instance.PlaySfx2D(noteData.OpenSfx);
                }
            }
        }

        private void RebuildInventoryList()
        {
            ClearEntries(_spawnedInventoryEntries);

            if (itemDescriptionText != null)
            {
                itemDescriptionText.text = string.Empty;
            }

            InventoryManager inv = playerController != null ? playerController.InventoryManager : null;
            IReadOnlyList<string> itemIds = inv != null && inv.Model != null
                ? inv.Model.GetOwnedItemIds()
                : null;

            bool hasItems = itemIds != null && itemIds.Count > 0;
            if (inventoryEmptyText != null)
            {
                inventoryEmptyText.gameObject.SetActive(!hasItems);
                if (!hasItems)
                {
                    inventoryEmptyText.text = "Hành trang đang trống.";
                }
            }

            if (!hasItems || inventoryListContainer == null || inventoryEntryPrefab == null)
            {
                return;
            }

            for (int i = 0; i < itemIds.Count; i++)
            {
                string itemId = itemIds[i];
                int count = inv.GetItemCount(itemId);
                ItemData itemData = inv.GetItemData(itemId);
                string displayName = itemData != null ? itemData.DisplayName : itemId;
                string inspectHint = itemData != null && itemData.IsInspectable ? " [Soi 3D]" : string.Empty;
                string label = count > 1
                    ? displayName + " x" + count + inspectHint
                    : displayName + inspectHint;

                Button entry = Instantiate(inventoryEntryPrefab, inventoryListContainer);
                entry.gameObject.SetActive(true);
                _spawnedInventoryEntries.Add(entry.gameObject);

                TMP_Text labelText = entry.GetComponentInChildren<TMP_Text>();
                if (labelText != null)
                {
                    labelText.text = label;
                }

                ItemData capturedItem = itemData;
                string capturedName = displayName;
                entry.onClick.AddListener(() => OnInventoryItemClicked(capturedItem, capturedName));
            }
        }

        private void OnInventoryItemClicked(ItemData itemData, string fallbackName)
        {
            if (itemDescriptionText != null)
            {
                itemDescriptionText.text = itemData != null && !string.IsNullOrWhiteSpace(itemData.Description)
                    ? itemData.Description
                    : fallbackName;
            }

            if (itemData != null && itemData.IsInspectable && playerController != null && playerController.InspectionSystem != null)
            {
                playerController.InspectionSystem.InspectInventoryItem(itemData);
            }
        }

        private void SyncSlidersFromSettings()
        {
            if (AudioManager.Instance != null)
            {
                if (masterVolumeSlider != null) masterVolumeSlider.SetValueWithoutNotify(AudioManager.Instance.GetVolume(AudioChannel.Master));
                if (sfxVolumeSlider != null) sfxVolumeSlider.SetValueWithoutNotify(AudioManager.Instance.GetVolume(AudioChannel.SFX));
                if (ambientVolumeSlider != null) ambientVolumeSlider.SetValueWithoutNotify(AudioManager.Instance.GetVolume(AudioChannel.Ambient));
            }

            if (playerController != null && mouseSensitivitySlider != null)
            {
                float sensitivity = playerController.GetMouseSensitivity();
                mouseSensitivitySlider.SetValueWithoutNotify(sensitivity);
                UpdateSensitivityLabel(sensitivity);
            }
        }

        private void OnMasterVolumeChanged(float value)
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SetVolume(AudioChannel.Master, value);
            }
        }

        private void OnSfxVolumeChanged(float value)
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SetVolume(AudioChannel.SFX, value);
            }
        }

        private void OnAmbientVolumeChanged(float value)
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SetVolume(AudioChannel.Ambient, value);
            }
        }

        private void OnMouseSensitivityChanged(float value)
        {
            UpdateSensitivityLabel(value);
            if (playerController != null)
            {
                playerController.SetMouseSensitivity(value);
            }
        }

        private void UpdateSensitivityLabel(float value)
        {
            if (mouseSensitivityValueText != null)
            {
                mouseSensitivityValueText.text = value.ToString("0.00");
            }
        }

        private void PublishToast(string message)
        {
            if (GameManager.Instance != null && GameManager.Instance.Events != null)
            {
                GameManager.Instance.Events.Publish(new ToastNotificationEvent(message));
            }
        }

        private static void ClearEntries(List<GameObject> entries)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i] != null)
                {
                    Destroy(entries[i]);
                }
            }
            entries.Clear();
        }

        private void WireButtons()
        {
            if (resumeButton != null) resumeButton.onClick.AddListener(OnResumeClicked);
            if (saveButton != null) saveButton.onClick.AddListener(OnSaveClicked);
            if (loadButton != null) loadButton.onClick.AddListener(OnLoadClicked);
            if (notesTabButton != null) notesTabButton.onClick.AddListener(ShowCollectedNotesPanel);
            if (inventoryTabButton != null) inventoryTabButton.onClick.AddListener(ShowInventoryPanel);
            if (settingsTabButton != null) settingsTabButton.onClick.AddListener(ShowSettingsPanel);
            if (quitButton != null) quitButton.onClick.AddListener(OnQuitClicked);

            if (backToMainButtons != null)
            {
                for (int i = 0; i < backToMainButtons.Length; i++)
                {
                    if (backToMainButtons[i] != null)
                    {
                        backToMainButtons[i].onClick.AddListener(ShowMainPanel);
                    }
                }
            }
        }

        private void UnwireButtons()
        {
            if (resumeButton != null) resumeButton.onClick.RemoveListener(OnResumeClicked);
            if (saveButton != null) saveButton.onClick.RemoveListener(OnSaveClicked);
            if (loadButton != null) loadButton.onClick.RemoveListener(OnLoadClicked);
            if (notesTabButton != null) notesTabButton.onClick.RemoveListener(ShowCollectedNotesPanel);
            if (inventoryTabButton != null) inventoryTabButton.onClick.RemoveListener(ShowInventoryPanel);
            if (settingsTabButton != null) settingsTabButton.onClick.RemoveListener(ShowSettingsPanel);
            if (quitButton != null) quitButton.onClick.RemoveListener(OnQuitClicked);

            if (backToMainButtons != null)
            {
                for (int i = 0; i < backToMainButtons.Length; i++)
                {
                    if (backToMainButtons[i] != null)
                    {
                        backToMainButtons[i].onClick.RemoveListener(ShowMainPanel);
                    }
                }
            }
        }

        private void WireSliders()
        {
            if (masterVolumeSlider != null) masterVolumeSlider.onValueChanged.AddListener(OnMasterVolumeChanged);
            if (sfxVolumeSlider != null) sfxVolumeSlider.onValueChanged.AddListener(OnSfxVolumeChanged);
            if (ambientVolumeSlider != null) ambientVolumeSlider.onValueChanged.AddListener(OnAmbientVolumeChanged);
            if (mouseSensitivitySlider != null) mouseSensitivitySlider.onValueChanged.AddListener(OnMouseSensitivityChanged);
        }

        private void UnwireSliders()
        {
            if (masterVolumeSlider != null) masterVolumeSlider.onValueChanged.RemoveListener(OnMasterVolumeChanged);
            if (sfxVolumeSlider != null) sfxVolumeSlider.onValueChanged.RemoveListener(OnSfxVolumeChanged);
            if (ambientVolumeSlider != null) ambientVolumeSlider.onValueChanged.RemoveListener(OnAmbientVolumeChanged);
            if (mouseSensitivitySlider != null) mouseSensitivitySlider.onValueChanged.RemoveListener(OnMouseSensitivityChanged);
        }

        private void SubscribeEvents()
        {
            if (_subscribed || GameManager.Instance == null || GameManager.Instance.Events == null)
            {
                return;
            }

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
                GameManager.Instance.Events.Unsubscribe<PlayerModeChangedEvent>(OnPlayerModeChanged);
            }
            _subscribed = false;
        }
    }
}
