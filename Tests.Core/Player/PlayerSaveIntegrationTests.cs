using HorrorGame.Core;
using HorrorGame.Player;
using HorrorGame.Tests.Fakes;
using Xunit;

namespace HorrorGame.Tests.Player
{
    public class PlayerSaveIntegrationTests
    {
        [Fact]
        public void SaveAndLoad_RestoresPlayerPositionLookOrientationCrouchAndFlashlightBattery()
        {
            var storage = new InMemorySaveStorage();
            var bus = new EventBus();
            var modeMachine = new PlayerModeStateMachine(bus);

            // Session 1: Player moves, turns, crouches, uses flashlight until 37.5% battery, then saves.
            var locomotion1 = new PlayerLocomotionLogic(new PlayerLocomotionConfig
            {
                MouseSensitivity = 1f,
                CrouchTransitionSpeed = 20f
            });
            var input = new FakePlayerInput
            {
                LookX = 125.5f,
                LookY = -18.25f,
                CrouchPressedThisFrame = true
            };
            locomotion1.Tick(input, 0.5f, modeMachine.CurrentMode, isCeilingBlocked: false);

            var playerPose1 = new PlayerPoseSaveable(locomotion1, "player_pose");
            playerPose1.SetPosition(12.4f, 1.05f, -7.8f);

            var flashlight1 = new FlashlightModel(initialBatteryPercent: 100f, drainPerSecond: 12.5f, eventBus: bus);
            flashlight1.TryToggle(modeMachine.CurrentMode);
            flashlight1.Tick(5.0f, modeMachine.CurrentMode); // 100 - 62.5 = 37.5%

            var saveSystem1 = new SaveSystem(storage, bus);
            saveSystem1.Register(playerPose1);
            saveSystem1.Register(flashlight1);
            Assert.True(saveSystem1.Save());

            // Session 2: Fresh world objects with default values -> Load from storage.
            var locomotion2 = new PlayerLocomotionLogic();
            var playerPose2 = new PlayerPoseSaveable(locomotion2, "player_pose");
            var flashlight2 = new FlashlightModel(initialBatteryPercent: 100f, drainPerSecond: 12.5f, eventBus: bus);

            var saveSystem2 = new SaveSystem(storage, bus);
            saveSystem2.Register(playerPose2);
            saveSystem2.Register(flashlight2);

            Assert.True(saveSystem2.Load());

            Assert.Equal(12.4f, playerPose2.PosX, 3);
            Assert.Equal(1.05f, playerPose2.PosY, 3);
            Assert.Equal(-7.8f, playerPose2.PosZ, 3);
            Assert.Equal(125.5f, locomotion2.Yaw, 3);
            Assert.Equal(18.25f, locomotion2.Pitch, 3);
            Assert.True(locomotion2.IsCrouching);

            Assert.Equal(37.5f, flashlight2.BatteryPercent, 3);
            Assert.True(flashlight2.IsOn);
        }
    }
}
