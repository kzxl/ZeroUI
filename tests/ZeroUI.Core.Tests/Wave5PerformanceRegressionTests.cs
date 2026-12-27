using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using Xunit;
using ZeroUI.Core.Common;
using ZeroUI.Core.Data;
using ZeroUI.Core.DataGrid;
using ZeroUI.Core.Runtime;
using ZeroUI.Core.Virtualization;

namespace ZeroUI.Core.Tests
{
    public class Wave5PerformanceRegressionTests
    {
        private sealed class PerfRow
        {
            public int Id { get; set; }
            public string Name { get; set; } = string.Empty;
            public double Score { get; set; }
            public string Category { get; set; } = string.Empty;
        }

        private static ListSource<PerfRow> CreateSource(int count)
        {
            var items = new List<PerfRow>(count);
            for (int i = 0; i < count; i++)
            {
                items.Add(new PerfRow
                {
                    Id = i,
                    Name = $"Item-{i}",
                    Score = (i * 37) % 1000,
                    Category = (i & 3) == 0 ? "Alpha" : ((i & 3) == 1 ? "Beta" : "Gamma")
                });
            }

            var cols = new[]
            {
                new ZeroColumn("Id", "Id", 80),
                new ZeroColumn("Name", "Name", 140),
                new ZeroColumn("Score", "Score", 100),
                new ZeroColumn("Category", "Category", 100)
            };

            return new ListSource<PerfRow>(items, cols);
        }

        [Fact]
        public void Gate1_100kRowFilterAndSortThroughput_WithinBudget()
        {
            const int rowCount = 100_000;
            var source = CreateSource(rowCount);
            var map = new RowIndexMap(rowCount);
            var filter = ParsedGridFilter.Parse(">=500");

            // Warm-up
            var warmBuf = new CellValueBuffer();
            source.GetCellValue(0, 2, ref warmBuf);
            _ = GridFilterEngine.Matches(warmBuf.Text, in filter);

            var sw = Stopwatch.StartNew();
            map.Filter(rowIdx =>
            {
                var buf = new CellValueBuffer();
                source.GetCellValue(rowIdx, 2, ref buf);
                return GridFilterEngine.Matches(buf.Text, in filter);
            }, rowCount);
            int filteredCount = map.ActiveCount;

            map.Sort((a, b) =>
            {
                double sa = (a * 37) % 1000;
                double sb = (b * 37) % 1000;
                return sb.CompareTo(sa);
            });
            sw.Stop();

            Assert.True(filteredCount > 45_000 && filteredCount < 55_000, $"Unexpected filtered count: {filteredCount}");
            Assert.True(sw.ElapsedMilliseconds < 2500, $"100k filter+sort exceeded budget: {sw.ElapsedMilliseconds} ms");
        }

        [Fact]
        public void Gate2_HotPathCellReadAndSummaryAllocationBudget_Bounded()
        {
            const int rowCount = 10_000;
            var source = CreateSource(rowCount);
            var buf = new CellValueBuffer();

            // Warm-up JIT and caches
            for (int i = 0; i < 64; i++)
            {
                buf.Reset();
                source.GetCellValue(i, 2, ref buf);
            }
            _ = GridSummaryEngine.ComputeSingleColumnSummary(source, 2, SummaryType.Sum, null, null, rowCount, rowCount);

            long before = GC.GetAllocatedBytesForCurrentThread();
            double checksum = 0;
            for (int i = 0; i < rowCount; i++)
            {
                buf.Reset();
                source.GetCellValue(i, 2, ref buf);
                if (GridSummaryEngine.TryParseNumericSpan(buf.Text, out double v))
                {
                    checksum += v;
                }
            }
            long after = GC.GetAllocatedBytesForCurrentThread();
            long bytesPerCell = (after - before) / rowCount;

            Assert.True(checksum > 0);
            Assert.True(bytesPerCell <= 64, $"Hot-path cell read allocated {bytesPerCell} bytes/cell (budget <= 64).");
        }

        [Fact]
        public void Gate3_ViewportScrollLatency_SubMillisecondPerFrame()
        {
            var colWidths = new[] { 80, 140, 120, 100, 160, 90, 110, 130, 100, 150 };
            const int iterations = 1000;
            int totalVisible = 0;

            var warm = VirtualViewport2D.ComputeUniform(0, 0, 1280, 720, 28, 1_000_000, colWidths, colWidths.Length);
            Assert.True(warm.VisibleRowCount > 0);

            var sw = Stopwatch.StartNew();
            for (int i = 0; i < iterations; i++)
            {
                var range = VirtualViewport2D.ComputeUniform(
                    scrollX: (i * 7) % 300,
                    scrollY: i * 1900,
                    viewportWidth: 1280,
                    viewportHeight: 720,
                    defaultRowHeight: 28,
                    totalRows: 1_000_000,
                    columnWidths: colWidths,
                    totalCols: colWidths.Length);
                totalVisible += range.VisibleRowCount;
            }
            sw.Stop();

            Assert.True(totalVisible > 0);
            Assert.True(sw.ElapsedMilliseconds < 100, $"1,000 viewport computations took {sw.ElapsedMilliseconds} ms (budget < 100 ms).");
        }

        [Fact]
        public void Gate4_IdleZeroRuntime_NoCallbacksWhenUnsubscribed()
        {
            int callbacks = 0;
            using var runtime = new ZeroRuntime("Wave5IdleGate", RuntimeMode.RealTime);
            var sub = runtime.Register(RuntimeCycle.Animation, () => Interlocked.Increment(ref callbacks));
            sub.Dispose();

            runtime.Start();
            Thread.Sleep(80);
            runtime.Stop();

            Assert.Equal(0, Volatile.Read(ref callbacks));
        }
    }
}
