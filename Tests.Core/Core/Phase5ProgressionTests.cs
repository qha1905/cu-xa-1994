using HorrorGame.Core;
using HorrorGame.Inventory;
using Xunit;

namespace HorrorGame.Tests.Core
{
    public sealed class Phase5ProgressionTests
    {
        [Fact]
        public void ObjectiveTracker_UpdatesAcrossMilestonesAndPersistsViaISaveable()
        {
            EventBus events = new EventBus();
            ObjectiveUpdatedEvent lastEvent = default;
            events.Subscribe<ObjectiveUpdatedEvent>(e => lastEvent = e);

            ObjectiveTrackerLogic tracker = new ObjectiveTrackerLogic(events);
            tracker.PublishCurrent();
            Assert.Equal(0, lastEvent.WitnessCount);
            Assert.Contains("Phòng Thờ Cấm", lastEvent.ObjectiveText);

            events.Publish(new InventoryChangedEvent("item_garden_key", 1, 1));
            Assert.Contains("Vườn Chuối", lastEvent.ObjectiveText);

            events.Publish(new InventoryChangedEvent("item_long_hook", 1, 1));
            Assert.Contains("Ao Bèo", lastEvent.ObjectiveText);

            events.Publish(new InventoryChangedEvent("item_witness_1", 1, 1));
            events.Publish(new InventoryChangedEvent("item_witness_2", 1, 1));
            events.Publish(new InventoryChangedEvent("item_pond_box", 1, 1));
            Assert.Equal(3, tracker.WitnessCount);
            Assert.Equal(3, lastEvent.WitnessCount);

            events.Publish(new PuzzleSolvedEvent("dt_fuse_box"));
            Assert.Contains("Kết thúc Thật", lastEvent.ObjectiveText);

            string json = tracker.CaptureStateJson();
            ObjectiveTrackerLogic restored = new ObjectiveTrackerLogic(null);
            restored.RestoreStateJson(json);
            Assert.Equal(3, restored.WitnessCount);
            Assert.Contains("Kết thúc Thật", restored.CurrentObjective);
            tracker.Dispose();
        }

        [Fact]
        public void EndingEvaluation_FewerThanThreeWitnesses_ReturnsNormalEnding()
        {
            InventoryModel inv = new InventoryModel();
            inv.AddItem("item_witness_1", 1);
            inv.AddItem("item_pond_box", 1);

            EndingResult result = EndingEvaluationLogic.Evaluate(inv);

            Assert.Equal(EndingType.NormalEnding, result.Type);
            Assert.Equal(2, result.WitnessesFound);
            Assert.Equal(3, result.WitnessesTotal);
            Assert.Contains("KẾT THÚC THƯỜNG", result.BadgeText);
        }

        [Fact]
        public void EndingEvaluation_AllThreeWitnesses_ReturnsTrueEnding()
        {
            InventoryModel inv = new InventoryModel();
            inv.AddItem("item_witness_1", 1);
            inv.AddItem("item_witness_2", 1);
            inv.AddItem("item_pond_box", 1);

            EndingResult result = EndingEvaluationLogic.Evaluate(inv);

            Assert.Equal(EndingType.TrueEnding, result.Type);
            Assert.Equal(3, result.WitnessesFound);
            Assert.Equal(3, result.WitnessesTotal);
            Assert.Contains("KẾT THÚC THẬT", result.BadgeText);
        }

        [Fact]
        public void EndingEvaluation_AllWitnessesAndLantern_ReturnsSecretEnding()
        {
            InventoryModel inv = new InventoryModel();
            inv.AddItem("item_witness_1", 1);
            inv.AddItem("item_witness_2", 1);
            inv.AddItem("item_pond_box", 1);

            EndingResult result = EndingEvaluationLogic.Evaluate(inv, isLanternReleased: true);

            Assert.Equal(EndingType.SecretEnding, result.Type);
            Assert.Equal(3, result.WitnessesFound);
            Assert.Contains("KẾT THÚC ẨN", result.BadgeText);
        }
    }
}
