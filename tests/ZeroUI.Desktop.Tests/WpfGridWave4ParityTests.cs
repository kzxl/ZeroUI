using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Xunit;
using ZeroUI.Core.Data;
using ZeroUI.Wpf.DataGrid;

namespace ZeroUI.Desktop.Tests
{
    public class WpfGridWave4ParityTests
    {
        private sealed class SampleRow
        {
            public string Name { get; set; } = string.Empty;
            public string Status { get; set; } = string.Empty;
            public string Notes { get; set; } = string.Empty;
        }

        private static ZGrid CreateGrid()
        {
            var grid = new ZGrid();
            grid.Columns.Add(new ZeroColumn("Name", "Name", 140));
            grid.Columns.Add(new ZeroColumn("Status", "Status", 100));
            grid.Columns.Add(new ZeroColumn("Notes", "Notes", 200));
            grid.ItemsSource = new List<SampleRow>
            {
                new SampleRow { Name = "Pump-1", Status = "Open", Notes = "Inspect bearing" },
                new SampleRow { Name = "Valve-2", Status = "Closed", Notes = "Nominal" },
                new SampleRow { Name = "Pump-3", Status = "Open", Notes = "Schedule flush" }
            };
            return grid;
        }

        [Fact]
        public void WpfZGrid_Wave4ParityFeatures_WorkEndToEnd()
        {
            Exception? error = null;
            var t = new Thread(() =>
            {
                try
                {
                    var grid = CreateGrid();

                    // SuspendUpdate
                    Assert.False(grid.IsUpdating);
                    grid.BeginUpdate();
                    grid.BeginUpdate();
                    Assert.True(grid.IsUpdating);
                    grid.EndUpdate();
                    Assert.True(grid.IsUpdating);
                    grid.EndUpdate();
                    Assert.False(grid.IsUpdating);

                    // Layout JSON & XML round-trip
                    grid.Columns[0].Width = 222;
                    grid.Columns[1].IsPinned = true;
                    string json = grid.SaveLayoutToJson();
                    string xml = grid.SaveLayoutToXml();
                    grid.Columns[0].Width = 80;
                    grid.Columns[1].IsPinned = false;
                    Assert.True(grid.RestoreLayoutFromJson(json));
                    Assert.Equal(222, grid.Columns[0].Width);
                    Assert.True(grid.Columns[1].IsPinned);
                    grid.Columns[0].Width = 90;
                    Assert.True(grid.RestoreLayoutFromXml(xml));
                    Assert.Equal(222, grid.Columns[0].Width);

                    // FindPanel
                    grid.ShowFindPanel();
                    Assert.True(grid.IsFindPanelVisible);
                    grid.FindQuery = "Pump";
                    Assert.Equal(2, grid.FindMatchCount);
                    Assert.True(grid.FindNext());
                    Assert.Equal(0, grid.CurrentFindMatchRow);
                    Assert.True(grid.FindNext());
                    Assert.Equal(2, grid.CurrentFindMatchRow);
                    Assert.True(grid.FindPrevious());
                    Assert.Equal(0, grid.CurrentFindMatchRow);
                    grid.HideFindPanel();
                    Assert.False(grid.IsFindPanelVisible);

                    // FilterPanel
                    grid.ShowFilterPanel = true;
                    grid.SetColumnFilter(1, "Open");
                    grid.RefreshFilterPanelSummary();
                    Assert.Contains("Status: Open", grid.FilterSummaryText);
                    grid.ClearFilters();
                    Assert.Equal("No active filters", grid.FilterSummaryText);

                    // Unbound column (expression + event)
                    grid.Columns.Add(new ZeroColumn("Summary", "Summary", 180)
                    {
                        IsUnbound = true,
                        UnboundExpression = "{Name} [{Status}]"
                    });
                    Assert.Equal("Pump-1 [Open]", grid.GetModelCellDisplayText(0, 3));
                    grid.CustomUnboundColumnData += (s, e) =>
                    {
                        if (e.IsGet && e.ColumnIndex == 3) e.Value = $"EVT-{e.ModelRowIndex}";
                    };
                    Assert.Equal("EVT-1", grid.GetModelCellDisplayText(1, 3));

                    // FormatRules alias
                    Assert.Same(grid.ConditionalRules, grid.FormatRules);

                    // CustomDraw style events (verified via actual render pass)
                    int styleCalls = 0;
                    grid.RowStyle += (s, e) => styleCalls++;
                    grid.Measure(new System.Windows.Size(600, 300));
                    grid.Arrange(new System.Windows.Rect(0, 0, 600, 300));
                    var dv = new System.Windows.Media.DrawingVisual();
                    using (var dc = dv.RenderOpen())
                    {
                        var renderMethod = typeof(ZGrid).GetMethod("OnRender", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                        Assert.NotNull(renderMethod);
                        renderMethod!.Invoke(grid, new object[] { dc });
                    }
                    Assert.True(styleCalls > 0);

                    // NewItemRow
                    bool added = false;
                    grid.ShowNewItemRow = true;
                    grid.NewItemRowPosition = ZGridNewItemRowPosition.Top;
                    grid.NewItemRowCommitted += (s, e) => added = true;
                    Assert.True(grid.NewItemRowBandHeight > 0);
                    Assert.True(grid.ActivateNewItemRow());
                    Assert.True(added);

                    // RowPreview
                    grid.PreviewFieldName = "Notes";
                    Assert.True(grid.IsRowPreviewEnabled);
                    Assert.Equal("Inspect bearing", grid.GetRowPreviewText(0));

                    // EditForm create & commit
                    var form = grid.CreateEditForm(0);
                    Assert.NotNull(form);
                    bool committed = false;
                    grid.EditFormCommitted += (s, e) => committed = e.Values[0] == "Pump-1-Updated";
                    grid.CommitEditFormValues(0, new Dictionary<int, string> { [0] = "Pump-1-Updated" });
                    Assert.True(committed);

                    // CSV & PDF export
                    string csv = grid.ExportToCsvString();
                    Assert.Contains("Pump-1", csv);
                    Assert.Contains("Valve-2", csv);

                    string tmpPdf = Path.Combine(Path.GetTempPath(), $"zeroui-wpf-grid-{Guid.NewGuid():N}.pdf");
                    try
                    {
                        int pages = grid.ExportToPdfAsync(tmpPdf, "Wave4 Test").GetAwaiter().GetResult();
                        Assert.True(pages >= 1);
                        Assert.True(File.Exists(tmpPdf));
                        Assert.True(new FileInfo(tmpPdf).Length > 100);
                    }
                    finally
                    {
                        if (File.Exists(tmpPdf)) File.Delete(tmpPdf);
                    }
                }
                catch (Exception ex) { error = ex; }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();
            if (error != null) throw new Exception("WPF ZGrid Wave 4 parity test failed", error);
        }
    }
}
