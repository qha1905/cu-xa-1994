using System;
using System.Collections.Generic;

namespace HorrorGame.Core
{
    /// <summary>
    /// Strongly-typed in-memory event bus for decoupled cross-module communication.
    /// Safe for subscribing and unsubscribing while an event is actively being published.
    /// </summary>
    public sealed class EventBus
    {
        private interface IEventChannel
        {
            void Clear();
        }

        private sealed class EventChannel<TEvent> : IEventChannel
        {
            private readonly List<Action<TEvent>> _handlers = new List<Action<TEvent>>();
            private readonly List<Action<TEvent>> _dispatchBuffer = new List<Action<TEvent>>();
            private readonly List<Action<TEvent>> _pendingAdditions = new List<Action<TEvent>>();
            private readonly HashSet<Action<TEvent>> _pendingRemovals = new HashSet<Action<TEvent>>();
            private int _dispatchDepth;

            public void Subscribe(Action<TEvent> handler)
            {
                if (handler == null)
                {
                    return;
                }

                if (_dispatchDepth > 0)
                {
                    _pendingRemovals.Remove(handler);
                    if (!_handlers.Contains(handler) && !_pendingAdditions.Contains(handler))
                    {
                        _pendingAdditions.Add(handler);
                    }
                    return;
                }

                if (!_handlers.Contains(handler))
                {
                    _handlers.Add(handler);
                }
            }

            public void Unsubscribe(Action<TEvent> handler)
            {
                if (handler == null)
                {
                    return;
                }

                if (_dispatchDepth > 0)
                {
                    _pendingAdditions.Remove(handler);
                    _pendingRemovals.Add(handler);
                    return;
                }

                _handlers.Remove(handler);
            }

            public void Publish(TEvent eventData)
            {
                if (_handlers.Count == 0)
                {
                    return;
                }

                List<Action<TEvent>> snapshot;
                bool useSharedBuffer = _dispatchDepth == 0;
                if (useSharedBuffer)
                {
                    _dispatchBuffer.Clear();
                    for (int i = 0; i < _handlers.Count; i++)
                    {
                        _dispatchBuffer.Add(_handlers[i]);
                    }
                    snapshot = _dispatchBuffer;
                }
                else
                {
                    snapshot = new List<Action<TEvent>>(_handlers);
                }

                _dispatchDepth++;
                try
                {
                    for (int i = 0; i < snapshot.Count; i++)
                    {
                        Action<TEvent> handler = snapshot[i];
                        if (_pendingRemovals.Contains(handler))
                        {
                            continue;
                        }

                        handler(eventData);
                    }
                }
                finally
                {
                    _dispatchDepth--;
                    if (_dispatchDepth == 0)
                    {
                        FlushPendingChanges();
                        _dispatchBuffer.Clear();
                    }
                }
            }

            public void Clear()
            {
                if (_dispatchDepth > 0)
                {
                    for (int i = 0; i < _handlers.Count; i++)
                    {
                        _pendingRemovals.Add(_handlers[i]);
                    }
                    _pendingAdditions.Clear();
                    return;
                }

                _handlers.Clear();
                _dispatchBuffer.Clear();
                _pendingAdditions.Clear();
                _pendingRemovals.Clear();
            }

            private void FlushPendingChanges()
            {
                if (_pendingRemovals.Count > 0)
                {
                    foreach (Action<TEvent> removed in _pendingRemovals)
                    {
                        _handlers.Remove(removed);
                    }
                    _pendingRemovals.Clear();
                }

                if (_pendingAdditions.Count > 0)
                {
                    for (int i = 0; i < _pendingAdditions.Count; i++)
                    {
                        Action<TEvent> added = _pendingAdditions[i];
                        if (!_handlers.Contains(added))
                        {
                            _handlers.Add(added);
                        }
                    }
                    _pendingAdditions.Clear();
                }
            }
        }

        private readonly Dictionary<Type, IEventChannel> _channels = new Dictionary<Type, IEventChannel>();

        public void Subscribe<TEvent>(Action<TEvent> handler)
        {
            if (handler == null)
            {
                return;
            }

            GetOrCreateChannel<TEvent>().Subscribe(handler);
        }

        public void Unsubscribe<TEvent>(Action<TEvent> handler)
        {
            if (handler == null)
            {
                return;
            }

            if (_channels.TryGetValue(typeof(TEvent), out IEventChannel channel))
            {
                ((EventChannel<TEvent>)channel).Unsubscribe(handler);
            }
        }

        public void Publish<TEvent>(TEvent eventData)
        {
            if (_channels.TryGetValue(typeof(TEvent), out IEventChannel channel))
            {
                ((EventChannel<TEvent>)channel).Publish(eventData);
            }
        }

        public void Clear()
        {
            foreach (IEventChannel channel in _channels.Values)
            {
                channel.Clear();
            }
            _channels.Clear();
        }

        private EventChannel<TEvent> GetOrCreateChannel<TEvent>()
        {
            Type type = typeof(TEvent);
            if (!_channels.TryGetValue(type, out IEventChannel channel))
            {
                var typedChannel = new EventChannel<TEvent>();
                _channels[type] = typedChannel;
                return typedChannel;
            }

            return (EventChannel<TEvent>)channel;
        }
    }
}
