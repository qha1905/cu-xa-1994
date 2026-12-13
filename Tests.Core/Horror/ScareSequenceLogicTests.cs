using System.Collections.Generic;
using HorrorGame.Core;
using HorrorGame.Horror;
using HorrorGame.Tests.Fakes;
using Xunit;

namespace HorrorGame.Tests.Horror
{
    public class ScareSequenceLogicTests
    {
        [Fact]
        public void TimedSteps_FireInExactOrderRespectingDelaysAndTriggerOnceBlocksReplay()
        {
            var fired = new List<int>();
            var scare = new ScareSequenceLogic(
                uniqueId: "scare_hallway_01",
                stepDelays: new[] { 0f, 0.5f, 1.0f },
                triggerOnce: true);

            Assert.True(scare.TryTrigger());
            Assert.True(scare.HasTriggered);
            Assert.True(scare.IsRunning);

            // Second trigger while running is rejected.
            Assert.False(scare.TryTrigger());

            // Immediate 0-delay step fires at t=0.
            scare.Tick(0f, idx => fired.Add(idx));
            Assert.Equal(new[] { 0 }, fired);

            // 0.4s elapsed -> step 1 (0.5s) not due yet.
            scare.Tick(0.4f, idx => fired.Add(idx));
            Assert.Equal(new[] { 0 }, fired);

            // +0.2s (total 0.6s) -> step 1 fires, leaving 0.1s toward step 2 (1.0s).
            scare.Tick(0.2f, idx => fired.Add(idx));
            Assert.Equal(new[] { 0, 1 }, fired);

            // +0.9s -> step 2 fires and sequence completes.
            scare.Tick(0.9f, idx => fired.Add(idx));
            Assert.Equal(new[] { 0, 1, 2 }, fired);
            Assert.False(scare.IsRunning);

            // triggerOnce=true prevents re-triggering after completion.
            Assert.False(scare.TryTrigger());
        }

        [Fact]
        public void RepeatableScare_CanTriggerAgainAfterFinishing()
        {
            var fired = new List<int>();
            var scare = new ScareSequenceLogic(
                uniqueId: "scare_repeatable",
                stepDelays: new[] { 0.2f },
                triggerOnce: false);

            Assert.True(scare.TryTrigger());
            scare.Tick(0.2f, idx => fired.Add(idx));
            Assert.False(scare.IsRunning);

            Assert.True(scare.TryTrigger());
            scare.Tick(0.2f, idx => fired.Add(idx));
            Assert.Equal(new[] { 0, 0 }, fired);
        }

        [Fact]
        public void TriggerOnceState_PersistsAcrossSaveLoadAndDoesNotReplay()
        {
            var storage = new InMemorySaveStorage();
            var scare1 = new ScareSequenceLogic("scare_door_slam", new[] { 0f, 0.5f }, triggerOnce: true);
            Assert.True(scare1.TryTrigger());
            scare1.Tick(1.0f, _ => { });

            using (var save1 = new SaveSystem(storage))
            {
                save1.Register(scare1);
                Assert.True(save1.Save());
            }

            var scare2 = new ScareSequenceLogic("scare_door_slam", new[] { 0f, 0.5f }, triggerOnce: true);
            using (var save2 = new SaveSystem(storage))
            {
                save2.Register(scare2);
                Assert.True(save2.Load());
            }

            Assert.True(scare2.HasTriggered);
            Assert.False(scare2.IsRunning);
            Assert.False(scare2.TryTrigger());
        }
    }
}
