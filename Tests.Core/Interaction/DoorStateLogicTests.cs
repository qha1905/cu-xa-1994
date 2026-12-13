using System.Collections.Generic;
using HorrorGame.Core;
using HorrorGame.Interaction;
using HorrorGame.Inventory;
using HorrorGame.Tests.Fakes;
using Xunit;

namespace HorrorGame.Tests.Interaction
{
    public class DoorStateLogicTests
    {
        [Fact]
        public void UnlockedDoor_TogglesOpenAndClosedWithVietnamesePrompt()
        {
            var door = new DoorStateLogic(uniqueId: "door_bedroom", isLocked: false);

            Assert.False(door.IsOpen);
            Assert.Equal("[E] Mở cửa", door.GetInteractionPrompt());

            Assert.Equal(DoorInteractionOutcome.Opened, door.TryInteract(null));
            Assert.True(door.IsOpen);
            Assert.Equal("[E] Đóng cửa", door.GetInteractionPrompt());

            Assert.Equal(DoorInteractionOutcome.Closed, door.TryInteract(null));
            Assert.False(door.IsOpen);
        }

        [Fact]
        public void KeyLockedDoor_RequiresKeyAutoUnlocksAndRespectsConsumeKeyOption()
        {
            var bus = new EventBus();
            var toasts = new List<ToastNotificationEvent>();
            bus.Subscribe<ToastNotificationEvent>(e => toasts.Add(e));

            var inventory = new InventoryModel(bus);
            var consumingDoor = new DoorStateLogic(
                uniqueId: "door_102",
                isLocked: true,
                requiredKeyId: "key_102",
                requiredKeyDisplayName: "Chìa khóa phòng 102",
                consumeKeyOnUse: true,
                eventBus: bus);

            // Without key -> locked + toast naming the required key.
            Assert.Equal(DoorInteractionOutcome.LockedMissingKey, consumingDoor.TryInteract(inventory));
            Assert.True(consumingDoor.IsLocked);
            Assert.False(consumingDoor.IsOpen);
            Assert.Single(toasts);
            Assert.Contains("Chìa khóa phòng 102", toasts[0].Message);

            // Add key -> auto-unlocks, opens, consumes key.
            inventory.AddItem("key_102", 1);
            Assert.Equal(DoorInteractionOutcome.UnlockedAndOpened, consumingDoor.TryInteract(inventory));
            Assert.False(consumingDoor.IsLocked);
            Assert.True(consumingDoor.IsOpen);
            Assert.False(inventory.HasItem("key_102"));

            // Non-consuming key door keeps the key in Inventory.
            inventory.AddItem("master_key", 1);
            var reusableKeyDoor = new DoorStateLogic(
                uniqueId: "door_hall",
                isLocked: true,
                requiredKeyId: "master_key",
                requiredKeyDisplayName: "Chìa khóa hành lang",
                consumeKeyOnUse: false,
                eventBus: bus);

            Assert.Equal(DoorInteractionOutcome.UnlockedAndOpened, reusableKeyDoor.TryInteract(inventory));
            Assert.True(inventory.HasItem("master_key"));
        }

        [Fact]
        public void PuzzleLockedDoor_OnlyOpensAfterExternalUnlockAndSupportsScareSlamAndForceLock()
        {
            var inventory = new InventoryModel();
            var door = new DoorStateLogic(
                uniqueId: "door_padlock",
                isLocked: true,
                lockedByPuzzle: true);

            Assert.Equal(DoorInteractionOutcome.LockedByPuzzle, door.TryInteract(inventory));
            Assert.True(door.IsLocked);

            // External Puzzle unlocks the door.
            door.Unlock();
            Assert.False(door.IsLocked);
            Assert.False(door.LockedByPuzzle);

            Assert.Equal(DoorInteractionOutcome.Opened, door.TryInteract(inventory));
            Assert.True(door.IsOpen);

            // ScareTrigger slams shut.
            door.SlamShut();
            Assert.False(door.IsOpen);
            Assert.False(door.IsLocked);

            // Re-open then ForceLock slams shut and locks.
            door.TryInteract(inventory);
            door.ForceLock();
            Assert.False(door.IsOpen);
            Assert.True(door.IsLocked);
            Assert.Equal(DoorInteractionOutcome.Locked, door.TryInteract(inventory));
        }

        [Fact]
        public void DoorState_RoundTripsThroughSaveSystem()
        {
            var storage = new InMemorySaveStorage();
            var inv = new InventoryModel();
            inv.AddItem("key_a", 1);

            var door1 = new DoorStateLogic("door_save_test", isLocked: true, requiredKeyId: "key_a", consumeKeyOnUse: true);
            door1.TryInteract(inv); // unlocked & open

            var save1 = new SaveSystem(storage);
            save1.Register(door1);
            Assert.True(save1.Save());

            var door2 = new DoorStateLogic("door_save_test", isLocked: true, requiredKeyId: "key_a", consumeKeyOnUse: true);
            var save2 = new SaveSystem(storage);
            save2.Register(door2);
            Assert.True(save2.Load());

            Assert.False(door2.IsLocked);
            Assert.True(door2.IsOpen);
        }

        [Fact]
        public void ForceLock_OverridesRequiredKeyEvenWhenOwnedAndPersistsAcrossSaveLoad()
        {
            var storage = new InMemorySaveStorage();
            var bus = new EventBus();
            var toasts = new List<ToastNotificationEvent>();
            bus.Subscribe<ToastNotificationEvent>(e => toasts.Add(e));

            var inventory = new InventoryModel(bus);
            inventory.AddItem("key_102", 1);

            var door1 = new DoorStateLogic(
                uniqueId: "door_force_locked",
                isLocked: true,
                requiredKeyId: "key_102",
                requiredKeyDisplayName: "Chìa khóa phòng 102",
                consumeKeyOnUse: false,
                eventBus: bus);

            // Unlock normally with reusable key, then ScareTrigger calls ForceLock().
            Assert.Equal(DoorInteractionOutcome.UnlockedAndOpened, door1.TryInteract(inventory));
            door1.ForceLock();

            // Even with key still in Inventory, ForceLock must block opening and show locked-tight toast.
            toasts.Clear();
            Assert.Equal(DoorInteractionOutcome.Locked, door1.TryInteract(inventory));
            Assert.True(door1.IsLocked);
            Assert.True(door1.IsForceLocked);
            Assert.Single(toasts);
            Assert.Contains("khóa chặt", toasts[0].Message);

            // Save & Load preserves ForceLock state.
            var save1 = new SaveSystem(storage, bus);
            save1.Register(door1);
            Assert.True(save1.Save());

            var door2 = new DoorStateLogic(
                uniqueId: "door_force_locked",
                isLocked: true,
                requiredKeyId: "key_102",
                requiredKeyDisplayName: "Chìa khóa phòng 102",
                consumeKeyOnUse: false,
                eventBus: bus);
            var save2 = new SaveSystem(storage, bus);
            save2.Register(door2);
            Assert.True(save2.Load());

            Assert.True(door2.IsForceLocked);
            Assert.Equal(DoorInteractionOutcome.Locked, door2.TryInteract(inventory));
        }
    }
}
