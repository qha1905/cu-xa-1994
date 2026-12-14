using HorrorGame.Core;
using HorrorGame.Player;
using UnityEngine;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// Thin Unity adapter for HidingSpotLogic (wooden wardrobe / shed corner).
    /// Transitions player into PlayerMode.Hiding, disables CharacterController while inside,
    /// allows narrow peek look + F flashlight + Space hold breath, and exits cleanly on E or LoadCompletedEvent.
    /// </summary>
    public sealed class HidingSpotInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string spotId = "dt_hide_spot";
        [SerializeField] private string spotDisplayName = "Tủ gỗ cũ";
        [SerializeField] private Transform hideViewPoint;
        [SerializeField] private Transform exitPoint;
        [SerializeField] private AudioClip enterExitSfx;
        [SerializeField] private float lookSensitivity = 0.12f;

        private HidingSpotLogic _logic;
        private FirstPersonController _activePlayer;
        private EventBus _events;
        private float _baseYaw;

        private void Awake()
        {
            _events = GameManager.Instance != null ? GameManager.Instance.Events : null;
            _logic = new HidingSpotLogic(string.IsNullOrWhiteSpace(spotId) ? gameObject.name : spotId, _events);

            if (_events != null)
            {
                _events.Subscribe<LoadCompletedEvent>(OnLoadCompleted);
                _events.Subscribe<PlayerModeChangedEvent>(OnModeChanged);
            }
        }

        private void OnDestroy()
        {
            if (_events != null)
            {
                _events.Unsubscribe<LoadCompletedEvent>(OnLoadCompleted);
                _events.Unsubscribe<PlayerModeChangedEvent>(OnModeChanged);
            }
        }

        private void Update()
        {
            if (_logic == null || !_logic.IsPlayerInside || _activePlayer == null)
            {
                return;
            }

            if (GameManager.Instance != null && GameManager.Instance.CurrentMode != PlayerMode.Hiding)
            {
                return;
            }

            IPlayerInput input = _activePlayer.Input;
            if (input == null)
            {
                return;
            }

            if (input.InteractPressedThisFrame)
            {
                ExitHiding();
                return;
            }

            _logic.ApplyPeekLookDelta(input.LookX * lookSensitivity, input.LookY * lookSensitivity);
            _activePlayer.transform.rotation = Quaternion.Euler(0f, _baseYaw + _logic.PeekYawOffset, 0f);
            if (_activePlayer.CameraPivot != null)
            {
                _activePlayer.CameraPivot.localRotation = Quaternion.Euler(_logic.PeekPitchOffset, 0f, 0f);
            }
        }

        public string GetInteractionPrompt()
        {
            return _logic != null && _logic.IsPlayerInside
                ? "[E] Bước ra ngoài  ·  [Space] Nín thở"
                : "[E] Chui vào trốn (" + spotDisplayName + ")";
        }

        public void Interact(FirstPersonController player)
        {
            if (_logic == null || player == null || _logic.IsPlayerInside)
            {
                return;
            }

            if (GameManager.Instance != null && !GameManager.Instance.TrySetMode(PlayerMode.Hiding))
            {
                return;
            }

            _activePlayer = player;
            _logic.TryEnter();

            _activePlayer.SetCharacterControllerEnabled(false);
            Transform targetView = hideViewPoint != null ? hideViewPoint : transform;
            _baseYaw = targetView.eulerAngles.y;
            _activePlayer.transform.position = targetView.position;
            _activePlayer.transform.rotation = Quaternion.Euler(0f, _baseYaw, 0f);
            if (_activePlayer.CameraPivot != null)
            {
                _activePlayer.CameraPivot.localPosition = new Vector3(0f, 0f, 0f);
                _activePlayer.CameraPivot.localRotation = Quaternion.identity;
            }

            if (AudioManager.Instance != null && enterExitSfx != null)
            {
                AudioManager.Instance.PlaySfx3D(enterExitSfx, transform.position);
            }
        }

        private void ExitHiding()
        {
            if (_logic == null || !_logic.IsPlayerInside)
            {
                return;
            }

            _logic.TryExit();

            if (_activePlayer != null)
            {
                Vector3 exitPos = exitPoint != null ? exitPoint.position : (transform.position + transform.forward * 1.15f);
                float exitYaw = exitPoint != null ? exitPoint.eulerAngles.y : _baseYaw;
                _activePlayer.TeleportTo(exitPos, exitYaw);
                _activePlayer.SetCharacterControllerEnabled(true);
                _activePlayer = null;
            }

            if (AudioManager.Instance != null && enterExitSfx != null)
            {
                AudioManager.Instance.PlaySfx3D(enterExitSfx, transform.position);
            }

            if (GameManager.Instance != null && GameManager.Instance.CurrentMode == PlayerMode.Hiding)
            {
                GameManager.Instance.TrySetMode(PlayerMode.Exploring);
            }
        }

        private void OnLoadCompleted(LoadCompletedEvent evt)
        {
            if (_logic != null && _logic.IsPlayerInside)
            {
                ExitHiding();
            }
        }

        private void OnModeChanged(PlayerModeChangedEvent evt)
        {
            if (evt.PreviousMode == PlayerMode.Hiding
                && evt.CurrentMode == PlayerMode.Exploring
                && _logic != null
                && _logic.IsPlayerInside)
            {
                ExitHiding();
            }
        }
    }
}
