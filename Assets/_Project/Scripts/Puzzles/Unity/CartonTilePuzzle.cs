using HorrorGame.Core;
using HorrorGame.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HorrorGame.Puzzles
{
    /// <summary>
    /// Thin Unity adapter for CartonTilePuzzleLogic (3x3 rotating carton puzzle behind iron bars, Tai Uong style).
    /// Click any tile with Left Mouse, press 1..9, or use WASD + Space/E to rotate 90 degrees. Press ESC to exit.
    /// </summary>
    public sealed class CartonTilePuzzle : BasePuzzle
    {
        [Header("Tile References (9 items, row-major 0..8)")]
        [SerializeField] private Transform[] tileTransforms = new Transform[CartonTilePuzzleLogic.TileCount];
        [SerializeField] private int[] initialRotations = { 1, 2, 3, 1, 2, 2, 3, 1, 2 };
        [SerializeField] private Transform cameraFocusPoint;
        [SerializeField] private Transform selectionHighlight;
        [SerializeField] private GameObject solvedRewardObject;
        [SerializeField] private AudioClip rotateSfx;
        [SerializeField] private AudioClip solvedSfx;
        [SerializeField] private string solvedSubtitle = "Các nét sơn đỏ ghép lại thành mốc giờ: 02:15.";

        private CartonTilePuzzleLogic _logic;
        private FirstPersonController _activePlayer;
        private Vector3 _savedPlayerPos;
        private Quaternion _savedPlayerRot;
        private Quaternion _savedPivotRot;
        private float _navCooldown;
        private float _exitTimer = -1f;
        private int _enteredFrame = -1;
        private Collider _outerCollider;

        public CartonTilePuzzleLogic Logic => _logic;

        protected override void InitializePuzzle()
        {
            _outerCollider = GetComponent<Collider>();
            EventBus events = GameManager.Instance != null ? GameManager.Instance.Events : null;
            _logic = new CartonTilePuzzleLogic(UniqueId, initialRotations, null, events, OnSolvedInternal);
            ApplyTileVisuals();
            UpdateSelectionVisual();
        }

        private void Update()
        {
            if (_logic == null || _activePlayer == null || Time.frameCount == _enteredFrame)
            {
                return;
            }

            if (_exitTimer > 0f)
            {
                _exitTimer -= Time.deltaTime;
                if (_exitTimer <= 0f)
                {
                    ExitPuzzleView();
                }
                return;
            }

            if (IsSolved || (GameManager.Instance != null && GameManager.Instance.CurrentMode != PlayerMode.SolvingPuzzle))
            {
                return;
            }

            IPlayerInput input = _activePlayer.Input;
            if (input != null && input.PauseOrBackPressedThisFrame)
            {
                ExitPuzzleView();
                return;
            }

            HandleMouseClick();
            HandleKeyboardInput(input);
        }

        private void HandleMouseClick()
        {
            if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame)
            {
                return;
            }

            Camera cam = _activePlayer != null ? _activePlayer.PlayerCamera : Camera.main;
            if (cam == null)
            {
                return;
            }

            Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
            if (!Physics.Raycast(ray, out RaycastHit hit, 8f))
            {
                return;
            }

            for (int i = 0; i < tileTransforms.Length; i++)
            {
                if (tileTransforms[i] != null && (hit.transform == tileTransforms[i] || hit.transform.IsChildOf(tileTransforms[i])))
                {
                    RotateTileAt(i);
                    break;
                }
            }
        }

        private void HandleKeyboardInput(IPlayerInput input)
        {
            if (Keyboard.current != null)
            {
                for (int i = 0; i < 9; i++)
                {
                    Key key = Key.Digit1 + i;
                    if (Keyboard.current[key].wasPressedThisFrame)
                    {
                        RotateTileAt(i);
                        return;
                    }
                }

                if (Keyboard.current.spaceKey.wasPressedThisFrame)
                {
                    RotateTileAt(_logic.SelectedTileIndex);
                    return;
                }
            }

            if (input != null && input.InteractPressedThisFrame)
            {
                RotateTileAt(_logic.SelectedTileIndex);
                return;
            }

            _navCooldown -= Time.deltaTime;
            if (_navCooldown > 0f || input == null)
            {
                return;
            }

            int dx = Mathf.Abs(input.MoveX) > 0.5f ? (input.MoveX > 0 ? 1 : -1) : 0;
            int dy = Mathf.Abs(input.MoveY) > 0.5f ? (input.MoveY > 0 ? -1 : 1) : 0;
            if (dx != 0 || dy != 0)
            {
                _navCooldown = 0.2f;
                _logic.MoveSelection(dx, dy);
                UpdateSelectionVisual();
                PublishHintSubtitle();
            }
        }

        private void RotateTileAt(int index)
        {
            if (_logic.RotateTile(index, 1))
            {
                ApplyTileVisuals();
                UpdateSelectionVisual();
                if (rotateSfx != null && AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlaySfx2D(rotateSfx, 0.8f);
                }

                if (!_logic.IsSolved)
                {
                    PublishHintSubtitle();
                }
            }
        }

        public override string GetInteractionPrompt()
        {
            if (IsSolved)
            {
                return string.Empty;
            }

            return _activePlayer != null
                ? "[Chuột trái / Space / 1-9] Xoay 90°  ·  [WASD] Chọn ô  ·  [ESC] Thoát"
                : "[E] Kiểm tra bảng bìa carton";
        }

        public override void Interact(FirstPersonController player)
        {
            if (IsSolved || player == null || !EnterPuzzle())
            {
                return;
            }

            _enteredFrame = Time.frameCount;
            _activePlayer = player;
            if (_outerCollider != null) _outerCollider.enabled = false;
            _savedPlayerPos = player.transform.position;
            _savedPlayerRot = player.transform.rotation;
            if (player.CameraPivot != null)
            {
                _savedPivotRot = player.CameraPivot.localRotation;
            }

            if (cameraFocusPoint != null)
            {
                player.SetCharacterControllerEnabled(false);
                player.TeleportTo(cameraFocusPoint.position, cameraFocusPoint.eulerAngles.y);
                if (player.CameraPivot != null)
                {
                    player.CameraPivot.localRotation = Quaternion.Euler(cameraFocusPoint.localEulerAngles.x, 0f, 0f);
                }
            }

            if (selectionHighlight != null)
            {
                selectionHighlight.gameObject.SetActive(true);
            }

            UpdateSelectionVisual();
            PublishHintSubtitle();
        }

        private void ExitPuzzleView()
        {
            if (_outerCollider != null && !IsSolved) _outerCollider.enabled = true;
            if (_activePlayer != null)
            {
                _activePlayer.TeleportTo(_savedPlayerPos, _savedPlayerRot.eulerAngles.y);
                if (_activePlayer.CameraPivot != null)
                {
                    _activePlayer.CameraPivot.localRotation = _savedPivotRot;
                }
                _activePlayer.SetCharacterControllerEnabled(true);
                _activePlayer = null;
            }

            if (selectionHighlight != null)
            {
                selectionHighlight.gameObject.SetActive(false);
            }

            GameManager.Instance?.Events?.Publish(new SubtitleRequestedEvent(string.Empty, string.Empty, 0.1f, true));
            ExitPuzzle();
        }

        private void PublishHintSubtitle()
        {
            int idx = _logic != null ? _logic.SelectedTileIndex + 1 : 1;
            string text = $"Mảnh {idx}/9  ·  [Chuột trái / Space / 1-9] Xoay 90°  ·  [WASD] Chọn ô  ·  [ESC] Thoát";
            GameManager.Instance?.Events?.Publish(new SubtitleRequestedEvent("Xếp bìa carton", text, 8f, true));
        }

        private void OnSolvedInternal()
        {
            if (solvedRewardObject != null)
            {
                solvedRewardObject.SetActive(true);
            }

            if (solvedSfx != null && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySfx2D(solvedSfx);
            }

            if (selectionHighlight != null)
            {
                selectionHighlight.gameObject.SetActive(false);
            }

            GameManager.Instance?.Events?.Publish(new SubtitleRequestedEvent("Suy nghĩ", solvedSubtitle, 4.5f, true));
            ApplyLocalSolvedState();
            _exitTimer = 1.2f;
        }

        private void ApplyTileVisuals()
        {
            if (_logic == null || tileTransforms == null)
            {
                return;
            }

            for (int i = 0; i < tileTransforms.Length && i < CartonTilePuzzleLogic.TileCount; i++)
            {
                Transform t = tileTransforms[i];
                if (t == null) continue;
                float angleZ = -_logic.GetTileRotation(i) * 90f;
                t.localRotation = Quaternion.Euler(0f, 0f, angleZ);
            }
        }

        private void UpdateSelectionVisual()
        {
            if (selectionHighlight == null || _logic == null || tileTransforms == null)
            {
                return;
            }

            int idx = _logic.SelectedTileIndex;
            if (idx >= 0 && idx < tileTransforms.Length && tileTransforms[idx] != null)
            {
                selectionHighlight.position = tileTransforms[idx].position + tileTransforms[idx].forward * -0.02f;
                selectionHighlight.rotation = tileTransforms[idx].parent != null
                    ? tileTransforms[idx].parent.rotation
                    : tileTransforms[idx].rotation;
            }
        }

        public override string CaptureStateJson()
        {
            return _logic != null ? _logic.CaptureStateJson() : string.Empty;
        }

        public override void RestoreStateJson(string stateJson)
        {
            if (_logic == null)
            {
                InitializePuzzle();
            }

            _logic?.RestoreStateJson(stateJson);
            ApplyTileVisuals();
            if (_logic != null && _logic.IsSolved)
            {
                if (solvedRewardObject != null) solvedRewardObject.SetActive(true);
                ApplyLocalSolvedState();
            }
        }
    }
}
