using HorrorGame.Core;
using HorrorGame.Inventory;
using HorrorGame.Player;
using UnityEngine;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// World collectable Item adapter. Registers with SaveManager for the scene lifetime so collected
    /// items stay hidden across Save/Load without losing their ISaveable registration when deactivated.
    /// </summary>
    public sealed class ItemPickup : MonoBehaviour, IInteractable
    {
        [Header("Item")]
        [SerializeField] private ItemData itemData;
        [SerializeField] private int quantity = 1;
        [SerializeField] private AudioClip pickupSfx;

        [Header("Persistence")]
        [SerializeField] private string saveUniqueId;

        private PickupStateLogic _state;

        private void Awake()
        {
            string uniqueId = string.IsNullOrWhiteSpace(saveUniqueId) ? gameObject.name : saveUniqueId;
            string itemId = itemData != null ? itemData.ItemId : string.Empty;
            string displayName = itemData != null ? itemData.DisplayName : gameObject.name;

            EventBus events = GameManager.Instance != null ? GameManager.Instance.Events : null;
            _state = new PickupStateLogic(uniqueId, itemId, displayName, quantity, events, ApplyVisibility);
        }

        private void Start()
        {
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.Register(_state);
            }
        }

        private void OnDestroy()
        {
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.Unregister(_state);
            }
        }

        public string GetInteractionPrompt()
        {
            return _state != null ? _state.GetInteractionPrompt() : "[E] Nhặt vật phẩm";
        }

        public void Interact(FirstPersonController player)
        {
            if (_state == null || _state.IsCollected || player == null || player.InventoryManager == null)
            {
                return;
            }

            if (itemData != null)
            {
                player.InventoryManager.RegisterItemData(itemData);
            }

            if (!_state.TryCollect(player.InventoryManager.Model))
            {
                return;
            }

            if (AudioManager.Instance != null && pickupSfx != null)
            {
                AudioManager.Instance.PlaySfx2D(pickupSfx);
            }

            ApplyVisibility();
        }

        private void ApplyVisibility()
        {
            if (_state != null)
            {
                gameObject.SetActive(!_state.IsCollected);
            }
        }
    }
}
