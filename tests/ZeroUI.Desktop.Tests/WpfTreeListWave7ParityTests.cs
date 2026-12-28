using System;
using System.Collections.Generic;
using System.Threading;
using Xunit;
using ZeroUI.Core.Data;
using ZeroUI.Wpf.TreeList;

namespace ZeroUI.Desktop.Tests
{
    public class WpfTreeListWave7ParityTests
    {
        private sealed class BomRow
        {
            public string Id { get; set; } = string.Empty;
            public string? ParentId { get; set; }
            public string Name { get; set; } = string.Empty;
            public double Qty { get; set; }
        }

        [Fact]
        public void WpfZTreeList_DataBind_Edit_DragDrop_Summaries_FindExport_Work()
        {
            Exception? error = null;
            var t = new Thread(() =>
            {
                try
                {
                    var tree = new ZTreeList { ShowFooter = true, AllowInPlaceEditing = true, AllowDragDrop = true };
                    tree.SetDataSource(new List<BomRow>
                    {
                        new BomRow { Id = "1", ParentId = null, Name = "Assembly", Qty = 0 },
                        new BomRow { Id = "2", ParentId = "1", Name = "Pump", Qty = 3 },
                        new BomRow { Id = "3", ParentId = "1", Name = "Valve", Qty = 7 }
                    }, "Id", "ParentId");

                    Assert.Single(tree.Model.Roots);
                    Assert.Equal(2, tree.Model.Roots[0].Children.Count);

                    // Rollup & Summaries
                    int qtyCol = -1;
                    for (int c = 0; c < tree.Columns.Count; c++)
                        if (tree.Columns[c].FieldName == "Qty") qtyCol = c;
                    Assert.True(qtyCol >= 0);
                    tree.RecalculateRollups(qtyCol);
                    Assert.Equal("10", tree.Model.Roots[0].GetValue(qtyCol));
                    tree.SetColumnSummary(qtyCol, WpfTreeListSummaryType.Sum);
                    Assert.Contains("20", tree.GetColumnSummaryText(qtyCol)); // root 10 + children 3+7

                    // In-place editing
                    var pump = tree.FindNode("Pump");
                    Assert.NotNull(pump);
                    bool edited = false;
                    tree.CellValueChanged += (s, e) => edited = e.NewValue == "Booster Pump";
                    tree.ShowEditor(pump!, 1);
                    Assert.True(tree.IsEditing);
                    var editorField = typeof(ZTreeList).GetField("_inlineEditor", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    var tb = (System.Windows.Controls.TextBox)editorField!.GetValue(tree)!;
                    tb.Text = "Booster Pump";
                    tree.CloseEditor(true);
                    Assert.True(edited);

                    // Cycle-safe DragDrop
                    var root = tree.Model.Roots[0];
                    Assert.False(tree.MoveNode(root, pump!, TreeListDropPosition.Into));
                    var valve = tree.FindNode("Valve");
                    Assert.True(tree.MoveNode(valve!, pump!, TreeListDropPosition.Into));

                    // CSV & Layout JSON
                    string csv = tree.ExportToCsv();
                    Assert.Contains("Booster Pump", csv);
                    tree.Columns[0].Width = 210;
                    string layoutJson = tree.SaveLayoutToJson();
                    tree.Columns[0].Width = 80;
                    tree.RestoreLayoutFromJson(layoutJson);
                    Assert.Equal(210, tree.Columns[0].Width);

                    // SuspendUpdate
                    tree.BeginUpdate();
                    Assert.True(tree.IsUpdating);
                    tree.EndUpdate();
                    Assert.False(tree.IsUpdating);
                }
                catch (Exception ex) { error = ex; }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();
            if (error != null) throw new Exception("WPF ZTreeList Wave 7 parity test failed", error);
        }
    }
}
