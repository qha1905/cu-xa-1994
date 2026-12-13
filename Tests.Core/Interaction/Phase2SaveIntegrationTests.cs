using System.Collections.Generic;
using HorrorGame.Core;
using HorrorGame.Interaction;
using HorrorGame.Inventory;
using HorrorGame.Player;
using HorrorGame.Tests.Fakes;
using Xunit;

namespace HorrorGame.Tests.Interaction
{
    public class Phase2SaveIntegrationTests
    {
        [Fact]
        public void OpeningNote_EntersReadingNoteCollectsCopyAndReturnsToPreviousMode()
        {
            var bus = new EventBus();
            var modeMachine = new PlayerModeStateMachine(bus);
            var inventory = new InventoryModel(bus);
            var openedNotes = new List<NoteOpenRequestedEvent>();
            bus.Subscribe<NoteOpenRequestedEvent>(e => openedNotes.Add(e));

            var noteReader = new NoteReadLogic(modeMachine, inventory, bus);

            Assert.True(noteReader.TryOpenNote("diary_1994", "Nhật ký 1994", "Đừng mở cửa phòng 304 sau nửa đêm."));
            Assert.Equal(PlayerMode.ReadingNote, modeMachine.CurrentMode);
            Assert.True(inventory.HasCollectedNote("diary_1994"));
            Assert.Single(openedNotes);
            Assert.Equal("Nhật ký 1994", openedNotes[0].Title);

            Assert.True(noteReader.TryCloseNote());
            Assert.Equal(PlayerMode.Exploring, modeMachine.CurrentMode);

            // Re-reading from Paused returns to Paused and does not duplicate CollectedNotes.
            Assert.True(modeMachine.TrySetMode(PlayerMode.Paused));
            Assert.True(noteReader.TryOpenNote("diary_1994", "Nhật ký 1994", "Đừng mở cửa phòng 304 sau nửa đêm."));
            Assert.Equal(PlayerMode.ReadingNote, modeMachine.CurrentMode);
            Assert.Single(inventory.CollectedNoteIds);

            Assert.True(noteReader.TryCloseNote());
            Assert.Equal(PlayerMode.Paused, modeMachine.CurrentMode);
        }

        [Fact]
        public void Phase2GameplayLoop_SaveResetLoadPreservesPickupsInventoryNotesBatteryAndUnlockedDoor()
        {
            var storage = new InMemorySaveStorage();
            var bus = new EventBus();
            var modes = new PlayerModeStateMachine(bus);

            // Session 1
            var inventory1 = new InventoryModel(bus);
            var flashlight1 = new FlashlightModel(initialBatteryPercent: 25f, eventBus: bus);
            var reloader1 = new BatteryReloadLogic(inventory1, flashlight1, bus);
            var noteReader1 = new NoteReadLogic(modes, inventory1, bus);
            var batteryPickup1 = new PickupStateLogic("pickup_bat_1", "battery", "Pin Con Ó", 1, bus);
            var keyPickup1 = new PickupStateLogic("pickup_key_102", "key_102", "Chìa khóa phòng 102", 1, bus);
            var door1 = new DoorStateLogic("door_102", isLocked: true, requiredKeyId: "key_102", requiredKeyDisplayName: "Chìa khóa phòng 102", consumeKeyOnUse: true, eventBus: bus);

            // Player picks up battery & key, reloads flashlight, reads note, unlocks door.
            Assert.True(batteryPickup1.TryCollect(inventory1));
            Assert.True(keyPickup1.TryCollect(inventory1));
            Assert.Equal(BatteryReloadResult.Recharged, reloader1.TryReload(modes.CurrentMode));
            Assert.True(noteReader1.TryOpenNote("note_room102", "Giấy nhắn", "Cầu dao ở cuối hành lang."));
            Assert.True(noteReader1.TryCloseNote());
            Assert.Equal(DoorInteractionOutcome.UnlockedAndOpened, door1.TryInteract(inventory1));

            var save1 = new SaveSystem(storage, bus);
            save1.Register(inventory1);
            save1.Register(flashlight1);
            save1.Register(batteryPickup1);
            save1.Register(keyPickup1);
            save1.Register(door1);
            Assert.True(save1.Save());

            // Session 2: fresh scene objects with default initial states.
            var inventory2 = new InventoryModel(bus);
            var flashlight2 = new FlashlightModel(initialBatteryPercent: 100f, eventBus: bus);
            var batteryPickup2 = new PickupStateLogic("pickup_bat_1", "battery", "Pin Con Ó", 1, bus);
            var keyPickup2 = new PickupStateLogic("pickup_key_102", "key_102", "Chìa khóa phòng 102", 1, bus);
            var door2 = new DoorStateLogic("door_102", isLocked: true, requiredKeyId: "key_102", requiredKeyDisplayName: "Chìa khóa phòng 102", consumeKeyOnUse: true, eventBus: bus);

            var save2 = new SaveSystem(storage, bus);
            save2.Register(inventory2);
            save2.Register(flashlight2);
            save2.Register(batteryPickup2);
            save2.Register(keyPickup2);
            save2.Register(door2);
            Assert.True(save2.Load());

            Assert.True(batteryPickup2.IsCollected);
            Assert.True(keyPickup2.IsCollected);
            Assert.False(inventory2.HasItem("battery"));
            Assert.False(inventory2.HasItem("key_102"));
            Assert.True(inventory2.HasCollectedNote("note_room102"));
            Assert.Equal(75f, flashlight2.BatteryPercent, 3);
            Assert.False(door2.IsLocked);
            Assert.True(door2.IsOpen);
        }
    }
}
