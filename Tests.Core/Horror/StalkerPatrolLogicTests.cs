using HorrorGame.Core;
using HorrorGame.Horror;
using Xunit;

namespace HorrorGame.Tests.Horror
{
    public sealed class StalkerPatrolLogicTests
    {
        private static CoreVec3[] SampleWaypoints() => new[]
        {
            new CoreVec3(0f, 0f, 0f),
            new CoreVec3(0f, 0f, 15f),
            new CoreVec3(-15f, 0f, 25f)
        };

        [Fact]
        public void FlashlightAndSprint_ExpandDetection_WhileSafeHidingEvades()
        {
            EventBus events = new EventBus();
            StalkerPatrolLogic stalker = new StalkerPatrolLogic("dt_stalker", SampleWaypoints(), events);
            stalker.ActivatePatrol();
            Assert.Equal(StalkerState.Patrol, stalker.State);

            // Hiding safely with flashlight OFF & not gasping -> remains Patrol
            StalkerSensorInput safeHiding = new StalkerSensorInput
            {
                PlayerPosition = new CoreVec3(0f, 0f, 4f),
                PlayerHiding = true,
                PlayerFlashlightOn = false,
                PlayerGasping = false,
                HasLineOfSight = true,
                NearestSafeLampDistance = 99f
            };
            stalker.Tick(0.2f, in safeHiding);
            Assert.Equal(StalkerState.Patrol, stalker.State);

            // Turning flashlight ON at 12m (beyond BaseSightRange 9m, inside FlashlightSightRange 14.5m) -> Chase!
            StalkerSensorInput flashlightSpot = new StalkerSensorInput
            {
                PlayerPosition = new CoreVec3(0f, 0f, 12f),
                PlayerHiding = false,
                PlayerFlashlightOn = true,
                HasLineOfSight = true,
                NearestSafeLampDistance = 99f
            };
            stalker.Tick(0.2f, in flashlightSpot);
            Assert.Equal(StalkerState.Chase, stalker.State);
        }

        [Fact]
        public void GaspingInHiding_And_SafeOilLampRepel_WorkAsSpecified()
        {
            StalkerPatrolLogic stalker = new StalkerPatrolLogic("dt_stalker", SampleWaypoints());
            stalker.ActivatePatrol();

            // Gasping in hiding -> detected!
            StalkerSensorInput gasp = new StalkerSensorInput
            {
                PlayerPosition = new CoreVec3(0f, 0f, 5f),
                PlayerHiding = true,
                PlayerGasping = true,
                HasLineOfSight = true,
                NearestSafeLampDistance = 99f
            };
            stalker.Tick(0.2f, in gasp);
            Assert.Equal(StalkerState.Chase, stalker.State);

            // Near lit safe oil lamp -> repelled to Cooldown!
            StalkerSensorInput nearLamp = new StalkerSensorInput
            {
                PlayerPosition = new CoreVec3(0f, 0f, 5f),
                HasLineOfSight = false,
                NearestSafeLampDistance = 2.5f,
                SafeLampRadius = 4.2f
            };
            stalker.Tick(0.2f, in nearLamp);
            Assert.Equal(StalkerState.Cooldown, stalker.State);
        }

        [Fact]
        public void CatchPlayer_PublishesEventAndMovesToFarthestWaypoint_AndPacifyPersists()
        {
            EventBus events = new EventBus();
            bool caught = false;
            events.Subscribe<PlayerCaughtByStalkerEvent>(_ => caught = true);

            StalkerPatrolLogic stalker = new StalkerPatrolLogic("dt_stalker", SampleWaypoints(), events);
            stalker.ActivatePatrol();

            StalkerSensorInput close = new StalkerSensorInput
            {
                PlayerPosition = new CoreVec3(0f, 0f, 0.8f),
                HasLineOfSight = true,
                NearestSafeLampDistance = 99f
            };
            StalkerTickResult res = stalker.Tick(0.1f, in close);

            Assert.True(res.CaughtPlayer);
            Assert.True(caught);
            Assert.Equal(StalkerState.Cooldown, stalker.State);
            Assert.Equal(-15f, stalker.CurrentPosition.X);

            stalker.Pacify();
            Assert.True(stalker.IsPacified);
            Assert.Equal(StalkerState.Dormant, stalker.State);

            string json = stalker.CaptureStateJson();
            StalkerPatrolLogic restored = new StalkerPatrolLogic("dt_stalker", SampleWaypoints());
            restored.RestoreStateJson(json);
            Assert.True(restored.IsPacified);
            Assert.Equal(StalkerState.Dormant, restored.State);
        }
    }
}
