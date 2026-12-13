using HorrorGame.Core;
using UnityEngine;

namespace HorrorGame.Player
{
    /// <summary>
    /// Thin Unity MonoBehaviour adapter bridging CharacterController, ceiling SphereCast,
    /// PlayerLocomotionLogic, EventBus stamina notifications, and SaveManager pose persistence.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstPersonController : MonoBehaviour
    {
        private const string MouseSensitivityPrefKey = "HorrorGame_MouseSensitivity";

        [Header("References")]
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private Camera playerCamera;
        [SerializeField] private MonoBehaviour inputAdapterBehaviour;
        [SerializeField] private FlashlightController flashlightController;

        [Header("Movement Speeds")]
        [SerializeField] private float walkSpeed = 3.5f;
        [SerializeField] private float sprintSpeed = 6.0f;
        [SerializeField] private float crouchSpeed = 1.8f;
        [SerializeField] private float gravity = -19.62f;

        [Header("Stamina")]
        [SerializeField] private float maxStamina = 100f;
        [SerializeField] private float staminaDrainPerSecond = 25f;
        [SerializeField] private float staminaRegenPerSecond = 20f;
        [SerializeField] private float staminaRegenDelaySeconds = 1.0f;
        [SerializeField, Range(0.05f, 0.5f)] private float exhaustedRecoveryNormalized = 0.2f;

        [Header("Crouch & Ceiling Check")]
        [SerializeField] private CrouchInputMode crouchMode = CrouchInputMode.Toggle;
        [SerializeField] private float standingHeight = 1.8f;
        [SerializeField] private float crouchingHeight = 1.0f;
        [SerializeField] private float standingCameraY = 1.6f;
        [SerializeField] private float crouchingCameraY = 0.9f;
        [SerializeField] private float crouchTransitionSpeed = 8.0f;
        [SerializeField] private LayerMask ceilingMask = ~0;
        [SerializeField] private float ceilingCheckPadding = 0.05f;

        [Header("Look")]
        [SerializeField] private float defaultMouseSensitivity = 0.15f;
        [SerializeField] private float minPitch = -85f;
        [SerializeField] private float maxPitch = 85f;

        [Header("Persistence")]
        [SerializeField] private string saveUniqueId = "player_pose";

        private CharacterController _characterController;
        private IPlayerInput _input;
        private PlayerLocomotionLogic _locomotion;
        private PlayerPoseSaveable _poseSaveable;
        private float _verticalVelocity;
        private float _lastPublishedStamina = -1f;
        private bool _lastPublishedExhausted;

        public PlayerLocomotionLogic Locomotion => _locomotion;
        public FlashlightController FlashlightController => flashlightController;
        public Camera PlayerCamera => playerCamera;
        public IPlayerInput Input => _input;

        public bool IsMoving { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool IsCrouching => _locomotion != null && _locomotion.IsCrouching;
        public bool IsGrounded => _characterController != null && _characterController.isGrounded;
        public float BaseCameraY => _locomotion != null ? _locomotion.CurrentCameraY : standingCameraY;

        private void Awake()
        {
            _characterController = GetComponent<CharacterController>();

            if (playerCamera == null)
            {
                playerCamera = GetComponentInChildren<Camera>();
            }

            if (flashlightController == null)
            {
                flashlightController = GetComponentInChildren<FlashlightController>();
            }

            ResolveInput();

            var config = new PlayerLocomotionConfig
            {
                WalkSpeed = walkSpeed,
                SprintSpeed = sprintSpeed,
                CrouchSpeed = crouchSpeed,
                MaxStamina = maxStamina,
                StaminaDrainPerSecond = staminaDrainPerSecond,
                StaminaRegenPerSecond = staminaRegenPerSecond,
                StaminaRegenDelaySeconds = staminaRegenDelaySeconds,
                ExhaustedRecoveryNormalized = exhaustedRecoveryNormalized,
                CrouchMode = crouchMode,
                StandingHeight = standingHeight,
                CrouchingHeight = crouchingHeight,
                StandingCameraY = standingCameraY,
                CrouchingCameraY = crouchingCameraY,
                CrouchTransitionSpeed = crouchTransitionSpeed,
                MouseSensitivity = PlayerPrefs.GetFloat(MouseSensitivityPrefKey, defaultMouseSensitivity),
                MinPitch = minPitch,
                MaxPitch = maxPitch
            };

            _locomotion = new PlayerLocomotionLogic(config);
            _locomotion.SetOrientation(transform.eulerAngles.y, 0f);

            _poseSaveable = new PlayerPoseSaveable(_locomotion, saveUniqueId, ApplyRestoredPose);
            SyncSaveablePosition();
            ApplyHeightAndCamera(_locomotion.CurrentHeight, _locomotion.CurrentCameraY);
        }

        private void OnEnable()
        {
            SaveManager.Instance?.Register(_poseSaveable);
        }

        private void OnDisable()
        {
            SaveManager.Instance?.Unregister(_poseSaveable);
        }

        private void Update()
        {
            if (_input == null)
            {
                return;
            }

            PlayerMode currentMode = GameManager.Instance != null
                ? GameManager.Instance.CurrentMode
                : PlayerMode.Exploring;

            // Allow ESC to toggle pause only when Exploring or already Paused.
            if (_input.PauseOrBackPressedThisFrame &&
                (currentMode == PlayerMode.Exploring || currentMode == PlayerMode.Paused))
            {
                GameManager.Instance?.TogglePause();
                currentMode = GameManager.Instance != null ? GameManager.Instance.CurrentMode : currentMode;
            }

            bool isCeilingBlocked = _locomotion.IsCrouching && CheckCeilingBlocked();
            LocomotionStepResult step = _locomotion.Tick(_input, Time.deltaTime, currentMode, isCeilingBlocked);

            IsMoving = step.IsMoving;
            IsSprinting = step.IsSprinting;

            if (currentMode == PlayerMode.Exploring)
            {
                transform.localRotation = Quaternion.Euler(0f, step.Yaw, 0f);
                if (cameraPivot != null)
                {
                    cameraPivot.localRotation = Quaternion.Euler(step.Pitch, 0f, 0f);
                }

                ApplyHeightAndCamera(step.CurrentHeight, step.CurrentCameraY);

                Vector3 planarWorldVelocity = transform.right * step.LocalMoveVelocityX
                                            + transform.forward * step.LocalMoveVelocityZ;

                if (_characterController.isGrounded && _verticalVelocity < 0f)
                {
                    _verticalVelocity = -2f;
                }
                _verticalVelocity += gravity * Time.deltaTime;

                Vector3 motion = (planarWorldVelocity + Vector3.up * _verticalVelocity) * Time.deltaTime;
                _characterController.Move(motion);
                SyncSaveablePosition();
            }

            PublishStaminaIfChanged();
        }

        public void SetMouseSensitivity(float sensitivity)
        {
            float clamped = Mathf.Clamp(sensitivity, 0.02f, 2.0f);
            if (_locomotion != null)
            {
                _locomotion.MouseSensitivity = clamped;
            }
            PlayerPrefs.SetFloat(MouseSensitivityPrefKey, clamped);
            PlayerPrefs.Save();
        }

        public float GetMouseSensitivity()
        {
            return _locomotion != null ? _locomotion.MouseSensitivity : defaultMouseSensitivity;
        }

        public void SetCrouchMode(CrouchInputMode mode)
        {
            crouchMode = mode;
            if (_locomotion != null)
            {
                _locomotion.CrouchMode = mode;
            }
        }

        public void InjectInput(IPlayerInput customInput)
        {
            _input = customInput;
        }

        private void ResolveInput()
        {
            if (inputAdapterBehaviour is IPlayerInput assigned)
            {
                _input = assigned;
                return;
            }

            MonoBehaviour[] components = GetComponents<MonoBehaviour>();
            for (int i = 0; i < components.Length; i++)
            {
                if (components[i] is IPlayerInput found)
                {
                    _input = found;
                    return;
                }
            }

            Debug.LogWarning("[FirstPersonController] No IPlayerInput adapter found on Player.", this);
        }

        private bool CheckCeilingBlocked()
        {
            float castRadius = Mathf.Max(0.05f, _characterController.radius * 0.9f);
            float neededClearance = standingHeight - _characterController.height + ceilingCheckPadding;
            if (neededClearance <= 0.001f)
            {
                return false;
            }

            Vector3 origin = transform.position + Vector3.up * Mathf.Max(castRadius, _characterController.height - castRadius);
            return Physics.SphereCast(
                origin,
                castRadius,
                Vector3.up,
                out _,
                neededClearance,
                ceilingMask,
                QueryTriggerInteraction.Ignore);
        }

        private void ApplyHeightAndCamera(float height, float cameraY)
        {
            _characterController.height = height;
            _characterController.center = new Vector3(0f, height * 0.5f, 0f);

            if (cameraPivot != null)
            {
                Vector3 pivotPos = cameraPivot.localPosition;
                pivotPos.y = cameraY;
                cameraPivot.localPosition = pivotPos;
            }
        }

        private void SyncSaveablePosition()
        {
            if (_poseSaveable == null)
            {
                return;
            }

            Vector3 pos = transform.position;
            _poseSaveable.SetPosition(pos.x, pos.y, pos.z);
        }

        private void ApplyRestoredPose()
        {
            if (_poseSaveable == null || _characterController == null)
            {
                return;
            }

            _characterController.enabled = false;
            transform.position = new Vector3(_poseSaveable.PosX, _poseSaveable.PosY, _poseSaveable.PosZ);
            transform.localRotation = Quaternion.Euler(0f, _locomotion.Yaw, 0f);
            if (cameraPivot != null)
            {
                cameraPivot.localRotation = Quaternion.Euler(_locomotion.Pitch, 0f, 0f);
            }
            ApplyHeightAndCamera(_locomotion.CurrentHeight, _locomotion.CurrentCameraY);
            _verticalVelocity = 0f;
            _characterController.enabled = true;
        }

        private void PublishStaminaIfChanged()
        {
            if (GameManager.Instance == null || GameManager.Instance.Events == null)
            {
                return;
            }

            StaminaModel stamina = _locomotion.Stamina;
            if (Mathf.Abs(stamina.CurrentStamina - _lastPublishedStamina) > 0.05f ||
                stamina.IsExhausted != _lastPublishedExhausted)
            {
                _lastPublishedStamina = stamina.CurrentStamina;
                _lastPublishedExhausted = stamina.IsExhausted;
                GameManager.Instance.Events.Publish(
                    new StaminaChangedEvent(stamina.CurrentStamina, stamina.MaxStamina, stamina.IsExhausted));
            }
        }
    }
}
