using HorrorGame.Core;
using HorrorGame.Interaction;
using HorrorGame.Inventory;
using Xunit;

namespace HorrorGame.Tests.Interaction
{
    public sealed class LanternReleaseLogicTests
    {
        [Fact]
        public void TryRelease_MissingItems_ReportsMissingToastAndDoesNotRelease()
        {
            EventBus events = new EventBus();
            string toast = null;
            events.Subscribe<ToastNotificationEvent>(e => toast = e.Message);

            InventoryModel inv = new InventoryModel();
            inv.AddItem(LanternReleaseLogic.MatchesItemId, 1);

            LanternReleaseLogic logic = new LanternReleaseLogic("dt_lantern_z4a", events);
            Assert.Equal(LanternReleaseOutcome.MissingItems, logic.TryRelease(inv));
            Assert.False(logic.IsReleased);
            Assert.Contains("Búp bê vải Bé Út", toast);
            Assert.Contains("Đèn hoa đăng giấy", toast);
        }

        [Fact]
        public void TryRelease_WithAllThreeItems_ConsumesDollAndLanternAndPublishesEvent()
        {
            EventBus events = new EventBus();
            bool releasedEvent = false;
            events.Subscribe<LanternReleasedEvent>(_ => releasedEvent = true);

            InventoryModel inv = new InventoryModel();
            inv.AddItem(LanternReleaseLogic.DollItemId, 1);
            inv.AddItem(LanternReleaseLogic.LanternItemId, 1);
            inv.AddItem(LanternReleaseLogic.MatchesItemId, 1);

            LanternReleaseLogic logic = new LanternReleaseLogic("dt_lantern_z4a", events);
            Assert.Equal(LanternReleaseOutcome.Released, logic.TryRelease(inv));
            Assert.True(logic.IsReleased);
            Assert.True(releasedEvent);
            Assert.False(inv.HasItem(LanternReleaseLogic.DollItemId, 1));
            Assert.False(inv.HasItem(LanternReleaseLogic.LanternItemId, 1));
            Assert.True(inv.HasItem(LanternReleaseLogic.MatchesItemId, 1));
            Assert.Equal(LanternReleaseOutcome.AlreadyReleased, logic.TryRelease(inv));

            string json = logic.CaptureStateJson();
            LanternReleaseLogic restored = new LanternReleaseLogic("dt_lantern_z4a");
            restored.RestoreStateJson(json);
            Assert.True(restored.IsReleased);
        }
    }
}
