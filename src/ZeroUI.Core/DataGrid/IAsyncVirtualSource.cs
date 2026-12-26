using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using ZeroUI.Core.Data;

namespace ZeroUI.Core.DataGrid
{
    /// <summary>
    /// Event arguments for when an asynchronous server-mode chunk is retrieved.
    /// </summary>
    public sealed class ChunkLoadedEventArgs : EventArgs
    {
        public int StartRow { get; }
        public int Count { get; }

        public ChunkLoadedEventArgs(int startRow, int count)
        {
            StartRow = startRow;
            Count = count;
        }
    }

    /// <summary>
    /// Low-level async streaming contract for remote datasets (e.g., SQL server, WebAPI, Big Data).
    /// </summary>
    public interface IAsyncVirtualSource
    {
        ValueTask<int> GetTotalRowCountAsync(CancellationToken ct = default);
        ValueTask<IReadOnlyList<object?[]>> FetchRowChunkAsync(int startRow, int count, CancellationToken ct = default);
    }

    /// <summary>
    /// High-performance, LRU-cached asynchronous virtual source for ZeroUI DataGrid.
    /// Eliminates UI thread stutter during deep scrolling by fetching row chunks asynchronously
    /// in low-priority background tasks and rendering lightweight skeletons during retrieval.
    /// </summary>
    public class AsyncVirtualGridSource<T> : IZeroVirtualSource
    {
        /// <summary>
        /// Default maximum number of chunks retained in the LRU cache.
        /// </summary>
        public const int DefaultMaxCachedChunks = 64;

        private readonly int _totalRowCount;
        private readonly int _totalColumnCount;
        private readonly int _chunkSize;
        private readonly int _maxCachedChunks;
        private readonly Func<int, int, CancellationToken, Task<IReadOnlyList<T>>> _fetchFunc;
        private readonly Func<T, int, string> _valueExtractor;

        // Bounded LRU chunk cache: chunkIndex -> node in recency list (head = most recently used).
        // All cache, recency and pending-request state is guarded by _lock.
        private readonly Dictionary<int, LinkedListNode<CacheEntry>> _cache = new Dictionary<int, LinkedListNode<CacheEntry>>();
        private readonly LinkedList<CacheEntry> _lru = new LinkedList<CacheEntry>();
        private readonly HashSet<int> _pendingRequests = new HashSet<int>();
        private readonly object _lock = new object();

        // Lifetime token: cancelled by ClearCache so in-flight fetches stop and stale results are discarded.
        private CancellationTokenSource _lifetimeCts = new CancellationTokenSource();
        private long _generation;
        private long _evictionCount;

        public event EventHandler<ChunkLoadedEventArgs>? ChunkLoaded;

        public int TotalRowCount => _totalRowCount;
        public int TotalColumnCount => _totalColumnCount;
        public int ChunkSize => _chunkSize;

        /// <summary>
        /// Maximum number of chunks retained before least-recently-used chunks are evicted.
        /// </summary>
        public int MaxCachedChunks => _maxCachedChunks;

        public int CachedChunkCount
        {
            get
            {
                lock (_lock)
                {
                    return _cache.Count;
                }
            }
        }

        /// <summary>
        /// Total number of chunks evicted by the LRU policy since construction.
        /// </summary>
        public long EvictionCount => Interlocked.Read(ref _evictionCount);

        public AsyncVirtualGridSource(
            int totalRowCount,
            int totalColumnCount,
            Func<int, int, CancellationToken, Task<IReadOnlyList<T>>> fetchFunc,
            Func<T, int, string> valueExtractor,
            int chunkSize = 100)
            : this(totalRowCount, totalColumnCount, fetchFunc, valueExtractor, chunkSize, DefaultMaxCachedChunks)
        {
        }

        /// <summary>
        /// Creates an async virtual source with an explicit bound on the number of cached chunks.
        /// </summary>
        /// <param name="maxCachedChunks">Maximum cached chunks (minimum 1). Least-recently-used chunks are evicted beyond this bound.</param>
        public AsyncVirtualGridSource(
            int totalRowCount,
            int totalColumnCount,
            Func<int, int, CancellationToken, Task<IReadOnlyList<T>>> fetchFunc,
            Func<T, int, string> valueExtractor,
            int chunkSize,
            int maxCachedChunks)
        {
            _totalRowCount = Math.Max(0, totalRowCount);
            _totalColumnCount = Math.Max(0, totalColumnCount);
            _fetchFunc = fetchFunc ?? throw new ArgumentNullException(nameof(fetchFunc));
            _valueExtractor = valueExtractor ?? throw new ArgumentNullException(nameof(valueExtractor));
            _chunkSize = Math.Max(10, chunkSize);
            _maxCachedChunks = Math.Max(1, maxCachedChunks);
        }

        public void GetCellValue(int rowIndex, int columnIndex, ref CellValueBuffer buffer)
        {
            if (rowIndex < 0 || rowIndex >= _totalRowCount || columnIndex < 0 || columnIndex >= _totalColumnCount)
            {
                buffer.Reset();
                return;
            }

            int chunkIndex = rowIndex / _chunkSize;
            int offsetInChunk = rowIndex % _chunkSize;

            T[]? chunk = null;
            lock (_lock)
            {
                if (_cache.TryGetValue(chunkIndex, out var node))
                {
                    Touch(node);
                    chunk = node.Value.Items;
                }
            }

            if (chunk != null && offsetInChunk < chunk.Length)
            {
                string text = _valueExtractor(chunk[offsetInChunk], columnIndex);
                buffer.Text = text.AsSpan();
                return;
            }

            // Not yet cached -> queue async fetch and return shimmer placeholder
            RequestChunk(chunkIndex, CancellationToken.None);
            buffer.Text = "...".AsSpan();
        }

        /// <summary>
        /// Returns true when the chunk containing <paramref name="rowIndex"/> is currently cached.
        /// Does not affect LRU recency.
        /// </summary>
        public bool IsRowCached(int rowIndex)
        {
            if (rowIndex < 0 || rowIndex >= _totalRowCount) return false;
            lock (_lock)
            {
                return _cache.ContainsKey(rowIndex / _chunkSize);
            }
        }

        private void Touch(LinkedListNode<CacheEntry> node)
        {
            if (!ReferenceEquals(_lru.First, node))
            {
                _lru.Remove(node);
                _lru.AddFirst(node);
            }
        }

        /// <summary>
        /// Inserts or refreshes a chunk and evicts least-recently-used chunks beyond the bound. Caller holds _lock.
        /// </summary>
        private void StoreChunk(int chunkIndex, T[] items)
        {
            if (_cache.TryGetValue(chunkIndex, out var existing))
            {
                existing.Value.Items = items;
                Touch(existing);
                return;
            }

            var node = _lru.AddFirst(new CacheEntry(chunkIndex, items));
            _cache[chunkIndex] = node;

            while (_cache.Count > _maxCachedChunks)
            {
                var victim = _lru.Last;
                if (victim == null) break;
                _lru.RemoveLast();
                _cache.Remove(victim.Value.ChunkIndex);
                Interlocked.Increment(ref _evictionCount);
            }
        }

        private void RequestChunk(int chunkIndex, CancellationToken ct)
        {
            if (ct.IsCancellationRequested) return;

            long generation;
            CancellationToken lifetimeToken;
            lock (_lock)
            {
                if (_pendingRequests.Contains(chunkIndex) || _cache.ContainsKey(chunkIndex))
                    return;

                _pendingRequests.Add(chunkIndex);
                generation = _generation;
                lifetimeToken = _lifetimeCts.Token;
            }

            int startRow = chunkIndex * _chunkSize;
            int count = Math.Min(_chunkSize, _totalRowCount - startRow);

            Task.Run(async () =>
            {
                CancellationTokenSource? linked = null;
                bool raiseLoaded = true;
                try
                {
                    CancellationToken effective = lifetimeToken;
                    if (ct.CanBeCanceled)
                    {
                        linked = CancellationTokenSource.CreateLinkedTokenSource(lifetimeToken, ct);
                        effective = linked.Token;
                    }

                    effective.ThrowIfCancellationRequested();
                    var items = await _fetchFunc(startRow, count, effective).ConfigureAwait(false);

                    if (effective.IsCancellationRequested)
                    {
                        raiseLoaded = false;
                        return;
                    }

                    if (items != null)
                    {
                        var arr = new T[items.Count];
                        for (int i = 0; i < items.Count; i++) arr[i] = items[i];

                        lock (_lock)
                        {
                            // Discard results that belong to a cache generation cleared meanwhile.
                            if (generation != _generation)
                            {
                                raiseLoaded = false;
                                return;
                            }
                            StoreChunk(chunkIndex, arr);
                        }
                    }
                }
                catch (OperationCanceledException)
                {
                    raiseLoaded = false;
                }
                catch
                {
                    // Fallback gracefully on network/IO timeout
                }
                finally
                {
                    linked?.Dispose();
                    lock (_lock)
                    {
                        if (generation == _generation)
                        {
                            _pendingRequests.Remove(chunkIndex);
                        }
                    }

                    if (raiseLoaded)
                    {
                        ChunkLoaded?.Invoke(this, new ChunkLoadedEventArgs(startRow, count));
                    }
                }
            });
        }

        public void Prefetch(int startRow, int count)
        {
            Prefetch(startRow, count, CancellationToken.None);
        }

        /// <summary>
        /// Queues background fetches for all chunks covering the requested row range.
        /// The token is propagated to the fetch delegate; cancelled fetches are not cached.
        /// </summary>
        public void Prefetch(int startRow, int count, CancellationToken ct)
        {
            if (count <= 0 || _totalRowCount == 0) return;

            startRow = Math.Max(0, startRow);
            int endRow = (int)Math.Min((long)_totalRowCount - 1, (long)startRow + count - 1);
            if (endRow < startRow) return;

            int startChunk = startRow / _chunkSize;
            int endChunk = endRow / _chunkSize;

            // Never prefetch more chunks than the cache can hold, otherwise the range evicts itself.
            if (endChunk - startChunk + 1 > _maxCachedChunks)
            {
                endChunk = startChunk + _maxCachedChunks - 1;
            }

            for (int c = startChunk; c <= endChunk; c++)
            {
                if (ct.IsCancellationRequested) return;
                RequestChunk(c, ct);
            }
        }

        /// <summary>
        /// Clears all cached chunks and cancels in-flight fetches. Results of cancelled or
        /// superseded fetches are discarded.
        /// </summary>
        public void ClearCache()
        {
            CancellationTokenSource previous;
            lock (_lock)
            {
                _cache.Clear();
                _lru.Clear();
                _pendingRequests.Clear();
                _generation++;
                previous = _lifetimeCts;
                _lifetimeCts = new CancellationTokenSource();
            }

            try
            {
                previous.Cancel();
            }
            catch (AggregateException)
            {
                // Registered callbacks threw; cancellation still took effect.
            }
            // The previous source is intentionally not disposed: in-flight fetches may still link to
            // its token. It owns no timer, so it is reclaimed by the GC once those fetches complete.
        }

        private sealed class CacheEntry
        {
            public readonly int ChunkIndex;
            public T[] Items;

            public CacheEntry(int chunkIndex, T[] items)
            {
                ChunkIndex = chunkIndex;
                Items = items;
            }
        }
    }
}
