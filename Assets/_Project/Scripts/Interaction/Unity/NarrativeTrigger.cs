using HorrorGame.Core;
using HorrorGame.Player;
using UnityEngine;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// BoxCollider trigger zone (or UnityEvent target) that publishes a one-shot SubtitleRequestedEvent
    /// and persists triggered state via ISaveable.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class NarrativeTrigger : MonoBehaviour
    {
        [SerializeField] private string speaker = "Hải";
        [SerializeField][TextArea] private string subtitleText;
        [SerializeField] private float durationSeconds = 4.0f;
        [SerializeField] private bool interruptCurrent;
        [SerializeField] private string saveUniqueId;

        private NarrativeTriggerLogic _logic;

        private void Awake()
        {
            BoxCollider bc = GetComponent<BoxCollider>();
            if (bc != null)
            {
                bc.isTrigger = true;
            }

            string uid = string.IsNullOrWhiteSpace(saveUniqueId) ? gameObject.name : saveUniqueId;
            _logic = new NarrativeTriggerLogic(uid);
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.Register(_logic);
            }
        }

        private void OnDestroy()
        {
            if (SaveManager.Instance != null && _logic != null)
            {
                SaveManager.Instance.Unregister(_logic);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other == null || other.GetComponentInParent<FirstPersonController>() == null)
            {
                return;
            }

            Trigger();
        }

        public void Trigger()
        {
            if (_logic == null || !_logic.TryTrigger() || string.IsNullOrWhiteSpace(subtitleText))
            {
                return;
            }

            EventBus events = GameManager.Instance != null ? GameManager.Instance.Events : null;
            events?.Publish(new SubtitleRequestedEvent(speaker, subtitleText, durationSeconds, interruptCurrent));
        }
    }
}
