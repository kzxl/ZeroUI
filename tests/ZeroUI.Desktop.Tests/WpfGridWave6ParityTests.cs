using System;
using System.Collections.Generic;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using Xunit;
using ZeroUI.Core.Common;
using ZeroUI.Core.Data;
using ZeroUI.Core.DataGrid;
using ZeroUI.Wpf.DataGrid;

namespace ZeroUI.Desktop.Tests
{
    public class WpfGridWave6ParityTests
    {
        private sealed class SampleItem
        {
            public string Code { get; set; } = string.Empty;
            public string Name { get; set; } = string.Empty;
            public double Score { get; set; }
        }

        private sealed class StubRepoItem : IRepositoryItem
        {
            public string EditorTypeName { get; set; } = "SpinEdit";
            public string FormatValue(object? rawValue) => rawValue?.ToString() ?? string.Empty;
            public bool ParseEditValue(ReadOnlySpan<char> text, out object? parsedValue)
            {
                parsedValue = text.ToString();
                return true;
            }
        }

        private static ZGrid CreateSampleGrid()
        {
            var grid = new ZGrid();
            grid.Columns.Add(new ZeroColumn("Code", "Code", 100));
            grid.Columns.Add(new ZeroColumn("Name", "Equipment Name", 120));
            grid.Columns.Add(new ZeroColumn("Score", "Score", 80));
            grid.ItemsSource = new List<SampleItem>
            {
                new SampleItem { Code = "EQ-001", Name = "Primary Coolant Centrifugal Pump Alpha", Score = 92 },
                new SampleItem { Code = "EQ-002", Name = "Valve", Score = 45 },
                new SampleItem { Code = "EQ-003", Name = "Compressor", Score = 15 }
            };
            return grid;
        }

        private static void InvokeRender(ZGrid grid, double w = 700, double h = 400)
        {
            grid.Measure(new Size(w, h));
            grid.Arrange(new Rect(0, 0, w, h));
            var dv = new DrawingVisual();
            using (var dc = dv.RenderOpen())
            {
                var method = typeof(ZGrid).GetMethod("OnRender", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                Assert.NotNull(method);
                method!.Invoke(grid, new object[] { dc });
            }
        }

        [Fact]
        public void WpfZGrid_CheckBoxSelector_AutoFilter_BestFit_CardView_MasterDetail_FormatRules_Work()
        {
            Exception? error = null;
            var thread = new Thread(() =>
            {
                try
                {
                    var grid = CreateSampleGrid();

                    // 1. CheckBox Selector Column
                    Assert.Equal(0, grid.GetLeadingGutterWidth());
                    grid.ShowCheckBoxSelectorColumn = true;
                    Assert.Equal(32, grid.GetLeadingGutterWidth());
                    grid.SelectionMode = ZeroGridSelectionMode.MultiRow;
                    grid.SelectAll();
                    Assert.Equal(3, grid.GetSelectedRowIndices().Count);
                    grid.ClearSelection();
                    Assert.Empty(grid.GetSelectedRowIndices());

                    // 2. AutoFilterRow
                    int baseTop = grid.TotalTopOffset;
                    grid.ShowAutoFilterRow = true;
                    Assert.Equal(baseTop + grid.AutoFilterRowHeight, grid.TotalTopOffset);
                    grid.ActivateAutoFilterCell(0);
                    Assert.True(grid.IsAutoFilterEditing);
                    InvokeRender(grid);
                    grid.HideAutoFilterEditor();
                    Assert.False(grid.IsAutoFilterEditing);

                    // 3. BestFit Columns
                    grid.Columns[1].Width = 60;
                    grid.BestFitColumn(1);
                    Assert.True(grid.Columns[1].Width > 100, $"Expected BestFit to widen column, got {grid.Columns[1].Width}");
                    grid.BestFitColumns();

                    // 4. Conditional Formatting (IconSet + DataBarColor + Stats)
                    grid.FormatRules.Add(new ConditionalFormattingRule
                    {
                        ColumnIndex = 2,
                        RuleType = ConditionalRuleType.DataBar,
                        MinScaleValue = 0,
                        MaxScaleValue = 100,
                        DataBarColor = 0xFF22AA44
                    });
                    grid.FormatRules.Add(new ConditionalFormattingRule
                    {
                        ColumnIndex = 2,
                        RuleType = ConditionalRuleType.IconSet,
                        IconSetStyle = FormatIconSetStyle.TrafficLights3,
                        MinScaleValue = 0,
                        MaxScaleValue = 100
                    });
                    grid.RefreshFormatRuleStats();
                    InvokeRender(grid);

                    // 5. Master-Detail inline rendering
                    grid.EnableMasterDetail = true;
                    Assert.True(grid.GetLeadingGutterWidth() > 32);
                    int childCalls = 0;
                    grid.MasterRowGetChildData += (s, e) =>
                    {
                        childCalls++;
                        e.Columns = new[] { "Step", "Status" };
                        e.Rows = new[] { new[] { "Inspect", "OK" } };
                    };
                    grid.ExpandMasterRow(0);
                    Assert.True(grid.IsMasterRowExpanded(0));
                    Assert.True(grid.CalculateTotalContentHeight() > 3 * 28);
                    InvokeRender(grid);
                    Assert.True(childCalls > 0);
                    grid.CollapseMasterRow(0);
                    Assert.False(grid.IsMasterRowExpanded(0));

                    // 6. CardView & TileView rendering
                    grid.ViewType = GridViewType.CardView;
                    grid.CardWidth = 220;
                    grid.CardHeight = 110;
                    grid.CardSpacing = 10;
                    InvokeRender(grid);
                    grid.ViewMode = GridViewType.TileView;
                    InvokeRender(grid);

                    // 7. RepositoryItem & CustomRowCellEdit hook
                    grid.ViewType = GridViewType.Table;
                    grid.Columns[2].ColumnEdit = new StubRepoItem();
                    bool repoHookFired = false;
                    grid.CustomRowCellEdit += (s, e) =>
                    {
                        repoHookFired = true;
                        e.RepositoryItem = new StubRepoItem { EditorTypeName = "SpinEdit" };
                    };
                    grid.StartEdit(0, 2);
                    Assert.True(repoHookFired);
                }
                catch (Exception ex) { error = ex; }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            if (error != null) throw new Exception("WPF ZGrid Wave 6 parity test failed", error);
        }
    }
}
