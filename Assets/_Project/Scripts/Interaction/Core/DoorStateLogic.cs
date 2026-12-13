using System;
using System.Collections.Generic;
using HorrorGame.Core;
using HorrorGame.Inventory;

namespace HorrorGame.Interaction
{
    public enum DoorInteractionOutcome
    {
        Opened = 0,
        Closed = 1,
        UnlockedAndOpened = 2,
        LockedMissingKey = 3,
        LockedByPuzzle = 4,
        Locked = 5
    }

    /// <summary>
    /// Pure C# door state model supporting open/close, automatic key unlock from Inventory,
    /// external Puzzle unlocking, ScareTrigger SlamShut/ForceLock, and ISaveable persistence.
    /// </summary>
    public sealed class DoorStateLogic : ISaveable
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

        public DoorStateLogic(
            string uniqueId,
            bool isLocked = false,
            string requiredKeyId = "",
            string requiredKeyDisplayName = "",
            bool lockedByPuzzle = false,
            bool consumeKeyOnUse = true,
            EventBus eventBus = null,
            Action onRestored = null)
        {
            UniqueId = string.IsNullOrWhiteSpace(uniqueId) ? "door_unnamed" : uniqueId;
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
            return IsOpen ? "[E] Đóng cửa" : "[E] Mở cửa";
        }

        public DoorInteractionOutcome TryInteract(InventoryModel inventory)
        {
            if (!IsLocked)
            {
                IsOpen = !IsOpen;
                return IsOpen ? DoorInteractionOutcome.Opened : DoorInteractionOutcome.Closed;
            }

            if (IsForceLocked)
            {
                _eventBus?.Publish(new ToastNotificationEvent("Cửa đã bị khóa chặt."));
                return DoorInteractionOutcome.Locked;
            }

            if (LockedByPuzzle)
            {
                _eventBus?.Publish(new ToastNotificationEvent("Cửa đang bị khóa, cần giải cơ chế khóa trước."));
                return DoorInteractionOutcome.LockedByPuzzle;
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
                    _eventBus?.Publish(new ToastNotificationEvent("Đã mở khóa bằng " + RequiredKeyDisplayName + "."));
                    return DoorInteractionOutcome.UnlockedAndOpened;
                }

                _eventBus?.Publish(new ToastNotificationEvent("Cần " + RequiredKeyDisplayName + " để mở."));
                return DoorInteractionOutcome.LockedMissingKey;
            }

            _eventBus?.Publish(new ToastNotificationEvent("Cửa đã bị khóa chặt."));
            return DoorInteractionOutcome.Locked;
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
            var data = new Dictionary<string, object>
            {
                { "isLocked", IsLocked },
                { "isOpen", IsOpen },
                { "lockedByPuzzle", LockedByPuzzle },
                { "isForceLocked", IsForceLocked }
            };
            return SimpleJson.Serialize(data);
        }

        public void RestoreStateJson(string stateJson)
        {
            Dictionary<string, object> data = SimpleJson.DeserializeObject(stateJson);
            IsLocked = SimpleJson.GetBool(data, "isLocked", IsLocked);
            IsOpen = SimpleJson.GetBool(data, "isOpen", false);
            LockedByPuzzle = SimpleJson.GetBool(data, "lockedByPuzzle", LockedByPuzzle);
            IsForceLocked = SimpleJson.GetBool(data, "isForceLocked", false);
            _onRestored?.Invoke();
        }
    }
}
