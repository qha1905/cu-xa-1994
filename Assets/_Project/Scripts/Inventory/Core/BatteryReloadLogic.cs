using System;
using HorrorGame.Core;
using HorrorGame.Player;

namespace HorrorGame.Inventory
{
    public enum BatteryReloadResult
    {
        Recharged = 0,
        AlreadyFull = 1,
        NoBatteryInInventory = 2,
        BlockedByMode = 3
    }

    /// <summary>
    /// Coordinates R-key flashlight battery reloading between InventoryModel and FlashlightModel.
    /// </summary>
    public sealed class BatteryReloadLogic
    {
        public const string DefaultBatteryItemId = "battery";

        private readonly InventoryModel _inventory;
        private readonly FlashlightModel _flashlight;
        private readonly EventBus _eventBus;
        private readonly string _batteryItemId;
        private readonly float _rechargeAmount;

        public BatteryReloadLogic(
            InventoryModel inventory,
            FlashlightModel flashlight,
            EventBus eventBus = null,
            string batteryItemId = DefaultBatteryItemId,
            float rechargeAmount = FlashlightModel.DefaultRechargeAmount)
        {
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            _flashlight = flashlight ?? throw new ArgumentNullException(nameof(flashlight));
            _eventBus = eventBus;
            _batteryItemId = string.IsNullOrWhiteSpace(batteryItemId) ? DefaultBatteryItemId : batteryItemId;
            _rechargeAmount = rechargeAmount > 0f ? rechargeAmount : FlashlightModel.DefaultRechargeAmount;
        }

        public BatteryReloadResult TryReload(PlayerMode currentMode)
        {
            if (currentMode != PlayerMode.Exploring)
            {
                return BatteryReloadResult.BlockedByMode;
            }

            if (_flashlight.BatteryPercent >= FlashlightModel.MaxBatteryPercent)
            {
                _eventBus?.Publish(new ToastNotificationEvent("Pin đèn pin đã đầy."));
                return BatteryReloadResult.AlreadyFull;
            }

            if (!_inventory.HasItem(_batteryItemId, 1))
            {
                _eventBus?.Publish(new ToastNotificationEvent("Không còn pin dự phòng."));
                return BatteryReloadResult.NoBatteryInInventory;
            }

            if (!_flashlight.TryRecharge(_rechargeAmount))
            {
                _eventBus?.Publish(new ToastNotificationEvent("Pin đèn pin đã đầy."));
                return BatteryReloadResult.AlreadyFull;
            }

            _inventory.TryConsumeItem(_batteryItemId, 1);
            _eventBus?.Publish(new ToastNotificationEvent("Đã thay pin đèn pin."));
            return BatteryReloadResult.Recharged;
        }
    }
}
