using System.Collections.Generic;
using HorrorGame.Core;
using HorrorGame.Player;
using HorrorGame.Tests.Fakes;
using Xunit;

namespace HorrorGame.Tests.Player
{
    public class StaminaAndLocomotionTests
    {
        [Fact]
        public void Stamina_DrainsWhileSprintingAndWaitsOneSecondBeforeRegenerating()
        {
            var bus = new EventBus();
            var staminaEvents = new List<StaminaChangedEvent>();
            bus.Subscribe<StaminaChangedEvent>(e => staminaEvents.Add(e));

            var stamina = new StaminaModel(
                maxStamina: 100f,
                drainPerSecond: 25f,
                regenPerSecond: 20f,
                regenDelaySeconds: 1.0f,
                exhaustedRecoveryNormalized: 0.2f,
                eventBus: bus);

            stamina.Tick(deltaTime: 2.0f, wantsToSprint: true);
            Assert.Equal(50f, stamina.CurrentStamina, 3);
            Assert.True(stamina.IsSprinting);
            Assert.Single(staminaEvents);
            Assert.Equal(0.5f, staminaEvents[0].Normalized, 3);

            // Within the 1.0s delay, stamina should not regenerate yet and no duplicate event fires.
            stamina.Tick(deltaTime: 0.9f, wantsToSprint: false);
            Assert.Equal(50f, stamina.CurrentStamina, 3);
            Assert.Single(staminaEvents);

            // Crossing the 1.0s delay starts regeneration with remaining time (0.1s wait + 0.5s regen = +10).
            stamina.Tick(deltaTime: 0.6f, wantsToSprint: false);
            Assert.Equal(60f, stamina.CurrentStamina, 3);
            Assert.Equal(2, staminaEvents.Count);
            Assert.Equal(0.6f, staminaEvents[1].Normalized, 3);
        }

        [Fact]
        public void Stamina_ExhaustedBlocksSprintingUntilRecoveredToTwentyPercent()
        {
            var bus = new EventBus();
            var events = new List<StaminaChangedEvent>();
            bus.Subscribe<StaminaChangedEvent>(e => events.Add(e));

            var stamina = new StaminaModel(
                maxStamina: 100f,
                drainPerSecond: 50f,
                regenPerSecond: 20f,
                regenDelaySeconds: 1.0f,
                exhaustedRecoveryNormalized: 0.2f,
                eventBus: bus);

            // Drain completely to trigger exhausted state.
            stamina.Tick(deltaTime: 2.0f, wantsToSprint: true);
            Assert.Equal(0f, stamina.CurrentStamina, 3);
            Assert.True(stamina.IsExhausted);
            Assert.False(stamina.IsSprinting);
            Assert.True(events[events.Count - 1].IsExhausted);

            // Even if player keeps holding Shift, exhausted prevents sprinting and allows recovery after delay.
            stamina.Tick(deltaTime: 1.0f, wantsToSprint: true); // delay finishes
            stamina.Tick(deltaTime: 0.5f, wantsToSprint: true); // recovers to 10% (< 20%)
            Assert.Equal(10f, stamina.CurrentStamina, 3);
            Assert.True(stamina.IsExhausted);
            Assert.False(stamina.IsSprinting);

            // Recover to 20% clears exhausted state.
            stamina.Tick(deltaTime: 0.5f, wantsToSprint: false);
            Assert.Equal(20f, stamina.CurrentStamina, 3);
            Assert.False(stamina.IsExhausted);
            Assert.False(events[events.Count - 1].IsExhausted);

            // Player can sprint again now.
            stamina.Tick(deltaTime: 0.2f, wantsToSprint: true);
            Assert.True(stamina.IsSprinting);
            Assert.Equal(10f, stamina.CurrentStamina, 3);
        }

        [Fact]
        public void Locomotion_CrouchToggleAndCeilingCheckBlocksStandingUpEvenMidStandTransition()
        {
            var config = new PlayerLocomotionConfig
            {
                WalkSpeed = 3.5f,
                SprintSpeed = 6.0f,
                CrouchSpeed = 1.8f,
                CrouchMode = CrouchInputMode.Toggle,
                StandingHeight = 1.8f,
                CrouchingHeight = 1.0f,
                StandingCameraY = 1.6f,
                CrouchingCameraY = 0.9f,
                CrouchTransitionSpeed = 2.0f
            };
            var logic = new PlayerLocomotionLogic(config);
            var input = new FakePlayerInput { CrouchPressedThisFrame = true };

            // Press Ctrl once -> fully crouched.
            var step1 = logic.Tick(input, 1.0f, PlayerMode.Exploring, isCeilingBlocked: false);
            Assert.True(step1.IsCrouching);
            Assert.Equal(config.CrouchingHeight, step1.CurrentHeight, 2);

            // Press Ctrl again while under a low ceiling -> must stay crouched.
            input.CrouchPressedThisFrame = true;
            var stepBlocked = logic.Tick(input, 0.5f, PlayerMode.Exploring, isCeilingBlocked: true);
            Assert.True(stepBlocked.IsCrouching);
            Assert.Equal(config.CrouchingHeight, stepBlocked.CurrentHeight, 2);

            // Begin standing up partially (0.1s -> height moves from 1.0 to 1.2 < 1.8).
            input.ClearFrameButtons();
            var midStand = logic.Tick(input, 0.1f, PlayerMode.Exploring, isCeilingBlocked: false);
            Assert.False(midStand.IsCrouching);
            Assert.Equal(1.2f, midStand.CurrentHeight, 2);

            // Walk back under a low obstacle mid-transition -> must re-engage crouch instead of clipping upward.
            var reblocked = logic.Tick(input, 0.2f, PlayerMode.Exploring, isCeilingBlocked: true);
            Assert.True(reblocked.IsCrouching);
            Assert.Equal(config.CrouchingHeight, reblocked.CurrentHeight, 2);

            // Ceiling clears -> player stands back up cleanly.
            var stepClear = logic.Tick(input, 1.0f, PlayerMode.Exploring, isCeilingBlocked: false);
            Assert.False(stepClear.IsCrouching);
            Assert.Equal(config.StandingHeight, stepClear.CurrentHeight, 2);
            Assert.Equal(config.StandingCameraY, stepClear.CurrentCameraY, 2);
        }

        [Fact]
        public void Locomotion_CrouchHoldModeCrouchesOnlyWhileHeldUnlessCeilingBlocked()
        {
            var config = new PlayerLocomotionConfig
            {
                CrouchMode = CrouchInputMode.Hold,
                CrouchTransitionSpeed = 20f
            };
            var logic = new PlayerLocomotionLogic(config);
            var input = new FakePlayerInput { CrouchHeld = true };

            var held = logic.Tick(input, 0.5f, PlayerMode.Exploring, isCeilingBlocked: false);
            Assert.True(held.IsCrouching);

            input.CrouchHeld = false;
            var blocked = logic.Tick(input, 0.5f, PlayerMode.Exploring, isCeilingBlocked: true);
            Assert.True(blocked.IsCrouching);

            var released = logic.Tick(input, 0.5f, PlayerMode.Exploring, isCeilingBlocked: false);
            Assert.False(released.IsCrouching);
        }

        [Fact]
        public void Locomotion_NormalizesDiagonalMovementClampsPitchAndFreezesOutsideExploring()
        {
            var config = new PlayerLocomotionConfig
            {
                WalkSpeed = 4.0f,
                MouseSensitivity = 1.0f,
                MinPitch = -80f,
                MaxPitch = 80f
            };
            var logic = new PlayerLocomotionLogic(config);
            var input = new FakePlayerInput
            {
                MoveX = 1f,
                MoveY = 1f,
                LookX = 45f,
                LookY = 200f
            };

            var exploringStep = logic.Tick(input, 0.1f, PlayerMode.Exploring, isCeilingBlocked: false);
            float planarSpeed = (float)System.Math.Sqrt(
                exploringStep.LocalMoveVelocityX * exploringStep.LocalMoveVelocityX +
                exploringStep.LocalMoveVelocityZ * exploringStep.LocalMoveVelocityZ);

            Assert.Equal(4.0f, planarSpeed, 3);
            Assert.Equal(45f, exploringStep.Yaw, 3);
            Assert.Equal(-80f, exploringStep.Pitch, 3);

            // Outside Exploring mode, movement stops and look rotation does not change.
            input.LookX = 30f;
            input.LookY = -30f;
            var pausedStep = logic.Tick(input, 0.1f, PlayerMode.ReadingNote, isCeilingBlocked: false);
            Assert.Equal(0f, pausedStep.LocalMoveVelocityX, 4);
            Assert.Equal(0f, pausedStep.LocalMoveVelocityZ, 4);
            Assert.Equal(45f, pausedStep.Yaw, 3);
            Assert.Equal(-80f, pausedStep.Pitch, 3);
        }
    }
}
