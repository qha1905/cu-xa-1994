using HorrorGame.Core;
using HorrorGame.Puzzles;
using Xunit;

namespace HorrorGame.Tests.Puzzles
{
    public sealed class ClockPuzzleLogicTests
    {
        [Fact]
        public void AdjustingTo0215_SolvesPuzzleAndPublishesEvent()
        {
            EventBus events = new EventBus();
            string solvedId = null;
            events.Subscribe<PuzzleSolvedEvent>(e => solvedId = e.PuzzleId);

            ClockPuzzleLogic clock = new ClockPuzzleLogic("dt_clock_z2b", 2, 15, 12, 0, events);
            Assert.Equal("12:00", clock.GetFormattedTime());
            Assert.False(clock.IsSolved);

            clock.AdjustHour(2);
            clock.AdjustMinute(3); // 15 minutes

            Assert.True(clock.IsSolved);
            Assert.Equal("02:15", clock.GetFormattedTime());
            Assert.Equal("dt_clock_z2b", solvedId);
            Assert.False(clock.AdjustHour(1));
        }

        [Fact]
        public void SaveAndRestore_PreservesPartialTimeAndSolvedState()
        {
            ClockPuzzleLogic clock = new ClockPuzzleLogic("dt_clock_z2b", 2, 15, 12, 0);
            clock.AdjustHour(1);
            clock.AdjustMinute(2); // 01:10
            string partialJson = clock.CaptureStateJson();

            ClockPuzzleLogic restored = new ClockPuzzleLogic("dt_clock_z2b", 2, 15, 12, 0);
            restored.RestoreStateJson(partialJson);
            Assert.Equal("01:10", restored.GetFormattedTime());
            Assert.False(restored.IsSolved);

            restored.AdjustHour(1);
            restored.AdjustMinute(1); // 02:15
            Assert.True(restored.IsSolved);
        }
    }
}
