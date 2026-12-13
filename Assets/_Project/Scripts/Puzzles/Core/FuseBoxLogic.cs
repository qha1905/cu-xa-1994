using System;
using System.Collections.Generic;
using HorrorGame.Core;
using HorrorGame.Inventory;

namespace HorrorGame.Puzzles
{
    public enum FuseBoxInteractOutcome
    {
        InstalledPartial = 0,
        Solved = 1,
        MissingFuse = 2,
        AlreadySolved = 3
    }

    /// <summary>
    /// Pure C# fuse box puzzle model supporting N configurable fuse slots (shared or distinct ItemIds),
    /// partial installation from Inventory, Vietnamese progress Toast notifications, and ISaveable persistence.
    /// </summary>
    public sealed class FuseBoxLogic : ISaveable
    {
        private readonly EventBus _eventBus;
        private readonly Action _onSolvedLocal;
        private readonly Action _onRestored;
        private readonly string[] _requiredItemIds;
        private readonly bool[] _slotFilled;

        public string UniqueId { get; }
        public int TotalSlots => _requiredItemIds.Length;
        public int InstalledCount { get; private set; }
        public bool IsSolved { get; private set; }

        public FuseBoxLogic(
            string uniqueId,
            IReadOnlyList<string> requiredItemIds,
            EventBus eventBus = null,
            Action onSolvedLocal = null,
            Action onRestored = null)
        {
            UniqueId = string.IsNullOrWhiteSpace(uniqueId) ? "fusebox_unnamed" : uniqueId;
            _eventBus = eventBus;
            _onSolvedLocal = onSolvedLocal;
            _onRestored = onRestored;

            if (requiredItemIds == null || requiredItemIds.Count == 0)
            {
                _requiredItemIds = new[] { "fuse" };
            }
            else
            {
                _requiredItemIds = new string[requiredItemIds.Count];
                for (int i = 0; i < requiredItemIds.Count; i++)
                {
                    _requiredItemIds[i] = string.IsNullOrWhiteSpace(requiredItemIds[i]) ? "fuse" : requiredItemIds[i];
                }
            }

            _slotFilled = new bool[_requiredItemIds.Length];
        }

        public bool IsSlotFilled(int slotIndex)
        {
            return slotIndex >= 0 && slotIndex < _slotFilled.Length && _slotFilled[slotIndex];
        }

        public string GetInteractionPrompt()
        {
            if (IsSolved)
            {
                return string.Empty;
            }

            return "[E] Bảng cầu dao (" + InstalledCount + "/" + TotalSlots + ")";
        }

        public FuseBoxInteractOutcome TryInteract(InventoryModel inventory)
        {
            if (IsSolved)
            {
                return FuseBoxInteractOutcome.AlreadySolved;
            }

            int installedThisAttempt = 0;
            if (inventory != null)
            {
                for (int i = 0; i < _requiredItemIds.Length; i++)
                {
                    if (_slotFilled[i])
                    {
                        continue;
                    }

                    string requiredId = _requiredItemIds[i];
                    if (inventory.TryConsumeItem(requiredId, 1))
                    {
                        _slotFilled[i] = true;
                        InstalledCount++;
                        installedThisAttempt++;
                    }
                }
            }

            if (installedThisAttempt == 0)
            {
                _eventBus?.Publish(new ToastNotificationEvent(
                    "Thiếu cầu chì phù hợp (" + InstalledCount + "/" + TotalSlots + ")."));
                return FuseBoxInteractOutcome.MissingFuse;
            }

            if (InstalledCount >= TotalSlots)
            {
                IsSolved = true;
                _eventBus?.Publish(new ToastNotificationEvent("Đã đóng cầu dao điện."));
                // Run local scene reactions (powering lights, triggering scares) BEFORE auto-save.
                _onSolvedLocal?.Invoke();
                _eventBus?.Publish(new PuzzleSolvedEvent(UniqueId));
                return FuseBoxInteractOutcome.Solved;
            }

            _eventBus?.Publish(new ToastNotificationEvent(
                "Đã lắp " + InstalledCount + "/" + TotalSlots + " cầu chì."));
            return FuseBoxInteractOutcome.InstalledPartial;
        }

        public string CaptureStateJson()
        {
            var filledIndices = new List<int>();
            for (int i = 0; i < _slotFilled.Length; i++)
            {
                if (_slotFilled[i])
                {
                    filledIndices.Add(i);
                }
            }

            var data = new Dictionary<string, object>
            {
                { "isSolved", IsSolved },
                { "filledSlots", filledIndices }
            };
            return SimpleJson.Serialize(data);
        }

        public void RestoreStateJson(string stateJson)
        {
            Dictionary<string, object> data = SimpleJson.DeserializeObject(stateJson);
            IsSolved = SimpleJson.GetBool(data, "isSolved", false);

            for (int i = 0; i < _slotFilled.Length; i++)
            {
                _slotFilled[i] = IsSolved;
            }

            if (!IsSolved)
            {
                List<int> filledIndices = SimpleJson.GetIntList(data, "filledSlots");
                for (int i = 0; i < filledIndices.Count; i++)
                {
                    int idx = filledIndices[i];
                    if (idx >= 0 && idx < _slotFilled.Length)
                    {
                        _slotFilled[idx] = true;
                    }
                }
            }

            InstalledCount = 0;
            for (int i = 0; i < _slotFilled.Length; i++)
            {
                if (_slotFilled[i])
                {
                    InstalledCount++;
                }
            }

            if (InstalledCount >= TotalSlots)
            {
                IsSolved = true;
            }

            _onRestored?.Invoke();
        }
    }
}
