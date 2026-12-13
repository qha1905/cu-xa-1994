using System;
using HorrorGame.Core;
using HorrorGame.Player;
using UnityEngine;
using UnityEngine.Events;

namespace HorrorGame.Horror
{
    /// <summary>
    /// BoxCollider trigger zone orchestrating sequential TimedScareStep events (with optional
    /// pooled 3D SFX playback through AudioManager) and triggerOnce persistence across Save/Load.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class ScareTrigger : MonoBehaviour
    {
        [Serializable]
        public struct TimedScareStep
        {
            [Tooltip("Độ trễ (giây) chờ tuần tự sau bước trước trước khi chạy sự kiện này.")]
            [Min(0f)]
            public float delaySeconds;

            [Tooltip("Tùy chọn: phát âm thanh 3D qua Object Pool của AudioManager tại vị trí sfx3DPoint (hoặc vị trí ScareTrigger nếu để trống).")]
            public AudioClip sfx3DClip;
            public Transform sfx3DPoint;

            public UnityEvent onStepTriggered;
        }

        [Header("Trigger Settings")]
        [SerializeField] private string playerTag = "Player";
        [SerializeField] private bool triggerOnce = true;
        [SerializeField] private string saveUniqueId;

        [Header("Timed Scare Sequence")]
        [SerializeField] private TimedScareStep[] steps;

        private ScareSequenceLogic _logic;

        public ScareSequenceLogic Logic => _logic;

        private void Reset()
        {
            EnsureTriggerCollider();
        }

        private void Awake()
        {
            EnsureTriggerCollider();

            string uniqueId = string.IsNullOrWhiteSpace(saveUniqueId) ? gameObject.name : saveUniqueId;
            float[] delays = ExtractStepDelays();
            _logic = new ScareSequenceLogic(uniqueId, delays, triggerOnce);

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
            if (other == null)
            {
                return;
            }

            bool isPlayer = other.GetComponentInParent<FirstPersonController>() != null
                         || (!string.IsNullOrWhiteSpace(playerTag) && other.CompareTag(playerTag));

            if (isPlayer)
            {
                TriggerScare();
            }
        }

        private void Update()
        {
            if (_logic == null || !_logic.IsRunning)
            {
                return;
            }

            _logic.Tick(Time.deltaTime, ExecuteStep);
        }

        /// <summary>
        /// Triggers the scare sequence from either OnTriggerEnter or an external UnityEvent (e.g. FuseBoxPuzzle).
        /// </summary>
        public void TriggerScare()
        {
            if (_logic == null || !_logic.TryTrigger())
            {
                return;
            }

            // Fire any zero-delay initial steps immediately on the trigger frame.
            _logic.Tick(0f, ExecuteStep);
        }

        private void EnsureTriggerCollider()
        {
            var box = GetComponent<BoxCollider>();
            if (box != null)
            {
                box.isTrigger = true;
            }
        }

        private void ExecuteStep(int index)
        {
            if (steps == null || index < 0 || index >= steps.Length)
            {
                return;
            }

            TimedScareStep step = steps[index];
            if (step.sfx3DClip != null && AudioManager.Instance != null)
            {
                Vector3 soundPos = step.sfx3DPoint != null ? step.sfx3DPoint.position : transform.position;
                AudioManager.Instance.PlaySfx3D(step.sfx3DClip, soundPos);
            }

            step.onStepTriggered?.Invoke();
        }

        private float[] ExtractStepDelays()
        {
            if (steps == null || steps.Length == 0)
            {
                return Array.Empty<float>();
            }

            var delays = new float[steps.Length];
            for (int i = 0; i < steps.Length; i++)
            {
                delays[i] = Mathf.Max(0f, steps[i].delaySeconds);
            }
            return delays;
        }
    }
}
