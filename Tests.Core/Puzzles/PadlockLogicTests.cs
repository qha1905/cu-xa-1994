using System.Collections.Generic;
using HorrorGame.Core;
using HorrorGame.Puzzles;
using HorrorGame.Tests.Fakes;
using Xunit;

namespace HorrorGame.Tests.Puzzles
{
    public class PadlockLogicTests
    {
        [Fact]
        public void WheelRotation_WrapsBetweenZeroAndNineAndSelectionWrapsAcrossFourWheels()
        {
            var padlock = new PadlockLogic("padlock_01", targetCode: "1994");

            Assert.Equal("0000", padlock.GetCurrentCode());
            Assert.Equal(0, padlock.SelectedWheelIndex);

            // Decrementing 0 wraps around to 9.
            Assert.Equal(PadlockRotateResult.Rotated, padlock.RotateSelectedWheel(-1));
            Assert.Equal("9000", padlock.GetCurrentCode());

            // Incrementing 9 wraps back to 0.
            Assert.Equal(PadlockRotateResult.Rotated, padlock.RotateSelectedWheel(1));
            Assert.Equal("0000", padlock.GetCurrentCode());

            // Selection wraps across 0..3.
            padlock.MoveSelection(-1);
            Assert.Equal(3, padlock.SelectedWheelIndex);
            padlock.MoveSelection(1);
            Assert.Equal(0, padlock.SelectedWheelIndex);
        }

        [Fact]
        public void EnteringMatchingCode_MarksSolvedOnceAndBlocksFurtherEdits()
        {
            var bus = new EventBus();
            var modeMachine = new PlayerModeStateMachine(bus);
            var solvedEvents = new List<PuzzleSolvedEvent>();
            bus.Subscribe<PuzzleSolvedEvent>(e => solvedEvents.Add(e));

            int localSolvedCalls = 0;
            var padlock = new PadlockLogic(
                uniqueId: "padlock_bedroom",
                targetCode: "1994",
                eventBus: bus,
                onSolvedLocal: () => localSolvedCalls++);

            // Enter puzzle, rotate partially, exit -> digits preserved!
            Assert.True(modeMachine.TrySetMode(PlayerMode.SolvingPuzzle));
            padlock.RotateWheel(0, 1); // 1
            padlock.RotateWheel(1, -1); // 9
            Assert.True(modeMachine.ReturnToPreviousMode());
            Assert.Equal(PlayerMode.Exploring, modeMachine.CurrentMode);
            Assert.Equal("1900", padlock.GetCurrentCode());

            // Re-enter and finish remaining digits "9" and "4".
            Assert.True(modeMachine.TrySetMode(PlayerMode.SolvingPuzzle));
            padlock.RotateWheel(2, -1); // 9
            Assert.False(padlock.IsSolved);

            PadlockRotateResult finalResult = padlock.RotateWheel(3, 4); // 4 -> 1994
            Assert.Equal(PadlockRotateResult.Solved, finalResult);
            Assert.True(padlock.IsSolved);
            Assert.Equal(1, localSolvedCalls);
            Assert.Single(solvedEvents);
            Assert.Equal("padlock_bedroom", solvedEvents[0].PuzzleId);

            // Further rotation attempts are ignored once solved.
            Assert.Equal(PadlockRotateResult.AlreadySolved, padlock.RotateWheel(0, 1));
            Assert.Equal("1994", padlock.GetCurrentCode());
        }

        [Fact]
        public void PadlockState_SavesInProgressDigitsAndSolvedStatus()
        {
            var storage = new InMemorySaveStorage();
            var padlock1 = new PadlockLogic("padlock_save", targetCode: "2048");
            padlock1.RotateWheel(0, 2);
            padlock1.RotateWheel(2, 4);

            var save1 = new SaveSystem(storage);
            save1.Register(padlock1);
            Assert.True(save1.Save());

            var padlock2 = new PadlockLogic("padlock_save", targetCode: "2048");
            var save2 = new SaveSystem(storage);
            save2.Register(padlock2);
            Assert.True(save2.Load());

            Assert.Equal("2040", padlock2.GetCurrentCode());
            Assert.False(padlock2.IsSolved);

            // Complete puzzle and verify solved state persists.
            Assert.Equal(PadlockRotateResult.Solved, padlock2.RotateWheel(3, 8));
            Assert.True(save2.Save());

            var padlock3 = new PadlockLogic("padlock_save", targetCode: "2048");
            var save3 = new SaveSystem(storage);
            save3.Register(padlock3);
            Assert.True(save3.Load());

            Assert.True(padlock3.IsSolved);
            Assert.Equal("2048", padlock3.GetCurrentCode());
        }
    }
}
