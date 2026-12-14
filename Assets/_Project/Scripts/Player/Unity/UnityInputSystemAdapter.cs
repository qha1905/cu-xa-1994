using UnityEngine;
using UnityEngine.InputSystem;

namespace HorrorGame.Player
{
    /// <summary>
    /// New Unity Input System adapter implementing IPlayerInput.
    /// Reads bindings from HorrorGameInputActions.inputactions (Action Map: "Player").
    /// </summary>
    public sealed class UnityInputSystemAdapter : MonoBehaviour, IPlayerInput
    {
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private string playerActionMapName = "Player";

        private InputActionMap _playerMap;
        private InputAction _moveAction;
        private InputAction _lookAction;
        private InputAction _sprintAction;
        private InputAction _crouchAction;
        private InputAction _flashlightAction;
        private InputAction _reloadBatteryAction;
        private InputAction _interactAction;
        private InputAction _pauseAction;
        private InputAction _toggleInventoryAction;
        private InputAction _holdBreathAction;
        private InputAction _inspectRotateAction;
        private InputAction _inspectZoomAction;
        private InputAction _pointerPositionAction;

        public float MoveX => _moveAction != null ? _moveAction.ReadValue<Vector2>().x : 0f;
        public float MoveY => _moveAction != null ? _moveAction.ReadValue<Vector2>().y : 0f;
        public float LookX => _lookAction != null ? _lookAction.ReadValue<Vector2>().x : 0f;
        public float LookY => _lookAction != null ? _lookAction.ReadValue<Vector2>().y : 0f;
        public bool SprintHeld => _sprintAction != null && _sprintAction.IsPressed();
        public bool CrouchHeld => _crouchAction != null && _crouchAction.IsPressed();
        public bool CrouchPressedThisFrame => _crouchAction != null && _crouchAction.WasPressedThisFrame();
        public bool FlashlightPressedThisFrame => _flashlightAction != null && _flashlightAction.WasPressedThisFrame();
        public bool ReloadBatteryPressedThisFrame => _reloadBatteryAction != null && _reloadBatteryAction.WasPressedThisFrame();
        public bool InteractPressedThisFrame => _interactAction != null && _interactAction.WasPressedThisFrame();
        public bool PauseOrBackPressedThisFrame => _pauseAction != null && _pauseAction.WasPressedThisFrame();
        public bool InventoryTogglePressedThisFrame => _toggleInventoryAction != null && _toggleInventoryAction.WasPressedThisFrame();
        public bool HoldBreathHeld => _holdBreathAction != null && _holdBreathAction.IsPressed();
        public bool InspectRotateHeld => _inspectRotateAction != null && _inspectRotateAction.IsPressed();
        public float InspectZoomDelta => _inspectZoomAction != null ? _inspectZoomAction.ReadValue<Vector2>().y : 0f;
        public float PointerX => _pointerPositionAction != null ? _pointerPositionAction.ReadValue<Vector2>().x : 0f;
        public float PointerY => _pointerPositionAction != null ? _pointerPositionAction.ReadValue<Vector2>().y : 0f;

        private void Awake()
        {
            BindActions();
        }

        private void OnEnable()
        {
            if (_playerMap == null)
            {
                BindActions();
            }

            _playerMap?.Enable();
        }

        private void OnDisable()
        {
            _playerMap?.Disable();
        }

        private void BindActions()
        {
            if (inputActions == null)
            {
                Debug.LogWarning("[UnityInputSystemAdapter] InputActionAsset is not assigned.", this);
                return;
            }

            _playerMap = inputActions.FindActionMap(playerActionMapName, throwIfNotFound: false);
            if (_playerMap == null)
            {
                Debug.LogError("[UnityInputSystemAdapter] Action Map '" + playerActionMapName + "' not found.", this);
                return;
            }

            _moveAction = _playerMap.FindAction("Move", throwIfNotFound: false);
            _lookAction = _playerMap.FindAction("Look", throwIfNotFound: false);
            _sprintAction = _playerMap.FindAction("Sprint", throwIfNotFound: false);
            _crouchAction = _playerMap.FindAction("Crouch", throwIfNotFound: false);
            _flashlightAction = _playerMap.FindAction("Flashlight", throwIfNotFound: false);
            _reloadBatteryAction = _playerMap.FindAction("ReloadBattery", throwIfNotFound: false);
            _interactAction = _playerMap.FindAction("Interact", throwIfNotFound: false);
            _pauseAction = _playerMap.FindAction("Pause", throwIfNotFound: false);
            _toggleInventoryAction = _playerMap.FindAction("ToggleInventory", throwIfNotFound: false);
            _holdBreathAction = _playerMap.FindAction("HoldBreath", throwIfNotFound: false);
            _inspectRotateAction = _playerMap.FindAction("InspectRotate", throwIfNotFound: false);
            _inspectZoomAction = _playerMap.FindAction("InspectZoom", throwIfNotFound: false);
            _pointerPositionAction = _playerMap.FindAction("PointerPosition", throwIfNotFound: false);
        }
    }
}
