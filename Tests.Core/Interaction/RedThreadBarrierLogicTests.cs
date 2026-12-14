using HorrorGame.Core;
using HorrorGame.Interaction;
using HorrorGame.Inventory;
using Xunit;

namespace Tests.Core.Interaction
{
    public sealed class RedThreadBarrierLogicTests
    {
        [Fact]
        public void MissingScissors_BlocksAndPublishesToast()
        {
            var events = new EventBus();
            string toast = null;
            events.Subscribe<ToastNotificationEvent>(e => toast = e.Message);

            var inv = new InventoryModel(events);
            var barrier = new RedThreadBarrierLogic("alley_threads", "item_scissors", "Kéo cắt", consumeToolOnUse: false, eventBus: events);

            Assert.Equal("[E] Cắt mạng dây chỉ đỏ", barrier.GetInteractionPrompt());
            Assert.Equal(BarrierClearOutcome.MissingTool, barrier.TryClear(inv));
            Assert.False(barrier.IsCleared);
            Assert.Contains("Kéo cắt", toast);
        }

        [Fact]
        public void WithScissors_ClearsBarrier_KeepsReusableTool_AndDoesNotRepeat()
        {
            var inv = new InventoryModel();
            inv.AddItem("item_scissors", 1);

            var barrier = new RedThreadBarrierLogic("alley_threads", "item_scissors", "Kéo cắt", consumeToolOnUse: false);

            Assert.Equal(BarrierClearOutcome.Cleared, barrier.TryClear(inv));
            Assert.True(barrier.IsCleared);
            Assert.Equal(string.Empty, barrier.GetInteractionPrompt());
            Assert.Equal(1, inv.GetItemCount("item_scissors"));
            Assert.Equal(BarrierClearOutcome.AlreadyCleared, barrier.TryClear(inv));
        }

        [Fact]
        public void CaptureAndRestore_PreservesClearedState()
        {
            bool restored = false;
            var inv = new InventoryModel();
            inv.AddItem("item_scissors", 1);

            var barrier = new RedThreadBarrierLogic("alley_threads");
            barrier.TryClear(inv);
            string json = barrier.CaptureStateJson();

            var loaded = new RedThreadBarrierLogic("alley_threads", onRestored: () => restored = true);
            loaded.RestoreStateJson(json);

            Assert.True(restored);
            Assert.True(loaded.IsCleared);
        }
    }
}
