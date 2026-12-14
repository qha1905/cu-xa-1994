using HorrorGame.Core;
using HorrorGame.Horror;
using HorrorGame.Interaction;
using HorrorGame.Inventory;
using HorrorGame.Puzzles;
using HorrorGame.Tests.Fakes;
using Xunit;

namespace Tests.Core.Integration
{
    /// <summary>
    /// End-to-end 6-Zone Dong Thap 1994 progression & multi-checkpoint Save/Reset/Load verification:
    /// Zone 1 Padlock -> Zone 2 RadioTuner -> Zone 3 RedThreadBarrier -> Zone 4 Key -> Zone 5 AltarRitual + StatueShift
    /// -> Zone 6 FuseBox -> SlidingIronGate escape, proving zero soft-locks across save/load boundaries.
    /// </summary>
    public sealed class DongThapEndToEndTests
    {
        [Fact]
        public void FullSixZoneProgression_WithMidRunSaveAndReload_NeverSoftLocks()
        {
            var storage = new InMemorySaveStorage();
            var events = new EventBus();
            var save = new SaveSystem(storage, events);
            var inv = new InventoryModel(events);

            var bedroomDoor = new DoorStateLogic("z1_door_main", lockedByPuzzle: true, eventBus: events);
            var padlock = new PadlockLogic("z1_padlock", "1994", events, onSolvedLocal: bedroomDoor.Unlock);
            var radio = new RadioTunerLogic("z2_radio", startFrequency: 89f, targetFrequency: 94.5f, tolerance: 0.6f, lockHoldDuration: 1.0f, requiredCassetteItemId: "item_cassette", eventBus: events);
            var barrier = new RedThreadBarrierLogic("z3_red_thread", "item_scissors", "Kéo cắt", consumeToolOnUse: false, eventBus: events);
            var statueShift = new StatueShiftLogic("z3_puppet_shift", poseCount: 3, shiftCooldownSeconds: 0.5f);
            var altarDoor = new DoorStateLogic("z5_door_altar", isLocked: true, requiredKeyId: "item_altar_key", requiredKeyDisplayName: "Chìa khóa gian thờ", eventBus: events);
            var altarRitual = new AltarRitualLogic(
                "z5_altar_ritual",
                requiredOfferingIds: new[] { "item_incense", "item_water_cup", "item_talisman" },
                puppetTargetSteps: new[] { 2, 5, 0, 6 },
                puppetInitialSteps: new[] { 0, 2, 5, 3 },
                eventBus: events);
            var exitGate = new SlidingIronGateLogic("z6_exit_gate", lockedByPuzzle: true, eventBus: events);
            var fuseBox = new FuseBoxLogic("z6_fusebox", new[] { "item_fuse", "item_fuse" }, events, onSolvedLocal: exitGate.Unlock);

            save.Register(inv);
            save.Register(bedroomDoor);
            save.Register(padlock);
            save.Register(radio);
            save.Register(barrier);
            save.Register(statueShift);
            save.Register(altarDoor);
            save.Register(altarRitual);
            save.Register(exitGate);
            save.Register(fuseBox);

            // Zone 1: Solve 1994 padlock -> auto-save & unlock main door
            padlock.RotateWheel(0, 1);
            padlock.RotateWheel(1, 9);
            padlock.RotateWheel(2, 9);
            padlock.RotateWheel(3, 4);
            Assert.True(padlock.IsSolved);
            Assert.Equal(DoorInteractionOutcome.Opened, bedroomDoor.TryInteract(inv));

            // Zone 2: Find cassette, solve radio tuner
            inv.AddItem("item_cassette", 1);
            Assert.Equal(RadioInteractOutcome.CassetteInsertedAndOpened, radio.TryOpen(inv));
            radio.AdjustFrequency(5.5f);
            Assert.True(radio.Tick(1.1f));
            Assert.True(radio.IsSolved);

            // Zone 3: Pick up scissors in kitchen, cut red threads, trigger puppet shift behind player
            inv.AddItem("item_scissors", 1);
            Assert.Equal(BarrierClearOutcome.Cleared, barrier.TryClear(inv));
            statueShift.Tick(0.1f, isPlayerLooking: true, isPlayerInRange: true);
            Assert.True(statueShift.Tick(0.1f, isPlayerLooking: false, isPlayerInRange: true).JustShifted);

            // Zone 4: Pick up altar key & offerings by canal dock, unlock Zone 5 door
            inv.AddItem("item_altar_key", 1);
            inv.AddItem("item_incense", 1);
            inv.AddItem("item_water_cup", 1);
            Assert.Equal(DoorInteractionOutcome.UnlockedAndOpened, altarDoor.TryInteract(inv));

            // Mid-run manual SAVE before finishing Zone 5 & 6!
            Assert.True(save.Save());

            // Simulate fresh game restart & LOAD
            var events2 = new EventBus();
            var save2 = new SaveSystem(storage, events2);
            var inv2 = new InventoryModel(events2);
            var bedroomDoor2 = new DoorStateLogic("z1_door_main", lockedByPuzzle: true, eventBus: events2);
            var padlock2 = new PadlockLogic("z1_padlock", "1994", events2, onSolvedLocal: bedroomDoor2.Unlock);
            var radio2 = new RadioTunerLogic("z2_radio", startFrequency: 89f, targetFrequency: 94.5f, requiredCassetteItemId: "item_cassette", eventBus: events2);
            var barrier2 = new RedThreadBarrierLogic("z3_red_thread", "item_scissors", "Kéo cắt", consumeToolOnUse: false, eventBus: events2);
            var statueShift2 = new StatueShiftLogic("z3_puppet_shift", poseCount: 3, shiftCooldownSeconds: 0.5f);
            var altarDoor2 = new DoorStateLogic("z5_door_altar", isLocked: true, requiredKeyId: "item_altar_key", eventBus: events2);
            var altarRitual2 = new AltarRitualLogic(
                "z5_altar_ritual",
                requiredOfferingIds: new[] { "item_incense", "item_water_cup", "item_talisman" },
                puppetTargetSteps: new[] { 2, 5, 0, 6 },
                puppetInitialSteps: new[] { 0, 2, 5, 3 },
                eventBus: events2);
            var exitGate2 = new SlidingIronGateLogic("z6_exit_gate", lockedByPuzzle: true, eventBus: events2);
            var fuseBox2 = new FuseBoxLogic("z6_fusebox", new[] { "item_fuse", "item_fuse" }, events2, onSolvedLocal: exitGate2.Unlock);

            save2.Register(inv2);
            save2.Register(bedroomDoor2);
            save2.Register(padlock2);
            save2.Register(radio2);
            save2.Register(barrier2);
            save2.Register(statueShift2);
            save2.Register(altarDoor2);
            save2.Register(altarRitual2);
            save2.Register(exitGate2);
            save2.Register(fuseBox2);

            Assert.True(save2.Load());
            Assert.True(padlock2.IsSolved);
            Assert.True(radio2.IsSolved);
            Assert.True(barrier2.IsCleared);
            Assert.Equal(1, statueShift2.CurrentPoseIndex);
            Assert.False(altarDoor2.IsLocked);
            Assert.Equal(1, inv2.GetItemCount("item_incense"));
            Assert.Equal(1, inv2.GetItemCount("item_water_cup"));

            // Finish Zone 5 Altar Ritual (place offerings + align 4 puppets in 8 directions: 0->2, 2->5, 5->0, 3->6)
            inv2.AddItem("item_talisman", 1);
            Assert.Equal(OfferingInstallOutcome.AllOfferingsPlaced, altarRitual2.TryPlaceOfferings(inv2));
            altarRitual2.RotatePuppet(0, 2);
            altarRitual2.RotatePuppet(1, 3);
            altarRitual2.RotatePuppet(2, 3);
            Assert.True(altarRitual2.RotatePuppet(3, 3));
            Assert.True(altarRitual2.IsSolved);

            // Finish Zone 6 FuseBox -> unlock & slide open exit iron gate!
            inv2.AddItem("item_fuse", 2);
            Assert.Equal(FuseBoxInteractOutcome.Solved, fuseBox2.TryInteract(inv2));
            Assert.Equal(SlidingGateOutcome.Opened, exitGate2.TryInteract(inv2));
            Assert.True(exitGate2.IsOpen);
        }
    }
}
