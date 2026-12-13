using HorrorGame.Core;
using HorrorGame.Horror;
using HorrorGame.Tests.Fakes;
using Xunit;

namespace HorrorGame.Tests.Horror
{
    public class FlickerLogicTests
    {
        [Fact]
        public void PowerOff_AlwaysReturnsZeroIntensity_AndPowerOn_FluctuatesWithinConfiguredBounds()
        {
            var flicker = new FlickerLogic(
                uniqueId: "light_hallway_01",
                startsPowered: false,
                minIntensity: 0.2f,
                maxIntensity: 1.0f,
                minHoldDuration: 0.05f,
                maxHoldDuration: 0.15f,
                seed: 1994);

            Assert.False(flicker.IsPowered);
            Assert.Equal(0f, flicker.CurrentNormalizedIntensity, 4);

            for (int i = 0; i < 20; i++)
            {
                Assert.Equal(0f, flicker.Tick(0.1f), 4);
            }

            // Turn power on -> fluctuates within [0.2, 1.0] and actually varies over time.
            flicker.SetPowerState(true);
            Assert.True(flicker.IsPowered);

            float first = flicker.Tick(0.05f);
            Assert.InRange(first, 0.2f, 1.0f);

            bool observedChange = false;
            for (int i = 0; i < 40; i++)
            {
                float val = flicker.Tick(0.1f);
                Assert.InRange(val, 0.2f, 1.0f);
                if (System.Math.Abs(val - first) > 0.01f)
                {
                    observedChange = true;
                }
            }
            Assert.True(observedChange);

            // Cutting power again drops output immediately to 0.
            flicker.SetPowerState(false);
            Assert.Equal(0f, flicker.CurrentNormalizedIntensity, 4);
            Assert.Equal(0f, flicker.Tick(0.2f), 4);
        }

        [Fact]
        public void PowerState_PersistsAcrossSaveAndLoad()
        {
            var storage = new InMemorySaveStorage();
            var light1 = new FlickerLogic("light_hall_02", startsPowered: false);
            light1.SetPowerState(true);

            using (var save1 = new SaveSystem(storage))
            {
                save1.Register(light1);
                Assert.True(save1.Save());
            }

            var light2 = new FlickerLogic("light_hall_02", startsPowered: false);
            using (var save2 = new SaveSystem(storage))
            {
                save2.Register(light2);
                Assert.True(save2.Load());
            }

            Assert.True(light2.IsPowered);
            Assert.InRange(light2.CurrentNormalizedIntensity, light2.MinIntensity, light2.MaxIntensity);
        }
    }
}
