using HorrorGame.Core;
using HorrorGame.Interaction;
using HorrorGame.Inventory;
using Xunit;

namespace HorrorGame.Tests.Interaction
{
    public sealed class SafeOilLampLogicTests
    {
        [Fact]
        public void TryLight_RequiresMatchesAndPersistsState()
        {
            EventBus events = new EventBus();
            InventoryModel inv = new InventoryModel();
            SafeOilLampLogic lamp = new SafeOilLampLogic("dt_oil_lamp_z2", "item_matches", events);

            Assert.False(lamp.TryLight(inv));
            Assert.False(lamp.IsLit);

            inv.AddItem("item_matches", 1);
            Assert.True(lamp.TryLight(inv));
            Assert.True(lamp.IsLit);
            Assert.Equal(string.Empty, lamp.GetPrompt());
            Assert.False(lamp.TryLight(inv));

            string json = lamp.CaptureStateJson();
            SafeOilLampLogic restored = new SafeOilLampLogic("dt_oil_lamp_z2", "item_matches");
            restored.RestoreStateJson(json);
            Assert.True(restored.IsLit);
        }
    }
}
