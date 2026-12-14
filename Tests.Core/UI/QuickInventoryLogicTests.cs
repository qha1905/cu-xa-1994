using HorrorGame.Core;
using HorrorGame.Interaction;
using HorrorGame.UI;
using Xunit;

namespace Tests.Core.UI
{
    public sealed class QuickInventoryLogicTests
    {
        [Fact]
        public void OpenToggleClose_TransitionsViewingInventoryCleanly()
        {
            var events = new EventBus();
            var mode = new PlayerModeStateMachine(events);
            var logic = new QuickInventoryLogic(mode);

            Assert.False(logic.IsOpen);
            Assert.True(logic.Toggle());
            Assert.True(logic.IsOpen);
            Assert.Equal(PlayerMode.ViewingInventory, mode.CurrentMode);
            Assert.False(mode.ShouldLockCursor);
            Assert.Equal(1f, mode.TargetTimeScale);

            logic.SetTab(QuickInventoryTab.Notes);
            Assert.Equal(QuickInventoryTab.Notes, logic.ActiveTab);
            logic.SelectIndex(3, 5);
            Assert.Equal(3, logic.SelectedIndex);

            // Reading a Note from QuickInventory preserves IsOpen so closing Note returns to ViewingInventory
            Assert.True(mode.TrySetMode(PlayerMode.ReadingNote));
            Assert.False(logic.HandleExternalModeChanged(PlayerMode.ReadingNote));
            Assert.True(logic.IsOpen);

            Assert.True(mode.ReturnToPreviousMode());
            Assert.Equal(PlayerMode.ViewingInventory, mode.CurrentMode);

            Assert.True(logic.Toggle());
            Assert.False(logic.IsOpen);
            Assert.Equal(PlayerMode.Exploring, mode.CurrentMode);
        }

        [Fact]
        public void InspectionLogic_CanPickUpFlag_EmitsCorrectEvent()
        {
            var events = new EventBus();
            var mode = new PlayerModeStateMachine(events);
            var insp = new InspectionLogic(mode, events);

            bool lastCanPickUp = false;
            events.Subscribe<InspectionStateChangedEvent>(e => lastCanPickUp = e.CanPickUp);

            Assert.True(insp.TryBeginInspection("Băng Cassette cổ", "Mô tả", canPickUp: true));
            Assert.True(insp.CanPickUpCurrent);
            Assert.True(lastCanPickUp);

            Assert.True(insp.TryEndInspection());
            Assert.False(insp.CanPickUpCurrent);
            Assert.False(lastCanPickUp);
        }
    }
}
