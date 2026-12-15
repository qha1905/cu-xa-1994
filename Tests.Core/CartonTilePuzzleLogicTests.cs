using HorrorGame.Core;
using HorrorGame.Puzzles;
using Xunit;

namespace Tests.Core
{
    public sealed class CartonTilePuzzleLogicTests
    {
        [Fact]
        public void RotateTile_SolvesWhenAllNineMatchTarget()
        {
            var bus = new EventBus();
            string solvedId = null;
            bus.Subscribe<PuzzleSolvedEvent>(e => solvedId = e.PuzzleId);

            int[] initial = { 3, 0, 0, 0, 0, 0, 0, 0, 0 };
            var logic = new CartonTilePuzzleLogic("carton_test", initial, null, bus);

            Assert.False(logic.IsSolved);
            Assert.True(logic.RotateTile(0, 1));
            Assert.True(logic.IsSolved);
            Assert.Equal("carton_test", solvedId);
            Assert.False(logic.RotateTile(1, 1));
        }

        [Fact]
        public void MoveSelection_WrapsAroundGrid()
        {
            var logic = new CartonTilePuzzleLogic("carton_nav");
            Assert.Equal(0, logic.SelectedTileIndex);
            logic.MoveSelection(-1, 0);
            Assert.Equal(2, logic.SelectedTileIndex);
            logic.MoveSelection(0, -1);
            Assert.Equal(8, logic.SelectedTileIndex);
        }

        [Fact]
        public void CaptureAndRestoreState_PreservesPartialAndSolvedState()
        {
            int[] initial = { 1, 2, 3, 0, 0, 0, 0, 0, 0 };
            var logic1 = new CartonTilePuzzleLogic("carton_save", initial);
            logic1.RotateTile(0, 1);

            string saved = logic1.CaptureStateJson();

            var logic2 = new CartonTilePuzzleLogic("carton_save", initial);
            logic2.RestoreStateJson(saved);
            Assert.Equal(2, logic2.GetTileRotation(0));
            Assert.False(logic2.IsSolved);
        }
    }
}
