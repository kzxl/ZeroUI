using System;
using System.Drawing;
using System.Threading;
using System.Windows;
using Xunit;
using ZeroUI.Core.Data;
using WfGrid = ZeroUI.WinForms.DataGrid;
using WpfGrid = ZeroUI.Wpf.DataGrid;

namespace ZeroUI.Desktop.Tests
{
    public class GridColumnChooserDragDropTests
    {
        [Fact]
        public void GridColumnReorderMath_HandlesForward_Backward_End_AndExternalInsert()
        {
            Assert.Equal(2, GridColumnReorderMath.ComputeAdjustedInsertIndex(0, 3, 4)); // A,B,C,D -> drop before D => B,C,A,D
            Assert.Equal(3, GridColumnReorderMath.ComputeAdjustedInsertIndex(0, 4, 4)); // A,B,C,D -> drop at end => B,C,D,A
            Assert.Equal(0, GridColumnReorderMath.ComputeAdjustedInsertIndex(3, 0, 4)); // D before A => D,A,B,C
            Assert.Equal(1, GridColumnReorderMath.ComputeAdjustedInsertIndex(3, 1, 4)); // D before B => A,D,B,C
            Assert.Equal(2, GridColumnReorderMath.ComputeAdjustedInsertIndex(-1, 2, 4)); // external before index 2
            Assert.Equal(4, GridColumnReorderMath.ComputeAdjustedInsertIndex(-1, 99, 4)); // clamped external end
        }

        [Fact]
        public void WinForms_ZGrid_TwoWayColumnChooserDragDrop_WorksEndToEnd()
        {
            Exception? error = null;
            var t = new Thread(() =>
            {
                try
                {
                    using var grid = new WfGrid.ZGrid { Size = new System.Drawing.Size(500, 300) };
                    grid.Columns.Add(new ZeroColumn("ColA", "Alpha", 100));
                    grid.Columns.Add(new ZeroColumn("ColB", "Beta", 100));
                    grid.Columns.Add(new ZeroColumn("ColC", "Gamma", 100));

                    // Reorder Alpha to end (drop at x=350 > all columns)
                    grid.BeginColumnDrag(0, new System.Drawing.Point(50, 14));
                    grid.CompleteColumnDrag(new System.Drawing.Point(350, 14));
                    Assert.Equal("ColB", grid.Columns[0].FieldName);
                    Assert.Equal("ColC", grid.Columns[1].FieldName);
                    Assert.Equal("ColA", grid.Columns[2].FieldName);

                    // Drag Beta far below header to hide it
                    grid.BeginColumnDrag(0, new System.Drawing.Point(50, 14));
                    grid.CompleteColumnDrag(new System.Drawing.Point(50, 220));
                    Assert.False(grid.Columns[0].IsVisible);

                    // ColumnChooserDialog uses skinnable ZForm chrome + search filter + drop highlight
                    using var chooser = new WfGrid.ColumnChooserDialog(grid);
                    Assert.True(chooser.EnableCustomChrome);
                    Assert.Equal(1, chooser.HiddenColumnCount);
                    chooser.SearchText = "zzz";
                    Assert.Equal(0, chooser.HiddenColumnCount);
                    chooser.SearchText = "Beta";
                    Assert.Equal(1, chooser.HiddenColumnCount);
                    chooser.SetDropHighlight(true, "Gamma");
                    Assert.True(chooser.IsDropHighlightActive);
                    chooser.SetDropHighlight(false, null);
                    Assert.False(chooser.IsDropHighlightActive);

                    // Restore hidden Beta from Column Chooser before Alpha (near x=160)
                    var beta = grid.Columns[0];
                    grid.BeginExternalColumnDrag(beta, new System.Drawing.Point(10, 10));
                    grid.CompleteExternalColumnDrag(new System.Drawing.Point(120, 14));
                    Assert.True(beta.IsVisible);

                    // Cancel leaves columns untouched
                    int countBefore = grid.Columns.Count;
                    grid.BeginColumnDrag(0, new System.Drawing.Point(50, 14));
                    grid.CancelColumnDrag();
                    Assert.Equal(countBefore, grid.Columns.Count);

                    // Cannot hide last remaining visible column
                    grid.Columns[1].IsVisible = false;
                    grid.Columns[2].IsVisible = false;
                    Assert.True(grid.Columns[0].IsVisible);
                    grid.BeginColumnDrag(0, new System.Drawing.Point(50, 14));
                    grid.CompleteColumnDrag(new System.Drawing.Point(50, 220));
                    Assert.True(grid.Columns[0].IsVisible);
                }
                catch (Exception ex) { error = ex; }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();
            if (error != null) throw new Exception("WinForms ZGrid Column Chooser drag-drop test failed", error);
        }

        [Fact]
        public void Wpf_ZGrid_TwoWayColumnChooserDragDrop_WorksEndToEnd()
        {
            Exception? error = null;
            var t = new Thread(() =>
            {
                try
                {
                    var grid = new WpfGrid.ZGrid { Width = 500, Height = 300, ShowGroupPanel = false };
                    grid.Columns.Add(new ZeroColumn("ColA", "Alpha", 100));
                    grid.Columns.Add(new ZeroColumn("ColB", "Beta", 100));
                    grid.Columns.Add(new ZeroColumn("ColC", "Gamma", 100));
                    grid.Measure(new System.Windows.Size(500, 300));
                    grid.Arrange(new Rect(0, 0, 500, 300));

                    // Reorder Alpha to end (x=350)
                    grid.BeginColumnDrag(0, new System.Windows.Point(50, 14));
                    grid.CompleteColumnDrag(new System.Windows.Point(350, 14));
                    Assert.Equal("ColB", grid.Columns[0].FieldName);
                    Assert.Equal("ColC", grid.Columns[1].FieldName);
                    Assert.Equal("ColA", grid.Columns[2].FieldName);

                    // Drag Beta far below header to hide
                    grid.BeginColumnDrag(0, new System.Windows.Point(50, 14));
                    grid.CompleteColumnDrag(new System.Windows.Point(50, 220));
                    Assert.False(grid.Columns[0].IsVisible);

                    // ColumnChooserWindow search + drop highlight
                    var chooser = new WpfGrid.ColumnChooserWindow(grid);
                    Assert.Equal(1, chooser.HiddenColumnCount);
                    chooser.SearchText = "nope";
                    Assert.Equal(0, chooser.HiddenColumnCount);
                    chooser.SearchText = "Beta";
                    Assert.Equal(1, chooser.HiddenColumnCount);
                    chooser.SetDropHighlight(true, "Gamma");
                    Assert.True(chooser.IsDropHighlightActive);
                    chooser.SetDropHighlight(false, null);

                    // Restore Beta via external drag
                    var beta = grid.Columns[0];
                    grid.BeginExternalColumnDrag(beta, new System.Windows.Point(10, 10));
                    grid.CompleteExternalColumnDrag(new System.Windows.Point(120, 14));
                    Assert.True(beta.IsVisible);

                    // Guard: cannot hide last remaining visible column
                    grid.Columns[1].IsVisible = false;
                    grid.Columns[2].IsVisible = false;
                    grid.BeginColumnDrag(0, new System.Windows.Point(50, 14));
                    grid.CompleteColumnDrag(new System.Windows.Point(50, 220));
                    Assert.True(grid.Columns[0].IsVisible);
                }
                catch (Exception ex) { error = ex; }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();
            if (error != null) throw new Exception("WPF ZGrid Column Chooser drag-drop test failed", error);
        }
    }
}
