using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Xunit;
using ZeroUI.Core.Common;
using ZeroUI.Core.Data;
using ZeroUI.Core.DataGrid;
using ZeroUI.Core.Process;

namespace ZeroUI.Core.Tests
{
    public class Wave3CoreEnginesTests
    {
        private sealed class MatrixVirtualSource : IZeroVirtualSource
        {
            private readonly string[,] _data;

            public MatrixVirtualSource(string[,] data) => _data = data;

            public int TotalRowCount => _data.GetLength(0);
            public int TotalColumnCount => _data.GetLength(1);

            public void GetCellValue(int rowIndex, int columnIndex, ref CellValueBuffer buffer)
            {
                buffer.Reset();
                buffer.Text = _data[rowIndex, columnIndex].AsSpan();
            }
        }

        [Fact]
        public void GridFilterEngine_NumericAndSubstringOperators_MatchCorrectly()
        {
            var gt = ParsedGridFilter.Parse("> 100");
            Assert.True(gt.IsNumeric);
            Assert.True(GridFilterEngine.Matches("$1,250.50".AsSpan(), gt));
            Assert.False(GridFilterEngine.Matches("99 pcs".AsSpan(), gt));

            var lte = ParsedGridFilter.Parse("<=50");
            Assert.True(GridFilterEngine.Matches("50".AsSpan(), lte));
            Assert.False(GridFilterEngine.Matches("50.1".AsSpan(), lte));

            var eq = ParsedGridFilter.Parse("= 42");
            Assert.True(GridFilterEngine.Matches("42.00000".AsSpan(), eq));

            var text = ParsedGridFilter.Parse("line a");
            Assert.False(text.IsNumeric);
            Assert.True(GridFilterEngine.Matches("Assembly Line A1".AsSpan(), text));
            Assert.False(GridFilterEngine.Matches("Assembly Line B".AsSpan(), text));
        }

        [Fact]
        public void GridSummaryEngine_ComputesBatchAndHandlesCancellation()
        {
            var src = new MatrixVirtualSource(new[,]
            {
                { "A", "1,000" },
                { "B", "2000" },
                { "C", "3,000" },
                { "D", "n/a" }
            });

            var specs = new[]
            {
                new GridSummaryColumnSpec(0, SummaryType.Count),
                new GridSummaryColumnSpec(1, SummaryType.Sum),
                new GridSummaryColumnSpec(1, SummaryType.Average, "avg:{0:F1}")
            };

            Assert.Equal("Min 1,000", GridSummaryEngine.ComputeSingleColumnSummary(src, 1, SummaryType.Min, null, null, 4, 4));
            Assert.Equal("Max 3,000", GridSummaryEngine.ComputeSingleColumnSummary(src, 1, SummaryType.Max, null, null, 4, 4));

            var results = GridSummaryEngine.ComputeBatchSummaries(src, new[] { 0, 1, 2 }, 3, 4, specs, CancellationToken.None);
            Assert.NotNull(results);
            Assert.Equal("Count: 3", results![0]);
            Assert.Equal("avg:2000.0", results[1]);

            using var cts = new CancellationTokenSource();
            cts.Cancel();
            Assert.Null(GridSummaryEngine.ComputeBatchSummaries(src, null, 4, 4, specs, cts.Token));
        }

        [Fact]
        public void GridLayoutSerializer_JsonAndXml_RoundTripReordersAndClamps()
        {
            var sourceCols = new List<ZeroColumn>
            {
                new ZeroColumn("OrderId", "Order ID", 120) { IsPinned = true, SortOrder = SortDirection.Descending },
                new ZeroColumn("Total", "Total", 9999) { IsVisible = false, MinWidth = 40, MaxWidth = 300 }
            };

            string json = GridLayoutSerializer.SerializeToJson(sourceCols);
            var targetCols = new List<ZeroColumn>
            {
                new ZeroColumn("Total", "Total", 100) { MinWidth = 40, MaxWidth = 300 },
                new ZeroColumn("OrderId", "Order ID", 80),
                new ZeroColumn("Extra", "Extra", 75)
            };

            Assert.True(GridLayoutSerializer.ApplyFromJson(json, targetCols));
            Assert.Equal("OrderId", targetCols[0].FieldName);
            Assert.True(targetCols[0].IsPinned);
            Assert.Equal(SortDirection.Descending, targetCols[0].SortOrder);
            Assert.Equal(300, targetCols[1].Width);
            Assert.False(targetCols[1].IsVisible);
            Assert.Equal("Extra", targetCols[2].FieldName);

            using var ms = new MemoryStream();
            GridLayoutSerializer.SerializeToXml(ms, sourceCols);
            ms.Position = 0;

            var xmlTarget = new List<ZeroColumn>
            {
                new ZeroColumn("Total", "Total", 100) { MinWidth = 40, MaxWidth = 300 },
                new ZeroColumn("OrderId", "Order ID", 80)
            };
            Assert.True(GridLayoutSerializer.ApplyFromXml(ms, xmlTarget));
            Assert.Equal("OrderId", xmlTarget[0].FieldName);
            Assert.Equal(300, xmlTarget[1].Width);
        }

        [Fact]
        public void ProcessMapEngine_PortsTransformsAndZoomToFit()
        {
            var node = new ProcessFlowNode { X = 100, Y = 200, Width = 160, Height = 80 };
            var right = ProcessMapEngine.GetPortLocation(node, ProcessPortPosition.Right);
            Assert.Equal(260, right.X);
            Assert.Equal(240, right.Y);

            var screen = ProcessMapEngine.WorldToScreen(50, 100, 10, 20, 2.0);
            Assert.Equal(110, screen.X);
            Assert.Equal(220, screen.Y);

            var world = ProcessMapEngine.ScreenToWorld(screen.X, screen.Y, 10, 20, 2.0);
            Assert.Equal(50, world.X, 6);
            Assert.Equal(100, world.Y, 6);

            var def = new ProcessFlowDefinition();
            def.Nodes.Add(node);
            var bounds = ProcessMapEngine.ComputeContentBounds(def, padding: 20);
            var (zoom, panX, panY) = ProcessMapEngine.ComputeZoomToFit(bounds, 400, 300);
            Assert.InRange(zoom, 0.25, 2.0);
            Assert.True(double.IsFinite(panX) && double.IsFinite(panY));
        }
    }
}
