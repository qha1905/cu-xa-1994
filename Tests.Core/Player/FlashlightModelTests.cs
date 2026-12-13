using System.Collections.Generic;
using HorrorGame.Core;
using HorrorGame.Player;
using Xunit;

namespace HorrorGame.Tests.Player
{
    public class FlashlightModelTests
    {
        [Fact]
        public void Toggle_OnlyWorksInExploringModeAndPublishesStateChanges()
        {
            var bus = new EventBus();
            var events = new List<FlashlightChangedEvent>();
            bus.Subscribe<FlashlightChangedEvent>(e => events.Add(e));

            var flashlight = new FlashlightModel(eventBus: bus);

            Assert.False(flashlight.IsOn);
            Assert.False(flashlight.TryToggle(PlayerMode.ReadingNote));
            Assert.False(flashlight.TryToggle(PlayerMode.InspectingItem));
            Assert.False(flashlight.TryToggle(PlayerMode.SolvingPuzzle));
            Assert.False(flashlight.TryToggle(PlayerMode.Paused));
            Assert.False(flashlight.IsOn);
            Assert.Empty(events);

            Assert.True(flashlight.TryToggle(PlayerMode.Exploring));
            Assert.True(flashlight.IsOn);
            Assert.Single(events);
            Assert.True(events[0].IsOn);

            Assert.True(flashlight.TryToggle(PlayerMode.Exploring));
            Assert.False(flashlight.IsOn);
            Assert.Equal(2, events.Count);
            Assert.False(events[1].IsOn);
        }

        [Fact]
        public void Battery_DrainsOnlyWhileOnInExploringAndFreezesOutsideExploring()
        {
            var flashlight = new FlashlightModel(
                initialBatteryPercent: 100f,
                drainPerSecond: 10f);

            flashlight.TryToggle(PlayerMode.Exploring);
            flashlight.Tick(2.5f, PlayerMode.Exploring);
            Assert.Equal(75f, flashlight.BatteryPercent, 3);
            Assert.Equal(1f, flashlight.CurrentIntensityMultiplier, 3);
            Assert.False(flashlight.IsFlickering);

            // Leaving Exploring freezes drain even though the flashlight remains on.
            flashlight.Tick(5.0f, PlayerMode.ReadingNote);
            flashlight.Tick(5.0f, PlayerMode.SolvingPuzzle);
            flashlight.Tick(5.0f, PlayerMode.Paused);
            Assert.Equal(75f, flashlight.BatteryPercent, 3);
            Assert.True(flashlight.IsOn);
        }

        [Fact]
        public void LowBattery_FlickersBelowTwentyPercentAndShutsOffAtZero()
        {
            var flashlight = new FlashlightModel(
                initialBatteryPercent: 19f,
                drainPerSecond: 2f,
                lowBatteryThreshold: 20f);

            flashlight.TryToggle(PlayerMode.Exploring);

            bool observedIntensityVariation = false;
            float firstIntensity = -1f;
            for (int i = 0; i < 30; i++)
            {
                flashlight.Tick(0.05f, PlayerMode.Exploring);
                Assert.True(flashlight.IsLowBattery);
                Assert.True(flashlight.IsFlickering);

                if (firstIntensity < 0f)
                {
                    firstIntensity = flashlight.CurrentIntensityMultiplier;
                }
                else if (System.Math.Abs(flashlight.CurrentIntensityMultiplier - firstIntensity) > 0.05f)
                {
                    observedIntensityVariation = true;
                }
            }
            Assert.True(observedIntensityVariation);

            // Drain to 0% -> shuts off automatically and refuses to toggle back on.
            flashlight.Tick(20f, PlayerMode.Exploring);
            Assert.Equal(0f, flashlight.BatteryPercent, 3);
            Assert.False(flashlight.IsOn);
            Assert.Equal(0f, flashlight.CurrentIntensityMultiplier, 3);
            Assert.False(flashlight.TryToggle(PlayerMode.Exploring));
        }

        [Fact]
        public void Recharge_AddsFiftyPercentClampedToHundredAndRefusesWhenAlreadyFull()
        {
            var flashlight = new FlashlightModel(initialBatteryPercent: 100f);

            Assert.False(flashlight.TryRecharge());
            Assert.Equal(100f, flashlight.BatteryPercent, 3);

            flashlight.SetBatteryPercent(0f);
            Assert.False(flashlight.TryToggle(PlayerMode.Exploring));

            Assert.True(flashlight.TryRecharge());
            Assert.Equal(50f, flashlight.BatteryPercent, 3);
            Assert.True(flashlight.TryToggle(PlayerMode.Exploring));

            flashlight.SetBatteryPercent(75f);
            Assert.True(flashlight.TryRecharge());
            Assert.Equal(100f, flashlight.BatteryPercent, 3);
        }
    }
}
