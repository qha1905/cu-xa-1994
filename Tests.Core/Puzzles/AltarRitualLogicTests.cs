using HorrorGame.Core;
using HorrorGame.Inventory;
using HorrorGame.Puzzles;
using Xunit;

namespace Tests.Core.Puzzles
{
    public sealed class AltarRitualLogicTests
    {
        [Fact]
        public void CombinedOfferingsAndPuppets_SolvesOnlyWhenBothConditionsMet()
        {
            var events = new EventBus();
            string solvedId = null;
            events.Subscribe<PuzzleSolvedEvent>(e => solvedId = e.PuzzleId);

            var inv = new InventoryModel(events);
            inv.AddItem("item_incense", 1);
            inv.AddItem("item_water_cup", 1);

            bool localSolved = false;
            var altar = new AltarRitualLogic(
                "altar_room5",
                requiredOfferingIds: new[] { "item_incense", "item_water_cup", "item_talisman" },
                puppetTargetSteps: new[] { 2, 1 },
                puppetInitialSteps: new[] { 0, 0 },
                eventBus: events,
                onSolvedLocal: () => localSolved = true);

            // Place 2 of 3 offerings
            Assert.Equal(OfferingInstallOutcome.PlacedPartial, altar.TryPlaceOfferings(inv));
            Assert.Equal(2, altar.PlacedOfferingCount);
            Assert.False(altar.IsSolved);

            // Place last offering -> still waiting for puppets alignment
            inv.AddItem("item_talisman", 1);
            Assert.Equal(OfferingInstallOutcome.AllOfferingsPlaced, altar.TryPlaceOfferings(inv));
            Assert.True(altar.AreAllOfferingsPlaced);
            Assert.False(altar.IsSolved);

            // Rotate puppet 0 twice (0 -> 2), puppet 1 once (0 -> 1) -> solved!
            Assert.False(altar.RotatePuppet(0, 1));
            Assert.False(altar.RotatePuppet(0, 1));
            Assert.Equal(2, altar.GetPuppetStep(0));
            Assert.True(altar.RotatePuppet(1, 1));
            Assert.True(altar.IsSolved);
            Assert.True(localSolved);
            Assert.Equal("altar_room5", solvedId);
        }

        [Fact]
        public void CaptureAndRestore_PreservesPartialOfferingsAndPuppetSteps()
        {
            bool restored = false;
            var inv = new InventoryModel();
            inv.AddItem("item_incense", 1);

            var altar = new AltarRitualLogic(
                "altar_save",
                requiredOfferingIds: new[] { "item_incense", "item_talisman" },
                puppetTargetSteps: new[] { 3, 2 },
                puppetInitialSteps: new[] { 0, 0 });

            altar.TryPlaceOfferings(inv);
            altar.RotatePuppet(0, 2);
            altar.RotatePuppet(1, 1);

            string json = altar.CaptureStateJson();

            var loaded = new AltarRitualLogic(
                "altar_save",
                requiredOfferingIds: new[] { "item_incense", "item_talisman" },
                puppetTargetSteps: new[] { 3, 2 },
                puppetInitialSteps: new[] { 0, 0 },
                onRestored: () => restored = true);
            loaded.RestoreStateJson(json);

            Assert.True(restored);
            Assert.True(loaded.IsOfferingPlaced(0));
            Assert.False(loaded.IsOfferingPlaced(1));
            Assert.Equal(1, loaded.PlacedOfferingCount);
            Assert.Equal(2, loaded.GetPuppetStep(0));
            Assert.Equal(1, loaded.GetPuppetStep(1));
            Assert.False(loaded.IsSolved);
        }

        [Fact]
        public void EightDirectionMode_WrapsModulo8_AndSolvesExactFourPuppetDiagram()
        {
            var inv = new InventoryModel();
            inv.AddItem("item_incense", 1);
            inv.AddItem("item_water_cup", 1);
            inv.AddItem("item_talisman", 1);

            var altar = new AltarRitualLogic(
                "altar_8dir",
                requiredOfferingIds: new[] { "item_incense", "item_water_cup", "item_talisman" },
                puppetTargetSteps: new[] { 3, 5, 1, 7 },
                puppetInitialSteps: new[] { 0, 1, 7, 2 });

            Assert.Equal(8, altar.DirectionCount);
            Assert.Equal("Bắc (▲)", altar.GetDirectionLabel(0));
            Assert.Equal("Đông Nam (↘)", altar.GetDirectionLabel(3));
            Assert.Equal("Tây Bắc (↖)", altar.GetDirectionLabel(7));
            Assert.Contains("Tượng".Substring(1), altar.GetPuppetPrompt(0)); // "tượng I"

            Assert.Equal(OfferingInstallOutcome.AllOfferingsPlaced, altar.TryPlaceOfferings(inv));

            // Puppet I: 0 -> 3 (3 steps)
            Assert.False(altar.RotatePuppet(0, 3));
            Assert.Equal(3, altar.GetPuppetStep(0));

            // Puppet II: 1 -> 5 (4 steps)
            Assert.False(altar.RotatePuppet(1, 4));
            Assert.Equal(5, altar.GetPuppetStep(1));

            // Puppet III: 7 -> 0 -> 1 (2 steps wrapping past 7!)
            Assert.False(altar.RotatePuppet(2, 1));
            Assert.Equal(0, altar.GetPuppetStep(2));
            Assert.False(altar.RotatePuppet(2, 1));
            Assert.Equal(1, altar.GetPuppetStep(2));

            // Puppet IV: 2 -> 7 (5 steps) -> solves ritual!
            Assert.True(altar.RotatePuppet(3, 5));
            Assert.Equal(7, altar.GetPuppetStep(3));
            Assert.True(altar.IsSolved);
        }
    }
}
