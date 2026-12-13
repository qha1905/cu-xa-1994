using System;
using System.Collections;
using HorrorGame.Core;
using HorrorGame.Player;
using UnityEngine;

namespace HorrorGame.Puzzles
{
    /// <summary>
    /// 4-digit combination padlock puzzle with smooth camera focus Lerp, mouse click/scroll wheel input,
    /// keyboard A/D/W/S/ESC controls via IPlayerInput, preserved digits on exit, and auto-save on solve.
    /// </summary>
    public sealed class PadlockPuzzle : BasePuzzle
    {
        [Header("Padlock Settings")]
        [SerializeField] private string targetCode = "1994";
        [SerializeField] private string interactionPrompt = "[E] Mở ổ khóa số";

        [Header("Camera & 3D Wheels")]
        [SerializeField] private Transform cameraFocusPoint;
        [SerializeField] private Transform[] wheelTransforms = new Transform[PadlockLogic.WheelCount];
        [SerializeField] private Vector3 wheelRotationAxis = Vector3.right;
        [SerializeField] private float degreesPerDigit = 36f;
        [SerializeField] private float wheelRotateSpeed = 12f;
        [SerializeField] private float cameraLerpDuration = 0.4f;
        [SerializeField] private LayerMask wheelRaycastMask = ~0;

        [Header("Solved Visual (Optional)")]
        [SerializeField] private Transform shackleTransform;
        [SerializeField] private Vector3 shackleOpenLocalOffset = new Vector3(0f, 0.04f, 0f);

        [Header("Audio (3D Spatial)")]
        [SerializeField] private AudioClip wheelClickSfx;
        [SerializeField] private AudioClip unlockSfx;

        private PadlockLogic _logic;
        private Quaternion[] _wheelBaseRotations;
        private Vector3 _shackleClosedLocalPos;

        private FirstPersonController _activePlayer;
        private Camera _activeCamera;
        private Vector3 _originalCameraLocalPos;
        private Quaternion _originalCameraLocalRot;
        private Coroutine _cameraCoroutine;

        private bool _isFocused;
        private bool _isExiting;
        private int _openedFrame = -1;
        private int _closedFrame = -1;

        private int _prevHorizontalDir;
        private int _prevVerticalDir;
        private bool _prevLeftClickHeld;

        public PadlockLogic Logic => _logic;

        protected override void InitializePuzzle()
        {
            int wheelCount = wheelTransforms != null ? wheelTransforms.Length : 0;
            _wheelBaseRotations = new Quaternion[wheelCount];
            for (int i = 0; i < wheelCount; i++)
            {
                _wheelBaseRotations[i] = wheelTransforms[i] != null
                    ? wheelTransforms[i].localRotation
                    : Quaternion.identity;
            }

            if (shackleTransform != null)
            {
                _shackleClosedLocalPos = shackleTransform.localPosition;
            }

            EventBus events = GameManager.Instance != null ? GameManager.Instance.Events : null;
            _logic = new PadlockLogic(
                UniqueId,
                targetCode,
                events,
                onSolvedLocal: HandleLocalSolved,
                onRestored: HandleRestored);
        }

        protected override void OnDisable()
        {
            bool wasActive = _isFocused || _isExiting;
            base.OnDisable();
            RestoreCameraImmediate();
            if (wasActive)
            {
                ExitPuzzle();
            }
        }

        private void Update()
        {
            UpdateWheelVisualsSmooth();

            if (!_isFocused || _isExiting || _logic == null || _activePlayer == null)
            {
                return;
            }

            if (Time.frameCount == _openedFrame)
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
                BeginExitSequence(solvedExit: false);
                return;
            }

            HandleKeyboardInput(input);
            HandleMouseInput(input);
        }

        public override string GetInteractionPrompt()
        {
            return IsSolved ? string.Empty : interactionPrompt;
        }

        public override void Interact(FirstPersonController player)
        {
            if (IsSolved || _isFocused || _isExiting || player == null || Time.frameCount == _closedFrame)
            {
                return;
            }

            if (!EnterPuzzle())
            {
                return;
            }

            // Clear any transient HeadBob offset before capturing the camera's rest pose.
            HeadBob headBob = player.GetComponentInChildren<HeadBob>();
            if (headBob != null)
            {
                headBob.ResetBobImmediate();
            }

            _activePlayer = player;
            _activeCamera = player.PlayerCamera != null ? player.PlayerCamera : Camera.main;
            _isFocused = true;
            _isExiting = false;
            _openedFrame = Time.frameCount;
            _prevHorizontalDir = 0;
            _prevVerticalDir = 0;
            _prevLeftClickHeld = false;

            if (_activeCamera != null)
            {
                _originalCameraLocalPos = _activeCamera.transform.localPosition;
                _originalCameraLocalRot = _activeCamera.transform.localRotation;

                if (cameraFocusPoint != null)
                {
                    StartCameraTransition(cameraFocusPoint.position, cameraFocusPoint.rotation, onComplete: null);
                }
            }
        }

        public override string CaptureStateJson()
        {
            return _logic != null ? _logic.CaptureStateJson() : "{}";
        }

        public override void RestoreStateJson(string stateJson)
        {
            _logic?.RestoreStateJson(stateJson);
        }

        protected override void OnExternalModeExit()
        {
            if (_isFocused || _isExiting)
            {
                RestoreCameraImmediate();
            }
        }

        private void HandleKeyboardInput(IPlayerInput input)
        {
            int horizDir = input.MoveX > 0.5f ? 1 : (input.MoveX < -0.5f ? -1 : 0);
            if (horizDir != 0 && horizDir != _prevHorizontalDir)
            {
                _logic.MoveSelection(horizDir);
            }
            _prevHorizontalDir = horizDir;

            int vertDir = input.MoveY > 0.5f ? 1 : (input.MoveY < -0.5f ? -1 : 0);
            if (vertDir != 0 && vertDir != _prevVerticalDir)
            {
                ApplyWheelStep(_logic.SelectedWheelIndex, vertDir);
            }
            _prevVerticalDir = vertDir;
        }

        private void HandleMouseInput(IPlayerInput input)
        {
            bool clickHeld = input.InspectRotateHeld;
            bool clickedThisFrame = clickHeld && !_prevLeftClickHeld;
            _prevLeftClickHeld = clickHeld;

            float scrollY = input.InspectZoomDelta;
            bool scrolledThisFrame = Mathf.Abs(scrollY) > 0.01f;

            if (!clickedThisFrame && !scrolledThisFrame)
            {
                return;
            }

            int hoveredWheel = RaycastHoveredWheelIndex(new Vector2(input.PointerX, input.PointerY));
            if (hoveredWheel < 0)
            {
                return;
            }

            if (clickedThisFrame)
            {
                ApplyWheelStep(hoveredWheel, 1);
            }
            else if (scrolledThisFrame)
            {
                ApplyWheelStep(hoveredWheel, scrollY > 0f ? 1 : -1);
            }
        }

        private int RaycastHoveredWheelIndex(Vector2 pointerPos)
        {
            if (_activeCamera == null || wheelTransforms == null)
            {
                return -1;
            }

            Ray ray = _activeCamera.ScreenPointToRay(pointerPos);
            if (!Physics.Raycast(ray, out RaycastHit hit, 5f, wheelRaycastMask, QueryTriggerInteraction.Collide))
            {
                return -1;
            }

            for (int i = 0; i < wheelTransforms.Length && i < PadlockLogic.WheelCount; i++)
            {
                if (wheelTransforms[i] != null && hit.transform.IsChildOf(wheelTransforms[i]))
                {
                    return i;
                }
            }

            return -1;
        }

        private void ApplyWheelStep(int wheelIndex, int stepDelta)
        {
            PadlockRotateResult result = _logic.RotateWheel(wheelIndex, stepDelta);
            if (result == PadlockRotateResult.Rotated)
            {
                Play3D(wheelClickSfx);
            }
            else if (result == PadlockRotateResult.Solved)
            {
                Play3D(unlockSfx != null ? unlockSfx : wheelClickSfx);
                BeginExitSequence(solvedExit: true);
            }
        }

        private void HandleLocalSolved()
        {
            if (shackleTransform != null)
            {
                shackleTransform.localPosition = _shackleClosedLocalPos + shackleOpenLocalOffset;
            }
            ApplyLocalSolvedState();
        }

        private void HandleRestored()
        {
            SyncSolvedStateFromRestore(_logic != null && _logic.IsSolved);
            SnapVisualsToCurrentState();
        }

        private void BeginExitSequence(bool solvedExit)
        {
            if (_isExiting)
            {
                return;
            }

            _isExiting = true;
            _closedFrame = Time.frameCount;

            if (_activeCamera != null && cameraFocusPoint != null && isActiveAndEnabled)
            {
                Transform camParent = _activeCamera.transform.parent;
                Vector3 targetWorldPos = camParent != null
                    ? camParent.TransformPoint(_originalCameraLocalPos)
                    : _originalCameraLocalPos;
                Quaternion targetWorldRot = camParent != null
                    ? camParent.rotation * _originalCameraLocalRot
                    : _originalCameraLocalRot;

                float exitDuration = solvedExit ? cameraLerpDuration * 0.85f : cameraLerpDuration;
                StartCameraTransition(targetWorldPos, targetWorldRot, onComplete: CompleteExit, durationOverride: exitDuration);
            }
            else
            {
                CompleteExit();
            }
        }

        private void CompleteExit()
        {
            RestoreCameraImmediate();
            _closedFrame = Time.frameCount;
            ExitPuzzle();
        }

        private void RestoreCameraImmediate()
        {
            if (_cameraCoroutine != null)
            {
                StopCoroutine(_cameraCoroutine);
                _cameraCoroutine = null;
            }

            if (_activeCamera != null)
            {
                _activeCamera.transform.localPosition = _originalCameraLocalPos;
                _activeCamera.transform.localRotation = _originalCameraLocalRot;
            }

            _isFocused = false;
            _isExiting = false;
            _activePlayer = null;
            _activeCamera = null;
        }

        private void StartCameraTransition(
            Vector3 targetWorldPos,
            Quaternion targetWorldRot,
            Action onComplete,
            float durationOverride = -1f)
        {
            if (_cameraCoroutine != null)
            {
                StopCoroutine(_cameraCoroutine);
            }

            float duration = durationOverride > 0f ? durationOverride : cameraLerpDuration;
            _cameraCoroutine = StartCoroutine(LerpCameraRoutine(targetWorldPos, targetWorldRot, duration, onComplete));
        }

        private IEnumerator LerpCameraRoutine(
            Vector3 targetWorldPos,
            Quaternion targetWorldRot,
            float duration,
            Action onComplete)
        {
            if (_activeCamera == null)
            {
                _cameraCoroutine = null;
                onComplete?.Invoke();
                yield break;
            }

            Transform cam = _activeCamera.transform;
            Vector3 startPos = cam.position;
            Quaternion startRot = cam.rotation;

            if (duration <= 0.005f)
            {
                cam.SetPositionAndRotation(targetWorldPos, targetWorldRot);
                _cameraCoroutine = null;
                onComplete?.Invoke();
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (cam == null)
                {
                    _cameraCoroutine = null;
                    yield break;
                }

                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                cam.SetPositionAndRotation(
                    Vector3.Lerp(startPos, targetWorldPos, t),
                    Quaternion.Slerp(startRot, targetWorldRot, t));
                yield return null;
            }

            if (cam != null)
            {
                cam.SetPositionAndRotation(targetWorldPos, targetWorldRot);
            }
            _cameraCoroutine = null;
            onComplete?.Invoke();
        }

        private void UpdateWheelVisualsSmooth()
        {
            if (_logic == null || wheelTransforms == null || _wheelBaseRotations == null)
            {
                return;
            }

            float t = Mathf.Clamp01(wheelRotateSpeed * Time.deltaTime);
            for (int i = 0; i < wheelTransforms.Length && i < PadlockLogic.WheelCount; i++)
            {
                if (wheelTransforms[i] != null)
                {
                    wheelTransforms[i].localRotation = Quaternion.Slerp(
                        wheelTransforms[i].localRotation,
                        GetTargetWheelRotation(i),
                        t);
                }
            }
        }

        private void SnapVisualsToCurrentState()
        {
            if (_logic == null)
            {
                return;
            }

            if (wheelTransforms != null && _wheelBaseRotations != null)
            {
                for (int i = 0; i < wheelTransforms.Length && i < PadlockLogic.WheelCount; i++)
                {
                    if (wheelTransforms[i] != null)
                    {
                        wheelTransforms[i].localRotation = GetTargetWheelRotation(i);
                    }
                }
            }

            if (shackleTransform != null)
            {
                shackleTransform.localPosition = _logic.IsSolved
                    ? _shackleClosedLocalPos + shackleOpenLocalOffset
                    : _shackleClosedLocalPos;
            }
        }

        private Quaternion GetTargetWheelRotation(int index)
        {
            Vector3 axis = wheelRotationAxis.sqrMagnitude > 0.0001f ? wheelRotationAxis.normalized : Vector3.right;
            return _wheelBaseRotations[index] * Quaternion.AngleAxis(_logic.GetDigit(index) * degreesPerDigit, axis);
        }
    }
}
