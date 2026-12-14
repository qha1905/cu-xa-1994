using HorrorGame.Core;
using HorrorGame.Inventory;
using HorrorGame.Puzzles;
using Xunit;

namespace Tests.Core.Puzzles
{
    public sealed class RadioTunerLogicTests
    {
        [Fact]
        public void MissingCassette_BlocksOpening_ThenInsertsAndSolvesWhenHeldOnTarget()
        {
            var events = new EventBus();
            string solvedPuzzleId = null;
            events.Subscribe<PuzzleSolvedEvent>(e => solvedPuzzleId = e.PuzzleId);

            var inv = new InventoryModel(events);
            bool localSolved = false;

            var radio = new RadioTunerLogic(
                "radio_hallway",
                minFrequency: 88f,
                maxFrequency: 108f,
                startFrequency: 89f,
                targetFrequency: 94.5f,
                tolerance: 0.5f,
                lockHoldDuration: 1.0f,
                requiredCassetteItemId: "item_cassette",
                eventBus: events,
                onSolvedLocal: () => localSolved = true);

            Assert.Equal(RadioInteractOutcome.MissingCassette, radio.TryOpen(inv));
            Assert.False(radio.HasCassetteInserted);

            inv.AddItem("item_cassette", 1);
            Assert.Equal(RadioInteractOutcome.CassetteInsertedAndOpened, radio.TryOpen(inv));
            Assert.True(radio.HasCassetteInserted);
            Assert.Equal(0, inv.GetItemCount("item_cassette"));

            // Far from target: low clarity, never solves
            Assert.True(radio.SignalClarity < 0.3f);
            Assert.False(radio.Tick(2.0f));

            // Tune onto 94.5 MHz
            radio.AdjustFrequency(5.5f);
            Assert.True(radio.IsWithinTargetBand);
            Assert.True(radio.SignalClarity > 0.95f);

            Assert.False(radio.Tick(0.6f));
            Assert.True(radio.Tick(0.5f));
            Assert.True(radio.IsSolved);
            Assert.True(localSolved);
            Assert.Equal("radio_hallway", solvedPuzzleId);
        }

        [Fact]
        public void CaptureAndRestore_PreservesCassetteFrequencyAndSolvedState()
        {
            bool restored = false;
            var inv = new InventoryModel();
            inv.AddItem("item_cassette", 1);

            var radio = new RadioTunerLogic(
                "radio_save",
                startFrequency: 89f,
                targetFrequency: 96f,
                requiredCassetteItemId: "item_cassette");
            radio.TryOpen(inv);
            radio.AdjustFrequency(4.2f);
            string json = radio.CaptureStateJson();

            var loaded = new RadioTunerLogic(
                "radio_save",
                startFrequency: 89f,
                targetFrequency: 96f,
                requiredCassetteItemId: "item_cassette",
                onRestored: () => restored = true);
            loaded.RestoreStateJson(json);

            Assert.True(restored);
            Assert.True(loaded.HasCassetteInserted);
            Assert.False(loaded.IsSolved);
            Assert.InRange(loaded.CurrentFrequency, 93.19f, 93.21f);
        }
    }
}
