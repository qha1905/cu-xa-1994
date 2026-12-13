using System.Collections.Generic;
using HorrorGame.Core;
using HorrorGame.Inventory;
using HorrorGame.Puzzles;
using HorrorGame.Tests.Fakes;
using Xunit;

namespace HorrorGame.Tests.Puzzles
{
    public class FuseBoxLogicTests
    {
        [Fact]
        public void SharedFuseType_InstallsPartiallyReportsProgressAndSolvesWhenAllSlotsFilled()
        {
            var bus = new EventBus();
            var toasts = new List<ToastNotificationEvent>();
            var solvedEvents = new List<PuzzleSolvedEvent>();
            bus.Subscribe<ToastNotificationEvent>(e => toasts.Add(e));
            bus.Subscribe<PuzzleSolvedEvent>(e => solvedEvents.Add(e));

            var inventory = new InventoryModel(bus);
            var callOrder = new List<string>();
            bus.Subscribe<PuzzleSolvedEvent>(_ => callOrder.Add("autosave_event"));

            var fuseBox = new FuseBoxLogic(
                uniqueId: "fusebox_hallway",
                requiredItemIds: new[] { "fuse", "fuse", "fuse" },
                eventBus: bus,
                onSolvedLocal: () => callOrder.Add("local_unity_event"));

            // No fuses yet -> MissingFuse + helpful toast.
            Assert.Equal(FuseBoxInteractOutcome.MissingFuse, fuseBox.TryInteract(inventory));
            Assert.Equal(0, fuseBox.InstalledCount);
            Assert.Single(toasts);

            // Player finds 1 fuse -> installs 1/3.
            inventory.AddItem("fuse", 1);
            Assert.Equal(FuseBoxInteractOutcome.InstalledPartial, fuseBox.TryInteract(inventory));
            Assert.Equal(1, fuseBox.InstalledCount);
            Assert.Equal(0, inventory.GetItemCount("fuse"));
            Assert.False(fuseBox.IsSolved);
            Assert.Contains("1/3", toasts[toasts.Count - 1].Message);

            // Player brings 2 more fuses -> fills remaining 2 slots and solves!
            inventory.AddItem("fuse", 2);
            Assert.Equal(FuseBoxInteractOutcome.Solved, fuseBox.TryInteract(inventory));
            Assert.Equal(3, fuseBox.InstalledCount);
            Assert.True(fuseBox.IsSolved);
            Assert.Equal(0, inventory.GetItemCount("fuse"));
            Assert.Single(solvedEvents);
            Assert.Equal("fusebox_hallway", solvedEvents[0].PuzzleId);

            // Local reactions must fire before PuzzleSolvedEvent auto-save.
            Assert.Equal(new[] { "local_unity_event", "autosave_event" }, callOrder);

            // Already solved -> further interactions are ignored.
            Assert.Equal(FuseBoxInteractOutcome.AlreadySolved, fuseBox.TryInteract(inventory));
        }

        [Fact]
        public void DistinctFuseSlots_MatchesExactRequiredItemIdPerSlotAndPersistsPartialProgress()
        {
            var storage = new InMemorySaveStorage();
            var bus = new EventBus();
            var inv1 = new InventoryModel(bus);
            inv1.AddItem("fuse_30a", 1); // Matches slot 1 only, not slot 0 ("fuse_15a").

            var fuseBox1 = new FuseBoxLogic(
                uniqueId: "fusebox_distinct",
                requiredItemIds: new[] { "fuse_15a", "fuse_30a" },
                eventBus: bus);

            Assert.Equal(FuseBoxInteractOutcome.InstalledPartial, fuseBox1.TryInteract(inv1));
            Assert.False(fuseBox1.IsSlotFilled(0));
            Assert.True(fuseBox1.IsSlotFilled(1));
            Assert.Equal(1, fuseBox1.InstalledCount);

            // Save & Load mid-progress -> slot 1 remains filled!
            using (var save1 = new SaveSystem(storage, bus))
            {
                save1.Register(fuseBox1);
                save1.Register(inv1);
                Assert.True(save1.Save());
            }

            var fuseBox2 = new FuseBoxLogic(
                uniqueId: "fusebox_distinct",
                requiredItemIds: new[] { "fuse_15a", "fuse_30a" },
                eventBus: bus);
            var inv2 = new InventoryModel(bus);

            using (var save2 = new SaveSystem(storage, bus))
            {
                save2.Register(fuseBox2);
                save2.Register(inv2);
                Assert.True(save2.Load());

                Assert.False(fuseBox2.IsSlotFilled(0));
                Assert.True(fuseBox2.IsSlotFilled(1));
                Assert.False(fuseBox2.IsSolved);

                // Adding the missing fuse_15a completes the puzzle and triggers auto-save.
                inv2.AddItem("fuse_15a", 1);
                Assert.Equal(FuseBoxInteractOutcome.Solved, fuseBox2.TryInteract(inv2));
                Assert.True(fuseBox2.IsSolved);
                Assert.True(fuseBox2.IsSlotFilled(0));
                Assert.True(fuseBox2.IsSlotFilled(1));
            }
        }

        [Fact]
        public void RestoreStateJson_MarksSolvedWhenAllSlotsAreFilledToPreventSoftLock()
        {
            var fuseBox = new FuseBoxLogic("fusebox_corrupt", new[] { "fuse", "fuse" });
            fuseBox.RestoreStateJson("{\"isSolved\":false,\"filledSlots\":[0,1]}");

            Assert.True(fuseBox.IsSolved);
            Assert.Equal(2, fuseBox.InstalledCount);
            Assert.Equal(FuseBoxInteractOutcome.AlreadySolved, fuseBox.TryInteract(new InventoryModel()));
        }
    }
}
