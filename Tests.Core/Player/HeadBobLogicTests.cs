using System.Collections.Generic;
using HorrorGame.Core;
using HorrorGame.Player;
using Xunit;

namespace HorrorGame.Tests.Player
{
    public class HeadBobLogicTests
    {
        [Fact]
        public void MovingOnGround_TriggersFootstepsWithMatchingSurfaceAndHigherCadenceWhenSprinting()
        {
            var bus = new EventBus();
            var walkEvents = new List<FootstepTriggeredEvent>();
            bus.Subscribe<FootstepTriggeredEvent>(e => walkEvents.Add(e));

            var walkBob = new HeadBobLogic(eventBus: bus);
            for (int i = 0; i < 200; i++)
            {
                walkBob.Tick(
                    deltaTime: 0.01f,
                    isMoving: true,
                    isGrounded: true,
                    isSprinting: false,
                    isCrouching: false,
                    currentMode: PlayerMode.Exploring,
                    surface: FootstepSurface.Wood);
            }

            Assert.True(walkEvents.Count >= 2);
            Assert.All(walkEvents, e => Assert.Equal(FootstepSurface.Wood, e.Surface));

            var sprintEvents = new List<FootstepTriggeredEvent>();
            var sprintBus = new EventBus();
            sprintBus.Subscribe<FootstepTriggeredEvent>(e => sprintEvents.Add(e));
            var sprintBob = new HeadBobLogic(eventBus: sprintBus);

            for (int i = 0; i < 200; i++)
            {
                sprintBob.Tick(
                    deltaTime: 0.01f,
                    isMoving: true,
                    isGrounded: true,
                    isSprinting: true,
                    isCrouching: false,
                    currentMode: PlayerMode.Exploring,
                    surface: FootstepSurface.Tile);
            }

            Assert.True(sprintEvents.Count > walkEvents.Count);
            Assert.All(sprintEvents, e => Assert.Equal(FootstepSurface.Tile, e.Surface));
        }

        [Fact]
        public void StoppingOrLeavingExploring_ResetsOffsetsSmoothlyAndNeverTriggersFootsteps()
        {
            var bob = new HeadBobLogic();

            // Build up some bob offset while moving.
            HeadBobStepResult moving = default;
            for (int i = 0; i < 25; i++)
            {
                moving = bob.Tick(0.01f, true, true, false, false, PlayerMode.Exploring, FootstepSurface.Concrete);
            }
            Assert.True(System.Math.Abs(moving.VerticalOffset) > 0.001f);

            // Stop moving -> offsets decay smoothly to zero and no footsteps fire.
            int stepsWhileIdle = 0;
            HeadBobStepResult idle = default;
            for (int i = 0; i < 100; i++)
            {
                idle = bob.Tick(0.02f, false, true, false, false, PlayerMode.Exploring, FootstepSurface.Concrete);
                if (idle.StepTriggered)
                {
                    stepsWhileIdle++;
                }
            }

            Assert.Equal(0, stepsWhileIdle);
            Assert.Equal(0f, idle.VerticalOffset, 3);
            Assert.Equal(0f, idle.HorizontalOffset, 3);

            // Moving input while ReadingNote should not trigger footsteps either.
            var paused = bob.Tick(0.5f, true, true, true, false, PlayerMode.ReadingNote, FootstepSurface.Metal);
            Assert.False(paused.StepTriggered);
        }
    }
}
