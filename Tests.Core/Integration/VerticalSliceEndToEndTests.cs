using System;
using System.Collections.Generic;
using HorrorGame.Core;
using HorrorGame.Horror;
using HorrorGame.Interaction;
using HorrorGame.Inventory;
using HorrorGame.Player;
using HorrorGame.Puzzles;
using HorrorGame.Tests.Fakes;
using HorrorGame.UI;
using Xunit;

namespace HorrorGame.Tests.Integration
{
    public class VerticalSliceEndToEndTests
    {
        private sealed class VerticalSliceWorld : IDisposable
        {
            public EventBus Events { get; }
            public PlayerModeStateMachine Modes { get; }
            public SaveSystem Save { get; }
            public HUDStateLogic Hud { get; }

            public PlayerLocomotionLogic Locomotion { get; }
            public PlayerPoseSaveable PlayerPose { get; }
            public FlashlightModel Flashlight { get; }
            public InventoryModel Inventory { get; }
            public BatteryReloadLogic BatteryReloader { get; }
            public NoteReadLogic NoteReader { get; }
            public InspectionLogic Inspection { get; }

            public PickupStateLogic BatteryPickup { get; }
            public PickupStateLogic SpareBatteryPickup { get; }
            public PickupStateLogic CorridorKeyPickup { get; }
            public PickupStateLogic Fuse1Pickup { get; }
            public PickupStateLogic Fuse2Pickup { get; }

            public DoorStateLogic BedroomPadlockDoor { get; }
            public DoorStateLogic HallwayKeyDoor { get; }

            public PadlockLogic BedroomPadlock { get; }
            public FuseBoxLogic HallwayFuseBox { get; }

            public FlickerLogic HallwayLight { get; }
            public ScareSequenceLogic HallwayScare { get; }
            public GhostEventStateMachine HallwayGhost { get; }

            public VerticalSliceWorld(ISaveStorage storage)
            {
                Events = new EventBus();
                Modes = new PlayerModeStateMachine(Events);
                Save = new SaveSystem(storage, Events);
                Hud = new HUDStateLogic(Events);

                Locomotion = new PlayerLocomotionLogic(new PlayerLocomotionConfig
                {
                    MouseSensitivity = 1f,
                    CrouchTransitionSpeed = 20f
                }, Events);
                PlayerPose = new PlayerPoseSaveable(Locomotion, "player_pose");
                Flashlight = new FlashlightModel(initialBatteryPercent: 25f, drainPerSecond: 2f, eventBus: Events, uniqueId: "player_flashlight");
                Inventory = new InventoryModel(Events, "player_inventory");
                BatteryReloader = new BatteryReloadLogic(Inventory, Flashlight, Events);
                NoteReader = new NoteReadLogic(Modes, Inventory, Events);
                Inspection = new InspectionLogic(Modes, Events);

                BatteryPickup = new PickupStateLogic("pickup_battery_01", "battery", "Pin Con Ó", 1, Events);
                SpareBatteryPickup = new PickupStateLogic("pickup_battery_02", "battery", "Pin Con Ó", 1, Events);
                CorridorKeyPickup = new PickupStateLogic("pickup_key_hall", "key_hall", "Chìa khóa hành lang", 1, Events);
                Fuse1Pickup = new PickupStateLogic("pickup_fuse_01", "fuse", "Cầu chì sứ", 1, Events);
                Fuse2Pickup = new PickupStateLogic("pickup_fuse_02", "fuse", "Cầu chì sứ", 1, Events);

                BedroomPadlockDoor = new DoorStateLogic(
                    "door_bedroom",
                    isLocked: true,
                    lockedByPuzzle: true,
                    eventBus: Events);

                HallwayKeyDoor = new DoorStateLogic(
                    "door_hallway",
                    isLocked: true,
                    requiredKeyId: "key_hall",
                    requiredKeyDisplayName: "Chìa khóa hành lang",
                    consumeKeyOnUse: true,
                    eventBus: Events);

                HallwayLight = new FlickerLogic("light_hallway_01", startsPowered: false);
                HallwayGhost = new GhostEventStateMachine(
                    "ghost_hallway_01",
                    GhostScenarioType.PeekAndVanish,
                    appearDuration: 0.1f,
                    activeDuration: 10f,
                    vanishDuration: 0.1f,
                    lookDetectTime: 0.35f,
                    triggerOnce: true);

                HallwayScare = new ScareSequenceLogic(
                    "scare_hallway_01",
                    stepDelays: new[] { 0f, 0.5f, 0.5f },
                    triggerOnce: true);

                BedroomPadlock = new PadlockLogic(
                    "padlock_bedroom",
                    targetCode: "1994",
                    eventBus: Events,
                    onSolvedLocal: () => BedroomPadlockDoor.Unlock());

                HallwayFuseBox = new FuseBoxLogic(
                    "fusebox_hallway",
                    requiredItemIds: new[] { "fuse", "fuse" },
                    eventBus: Events,
                    onSolvedLocal: () =>
                    {
                        HallwayLight.SetPowerState(true);
                        HallwayScare.TryTrigger();
                    });

                Save.Register(PlayerPose);
                Save.Register(Flashlight);
                Save.Register(Inventory);
                Save.Register(BatteryPickup);
                Save.Register(SpareBatteryPickup);
                Save.Register(CorridorKeyPickup);
                Save.Register(Fuse1Pickup);
                Save.Register(Fuse2Pickup);
                Save.Register(BedroomPadlockDoor);
                Save.Register(HallwayKeyDoor);
                Save.Register(BedroomPadlock);
                Save.Register(HallwayFuseBox);
                Save.Register(HallwayLight);
                Save.Register(HallwayScare);
                Save.Register(HallwayGhost);
            }

            public void ExecuteHallwayScareStep(int stepIndex)
            {
                switch (stepIndex)
                {
                    case 0:
                        BedroomPadlockDoor.SlamShut();
                        break;
                    case 1:
                        HallwayLight.SetPowerState(false);
                        break;
                    case 2:
                        HallwayGhost.TryTrigger();
                        break;
                }
            }

            public void Dispose()
            {
                Hud.Dispose();
                Save.Dispose();
            }
        }

        [Fact]
        public void FullVerticalSlicePlaythrough_AutoSavesAndRestoresAllSystemsWithoutSoftLockOrScareReplay()
        {
            var storage = new InMemorySaveStorage();
            var saveEvents = new List<SaveCompletedEvent>();

            // === SESSION 1: Complete Vertical Slice loop ===
            using (var world1 = new VerticalSliceWorld(storage))
            {
                world1.Events.Subscribe<SaveCompletedEvent>(e => saveEvents.Add(e));
                var input = new FakePlayerInput();

                // 1. Player turns on flashlight (drains to 15% -> low battery warning), picks up 2 batteries & uses 1 (+50% -> 65%).
                Assert.True(world1.Flashlight.TryToggle(world1.Modes.CurrentMode));
                world1.Flashlight.Tick(5.0f, world1.Modes.CurrentMode); // 25 - 10 = 15%
                Assert.True(world1.Hud.IsBatteryWarningActive);

                Assert.True(world1.BatteryPickup.TryCollect(world1.Inventory));
                Assert.True(world1.SpareBatteryPickup.TryCollect(world1.Inventory));
                Assert.Equal(BatteryReloadResult.Recharged, world1.BatteryReloader.TryReload(world1.Modes.CurrentMode));
                Assert.Equal(65f, world1.Flashlight.BatteryPercent, 3);
                Assert.Equal(1, world1.Inventory.GetItemCount("battery"));
                Assert.False(world1.Hud.IsBatteryWarningActive);

                // 2. Player reads diary Note -> enters ReadingNote, archives copy in CollectedNotes, exits to Exploring.
                Assert.True(world1.NoteReader.TryOpenNote("note_diary_1994", "Nhật ký 1994", "Mật mã khắc dưới đáy bức tượng."));
                Assert.Equal(PlayerMode.ReadingNote, world1.Modes.CurrentMode);
                Assert.False(world1.Hud.IsGameplayHudVisible);
                Assert.True(world1.NoteReader.TryCloseNote());
                Assert.Equal(PlayerMode.Exploring, world1.Modes.CurrentMode);
                Assert.True(world1.Inventory.HasCollectedNote("note_diary_1994"));

                // 3. Player inspects 3D Inspectable statue to find code "1994".
                Assert.True(world1.Inspection.TryBeginInspection("Tượng gỗ cũ", "Khắc số 1994"));
                world1.Inspection.ApplyRotationDelta(180f, 45f);
                world1.Inspection.ApplyZoomDelta(1f);
                Assert.True(world1.Inspection.TryEndInspection());
                Assert.Equal(PlayerMode.Exploring, world1.Modes.CurrentMode);

                // 4. Player solves 4-digit Padlock ("1994") -> unlocks BedroomPadlockDoor + triggers auto-save #1.
                Assert.True(world1.Modes.TrySetMode(PlayerMode.SolvingPuzzle));
                world1.BedroomPadlock.RotateWheel(0, 1);
                world1.BedroomPadlock.RotateWheel(1, 9);
                world1.BedroomPadlock.RotateWheel(2, 9);
                Assert.Equal(PadlockRotateResult.Solved, world1.BedroomPadlock.RotateWheel(3, 4));
                Assert.True(world1.Modes.ReturnToPreviousMode());

                Assert.False(world1.BedroomPadlockDoor.IsLocked);
                Assert.Single(saveEvents);
                Assert.True(saveEvents[0].Success);

                // Open bedroom door, pick up corridor key & unlock hallway door.
                Assert.Equal(DoorInteractionOutcome.Opened, world1.BedroomPadlockDoor.TryInteract(world1.Inventory));
                Assert.True(world1.CorridorKeyPickup.TryCollect(world1.Inventory));
                Assert.Equal(DoorInteractionOutcome.UnlockedAndOpened, world1.HallwayKeyDoor.TryInteract(world1.Inventory));
                Assert.False(world1.Inventory.HasItem("key_hall"));

                // 5. Pick up 2 fuses & solve FuseBox -> powers hallway light, starts ScareTrigger & triggers auto-save #2.
                Assert.True(world1.Fuse1Pickup.TryCollect(world1.Inventory));
                Assert.True(world1.Fuse2Pickup.TryCollect(world1.Inventory));
                Assert.Equal(FuseBoxInteractOutcome.Solved, world1.HallwayFuseBox.TryInteract(world1.Inventory));
                Assert.Equal(2, saveEvents.Count);
                Assert.True(world1.HallwayLight.IsPowered);
                Assert.True(world1.HallwayScare.IsRunning);

                // 6. Advance ScareTrigger timeline: step 0 slams bedroom door, step 1 cuts hallway light, step 2 spawns GhostEvent.
                world1.HallwayScare.Tick(0f, world1.ExecuteHallwayScareStep);
                Assert.False(world1.BedroomPadlockDoor.IsOpen);

                world1.HallwayScare.Tick(0.5f, world1.ExecuteHallwayScareStep);
                Assert.False(world1.HallwayLight.IsPowered);

                world1.HallwayScare.Tick(0.5f, world1.ExecuteHallwayScareStep);
                Assert.False(world1.HallwayScare.IsRunning);
                Assert.Equal(GhostEventState.Appearing, world1.HallwayGhost.CurrentState);

                // Player stares directly at PeekAndVanish ghost -> ghost vanishes & completes.
                world1.HallwayGhost.Tick(0.15f, isPlayerLookingAtGhost: false);
                Assert.Equal(GhostEventState.Active, world1.HallwayGhost.CurrentState);
                world1.HallwayGhost.Tick(0.4f, isPlayerLookingAtGhost: true);
                world1.HallwayGhost.Tick(0.15f, isPlayerLookingAtGhost: true);
                Assert.Equal(GhostEventState.Dormant, world1.HallwayGhost.CurrentState);
                Assert.True(world1.HallwayGhost.HasCompleted);

                // Turn hallway light back on, move player to hallway pose, pause & manually Save.
                world1.HallwayLight.SetPowerState(true);
                input.LookX = 90f;
                input.LookY = -10f;
                input.CrouchPressedThisFrame = true;
                world1.Locomotion.Tick(input, 0.5f, world1.Modes.CurrentMode, isCeilingBlocked: false);
                world1.PlayerPose.SetPosition(8.5f, 0f, -14.25f);

                Assert.True(world1.Modes.TogglePause());
                Assert.Equal(PlayerMode.Paused, world1.Modes.CurrentMode);
                Assert.True(world1.Save.Save());
                Assert.Equal(3, saveEvents.Count);
            }

            // === SESSION 2: Fresh world -> Load -> Verify complete fidelity, zero soft-lock, zero scare replay ===
            using (var world2 = new VerticalSliceWorld(storage))
            {
                Assert.True(world2.Save.Load());

                // Player pose & flashlight restored
                Assert.Equal(8.5f, world2.PlayerPose.PosX, 3);
                Assert.Equal(0f, world2.PlayerPose.PosY, 3);
                Assert.Equal(-14.25f, world2.PlayerPose.PosZ, 3);
                Assert.Equal(90f, world2.Locomotion.Yaw, 3);
                Assert.Equal(10f, world2.Locomotion.Pitch, 3);
                Assert.True(world2.Locomotion.IsCrouching);
                Assert.Equal(65f, world2.Flashlight.BatteryPercent, 3);
                Assert.True(world2.Flashlight.IsOn);

                // Pickups stay collected; remaining Inventory items & CollectedNotes restored cleanly
                Assert.True(world2.BatteryPickup.IsCollected);
                Assert.True(world2.SpareBatteryPickup.IsCollected);
                Assert.True(world2.CorridorKeyPickup.IsCollected);
                Assert.True(world2.Fuse1Pickup.IsCollected);
                Assert.True(world2.Fuse2Pickup.IsCollected);
                Assert.Equal(new[] { "battery" }, world2.Inventory.GetOwnedItemIds());
                Assert.Equal(1, world2.Inventory.GetItemCount("battery"));
                Assert.Equal(new[] { "note_diary_1994" }, world2.Inventory.CollectedNoteIds);

                // Doors & Puzzles remain unlocked/solved (no soft-lock!)
                Assert.False(world2.BedroomPadlockDoor.IsLocked);
                Assert.False(world2.BedroomPadlockDoor.IsOpen);
                Assert.False(world2.HallwayKeyDoor.IsLocked);
                Assert.True(world2.HallwayKeyDoor.IsOpen);
                Assert.True(world2.BedroomPadlock.IsSolved);
                Assert.Equal("1994", world2.BedroomPadlock.GetCurrentCode());
                Assert.True(world2.HallwayFuseBox.IsSolved);
                Assert.Equal(2, world2.HallwayFuseBox.InstalledCount);

                // Hallway light powered; ScareTrigger & GhostEvent do not replay
                Assert.True(world2.HallwayLight.IsPowered);
                Assert.True(world2.HallwayScare.HasTriggered);
                Assert.False(world2.HallwayScare.TryTrigger());
                Assert.True(world2.HallwayGhost.HasCompleted);
                Assert.False(world2.HallwayGhost.TryTrigger());
            }
        }
    }
}
