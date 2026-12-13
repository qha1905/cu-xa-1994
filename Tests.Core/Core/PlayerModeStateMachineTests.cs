using System.Collections.Generic;
using HorrorGame.Core;
using Xunit;

namespace HorrorGame.Tests.Core
{
    public class PlayerModeStateMachineTests
    {
        [Fact]
        public void InitialState_IsExploringWithLockedCursorAndNormalTimeScale()
        {
            var bus = new EventBus();
            var sm = new PlayerModeStateMachine(bus);

            Assert.Equal(PlayerMode.Exploring, sm.CurrentMode);
            Assert.True(sm.ShouldLockCursor);
            Assert.True(sm.ShouldHideCursor);
            Assert.Equal(1f, sm.TargetTimeScale);
            Assert.True(sm.CanExplore);
        }

        [Theory]
        [InlineData(PlayerMode.ReadingNote, 1f)]
        [InlineData(PlayerMode.InspectingItem, 1f)]
        [InlineData(PlayerMode.SolvingPuzzle, 1f)]
        [InlineData(PlayerMode.Paused, 0f)]
        public void EnteringNonExploringMode_UnlocksCursorSetsTimeScaleAndPublishesEvent(
            PlayerMode targetMode,
            float expectedTimeScale)
        {
            var bus = new EventBus();
            var sm = new PlayerModeStateMachine(bus);
            var events = new List<PlayerModeChangedEvent>();
            bus.Subscribe<PlayerModeChangedEvent>(e => events.Add(e));

            bool changed = sm.TrySetMode(targetMode);

            Assert.True(changed);
            Assert.Equal(targetMode, sm.CurrentMode);
            Assert.False(sm.ShouldLockCursor);
            Assert.False(sm.ShouldHideCursor);
            Assert.Equal(expectedTimeScale, sm.TargetTimeScale);
            Assert.False(sm.CanExplore);

            Assert.Single(events);
            Assert.Equal(PlayerMode.Exploring, events[0].PreviousMode);
            Assert.Equal(targetMode, events[0].CurrentMode);
        }

        [Fact]
        public void SettingSameMode_DoesNotPublishDuplicateEvent()
        {
            var bus = new EventBus();
            var sm = new PlayerModeStateMachine(bus);
            int publishCount = 0;
            bus.Subscribe<PlayerModeChangedEvent>(_ => publishCount++);

            bool changed = sm.TrySetMode(PlayerMode.Exploring);

            Assert.False(changed);
            Assert.Equal(0, publishCount);
        }

        [Fact]
        public void OpeningNoteOrInspectionFromPaused_ReturnsToPausedWhenClosed()
        {
            var bus = new EventBus();
            var sm = new PlayerModeStateMachine(bus);

            Assert.True(sm.TrySetMode(PlayerMode.Paused));
            Assert.True(sm.TrySetMode(PlayerMode.InspectingItem));
            Assert.Equal(PlayerMode.InspectingItem, sm.CurrentMode);

            Assert.True(sm.ReturnToPreviousMode());
            Assert.Equal(PlayerMode.Paused, sm.CurrentMode);
            Assert.Equal(0f, sm.TargetTimeScale);
        }

        [Fact]
        public void OpeningNoteFromExploring_ReturnsToExploringWhenClosed()
        {
            var bus = new EventBus();
            var sm = new PlayerModeStateMachine(bus);

            Assert.True(sm.TrySetMode(PlayerMode.ReadingNote));
            Assert.True(sm.ReturnToPreviousMode());
            Assert.Equal(PlayerMode.Exploring, sm.CurrentMode);
            Assert.True(sm.ShouldLockCursor);
        }

        [Fact]
        public void BlocksConflictingCrossModeTransitions()
        {
            var bus = new EventBus();
            var sm = new PlayerModeStateMachine(bus);

            Assert.True(sm.TrySetMode(PlayerMode.SolvingPuzzle));
            Assert.False(sm.TrySetMode(PlayerMode.ReadingNote));
            Assert.False(sm.TrySetMode(PlayerMode.Paused));
            Assert.Equal(PlayerMode.SolvingPuzzle, sm.CurrentMode);
        }

        [Fact]
        public void TogglePause_OnlySwitchesBetweenExploringAndPaused()
        {
            var bus = new EventBus();
            var sm = new PlayerModeStateMachine(bus);

            Assert.True(sm.TogglePause());
            Assert.Equal(PlayerMode.Paused, sm.CurrentMode);

            Assert.True(sm.TogglePause());
            Assert.Equal(PlayerMode.Exploring, sm.CurrentMode);

            Assert.True(sm.TrySetMode(PlayerMode.SolvingPuzzle));
            Assert.False(sm.TogglePause());
            Assert.Equal(PlayerMode.SolvingPuzzle, sm.CurrentMode);
        }
    }
}
