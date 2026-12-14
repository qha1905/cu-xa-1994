using System;
using System.Collections.Generic;
using HorrorGame.Core;
using HorrorGame.Inventory;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// Pure C# ISaveable logic for safe oil lamps lit using matches (item_matches).
    /// Creates a warm safe-zone radius that repels the patrolling Stalker.
    /// </summary>
    public sealed class SafeOilLampLogic : ISaveable
    {
        private readonly EventBus _eventBus;
        private readonly Action _onStateChanged;
        private readonly string _requiredMatchId;

        public string UniqueId { get; }
        public bool IsLit { get; private set; }

        public SafeOilLampLogic(
            string uniqueId,
            string requiredMatchId = "item_matches",
            EventBus eventBus = null,
            Action onStateChanged = null)
        {
            UniqueId = string.IsNullOrWhiteSpace(uniqueId) ? "dt_oil_lamp" : uniqueId;
            _requiredMatchId = string.IsNullOrWhiteSpace(requiredMatchId) ? "item_matches" : requiredMatchId;
            _eventBus = eventBus;
            _onStateChanged = onStateChanged;
        }

        public string GetPrompt()
        {
            return IsLit ? string.Empty : "[E] Thắp đèn dầu an toàn (Hộp diêm)";
        }

        public bool TryLight(InventoryModel inventory)
        {
            if (IsLit)
            {
                return false;
            }

            if (inventory == null || !inventory.HasItem(_requiredMatchId, 1))
            {
                _eventBus?.Publish(new ToastNotificationEvent("Cần có Hộp diêm để thắp đèn dầu."));
                return false;
            }

            IsLit = true;
            _eventBus?.Publish(new ToastNotificationEvent("Đã thắp đèn dầu — ánh lửa vàng đẩy lùi bóng tối xung quanh."));
            _onStateChanged?.Invoke();
            return true;
        }

        public string CaptureStateJson()
        {
            return SimpleJson.Serialize(new Dictionary<string, object>
            {
                ["isLit"] = IsLit
            });
        }

        public void RestoreStateJson(string stateJson)
        {
            Dictionary<string, object> dict = SimpleJson.DeserializeObject(stateJson);
            if (dict == null)
            {
                return;
            }

            IsLit = SimpleJson.GetBool(dict, "isLit", IsLit);
            _onStateChanged?.Invoke();
        }
    }
}
