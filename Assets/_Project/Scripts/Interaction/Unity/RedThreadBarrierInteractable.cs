using HorrorGame.Core;
using HorrorGame.Inventory;
using HorrorGame.Player;
using UnityEngine;
using UnityEngine.Events;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// Red-thread ritual alley barrier that requires a Scissors Item in Inventory to cut through.
    /// Disables its visual cluster and blocking collider when cleared and persists via SaveManager.
    /// </summary>
    public sealed class RedThreadBarrierInteractable : MonoBehaviour, IInteractable
    {
        [Header("Requirement")]
        [SerializeField] private ItemData requiredTool;
        [SerializeField] private string requiredToolIdOverride = "item_scissors";
        [SerializeField] private string requiredToolDisplayNameOverride = "Kéo cắt";
        [SerializeField] private bool consumeToolOnUse;

        [Header("Visuals & Blocking")]
        [SerializeField] private GameObject threadVisualRoot;
        [SerializeField] private Collider blockingCollider;

        [Header("Audio & Events")]
        [SerializeField] private AudioClip cutSfx;
        [SerializeField] private UnityEvent onBarrierCleared = new UnityEvent();

        [Header("Persistence")]
        [SerializeField] private string saveUniqueId;

        private RedThreadBarrierLogic _logic;

        public RedThreadBarrierLogic Logic => _logic;
        public UnityEvent OnBarrierCleared => onBarrierCleared;

        private void Awake()
        {
            string uniqueId = string.IsNullOrWhiteSpace(saveUniqueId) ? gameObject.name : saveUniqueId;
            string toolId = !string.IsNullOrWhiteSpace(requiredToolIdOverride)
                ? requiredToolIdOverride
                : (requiredTool != null ? requiredTool.ItemId : "item_scissors");
            string toolName = !string.IsNullOrWhiteSpace(requiredToolDisplayNameOverride)
                ? requiredToolDisplayNameOverride
                : (requiredTool != null ? requiredTool.DisplayName : toolId);

            EventBus events = GameManager.Instance != null ? GameManager.Instance.Events : null;
            _logic = new RedThreadBarrierLogic(
                uniqueId,
                toolId,
                toolName,
                consumeToolOnUse,
                events,
                ApplyVisualState);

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
            return _logic != null ? _logic.GetInteractionPrompt() : "[E] Cắt mạng dây chỉ đỏ";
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

            if (_logic.TryClear(inventory) == BarrierClearOutcome.Cleared)
            {
                if (cutSfx != null && AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlaySfx3D(cutSfx, transform.position);
                }

                ApplyVisualState();
                onBarrierCleared?.Invoke();
            }
        }

        private void ApplyVisualState()
        {
            bool cleared = _logic != null && _logic.IsCleared;
            if (threadVisualRoot != null)
            {
                threadVisualRoot.SetActive(!cleared);
            }

            if (blockingCollider != null)
            {
                blockingCollider.enabled = !cleared;
            }

            Collider[] cols = GetComponents<Collider>();
            for (int i = 0; i < cols.Length; i++)
            {
                cols[i].enabled = !cleared;
            }
        }
    }
}
