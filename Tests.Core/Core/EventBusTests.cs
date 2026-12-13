using System;
using System.Collections.Generic;
using HorrorGame.Core;
using Xunit;

namespace HorrorGame.Tests.Core
{
    public class EventBusTests
    {
        private readonly struct SampleEvent
        {
            public readonly int Value;

            public SampleEvent(int value)
            {
                Value = value;
            }
        }

        private readonly struct OtherEvent
        {
            public readonly string Message;

            public OtherEvent(string message)
            {
                Message = message;
            }
        }

        [Fact]
        public void Publish_DeliversTypedEventToSubscribersOnly()
        {
            var bus = new EventBus();
            var receivedSamples = new List<int>();
            var receivedOthers = new List<string>();

            bus.Subscribe<SampleEvent>(e => receivedSamples.Add(e.Value));
            bus.Subscribe<OtherEvent>(e => receivedOthers.Add(e.Message));

            bus.Publish(new SampleEvent(42));

            Assert.Equal(new[] { 42 }, receivedSamples);
            Assert.Empty(receivedOthers);
        }

        [Fact]
        public void Unsubscribe_StopsReceivingFutureEvents()
        {
            var bus = new EventBus();
            var count = 0;
            Action<SampleEvent> handler = _ => count++;

            bus.Subscribe(handler);
            bus.Publish(new SampleEvent(1));

            bus.Unsubscribe(handler);
            bus.Publish(new SampleEvent(2));

            Assert.Equal(1, count);
        }

        [Fact]
        public void UnsubscribeDuringPublish_DoesNotThrowAndAllowsRemainingSubscribersToRun()
        {
            var bus = new EventBus();
            var log = new List<string>();

            Action<SampleEvent> selfRemovingHandler = null;
            selfRemovingHandler = e =>
            {
                log.Add("first:" + e.Value);
                bus.Unsubscribe(selfRemovingHandler);
            };

            bus.Subscribe(selfRemovingHandler);
            bus.Subscribe<SampleEvent>(e => log.Add("second:" + e.Value));

            bus.Publish(new SampleEvent(1));
            bus.Publish(new SampleEvent(2));

            Assert.Equal(new[] { "first:1", "second:1", "second:2" }, log);
        }

        [Fact]
        public void UnsubscribeAnotherHandlerDuringPublish_PreventsRemovedHandlerFromRunning()
        {
            var bus = new EventBus();
            var secondCalled = false;

            Action<SampleEvent> secondHandler = _ => secondCalled = true;
            bus.Subscribe<SampleEvent>(_ => bus.Unsubscribe(secondHandler));
            bus.Subscribe(secondHandler);

            bus.Publish(new SampleEvent(99));

            Assert.False(secondCalled);
        }

        [Fact]
        public void SubscribeDuringPublish_DoesNotThrowAndReceivesSubsequentEvents()
        {
            var bus = new EventBus();
            var lateValues = new List<int>();

            Action<SampleEvent> lateHandler = e => lateValues.Add(e.Value);
            bus.Subscribe<SampleEvent>(_ => bus.Subscribe(lateHandler));

            bus.Publish(new SampleEvent(1));
            bus.Publish(new SampleEvent(2));

            Assert.Equal(new[] { 2 }, lateValues);
        }

        [Fact]
        public void Clear_RemovesAllSubscriptions()
        {
            var bus = new EventBus();
            var called = false;
            bus.Subscribe<SampleEvent>(_ => called = true);

            bus.Clear();
            bus.Publish(new SampleEvent(1));

            Assert.False(called);
        }
    }
}
