using HorrorGame.Core;
using HorrorGame.Player;
using UnityEngine;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// Casts a center-screen ray in PlayerMode.Exploring to detect IInteractable targets,
    /// publishes crosshair/prompt updates via EventBus, and triggers Interact on E press
    /// while ignoring the exact frame when returning from an overlay mode (NoteUI/Inspection/Puzzle).
    /// </summary>
    public sealed class InteractionDetector : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private Camera raycastCamera;

        [Header("Detection Settings")]
        [SerializeField] private float interactionDistance = 2.8f;
        [SerializeField] private LayerMask interactableMask = ~0;
        [SerializeField] private QueryTriggerInteraction triggerInteraction = QueryTriggerInteraction.Ignore;

        private InteractionTargetTracker _tracker;
        private IInteractable _currentTarget;
        private int _returnedToExploringFrame = -1;
        private bool _subscribed;

        private void Awake()
        {
            ResolveReferences();
            EventBus events = GameManager.Instance != null ? GameManager.Instance.Events : null;
            _tracker = new InteractionTargetTracker(events);
        }

        private void OnEnable()
        {
            SubscribeModeEvents();
        }

        private void Start()
        {
            ResolveReferences();
            SubscribeModeEvents();
        }

        private void OnDisable()
        {
            UnsubscribeModeEvents();
            _currentTarget = null;
            _tracker?.Clear();
        }

        private void OnDestroy()
        {
            UnsubscribeModeEvents();
        }

        private void Update()
        {
            if (playerController == null || raycastCamera == null || _tracker == null)
            {
                return;
            }

            PlayerMode currentMode = GameManager.Instance != null
                ? GameManager.Instance.CurrentMode
                : PlayerMode.Exploring;

            if (currentMode != PlayerMode.Exploring)
            {
                _currentTarget = null;
                _tracker.UpdateTarget(currentMode, hasTarget: false, promptText: string.Empty);
                return;
            }

            DetectTarget(currentMode);

            if (_currentTarget != null &&
                Time.frameCount != _returnedToExploringFrame &&
                playerController.Input != null &&
                playerController.Input.InteractPressedThisFrame)
            {
                _currentTarget.Interact(playerController);
            }
        }

        private void OnPlayerModeChanged(PlayerModeChangedEvent evt)
        {
            if (evt.CurrentMode == PlayerMode.Exploring && evt.PreviousMode != PlayerMode.Exploring)
            {
                _returnedToExploringFrame = Time.frameCount;
            }
        }

        private void SubscribeModeEvents()
        {
            if (_subscribed || GameManager.Instance == null || GameManager.Instance.Events == null)
            {
                return;
            }

            GameManager.Instance.Events.Subscribe<PlayerModeChangedEvent>(OnPlayerModeChanged);
            _subscribed = true;
        }

        private void UnsubscribeModeEvents()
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

        private void ResolveReferences()
        {
            if (playerController == null)
            {
                playerController = GetComponentInParent<FirstPersonController>();
            }

            if (raycastCamera == null && playerController != null)
            {
                raycastCamera = playerController.PlayerCamera;
            }

            if (raycastCamera == null)
            {
                raycastCamera = Camera.main;
            }
        }

        private void DetectTarget(PlayerMode currentMode)
        {
            Ray ray = raycastCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            if (Physics.Raycast(ray, out RaycastHit hit, interactionDistance, interactableMask, triggerInteraction))
            {
                IInteractable interactable = hit.collider.GetComponentInParent<IInteractable>();
                if (interactable != null)
                {
                    string prompt = interactable.GetInteractionPrompt();
                    if (!string.IsNullOrWhiteSpace(prompt))
                    {
                        _currentTarget = interactable;
                        _tracker.UpdateTarget(currentMode, hasTarget: true, promptText: prompt);
                        return;
                    }
                }
            }

            _currentTarget = null;
            _tracker.UpdateTarget(currentMode, hasTarget: false, promptText: string.Empty);
        }
    }
}
