using HorrorGame.Core;
using HorrorGame.Inventory;
using HorrorGame.UI;
using Xunit;

namespace HorrorGame.Tests.UI
{
    public sealed class CaseBoardLogicTests
    {
        [Fact]
        public void CaseBoard_TracksCharactersCodesAndProgressFromEvents()
        {
            EventBus events = new EventBus();
            using CaseBoardLogic board = new CaseBoardLogic(events);

            events.Publish(new NoteCollectedEvent("note_dt_guard_log"));
            events.Publish(new NoteCollectedEvent("note_dt_mrs_tu_letter"));
            events.Publish(new InventoryChangedEvent("item_witness_1", 1, 1));
            events.Publish(new InventoryChangedEvent("item_witness_2", 1, 1));
            events.Publish(new InventoryChangedEvent("item_pond_box", 1, 1));
            events.Publish(new PuzzleSolvedEvent("dt_clock_z2b"));
            events.Publish(new LanternReleasedEvent());

            var entries = board.BuildEntries();
            Assert.True(entries.Count >= 7);
            Assert.Contains("3/3", entries[0].Detail);
            Assert.Contains("Đã thả", entries[0].Detail);
            Assert.Contains("02:15", entries[2].Detail);
            Assert.Contains("02:15 (Đã mở)", entries[6].Detail);
        }
    }
}
