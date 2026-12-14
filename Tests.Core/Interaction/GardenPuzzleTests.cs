using HorrorGame.Core;
using HorrorGame.Interaction;
using HorrorGame.Inventory;
using Xunit;

namespace HorrorGame.Tests.Interaction
{
    public sealed class GardenPuzzleTests
    {
        [Fact]
        public void PondRetrieval_MissingHook_ReturnsMissingToolAndPublishesToast()
        {
            EventBus events = new EventBus();
            string lastToast = null;
            events.Subscribe<ToastNotificationEvent>(e => lastToast = e.Message);

            InventoryModel inv = new InventoryModel();
            PondRetrievalLogic logic = new PondRetrievalLogic(
                "dt_pond_retrieval",
                "item_long_hook",
                "Cây móc sắt dài",
                "item_pond_box",
                "Hộp thiếc dưới ao",
                events);

            PondRetrieveOutcome outcome = logic.TryRetrieve(inv);

            Assert.Equal(PondRetrieveOutcome.MissingTool, outcome);
            Assert.False(logic.IsRetrieved);
            Assert.False(inv.HasItem("item_pond_box", 1));
            Assert.Contains("Cây móc sắt dài", lastToast);
        }

        [Fact]
        public void PondRetrieval_WithHook_RetrievesRewardAndPersistsViaISaveable()
        {
            EventBus events = new EventBus();
            int stateChangeCount = 0;
            InventoryModel inv = new InventoryModel();
            inv.AddItem("item_long_hook", 1);

            PondRetrievalLogic logic = new PondRetrievalLogic(
                "dt_pond_retrieval",
                "item_long_hook",
                "Cây móc sắt dài",
                "item_pond_box",
                "Hộp thiếc dưới ao",
                events,
                () => stateChangeCount++);

            Assert.Equal(PondRetrieveOutcome.Retrieved, logic.TryRetrieve(inv));
            Assert.True(logic.IsRetrieved);
            Assert.True(inv.HasItem("item_pond_box", 1));
            Assert.Equal(string.Empty, logic.GetPrompt());
            Assert.Equal(1, stateChangeCount);
            Assert.Equal(PondRetrieveOutcome.AlreadyRetrieved, logic.TryRetrieve(inv));

            string json = logic.CaptureStateJson();
            int restoredCallbacks = 0;
            PondRetrievalLogic restored = new PondRetrievalLogic(
                "dt_pond_retrieval",
                "item_long_hook",
                "Cây móc sắt dài",
                "item_pond_box",
                "Hộp thiếc dưới ao",
                null,
                () => restoredCallbacks++);
            restored.RestoreStateJson(json);

            Assert.True(restored.IsRetrieved);
            Assert.Equal(1, restoredCallbacks);
            Assert.Equal(PondRetrieveOutcome.AlreadyRetrieved, restored.TryRetrieve(inv));
        }

        [Fact]
        public void FlameRitual_MissingMatches_ReturnsMissingMatchesAndPublishesToast()
        {
            EventBus events = new EventBus();
            string lastToast = null;
            events.Subscribe<ToastNotificationEvent>(e => lastToast = e.Message);

            InventoryModel inv = new InventoryModel();
            FlameRitualLogic logic = new FlameRitualLogic(
                "dt_flame_garden_shrine",
                "item_matches",
                "Miếu Thổ Địa Vườn Chuối",
                events);

            FlameLightOutcome outcome = logic.TryLight(inv);

            Assert.Equal(FlameLightOutcome.MissingMatches, outcome);
            Assert.False(logic.IsLit);
            Assert.Contains("Hộp diêm", lastToast);
        }

        [Fact]
        public void FlameRitual_WithMatches_LightsShrineAndPersistsViaISaveable()
        {
            EventBus events = new EventBus();
            int callbacks = 0;
            InventoryModel inv = new InventoryModel();
            inv.AddItem("item_matches", 1);

            FlameRitualLogic logic = new FlameRitualLogic(
                "dt_flame_ongthien",
                "item_matches",
                "Bàn thờ Ông Thiên",
                events,
                () => callbacks++);

            Assert.Equal(FlameLightOutcome.Lit, logic.TryLight(inv));
            Assert.True(logic.IsLit);
            Assert.Equal(string.Empty, logic.GetPrompt());
            Assert.Equal(1, callbacks);
            Assert.Equal(FlameLightOutcome.AlreadyLit, logic.TryLight(inv));

            string json = logic.CaptureStateJson();
            int restoredCallbacks = 0;
            FlameRitualLogic restored = new FlameRitualLogic(
                "dt_flame_ongthien",
                "item_matches",
                "Bàn thờ Ông Thiên",
                null,
                () => restoredCallbacks++);
            restored.RestoreStateJson(json);

            Assert.True(restored.IsLit);
            Assert.Equal(1, restoredCallbacks);
            Assert.Equal(FlameLightOutcome.AlreadyLit, restored.TryLight(inv));
        }
    }
}
