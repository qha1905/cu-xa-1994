using System;
using System.Collections.Generic;
using HorrorGame.Core;
using HorrorGame.Inventory;

namespace HorrorGame.Interaction
{
    public enum PondRetrieveOutcome
    {
        Retrieved = 0,
        MissingTool = 1,
        AlreadyRetrieved = 2
    }

    /// <summary>
    /// Pure C# logic for retrieving a submerged item from the backyard duckweed pond using a long hook tool.
    /// Persists retrieved state via ISaveable.
    /// </summary>
    public sealed class PondRetrievalLogic : ISaveable
    {
        private readonly EventBus _eventBus;
        private readonly Action _onStateChanged;
        private readonly string _requiredToolId;
        private readonly string _requiredToolName;
        private readonly string _rewardItemId;
        private readonly string _rewardItemName;

        public string UniqueId { get; }
        public bool IsRetrieved { get; private set; }

        public PondRetrievalLogic(
            string uniqueId,
            string requiredToolId,
            string requiredToolName,
            string rewardItemId,
            string rewardItemName,
            EventBus eventBus = null,
            Action onStateChanged = null)
        {
            UniqueId = string.IsNullOrWhiteSpace(uniqueId) ? "pond_retrieval" : uniqueId;
            _requiredToolId = requiredToolId ?? string.Empty;
            _requiredToolName = string.IsNullOrWhiteSpace(requiredToolName) ? "Cây móc sắt dài" : requiredToolName;
            _rewardItemId = rewardItemId ?? string.Empty;
            _rewardItemName = string.IsNullOrWhiteSpace(rewardItemName) ? "Vật phẩm dưới ao" : rewardItemName;
            _eventBus = eventBus;
            _onStateChanged = onStateChanged;
        }

        public string GetPrompt()
        {
            return IsRetrieved ? string.Empty : "[E] Vớt vật chìm dưới ao bèo";
        }

        public PondRetrieveOutcome TryRetrieve(InventoryModel inventory)
        {
            if (IsRetrieved)
            {
                return PondRetrieveOutcome.AlreadyRetrieved;
            }

            if (inventory == null || (!string.IsNullOrWhiteSpace(_requiredToolId) && !inventory.HasItem(_requiredToolId, 1)))
            {
                _eventBus?.Publish(new ToastNotificationEvent(
                    "Vật nằm sâu dưới lớp bèo — cần có " + _requiredToolName + " để vớt lên."));
                return PondRetrieveOutcome.MissingTool;
            }

            IsRetrieved = true;
            if (!string.IsNullOrWhiteSpace(_rewardItemId))
            {
                inventory.AddItem(_rewardItemId, 1);
            }

            _eventBus?.Publish(new ToastNotificationEvent("Đã vớt được: " + _rewardItemName));
            _onStateChanged?.Invoke();
            return PondRetrieveOutcome.Retrieved;
        }

        public string CaptureStateJson()
        {
            return SimpleJson.Serialize(new Dictionary<string, object>
            {
                ["isRetrieved"] = IsRetrieved
            });
        }

        public void RestoreStateJson(string stateJson)
        {
            Dictionary<string, object> dict = SimpleJson.DeserializeObject(stateJson);
            if (dict == null)
            {
                return;
            }

            IsRetrieved = SimpleJson.GetBool(dict, "isRetrieved", IsRetrieved);
            _onStateChanged?.Invoke();
        }
    }
}
