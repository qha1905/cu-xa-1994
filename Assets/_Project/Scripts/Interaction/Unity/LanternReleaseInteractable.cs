using System.Collections;
using HorrorGame.Core;
using HorrorGame.Horror;
using HorrorGame.Player;
using UnityEngine;
using UnityEngine.Events;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// Thin Unity adapter for LanternReleaseLogic at the Canal Pier (Zone 4A).
    /// Releases a glowing paper lantern onto the water, pacifies the Stalker, and unlocks SecretEnding.
    /// </summary>
    public sealed class LanternReleaseInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string saveUniqueId = "dt_lantern_z4a";
        [SerializeField] private Transform floatingLanternTransform;
        [SerializeField] private AudioClip releaseSfx;
        [SerializeField] private UnityEvent onLanternReleased;

        private LanternReleaseLogic _logic;
        private bool _drifting;

        public bool IsReleased => _logic != null && _logic.IsReleased;
        public UnityEvent OnLanternReleased => onLanternReleased;

        private void Awake()
        {
            EventBus events = GameManager.Instance != null ? GameManager.Instance.Events : null;
            string uid = string.IsNullOrWhiteSpace(saveUniqueId) ? gameObject.name : saveUniqueId;
            _logic = new LanternReleaseLogic(uid, events, ApplyVisualState);

            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.Register(_logic);
            }

            ApplyVisualState();
        }

        private void OnDestroy()
        {
            if (SaveManager.Instance != null && _logic != null)
            {
                SaveManager.Instance.Unregister(_logic);
            }
        }

        public string GetInteractionPrompt()
        {
            return _logic != null ? _logic.GetPrompt() : string.Empty;
        }

        public void Interact(FirstPersonController player)
        {
            if (_logic == null || _logic.IsReleased || player == null || player.InventoryManager == null)
            {
                return;
            }

            if (_logic.TryRelease(player.InventoryManager.Model) == LanternReleaseOutcome.Released)
            {
                if (AudioManager.Instance != null && releaseSfx != null)
                {
                    AudioManager.Instance.PlaySfx3D(releaseSfx, transform.position);
                }

                StalkerEntityController stalker = FindFirstObjectByType<StalkerEntityController>();
                if (stalker != null)
                {
                    stalker.Pacify();
                }

                EventBus events = GameManager.Instance != null ? GameManager.Instance.Events : null;
                events?.Publish(new SubtitleRequestedEvent(
                    "Hải",
                    "Ngọn đèn trôi rồi... Út ơi, đừng sợ nữa, anh đưa em về nhà.",
                    4.5f,
                    interrupt: true));

                onLanternReleased?.Invoke();
                if (floatingLanternTransform != null && !_drifting)
                {
                    StartCoroutine(DriftRoutine());
                }
            }
        }

        private void ApplyVisualState()
        {
            if (_logic == null || floatingLanternTransform == null)
            {
                return;
            }

            floatingLanternTransform.gameObject.SetActive(_logic.IsReleased);
        }

        private IEnumerator DriftRoutine()
        {
            _drifting = true;
            float elapsed = 0f;
            while (elapsed < 12f && floatingLanternTransform != null)
            {
                floatingLanternTransform.position += new Vector3(0.35f, 0f, 0.22f) * Time.deltaTime;
                elapsed += Time.deltaTime;
                yield return null;
            }
            _drifting = false;
        }
    }
}
