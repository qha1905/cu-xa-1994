using HorrorGame.Core;
using HorrorGame.Inventory;
using HorrorGame.Player;
using UnityEngine;
using UnityEngine.Events;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// Thin Unity adapter for retrieving a submerged item from the backyard pond using a long iron hook.
    /// </summary>
    public sealed class PondRetrievalInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private ItemData requiredTool;
        [SerializeField] private string requiredToolIdOverride = "item_long_hook";
        [SerializeField] private ItemData rewardItem;
        [SerializeField] private GameObject submergedVisual;
        [SerializeField] private AudioClip retrieveSfx;
        [SerializeField] private string saveUniqueId = "dt_pond_retrieval";
        [SerializeField] private UnityEvent onRetrieved;

        public UnityEvent OnRetrieved => onRetrieved;

        private PondRetrievalLogic _logic;

        private void Awake()
        {
            string toolId = !string.IsNullOrWhiteSpace(requiredToolIdOverride)
                ? requiredToolIdOverride
                : (requiredTool != null ? requiredTool.ItemId : string.Empty);
            string toolName = requiredTool != null ? requiredTool.DisplayName : "Cây móc sắt dài";
            string rewId = rewardItem != null ? rewardItem.ItemId : string.Empty;
            string rewName = rewardItem != null ? rewardItem.DisplayName : "Vật phẩm dưới ao";

            EventBus events = GameManager.Instance != null ? GameManager.Instance.Events : null;
            _logic = new PondRetrievalLogic(
                string.IsNullOrWhiteSpace(saveUniqueId) ? gameObject.name : saveUniqueId,
                toolId,
                toolName,
                rewId,
                rewName,
                events,
                ApplyVisualState);

            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.Register(_logic);
            }

            ApplyVisualState();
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
            return _logic != null ? _logic.GetPrompt() : string.Empty;
        }

        public void Interact(FirstPersonController player)
        {
            if (_logic == null || _logic.IsRetrieved || player == null || player.InventoryManager == null)
            {
                return;
            }

            if (rewardItem != null)
            {
                player.InventoryManager.RegisterItemData(rewardItem);
            }

            if (_logic.TryRetrieve(player.InventoryManager.Model) == PondRetrieveOutcome.Retrieved)
            {
                if (AudioManager.Instance != null && retrieveSfx != null)
                {
                    AudioManager.Instance.PlaySfx3D(retrieveSfx, transform.position);
                }
                onRetrieved?.Invoke();
            }
        }

        private void ApplyVisualState()
        {
            if (_logic == null)
            {
                return;
            }

            bool retrieved = _logic.IsRetrieved;
            if (submergedVisual != null)
            {
                submergedVisual.SetActive(!retrieved);
            }

            Collider col = GetComponent<Collider>();
            if (col != null)
            {
                col.enabled = !retrieved;
            }
        }
    }
}
