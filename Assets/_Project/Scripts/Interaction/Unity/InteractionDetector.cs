using HorrorGame.Core;
using HorrorGame.Player;
using UnityEngine;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// Casts a center-screen ray in PlayerMode.Exploring to detect IInteractable targets,
    /// publishes crosshair/prompt updates via EventBus, and triggers Interact on E press.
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

        private void Awake()
        {
            ResolveReferences();
            EventBus events = GameManager.Instance != null ? GameManager.Instance.Events : null;
            _tracker = new InteractionTargetTracker(events);
        }

        private void Start()
        {
            ResolveReferences();
        }

        private void OnDisable()
        {
            _currentTarget = null;
            _tracker?.Clear();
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
                playerController.Input != null &&
                playerController.Input.InteractPressedThisFrame)
            {
                _currentTarget.Interact(playerController);
            }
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
