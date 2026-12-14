using System.Collections;
using HorrorGame.Core;
using HorrorGame.Inventory;
using HorrorGame.Player;
using UnityEngine;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// Vietnamese accordion sliding iron gate (cửa sắt xếp) adapter.
    /// Compresses the gate mesh laterally when opened, supports key/puzzle unlock, ScareTrigger Rattle/SlamShut/ForceLock,
    /// and SaveManager persistence.
    /// </summary>
    public sealed class SlidingIronGateInteractable : MonoBehaviour, IInteractable
    {
        [Header("Gate Visual & Motion")]
        [SerializeField] private Transform slidingLeaf;
        [SerializeField] private Collider blockingCollider;
        [SerializeField] private float openScaleX = 0.22f;
        [SerializeField] private float slideOffsetX = -0.45f;
        [SerializeField] private float slideDuration = 0.85f;
        [SerializeField] private float slamDuration = 0.16f;

        [Header("Lock Configuration")]
        [SerializeField] private bool startsLocked;
        [SerializeField] private ItemData requiredKey;
        [SerializeField] private string requiredKeyIdOverride;
        [SerializeField] private string requiredKeyDisplayNameOverride;
        [SerializeField] private bool lockedByPuzzle;
        [SerializeField] private bool consumeKeyOnUse = true;

        [Header("Audio (3D Spatial)")]
        [SerializeField] private AudioClip slideSfx;
        [SerializeField] private AudioClip lockedRattleSfx;
        [SerializeField] private AudioClip unlockSfx;

        [Header("Persistence")]
        [SerializeField] private string saveUniqueId;

        private SlidingIronGateLogic _logic;
        private Vector3 _closedLocalPos;
        private Vector3 _closedLocalScale;
        private Coroutine _motionCoroutine;

        public SlidingIronGateLogic Logic => _logic;

        private void Awake()
        {
            if (slidingLeaf == null)
            {
                slidingLeaf = transform;
            }

            _closedLocalPos = slidingLeaf.localPosition;
            _closedLocalScale = slidingLeaf.localScale;

            string uniqueId = string.IsNullOrWhiteSpace(saveUniqueId) ? gameObject.name : saveUniqueId;
            string keyId = !string.IsNullOrWhiteSpace(requiredKeyIdOverride)
                ? requiredKeyIdOverride
                : (requiredKey != null ? requiredKey.ItemId : string.Empty);
            string keyName = !string.IsNullOrWhiteSpace(requiredKeyDisplayNameOverride)
                ? requiredKeyDisplayNameOverride
                : (requiredKey != null ? requiredKey.DisplayName : keyId);

            EventBus events = GameManager.Instance != null ? GameManager.Instance.Events : null;
            _logic = new SlidingIronGateLogic(
                uniqueId,
                startsLocked,
                keyId,
                keyName,
                lockedByPuzzle,
                consumeKeyOnUse,
                events,
                SnapVisualToState);

            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.Register(_logic);
            }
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
            return _logic != null ? _logic.GetInteractionPrompt() : "[E] Kéo mở cửa sắt";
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

            SlidingGateOutcome outcome = _logic.TryInteract(inventory);
            switch (outcome)
            {
                case SlidingGateOutcome.Opened:
                    Play3D(slideSfx);
                    AnimateToState(true, slideDuration);
                    break;
                case SlidingGateOutcome.Closed:
                    Play3D(slideSfx);
                    AnimateToState(false, slideDuration);
                    break;
                case SlidingGateOutcome.UnlockedAndOpened:
                    Play3D(unlockSfx != null ? unlockSfx : slideSfx);
                    AnimateToState(true, slideDuration);
                    break;
                case SlidingGateOutcome.LockedMissingKey:
                case SlidingGateOutcome.LockedByPuzzle:
                case SlidingGateOutcome.Locked:
                    Rattle();
                    break;
            }
        }

        public void Unlock()
        {
            if (_logic == null)
            {
                return;
            }

            _logic.Unlock();
            Play3D(unlockSfx);
        }

        public void SlamShut()
        {
            if (_logic == null)
            {
                return;
            }

            _logic.SlamShut();
            Play3D(slideSfx);
            AnimateToState(false, slamDuration);
        }

        public void ForceLock()
        {
            if (_logic == null)
            {
                return;
            }

            _logic.ForceLock();
            Play3D(lockedRattleSfx != null ? lockedRattleSfx : slideSfx);
            AnimateToState(false, slamDuration);
        }

        /// <summary>
        /// Shakes the iron gate briefly with metallic rattle audio — ideal for ScareTrigger hooks.
        /// </summary>
        public void Rattle()
        {
            Play3D(lockedRattleSfx != null ? lockedRattleSfx : slideSfx);
            if (gameObject.activeInHierarchy && _motionCoroutine == null)
            {
                _motionCoroutine = StartCoroutine(RattleRoutine());
            }
        }

        private void AnimateToState(bool open, float duration)
        {
            if (_motionCoroutine != null)
            {
                StopCoroutine(_motionCoroutine);
            }

            if (!gameObject.activeInHierarchy || duration <= 0.01f)
            {
                SnapVisualToState();
                return;
            }

            _motionCoroutine = StartCoroutine(SlideRoutine(open, duration));
        }

        private IEnumerator SlideRoutine(bool open, float duration)
        {
            Vector3 startPos = slidingLeaf.localPosition;
            Vector3 startScale = slidingLeaf.localScale;
            Vector3 targetPos = open ? _closedLocalPos + new Vector3(slideOffsetX, 0f, 0f) : _closedLocalPos;
            Vector3 targetScale = open
                ? new Vector3(_closedLocalScale.x * openScaleX, _closedLocalScale.y, _closedLocalScale.z)
                : _closedLocalScale;

            if (blockingCollider != null && open)
            {
                blockingCollider.enabled = false;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                slidingLeaf.localPosition = Vector3.Lerp(startPos, targetPos, t);
                slidingLeaf.localScale = Vector3.Lerp(startScale, targetScale, t);
                yield return null;
            }

            slidingLeaf.localPosition = targetPos;
            slidingLeaf.localScale = targetScale;

            if (blockingCollider != null)
            {
                blockingCollider.enabled = !open;
            }

            _motionCoroutine = null;
        }

        private IEnumerator RattleRoutine()
        {
            Vector3 basePos = slidingLeaf.localPosition;
            float elapsed = 0f;
            const float rattleDuration = 0.28f;
            while (elapsed < rattleDuration)
            {
                elapsed += Time.deltaTime;
                float shake = Mathf.Sin(elapsed * 75f) * 0.018f * (1f - elapsed / rattleDuration);
                slidingLeaf.localPosition = basePos + new Vector3(shake, 0f, shake * 0.5f);
                yield return null;
            }

            slidingLeaf.localPosition = basePos;
            _motionCoroutine = null;
        }

        private void SnapVisualToState()
        {
            if (_logic == null || slidingLeaf == null)
            {
                return;
            }

            bool open = _logic.IsOpen;
            slidingLeaf.localPosition = open ? _closedLocalPos + new Vector3(slideOffsetX, 0f, 0f) : _closedLocalPos;
            slidingLeaf.localScale = open
                ? new Vector3(_closedLocalScale.x * openScaleX, _closedLocalScale.y, _closedLocalScale.z)
                : _closedLocalScale;

            if (blockingCollider != null)
            {
                blockingCollider.enabled = !open;
            }
        }

        private void Play3D(AudioClip clip)
        {
            if (clip != null && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySfx3D(clip, transform.position);
            }
        }
    }
}
