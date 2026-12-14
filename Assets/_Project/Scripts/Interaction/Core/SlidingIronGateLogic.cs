using System;
using System.Collections.Generic;
using HorrorGame.Core;
using HorrorGame.Inventory;

namespace HorrorGame.Interaction
{
    public enum SlidingGateOutcome
    {
        Opened = 0,
        Closed = 1,
        UnlockedAndOpened = 2,
        LockedMissingKey = 3,
        LockedByPuzzle = 4,
        Locked = 5
    }

    /// <summary>
    /// Pure C# state model for a Vietnamese accordion sliding iron gate (cửa sắt xếp)
    /// supporting key unlock from Inventory, external Puzzle unlock, ScareTrigger SlamShut/ForceLock,
    /// and ISaveable JSON persistence.
    /// </summary>
    public sealed class SlidingIronGateLogic : ISaveable
    {
        private readonly EventBus _eventBus;
        private readonly Action _onRestored;

        public string UniqueId { get; }
        public bool IsLocked { get; private set; }
        public bool IsOpen { get; private set; }
        public bool LockedByPuzzle { get; private set; }
        public bool IsForceLocked { get; private set; }
        public string RequiredKeyId { get; }
        public string RequiredKeyDisplayName { get; }
        public bool ConsumeKeyOnUse { get; }

        public SlidingIronGateLogic(
            string uniqueId,
            bool isLocked = false,
            string requiredKeyId = "",
            string requiredKeyDisplayName = "",
            bool lockedByPuzzle = false,
            bool consumeKeyOnUse = true,
            EventBus eventBus = null,
            Action onRestored = null)
        {
            UniqueId = string.IsNullOrWhiteSpace(uniqueId) ? "iron_gate_unnamed" : uniqueId;
            IsLocked = isLocked || lockedByPuzzle;
            LockedByPuzzle = lockedByPuzzle;
            IsForceLocked = false;
            RequiredKeyId = requiredKeyId ?? string.Empty;
            RequiredKeyDisplayName = string.IsNullOrWhiteSpace(requiredKeyDisplayName)
                ? RequiredKeyId
                : requiredKeyDisplayName;
            ConsumeKeyOnUse = consumeKeyOnUse;
            _eventBus = eventBus;
            _onRestored = onRestored;
        }

        public string GetInteractionPrompt()
        {
            return IsOpen ? "[E] Kéo đóng cửa sắt" : "[E] Kéo mở cửa sắt";
        }

        public SlidingGateOutcome TryInteract(InventoryModel inventory)
        {
            if (!IsLocked)
            {
                IsOpen = !IsOpen;
                return IsOpen ? SlidingGateOutcome.Opened : SlidingGateOutcome.Closed;
            }

            if (IsForceLocked)
            {
                _eventBus?.Publish(new ToastNotificationEvent("Cửa sắt xếp đã bị khóa chặt."));
                return SlidingGateOutcome.Locked;
            }

            if (LockedByPuzzle)
            {
                _eventBus?.Publish(new ToastNotificationEvent("Cửa sắt xếp bị khóa điện — cần đóng lại cầu dao tổng."));
                return SlidingGateOutcome.LockedByPuzzle;
            }

            if (!string.IsNullOrWhiteSpace(RequiredKeyId))
            {
                if (inventory != null && inventory.HasItem(RequiredKeyId, 1))
                {
                    if (ConsumeKeyOnUse)
                    {
                        inventory.TryConsumeItem(RequiredKeyId, 1);
                    }

                    IsLocked = false;
                    IsOpen = true;
                    _eventBus?.Publish(new ToastNotificationEvent("Đã mở khóa cửa sắt bằng " + RequiredKeyDisplayName + "."));
                    return SlidingGateOutcome.UnlockedAndOpened;
                }

                _eventBus?.Publish(new ToastNotificationEvent("Cần " + RequiredKeyDisplayName + " để mở cửa sắt xếp."));
                return SlidingGateOutcome.LockedMissingKey;
            }

            _eventBus?.Publish(new ToastNotificationEvent("Cửa sắt xếp đã bị khóa chặt."));
            return SlidingGateOutcome.Locked;
        }

        public void Unlock()
        {
            IsLocked = false;
            LockedByPuzzle = false;
            IsForceLocked = false;
        }

        public void SlamShut()
        {
            IsOpen = false;
        }

        public void ForceLock()
        {
            IsOpen = false;
            IsLocked = true;
            IsForceLocked = true;
        }

        public string CaptureStateJson()
        {
            var dict = new Dictionary<string, object>
            {
                ["isLocked"] = IsLocked,
                ["isOpen"] = IsOpen,
                ["lockedByPuzzle"] = LockedByPuzzle,
                ["isForceLocked"] = IsForceLocked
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

            IsLocked = SimpleJson.GetBool(dict, "isLocked", IsLocked);
            IsOpen = SimpleJson.GetBool(dict, "isOpen", IsOpen);
            LockedByPuzzle = SimpleJson.GetBool(dict, "lockedByPuzzle", LockedByPuzzle);
            IsForceLocked = SimpleJson.GetBool(dict, "isForceLocked", IsForceLocked);
            _onRestored?.Invoke();
        }
    }
}
