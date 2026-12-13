using System.Collections.Generic;
using HorrorGame.Core;
using HorrorGame.Interaction;
using HorrorGame.Tests.Fakes;
using Xunit;

namespace HorrorGame.Tests.Puzzles
{
    public class PuzzleAutoSaveTests
    {
        [Fact]
        public void PublishingPuzzleSolvedEvent_AutomaticallySavesWorldState()
        {
            var storage = new InMemorySaveStorage();
            var bus = new EventBus();
            var saveEvents = new List<SaveCompletedEvent>();
            bus.Subscribe<SaveCompletedEvent>(e => saveEvents.Add(e));

            using (var saveSystem1 = new SaveSystem(storage, bus))
            {
                var door1 = new DoorStateLogic("door_padlock", isLocked: true, lockedByPuzzle: true);
                saveSystem1.Register(door1);

                // Simulate Puzzle solving sequence: unlock linked door first, then publish PuzzleSolvedEvent.
                door1.Unlock();
                bus.Publish(new PuzzleSolvedEvent("padlock_bedroom"));

                Assert.True(storage.Exists(SaveSystem.DefaultSlot));
                Assert.Single(saveEvents);
                Assert.True(saveEvents[0].Success);
            }

            // Load on a fresh world -> door must already be unlocked from the auto-save.
            using (var saveSystem2 = new SaveSystem(storage, bus))
            {
                var door2 = new DoorStateLogic("door_padlock", isLocked: true, lockedByPuzzle: true);
                saveSystem2.Register(door2);

                Assert.True(saveSystem2.Load());
                Assert.False(door2.IsLocked);
                Assert.False(door2.LockedByPuzzle);
            }
        }
    }
}
