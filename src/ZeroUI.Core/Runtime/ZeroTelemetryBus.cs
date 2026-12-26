using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using ZeroUI.Core.Scada;

namespace ZeroUI.Core.Runtime
{
    /// <summary>
    /// Zero-allocation delegate for handling streamed batches of telemetry tag updates.
    /// </summary>
    public delegate void TagUpdateBatchHandler(ReadOnlySpan<TagUpdate> batch);

    /// <summary>
    /// High-throughput, lock-free telemetry bus decoupling field protocol drivers,
    /// analytical processors, and real-time UI render passes.
    /// </summary>
    public sealed class ZeroTelemetryBus
    {
        private static readonly Lazy<ZeroTelemetryBus> _shared =
            new Lazy<ZeroTelemetryBus>(() => new ZeroTelemetryBus("Shared"));

        public static ZeroTelemetryBus Shared => _shared.Value;

        private readonly string _name;
        private readonly object _lock = new object();

        // Copy-On-Write array for raw tag updates
        private TagUpdateBatchHandler[] _batchHandlers = Array.Empty<TagUpdateBatchHandler>();

        // Topic subscriptions for structured events (Alarms, System Status, OEE)
        private readonly ConcurrentDictionary<string, TopicSubscriberSet> _topicSubscribers =
            new ConcurrentDictionary<string, TopicSubscriberSet>(StringComparer.OrdinalIgnoreCase);

        private long _totalUpdatesPublished;
        private long _totalBatchesPublished;

        public string Name => _name;
        public long TotalUpdatesPublished => Volatile.Read(ref _totalUpdatesPublished);
        public long TotalBatchesPublished => Volatile.Read(ref _totalBatchesPublished);
        public int BatchSubscriberCount => Volatile.Read(ref _batchHandlers).Length;

        public ZeroTelemetryBus(string name = "TelemetryBus")
        {
            _name = name;
        }

        #region Tag Updates Stream

        /// <summary>
        /// Subscribes to the raw telemetry batch stream with zero heap allocation.
        /// </summary>
        public IDisposable SubscribeUpdates(TagUpdateBatchHandler handler)
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));

            lock (_lock)
            {
                var oldArr = _batchHandlers;
                var newArr = new TagUpdateBatchHandler[oldArr.Length + 1];
                Array.Copy(oldArr, newArr, oldArr.Length);
                newArr[oldArr.Length] = handler;
                Volatile.Write(ref _batchHandlers, newArr);
            }

            return new SubscriptionToken(() =>
            {
                lock (_lock)
                {
                    var current = _batchHandlers;
                    int idx = Array.IndexOf(current, handler);
                    if (idx < 0) return;

                    var newArr = new TagUpdateBatchHandler[current.Length - 1];
                    Array.Copy(current, 0, newArr, 0, idx);
                    Array.Copy(current, idx + 1, newArr, idx, current.Length - idx - 1);
                    Volatile.Write(ref _batchHandlers, newArr);
                }
            });
        }

        /// <summary>
        /// Publishes a batch of telemetry updates to all active subscribers.
        /// Operates entirely via Span without heap allocations.
        /// </summary>
        public void Publish(ReadOnlySpan<TagUpdate> batch)
        {
            if (batch.IsEmpty) return;

            Interlocked.Add(ref _totalUpdatesPublished, batch.Length);
            Interlocked.Increment(ref _totalBatchesPublished);

            var handlers = Volatile.Read(ref _batchHandlers);
            for (int i = 0; i < handlers.Length; i++)
            {
                try
                {
                    handlers[i](batch);
                }
                catch
                {
                    // Isolate subscriber exceptions from streaming publisher
                }
            }
        }

        /// <summary>
        /// Publishes a single telemetry update.
        /// </summary>
        public void Publish(in TagUpdate update)
        {
            Span<TagUpdate> single = stackalloc TagUpdate[1];
            single[0] = update;
            Publish(single);
        }

        #endregion

        #region Structured Topic Messaging

        /// <summary>
        /// Subscribes to a typed topic channel (e.g. Alarms, Diagnostics, Events).
        /// </summary>
        public IDisposable Subscribe<T>(string topic, Action<T> handler)
        {
            if (topic == null) throw new ArgumentNullException(nameof(topic));
            if (handler == null) throw new ArgumentNullException(nameof(handler));

            // The per-topic set is created once and never replaced, so subscribe/unsubscribe always
            // operate on the same instance and atomically swap its immutable handler snapshot.
            var set = _topicSubscribers.GetOrAdd(topic, _ => new TopicSubscriberSet());
            set.Add(handler);

            return new SubscriptionToken(() => set.Remove(handler));
        }

        /// <summary>
        /// Publishes a message to a typed topic.
        /// Dispatch iterates an immutable snapshot without taking any lock, so concurrent
        /// subscribe/unsubscribe calls can never corrupt or race the iteration.
        /// </summary>
        public void Publish<T>(string topic, in T message)
        {
            if (topic == null) return;

            if (_topicSubscribers.TryGetValue(topic, out var set))
            {
                var snapshot = set.Snapshot;
                for (int i = 0; i < snapshot.Length; i++)
                {
                    if (snapshot[i] is Action<T> typed)
                    {
                        try
                        {
                            typed(message);
                        }
                        catch
                        {
                            // Guard against faulty subscriber
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Gets the number of active subscribers registered for a topic.
        /// </summary>
        public int GetTopicSubscriberCount(string topic)
        {
            if (topic == null) return 0;
            return _topicSubscribers.TryGetValue(topic, out var set) ? set.Snapshot.Length : 0;
        }

        #endregion

        /// <summary>
        /// Copy-on-write subscriber set. Writers serialize on a private lock and publish a new
        /// immutable array; readers take a single volatile read of the current array.
        /// </summary>
        private sealed class TopicSubscriberSet
        {
            private readonly object _gate = new object();
            private object[] _handlers = Array.Empty<object>();

            public object[] Snapshot => Volatile.Read(ref _handlers);

            public void Add(object handler)
            {
                lock (_gate)
                {
                    var current = _handlers;
                    var next = new object[current.Length + 1];
                    Array.Copy(current, next, current.Length);
                    next[current.Length] = handler;
                    Volatile.Write(ref _handlers, next);
                }
            }

            public void Remove(object handler)
            {
                lock (_gate)
                {
                    var current = _handlers;
                    int idx = Array.IndexOf(current, handler);
                    if (idx < 0) return;

                    if (current.Length == 1)
                    {
                        Volatile.Write(ref _handlers, Array.Empty<object>());
                        return;
                    }

                    var next = new object[current.Length - 1];
                    Array.Copy(current, 0, next, 0, idx);
                    Array.Copy(current, idx + 1, next, idx, current.Length - idx - 1);
                    Volatile.Write(ref _handlers, next);
                }
            }
        }

        private sealed class SubscriptionToken : IDisposable
        {
            private Action? _unsubscribe;

            public SubscriptionToken(Action unsubscribe)
            {
                _unsubscribe = unsubscribe;
            }

            public void Dispose()
            {
                Interlocked.Exchange(ref _unsubscribe, null)?.Invoke();
            }
        }
    }
}
