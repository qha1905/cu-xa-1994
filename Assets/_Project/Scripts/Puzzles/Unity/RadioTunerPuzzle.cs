using System.Collections;
using HorrorGame.Core;
using HorrorGame.Inventory;
using HorrorGame.Player;
using UnityEngine;

namespace HorrorGame.Puzzles
{
    /// <summary>
    /// Vintage 1990s Vietnamese radio tuner puzzle inheriting BasePuzzle.
    /// Smoothly focuses camera on the radio dial, blends static noise vs eerie traditional music clue audio
    /// as the player tunes via A/D or mouse scroll, and auto-saves via PuzzleSolvedEvent when locked on target.
    /// </summary>
    public sealed class RadioTunerPuzzle : BasePuzzle
    {
        [Header("Radio Frequency Settings")]
        [SerializeField] private float minFrequency = 88.0f;
        [SerializeField] private float maxFrequency = 108.0f;
        [SerializeField] private float startFrequency = 89.2f;
        [SerializeField] private float targetFrequency = 94.5f;
        [SerializeField] private float tolerance = 0.65f;
        [SerializeField] private float lockHoldDuration = 1.2f;
        [SerializeField] private float tuneSpeedMhzPerSec = 5.5f;
        [SerializeField] private float scrollStepMhz = 0.45f;

        [Header("Cassette Requirement (Optional)")]
        [SerializeField] private ItemData requiredCassette;
        [SerializeField] private string requiredCassetteIdOverride;
        [SerializeField] private string requiredCassetteNameOverride = "Băng Cassette cổ";
        [SerializeField] private bool consumeCassetteOnInsert = true;
        [SerializeField] private string clueToastMessage = "Đã bắt sóng 94.5 MHz! Chiếc đài cũ phát lên chương trình truyện ma đêm khuya...";

        [Header("Camera & 3D Dial Visuals")]
        [SerializeField] private Transform cameraFocusPoint;
        [SerializeField] private Transform dialNeedle;
        [SerializeField] private Vector3 needleMinLocalPos = new Vector3(-0.14f, 0f, 0f);
        [SerializeField] private Vector3 needleMaxLocalPos = new Vector3(0.14f, 0f, 0f);
        [SerializeField] private TMPro.TMP_Text frequencyDisplayText;
        [SerializeField] private float cameraLerpDuration = 0.35f;

        [Header("Audio")]
        [SerializeField] private AudioSource staticLoopSource;
        [SerializeField] private AudioSource clueLoopSource;
        [SerializeField] private AudioSource voiceAudioSource;
        [SerializeField] private float voiceMaxHearDistance = 5.0f;
        [SerializeField] private AudioClip solvedChimeSfx;
        [SerializeField] private AudioClip solvedVoiceClip;

        private RadioTunerLogic _logic;
        private FirstPersonController _activePlayer;
        private Camera _activeCamera;
        private Vector3 _originalCamLocalPos;
        private Quaternion _originalCamLocalRot;
        private Coroutine _cameraCoroutine;
        private bool _isFocused;
        private bool _isExiting;
        private int _openedFrame = -1;

        public RadioTunerLogic Logic => _logic;

        protected override void InitializePuzzle()
        {
            string cassId = !string.IsNullOrWhiteSpace(requiredCassetteIdOverride)
                ? requiredCassetteIdOverride
                : (requiredCassette != null ? requiredCassette.ItemId : string.Empty);
            string cassName = !string.IsNullOrWhiteSpace(requiredCassetteNameOverride)
                ? requiredCassetteNameOverride
                : (requiredCassette != null ? requiredCassette.DisplayName : cassId);

            EventBus events = GameManager.Instance != null ? GameManager.Instance.Events : null;
            _logic = new RadioTunerLogic(
                UniqueId,
                minFrequency,
                maxFrequency,
                startFrequency,
                targetFrequency,
                tolerance,
                lockHoldDuration,
                cassId,
                cassName,
                consumeCassetteOnInsert,
                clueToastMessage,
                events,
                HandleLocalSolved,
                HandleRestored);

            ConfigureSpatialSource(staticLoopSource, voiceMaxHearDistance);
            ConfigureSpatialSource(clueLoopSource, voiceMaxHearDistance);
            ConfigureSpatialSource(voiceAudioSource, voiceMaxHearDistance);

            UpdateDialVisual();
        }

        protected override void OnDisable()
        {
            bool wasFocused = _isFocused || _isExiting;
            base.OnDisable();
            RestoreCameraImmediate();
            StopTunerAudio();
            if (wasFocused)
            {
                ExitPuzzle();
            }
        }

        private void Update()
        {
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

            if (input.PauseOrBackPressedThisFrame || input.InteractPressedThisFrame)
            {
                BeginExit(solved: false);
                return;
            }

            float delta = input.MoveX * tuneSpeedMhzPerSec * Time.deltaTime;
            if (Mathf.Abs(input.InspectZoomDelta) > 0.01f)
            {
                delta += Mathf.Sign(input.InspectZoomDelta) * scrollStepMhz;
            }

            if (Mathf.Abs(delta) > 0.0001f)
            {
                _logic.AdjustFrequency(delta);
                UpdateDialVisual();
            }

            UpdateAudioBlend();
            _logic.Tick(Time.deltaTime);
        }

        public override string GetInteractionPrompt()
        {
            return _logic != null ? _logic.GetInteractionPrompt() : "[E] Dò sóng Radio";
        }

        public override void Interact(FirstPersonController player)
        {
            if (IsSolved || _isFocused || _isExiting || _logic == null || player == null)
            {
                return;
            }

            InventoryModel inv = player.InventoryManager != null ? player.InventoryManager.Model : null;
            RadioInteractOutcome outcome = _logic.TryOpen(inv);
            if (outcome != RadioInteractOutcome.OpenedTuner && outcome != RadioInteractOutcome.CassetteInsertedAndOpened)
            {
                return;
            }

            if (!EnterPuzzle())
            {
                return;
            }

            _activePlayer = player;
            _activeCamera = Camera.main;
            _openedFrame = Time.frameCount;
            _isFocused = true;
            _isExiting = false;

            if (_activeCamera != null)
            {
                _originalCamLocalPos = _activeCamera.transform.localPosition;
                _originalCamLocalRot = _activeCamera.transform.localRotation;

                if (cameraFocusPoint != null)
                {
                    StartCameraMove(cameraFocusPoint.position, cameraFocusPoint.rotation, null);
                }
            }

            StartTunerAudio();
            UpdateDialVisual();
            UpdateAudioBlend();
        }

        public override string CaptureStateJson()
        {
            return _logic != null ? _logic.CaptureStateJson() : "{}";
        }

        public override void RestoreStateJson(string stateJson)
        {
            if (_logic != null)
            {
                _logic.RestoreStateJson(stateJson);
            }
        }

        protected override void OnExternalModeExit()
        {
            if (_isFocused && !_isExiting)
            {
                RestoreCameraImmediate();
                StopTunerAudio();
            }
        }

        private void HandleLocalSolved()
        {
            Play3D(solvedChimeSfx);
            PlaySpatialRadioVoice();

            UpdateDialVisual();
            ApplyLocalSolvedState();
            BeginExit(solved: true);
        }

        private void PlaySpatialRadioVoice()
        {
            if (solvedVoiceClip == null)
            {
                return;
            }

            if (voiceAudioSource == null)
            {
                voiceAudioSource = gameObject.AddComponent<AudioSource>();
            }

            ConfigureSpatialSource(voiceAudioSource, voiceMaxHearDistance);
            voiceAudioSource.loop = false;
            voiceAudioSource.clip = solvedVoiceClip;
            voiceAudioSource.volume = 1f;
            voiceAudioSource.Play();

            EventBus events = GameManager.Instance != null ? GameManager.Instance.Events : null;
            if (events != null)
            {
                events.Publish(new SubtitleRequestedEvent(
                    "Đài Radio 94.5 MHz",
                    "\"Đêm rằm tháng Bảy năm Giáp Tuất, bên bến nước Cư Xá Bến Sen có bóng áo dài trắng ngồi trên chiếc xuồng ba lá...\"",
                    5.5f,
                    interrupt: true));
                events.Publish(new SubtitleRequestedEvent(
                    "Đài Radio 94.5 MHz",
                    "\"Người ta kể rằng oan hồn vẫn chờ đủ ba chứng nhân rối gỗ mới chịu rời khỏi màn sương Đồng Tháp.\"",
                    5.0f,
                    interrupt: false));
            }
        }

        private static void ConfigureSpatialSource(AudioSource src, float maxDist)
        {
            if (src == null)
            {
                return;
            }

            src.spatialBlend = 1f;
            src.rolloffMode = AudioRolloffMode.Linear;
            src.minDistance = 0.8f;
            src.maxDistance = Mathf.Max(1.5f, maxDist);
            src.dopplerLevel = 0f;
        }

        private void HandleRestored()
        {
            if (_logic == null)
            {
                return;
            }

            SyncSolvedStateFromRestore(_logic.IsSolved);
            UpdateDialVisual();
        }

        private void BeginExit(bool solved)
        {
            if (_isExiting)
            {
                return;
            }

            _isExiting = true;
            StopTunerAudio();

            if (_activeCamera != null && _activeCamera.transform.parent != null)
            {
                Vector3 targetWorldPos = _activeCamera.transform.parent.TransformPoint(_originalCamLocalPos);
                Quaternion targetWorldRot = _activeCamera.transform.parent.rotation * _originalCamLocalRot;
                StartCameraMove(targetWorldPos, targetWorldRot, CompleteExit);
            }
            else
            {
                CompleteExit();
            }
        }

        private void CompleteExit()
        {
            RestoreCameraImmediate();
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
                _activeCamera.transform.localPosition = _originalCamLocalPos;
                _activeCamera.transform.localRotation = _originalCamLocalRot;
            }

            _isFocused = false;
            _isExiting = false;
            _activePlayer = null;
            _activeCamera = null;
        }

        private void StartCameraMove(Vector3 targetPos, Quaternion targetRot, System.Action onDone)
        {
            if (_cameraCoroutine != null)
            {
                StopCoroutine(_cameraCoroutine);
            }

            _cameraCoroutine = StartCoroutine(CameraLerpRoutine(targetPos, targetRot, onDone));
        }

        private IEnumerator CameraLerpRoutine(Vector3 targetPos, Quaternion targetRot, System.Action onDone)
        {
            Transform cam = _activeCamera != null ? _activeCamera.transform : null;
            if (cam == null)
            {
                onDone?.Invoke();
                yield break;
            }

            Vector3 startPos = cam.position;
            Quaternion startRot = cam.rotation;
            float elapsed = 0f;
            float dur = Mathf.Max(0.05f, cameraLerpDuration);
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / dur));
                cam.SetPositionAndRotation(Vector3.Lerp(startPos, targetPos, t), Quaternion.Slerp(startRot, targetRot, t));
                yield return null;
            }

            cam.SetPositionAndRotation(targetPos, targetRot);
            _cameraCoroutine = null;
            onDone?.Invoke();
        }

        private void UpdateDialVisual()
        {
            if (_logic == null)
            {
                return;
            }

            if (dialNeedle != null)
            {
                dialNeedle.localPosition = Vector3.Lerp(needleMinLocalPos, needleMaxLocalPos, _logic.NormalizedDial);
            }

            if (frequencyDisplayText != null)
            {
                frequencyDisplayText.text = _logic.CurrentFrequency.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " MHz";
            }
        }

        private void StartTunerAudio()
        {
            if (staticLoopSource != null && !staticLoopSource.isPlaying)
            {
                staticLoopSource.Play();
            }

            if (clueLoopSource != null && !clueLoopSource.isPlaying)
            {
                clueLoopSource.Play();
            }
        }

        private void StopTunerAudio()
        {
            if (staticLoopSource != null && staticLoopSource.isPlaying)
            {
                staticLoopSource.Stop();
            }

            if (clueLoopSource != null && clueLoopSource.isPlaying)
            {
                clueLoopSource.Stop();
            }
        }

        private void UpdateAudioBlend()
        {
            if (_logic == null)
            {
                return;
            }

            float clarity = _logic.SignalClarity;
            if (staticLoopSource != null)
            {
                staticLoopSource.volume = Mathf.Lerp(0.55f, 0.05f, clarity);
            }

            if (clueLoopSource != null)
            {
                clueLoopSource.volume = Mathf.Lerp(0.02f, 0.75f, clarity * clarity);
            }
        }
    }
}
