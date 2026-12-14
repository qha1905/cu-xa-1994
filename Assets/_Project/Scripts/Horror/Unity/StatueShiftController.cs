using HorrorGame.Core;
using UnityEngine;
using UnityEngine.Events;

namespace HorrorGame.Horror
{
    /// <summary>
    /// Thin Unity adapter for StatueShiftLogic: detects camera gaze with dot product + line-of-sight RaycastNonAlloc
    /// (filtering out Player colliders), then snaps the puppet/statue head or pose when the player looks away.
    /// </summary>
    public sealed class StatueShiftController : MonoBehaviour
    {
        [Header("Pose Configuration")]
        [SerializeField] private Transform targetPart;
        [SerializeField] private Vector3[] localEulerPoses = new Vector3[]
        {
            new Vector3(0f, 0f, 0f),
            new Vector3(8f, 38f, 12f),
            new Vector3(12f, -45f, -15f)
        };
        [SerializeField] private float activationRadius = 10f;
        [SerializeField] private float viewAngleCosThreshold = 0.55f;
        [SerializeField] private float shiftCooldownSeconds = 3.5f;
        [SerializeField] private bool requirePriorObservation = true;
        [SerializeField] private bool loopPoses;
        [SerializeField] private LayerMask occlusionMask = ~0;

        [Header("Audio & Events")]
        [SerializeField] private AudioClip woodCreakSfx;
        [SerializeField] private UnityEvent onShifted = new UnityEvent();

        [Header("Persistence")]
        [SerializeField] private string saveUniqueId;

        private readonly RaycastHit[] _rayHits = new RaycastHit[8];
        private StatueShiftLogic _logic;
        private Camera _cachedCamera;

        public StatueShiftLogic Logic => _logic;

        private void Awake()
        {
            if (targetPart == null)
            {
                targetPart = transform;
            }

            int poseCount = localEulerPoses != null && localEulerPoses.Length >= 2 ? localEulerPoses.Length : 2;
            string uid = string.IsNullOrWhiteSpace(saveUniqueId) ? gameObject.name : saveUniqueId;
            _logic = new StatueShiftLogic(
                uid,
                poseCount,
                shiftCooldownSeconds,
                requirePriorObservation,
                loopPoses,
                ApplyCurrentPose);

            ApplyCurrentPose();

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

        private void Update()
        {
            if (_logic == null)
            {
                return;
            }

            if (GameManager.Instance != null && GameManager.Instance.CurrentMode != PlayerMode.Exploring)
            {
                return;
            }

            if (_cachedCamera == null)
            {
                _cachedCamera = Camera.main;
                if (_cachedCamera == null)
                {
                    return;
                }
            }

            Vector3 camPos = _cachedCamera.transform.position;
            Vector3 targetPos = targetPart != null ? targetPart.position : transform.position;
            Vector3 toStatue = targetPos - camPos;
            float dist = toStatue.magnitude;
            bool inRange = dist <= activationRadius && dist > 0.05f;
            bool isLooking = false;

            if (inRange)
            {
                Vector3 dir = toStatue / dist;
                float dot = Vector3.Dot(_cachedCamera.transform.forward, dir);
                if (dot >= viewAngleCosThreshold)
                {
                    isLooking = HasClearLineOfSight(camPos, dir, dist);
                }
            }

            StatueShiftStepResult res = _logic.Tick(Time.deltaTime, isLooking, inRange);
            if (res.JustShifted)
            {
                ApplyCurrentPose();
                if (woodCreakSfx != null && AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlaySfx3D(woodCreakSfx, targetPos);
                }

                onShifted?.Invoke();
            }
        }

        private bool HasClearLineOfSight(Vector3 origin, Vector3 dir, float distance)
        {
            int hitCount = Physics.RaycastNonAlloc(origin, dir, _rayHits, distance, occlusionMask, QueryTriggerInteraction.Ignore);
            float nearestDist = float.MaxValue;
            Transform nearestTransform = null;

            for (int i = 0; i < hitCount; i++)
            {
                Collider col = _rayHits[i].collider;
                if (col == null)
                {
                    continue;
                }

                if (col.CompareTag("Player"))
                {
                    continue;
                }

                if (_rayHits[i].distance < nearestDist)
                {
                    nearestDist = _rayHits[i].distance;
                    nearestTransform = col.transform;
                }
            }

            if (nearestTransform == null)
            {
                return true;
            }

            return nearestTransform == transform || nearestTransform.IsChildOf(transform);
        }

        private void ApplyCurrentPose()
        {
            if (_logic == null || targetPart == null || localEulerPoses == null || localEulerPoses.Length == 0)
            {
                return;
            }

            int idx = Mathf.Clamp(_logic.CurrentPoseIndex, 0, localEulerPoses.Length - 1);
            targetPart.localRotation = Quaternion.Euler(localEulerPoses[idx]);
        }
    }
}
