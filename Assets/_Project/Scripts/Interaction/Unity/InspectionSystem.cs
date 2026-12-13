using HorrorGame.Core;
using HorrorGame.Inventory;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// URP Overlay Camera 3D inspection stage on the dedicated "Inspection" layer.
    /// Prevents wall clipping and guarantees clear lighting for both world Inspectables and Inventory Items.
    /// </summary>
    public sealed class InspectionSystem : MonoBehaviour
    {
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
        private int _inspectionLayer = -1;
        private bool _openedThisFrame;

        public bool IsInspecting => _logic != null && _logic.IsInspecting;

        private void Awake()
        {
            _inspectionLayer = LayerMask.NameToLayer(inspectionLayerName);
            if (_inspectionLayer < 0)
            {
                Debug.LogWarning("[InspectionSystem] Layer '" + inspectionLayerName + "' is not configured in Project Settings -> Tags and Layers.", this);
            }

            if (GameManager.Instance != null && GameManager.Instance.ModeStateMachine != null)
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

            SetStageActive(false);
        }

        private void Start()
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

        private void OnDisable()
        {
            if (IsInspecting)
            {
                CloseInspection();
            }
        }

        private void Update()
        {
            if (_logic == null || !_logic.IsInspecting)
            {
                return;
            }

            if (_openedThisFrame)
            {
                _openedThisFrame = false;
                return;
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null &&
                (keyboard.escapeKey.wasPressedThisFrame || keyboard.eKey.wasPressedThisFrame))
            {
                CloseInspection();
                return;
            }

            Mouse mouse = Mouse.current;
            if (mouse == null || _spawnedInstance == null || inspectionCamera == null)
            {
                return;
            }

            if (mouse.leftButton.isPressed)
            {
                Vector2 delta = mouse.delta.ReadValue();
                if (delta.sqrMagnitude > 0.0001f)
                {
                    _logic.ApplyRotationDelta(delta.x, delta.y);
                    Transform camTransform = inspectionCamera.transform;
                    _spawnedInstance.transform.Rotate(camTransform.up, -delta.x * rotationSpeed, Space.World);
                    _spawnedInstance.transform.Rotate(camTransform.right, delta.y * rotationSpeed, Space.World);
                }
            }

            float scrollY = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scrollY) > 0.01f)
            {
                float normalizedScroll = Mathf.Sign(scrollY);
                _logic.ApplyZoomDelta(normalizedScroll);
                ApplyAnchorDistance();
            }
        }

        public bool InspectWorldObject(GameObject prefab3D, string displayName, string description)
        {
            return BeginInspection(prefab3D, displayName, description);
        }

        public bool InspectInventoryItem(ItemData itemData)
        {
            if (itemData == null || !itemData.IsInspectable || itemData.Prefab3D == null)
            {
                return false;
            }

            return BeginInspection(itemData.Prefab3D, itemData.DisplayName, itemData.Description);
        }

        public void CloseInspection()
        {
            if (_logic == null || !_logic.IsInspecting)
            {
                return;
            }

            ClearSpawnedInstance();
            SetStageActive(false);
            _logic.TryEndInspection();

            if (AudioManager.Instance != null && closeSfx != null)
            {
                AudioManager.Instance.PlaySfx2D(closeSfx);
            }
        }

        private bool BeginInspection(GameObject prefab3D, string displayName, string description)
        {
            if (_logic == null || prefab3D == null || objectAnchor == null)
            {
                return false;
            }

            if (!_logic.TryBeginInspection(displayName, description))
            {
                return false;
            }

            ClearSpawnedInstance();
            ApplyAnchorDistance();

            _spawnedInstance = Instantiate(prefab3D, objectAnchor);
            _spawnedInstance.transform.localPosition = Vector3.zero;
            _spawnedInstance.transform.localRotation = Quaternion.identity;

            PrepareInstanceForInspection(_spawnedInstance);
            SetStageActive(true);
            _openedThisFrame = true;

            if (AudioManager.Instance != null && openSfx != null)
            {
                AudioManager.Instance.PlaySfx2D(openSfx);
            }

            return true;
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
