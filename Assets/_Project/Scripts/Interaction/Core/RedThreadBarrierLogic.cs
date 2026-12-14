using System;
using System.Collections.Generic;
using HorrorGame.Core;
using HorrorGame.Inventory;

namespace HorrorGame.Interaction
{
    public enum BarrierClearOutcome
    {
        Cleared = 0,
        AlreadyCleared = 1,
        MissingTool = 2
    }

    /// <summary>
    /// Pure C# state model for a red-thread ritual barrier blocking a narrow alley.
    /// Requires a specific tool Item (e.g. Scissors) in Inventory to clear and persists via ISaveable.
    /// </summary>
    public sealed class RedThreadBarrierLogic : ISaveable
    {
        private readonly EventBus _eventBus;
        private readonly Action _onRestored;

        public string UniqueId { get; }
        public string RequiredToolId { get; }
        public string RequiredToolDisplayName { get; }
        public bool ConsumeToolOnUse { get; }
        public bool IsCleared { get; private set; }

        public RedThreadBarrierLogic(
            string uniqueId,
            string requiredToolId = "item_scissors",
            string requiredToolDisplayName = "Kéo cắt",
            bool consumeToolOnUse = false,
            EventBus eventBus = null,
            Action onRestored = null)
        {
            UniqueId = string.IsNullOrWhiteSpace(uniqueId) ? "red_thread_barrier" : uniqueId;
            RequiredToolId = string.IsNullOrWhiteSpace(requiredToolId) ? "item_scissors" : requiredToolId;
            RequiredToolDisplayName = string.IsNullOrWhiteSpace(requiredToolDisplayName)
                ? RequiredToolId
                : requiredToolDisplayName;
            ConsumeToolOnUse = consumeToolOnUse;
            _eventBus = eventBus;
            _onRestored = onRestored;
        }

        public string GetInteractionPrompt()
        {
            return IsCleared ? string.Empty : "[E] Cắt mạng dây chỉ đỏ";
        }

        public BarrierClearOutcome TryClear(InventoryModel inventory)
        {
            if (IsCleared)
            {
                return BarrierClearOutcome.AlreadyCleared;
            }

            if (inventory == null || !inventory.HasItem(RequiredToolId, 1))
            {
                _eventBus?.Publish(new ToastNotificationEvent(
                    "Mạng dây chỉ đỏ chăng kín lối — cần " + RequiredToolDisplayName + " để cắt."));
                return BarrierClearOutcome.MissingTool;
            }

            if (ConsumeToolOnUse)
            {
                inventory.TryConsumeItem(RequiredToolId, 1);
            }

            IsCleared = true;
            _eventBus?.Publish(new ToastNotificationEvent("Đã cắt đứt mạng dây chỉ đỏ."));
            return BarrierClearOutcome.Cleared;
        }

        public string CaptureStateJson()
        {
            var dict = new Dictionary<string, object>
            {
                ["isCleared"] = IsCleared
            };
            return SimpleJson.Serialize(dict);
        }

        public void RestoreStateJson(string stateJson)
        {
            Dictionary<string, object> dict = SimpleJson.DeserializeObject(stateJson);
            if (dict == null)
            {
                return;
            }

            IsCleared = SimpleJson.GetBool(dict, "isCleared", IsCleared);
            _onRestored?.Invoke();
        }
    }
}
