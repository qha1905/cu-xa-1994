using System;
using System.Collections.Generic;
using HorrorGame.Core;
using HorrorGame.Inventory;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// Pure C# state for world ItemPickup objects ensuring collected items stay hidden across Save/Load.
    /// </summary>
    public sealed class PickupStateLogic : ISaveable
    {
        private readonly EventBus _eventBus;
        private readonly Action _onRestored;

        public string UniqueId { get; }
        public string ItemId { get; }
        public string DisplayName { get; }
        public int Quantity { get; }
        public bool IsCollected { get; private set; }

        public PickupStateLogic(
            string uniqueId,
            string itemId,
            string displayName,
            int quantity = 1,
            EventBus eventBus = null,
            Action onRestored = null)
        {
            UniqueId = string.IsNullOrWhiteSpace(uniqueId) ? "pickup_unnamed" : uniqueId;
            ItemId = itemId ?? string.Empty;
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? ItemId : displayName;
            Quantity = Math.Max(1, quantity);
            _eventBus = eventBus;
            _onRestored = onRestored;
        }

        public string GetInteractionPrompt()
        {
            return "[E] Nhặt " + DisplayName;
        }

        public bool TryCollect(InventoryModel inventory)
        {
            if (IsCollected || inventory == null || string.IsNullOrWhiteSpace(ItemId))
            {
                return false;
            }

            if (!inventory.AddItem(ItemId, Quantity))
            {
                return false;
            }

            IsCollected = true;
            _eventBus?.Publish(new ToastNotificationEvent("Đã nhặt " + DisplayName + "."));
            return true;
        }

        public string CaptureStateJson()
        {
            var data = new Dictionary<string, object>
            {
                { "isCollected", IsCollected }
            };
            return SimpleJson.Serialize(data);
        }

        public void RestoreStateJson(string stateJson)
        {
            Dictionary<string, object> data = SimpleJson.DeserializeObject(stateJson);
            IsCollected = SimpleJson.GetBool(data, "isCollected", false);
            _onRestored?.Invoke();
        }
    }
}
