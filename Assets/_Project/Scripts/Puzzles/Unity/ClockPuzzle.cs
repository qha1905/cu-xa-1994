using HorrorGame.Core;
using HorrorGame.Player;
using UnityEngine;

namespace HorrorGame.Puzzles
{
    /// <summary>
    /// Thin Unity adapter for ClockPuzzleLogic (Room 301 Grandfather Clock, target 02:15).
    /// Supports A/D to switch Hour/Minute hand, W/S or Scroll to adjust, and ESC/E to exit.
    /// </summary>
    public sealed class ClockPuzzle : BasePuzzle
    {
        [Header("Clock Configuration")]
        [SerializeField] private int targetHour = 2;
        [SerializeField] private int targetMinute = 15;
        [SerializeField] private int initialHour = 12;
        [SerializeField] private int initialMinute;

        [Header("Scene References")]
        [SerializeField] private Transform cameraFocusPoint;
        [SerializeField] private Transform hourHandTransform;
        [SerializeField] private Transform minuteHandTransform;
        [SerializeField] private GameObject secretCompartmentReward;
        [SerializeField] private AudioClip tickSfx;
        [SerializeField] private AudioClip solvedSfx;

        private ClockPuzzleLogic _logic;
        private FirstPersonController _activePlayer;
        private Vector3 _savedPlayerPos;
        private Quaternion _savedPlayerRot;
        private Quaternion _savedPivotRot;
        private bool _editingHour = true;
        private float _inputCooldown;
        private int _enteredFrame = -1;

        public ClockPuzzleLogic Logic => _logic;

        protected override void InitializePuzzle()
        {
            EventBus events = GameManager.Instance != null ? GameManager.Instance.Events : null;
            _logic = new ClockPuzzleLogic(UniqueId, targetHour, targetMinute, initialHour, initialMinute, events, OnSolvedInternal);
            ApplyHandVisuals();
        }

        private void Update()
        {
            if (_logic == null || IsSolved || _activePlayer == null || Time.frameCount == _enteredFrame)
            {
                return;
            }

            if (GameManager.Instance != null && GameManager.Instance.CurrentMode != PlayerMode.SolvingPuzzle)
            {
                return;
            }

            IPlayerInput input = _activePlayer.Input;
            if (input == null)
            {
                return;
            }

            if (input.PauseOrBackPressedThisFrame)
            {
                ExitClockView();
                return;
            }

            _inputCooldown -= Time.deltaTime;
            if (_inputCooldown > 0f)
            {
                return;
            }

            if (Mathf.Abs(input.MoveX) > 0.5f)
            {
                _editingHour = !_editingHour;
                _inputCooldown = 0.22f;
                PlayTick();
                PublishClockHint();
                return;
            }

            int step = 0;
            if (input.MoveY > 0.5f || input.InspectZoomDelta > 0.1f) step = 1;
            else if (input.MoveY < -0.5f || input.InspectZoomDelta < -0.1f) step = -1;

            if (step != 0)
            {
                bool changed = _editingHour ? _logic.AdjustHour(step) : _logic.AdjustMinute(step);
                if (changed)
                {
                    _inputCooldown = 0.18f;
                    ApplyHandVisuals();
                    PlayTick();
                    PublishClockHint();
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
                ? "[A/D] Đổi kim  ·  [W/S] Chỉnh giờ (" + (_logic != null ? _logic.GetFormattedTime() : "12:00") + ")  ·  [ESC] Thoát"
                : "[E] Chỉnh Đồng hồ quả lắc";
        }

        public override void Interact(FirstPersonController player)
        {
            if (IsSolved || player == null || _activePlayer != null)
            {
                return;
            }

            if (!EnterPuzzle())
            {
                return;
            }

            _enteredFrame = Time.frameCount;
            _activePlayer = player;
            _savedPlayerPos = player.transform.position;
            _savedPlayerRot = player.transform.rotation;
            _savedPivotRot = player.CameraPivot != null ? player.CameraPivot.localRotation : Quaternion.identity;

            player.SetCharacterControllerEnabled(false);
            if (cameraFocusPoint != null)
            {
                player.transform.position = cameraFocusPoint.position;
                player.transform.rotation = cameraFocusPoint.rotation;
                if (player.CameraPivot != null)
                {
                    player.CameraPivot.localRotation = Quaternion.identity;
                }
            }

            PublishClockHint();
        }

        private void PublishClockHint()
        {
            if (_logic == null || IsSolved)
            {
                return;
            }

            EventBus events = GameManager.Instance != null ? GameManager.Instance.Events : null;
            string handName = _editingHour ? "KIM GIỜ" : "KIM PHÚT";
            events?.Publish(new SubtitleRequestedEvent(
                "Đồng hồ quả lắc",
                $"Đang chỉnh: {handName}  |  Giờ: {_logic.GetFormattedTime()}  |  [A/D] Đổi kim · [W/S] Xoay · [ESC] Thoát",
                4.5f,
                interrupt: true));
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

            _logic.RestoreStateJson(stateJson);
            if (_logic.IsSolved)
            {
                ApplyLocalSolvedState();
                if (secretCompartmentReward != null)
                {
                    secretCompartmentReward.SetActive(true);
                }
            }

            ApplyHandVisuals();
        }

        private void OnSolvedInternal()
        {
            if (AudioManager.Instance != null && solvedSfx != null)
            {
                AudioManager.Instance.PlaySfx3D(solvedSfx, transform.position);
            }

            if (secretCompartmentReward != null)
            {
                secretCompartmentReward.SetActive(true);
            }

            ApplyLocalSolvedState();
            ExitClockView();
        }

        private void ExitClockView()
        {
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

            ExitPuzzle();
        }

        private void ApplyHandVisuals()
        {
            if (_logic == null)
            {
                return;
            }

            if (hourHandTransform != null)
            {
                float hourAngle = (_logic.CurrentHour + _logic.CurrentMinute / 60f) * 30f;
                hourHandTransform.localRotation = Quaternion.Euler(0f, 0f, -hourAngle);
            }

            if (minuteHandTransform != null)
            {
                float minAngle = _logic.CurrentMinute * 6f;
                minuteHandTransform.localRotation = Quaternion.Euler(0f, 0f, -minAngle);
            }
        }

        private void PlayTick()
        {
            if (AudioManager.Instance != null && tickSfx != null)
            {
                AudioManager.Instance.PlaySfx3D(tickSfx, transform.position, 0.8f);
            }
        }
    }
}
