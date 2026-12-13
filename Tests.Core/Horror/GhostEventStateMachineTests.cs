using HorrorGame.Core;
using HorrorGame.Horror;
using HorrorGame.Tests.Fakes;
using Xunit;

namespace HorrorGame.Tests.Horror
{
    public class GhostEventStateMachineTests
    {
        [Fact]
        public void FlashAppear_ProgressesThroughAllFourStatesAndReturnsToDormant()
        {
            var ghost = new GhostEventStateMachine(
                uniqueId: "ghost_flash",
                scenario: GhostScenarioType.FlashAppear,
                appearDuration: 0.2f,
                activeDuration: 0.8f,
                vanishDuration: 0.2f,
                triggerOnce: true);

            Assert.Equal(GhostEventState.Dormant, ghost.CurrentState);
            Assert.Equal(0f, ghost.VisibilityAlpha, 3);

            Assert.True(ghost.TryTrigger());
            Assert.Equal(GhostEventState.Appearing, ghost.CurrentState);

            // Halfway through Appearing -> alpha ~0.5
            var midAppear = ghost.Tick(0.1f, isPlayerLookingAtGhost: false);
            Assert.Equal(GhostEventState.Appearing, midAppear.State);
            Assert.Equal(0.5f, midAppear.VisibilityAlpha, 2);

            // Finish Appearing -> enters Active
            var activeStep = ghost.Tick(0.1f, isPlayerLookingAtGhost: false);
            Assert.Equal(GhostEventState.Active, activeStep.State);
            Assert.Equal(1f, activeStep.VisibilityAlpha, 3);

            // Still Active before activeDuration expires
            var stillActive = ghost.Tick(0.5f, isPlayerLookingAtGhost: false);
            Assert.Equal(GhostEventState.Active, stillActive.State);

            // Active duration expires -> transitions to Vanishing
            var startVanish = ghost.Tick(0.3f, isPlayerLookingAtGhost: false);
            Assert.Equal(GhostEventState.Vanishing, startVanish.State);
            Assert.True(startVanish.JustStartedVanishing);

            // Finish Vanishing -> returns to Dormant and marks completed
            var done = ghost.Tick(0.25f, isPlayerLookingAtGhost: false);
            Assert.Equal(GhostEventState.Dormant, done.State);
            Assert.Equal(0f, done.VisibilityAlpha, 3);
            Assert.True(ghost.HasCompleted);

            // triggerOnce blocks retriggering
            Assert.False(ghost.TryTrigger());
        }

        [Fact]
        public void PeekAndVanish_AccumulatesLookTimeResetsWhenLookingAwayAndVanishesOnThreshold()
        {
            var ghost = new GhostEventStateMachine(
                uniqueId: "ghost_peek",
                scenario: GhostScenarioType.PeekAndVanish,
                appearDuration: 0.1f,
                activeDuration: 10.0f, // timeout fallback
                vanishDuration: 0.1f,
                lookDetectTime: 0.4f,
                triggerOnce: true);

            Assert.True(ghost.TryTrigger());
            ghost.Tick(0.1f, isPlayerLookingAtGhost: false); // enter Active
            Assert.Equal(GhostEventState.Active, ghost.CurrentState);

            // Player glances briefly (0.25s < 0.4s), then looks away -> timer resets!
            ghost.Tick(0.25f, isPlayerLookingAtGhost: true);
            Assert.Equal(GhostEventState.Active, ghost.CurrentState);
            Assert.Equal(0.25f, ghost.LookAccumulatedTime, 3);

            ghost.Tick(0.1f, isPlayerLookingAtGhost: false);
            Assert.Equal(0f, ghost.LookAccumulatedTime, 3);
            Assert.Equal(GhostEventState.Active, ghost.CurrentState);

            // Player stares continuously for 0.4s -> vanishes!
            ghost.Tick(0.2f, isPlayerLookingAtGhost: true);
            Assert.Equal(GhostEventState.Active, ghost.CurrentState);

            var vanish = ghost.Tick(0.2f, isPlayerLookingAtGhost: true);
            Assert.Equal(GhostEventState.Vanishing, vanish.State);
            Assert.True(vanish.JustStartedVanishing);

            ghost.Tick(0.15f, isPlayerLookingAtGhost: true);
            Assert.Equal(GhostEventState.Dormant, ghost.CurrentState);
        }

        [Fact]
        public void PeekAndVanish_VanishesOnActiveTimeoutIfPlayerNeverLooksAndPersistsCompletion()
        {
            var storage = new InMemorySaveStorage();
            var ghost1 = new GhostEventStateMachine(
                uniqueId: "ghost_timeout",
                scenario: GhostScenarioType.PeekAndVanish,
                appearDuration: 0f,
                activeDuration: 2.0f,
                vanishDuration: 0f,
                lookDetectTime: 0.5f,
                triggerOnce: true);

            Assert.True(ghost1.TryTrigger());
            ghost1.Tick(0.01f, isPlayerLookingAtGhost: false); // immediate Active
            Assert.Equal(GhostEventState.Active, ghost1.CurrentState);

            ghost1.Tick(2.1f, isPlayerLookingAtGhost: false); // timeout -> vanish -> dormant
            Assert.Equal(GhostEventState.Dormant, ghost1.CurrentState);
            Assert.True(ghost1.HasCompleted);

            using (var save1 = new SaveSystem(storage))
            {
                save1.Register(ghost1);
                Assert.True(save1.Save());
            }

            var ghost2 = new GhostEventStateMachine("ghost_timeout", GhostScenarioType.PeekAndVanish, triggerOnce: true);
            using (var save2 = new SaveSystem(storage))
            {
                save2.Register(ghost2);
                Assert.True(save2.Load());
            }

            Assert.True(ghost2.HasCompleted);
            Assert.False(ghost2.TryTrigger());
        }
    }
}
