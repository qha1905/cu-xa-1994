using System.Collections.Generic;
using HorrorGame.Core;
using HorrorGame.Inventory;
using HorrorGame.Tests.Fakes;
using Xunit;

namespace HorrorGame.Tests.Inventory
{
    public class InventoryModelTests
    {
        [Fact]
        public void Items_AddCountCheckAndConsumeBehaveCorrectlyAndPublishEvents()
        {
            var bus = new EventBus();
            var events = new List<InventoryChangedEvent>();
            bus.Subscribe<InventoryChangedEvent>(e => events.Add(e));

            var inventory = new InventoryModel(bus);

            Assert.False(inventory.HasItem("battery"));
            Assert.Equal(0, inventory.GetItemCount("battery"));

            inventory.AddItem("battery", 2);
            inventory.AddItem("room_102_key", 1);

            Assert.True(inventory.HasItem("battery"));
            Assert.Equal(2, inventory.GetItemCount("battery"));
            Assert.Equal(1, inventory.GetItemCount("room_102_key"));
            Assert.Equal(2, events.Count);

            // Cannot consume more than owned.
            Assert.False(inventory.TryConsumeItem("battery", 3));
            Assert.Equal(2, inventory.GetItemCount("battery"));

            // Consuming valid quantity decrements and removes key when reaching zero.
            Assert.True(inventory.TryConsumeItem("battery", 1));
            Assert.Equal(1, inventory.GetItemCount("battery"));

            Assert.True(inventory.TryConsumeItem("battery", 1));
            Assert.False(inventory.HasItem("battery"));
            Assert.Equal(0, inventory.GetItemCount("battery"));
            Assert.DoesNotContain("battery", inventory.GetOwnedItemIds());
        }

        [Fact]
        public void CollectedNotes_DeduplicatesByNoteIdPreservesOrderAndStaysSeparateFromItems()
        {
            var bus = new EventBus();
            var noteEvents = new List<NoteCollectedEvent>();
            bus.Subscribe<NoteCollectedEvent>(e => noteEvents.Add(e));

            var inventory = new InventoryModel(bus);

            Assert.True(inventory.TryCollectNote("diary_page_1"));
            Assert.True(inventory.TryCollectNote("talisman_note"));
            Assert.False(inventory.TryCollectNote("diary_page_1")); // Duplicate ignored

            Assert.True(inventory.HasCollectedNote("diary_page_1"));
            Assert.True(inventory.HasCollectedNote("talisman_note"));
            Assert.Equal(new[] { "diary_page_1", "talisman_note" }, inventory.CollectedNoteIds);
            Assert.Equal(2, noteEvents.Count);

            // Completely separate from Inventory items.
            Assert.False(inventory.HasItem("diary_page_1"));
            Assert.Empty(inventory.GetOwnedItemIds());
        }

        [Fact]
        public void SaveAndLoad_RestoresBothItemsAndCollectedNotesAccurately()
        {
            var storage = new InMemorySaveStorage();
            var bus = new EventBus();

            var inv1 = new InventoryModel(bus);
            inv1.AddItem("battery", 3);
            inv1.AddItem("fuse_main", 2);
            inv1.TryCollectNote("note_01");
            inv1.TryCollectNote("note_02");

            var saveSystem1 = new SaveSystem(storage, bus);
            saveSystem1.Register(inv1);
            Assert.True(saveSystem1.Save());

            var inv2 = new InventoryModel(bus);
            inv2.AddItem("stale_item", 1);
            inv2.TryCollectNote("stale_note");

            var saveSystem2 = new SaveSystem(storage, bus);
            saveSystem2.Register(inv2);
            Assert.True(saveSystem2.Load());

            Assert.Equal(3, inv2.GetItemCount("battery"));
            Assert.Equal(2, inv2.GetItemCount("fuse_main"));
            Assert.False(inv2.HasItem("stale_item"));
            Assert.Equal(new[] { "note_01", "note_02" }, inv2.CollectedNoteIds);
            Assert.False(inv2.HasCollectedNote("stale_note"));
        }
    }
}
