using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using ZeroUI.Core.Collections;
using ZeroUI.Core.Data;
using ZeroUI.Core.Historian;
using ZeroUI.Core.Runtime;

namespace ZeroUI.Core.Scada
{
    /// <summary>
    /// High-throughput, thread-safe central SCADA Tag Engine v2.
    /// Modernized with:
    /// - Integer TagId registry for O(1) flat memory array storage (TagStorage).
    /// - Zero-alloc typed setters (SetNumeric, SetBoolean, SetInteger) eliminating object boxing.
    /// - Inverted Index (_boundControlsByTagId) eliminating O(M) control scans.
    /// - Lock-free ZeroTripleBuffer for decoupled 10 kHz ingestion and 60 Hz rendering.
    /// - Batch UI Dispatcher coalescing preventing Windows Message Queue flooding.
    /// </summary>
    public static class ZeroTagEngine
    {
        private static readonly ConcurrentDictionary<string, int> _pathToId =
            new ConcurrentDictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        private static readonly ConcurrentDictionary<string, ScadaTagRecord> _registry =
            new ConcurrentDictionary<string, ScadaTagRecord>(StringComparer.OrdinalIgnoreCase);

        // Lock-free TagId -> record lookup. Writers (tag registration) serialize on _registryLock,
        // store the record, then publish the new count with release semantics. Readers read the
        // count first and then the array, so any id below the observed count is always populated.
        private static ScadaTagRecord[] _records = new ScadaTagRecord[256];
        private static int _recordCount;
        private static readonly object _registryLock = new object();

        private static readonly object _subLock = new object();
        private static readonly Dictionary<string, List<Action<IScadaTag>>> _subscriptions =
            new Dictionary<string, List<Action<IScadaTag>>>(StringComparer.OrdinalIgnoreCase);

        // Copy-on-write dispatch tables: mutated under _subLock, read lock-free on the hot path.
        private static readonly ConcurrentDictionary<int, Action<IScadaTag>[]> _subscriptionsByTagId =
            new ConcurrentDictionary<int, Action<IScadaTag>[]>();

        // Inverted Index: TagId -> bound controls (eliminates 500M comparisons/sec scan)
        private static readonly ConcurrentDictionary<int, IScadaBindable[]> _boundControlsByTagId =
            new ConcurrentDictionary<int, IScadaBindable[]>();

        private static readonly object BoxedTrue = true;
        private static readonly object BoxedFalse = false;

        private static readonly List<IScadaBindable> _allBoundControls = new List<IScadaBindable>();
        private static IHistorianEngine? _attachedHistorian;

        /// <summary>
        /// Flat array storage indexed by TagId for zero-allocation O(1) reads and writes.
        /// </summary>
        public static TagStorage Storage { get; } = new TagStorage(4096);

        /// <summary>
        /// Lock-free Triple Buffer for latest-value telemetry decoupling.
        /// </summary>
        public static ZeroTripleBuffer TripleBuffer { get; } = new ZeroTripleBuffer(4096);

        /// <summary>
        /// When true (activated by ScadaPipelineCoordinator for high-throughput SCADA pipelines),
        /// UI controls are not directly posted to upon every SetNumeric/SetBoolean call at 10 kHz.
        /// Instead, dirty tags are marked and flushed in coalesced batches at 30-60 Hz via FlushUiBatch
        /// or TripleBuffer, preventing Windows message queue saturation.
        /// </summary>
        public static bool IsDecoupledUiMode { get; set; } = false;

        /// <summary>
        /// Global event fired whenever any tag in the registry is updated.
        /// </summary>
        public static event Action<IScadaTag>? TagUpdated;

        /// <summary>
        /// Resolves an existing integer TagId or allocates a new one for the given tag path.
        /// Runtime lookups should cache this TagId to achieve O(1) array access.
        /// </summary>
        public static int GetOrRegisterTag(string tagPath)
        {
            if (string.IsNullOrWhiteSpace(tagPath))
                throw new ArgumentNullException(nameof(tagPath));

            if (_pathToId.TryGetValue(tagPath, out int existingId))
            {
                return existingId;
            }

            lock (_registryLock)
            {
                if (_pathToId.TryGetValue(tagPath, out existingId))
                {
                    return existingId;
                }

                int newId = _recordCount;
                var record = new ScadaTagRecord(tagPath, newId);

                var arr = _records;
                if (newId >= arr.Length)
                {
                    var grown = new ScadaTagRecord[arr.Length * 2];
                    Array.Copy(arr, grown, arr.Length);
                    Volatile.Write(ref _records, grown);
                    arr = grown;
                }

                Storage.EnsureCapacity(newId);
                arr[newId] = record;
                Volatile.Write(ref _recordCount, newId + 1);

                _registry[tagPath] = record;
                _pathToId[tagPath] = newId;
                return newId;
            }
        }

        private static bool TryGetRecord(int tagId, out ScadaTagRecord record)
        {
            int count = Volatile.Read(ref _recordCount);
            if ((uint)tagId >= (uint)count)
            {
                record = null!;
                return false;
            }

            record = Volatile.Read(ref _records)[tagId];
            return record != null;
        }

        /// <summary>
        /// True when at least one observer would receive an <see cref="IScadaTag"/> snapshot for this tag.
        /// When false, updates skip snapshot materialization entirely (no allocation, no boxing).
        /// </summary>
        private static bool HasSnapshotObservers(int tagId, bool dispatchUi)
        {
            if (TagUpdated != null) return true;
            if (_subscriptionsByTagId.ContainsKey(tagId)) return true;
            return dispatchUi && !IsDecoupledUiMode && _boundControlsByTagId.ContainsKey(tagId);
        }

        private static void PublishUpdate(ScadaTagRecord record, bool dispatchUi)
        {
            int tagId = record.TagId;
            if (!HasSnapshotObservers(tagId, dispatchUi)) return;

            var newTag = record.GetSnapshot();
            if (newTag == null) return;

            DispatchSubscribers(tagId, record.TagPath, newTag);
            if (dispatchUi && !IsDecoupledUiMode)
            {
                DispatchInvertedIndex(tagId, newTag);
            }

            TagUpdated?.Invoke(newTag);
        }

        /// <summary>
        /// Retrieves the integer TagId for a given path, or null if unregistered.
        /// </summary>
        public static int? GetTagId(string tagPath)
        {
            if (string.IsNullOrWhiteSpace(tagPath)) return null;
            return _pathToId.TryGetValue(tagPath, out int id) ? (int?)id : null;
        }

        /// <summary>
        /// Retrieves the tag path for a given TagId in O(1).
        /// </summary>
        public static string? GetTagPath(int tagId)
        {
            return TryGetRecord(tagId, out var record) ? record.TagPath : null;
        }

        /// <summary>
        /// Fast, zero-boxing numeric setter using TagId.
        /// Updates flat TagStorage, evaluates deadband, and dispatches via Inverted Index.
        /// </summary>
        public static bool SetNumeric(int tagId, double value, ScadaQuality quality = ScadaQuality.Good, long timestampUtcMs = 0, bool dispatchUi = true)
        {
            if (!TryGetRecord(tagId, out var record)) return false;

            long nowMs = timestampUtcMs > 0 ? timestampUtcMs : DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            // Fine-grained per-tag lock: writers of different tags never contend.
            lock (record.Gate)
            {
                // Deadband suppression against the unboxed last numeric value
                if (record.Deadband > 0 && record.Kind == TagValueKind.Numeric)
                {
                    if (Math.Abs(value - record.NumericValue) < record.Deadband && quality == record.Quality)
                    {
                        return false; // Suppressed
                    }
                }

                // Update Flat Storage
                Storage.Set(tagId, new ScadaValue(value, quality), nowMs);
                record.SetNumeric(value, quality, nowMs);

                record.HistoryBuffer?.Write(new TimePoint(nowMs, value));
                var historian = _attachedHistorian;
                if (historian != null)
                {
                    historian.LogSample(record.TagPath, value, quality, DateTimeOffset.FromUnixTimeMilliseconds(nowMs).UtcDateTime);
                }

                PublishUpdate(record, dispatchUi);
                return true;
            }
        }

        /// <summary>
        /// Fast, zero-boxing boolean setter using TagId.
        /// </summary>
        public static bool SetBoolean(int tagId, bool value, ScadaQuality quality = ScadaQuality.Good, long timestampUtcMs = 0, bool dispatchUi = true)
        {
            if (!TryGetRecord(tagId, out var record)) return false;

            long nowMs = timestampUtcMs > 0 ? timestampUtcMs : DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            lock (record.Gate)
            {
                Storage.Set(tagId, new ScadaValue(value, quality), nowMs);
                record.SetBoolean(value, quality, nowMs);

                PublishUpdate(record, dispatchUi);
                return true;
            }
        }

        /// <summary>
        /// Backward-compatible tag setter accepting string path and boxed object.
        /// Resolves TagId and routes to optimized zero-alloc storage.
        /// </summary>
        public static bool SetTagValue(string tagPath, object? value, ScadaQuality quality = ScadaQuality.Good, DateTime? timestamp = null, bool dispatchUi = true)
        {
            if (string.IsNullOrWhiteSpace(tagPath)) return false;

            int tagId = GetOrRegisterTag(tagPath);
            long nowMs = timestamp.HasValue
                ? new DateTimeOffset(timestamp.Value).ToUnixTimeMilliseconds()
                : DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            if (TryGetNumeric(value, out double numVal))
            {
                return SetNumeric(tagId, numVal, quality, nowMs, dispatchUi);
            }
            if (value is bool bVal)
            {
                return SetBoolean(tagId, bVal, quality, nowMs, dispatchUi);
            }

            // Fallback for null or custom types
            if (!TryGetRecord(tagId, out var record)) return false;

            lock (record.Gate)
            {
                // Preserve the caller-supplied path spelling on the snapshot for custom values.
                record.SetObject(tagPath, value, quality, nowMs);

                Storage.Set(tagId, new ScadaValue(0.0, ScadaQuality.Bad), nowMs);

                PublishUpdate(record, dispatchUi);
                return true;
            }
        }

        /// <summary>
        /// Retrieves the current snapshot of a registered tag, or null if unregistered.
        /// </summary>
        public static IScadaTag? GetTag(string tagPath)
        {
            if (string.IsNullOrWhiteSpace(tagPath)) return null;
            return _registry.TryGetValue(tagPath, out var record) ? record.GetSnapshot() : null;
        }

        /// <summary>
        /// Retrieves the current snapshot of a registered tag by TagId in O(1).
        /// </summary>
        public static IScadaTag? GetTag(int tagId)
        {
            return TryGetRecord(tagId, out var record) ? record.GetSnapshot() : null;
        }

        /// <summary>
        /// Sets a deadband filter for a tag to eliminate sensor jitter below the threshold.
        /// </summary>
        public static void SetDeadband(string tagPath, double deadbandThreshold)
        {
            if (string.IsNullOrWhiteSpace(tagPath)) return;
            int tagId = GetOrRegisterTag(tagPath);
            if (TryGetRecord(tagId, out var record))
            {
                lock (record.Gate)
                {
                    record.Deadband = Math.Max(0, deadbandThreshold);
                }
            }
        }

        /// <summary>
        /// Subscribes an action callback to updates on a specific tag path.
        /// </summary>
        public static IDisposable Subscribe(string tagPath, Action<IScadaTag> callback)
        {
            if (string.IsNullOrWhiteSpace(tagPath) || callback == null)
                return EmptyDisposable.Instance;

            int tagId = GetOrRegisterTag(tagPath);

            lock (_subLock)
            {
                if (!_subscriptions.TryGetValue(tagPath, out var list))
                {
                    list = new List<Action<IScadaTag>>();
                    _subscriptions[tagPath] = list;
                }
                list.Add(callback);

                _subscriptionsByTagId.TryGetValue(tagId, out var idArr);
                _subscriptionsByTagId[tagId] = Append(idArr, callback);
            }

            var current = GetTag(tagId);
            if (current != null)
            {
                try { callback(current); } catch { }
            }

            return new SubscriptionToken(tagPath, tagId, callback);
        }

        /// <summary>
        /// Registers a visual control implementing IScadaBindable into the engine.
        /// Inserts into the Inverted Index for instantaneous O(1) telemetry notification.
        /// </summary>
        public static void RegisterBindable(IScadaBindable control)
        {
            if (control == null) return;

            lock (_subLock)
            {
                if (!_allBoundControls.Contains(control))
                {
                    _allBoundControls.Add(control);
                }

                if (!string.IsNullOrEmpty(control.BoundTagPath))
                {
                    int tagId = GetOrRegisterTag(control.BoundTagPath!);
                    _boundControlsByTagId.TryGetValue(tagId, out var arr);
                    if (arr == null || Array.IndexOf(arr, control) < 0)
                    {
                        _boundControlsByTagId[tagId] = Append(arr, control);
                    }
                }
            }

            if (!string.IsNullOrEmpty(control.BoundTagPath))
            {
                var cur = GetTag(control.BoundTagPath!);
                if (cur != null)
                {
                    try { control.OnTagValueChanged(cur); } catch { }
                }
            }
        }

        /// <summary>
        /// Unregisters a visual control from the engine and clears its inverted index mappings.
        /// </summary>
        public static void UnregisterBindable(IScadaBindable control)
        {
            if (control == null) return;

            lock (_subLock)
            {
                _allBoundControls.Remove(control);

                if (!string.IsNullOrEmpty(control.BoundTagPath))
                {
                    int? tagId = GetTagId(control.BoundTagPath!);
                    if (tagId.HasValue && _boundControlsByTagId.TryGetValue(tagId.Value, out var arr))
                    {
                        var next = Remove(arr, control);
                        if (next == null)
                        {
                            _boundControlsByTagId.TryRemove(tagId.Value, out _);
                        }
                        else if (!ReferenceEquals(next, arr))
                        {
                            _boundControlsByTagId[tagId.Value] = next;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Flushes all pending dirty tags to bound visual controls in a single coalesced UI batch.
        /// Called on UI frame ticks (e.g., 60 Hz) to eliminate Windows Message Queue saturation.
        /// </summary>
        public static int FlushUiBatch(int maxBatchSize = 1024)
        {
            var sw = Stopwatch.StartNew();
            int[] dirtyTags = new int[maxBatchSize];
            int dirtyCount = Storage.DrainDirtyTags(dirtyTags);

            if (dirtyCount == 0)
            {
                sw.Stop();
                return 0;
            }

            for (int i = 0; i < dirtyCount; i++)
            {
                int tagId = dirtyTags[i];
                var tag = GetTag(tagId);
                if (tag != null)
                {
                    DispatchInvertedIndex(tagId, tag);
                }
            }

            sw.Stop();
            TelemetryMetrics.Shared.UiBatchMs = sw.Elapsed.TotalMilliseconds;
            return dirtyCount;
        }

        private static void DispatchSubscribers(int tagId, string tagPath, IScadaTag newTag)
        {
            // Lock-free: the array is an immutable snapshot replaced atomically by writers.
            if (!_subscriptionsByTagId.TryGetValue(tagId, out var callbacks)) return;

            for (int i = 0; i < callbacks.Length; i++)
            {
                try { callbacks[i](newTag); } catch { }
            }
        }

        private static void DispatchInvertedIndex(int tagId, IScadaTag newTag)
        {
            if (!_boundControlsByTagId.TryGetValue(tagId, out var targets)) return;

            for (int i = 0; i < targets.Length; i++)
            {
                var control = targets[i];
                try
                {
                    if (UiDispatcher.IsInitialized && !UiDispatcher.IsOnUiDispatcherThread)
                    {
                        UiDispatcher.Post(() => control.OnTagValueChanged(newTag));
                    }
                    else
                    {
                        control.OnTagValueChanged(newTag);
                    }
                }
                catch
                {
                    // Guard subscriber exceptions
                }
            }
        }

        /// <summary>
        /// Returns all currently registered tags.
        /// </summary>
        public static IReadOnlyCollection<IScadaTag> GetAllTags()
        {
            int count = Volatile.Read(ref _recordCount);
            var records = Volatile.Read(ref _records);
            var list = new List<IScadaTag>(count);
            for (int i = 0; i < count; i++)
            {
                var tag = records[i]?.GetSnapshot();
                if (tag != null)
                {
                    list.Add(tag);
                }
            }
            return list.AsReadOnly();
        }

        /// <summary>
        /// Attaches an industrial historian engine to automatically receive all valid tag updates.
        /// </summary>
        public static void AttachHistorian(IHistorianEngine? historian)
        {
            _attachedHistorian = historian;
        }

        /// <summary>
        /// Enables an in-memory RingBuffer for a tag to retain high-speed telemetry history for real-time trends.
        /// </summary>
        public static void EnableTagHistoryBuffer(string tagPath, int capacity = 1024)
        {
            if (string.IsNullOrWhiteSpace(tagPath)) return;
            int tagId = GetOrRegisterTag(tagPath);
            if (!TryGetRecord(tagId, out var record)) return;
            lock (record.Gate)
            {
                record.HistoryBuffer = new RingBuffer<TimePoint>(capacity);
            }
        }

        /// <summary>
        /// Gets the in-memory telemetry points recorded for a tag.
        /// </summary>
        public static IReadOnlyList<TimePoint> GetRecentHistory(string tagPath)
        {
            if (string.IsNullOrWhiteSpace(tagPath)) return Array.Empty<TimePoint>();
            int? tagId = GetTagId(tagPath);
            if (!tagId.HasValue || !TryGetRecord(tagId.Value, out var record)) return Array.Empty<TimePoint>();

            lock (record.Gate)
            {
                return record.HistoryBuffer != null ? record.HistoryBuffer.ToArray() : Array.Empty<TimePoint>();
            }
        }

        private static TItem[] Append<TItem>(TItem[]? source, TItem item)
        {
            if (source == null || source.Length == 0) return new[] { item };
            var next = new TItem[source.Length + 1];
            Array.Copy(source, next, source.Length);
            next[source.Length] = item;
            return next;
        }

        /// <summary>
        /// Returns a copy without the first occurrence of <paramref name="item"/>, the same array when
        /// the item is absent, or null when the result would be empty.
        /// </summary>
        private static TItem[]? Remove<TItem>(TItem[] source, TItem item) where TItem : class
        {
            int idx = -1;
            for (int i = 0; i < source.Length; i++)
            {
                if (ReferenceEquals(source[i], item) || Equals(source[i], item))
                {
                    idx = i;
                    break;
                }
            }

            if (idx < 0) return source;
            if (source.Length == 1) return null;

            var next = new TItem[source.Length - 1];
            Array.Copy(source, 0, next, 0, idx);
            Array.Copy(source, idx + 1, next, idx, source.Length - idx - 1);
            return next;
        }

        private static bool TryGetNumeric(object? val, out double result)
        {
            if (val == null) { result = 0; return false; }
            if (val is double d) { result = d; return true; }
            if (val is float f) { result = f; return true; }
            if (val is int i) { result = i; return true; }
            if (val is long l) { result = l; return true; }
            if (val is short s) { result = s; return true; }
            if (val is decimal dec) { result = (double)dec; return true; }
            if (val is byte b) { result = b; return true; }
            result = 0;
            return false;
        }

        private enum TagValueKind : byte
        {
            None = 0,
            Numeric = 1,
            Boolean = 2,
            Object = 3
        }

        /// <summary>
        /// Per-tag state holding the latest value unboxed. The public <see cref="IScadaTag"/> snapshot
        /// is materialized lazily (once per update, and only when observed), so hot-path updates
        /// without observers perform no heap allocation.
        /// All mutations happen under <see cref="Gate"/>.
        /// </summary>
        private sealed class ScadaTagRecord
        {
            public readonly object Gate = new object();

            public string TagPath { get; }
            public int TagId { get; }
            public double Deadband { get; set; }
            public RingBuffer<TimePoint>? HistoryBuffer { get; set; }

            public TagValueKind Kind;
            public double NumericValue;
            public bool BooleanValue;
            public object? ObjectValue;
            public string? SnapshotPath;
            public ScadaQuality Quality;
            public long TimestampUtcMs;

            private volatile IScadaTag? _snapshot;

            public ScadaTagRecord(string tagPath, int tagId)
            {
                TagPath = tagPath;
                TagId = tagId;
            }

            public void SetNumeric(double value, ScadaQuality quality, long timestampUtcMs)
            {
                Kind = TagValueKind.Numeric;
                NumericValue = value;
                ObjectValue = null;
                SnapshotPath = null;
                Quality = quality;
                TimestampUtcMs = timestampUtcMs;
                _snapshot = null;
            }

            public void SetBoolean(bool value, ScadaQuality quality, long timestampUtcMs)
            {
                Kind = TagValueKind.Boolean;
                BooleanValue = value;
                ObjectValue = null;
                SnapshotPath = null;
                Quality = quality;
                TimestampUtcMs = timestampUtcMs;
                _snapshot = null;
            }

            public void SetObject(string snapshotPath, object? value, ScadaQuality quality, long timestampUtcMs)
            {
                Kind = TagValueKind.Object;
                ObjectValue = value;
                SnapshotPath = snapshotPath;
                Quality = quality;
                TimestampUtcMs = timestampUtcMs;
                _snapshot = null;
            }

            /// <summary>
            /// Returns the immutable snapshot for the latest value, materializing it at most once per update.
            /// </summary>
            public IScadaTag? GetSnapshot()
            {
                var snap = _snapshot;
                if (snap != null) return snap;

                lock (Gate)
                {
                    snap = _snapshot;
                    if (snap != null) return snap;

                    object? boxed;
                    switch (Kind)
                    {
                        case TagValueKind.Numeric: boxed = NumericValue; break;
                        case TagValueKind.Boolean: boxed = BooleanValue ? BoxedTrue : BoxedFalse; break;
                        case TagValueKind.Object: boxed = ObjectValue; break;
                        default: return null;
                    }

                    var timestamp = DateTimeOffset.FromUnixTimeMilliseconds(TimestampUtcMs).UtcDateTime;
                    snap = new ScadaTag(SnapshotPath ?? TagPath, boxed, Quality, timestamp);
                    _snapshot = snap;
                    return snap;
                }
            }
        }

        private sealed class SubscriptionToken : IDisposable
        {
            private readonly string _tagPath;
            private readonly int _tagId;
            private readonly Action<IScadaTag> _callback;
            private bool _disposed;

            public SubscriptionToken(string tagPath, int tagId, Action<IScadaTag> callback)
            {
                _tagPath = tagPath;
                _tagId = tagId;
                _callback = callback;
            }

            public void Dispose()
            {
                if (_disposed) return;
                _disposed = true;
                lock (_subLock)
                {
                    if (_subscriptions.TryGetValue(_tagPath, out var list))
                    {
                        list.Remove(_callback);
                        if (list.Count == 0) _subscriptions.Remove(_tagPath);
                    }

                    if (_subscriptionsByTagId.TryGetValue(_tagId, out var idArr))
                    {
                        var next = Remove(idArr, _callback);
                        if (next == null)
                        {
                            _subscriptionsByTagId.TryRemove(_tagId, out _);
                        }
                        else if (!ReferenceEquals(next, idArr))
                        {
                            _subscriptionsByTagId[_tagId] = next;
                        }
                    }
                }
            }
        }

        private sealed class EmptyDisposable : IDisposable
        {
            public static readonly EmptyDisposable Instance = new EmptyDisposable();
            public void Dispose() { }
        }
    }
}
