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
    /// Tab Quick-Inventory overlay inspired by Vietnamese horror UI (Tai Ương):
    /// Left column shows red header & selectable Items/Notes with crimson selection highlight;
    /// Right column previews the selected 3D model live via InspectionSystem's Overlay Camera.
    /// </summary>
    public sealed class QuickInventoryUI : MonoBehaviour
    {
        private static readonly Color SelectedBgColor = new Color(1f, 1f, 1f, 0.08f);
        private static readonly Color UnselectedBgColor = new Color(0f, 0f, 0f, 0f);
        private static readonly Color SelectedTextColor = new Color(0.98f, 0.98f, 0.96f, 1f);
        private static readonly Color UnselectedTextColor = new Color(0.72f, 0.72f, 0.70f, 0.52f);
        private static readonly Color TabActiveColor = new Color(0.98f, 0.98f, 0.96f, 1f);
        private static readonly Color TabInactiveColor = new Color(0.62f, 0.62f, 0.60f, 0.55f);

        [Header("Core References")]
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private GameObject panelRoot;

        [Header("Header & Tabs")]
        [SerializeField] private TMP_Text sectionTitleText;
        [SerializeField] private Button itemsTabButton;
        [SerializeField] private Button notesTabButton;
        [SerializeField] private Button caseBoardTabButton;
        [SerializeField] private TMP_Text itemsTabLabel;
        [SerializeField] private TMP_Text notesTabLabel;
        [SerializeField] private TMP_Text caseBoardTabLabel;

        [Header("Left List")]
        [SerializeField] private Transform listContainer;
        [SerializeField] private Button entryTemplateButton;
        [SerializeField] private TMP_Text emptyListText;

        [Header("Right 3D Preview & Details")]
        [SerializeField] private TMP_Text detailTitleText;
        [SerializeField] private TMP_Text detailDescriptionText;
        [SerializeField] private TMP_Text controlsHintText;
        [SerializeField] private Vector3 previewAnchorOffset = new Vector3(0.20f, 0.02f, 0.72f);

        private readonly List<GameObject> _spawnedEntries = new List<GameObject>();
        private readonly List<Image> _entryBackgrounds = new List<Image>();
        private readonly List<TMP_Text> _entryLabels = new List<TMP_Text>();

        private QuickInventoryLogic _logic;
        private CaseBoardLogic _caseBoard;
        private bool _subscribed;
        private int _toggledFrame = -1;
        private bool _isPointerDragging;

        // Runtime Tai Uong style paper viewer & backdrop
        private bool _layoutStyled;
        private bool _showNoteTranscript = true;
        private GameObject _notePaperRoot;
        private Image _notePaperImage;
        private TMP_Text _notePaperTranscriptText;
        private GameObject _noteTranscriptBackdrop;
        private Sprite _defaultPaperSprite;

        private void Awake()
        {
            if (itemsTabButton != null) itemsTabButton.onClick.AddListener(OnItemsTabClicked);
            if (notesTabButton != null) notesTabButton.onClick.AddListener(OnNotesTabClicked);
            EnsureCaseBoardTabButton();
            if (caseBoardTabButton != null) caseBoardTabButton.onClick.AddListener(OnCaseBoardTabClicked);
            if (entryTemplateButton != null) entryTemplateButton.gameObject.SetActive(false);

            EnsureTaiUongStyle();
            SetPanelVisible(false);
        }

        private void EnsureCaseBoardTabButton()
        {
            if (caseBoardTabButton != null || notesTabButton == null)
            {
                return;
            }

            GameObject clone = Instantiate(notesTabButton.gameObject, notesTabButton.transform.parent);
            clone.name = "Tab_CaseBoard";
            RectTransform rt = clone.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchoredPosition += new Vector2(145f, 0f);
            }

            caseBoardTabButton = clone.GetComponent<Button>();
            caseBoardTabLabel = clone.GetComponentInChildren<TMP_Text>(true);
            if (caseBoardTabLabel != null)
            {
                caseBoardTabLabel.text = "HỒ SƠ";
            }
        }

        private void OnEnable()
        {
            EnsureLogic();
            SubscribeEvents();
        }

        private void Start()
        {
            EnsureLogic();
            SubscribeEvents();
        }

        private void OnDisable()
        {
            UnsubscribeEvents();
            HidePreview();
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
            if (itemsTabButton != null) itemsTabButton.onClick.RemoveListener(OnItemsTabClicked);
            if (notesTabButton != null) notesTabButton.onClick.RemoveListener(OnNotesTabClicked);
            if (caseBoardTabButton != null) caseBoardTabButton.onClick.RemoveListener(OnCaseBoardTabClicked);
            _caseBoard?.Dispose();
            _caseBoard = null;
        }

        private void Update()
        {
            EnsureLogic();
            if (_logic == null || playerController == null || playerController.Input == null || GameManager.Instance == null)
            {
                return;
            }

            IPlayerInput input = playerController.Input;
            PlayerMode mode = GameManager.Instance.CurrentMode;

            if (Time.frameCount != _toggledFrame && input.InventoryTogglePressedThisFrame)
            {
                if (mode == PlayerMode.Exploring)
                {
                    OpenInventory(QuickInventoryTab.Items);
                    return;
                }

                if (mode == PlayerMode.ViewingInventory)
                {
                    CloseInventory();
                    return;
                }
            }

            if (mode != PlayerMode.ViewingInventory || !_logic.IsOpen)
            {
                return;
            }

            if (Time.frameCount != _toggledFrame && input.PauseOrBackPressedThisFrame)
            {
                CloseInventory();
                return;
            }

            if (Time.frameCount != _toggledFrame && _logic.ActiveTab == QuickInventoryTab.Notes && input.InteractPressedThisFrame)
            {
                _showNoteTranscript = !_showNoteTranscript;
                ApplyTranscriptVisibility();
                return;
            }

            // Allow smooth 3D rotation with left mouse drag while viewing items
            InspectionSystem insp = playerController.InspectionSystem;
            if (insp != null && _logic.ActiveTab == QuickInventoryTab.Items)
            {
                if (input.InspectRotateHeld)
                {
                    insp.RotateInlinePreview(input.LookX, input.LookY);
                }

                if (Mathf.Abs(input.InspectZoomDelta) > 0.01f)
                {
                    insp.ZoomInlinePreview(input.InspectZoomDelta);
                }
            }
        }

        public void OpenInventory(QuickInventoryTab tab)
        {
            EnsureLogic();
            if (_logic == null || !_logic.TryOpen(tab))
            {
                return;
            }

            _toggledFrame = Time.frameCount;
            SetPanelVisible(true);
            RefreshView();
        }

        public void CloseInventory()
        {
            if (_logic == null || !_logic.TryClose())
            {
                return;
            }

            _toggledFrame = Time.frameCount;
            HidePreview();
            SetPanelVisible(false);
        }

        private void OnItemsTabClicked()
        {
            if (_logic == null) return;
            _logic.SetTab(QuickInventoryTab.Items);
            RefreshView();
        }

        private void OnNotesTabClicked()
        {
            if (_logic == null) return;
            _logic.SetTab(QuickInventoryTab.Notes);
            RefreshView();
        }

        private void OnCaseBoardTabClicked()
        {
            if (_logic == null) return;
            _logic.SetTab(QuickInventoryTab.CaseBoard);
            RefreshView();
        }

        private void RefreshView()
        {
            if (_logic == null)
            {
                return;
            }

            EnsureTaiUongStyle();

            QuickInventoryTab tab = _logic.ActiveTab;
            if (sectionTitleText != null)
            {
                sectionTitleText.text = tab == QuickInventoryTab.Items ? "Vật Phẩm"
                    : (tab == QuickInventoryTab.Notes ? "Tài Liệu" : "Hồ Sơ");
            }
            if (itemsTabLabel != null) itemsTabLabel.color = tab == QuickInventoryTab.Items ? TabActiveColor : TabInactiveColor;
            if (notesTabLabel != null) notesTabLabel.color = tab == QuickInventoryTab.Notes ? TabActiveColor : TabInactiveColor;
            if (caseBoardTabLabel != null) caseBoardTabLabel.color = tab == QuickInventoryTab.CaseBoard ? TabActiveColor : TabInactiveColor;
            if (controlsHintText != null)
            {
                controlsHintText.text = tab == QuickInventoryTab.Items
                    ? "[Chuột trái] Xoay  ·  [Cuộn] Thu phóng  ·  [Tab / ESC] Đóng"
                    : (tab == QuickInventoryTab.Notes
                        ? "[E] Đọc / Ẩn chữ  ·  [Tab / ESC] Đóng"
                        : "[Chọn mục để xem hồ sơ điều tra]  ·  [Tab / ESC] Đóng");
            }

            ClearEntries();
            SetNotePaperVisible(false);

            if (tab == QuickInventoryTab.Items)
            {
                PopulateItems();
            }
            else if (tab == QuickInventoryTab.Notes)
            {
                PopulateNotes();
            }
            else
            {
                PopulateCaseBoard();
            }
        }

        private void PopulateCaseBoard()
        {
            HidePreview();
            IReadOnlyList<CaseBoardEntry> entries = _caseBoard != null ? _caseBoard.BuildEntries() : null;
            int count = entries != null ? entries.Count : 0;

            if (emptyListText != null)
            {
                emptyListText.gameObject.SetActive(count == 0);
                emptyListText.text = "Chưa có hồ sơ điều tra.";
            }

            if (count == 0)
            {
                SetDetailText(string.Empty, string.Empty);
                return;
            }

            _logic.SelectIndex(_logic.SelectedIndex, count);

            for (int i = 0; i < count; i++)
            {
                CaseBoardEntry entry = entries[i];
                int captured = i;
                CreateListEntry(entry.Title, i == _logic.SelectedIndex, () =>
                {
                    _logic.SelectIndex(captured, count);
                    ApplySelectionHighlight(captured);
                    SetDetailText(entry.Title, entry.Detail);
                });
            }

            CaseBoardEntry selected = entries[_logic.SelectedIndex];
            SetDetailText(selected.Title, selected.Detail);
        }

        private void PopulateItems()
        {
            InventoryManager inv = playerController != null ? playerController.InventoryManager : null;
            IReadOnlyList<string> itemIds = inv != null && inv.Model != null ? inv.Model.GetOwnedItemIds() : null;
            int count = itemIds != null ? itemIds.Count : 0;

            if (emptyListText != null)
            {
                emptyListText.gameObject.SetActive(count == 0);
                emptyListText.text = "Chưa nhặt vật phẩm nào.";
            }

            if (count == 0)
            {
                HidePreview();
                SetDetailText(string.Empty, "Hãy khám phá khu cư xá và sân vườn để thu thập vật phẩm.");
                return;
            }

            _logic.SelectIndex(_logic.SelectedIndex, count);

            for (int i = 0; i < count; i++)
            {
                string id = itemIds[i];
                ItemData data = inv.GetItemData(id);
                int qty = inv.Model.GetItemCount(id);
                string title = data != null ? data.DisplayName : id;
                if (qty > 1) title += "  (x" + qty + ")";

                int captured = i;
                CreateListEntry(title, i == _logic.SelectedIndex, () =>
                {
                    _logic.SelectIndex(captured, count);
                    UpdateItemSelection(inv, itemIds);
                });
            }

            UpdateItemSelection(inv, itemIds);
        }

        private void UpdateItemSelection(InventoryManager inv, IReadOnlyList<string> itemIds)
        {
            ApplySelectionHighlight(_logic.SelectedIndex);
            if (_logic.SelectedIndex < 0 || _logic.SelectedIndex >= itemIds.Count)
            {
                return;
            }

            string id = itemIds[_logic.SelectedIndex];
            ItemData data = inv.GetItemData(id);
            string title = data != null ? data.DisplayName : id;
            string desc = data != null ? data.Description : string.Empty;
            SetDetailText(title, desc);

            if (playerController != null && playerController.InspectionSystem != null)
            {
                GameObject prefab = data != null ? data.Prefab3D : null;
                playerController.InspectionSystem.ShowInlinePreview(prefab, previewAnchorOffset);
            }
        }

        private void PopulateNotes()
        {
            HidePreview();
            InventoryManager inv = playerController != null ? playerController.InventoryManager : null;
            IReadOnlyList<string> noteIds = inv != null && inv.Model != null ? inv.Model.CollectedNoteIds : null;
            int count = noteIds != null ? noteIds.Count : 0;

            if (emptyListText != null)
            {
                emptyListText.gameObject.SetActive(count == 0);
                emptyListText.text = "Chưa thu thập tài liệu nào.";
            }

            if (count == 0)
            {
                SetNotePaperVisible(false);
                SetDetailText(string.Empty, "Các ghi chép và sơ đồ bạn đọc sẽ được lưu tại đây.");
                return;
            }

            _logic.SelectIndex(_logic.SelectedIndex, count);

            for (int i = 0; i < count; i++)
            {
                string noteId = noteIds[i];
                NoteData data = inv.GetNoteData(noteId);
                string title = data != null ? data.Title : noteId;
                int captured = i;

                CreateListEntry(title, i == _logic.SelectedIndex, () =>
                {
                    _logic.SelectIndex(captured, count);
                    ApplySelectionHighlight(captured);
                    ShowNotePaperPreview(noteId, data);
                });
            }

            string selectedId = noteIds[_logic.SelectedIndex];
            NoteData selectedData = inv.GetNoteData(selectedId);
            ShowNotePaperPreview(selectedId, selectedData);
        }

        private void ShowNotePaperPreview(string noteId, NoteData noteData)
        {
            EnsureTaiUongStyle();
            SetDetailText(string.Empty, string.Empty);

            if (_notePaperRoot == null)
            {
                return;
            }

            SetNotePaperVisible(true);
            string title = noteData != null ? noteData.Title : noteId;
            string content = noteData != null ? noteData.Content : string.Empty;

            if (_notePaperImage != null)
            {
                Sprite paperSprite = noteData != null && noteData.Illustration != null
                    ? noteData.Illustration
                    : _defaultPaperSprite;
                _notePaperImage.sprite = paperSprite;
                _notePaperImage.color = noteData != null && noteData.Illustration != null
                    ? Color.white
                    : new Color(0.86f, 0.80f, 0.68f, 0.96f);
                _notePaperImage.preserveAspect = true;
            }

            if (_notePaperTranscriptText != null)
            {
                bool hasIllustration = noteData != null && noteData.Illustration != null;
                _notePaperTranscriptText.text = hasIllustration && string.IsNullOrWhiteSpace(content)
                    ? title
                    : $"{title}\n\n{content}";
            }

            ApplyTranscriptVisibility();
        }

        private void OpenNoteFromQuickInventory(string noteId, NoteData noteData)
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
                SetPanelVisible(false);
                if (AudioManager.Instance != null && noteData != null && noteData.OpenSfx != null)
                {
                    AudioManager.Instance.PlaySfx2D(noteData.OpenSfx);
                }
            }
        }

        private void CreateListEntry(string label, bool isSelected, UnityEngine.Events.UnityAction onClick)
        {
            if (listContainer == null || entryTemplateButton == null)
            {
                return;
            }

            Button btn = Instantiate(entryTemplateButton, listContainer);
            btn.gameObject.SetActive(true);
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(onClick);
            _spawnedEntries.Add(btn.gameObject);

            Image bg = btn.GetComponent<Image>();
            TMP_Text txt = btn.GetComponentInChildren<TMP_Text>(true);
            if (txt != null)
            {
                txt.text = label;
            }

            _entryBackgrounds.Add(bg);
            _entryLabels.Add(txt);
            SetEntryVisual(bg, txt, isSelected);
        }

        private void ApplySelectionHighlight(int selectedIndex)
        {
            for (int i = 0; i < _entryBackgrounds.Count; i++)
            {
                SetEntryVisual(_entryBackgrounds[i], _entryLabels[i], i == selectedIndex);
            }
        }

        private static void SetEntryVisual(Image bg, TMP_Text txt, bool selected)
        {
            if (bg != null) bg.color = selected ? SelectedBgColor : UnselectedBgColor;
            if (txt != null) txt.color = selected ? SelectedTextColor : UnselectedTextColor;
        }

        private void SetDetailText(string title, string desc)
        {
            if (detailTitleText != null) detailTitleText.text = title;
            if (detailDescriptionText != null) detailDescriptionText.text = desc;
        }

        private void ClearEntries()
        {
            for (int i = 0; i < _spawnedEntries.Count; i++)
            {
                if (_spawnedEntries[i] != null)
                {
                    Destroy(_spawnedEntries[i]);
                }
            }
            _spawnedEntries.Clear();
            _entryBackgrounds.Clear();
            _entryLabels.Clear();
        }

        private void HidePreview()
        {
            if (playerController != null && playerController.InspectionSystem != null)
            {
                playerController.InspectionSystem.HideInlinePreview();
            }
        }

        private void OnPlayerModeChanged(PlayerModeChangedEvent evt)
        {
            if (_logic == null)
            {
                return;
            }

            if (evt.CurrentMode == PlayerMode.ViewingInventory && _logic.IsOpen)
            {
                SetPanelVisible(true);
                RefreshView();
                return;
            }

            if (_logic.HandleExternalModeChanged(evt.CurrentMode))
            {
                HidePreview();
                SetPanelVisible(false);
            }
        }

        private void SetPanelVisible(bool visible)
        {
            if (panelRoot != null && panelRoot != gameObject && panelRoot.activeSelf != visible)
            {
                panelRoot.SetActive(visible);
            }
        }

        private void EnsureLogic()
        {
            if (_logic == null && GameManager.Instance != null && GameManager.Instance.ModeStateMachine != null)
            {
                _logic = new QuickInventoryLogic(GameManager.Instance.ModeStateMachine);
            }

            if (_caseBoard == null && GameManager.Instance != null && GameManager.Instance.Events != null)
            {
                _caseBoard = new CaseBoardLogic(GameManager.Instance.Events);
            }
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

        private void EnsureTaiUongStyle()
        {
            if (_layoutStyled || panelRoot == null)
            {
                return;
            }

            _layoutStyled = true;

            Image rootBg = panelRoot.GetComponent<Image>();
            if (rootBg != null)
            {
                rootBg.color = new Color(0.03f, 0.035f, 0.04f, 0.56f);
            }

            // Left semi-transparent dark column like Tai Uong
            GameObject leftCol = new GameObject("TaiUong_LeftSidebar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            leftCol.transform.SetParent(panelRoot.transform, false);
            leftCol.transform.SetAsFirstSibling();
            RectTransform leftRt = leftCol.GetComponent<RectTransform>();
            leftRt.anchorMin = new Vector2(0f, 0f);
            leftRt.anchorMax = new Vector2(0.34f, 1f);
            leftRt.offsetMin = Vector2.zero;
            leftRt.offsetMax = Vector2.zero;
            Image leftImg = leftCol.GetComponent<Image>();
            leftImg.color = new Color(0.02f, 0.025f, 0.03f, 0.62f);
            leftImg.raycastTarget = false;

            if (sectionTitleText != null)
            {
                sectionTitleText.color = new Color(0.96f, 0.96f, 0.94f, 1f);
                sectionTitleText.fontSize = 48f;
                sectionTitleText.fontStyle = FontStyles.Normal;
            }

            if (detailTitleText != null)
            {
                detailTitleText.color = new Color(0.95f, 0.93f, 0.88f, 0.92f);
                detailTitleText.fontSize = 24f;
                detailTitleText.outlineWidth = 0.2f;
                detailTitleText.outlineColor = new Color(0f, 0f, 0f, 0.9f);
            }

            if (detailDescriptionText != null)
            {
                detailDescriptionText.color = new Color(0.98f, 0.98f, 0.96f, 1f);
                detailDescriptionText.fontSize = 23f;
                detailDescriptionText.outlineWidth = 0.22f;
                detailDescriptionText.outlineColor = new Color(0f, 0f, 0f, 0.95f);
                if (detailDescriptionText.GetComponent<Shadow>() == null)
                {
                    Shadow s = detailDescriptionText.gameObject.AddComponent<Shadow>();
                    s.effectColor = new Color(0f, 0f, 0f, 0.85f);
                    s.effectDistance = new Vector2(1.5f, -1.5f);
                }
            }

            if (_defaultPaperSprite == null)
            {
                _defaultPaperSprite = CreateAgedPaperSprite();
            }

            // Right-side Note Paper Viewer (shown in Notes tab)
            _notePaperRoot = new GameObject("TaiUong_NotePaperView", typeof(RectTransform));
            _notePaperRoot.transform.SetParent(panelRoot.transform, false);
            RectTransform paperRootRt = _notePaperRoot.GetComponent<RectTransform>();
            paperRootRt.anchorMin = new Vector2(0.38f, 0.10f);
            paperRootRt.anchorMax = new Vector2(0.95f, 0.90f);
            paperRootRt.offsetMin = Vector2.zero;
            paperRootRt.offsetMax = Vector2.zero;

            GameObject imgGo = new GameObject("PaperImage", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            imgGo.transform.SetParent(_notePaperRoot.transform, false);
            RectTransform imgRt = imgGo.GetComponent<RectTransform>();
            imgRt.anchorMin = Vector2.zero;
            imgRt.anchorMax = Vector2.one;
            imgRt.offsetMin = Vector2.zero;
            imgRt.offsetMax = Vector2.zero;
            _notePaperImage = imgGo.GetComponent<Image>();
            _notePaperImage.preserveAspect = true;
            _notePaperImage.raycastTarget = false;

            _noteTranscriptBackdrop = new GameObject("TranscriptBackdrop", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            _noteTranscriptBackdrop.transform.SetParent(_notePaperRoot.transform, false);
            RectTransform tbRt = _noteTranscriptBackdrop.GetComponent<RectTransform>();
            tbRt.anchorMin = new Vector2(0.06f, 0.08f);
            tbRt.anchorMax = new Vector2(0.94f, 0.92f);
            tbRt.offsetMin = Vector2.zero;
            tbRt.offsetMax = Vector2.zero;
            Image tbImg = _noteTranscriptBackdrop.GetComponent<Image>();
            tbImg.color = new Color(0f, 0f, 0f, 0.34f);
            tbImg.raycastTarget = false;

            GameObject txtGo = new GameObject("TranscriptText", typeof(RectTransform));
            txtGo.transform.SetParent(_noteTranscriptBackdrop.transform, false);
            RectTransform txtRt = txtGo.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = new Vector2(28f, 24f);
            txtRt.offsetMax = new Vector2(-28f, -24f);

            _notePaperTranscriptText = txtGo.AddComponent<TextMeshProUGUI>();
            _notePaperTranscriptText.fontSize = 22f;
            _notePaperTranscriptText.color = new Color(0.99f, 0.99f, 0.98f, 1f);
            _notePaperTranscriptText.alignment = TextAlignmentOptions.MidlineLeft;
            _notePaperTranscriptText.textWrappingMode = TextWrappingModes.Normal;
            _notePaperTranscriptText.overflowMode = TextOverflowModes.Ellipsis;
            _notePaperTranscriptText.outlineWidth = 0.22f;
            _notePaperTranscriptText.outlineColor = new Color(0f, 0f, 0f, 0.95f);
            _notePaperTranscriptText.raycastTarget = false;

            Shadow paperShadow = txtGo.AddComponent<Shadow>();
            paperShadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
            paperShadow.effectDistance = new Vector2(1.5f, -1.5f);

            _notePaperRoot.SetActive(false);
        }

        private void SetNotePaperVisible(bool visible)
        {
            if (_notePaperRoot != null && _notePaperRoot.activeSelf != visible)
            {
                _notePaperRoot.SetActive(visible);
            }
        }

        private void ApplyTranscriptVisibility()
        {
            if (_noteTranscriptBackdrop != null && _noteTranscriptBackdrop.activeSelf != _showNoteTranscript)
            {
                _noteTranscriptBackdrop.SetActive(_showNoteTranscript);
            }
        }

        private static Sprite CreateAgedPaperSprite()
        {
            const int w = 256;
            const int h = 320;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "ProceduralAgedNotePaper",
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)h;
                for (int x = 0; x < w; x++)
                {
                    float nx = x / (float)w;
                    float edgeDist = Mathf.Min(Mathf.Min(nx, 1f - nx), Mathf.Min(ny, 1f - ny));
                    float vignette = Mathf.Clamp01(edgeDist * 5.5f);
                    float grain = Mathf.PerlinNoise(nx * 14f, ny * 14f) * 0.08f;
                    float ruledLine = (y % 22 == 0 && x > 22 && x < w - 22) ? -0.05f : 0f;
                    float r = Mathf.Clamp01(0.76f + grain + ruledLine - (1f - vignette) * 0.18f);
                    float g = Mathf.Clamp01(0.69f + grain * 0.9f + ruledLine - (1f - vignette) * 0.20f);
                    float b = Mathf.Clamp01(0.54f + grain * 0.7f + ruledLine - (1f - vignette) * 0.22f);
                    pixels[y * w + x] = new Color(r, g, b, 1f);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
