using HorrorGame.Core;
using HorrorGame.Interaction;
using HorrorGame.Inventory;
using HorrorGame.Puzzles;
using HorrorGame.Tests.Fakes;
using Xunit;

namespace HorrorGame.Tests.Puzzles
{
    public class Phase3PuzzleIntegrationTests
    {
        [Fact]
        public void SolvingPadlockAndFuseBox_TriggersAutoSaveWithLinkedDoorUnlockedAndNoSoftLockOnLoad()
        {
            var storage = new InMemorySaveStorage();
            var bus = new EventBus();

            // Session 1
            var save1 = new SaveSystem(storage, bus);
            var inv1 = new InventoryModel(bus);
            var door1 = new DoorStateLogic("door_bedroom_exit", isLocked: true, lockedByPuzzle: true, eventBus: bus);
            var padlock1 = new PadlockLogic(
                uniqueId: "padlock_bedroom",
                targetCode: "1994",
                eventBus: bus,
                onSolvedLocal: () => door1.Unlock());

            bool hallwayLightsPowered = false;
            var fuseBox1 = new FuseBoxLogic(
                uniqueId: "fusebox_hallway",
                requiredItemIds: new[] { "fuse", "fuse" },
                eventBus: bus,
                onSolvedLocal: () => hallwayLightsPowered = true);

            save1.Register(inv1);
            save1.Register(door1);
            save1.Register(padlock1);
            save1.Register(fuseBox1);

            // Solve padlock -> unlocks door -> auto-saves automatically without manual Save() call!
            padlock1.RotateWheel(0, 1);
            padlock1.RotateWheel(1, 9);
            padlock1.RotateWheel(2, 9);
            Assert.Equal(PadlockRotateResult.Solved, padlock1.RotateWheel(3, 4));
            Assert.False(door1.IsLocked);
            Assert.True(storage.Exists(SaveSystem.DefaultSlot));

            // Pick up 2 fuses and solve fuse box -> triggers lights + auto-saves again.
            inv1.AddItem("fuse", 2);
            Assert.Equal(FuseBoxInteractOutcome.Solved, fuseBox1.TryInteract(inv1));
            Assert.True(hallwayLightsPowered);

            save1.Dispose();

            // Session 2: Fresh scene -> Load solely from auto-save!
            var save2 = new SaveSystem(storage, bus);
            var inv2 = new InventoryModel(bus);
            var door2 = new DoorStateLogic("door_bedroom_exit", isLocked: true, lockedByPuzzle: true, eventBus: bus);
            var padlock2 = new PadlockLogic("padlock_bedroom", targetCode: "1994", eventBus: bus);
            var fuseBox2 = new FuseBoxLogic("fusebox_hallway", new[] { "fuse", "fuse" }, eventBus: bus);

            save2.Register(inv2);
            save2.Register(door2);
            save2.Register(padlock2);
            save2.Register(fuseBox2);

            Assert.True(save2.Load());

            Assert.True(padlock2.IsSolved);
            Assert.Equal("1994", padlock2.GetCurrentCode());
            Assert.False(door2.IsLocked);
            Assert.False(door2.LockedByPuzzle);
            Assert.True(fuseBox2.IsSolved);
            Assert.Equal(2, fuseBox2.InstalledCount);
            Assert.Equal(0, inv2.GetItemCount("fuse"));
            Assert.Equal(FuseBoxInteractOutcome.AlreadySolved, fuseBox2.TryInteract(inv2));
            Assert.Equal(PadlockRotateResult.AlreadySolved, padlock2.RotateWheel(0, 1));

            save2.Dispose();
        }
    }
}
