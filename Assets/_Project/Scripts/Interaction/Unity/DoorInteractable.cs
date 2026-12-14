using System.Collections;
using HorrorGame.Core;
using HorrorGame.Inventory;
using HorrorGame.Player;
using UnityEngine;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// Smooth hinge-rotating door supporting automatic key unlock from Inventory, external Puzzle Unlock(),
    /// ScareTrigger SlamShut()/ForceLock(), and SaveManager persistence.
    /// </summary>
    public sealed class DoorInteractable : MonoBehaviour, IInteractable
    {
        [Header("Hinge Motion")]
        [SerializeField] private Transform hingePivot;
        [SerializeField] private Vector3 hingeAxis = Vector3.up;
        [SerializeField] private float openAngle = 95f;
        [SerializeField] private bool openAwayFromPlayer = true;
        [SerializeField] private float swingDuration = 0.7f;
        [SerializeField] private float slamDuration = 0.14f;

        [Header("Lock Configuration")]
        [SerializeField] private bool startsLocked;
        [SerializeField] private ItemData requiredKey;
        [SerializeField] private string requiredKeyIdOverride;
        [SerializeField] private string requiredKeyDisplayNameOverride;
        [SerializeField] private bool lockedByPuzzle;
        [SerializeField] private bool consumeKeyOnUse = true;

        [Header("Audio (3D Spatial)")]
        [SerializeField] private AudioClip openSfx;
        [SerializeField] private AudioClip closeSfx;
        [SerializeField] private AudioClip lockedRattleSfx;
        [SerializeField] private AudioClip unlockSfx;
        [SerializeField] private AudioClip slamSfx;

        [Header("Persistence")]
        [SerializeField] private string saveUniqueId;

        private DoorStateLogic _logic;
        private Quaternion _closedRotation;
        private Quaternion _openRotation;
        private Coroutine _swingCoroutine;

        public DoorStateLogic Logic => _logic;

        private void Awake()
        {
            if (hingePivot == null)
            {
                hingePivot = transform;
            }

            Vector3 axis = hingeAxis.sqrMagnitude > 0.0001f ? hingeAxis.normalized : Vector3.up;
            _closedRotation = hingePivot.localRotation;
            _openRotation = _closedRotation * Quaternion.AngleAxis(openAngle, axis);

            string uniqueId = string.IsNullOrWhiteSpace(saveUniqueId) ? gameObject.name : saveUniqueId;
            string keyId = !string.IsNullOrWhiteSpace(requiredKeyIdOverride)
                ? requiredKeyIdOverride
                : (requiredKey != null ? requiredKey.ItemId : string.Empty);
            string keyName = !string.IsNullOrWhiteSpace(requiredKeyDisplayNameOverride)
                ? requiredKeyDisplayNameOverride
                : (requiredKey != null ? requiredKey.DisplayName : keyId);

            EventBus events = GameManager.Instance != null ? GameManager.Instance.Events : null;
            _logic = new DoorStateLogic(
                uniqueId,
                startsLocked,
                keyId,
                keyName,
                lockedByPuzzle,
                consumeKeyOnUse,
                events,
                SnapToCurrentState);

            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.Register(_logic);
            }
        }

        private void OnDisable()
        {
            _swingCoroutine = null;
        }

        private void OnDestroy()
        {
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.Unregister(_logic);
            }
        }

        public string GetInteractionPrompt()
        {
            return _logic != null ? _logic.GetInteractionPrompt() : "[E] Mở cửa";
        }

        public void Interact(FirstPersonController player)
        {
            if (_logic == null)
            {
                return;
            }

            InventoryModel inventory = player != null && player.InventoryManager != null
                ? player.InventoryManager.Model
                : null;

            DoorInteractionOutcome outcome = _logic.TryInteract(inventory);
            switch (outcome)
            {
                case DoorInteractionOutcome.Opened:
                    UpdateOpenRotationForPlayer(player);
                    Play3D(openSfx);
                    AnimateToState(isOpen: true, swingDuration);
                    break;
                case DoorInteractionOutcome.Closed:
                    Play3D(closeSfx);
                    AnimateToState(isOpen: false, swingDuration);
                    break;
                case DoorInteractionOutcome.UnlockedAndOpened:
                    UpdateOpenRotationForPlayer(player);
                    Play3D(unlockSfx != null ? unlockSfx : openSfx);
                    AnimateToState(isOpen: true, swingDuration);
                    break;
                case DoorInteractionOutcome.LockedMissingKey:
                case DoorInteractionOutcome.LockedByPuzzle:
                case DoorInteractionOutcome.Locked:
                    Play3D(lockedRattleSfx);
                    break;
            }
        }

        private void UpdateOpenRotationForPlayer(FirstPersonController player)
        {
            if (!openAwayFromPlayer || player == null || hingePivot == null)
            {
                return;
            }

            Vector3 axis = hingeAxis.sqrMagnitude > 0.0001f ? hingeAxis.normalized : Vector3.up;
            Quaternion parentRot = hingePivot.parent != null ? hingePivot.parent.rotation : Quaternion.identity;
            Vector3 closedForward = parentRot * _closedRotation * Vector3.forward;
            float side = Vector3.Dot(closedForward, player.transform.position - hingePivot.position);

            // Player đứng phía -forward -> mở sang +forward (-|openAngle|); đứng phía +forward -> mở sang -forward (+|openAngle|)
            float signedAngle = side < 0f ? -Mathf.Abs(openAngle) : Mathf.Abs(openAngle);
            _openRotation = _closedRotation * Quaternion.AngleAxis(signedAngle, axis);
        }

        /// <summary>
        /// Intended for UnityEvent hooks such as BasePuzzle.OnPuzzleSolved.
        /// </summary>
        public void Unlock()
        {
            if (_logic == null)
            {
                return;
            }

            _logic.Unlock();
            Play3D(unlockSfx);
        }

        /// <summary>
        /// Intended for ScareTrigger scripted events to slam the door shut quickly.
        /// </summary>
        public void SlamShut()
        {
            if (_logic == null)
            {
                return;
            }

            _logic.SlamShut();
            Play3D(slamSfx != null ? slamSfx : closeSfx);
            AnimateToState(isOpen: false, slamDuration);
        }

        /// <summary>
        /// Intended for ScareTrigger scripted events to slam and lock the door shut.
        /// </summary>
        public void ForceLock()
        {
            if (_logic == null)
            {
                return;
            }

            _logic.ForceLock();
            Play3D(slamSfx != null ? slamSfx : lockedRattleSfx);
            AnimateToState(isOpen: false, slamDuration);
        }

        private void AnimateToState(bool isOpen, float fullSwingDuration)
        {
            if (!isActiveAndEnabled)
            {
                SnapToCurrentState();
                return;
            }

            if (_swingCoroutine != null)
            {
                StopCoroutine(_swingCoroutine);
            }

            Quaternion targetRotation = isOpen ? _openRotation : _closedRotation;
            _swingCoroutine = StartCoroutine(SwingRoutine(targetRotation, Mathf.Max(0.01f, fullSwingDuration)));
        }

        private IEnumerator SwingRoutine(Quaternion targetRotation, float fullSwingDuration)
        {
            Quaternion startRotation = hingePivot.localRotation;
            float totalAngle = Mathf.Max(1f, Mathf.Abs(openAngle));
            float remainingAngle = Quaternion.Angle(startRotation, targetRotation);
            float duration = fullSwingDuration * Mathf.Clamp01(remainingAngle / totalAngle);

            if (duration <= 0.005f)
            {
                hingePivot.localRotation = targetRotation;
                _swingCoroutine = null;
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                hingePivot.localRotation = Quaternion.Slerp(startRotation, targetRotation, t);
                yield return null;
            }

            hingePivot.localRotation = targetRotation;
            _swingCoroutine = null;
        }

        private void SnapToCurrentState()
        {
            if (_swingCoroutine != null)
            {
                StopCoroutine(_swingCoroutine);
                _swingCoroutine = null;
            }

            if (hingePivot != null && _logic != null)
            {
                hingePivot.localRotation = _logic.IsOpen ? _openRotation : _closedRotation;
            }
        }

        private void Play3D(AudioClip clip)
        {
            if (clip != null && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySfx3D(clip, hingePivot.position);
            }
        }
    }
}
