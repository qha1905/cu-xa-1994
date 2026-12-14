using System;
using System.Collections.Generic;
using HorrorGame.Core;
using HorrorGame.Inventory;

namespace HorrorGame.Interaction
{
    public enum FlameLightOutcome
    {
        Lit = 0,
        MissingMatches = 1,
        AlreadyLit = 2
    }

    /// <summary>
    /// Pure C# logic for lighting outdoor shrines (Bàn thờ Ông Thiên, Miếu Vườn Chuối) with matches.
    /// Lighting shrines illuminates dark garden landmarks and can reveal hidden rewards.
    /// </summary>
    public sealed class FlameRitualLogic : ISaveable
    {
        private readonly EventBus _eventBus;
        private readonly Action _onStateChanged;
        private readonly string _requiredMatchId;
        private readonly string _shrineName;

        public string UniqueId { get; }
        public bool IsLit { get; private set; }

        public FlameRitualLogic(
            string uniqueId,
            string requiredMatchId,
            string shrineName,
            EventBus eventBus = null,
            Action onStateChanged = null)
        {
            UniqueId = string.IsNullOrWhiteSpace(uniqueId) ? "flame_ritual" : uniqueId;
            _requiredMatchId = requiredMatchId ?? string.Empty;
            _shrineName = string.IsNullOrWhiteSpace(shrineName) ? "bàn thờ" : shrineName;
            _eventBus = eventBus;
            _onStateChanged = onStateChanged;
        }

        public string GetPrompt()
        {
            return IsLit ? string.Empty : "[E] Thắp nhang " + _shrineName;
        }

        public FlameLightOutcome TryLight(InventoryModel inventory)
        {
            if (IsLit)
            {
                return FlameLightOutcome.AlreadyLit;
            }

            if (inventory == null || (!string.IsNullOrWhiteSpace(_requiredMatchId) && !inventory.HasItem(_requiredMatchId, 1)))
            {
                _eventBus?.Publish(new ToastNotificationEvent("Cần có Hộp diêm để thắp nhang " + _shrineName + "."));
                return FlameLightOutcome.MissingMatches;
            }

            IsLit = true;
            _eventBus?.Publish(new ToastNotificationEvent("Đã thắp nhang " + _shrineName + " — ánh lửa ấm xua tan màn sương."));
            _onStateChanged?.Invoke();
            return FlameLightOutcome.Lit;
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
