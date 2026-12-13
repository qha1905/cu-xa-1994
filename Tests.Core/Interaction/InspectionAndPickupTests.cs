using System.Collections.Generic;
using HorrorGame.Core;
using HorrorGame.Interaction;
using HorrorGame.Inventory;
using HorrorGame.Tests.Fakes;
using Xunit;

namespace HorrorGame.Tests.Interaction
{
    public class InspectionAndPickupTests
    {
        [Fact]
        public void Pickup_CollectsOnceAddsItemToInventoryAndStaysCollectedAcrossSaveLoad()
        {
            var storage = new InMemorySaveStorage();
            var bus = new EventBus();
            var toasts = new List<ToastNotificationEvent>();
            bus.Subscribe<ToastNotificationEvent>(e => toasts.Add(e));

            var inventory = new InventoryModel(bus);
            var pickup1 = new PickupStateLogic(
                uniqueId: "pickup_battery_01",
                itemId: "battery",
                displayName: "Pin Con Ó",
                quantity: 1,
                eventBus: bus);

            Assert.False(pickup1.IsCollected);
            Assert.True(pickup1.TryCollect(inventory));
            Assert.True(pickup1.IsCollected);
            Assert.Equal(1, inventory.GetItemCount("battery"));
            Assert.Single(toasts);
            Assert.Contains("Pin Con Ó", toasts[0].Message);

            // Second collect attempt does nothing.
            Assert.False(pickup1.TryCollect(inventory));
            Assert.Equal(1, inventory.GetItemCount("battery"));

            var save1 = new SaveSystem(storage, bus);
            save1.Register(pickup1);
            save1.Register(inventory);
            Assert.True(save1.Save());

            // Fresh world load -> pickup stays collected (hidden) and does not respawn.
            bool restoredCalled = false;
            var pickup2 = new PickupStateLogic(
                uniqueId: "pickup_battery_01",
                itemId: "battery",
                displayName: "Pin Con Ó",
                quantity: 1,
                eventBus: bus,
                onRestored: () => restoredCalled = true);
            var inventory2 = new InventoryModel(bus);

            var save2 = new SaveSystem(storage, bus);
            save2.Register(pickup2);
            save2.Register(inventory2);
            Assert.True(save2.Load());

            Assert.True(pickup2.IsCollected);
            Assert.True(restoredCalled);
            Assert.Equal(1, inventory2.GetItemCount("battery"));
        }

        [Fact]
        public void Inspection_Rotates360ClampsZoomAndRestoresOriginPlayerMode()
        {
            var bus = new EventBus();
            var modeMachine = new PlayerModeStateMachine(bus);
            var events = new List<InspectionStateChangedEvent>();
            bus.Subscribe<InspectionStateChangedEvent>(e => events.Add(e));

            var inspection = new InspectionLogic(
                modeMachine,
                bus,
                minZoomDistance: 0.4f,
                maxZoomDistance: 1.5f,
                defaultZoomDistance: 0.9f,
                rotationSpeed: 1.0f,
                zoomSpeed: 0.25f);

            // Open from Exploring (world Inspectable).
            Assert.True(inspection.TryBeginInspection("Bức tượng cũ", "Có 4 con số khắc dưới đế."));
            Assert.True(inspection.IsInspecting);
            Assert.Equal(PlayerMode.InspectingItem, modeMachine.CurrentMode);
            Assert.Equal(0.9f, inspection.ZoomDistance, 3);

            // Rotate freely 360+ degrees on both axes.
            inspection.ApplyRotationDelta(400f, -200f);
            Assert.Equal(400f, inspection.Yaw, 3);
            Assert.Equal(-200f, inspection.Pitch, 3);

            // Zoom clamps to [0.4, 1.5].
            inspection.ApplyZoomDelta(10f); // Zoom in (decrease distance)
            Assert.Equal(0.4f, inspection.ZoomDistance, 3);
            inspection.ApplyZoomDelta(-10f); // Zoom out (increase distance)
            Assert.Equal(1.5f, inspection.ZoomDistance, 3);

            // Close -> returns to Exploring.
            Assert.True(inspection.TryEndInspection());
            Assert.False(inspection.IsInspecting);
            Assert.Equal(PlayerMode.Exploring, modeMachine.CurrentMode);

            // Open from Paused (Inventory item inspection) -> returns to Paused on close.
            Assert.True(modeMachine.TrySetMode(PlayerMode.Paused));
            Assert.True(inspection.TryBeginInspection("Khung ảnh", "Ảnh gia đình năm 1994."));
            Assert.Equal(PlayerMode.InspectingItem, modeMachine.CurrentMode);

            Assert.True(inspection.TryEndInspection());
            Assert.Equal(PlayerMode.Paused, modeMachine.CurrentMode);
            Assert.Equal(4, events.Count);
        }

        [Fact]
        public void ExternalModeReset_EndsInspectionCleanlyWithoutStickingActive()
        {
            var bus = new EventBus();
            var modeMachine = new PlayerModeStateMachine(bus);
            var events = new List<InspectionStateChangedEvent>();
            bus.Subscribe<InspectionStateChangedEvent>(e => events.Add(e));

            var inspection = new InspectionLogic(modeMachine, bus);
            Assert.True(inspection.TryBeginInspection("Bức tượng cũ", "Mô tả"));
            Assert.True(inspection.IsInspecting);

            // Simulates SaveManager.LoadGame() resetting PlayerMode to Exploring while inspecting.
            modeMachine.ResetToExploring();
            inspection.HandleExternalModeChanged(modeMachine.CurrentMode);

            Assert.False(inspection.IsInspecting);
            Assert.Equal(2, events.Count);
            Assert.False(events[1].IsInspecting);
        }
    }
}
