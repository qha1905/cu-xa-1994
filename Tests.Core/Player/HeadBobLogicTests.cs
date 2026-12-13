using System;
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
                    actualPlanarSpeed: 3.5f,
                    referenceSpeed: 3.5f,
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
                    actualPlanarSpeed: 6.0f,
                    referenceSpeed: 6.0f,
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
        public void HorizontalOffset_StaysContinuousAcrossFullStrideCyclesWithoutSnapping()
        {
            var bob = new HeadBobLogic();
            float previousX = 0f;
            bool hasPrevious = false;
            float maxFrameJump = 0f;

            for (int i = 0; i < 400; i++)
            {
                HeadBobStepResult step = bob.Tick(
                    deltaTime: 0.01f,
                    actualPlanarSpeed: 3.5f,
                    referenceSpeed: 3.5f,
                    isGrounded: true,
                    isSprinting: false,
                    isCrouching: false,
                    currentMode: PlayerMode.Exploring,
                    surface: FootstepSurface.Concrete);

                if (hasPrevious)
                {
                    float jump = Math.Abs(step.HorizontalOffset - previousX);
                    if (jump > maxFrameJump)
                    {
                        maxFrameJump = jump;
                    }
                }
                previousX = step.HorizontalOffset;
                hasPrevious = true;
            }

            // Smooth cosine sway at dt=0.01s should never jump across its amplitude (-0.025 to +0.025 = 0.05).
            Assert.True(maxFrameJump < 0.01f, "Expected smooth horizontal sway, observed jump: " + maxFrameJump);
        }

        [Fact]
        public void ZeroActualSpeedOrLeavingExploring_ResetsOffsetsAndNeverTriggersFootsteps()
        {
            var bob = new HeadBobLogic();

            HeadBobStepResult moving = default;
            for (int i = 0; i < 25; i++)
            {
                moving = bob.Tick(0.01f, 3.5f, 3.5f, true, false, false, PlayerMode.Exploring, FootstepSurface.Concrete);
            }
            Assert.True(Math.Abs(moving.VerticalOffset) > 0.001f);

            // Pressing against a wall (actualPlanarSpeed = 0) decays offsets to zero and fires no footsteps.
            int stepsWhileBlocked = 0;
            HeadBobStepResult blocked = default;
            for (int i = 0; i < 100; i++)
            {
                blocked = bob.Tick(0.02f, 0f, 3.5f, true, false, false, PlayerMode.Exploring, FootstepSurface.Concrete);
                if (blocked.StepTriggered)
                {
                    stepsWhileBlocked++;
                }
            }

            Assert.Equal(0, stepsWhileBlocked);
            Assert.Equal(0f, blocked.VerticalOffset, 3);
            Assert.Equal(0f, blocked.HorizontalOffset, 3);

            var paused = bob.Tick(0.5f, 6.0f, 6.0f, true, true, false, PlayerMode.ReadingNote, FootstepSurface.Metal);
            Assert.False(paused.StepTriggered);
        }
    }
}
