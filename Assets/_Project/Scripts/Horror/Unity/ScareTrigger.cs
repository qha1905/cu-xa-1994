using System;
using HorrorGame.Core;
using HorrorGame.Player;
using UnityEngine;
using UnityEngine.Events;

namespace HorrorGame.Horror
{
    /// <summary>
    /// BoxCollider trigger zone orchestrating sequential TimedScareStep UnityEvents
    /// with triggerOnce protection persisted across Save/Load.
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
            var box = GetComponent<BoxCollider>();
            if (box != null)
            {
                box.isTrigger = true;
            }
        }

        private void Awake()
        {
            var box = GetComponent<BoxCollider>();
            if (box != null)
            {
                box.isTrigger = true;
            }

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

            bool isPlayer = (!string.IsNullOrWhiteSpace(playerTag) && other.CompareTag(playerTag))
                         || other.GetComponentInParent<FirstPersonController>() != null;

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

        private void ExecuteStep(int index)
        {
            if (steps == null || index < 0 || index >= steps.Length)
            {
                return;
            }

            steps[index].onStepTriggered?.Invoke();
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
