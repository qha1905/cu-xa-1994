using HorrorGame.Core;
using HorrorGame.Player;
using Xunit;

namespace HorrorGame.Tests.Player
{
    public sealed class BreathModelTests
    {
        [Fact]
        public void HoldingBreathWhileHiding_DrainsToGasping_ThenRecoversPastThreshold()
        {
            EventBus events = new EventBus();
            PlayerBreathChangedEvent lastEvt = default;
            events.Subscribe<PlayerBreathChangedEvent>(e => lastEvt = e);

            BreathModel breath = new BreathModel(events, drainPerSecond: 0.5f, recoverPerSecond: 0.5f);

            breath.Tick(1.0f, isHiding: true, holdBreathHeld: true);
            Assert.True(breath.IsHoldingBreath);
            Assert.False(breath.IsGasping);
            Assert.Equal(0.5f, breath.NormalizedBreath, 2);

            breath.Tick(1.1f, isHiding: true, holdBreathHeld: true);
            Assert.Equal(0f, breath.NormalizedBreath, 2);
            Assert.False(breath.IsHoldingBreath);
            Assert.True(breath.IsGasping);
            Assert.True(lastEvt.IsGasping);

            // Recover slightly (< 0.35): still gasping
            breath.Tick(0.4f, isHiding: true, holdBreathHeld: false);
            Assert.True(breath.IsGasping);

            // Recover past 0.35: clears IsGasping
            breath.Tick(0.5f, isHiding: true, holdBreathHeld: false);
            Assert.False(breath.IsGasping);
            Assert.True(breath.NormalizedBreath >= BreathModel.GaspRecoveryThreshold);
        }

        [Fact]
        public void HoldingSpaceOutsideHiding_DoesNotDrainBreath()
        {
            BreathModel breath = new BreathModel();
            breath.Tick(2.0f, isHiding: false, holdBreathHeld: true);

            Assert.Equal(1f, breath.NormalizedBreath, 2);
            Assert.False(breath.IsHoldingBreath);
            Assert.False(breath.IsGasping);
        }
    }
}
