using System.Collections.Generic;
using HorrorGame.Core;
using HorrorGame.Interaction;
using Xunit;

namespace HorrorGame.Tests.Interaction
{
    public class InteractionTargetTrackerTests
    {
        [Fact]
        public void UpdateTarget_PublishesOnlyOnChangesAndClearsOutsideExploring()
        {
            var bus = new EventBus();
            var events = new List<InteractionPromptChangedEvent>();
            bus.Subscribe<InteractionPromptChangedEvent>(e => events.Add(e));

            var tracker = new InteractionTargetTracker(bus);

            // Initial empty update does not publish redundant clear.
            tracker.UpdateTarget(PlayerMode.Exploring, hasTarget: false, promptText: "");
            Assert.Empty(events);

            // Pointing at an Interactable publishes prompt once.
            tracker.UpdateTarget(PlayerMode.Exploring, hasTarget: true, promptText: "[E] Mở cửa");
            tracker.UpdateTarget(PlayerMode.Exploring, hasTarget: true, promptText: "[E] Mở cửa");
            Assert.Single(events);
            Assert.True(events[0].HasTarget);
            Assert.Equal("[E] Mở cửa", events[0].PromptText);

            // Prompt changes on same target (e.g. door opened -> "[E] Đóng cửa") publishes update.
            tracker.UpdateTarget(PlayerMode.Exploring, hasTarget: true, promptText: "[E] Đóng cửa");
            Assert.Equal(2, events.Count);
            Assert.Equal("[E] Đóng cửa", events[1].PromptText);

            // Leaving Exploring clears crosshair/prompt immediately.
            tracker.UpdateTarget(PlayerMode.ReadingNote, hasTarget: true, promptText: "[E] Đóng cửa");
            Assert.Equal(3, events.Count);
            Assert.False(events[2].HasTarget);
            Assert.Equal(string.Empty, events[2].PromptText);
        }
    }
}
