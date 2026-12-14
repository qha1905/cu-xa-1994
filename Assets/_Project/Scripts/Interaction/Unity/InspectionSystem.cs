using HorrorGame.Core;
using HorrorGame.Inventory;
using HorrorGame.Player;
using UnityEngine;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// URP Overlay Camera 3D inspection stage on the dedicated "Inspection" layer.
    /// Enforces layer culling on its Overlay Camera and Light, reads input via IPlayerInput,
    /// and stays synchronized with external PlayerMode changes.
    /// </summary>
    public sealed class InspectionSystem : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private FirstPersonController playerController;

        [Header("URP Inspection Stage")]
        [SerializeField] private Camera inspectionCamera;
        [SerializeField] private Light inspectionLight;
        [SerializeField] private Transform objectAnchor;
        [SerializeField] private string inspectionLayerName = "Inspection";

        [Header("Controls & Zoom Limits")]
        [SerializeField] private float rotationSpeed = 0.35f;
        [SerializeField] private float zoomSpeed = 0.12f;
        [SerializeField] private float minZoomDistance = 0.45f;
        [SerializeField] private float maxZoomDistance = 1.6f;
        [SerializeField] private float defaultZoomDistance = 0.95f;

        [Header("Audio")]
        [SerializeField] private AudioClip openSfx;
        [SerializeField] private AudioClip closeSfx;

        private InspectionLogic _logic;
        private GameObject _spawnedInstance;
        private System.Action _onConfirmPickUp;
        private bool _isInlinePreviewActive;
        private float _inlineZoomDistance = 0.85f;
        private int _inspectionLayer = -1;
        private int _openedFrame = -1;
        private int _closedFrame = -1;
        private bool _subscribedToModeEvents;

        public bool IsInspecting => _logic != null && _logic.IsInspecting;

        private void Awake()
        {
            if (playerController == null)
            {
                playerController = GetComponentInParent<FirstPersonController>();
            }

            ConfigureStageLayerIsolation();
            EnsureLogicInitialized();
            SetStageActive(false);
        }

        private void Start()
        {
            EnsureLogicInitialized();
            SubscribeModeEvents();
        }

        private void OnEnable()
        {
            SubscribeModeEvents();
        }

        private void OnDisable()
        {
            UnsubscribeModeEvents();
            if (IsInspecting)
            {
                CloseInspection();
            }
            if (_isInlinePreviewActive)
            {
                HideInlinePreview();
            }
        }

        private void Update()
        {
            if (_logic == null || !_logic.IsInspecting)
            {
                return;
            }

            if (Time.frameCount == _openedFrame)
            {
                return;
            }

            IPlayerInput input = playerController != null ? playerController.Input : null;
            if (input == null)
            {
                return;
            }

            if (input.InteractPressedThisFrame)
            {
                System.Action confirm = _onConfirmPickUp;
                CloseInspection();
                confirm?.Invoke();
                return;
            }

            if (input.PauseOrBackPressedThisFrame)
            {
                CloseInspection();
                return;
            }

            if (_spawnedInstance == null || inspectionCamera == null)
            {
                return;
            }

            if (input.InspectRotateHeld)
            {
                float lookX = input.LookX;
                float lookY = input.LookY;
                if (lookX * lookX + lookY * lookY > 0.0001f)
                {
                    InspectionRotationStep step = _logic.ApplyRotationDelta(lookX, lookY);
                    Transform camTransform = inspectionCamera.transform;
                    _spawnedInstance.transform.Rotate(camTransform.up, -step.YawDelta, Space.World);
                    _spawnedInstance.transform.Rotate(camTransform.right, step.PitchDelta, Space.World);
                }
            }

            float scrollY = input.InspectZoomDelta;
            if (Mathf.Abs(scrollY) > 0.01f)
            {
                _logic.ApplyZoomDelta(Mathf.Sign(scrollY));
                ApplyAnchorDistance();
            }
        }

        public bool InspectWorldObject(GameObject prefab3D, string displayName, string description)
        {
            return BeginInspection(prefab3D, displayName, description, null);
        }

        public bool InspectWorldObjectForPickup(GameObject prefab3D, string displayName, string description, System.Action onConfirmPickUp)
        {
            return BeginInspection(prefab3D, displayName, description, onConfirmPickUp);
        }

        public bool InspectInventoryItem(ItemData itemData)
        {
            if (itemData == null || !itemData.IsInspectable || itemData.Prefab3D == null)
            {
                return false;
            }

            return BeginInspection(itemData.Prefab3D, itemData.DisplayName, itemData.Description, null);
        }

        public void ShowInlinePreview(GameObject prefab3D, Vector3 localOffset)
        {
            if (IsInspecting)
            {
                return;
            }

            ClearSpawnedInstance();
            if (prefab3D == null || objectAnchor == null)
            {
                _isInlinePreviewActive = false;
                SetStageActive(false);
                return;
            }

            _isInlinePreviewActive = true;
            _inlineZoomDistance = Mathf.Clamp(localOffset.z, minZoomDistance, maxZoomDistance);
            objectAnchor.localPosition = new Vector3(localOffset.x, localOffset.y, _inlineZoomDistance);

            _spawnedInstance = Instantiate(prefab3D, objectAnchor);
            _spawnedInstance.transform.localPosition = Vector3.zero;
            _spawnedInstance.transform.localRotation = Quaternion.Euler(12f, -28f, 0f);
            PrepareInstanceForInspection(_spawnedInstance);
            SetStageActive(true);
        }

        public void RotateInlinePreview(float deltaX, float deltaY)
        {
            if (!_isInlinePreviewActive || _spawnedInstance == null || inspectionCamera == null)
            {
                return;
            }

            Transform camTransform = inspectionCamera.transform;
            _spawnedInstance.transform.Rotate(camTransform.up, -deltaX * rotationSpeed, Space.World);
            _spawnedInstance.transform.Rotate(camTransform.right, deltaY * rotationSpeed, Space.World);
        }

        public void ZoomInlinePreview(float scrollDelta)
        {
            if (!_isInlinePreviewActive || objectAnchor == null || Mathf.Abs(scrollDelta) <= 0.01f)
            {
                return;
            }

            _inlineZoomDistance = Mathf.Clamp(_inlineZoomDistance - Mathf.Sign(scrollDelta) * zoomSpeed, minZoomDistance, maxZoomDistance);
            Vector3 p = objectAnchor.localPosition;
            objectAnchor.localPosition = new Vector3(p.x, p.y, _inlineZoomDistance);
        }

        public void HideInlinePreview()
        {
            _isInlinePreviewActive = false;
            if (!IsInspecting)
            {
                ClearSpawnedInstance();
                SetStageActive(false);
            }
        }

        public void CloseInspection()
        {
            if (_logic == null || !_logic.IsInspecting)
            {
                return;
            }

            _closedFrame = Time.frameCount;
            _onConfirmPickUp = null;
            ClearSpawnedInstance();
            SetStageActive(false);
            _logic.TryEndInspection();

            if (AudioManager.Instance != null && closeSfx != null)
            {
                AudioManager.Instance.PlaySfx2D(closeSfx);
            }
        }

        private bool BeginInspection(GameObject prefab3D, string displayName, string description, System.Action onConfirmPickUp)
        {
            EnsureLogicInitialized();
            if (_logic == null || prefab3D == null || objectAnchor == null)
            {
                return false;
            }

            // Prevent pressing E to close from immediately re-opening on the same frame.
            if (Time.frameCount == _closedFrame)
            {
                return false;
            }

            _isInlinePreviewActive = false;
            bool canPickUp = onConfirmPickUp != null;
            if (!_logic.TryBeginInspection(displayName, description, canPickUp))
            {
                return false;
            }

            _onConfirmPickUp = onConfirmPickUp;
            ClearSpawnedInstance();
            ApplyAnchorDistance();

            _spawnedInstance = Instantiate(prefab3D, objectAnchor);
            _spawnedInstance.transform.localPosition = Vector3.zero;
            _spawnedInstance.transform.localRotation = Quaternion.identity;

            PrepareInstanceForInspection(_spawnedInstance);
            SetStageActive(true);
            _openedFrame = Time.frameCount;

            if (AudioManager.Instance != null && openSfx != null)
            {
                AudioManager.Instance.PlaySfx2D(openSfx);
            }

            return true;
        }

        private void OnPlayerModeChanged(PlayerModeChangedEvent evt)
        {
            if (_logic != null && _logic.HandleExternalModeChanged(evt.CurrentMode))
            {
                _onConfirmPickUp = null;
                ClearSpawnedInstance();
                SetStageActive(false);
            }
        }

        private void EnsureLogicInitialized()
        {
            if (_logic == null && GameManager.Instance != null && GameManager.Instance.ModeStateMachine != null)
            {
                _logic = new InspectionLogic(
                    GameManager.Instance.ModeStateMachine,
                    GameManager.Instance.Events,
                    minZoomDistance,
                    maxZoomDistance,
                    defaultZoomDistance,
                    rotationSpeed,
                    zoomSpeed);
            }
        }

        private void SubscribeModeEvents()
        {
            if (_subscribedToModeEvents || GameManager.Instance == null || GameManager.Instance.Events == null)
            {
                return;
            }

            GameManager.Instance.Events.Subscribe<PlayerModeChangedEvent>(OnPlayerModeChanged);
            _subscribedToModeEvents = true;
        }

        private void UnsubscribeModeEvents()
        {
            if (!_subscribedToModeEvents)
            {
                return;
            }

            if (GameManager.Instance != null && GameManager.Instance.Events != null)
            {
                GameManager.Instance.Events.Unsubscribe<PlayerModeChangedEvent>(OnPlayerModeChanged);
            }
            _subscribedToModeEvents = false;
        }

        private void ConfigureStageLayerIsolation()
        {
            _inspectionLayer = LayerMask.NameToLayer(inspectionLayerName);
            if (_inspectionLayer < 0)
            {
                Debug.LogWarning("[InspectionSystem] Layer '" + inspectionLayerName + "' is not configured in Project Settings -> Tags and Layers.", this);
                return;
            }

            int layerMask = 1 << _inspectionLayer;
            if (inspectionCamera != null)
            {
                inspectionCamera.cullingMask = layerMask;
            }

            if (inspectionLight != null)
            {
                inspectionLight.cullingMask = layerMask;
            }
        }

        private void PrepareInstanceForInspection(GameObject root)
        {
            if (_inspectionLayer >= 0)
            {
                SetLayerRecursively(root.transform, _inspectionLayer);
            }

            Collider[] colliders = root.GetComponentsInChildren<Collider>(includeInactive: true);
            for (int i = 0; i < colliders.Length; i++)
            {
                colliders[i].enabled = false;
            }

            Rigidbody[] rigidbodies = root.GetComponentsInChildren<Rigidbody>(includeInactive: true);
            for (int i = 0; i < rigidbodies.Length; i++)
            {
                rigidbodies[i].isKinematic = true;
                rigidbodies[i].detectCollisions = false;
            }
        }

        private static void SetLayerRecursively(Transform node, int layer)
        {
            node.gameObject.layer = layer;
            for (int i = 0; i < node.childCount; i++)
            {
                SetLayerRecursively(node.GetChild(i), layer);
            }
        }

        private void ApplyAnchorDistance()
        {
            if (objectAnchor != null && _logic != null)
            {
                objectAnchor.localPosition = new Vector3(0f, 0f, _logic.ZoomDistance);
            }
        }

        private void SetStageActive(bool active)
        {
            if (inspectionCamera != null)
            {
                inspectionCamera.enabled = active;
            }

            if (inspectionLight != null)
            {
                inspectionLight.enabled = active;
            }
        }

        private void ClearSpawnedInstance()
        {
            if (_spawnedInstance != null)
            {
                Destroy(_spawnedInstance);
                _spawnedInstance = null;
            }
        }
    }
}
