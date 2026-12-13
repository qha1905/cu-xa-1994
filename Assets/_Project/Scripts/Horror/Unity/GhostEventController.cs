using HorrorGame.Core;
using UnityEngine;
using UnityEngine.Events;

namespace HorrorGame.Horror
{
    /// <summary>
    /// Thin Unity MonoBehaviour adapter for GhostEventStateMachine supporting FlashAppear (with optional glide)
    /// and PeekAndVanish (camera angle + unobstructed raycast ignoring the player's own colliders).
    /// </summary>
    public sealed class GhostEventController : MonoBehaviour
    {
        [Header("Visual & Look References")]
        [SerializeField] private GameObject ghostVisualRoot;
        [SerializeField] private Transform lookTargetPoint;
        [SerializeField] private Transform playerCameraTransform;

        [Header("Scenario & Timings")]
        [SerializeField] private GhostScenarioType scenario = GhostScenarioType.FlashAppear;
        [SerializeField, Min(0f)] private float appearDuration = 0.2f;
        [SerializeField, Min(0f)] private float flashActiveDuration = 1.2f;
        [SerializeField, Min(0f)] private float peekTimeoutSeconds = 12.0f;
        [SerializeField, Min(0f)] private float vanishDuration = 0.2f;
        [SerializeField, Min(0.05f)] private float lookDetectTime = 0.35f;
        [SerializeField] private bool triggerOnce = true;

        [Header("FlashAppear Motion (Optional)")]
        [SerializeField] private Vector3 glideLocalVelocity = Vector3.zero;

        [Header("PeekAndVanish Detection")]
        [SerializeField, Min(1f)] private float maxDetectDistance = 25f;
        [SerializeField, Range(5f, 85f)] private float lookAngleThresholdDegrees = 25f;
        [SerializeField] private LayerMask lineOfSightMask = ~0;

        [Header("Audio & Events")]
        [SerializeField] private AudioClip appearSfx;
        [SerializeField] private AudioClip vanishSfx;
        [SerializeField] private UnityEvent onGhostAppeared = new UnityEvent();
        [SerializeField] private UnityEvent onGhostVanished = new UnityEvent();

        [Header("Persistence")]
        [SerializeField] private string saveUniqueId;

        private readonly RaycastHit[] _losHitBuffer = new RaycastHit[8];

        private GhostEventStateMachine _stateMachine;
        private Vector3 _initialVisualLocalPos;
        private Renderer[] _visualRenderers;
        private MaterialPropertyBlock _propertyBlock;
        private Color[] _baseColors;
        private int _baseColorId;
        private int _legacyColorId;

        public GhostEventStateMachine StateMachine => _stateMachine;

        private void Awake()
        {
            if (ghostVisualRoot == null)
            {
                ghostVisualRoot = gameObject;
            }

            if (lookTargetPoint == null)
            {
                lookTargetPoint = ghostVisualRoot.transform;
            }

            _initialVisualLocalPos = ghostVisualRoot.transform.localPosition;
            CacheRenderers();

            string uniqueId = string.IsNullOrWhiteSpace(saveUniqueId) ? gameObject.name : saveUniqueId;
            float activeDuration = scenario == GhostScenarioType.FlashAppear
                ? flashActiveDuration
                : peekTimeoutSeconds;

            _stateMachine = new GhostEventStateMachine(
                uniqueId,
                scenario,
                appearDuration,
                activeDuration,
                vanishDuration,
                lookDetectTime,
                triggerOnce,
                onRestored: ResetVisualToDormant);

            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.Register(_stateMachine);
            }

            ResetVisualToDormant();
        }

        private void Start()
        {
            ResolvePlayerCamera();
        }

        private void OnDestroy()
        {
            if (SaveManager.Instance != null && _stateMachine != null)
            {
                SaveManager.Instance.Unregister(_stateMachine);
            }
        }

        private void Update()
        {
            if (_stateMachine == null || _stateMachine.CurrentState == GhostEventState.Dormant)
            {
                return;
            }

            if (scenario == GhostScenarioType.FlashAppear &&
                glideLocalVelocity.sqrMagnitude > 0.0001f &&
                ghostVisualRoot != null)
            {
                ghostVisualRoot.transform.localPosition += glideLocalVelocity * Time.deltaTime;
            }

            bool isLooking = scenario == GhostScenarioType.PeekAndVanish
                && _stateMachine.CurrentState == GhostEventState.Active
                && IsPlayerLookingAtGhost();

            GhostEventStepResult step = _stateMachine.Tick(Time.deltaTime, isLooking);
            ApplyVisualState(step.State, step.VisibilityAlpha);

            if (step.JustStartedVanishing)
            {
                Play3D(vanishSfx);
            }

            if (step.JustCompleted)
            {
                ResetVisualToDormant();
                onGhostVanished?.Invoke();
            }
        }

        /// <summary>
        /// Triggers the GhostEvent from a ScareTrigger step or Puzzle UnityEvent.
        /// </summary>
        public void TriggerGhost()
        {
            if (_stateMachine == null || !_stateMachine.TryTrigger())
            {
                return;
            }

            ResolvePlayerCamera();
            if (ghostVisualRoot != null)
            {
                ghostVisualRoot.transform.localPosition = _initialVisualLocalPos;
                SetVisualVisible(true);
            }

            ApplyVisualState(_stateMachine.CurrentState, _stateMachine.VisibilityAlpha);
            Play3D(appearSfx);
            onGhostAppeared?.Invoke();
        }

        private bool IsPlayerLookingAtGhost()
        {
            ResolvePlayerCamera();
            if (playerCameraTransform == null || lookTargetPoint == null)
            {
                return false;
            }

            Vector3 camPos = playerCameraTransform.position;
            Vector3 toGhost = lookTargetPoint.position - camPos;
            float distance = toGhost.magnitude;
            if (distance > maxDetectDistance || distance <= 0.01f)
            {
                return false;
            }

            Vector3 dir = toGhost / distance;
            float angle = Vector3.Angle(playerCameraTransform.forward, dir);
            if (angle > lookAngleThresholdDegrees)
            {
                return false;
            }

            int hitCount = Physics.RaycastNonAlloc(
                camPos,
                dir,
                _losHitBuffer,
                distance,
                lineOfSightMask,
                QueryTriggerInteraction.Ignore);

            Transform playerRoot = playerCameraTransform.root;
            float nearestObstacleDist = float.MaxValue;
            bool hitGhostBeforeObstacle = false;
            float ghostHitDist = float.MaxValue;

            for (int i = 0; i < hitCount; i++)
            {
                Transform hitTransform = _losHitBuffer[i].transform;
                if (hitTransform == null)
                {
                    continue;
                }

                // Ignore the player's own hierarchy colliders.
                if (playerRoot != null && hitTransform.IsChildOf(playerRoot))
                {
                    continue;
                }

                float hitDist = _losHitBuffer[i].distance;
                bool isGhostCollider = hitTransform.IsChildOf(transform)
                    || (ghostVisualRoot != null && hitTransform.IsChildOf(ghostVisualRoot.transform));

                if (isGhostCollider)
                {
                    if (hitDist < ghostHitDist)
                    {
                        ghostHitDist = hitDist;
                        hitGhostBeforeObstacle = true;
                    }
                }
                else if (hitDist < nearestObstacleDist)
                {
                    nearestObstacleDist = hitDist;
                }
            }

            if (hitGhostBeforeObstacle)
            {
                return ghostHitDist <= nearestObstacleDist;
            }

            return nearestObstacleDist == float.MaxValue;
        }

        private void ResolvePlayerCamera()
        {
            if (playerCameraTransform == null && Camera.main != null)
            {
                playerCameraTransform = Camera.main.transform;
            }
        }

        private void CacheRenderers()
        {
            _propertyBlock = new MaterialPropertyBlock();
            _baseColorId = Shader.PropertyToID("_BaseColor");
            _legacyColorId = Shader.PropertyToID("_Color");

            if (ghostVisualRoot == null)
            {
                return;
            }

            _visualRenderers = ghostVisualRoot.GetComponentsInChildren<Renderer>(includeInactive: true);
            _baseColors = new Color[_visualRenderers.Length];
            for (int i = 0; i < _visualRenderers.Length; i++)
            {
                Material sharedMat = _visualRenderers[i] != null ? _visualRenderers[i].sharedMaterial : null;
                if (sharedMat != null && sharedMat.HasProperty(_baseColorId))
                {
                    _baseColors[i] = sharedMat.GetColor(_baseColorId);
                }
                else if (sharedMat != null && sharedMat.HasProperty(_legacyColorId))
                {
                    _baseColors[i] = sharedMat.GetColor(_legacyColorId);
                }
                else
                {
                    _baseColors[i] = Color.white;
                }
            }
        }

        private void ApplyVisualState(GhostEventState state, float alpha)
        {
            if (ghostVisualRoot == null)
            {
                return;
            }

            bool visible = state != GhostEventState.Dormant;
            SetVisualVisible(visible);

            if (!visible || _visualRenderers == null || _propertyBlock == null)
            {
                return;
            }

            for (int i = 0; i < _visualRenderers.Length; i++)
            {
                Renderer rend = _visualRenderers[i];
                if (rend == null)
                {
                    continue;
                }

                Color c = _baseColors[i];
                c.a *= alpha;
                rend.GetPropertyBlock(_propertyBlock);
                _propertyBlock.SetColor(_baseColorId, c);
                _propertyBlock.SetColor(_legacyColorId, c);
                rend.SetPropertyBlock(_propertyBlock);
            }
        }

        private void ResetVisualToDormant()
        {
            if (ghostVisualRoot != null)
            {
                ghostVisualRoot.transform.localPosition = _initialVisualLocalPos;
                SetVisualVisible(false);
            }
        }

        private void SetVisualVisible(bool visible)
        {
            if (ghostVisualRoot != null && ghostVisualRoot != gameObject)
            {
                if (ghostVisualRoot.activeSelf != visible)
                {
                    ghostVisualRoot.SetActive(visible);
                }
                return;
            }

            if (_visualRenderers != null)
            {
                for (int i = 0; i < _visualRenderers.Length; i++)
                {
                    if (_visualRenderers[i] != null)
                    {
                        _visualRenderers[i].enabled = visible;
                    }
                }
            }
        }

        private void Play3D(AudioClip clip)
        {
            if (clip != null && AudioManager.Instance != null)
            {
                Vector3 pos = lookTargetPoint != null ? lookTargetPoint.position : transform.position;
                AudioManager.Instance.PlaySfx3D(clip, pos);
            }
        }
    }
}
