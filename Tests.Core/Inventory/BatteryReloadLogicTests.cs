using System.Collections.Generic;
using HorrorGame.Core;
using HorrorGame.Inventory;
using HorrorGame.Player;
using Xunit;

namespace HorrorGame.Tests.Inventory
{
    public class BatteryReloadLogicTests
    {
        [Fact]
        public void Reload_ConsumesOneBatteryAddsFiftyPercentClampedAndPublishesToast()
        {
            var bus = new EventBus();
            var toasts = new List<ToastNotificationEvent>();
            bus.Subscribe<ToastNotificationEvent>(e => toasts.Add(e));

            var inventory = new InventoryModel(bus);
            inventory.AddItem("battery", 2);
            var flashlight = new FlashlightModel(initialBatteryPercent: 30f, eventBus: bus);
            var reloader = new BatteryReloadLogic(inventory, flashlight, bus, batteryItemId: "battery");

            BatteryReloadResult result = reloader.TryReload(PlayerMode.Exploring);

            Assert.Equal(BatteryReloadResult.Recharged, result);
            Assert.Equal(80f, flashlight.BatteryPercent, 3);
            Assert.Equal(1, inventory.GetItemCount("battery"));
            Assert.Single(toasts);
            Assert.Contains("pin", toasts[0].Message.ToLowerInvariant());

            // Second reload clamps to 100% and consumes remaining battery.
            Assert.Equal(BatteryReloadResult.Recharged, reloader.TryReload(PlayerMode.Exploring));
            Assert.Equal(100f, flashlight.BatteryPercent, 3);
            Assert.Equal(0, inventory.GetItemCount("battery"));
        }

        [Fact]
        public void Reload_FailsWithoutConsumingWhenBatteryFullOrMissingOrOutsideExploring()
        {
            var bus = new EventBus();
            var toasts = new List<ToastNotificationEvent>();
            bus.Subscribe<ToastNotificationEvent>(e => toasts.Add(e));

            var inventory = new InventoryModel(bus);
            inventory.AddItem("battery", 1);
            var flashlight = new FlashlightModel(initialBatteryPercent: 100f, eventBus: bus);
            var reloader = new BatteryReloadLogic(inventory, flashlight, bus, batteryItemId: "battery");

            // Outside Exploring -> blocked silently.
            Assert.Equal(BatteryReloadResult.BlockedByMode, reloader.TryReload(PlayerMode.ReadingNote));
            Assert.Equal(1, inventory.GetItemCount("battery"));
            Assert.Empty(toasts);

            // Already full -> refused without consuming battery, publishes Toast.
            Assert.Equal(BatteryReloadResult.AlreadyFull, reloader.TryReload(PlayerMode.Exploring));
            Assert.Equal(1, inventory.GetItemCount("battery"));
            Assert.Single(toasts);

            // Consume last battery, drain flashlight -> refused as NoBatteryInInventory, publishes Toast.
            inventory.TryConsumeItem("battery", 1);
            flashlight.SetBatteryPercent(40f);
            Assert.Equal(BatteryReloadResult.NoBatteryInInventory, reloader.TryReload(PlayerMode.Exploring));
            Assert.Equal(40f, flashlight.BatteryPercent, 3);
            Assert.Equal(2, toasts.Count);
        }
    }
}
