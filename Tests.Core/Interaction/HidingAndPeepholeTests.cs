using HorrorGame.Core;
using HorrorGame.Interaction;
using Xunit;

namespace HorrorGame.Tests.Interaction
{
    public sealed class HidingAndPeepholeTests
    {
        [Fact]
        public void HidingSpotLogic_PublishesEventsAndClampsPeekAngles()
        {
            EventBus events = new EventBus();
            PlayerHidingChangedEvent lastEvt = default;
            events.Subscribe<PlayerHidingChangedEvent>(e => lastEvt = e);

            HidingSpotLogic spot = new HidingSpotLogic("dt_hide_z1a", events);

            Assert.True(spot.TryEnter());
            Assert.True(spot.IsPlayerInside);
            Assert.True(lastEvt.IsHiding);
            Assert.Equal("dt_hide_z1a", lastEvt.HidingSpotId);

            spot.ApplyPeekLookDelta(100f, -100f);
            Assert.Equal(HidingSpotLogic.MaxPeekYaw, spot.PeekYawOffset);
            Assert.Equal(HidingSpotLogic.MaxPeekPitch, spot.PeekPitchOffset);

            spot.ApplyPeekLookDelta(-200f, 200f);
            Assert.Equal(-HidingSpotLogic.MaxPeekYaw, spot.PeekYawOffset);
            Assert.Equal(-HidingSpotLogic.MaxPeekPitch, spot.PeekPitchOffset);

            Assert.True(spot.TryExit());
            Assert.False(spot.IsPlayerInside);
            Assert.False(lastEvt.IsHiding);
        }

        [Fact]
        public void PeepholeLogic_TracksFirstTimeAndPersistsViaISaveable()
        {
            PeepholeLogic peep = new PeepholeLogic("dt_peep_z2b");

            Assert.True(peep.TryEnterPeek(out bool first1));
            Assert.True(first1);
            Assert.True(peep.IsPeeking);
            Assert.True(peep.TryExitPeek());
            Assert.False(peep.IsPeeking);

            Assert.True(peep.TryEnterPeek(out bool first2));
            Assert.False(first2);

            string json = peep.CaptureStateJson();
            PeepholeLogic restored = new PeepholeLogic("dt_peep_z2b");
            restored.RestoreStateJson(json);

            Assert.True(restored.HasPeekedBefore);
            Assert.False(restored.IsPeeking);
            Assert.True(restored.TryEnterPeek(out bool firstAfterLoad));
            Assert.False(firstAfterLoad);
        }

        [Fact]
        public void PlayerModeStateMachine_SupportsHidingAndResetsOnLoad()
        {
            EventBus events = new EventBus();
            PlayerModeStateMachine sm = new PlayerModeStateMachine(events);

            Assert.True(sm.TrySetMode(PlayerMode.Hiding));
            Assert.True(sm.ShouldLockCursor);
            Assert.True(sm.ShouldHideCursor);
            Assert.Equal(1f, sm.TargetTimeScale);

            Assert.True(sm.TogglePause());
            Assert.Equal(PlayerMode.Paused, sm.CurrentMode);
            Assert.True(sm.TogglePause());
            Assert.Equal(PlayerMode.Hiding, sm.CurrentMode);

            sm.ResetToExploring();
            Assert.Equal(PlayerMode.Exploring, sm.CurrentMode);
        }
    }
}
