using System;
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
    public sealed class StoryGameplayV3EndToEndTests
    {
        private static CoreVec3[] CreateWaypoints() => new[]
        {
            new CoreVec3(5f, 0f, 9.5f),
            new CoreVec3(-6.5f, 0f, 22.5f),
            new CoreVec3(15f, 0f, 9.5f)
        };

        [Fact]
        public void Scenario1_FullPlaythrough_AchievesSecretEnding()
        {
            EventBus events = new EventBus();
            InventoryModel inventory = new InventoryModel(events);
            using ObjectiveTrackerLogic objectives = new ObjectiveTrackerLogic(events);
            using CaseBoardLogic caseBoard = new CaseBoardLogic(events);
            PlayerModeStateMachine modeMachine = new PlayerModeStateMachine(events);
            BreathModel breath = new BreathModel(events);

            // 1. Rotary Phone Call #1
            RotaryPhoneLogic phone = new RotaryPhoneLogic("dt_phone_z1b", new[]
            {
                new RotaryCallDefinition(0, new[]
                {
                    new RotaryCallLine("Bà Tư", "Đừng mở Phòng 304 khi chưa đủ 3 Chứng Nhân...", 2.0f)
                })
            }, events);
            Assert.True(phone.TriggerCall(0));
            Assert.True(phone.Answer());
            phone.Tick(2.5f);
            Assert.Equal(RotaryPhoneState.Idle, phone.State);

            // 2. Cut Red Thread Barrier -> Activate Stalker Patrol
            StalkerPatrolLogic stalker = new StalkerPatrolLogic("dt_stalker_ongbay", CreateWaypoints(), events);
            stalker.ActivatePatrol();
            Assert.Equal(StalkerState.Patrol, stalker.State);

            // 3. Hide in wardrobe & hold breath while Stalker passes
            HidingSpotLogic hidingSpot = new HidingSpotLogic("dt_hide_z1a", events);
            Assert.True(modeMachine.TrySetMode(PlayerMode.Hiding));
            Assert.True(hidingSpot.TryEnter());
            breath.Tick(1.0f, isHiding: true, holdBreathHeld: true);
            Assert.True(breath.IsHoldingBreath);
            Assert.False(breath.IsGasping);

            StalkerSensorInput safeSensor = new StalkerSensorInput
            {
                PlayerPosition = new CoreVec3(5f, 0f, 9.5f),
                PlayerHiding = true,
                PlayerFlashlightOn = false,
                PlayerGasping = breath.IsGasping,
                HasLineOfSight = true,
                NearestSafeLampDistance = 99f
            };
            stalker.Tick(0.2f, in safeSensor);
            Assert.Equal(StalkerState.Patrol, stalker.State);
            Assert.True(hidingSpot.TryExit());
            Assert.True(modeMachine.TrySetMode(PlayerMode.Exploring));

            // 4. Light Safe Oil Lamp with matches -> Repels Stalker
            inventory.AddItem("item_matches", 1);
            SafeOilLampLogic lamp = new SafeOilLampLogic("dt_oil_lamp_z2", "item_matches", events);
            Assert.True(lamp.TryLight(inventory));

            StalkerSensorInput lampSensor = new StalkerSensorInput
            {
                PlayerPosition = new CoreVec3(5f, 0f, 9.5f),
                HasLineOfSight = false,
                NearestSafeLampDistance = 2.0f,
                SafeLampRadius = 4.2f
            };
            stalker.Tick(0.2f, in lampSensor);
            Assert.Equal(StalkerState.Cooldown, stalker.State);

            // 5. Collect all 3 Witnesses + Guard Post items + Solve Room 301 Clock (02:15)
            inventory.AddItem("item_witness_1", 1);
            inventory.AddItem("item_witness_2", 1);
            inventory.AddItem("item_pond_box", 1);
            inventory.AddItem("item_room301_key", 1);
            inventory.AddItem("item_paper_lantern", 1);

            ClockPuzzleLogic clock = new ClockPuzzleLogic("dt_clock_z2b", 2, 15, 12, 0, events);
            clock.AdjustHour(2);
            clock.AdjustMinute(3);
            Assert.True(clock.IsSolved);
            inventory.AddItem("item_ut_doll", 1);

            // 6. Solve Room 304 Altar -> Final Chase -> Release Lantern -> Pacify Stalker -> FuseBox -> SecretEnding
            events.Publish(new PuzzleSolvedEvent("dt_altar_ritual"));
            stalker.TriggerFinalChase();
            Assert.True(stalker.IsFinalChase);

            LanternReleaseLogic lantern = new LanternReleaseLogic("dt_lantern_z4a", events);
            Assert.Equal(LanternReleaseOutcome.Released, lantern.TryRelease(inventory));
            stalker.Pacify();
            Assert.True(stalker.IsPacified);
            Assert.Equal(StalkerState.Dormant, stalker.State);

            events.Publish(new PuzzleSolvedEvent("dt_fuse_box"));
            Assert.Contains("Kết thúc Ẩn", objectives.CurrentObjective);
            Assert.Equal(3, objectives.WitnessCount);

            EndingResult ending = EndingEvaluationLogic.Evaluate(inventory, lantern.IsReleased);
            Assert.Equal(EndingType.SecretEnding, ending.Type);
            Assert.Contains("BẾN SEN ĐÓN EM VỀ", ending.Title);
            Assert.True(caseBoard.BuildEntries().Count >= 7);
        }

        [Fact]
        public void Scenario2_TrueEndingVsNormalEnding_BranchesCorrectly()
        {
            InventoryModel partial = new InventoryModel();
            partial.AddItem("item_witness_1", 1);
            partial.AddItem("item_pond_box", 1);
            EndingResult normal = EndingEvaluationLogic.Evaluate(partial, isLanternReleased: false);
            Assert.Equal(EndingType.NormalEnding, normal.Type);

            InventoryModel full = new InventoryModel();
            full.AddItem("item_witness_1", 1);
            full.AddItem("item_witness_2", 1);
            full.AddItem("item_pond_box", 1);
            EndingResult trueEnd = EndingEvaluationLogic.Evaluate(full, isLanternReleased: false);
            Assert.Equal(EndingType.TrueEnding, trueEnd.Type);
        }

        [Fact]
        public void Scenario3_MidRunSaveAndLoad_PreventsSoftLockAndRestoresAllV3States()
        {
            EventBus events1 = new EventBus();
            InMemorySaveStorage storage = new InMemorySaveStorage();
            using SaveSystem saveSys1 = new SaveSystem(storage, events1);
            PlayerModeStateMachine mode1 = new PlayerModeStateMachine(events1);

            RotaryPhoneLogic phone1 = new RotaryPhoneLogic("dt_phone_z1b", new[]
            {
                new RotaryCallDefinition(0, new[] { new RotaryCallLine("Bà Tư", "Alo...", 2f) })
            }, events1);
            phone1.TriggerCall(0);
            phone1.Answer();

            ClockPuzzleLogic clock1 = new ClockPuzzleLogic("dt_clock_z2b", 2, 15, 12, 0, events1);
            clock1.AdjustHour(2); // Partial: 02:00

            StalkerPatrolLogic stalker1 = new StalkerPatrolLogic("dt_stalker_ongbay", CreateWaypoints(), events1);
            stalker1.ActivatePatrol();
            StalkerSensorInput chaseSensor = new StalkerSensorInput
            {
                PlayerPosition = new CoreVec3(5f, 0f, 12f),
                PlayerFlashlightOn = true,
                HasLineOfSight = true,
                NearestSafeLampDistance = 99f
            };
            stalker1.Tick(0.2f, in chaseSensor);
            Assert.Equal(StalkerState.Chase, stalker1.State);

            // Enter Hiding right before saving
            Assert.True(mode1.TrySetMode(PlayerMode.Hiding));

            saveSys1.Register(phone1);
            saveSys1.Register(clock1);
            saveSys1.Register(stalker1);
            Assert.True(saveSys1.Save("slot1"));

            // Simulate fresh load
            EventBus events2 = new EventBus();
            using SaveSystem saveSys2 = new SaveSystem(storage, events2);
            PlayerModeStateMachine mode2 = new PlayerModeStateMachine(events2);
            mode2.TrySetMode(PlayerMode.Hiding);

            RotaryPhoneLogic phone2 = new RotaryPhoneLogic("dt_phone_z1b", new[]
            {
                new RotaryCallDefinition(0, new[] { new RotaryCallLine("Bà Tư", "Alo...", 2f) })
            }, events2);
            ClockPuzzleLogic clock2 = new ClockPuzzleLogic("dt_clock_z2b", 2, 15, 12, 0, events2);
            StalkerPatrolLogic stalker2 = new StalkerPatrolLogic("dt_stalker_ongbay", CreateWaypoints(), events2);

            saveSys2.Register(phone2);
            saveSys2.Register(clock2);
            saveSys2.Register(stalker2);
            Assert.True(saveSys2.Load("slot1"));
            mode2.ResetToExploring();

            // Verify zero soft-lock: Exploring mode, heard call won't repeat, partial clock 02:00 preserved, Stalker active in Patrol
            Assert.Equal(PlayerMode.Exploring, mode2.CurrentMode);
            Assert.False(phone2.TriggerCall(0));
            Assert.Equal("02:00", clock2.GetFormattedTime());
            Assert.False(clock2.IsSolved);
            clock2.AdjustMinute(3);
            Assert.True(clock2.IsSolved);
            Assert.True(stalker2.IsActivated);
            Assert.Equal(StalkerState.Patrol, stalker2.State);
        }
    }
}
