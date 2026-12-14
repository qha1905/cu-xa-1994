using HorrorGame.Horror;
using Xunit;

namespace Tests.Core.Horror
{
    public sealed class StatueShiftLogicTests
    {
        [Fact]
        public void DoesNotShiftWhilePlayerIsLooking_ThenShiftsWhenPlayerLooksAway()
        {
            var logic = new StatueShiftLogic("puppet_alley", poseCount: 3, shiftCooldownSeconds: 2.0f, requirePriorObservation: true, loopPoses: false);

            // Not observed yet -> looking away should NOT shift
            Assert.False(logic.Tick(1.0f, isPlayerLooking: false, isPlayerInRange: true).JustShifted);
            Assert.Equal(0, logic.CurrentPoseIndex);

            // Player observes puppet -> never shifts while looking
            Assert.False(logic.Tick(1.0f, isPlayerLooking: true, isPlayerInRange: true).JustShifted);
            Assert.True(logic.HasBeenObserved);

            // Player turns away -> shifts to pose 1!
            StatueShiftStepResult r1 = logic.Tick(0.1f, isPlayerLooking: false, isPlayerInRange: true);
            Assert.True(r1.JustShifted);
            Assert.Equal(1, r1.PoseIndex);

            // During cooldown, even after re-observing, should not shift immediately
            logic.Tick(0.5f, isPlayerLooking: true, isPlayerInRange: true);
            Assert.False(logic.Tick(0.5f, isPlayerLooking: false, isPlayerInRange: true).JustShifted);

            // After cooldown expires -> shifts to pose 2
            StatueShiftStepResult r2 = logic.Tick(1.5f, isPlayerLooking: false, isPlayerInRange: true);
            Assert.True(r2.JustShifted);
            Assert.Equal(2, r2.PoseIndex);

            // At final pose (non-looping) -> stops shifting
            logic.Tick(3.0f, isPlayerLooking: true, isPlayerInRange: true);
            Assert.False(logic.Tick(0.2f, isPlayerLooking: false, isPlayerInRange: true).JustShifted);
        }

        [Fact]
        public void CaptureAndRestore_PreservesPoseIndexAndShiftCount()
        {
            bool restored = false;
            var logic = new StatueShiftLogic("puppet_save", poseCount: 4, shiftCooldownSeconds: 0.5f);
            logic.Tick(0.1f, isPlayerLooking: true, isPlayerInRange: true);
            logic.Tick(0.1f, isPlayerLooking: false, isPlayerInRange: true);
            Assert.Equal(1, logic.CurrentPoseIndex);

            string json = logic.CaptureStateJson();

            var loaded = new StatueShiftLogic("puppet_save", poseCount: 4, onRestored: () => restored = true);
            loaded.RestoreStateJson(json);

            Assert.True(restored);
            Assert.Equal(1, loaded.CurrentPoseIndex);
            Assert.Equal(1, loaded.TotalShifts);
        }
    }
}
