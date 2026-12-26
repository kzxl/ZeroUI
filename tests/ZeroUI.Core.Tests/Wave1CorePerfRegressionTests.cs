using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using ZeroData.Core;
using ZeroUI.Core.Common;
using ZeroUI.Core.Data;
using ZeroUI.Core.DataGrid;
using ZeroUI.Core.Rendering;
using ZeroUI.Core.Runtime;
using ZeroUI.Core.Scada;

namespace ZeroUI.Core.Tests
{
    /// <summary>
    /// Wave 1 Slice 1A regression coverage: compiled data adapters, single-source animation clock,
    /// runtime idle quiescence, bounded async virtual cache, tag engine concurrency and telemetry bus races.
    /// </summary>
    public class Wave1CorePerfRegressionTests
    {
        private static readonly TimeSpan WaitBudget = TimeSpan.FromSeconds(5);

        private static bool WaitUntil(Func<bool> condition, TimeSpan? timeout = null)
        {
            var deadline = DateTime.UtcNow + (timeout ?? WaitBudget);
            while (DateTime.UtcNow < deadline)
            {
                if (condition()) return true;
                Thread.Sleep(5);
            }
            return condition();
        }

        private static string ReadCell(IZeroVirtualSource source, int row, int col)
        {
            var buf = new CellValueBuffer();
            source.GetCellValue(row, col, ref buf);
            return buf.Text.ToString();
        }

        // ==========================================
        // ListSource<T>
        // ==========================================

        public enum MachineState
        {
            Idle = 0,
            Running = 1,
            Faulted = 2
        }

        public sealed class NonComparable
        {
            public override string ToString() => "NC";
        }

        public sealed class GridRow
        {
            public int Id { get; set; }
            public string? Name { get; set; }
            public double? Score { get; set; }
            public decimal Price { get; set; }
            public bool Active { get; set; }
            public DateTime Stamp { get; set; }
            public MachineState State { get; set; }
            public object? Payload { get; set; }
            public NonComparable? Opaque { get; set; }
        }

        private static List<GridRow> CreateRows()
        {
            return new List<GridRow>
            {
                new GridRow { Id = 42, Name = "Beta", Score = 7.5, Price = 1234.5m, Active = true, Stamp = new DateTime(2026, 1, 2, 3, 4, 5), State = MachineState.Running, Payload = 10, Opaque = new NonComparable() },
                new GridRow { Id = 7, Name = "Alpha", Score = null, Price = 0.25m, Active = false, Stamp = new DateTime(2025, 6, 7, 8, 9, 10), State = MachineState.Faulted, Payload = 3, Opaque = new NonComparable() },
                new GridRow { Id = 100, Name = null, Score = -1.0, Price = 99m, Active = true, Stamp = new DateTime(2027, 1, 1), State = MachineState.Idle, Payload = null, Opaque = null }
            };
        }

        private static int ColumnIndex(ListSource<GridRow> source, string field)
        {
            var cols = source.GenerateColumns();
            for (int i = 0; i < cols.Count; i++)
            {
                if (cols[i].FieldName == field) return i;
            }
            throw new InvalidOperationException("Column not found: " + field);
        }

        [Fact]
        public void ListSource_CompiledReads_MatchToStringSemantics()
        {
            var rows = CreateRows();
            var source = new ListSource<GridRow>(rows);

            Assert.Equal(42.ToString(), ReadCell(source, 0, ColumnIndex(source, "Id")));
            Assert.Equal("Beta", ReadCell(source, 0, ColumnIndex(source, "Name")));
            Assert.Equal(7.5.ToString(), ReadCell(source, 0, ColumnIndex(source, "Score")));
            Assert.Equal(1234.5m.ToString(), ReadCell(source, 0, ColumnIndex(source, "Price")));
            Assert.Equal(true.ToString(), ReadCell(source, 0, ColumnIndex(source, "Active")));
            Assert.Equal(new DateTime(2026, 1, 2, 3, 4, 5).ToString(), ReadCell(source, 0, ColumnIndex(source, "Stamp")));
            Assert.Equal("Running", ReadCell(source, 0, ColumnIndex(source, "State")));
            Assert.Equal("10", ReadCell(source, 0, ColumnIndex(source, "Payload")));
            Assert.Equal("NC", ReadCell(source, 0, ColumnIndex(source, "Opaque")));

            // Null values (nullable struct, reference, object) render as empty text.
            Assert.Equal(string.Empty, ReadCell(source, 1, ColumnIndex(source, "Score")));
            Assert.Equal(string.Empty, ReadCell(source, 2, ColumnIndex(source, "Name")));
            Assert.Equal(string.Empty, ReadCell(source, 2, ColumnIndex(source, "Payload")));

            // Alignment metadata preserved.
            var buf = new CellValueBuffer();
            source.GetCellValue(0, ColumnIndex(source, "Id"), ref buf);
            Assert.Equal(CellAlignment.Right, buf.Alignment);
        }

        [Fact]
        public void ListSource_SequentialReads_RemainIndependentAcrossScratchSlots()
        {
            var rows = new List<GridRow>();
            for (int i = 0; i < 100; i++)
            {
                rows.Add(new GridRow { Id = i * 1000 + 7, Score = i + 0.5 });
            }

            var source = new ListSource<GridRow>(rows);
            int idCol = ColumnIndex(source, "Id");
            int scoreCol = ColumnIndex(source, "Score");

            var captured = new List<string>();
            for (int r = 0; r < rows.Count; r++)
            {
                captured.Add(ReadCell(source, r, idCol));
                captured.Add(ReadCell(source, r, scoreCol));
            }

            for (int r = 0; r < rows.Count; r++)
            {
                Assert.Equal((r * 1000 + 7).ToString(), captured[r * 2]);
                Assert.Equal((r + 0.5).ToString(), captured[r * 2 + 1]);
            }
        }

        [Fact]
        public void ListSource_DisplayFormat_UsesInvariantCompositeSemantics()
        {
            var rows = CreateRows();
            var columns = new[]
            {
                new ZeroColumn("Price", "Price") { DisplayFormat = "{0:N2}" },
                new ZeroColumn("Id", "Id") { DisplayFormat = "ID-{0}" },
                new ZeroColumn("Score", "Score") { DisplayFormat = "{0:N70}" },
                new ZeroColumn("Name", "Name") { DisplayFormat = "{0}" }
            };

            var source = new ListSource<GridRow>(rows, columns);

            Assert.Equal(string.Format(CultureInfo.InvariantCulture, "{0:N2}", 1234.5m), ReadCell(source, 0, 0));
            Assert.Equal("1,234.50", ReadCell(source, 0, 0));
            Assert.Equal("ID-42", ReadCell(source, 0, 1));

            // Output longer than a scratch slot falls back to the allocating path with identical text.
            Assert.Equal(string.Format(CultureInfo.InvariantCulture, "{0:N70}", 7.5), ReadCell(source, 0, 2));

            Assert.Equal("Beta", ReadCell(source, 0, 3));
            Assert.Equal(string.Empty, ReadCell(source, 2, 3));
        }

        [Fact]
        public void ListSource_TypedSort_HandlesNullsEnumsObjectsAndNonComparables()
        {
            var rows = CreateRows();
            var source = new ListSource<GridRow>(rows);

            Assert.True(source.CompareRows(1, 0, ColumnIndex(source, "Id")) < 0);   // 7 < 42
            Assert.True(source.CompareRows(2, 0, ColumnIndex(source, "Id")) > 0);   // 100 > 42
            Assert.Equal(0, source.CompareRows(0, 0, ColumnIndex(source, "Id")));

            // Nullable: null sorts first.
            Assert.True(source.CompareRows(1, 0, ColumnIndex(source, "Score")) < 0);
            Assert.True(source.CompareRows(2, 0, ColumnIndex(source, "Score")) < 0); // -1.0 < 7.5

            // Reference type with null.
            Assert.True(source.CompareRows(2, 1, ColumnIndex(source, "Name")) < 0);
            Assert.True(source.CompareRows(1, 0, ColumnIndex(source, "Name")) < 0); // Alpha < Beta

            Assert.True(source.CompareRows(1, 0, ColumnIndex(source, "Price")) < 0);
            Assert.True(source.CompareRows(1, 0, ColumnIndex(source, "Active")) < 0); // false < true
            Assert.True(source.CompareRows(1, 0, ColumnIndex(source, "Stamp")) < 0);
            Assert.True(source.CompareRows(2, 0, ColumnIndex(source, "State")) < 0); // Idle < Running

            // object-typed property compares by runtime IComparable.
            Assert.True(source.CompareRows(1, 0, ColumnIndex(source, "Payload")) < 0); // 3 < 10
            Assert.True(source.CompareRows(2, 0, ColumnIndex(source, "Payload")) < 0); // null first

            // Non-comparable values keep the legacy rule (treated as equal).
            Assert.Equal(0, source.CompareRows(0, 1, ColumnIndex(source, "Opaque")));

            // Out-of-range arguments are safe.
            Assert.Equal(0, source.CompareRows(-1, 0, 0));
            Assert.Equal(0, source.CompareRows(0, 0, 999));
        }

        [Fact]
        public void ListSource_NullItems_AndSortByComparison_AreStable()
        {
            var rows = new List<GridRow?> { new GridRow { Id = 5 }, null, new GridRow { Id = 1 } };
            var source = new ListSource<GridRow?>(rows!);

            var buf = new CellValueBuffer();
            source.GetCellValue(1, 0, ref buf);
            Assert.True(buf.Text.IsEmpty);

            var cols = source.GenerateColumns();
            int idCol = cols.FindIndex(c => c.FieldName == "Id");
            Assert.True(source.CompareRows(1, 0, idCol) < 0);
            Assert.True(source.CompareRows(0, 1, idCol) > 0);

            var order = new List<int> { 0, 1, 2 };
            order.Sort((a, b) => source.CompareRows(a, b, idCol));
            Assert.Equal(new[] { 1, 2, 0 }, order);
        }

        public struct PointValue
        {
            public int X { get; set; }
            public double Y { get; set; }
        }

        [Fact]
        public void ListSource_ValueTypeRows_ReadAndSortWithoutReflection()
        {
            var rows = new List<PointValue>
            {
                new PointValue { X = 3, Y = 0.5 },
                new PointValue { X = -2, Y = 1.5 }
            };
            var source = new ListSource<PointValue>(rows);
            var cols = source.GenerateColumns();
            int xCol = cols.FindIndex(c => c.FieldName == "X");
            int yCol = cols.FindIndex(c => c.FieldName == "Y");

            Assert.Equal("3", ReadCell(source, 0, xCol));
            Assert.Equal((-2).ToString(), ReadCell(source, 1, xCol));
            Assert.Equal(1.5.ToString(), ReadCell(source, 1, yCol));
            Assert.True(source.CompareRows(1, 0, xCol) < 0);
        }

        [Fact]
        public void ListSource_Edits_AreVisibleThroughCompiledGetters()
        {
            var rows = CreateRows();
            var source = new ListSource<GridRow>(rows);
            int idCol = ColumnIndex(source, "Id");
            int scoreCol = ColumnIndex(source, "Score");

            Assert.True(source.SetCellValue(0, idCol, "55"));
            Assert.Equal("55", ReadCell(source, 0, idCol));

            Assert.True(source.SetCellValue(0, scoreCol, " "));
            Assert.Equal(string.Empty, ReadCell(source, 0, scoreCol));

            Assert.False(source.SetCellValue(0, idCol, "not-a-number"));
            Assert.Equal("55", ReadCell(source, 0, idCol));

            // A second source over the same type reuses cached getters and sees live values.
            var second = new ListSource<GridRow>(rows);
            Assert.Equal("55", ReadCell(second, 0, ColumnIndex(second, "Id")));
        }

        // ==========================================
        // DataFrameSource
        // ==========================================

        private static DataFrame CreateFrame()
        {
            var df = new DataFrame();
            df.AddColumn(new DataColumn<int>("Id", new[] { 30, 10, 20 }));
            df.AddColumn(new DataColumn<double>("Power", new[] { 45.25, 120.0, -3.5 }));
            df.AddColumn(new DataColumn<DateTime>("Time", new[] { new DateTime(2026, 3, 1), new DateTime(2025, 1, 1), new DateTime(2027, 5, 5) }));
            df.AddColumn(new DataColumn<string>("Line", new[] { "B", "a", "C" }));
            return df;
        }

        [Fact]
        public void DataFrameSource_TypedReads_MatchBoxedFormatting()
        {
            var source = new DataFrameSource(CreateFrame());

            Assert.Equal(30.ToString(), ReadCell(source, 0, 0));
            Assert.Equal(120.0.ToString(), ReadCell(source, 1, 1));
            Assert.Equal((-3.5).ToString(), ReadCell(source, 2, 1));
            Assert.Equal(new DateTime(2025, 1, 1).ToString(), ReadCell(source, 1, 2));
            Assert.Equal("a", ReadCell(source, 1, 3));

            // Many reads in sequence remain independent.
            var captured = new List<string>();
            for (int pass = 0; pass < 10; pass++)
            {
                for (int r = 0; r < 3; r++) captured.Add(ReadCell(source, r, 0));
            }
            for (int i = 0; i < captured.Count; i++)
            {
                Assert.Equal(new[] { "30", "10", "20" }[i % 3], captured[i]);
            }
        }

        [Fact]
        public void DataFrameSource_DisplayFormat_UsesCurrentCultureFormatSpecifier()
        {
            var df = CreateFrame();
            var source = new DataFrameSource(df, new[]
            {
                new ZeroColumn("Power", "Power") { DisplayFormat = "N1" },
                new ZeroColumn("Id", "Id") { DisplayFormat = "D5" }
            });

            Assert.Equal(45.25.ToString("N1", CultureInfo.CurrentCulture), ReadCell(source, 0, 0));
            Assert.Equal("00030", ReadCell(source, 0, 1));
        }

        [Fact]
        public void DataFrameSource_TypedSort_OrdersNumericDateAndText()
        {
            var source = new DataFrameSource(CreateFrame());

            Assert.True(source.CompareRows(1, 0, 0) < 0);  // 10 < 30
            Assert.True(source.CompareRows(0, 2, 0) > 0);  // 30 > 20
            Assert.True(source.CompareRows(2, 0, 1) < 0);  // -3.5 < 45.25
            Assert.True(source.CompareRows(1, 0, 2) < 0);  // 2025 < 2026
            Assert.Equal(0, source.CompareRows(1, 1, 1));

            var order = new List<int> { 0, 1, 2 };
            order.Sort((a, b) => source.CompareRows(a, b, 0));
            Assert.Equal(new[] { 1, 2, 0 }, order);
        }

        [Fact]
        public void DataFrameSource_NullsAndEdits_StayConsistentWithTypedPath()
        {
            var df = CreateFrame();
            var source = new DataFrameSource(df);

            Assert.True(source.SetCellValue(0, 0, "5"));
            Assert.Equal("5", ReadCell(source, 0, 0));
            Assert.True(source.CompareRows(0, 1, 0) < 0); // 5 < 10

            Assert.True(source.SetCellValue(2, 1, string.Empty)); // set null
            Assert.Equal(string.Empty, ReadCell(source, 2, 1));
            Assert.True(source.CompareRows(2, 0, 1) < 0);  // null first
            Assert.True(source.CompareRows(0, 2, 1) > 0);
        }

        // ==========================================
        // ZeroAnimationClock
        // ==========================================

        private static object? GetClockTimer()
        {
            var field = typeof(ZeroAnimationClock).GetField("_timer", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.NotNull(field);
            return field!.GetValue(null);
        }

        [Fact]
        public void ZeroAnimationClock_SettingTargetFpsWhileRunning_NeverSpawnsParallelTimer()
        {
            int originalFps = ZeroAnimationClock.TargetFps;
            int frames = 0;
            Action<double, long> callback = (dt, frame) => Interlocked.Increment(ref frames);
            var sub = ZeroAnimationClock.Subscribe(callback);
            try
            {
                Assert.True(ZeroAnimationClock.IsRunning);

                ZeroAnimationClock.TargetFps = 120;
                Assert.Null(GetClockTimer());

                ZeroAnimationClock.TargetFps = 60;
                Assert.Null(GetClockTimer());

                using (ZeroAnimationClock.BoostTargetFps(144))
                {
                    Assert.Null(GetClockTimer());
                }
                Assert.Null(GetClockTimer());

                // The runtime Animation cycle remains the single tick source and still delivers frames.
                Assert.True(WaitUntil(() => Volatile.Read(ref frames) >= 2), "Animation frames should keep ticking from the runtime cycle.");
                Assert.Null(GetClockTimer());
            }
            finally
            {
                sub.Dispose();
                ZeroAnimationClock.TargetFps = originalFps;
            }

            Assert.Null(GetClockTimer());
        }

        // ==========================================
        // ZeroRuntime idle discipline
        // ==========================================

        [Fact]
        public void ZeroRuntime_RealTime_ParksWhenIdle_AndWakesOnDemand()
        {
            using var runtime = new ZeroRuntime("Wave1IdleTest", RuntimeMode.RealTime);
            runtime.Start();
            try
            {
                Assert.True(WaitUntil(() => runtime.IsIdle), "Runtime without listeners must park.");

                Thread.Sleep(60);
                Assert.True(runtime.IsIdle);
                Assert.False(runtime.IsHighResolutionTimerActive);
                Assert.Equal(0, runtime.GetCycleStats(RuntimeCycle.Ui).CycleCount);
                Assert.Equal(0, runtime.GetCycleStats(RuntimeCycle.Animation).CycleCount);
                Assert.Equal(0, runtime.GetCycleStats(RuntimeCycle.Plc).CycleCount);

                int ticks = 0;
                runtime.SetCycleInterval(RuntimeCycle.Logic, TimeSpan.FromMilliseconds(5));
                var sub = runtime.Register(RuntimeCycle.Logic, () => Interlocked.Increment(ref ticks));

                Assert.True(WaitUntil(() => Volatile.Read(ref ticks) >= 3), "Registration must wake the parked runtime.");
                Assert.False(runtime.IsIdle);

                // Only the cycle with work executes; empty cycles stay untouched.
                Assert.Equal(0, runtime.GetCycleStats(RuntimeCycle.Animation).CycleCount);
                Assert.Equal(0, runtime.GetCycleStats(RuntimeCycle.Ui).CycleCount);

                sub.Dispose();
                Assert.True(WaitUntil(() => runtime.IsIdle), "Runtime must park again after the last listener leaves.");
                Assert.False(runtime.IsHighResolutionTimerActive);

                int afterIdle = Volatile.Read(ref ticks);
                Thread.Sleep(50);
                Assert.Equal(afterIdle, Volatile.Read(ref ticks));
            }
            finally
            {
                runtime.Stop();
            }

            Assert.False(runtime.IsRunning);
            Assert.False(runtime.IsHighResolutionTimerActive);
        }

        [Fact]
        public void ZeroRuntime_StopWhileIdle_ReturnsPromptly()
        {
            using var runtime = new ZeroRuntime("Wave1IdleStopTest", RuntimeMode.RealTime);
            runtime.Start();
            Assert.True(WaitUntil(() => runtime.IsIdle));

            var sw = System.Diagnostics.Stopwatch.StartNew();
            runtime.Stop();
            sw.Stop();

            Assert.False(runtime.IsRunning);
            Assert.True(sw.ElapsedMilliseconds < 450, $"Stop took {sw.ElapsedMilliseconds} ms");
        }

        [Fact]
        public void ZeroRuntime_VirtualTime_StillExecutesEveryEnabledCycle()
        {
            using var runtime = new ZeroRuntime("Wave1VirtualTest", RuntimeMode.VirtualTime);
            runtime.Start();
            runtime.Step(TimeSpan.FromMilliseconds(1000));

            // Virtual-time determinism is unchanged by the real-time idle discipline.
            Assert.True(runtime.GetCycleStats(RuntimeCycle.Cleanup).CycleCount >= 1);
            Assert.True(runtime.GetCycleStats(RuntimeCycle.Plc).CycleCount >= 1);
        }

        // ==========================================
        // AsyncVirtualGridSource<T>
        // ==========================================

        private static AsyncVirtualGridSource<int> CreateAsyncSource(int maxCachedChunks, List<int>? fetchLog = null)
        {
            return new AsyncVirtualGridSource<int>(
                totalRowCount: 1000,
                totalColumnCount: 1,
                fetchFunc: (start, count, ct) =>
                {
                    if (fetchLog != null)
                    {
                        lock (fetchLog) fetchLog.Add(start);
                    }
                    var items = new int[count];
                    for (int i = 0; i < count; i++) items[i] = start + i;
                    return Task.FromResult<IReadOnlyList<int>>(items);
                },
                valueExtractor: (item, col) => item.ToString(CultureInfo.InvariantCulture),
                chunkSize: 10,
                maxCachedChunks: maxCachedChunks);
        }

        private static void LoadChunk(AsyncVirtualGridSource<int> source, int chunkIndex)
        {
            int row = chunkIndex * source.ChunkSize;
            source.Prefetch(row, 1);
            Assert.True(WaitUntil(() => source.IsRowCached(row)), $"Chunk {chunkIndex} did not load.");
        }

        [Fact]
        public void AsyncVirtualGridSource_LruCache_StaysBoundedAndEvictsLeastRecentlyUsed()
        {
            var source = CreateAsyncSource(maxCachedChunks: 3);
            Assert.Equal(3, source.MaxCachedChunks);

            LoadChunk(source, 0);
            LoadChunk(source, 1);
            LoadChunk(source, 2);
            Assert.Equal(3, source.CachedChunkCount);

            // Touch chunk 0 so chunk 1 becomes least recently used.
            Assert.Equal("5", ReadCell(source, 5, 0));

            LoadChunk(source, 3);
            Assert.Equal(3, source.CachedChunkCount);
            Assert.Equal(1, source.EvictionCount);
            Assert.True(source.IsRowCached(0));
            Assert.False(source.IsRowCached(10));
            Assert.True(source.IsRowCached(20));
            Assert.True(source.IsRowCached(30));

            // Long scroll session: cache never exceeds the bound.
            for (int c = 4; c < 40; c++)
            {
                LoadChunk(source, c);
                Assert.True(source.CachedChunkCount <= 3);
            }
            Assert.Equal(3, source.CachedChunkCount);
            Assert.Equal("395", ReadCell(source, 395, 0));
        }

        [Fact]
        public void AsyncVirtualGridSource_DefaultConstructor_IsBoundedAndServesRows()
        {
            var source = new AsyncVirtualGridSource<int>(
                500, 1,
                (start, count, ct) => Task.FromResult<IReadOnlyList<int>>(new int[count]),
                (item, col) => "x",
                chunkSize: 10);

            Assert.Equal(AsyncVirtualGridSource<int>.DefaultMaxCachedChunks, source.MaxCachedChunks);
            Assert.Equal("...", ReadCell(source, 0, 0));
            Assert.True(WaitUntil(() => source.IsRowCached(0)));
            Assert.Equal("x", ReadCell(source, 0, 0));
        }

        [Fact]
        public void AsyncVirtualGridSource_PrefetchToken_IsPropagatedAndCancelsFetch()
        {
            var tokenSeen = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
            var cancelObserved = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            int fetchCount = 0;
            int loadedEvents = 0;

            var source = new AsyncVirtualGridSource<int>(
                100, 1,
                async (start, count, ct) =>
                {
                    int n = Interlocked.Increment(ref fetchCount);
                    if (n == 1)
                    {
                        tokenSeen.TrySetResult(ct);
                        try
                        {
                            await Task.Delay(Timeout.Infinite, ct).ConfigureAwait(false);
                        }
                        catch (OperationCanceledException)
                        {
                            cancelObserved.TrySetResult(true);
                            throw;
                        }
                    }
                    return new int[count];
                },
                (item, col) => "v",
                chunkSize: 10,
                maxCachedChunks: 4);
            source.ChunkLoaded += (s, e) => Interlocked.Increment(ref loadedEvents);

            using var cts = new CancellationTokenSource();
            source.Prefetch(0, 5, cts.Token);

            Assert.True(tokenSeen.Task.Wait(WaitBudget));
            Assert.True(tokenSeen.Task.Result.CanBeCanceled, "Fetch must receive a cancellable token, not CancellationToken.None.");

            cts.Cancel();
            Assert.True(cancelObserved.Task.Wait(WaitBudget), "Caller cancellation must reach the fetch delegate.");

            // Cancelled fetch is not cached and does not raise ChunkLoaded; the pending slot is released.
            Assert.False(source.IsRowCached(0));
            Assert.True(WaitUntil(() =>
            {
                ReadCell(source, 0, 0); // re-request
                return Volatile.Read(ref fetchCount) >= 2;
            }));
            Assert.True(WaitUntil(() => source.IsRowCached(0)));
            Assert.Equal("v", ReadCell(source, 0, 0));
        }

        [Fact]
        public void AsyncVirtualGridSource_ClearCache_CancelsInFlightFetchAndDiscardsResult()
        {
            var tokenSeen = new TaskCompletionSource<CancellationToken>(TaskCreationOptions.RunContinuationsAsynchronously);
            var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

            var source = new AsyncVirtualGridSource<int>(
                100, 1,
                async (start, count, ct) =>
                {
                    tokenSeen.TrySetResult(ct);
                    await release.Task.ConfigureAwait(false);
                    return new int[count];
                },
                (item, col) => "v",
                chunkSize: 10);

            Assert.Equal("...", ReadCell(source, 0, 0));
            Assert.True(tokenSeen.Task.Wait(WaitBudget));
            var token = tokenSeen.Task.Result;
            Assert.True(token.CanBeCanceled);

            source.ClearCache();
            Assert.True(token.IsCancellationRequested, "ClearCache must cancel in-flight fetches.");

            // The fetch ignores the token and completes anyway; its stale result must be discarded.
            release.TrySetResult(true);
            Thread.Sleep(100);
            Assert.False(source.IsRowCached(0));
            Assert.Equal(0, source.CachedChunkCount);
        }

        // ==========================================
        // ZeroTagEngine
        // ==========================================

        [Fact]
        public void ZeroTagEngine_ConcurrentRegistration_ProducesUniqueStableIds()
        {
            string prefix = "Wave1/Reg/" + Guid.NewGuid().ToString("N") + "/";
            const int threads = 8;
            const int perThread = 200;
            var ids = new int[threads * perThread];

            Parallel.For(0, threads, t =>
            {
                for (int i = 0; i < perThread; i++)
                {
                    // Every thread registers the same path set to force contention.
                    int id = ZeroTagEngine.GetOrRegisterTag(prefix + i);
                    ids[t * perThread + i] = id;
                }
            });

            for (int i = 0; i < perThread; i++)
            {
                int expected = ids[i];
                for (int t = 1; t < threads; t++)
                {
                    Assert.Equal(expected, ids[t * perThread + i]);
                }
                Assert.Equal(prefix + i, ZeroTagEngine.GetTagPath(expected), StringComparer.OrdinalIgnoreCase);
            }

            var distinct = new HashSet<int>();
            for (int i = 0; i < perThread; i++) distinct.Add(ids[i]);
            Assert.Equal(perThread, distinct.Count);
        }

        [Fact]
        public void ZeroTagEngine_ConcurrentUpdates_DeliverEveryUpdateAndKeepLatestValue()
        {
            string prefix = "Wave1/Upd/" + Guid.NewGuid().ToString("N") + "/";
            const int threads = 8;
            const int perThread = 500;

            string sharedPath = prefix + "Shared";
            int sharedId = ZeroTagEngine.GetOrRegisterTag(sharedPath);
            int received = 0;
            using var sub = ZeroTagEngine.Subscribe(sharedPath, tag => Interlocked.Increment(ref received));

            var ownIds = new int[threads];
            for (int t = 0; t < threads; t++) ownIds[t] = ZeroTagEngine.GetOrRegisterTag(prefix + "Own" + t);

            Parallel.For(0, threads, t =>
            {
                for (int i = 0; i < perThread; i++)
                {
                    Assert.True(ZeroTagEngine.SetNumeric(sharedId, t * 10_000 + i, dispatchUi: false));
                    ZeroTagEngine.SetNumeric(ownIds[t], i, dispatchUi: false);
                    ZeroTagEngine.SetBoolean(ownIds[t], i % 2 == 0, dispatchUi: false);
                    ZeroTagEngine.SetNumeric(ownIds[t], i, dispatchUi: false);
                }
            });

            Assert.Equal(threads * perThread, Volatile.Read(ref received));

            for (int t = 0; t < threads; t++)
            {
                var tag = ZeroTagEngine.GetTag(ownIds[t]);
                Assert.NotNull(tag);
                Assert.Equal((double)(perThread - 1), Assert.IsType<double>(tag!.Value));
                Assert.Equal(ScadaQuality.Good, tag.Quality);
            }

            var shared = ZeroTagEngine.GetTag(sharedPath);
            Assert.NotNull(shared);
            Assert.IsType<double>(shared!.Value);
        }

        [Fact]
        public void ZeroTagEngine_UnobservedUpdates_MaterializeLazyStableSnapshots()
        {
            string path = "Wave1/Lazy/" + Guid.NewGuid().ToString("N");
            int id = ZeroTagEngine.GetOrRegisterTag(path);

            Assert.Null(ZeroTagEngine.GetTag(id));

            long ts = new DateTimeOffset(2026, 12, 26, 1, 2, 3, TimeSpan.Zero).ToUnixTimeMilliseconds();
            Assert.True(ZeroTagEngine.SetNumeric(id, 12.5, ScadaQuality.Uncertain, ts, dispatchUi: false));

            var first = ZeroTagEngine.GetTag(id);
            var second = ZeroTagEngine.GetTag(path);
            Assert.NotNull(first);
            Assert.Same(first, second);
            Assert.Equal(12.5, first!.GetValue<double>());
            Assert.Equal(ScadaQuality.Uncertain, first.Quality);
            Assert.Equal(DateTimeOffset.FromUnixTimeMilliseconds(ts).UtcDateTime, first.Timestamp);
            Assert.Equal(path, first.TagPath, StringComparer.OrdinalIgnoreCase);

            Assert.True(ZeroTagEngine.SetBoolean(id, true, dispatchUi: false));
            var boolTag = ZeroTagEngine.GetTag(id);
            Assert.NotSame(first, boolTag);
            Assert.True(Assert.IsType<bool>(boolTag!.Value));

            Assert.True(ZeroTagEngine.SetTagValue(path, "text-value", dispatchUi: false));
            Assert.Equal("text-value", ZeroTagEngine.GetTag(id)!.Value);
        }

        [Fact]
        public void ZeroTagEngine_Deadband_SuppressesSmallNumericChanges()
        {
            string path = "Wave1/Deadband/" + Guid.NewGuid().ToString("N");
            int id = ZeroTagEngine.GetOrRegisterTag(path);
            ZeroTagEngine.SetDeadband(path, 1.0);

            Assert.True(ZeroTagEngine.SetNumeric(id, 10.0, dispatchUi: false));
            Assert.False(ZeroTagEngine.SetNumeric(id, 10.5, dispatchUi: false));
            Assert.True(ZeroTagEngine.SetNumeric(id, 11.5, dispatchUi: false));
            Assert.Equal(11.5, ZeroTagEngine.GetTag(id)!.GetValue<double>());
        }

        // ==========================================
        // ZeroTelemetryBus
        // ==========================================

        [Fact]
        public void ZeroTelemetryBus_ConcurrentSubscribeUnsubscribe_DuringPublish_IsRaceFree()
        {
            var bus = new ZeroTelemetryBus("Wave1Bus");
            const string topic = "wave1.topic";
            const int published = 20_000;

            int stableReceived = 0;
            using var stable = bus.Subscribe<int>(topic, _ => Interlocked.Increment(ref stableReceived));

            int churnErrors = 0;
            using var stop = new CancellationTokenSource();

            var churners = new Task[4];
            for (int c = 0; c < churners.Length; c++)
            {
                churners[c] = Task.Run(() =>
                {
                    try
                    {
                        while (!stop.IsCancellationRequested)
                        {
                            var token = bus.Subscribe<int>(topic, _ => { });
                            token.Dispose();
                            token.Dispose(); // idempotent
                        }
                    }
                    catch
                    {
                        Interlocked.Increment(ref churnErrors);
                    }
                });
            }

            var publishers = new Task[2];
            for (int p = 0; p < publishers.Length; p++)
            {
                publishers[p] = Task.Run(() =>
                {
                    for (int i = 0; i < published / 2; i++)
                    {
                        bus.Publish(topic, i);
                    }
                });
            }

            Assert.True(Task.WaitAll(publishers, WaitBudget));
            stop.Cancel();
            Assert.True(Task.WaitAll(churners, WaitBudget));

            Assert.Equal(0, churnErrors);
            Assert.Equal(published, Volatile.Read(ref stableReceived));
            Assert.Equal(1, bus.GetTopicSubscriberCount(topic));

            stable.Dispose();
            Assert.Equal(0, bus.GetTopicSubscriberCount(topic));

            // Re-subscribing after the topic emptied still works.
            int late = 0;
            using (bus.Subscribe<int>(topic, _ => late++))
            {
                bus.Publish(topic, 1);
            }
            Assert.Equal(1, late);
        }

        [Fact]
        public void ZeroTelemetryBus_UnsubscribeDuringDispatch_DoesNotSkipOrThrow()
        {
            var bus = new ZeroTelemetryBus("Wave1BusReentrant");
            const string topic = "wave1.reentrant";
            var log = new List<string>();
            IDisposable? first = null;

            first = bus.Subscribe<string>(topic, msg =>
            {
                log.Add("first:" + msg);
                first!.Dispose(); // unsubscribe self while the bus is iterating
            });
            using var second = bus.Subscribe<string>(topic, msg => log.Add("second:" + msg));

            bus.Publish(topic, "a");
            bus.Publish(topic, "b");

            Assert.Equal(new[] { "first:a", "second:a", "second:b" }, log);
        }

        [Fact]
        public void ZeroTelemetryBus_BatchHandlers_ConcurrentChurnDuringPublish()
        {
            var bus = new ZeroTelemetryBus("Wave1BatchBus");
            int stableBatches = 0;
            using var stable = bus.SubscribeUpdates(batch => Interlocked.Increment(ref stableBatches));

            using var stop = new CancellationTokenSource();
            var churn = Task.Run(() =>
            {
                while (!stop.IsCancellationRequested)
                {
                    bus.SubscribeUpdates(batch => { }).Dispose();
                }
            });

            var update = default(TagUpdate);
            for (int i = 0; i < 5000; i++)
            {
                bus.Publish(in update);
            }

            stop.Cancel();
            Assert.True(churn.Wait(WaitBudget));
            Assert.Equal(5000, Volatile.Read(ref stableBatches));
            Assert.Equal(1, bus.BatchSubscriberCount);
        }
    }
}
