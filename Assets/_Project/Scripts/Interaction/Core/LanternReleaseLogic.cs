using System;
using System.Collections.Generic;
using HorrorGame.Core;
using HorrorGame.Inventory;

namespace HorrorGame.Interaction
{
    public enum LanternReleaseOutcome
    {
        Released = 0,
        MissingItems = 1,
        AlreadyReleased = 2
    }

    /// <summary>
    /// Pure C# ISaveable logic for the Secret Ending Lantern Release ritual at the Canal Pier (Zone 4A).
    /// Requires item_ut_doll, item_paper_lantern, and item_matches (consumes doll & lantern).
    /// </summary>
    public sealed class LanternReleaseLogic : ISaveable
    {
        public const string DollItemId = "item_ut_doll";
        public const string LanternItemId = "item_paper_lantern";
        public const string MatchesItemId = "item_matches";

        private readonly EventBus _eventBus;
        private readonly Action _onStateChanged;

        public string UniqueId { get; }
        public bool IsReleased { get; private set; }

        public LanternReleaseLogic(
            string uniqueId = "dt_lantern_z4a",
            EventBus eventBus = null,
            Action onStateChanged = null)
        {
            UniqueId = string.IsNullOrWhiteSpace(uniqueId) ? "dt_lantern_z4a" : uniqueId;
            _eventBus = eventBus;
            _onStateChanged = onStateChanged;
        }

        public string GetPrompt()
        {
            return IsReleased ? string.Empty : "[E] Thả Đèn Hoa Đăng & Búp bê Bé Út xuống bến nước";
        }

        public LanternReleaseOutcome TryRelease(InventoryModel inventory)
        {
            if (IsReleased)
            {
                return LanternReleaseOutcome.AlreadyReleased;
            }

            List<string> missing = new List<string>();
            if (inventory == null || !inventory.HasItem(DollItemId, 1))
            {
                missing.Add("Búp bê vải Bé Út");
            }
            if (inventory == null || !inventory.HasItem(LanternItemId, 1))
            {
                missing.Add("Đèn hoa đăng giấy");
            }
            if (inventory == null || !inventory.HasItem(MatchesItemId, 1))
            {
                missing.Add("Hộp diêm");
            }

            if (missing.Count > 0)
            {
                _eventBus?.Publish(new ToastNotificationEvent(
                    "Cần đủ vật phẩm để thả hoa đăng: còn thiếu " + string.Join(", ", missing) + "."));
                return LanternReleaseOutcome.MissingItems;
            }

            inventory.TryConsumeItem(DollItemId, 1);
            inventory.TryConsumeItem(LanternItemId, 1);
            IsReleased = true;

            _eventBus?.Publish(new ToastNotificationEvent("Đèn hoa đăng đã trôi ra giữa đầm sen — oán khí lắng dịu."));
            _eventBus?.Publish(new LanternReleasedEvent());
            _onStateChanged?.Invoke();
            return LanternReleaseOutcome.Released;
        }

        public string CaptureStateJson()
        {
            return SimpleJson.Serialize(new Dictionary<string, object>
            {
                ["isReleased"] = IsReleased
            });
        }

        public void RestoreStateJson(string stateJson)
        {
            Dictionary<string, object> dict = SimpleJson.DeserializeObject(stateJson);
            if (dict == null)
            {
                return;
            }

            IsReleased = SimpleJson.GetBool(dict, "isReleased", IsReleased);
            _onStateChanged?.Invoke();
        }
    }
}
