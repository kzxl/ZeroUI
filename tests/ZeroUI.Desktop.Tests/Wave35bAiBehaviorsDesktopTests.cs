using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using Xunit;
using ZeroUI.Core.AiMl;
using ZeroUI.Core.Data;
using ZeroUI.Core.Theme;
using ZeroUI.WinForms.Theme;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Desktop.Tests
{
    public class Wave35bAiBehaviorsDesktopTests
    {
        private sealed class OrderRow
        {
            public string OrderId { get; set; } = string.Empty;
            public string Status { get; set; } = string.Empty;
            public double Total { get; set; }
        }

        private static List<OrderRow> SampleOrders() => new List<OrderRow>
        {
            new OrderRow { OrderId = "ORD-1", Status = "Open", Total = 150 },
            new OrderRow { OrderId = "ORD-2", Status = "Closed", Total = 900 },
            new OrderRow { OrderId = "ORD-3", Status = "Open", Total = 750 }
        };

        [Fact]
        public void WinForms_SmartSearch_SmartPaste_And_DiffOverlay_Work()
        {
            Exception? failure = null;
            var thread = new Thread(() =>
            {
                try
                {
                    // 1. SmartSearchBehavior on WinForms ZGrid
                    using var grid = new ZeroUI.WinForms.DataGrid.ZGrid();
                    grid.SetDataSource(SampleOrders());
                    Assert.Equal(3, grid.VisualRowCount);

                    var search = new ZeroUI.WinForms.DataGrid.ZSmartSearchBehavior(grid);
                    var searchRes = search.ExecuteQueryAsync("Status = Open Total >= 500").GetAwaiter().GetResult();
                    Assert.False(searchRes.IsBlocked);
                    Assert.Equal(1, grid.VisualRowCount);

                    search.Clear();
                    Assert.Equal(3, grid.VisualRowCount);

                    // 2. SmartPasteBehavior with atomic Undo
                    using var tbName = new System.Windows.Forms.TextBox { Name = "Customer", Text = "Initial" };
                    using var tbQty = new System.Windows.Forms.TextBox { Name = "Quantity", Text = "1" };
                    var paste = new ZeroUI.WinForms.Editors.ZSmartPasteBehavior()
                        .RegisterControl(tbName, "Customer", "Customer Name")
                        .RegisterControl(tbQty, "Quantity", "Qty");

                    var pasteRes = paste.ProposeAsync("Customer Name: Alpha Corp\nQty: 42").GetAwaiter().GetResult();
                    Assert.Equal(2, paste.ApplyProposals(pasteRes.Proposals));
                    Assert.Equal("Alpha Corp", tbName.Text);
                    Assert.Equal("42", tbQty.Text);
                    Assert.True(paste.CanUndo);

                    Assert.True(paste.UndoLastPaste());
                    Assert.Equal("Initial", tbName.Text);
                    Assert.Equal("1", tbQty.Text);

                    // 3. ZAiDiffReviewOverlay
                    using var overlay = new ZeroUI.WinForms.Overlays.ZAiDiffReviewOverlay { Size = new Size(480, 320) };
                    var diffs = SmartPasteEngine.ToDiffItems(pasteRes.Proposals);
                    overlay.SetItems(diffs);
                    Assert.True(overlay.SetItemStatus(diffs[0].Id, AiDiffStatus.Accepted));
                    Assert.True(overlay.SetItemStatus(diffs[1].Id, AiDiffStatus.Rejected));

                    IReadOnlyList<AiDiffItem>? applied = null;
                    overlay.ApplyRequested += (_, list) => applied = list;
                    overlay.Apply();
                    Assert.NotNull(applied);
                    Assert.Single(applied!);

                    overlay.ApplySkin(ZeroSkinDefaults.ObsidianDark);
                    using (var bmp = new Bitmap(480, 320)) overlay.DrawToBitmap(bmp, new Rectangle(0, 0, 480, 320));
                    overlay.ApplySkin(ZeroSkinDefaults.CleanLight);
                    using (var bmp = new Bitmap(480, 320)) overlay.DrawToBitmap(bmp, new Rectangle(0, 0, 480, 320));
                }
                catch (Exception ex) { failure = ex; }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            Assert.Null(failure);
        }

        [Fact]
        public void Wpf_SmartSearch_SmartPaste_And_DiffOverlay_Work()
        {
            Exception? failure = null;
            var thread = new Thread(() =>
            {
                try
                {
                    // 1. SmartSearchBehavior on WPF ZGrid
                    var grid = new ZeroUI.Wpf.DataGrid.ZGrid();
                    grid.SetDataSource(SampleOrders());
                    Assert.Equal(3, grid.VisualRowCount);

                    var search = new ZeroUI.Wpf.DataGrid.ZSmartSearchBehavior(grid);
                    var searchRes = search.ExecuteQueryAsync("Status = Open Total >= 500").GetAwaiter().GetResult();
                    Assert.False(searchRes.IsBlocked);
                    Assert.Equal(1, grid.VisualRowCount);

                    search.Clear();
                    Assert.Equal(3, grid.VisualRowCount);

                    // 2. SmartPasteBehavior with atomic Undo
                    var tbName = new System.Windows.Controls.TextBox { Text = "Old" };
                    var tbQty = new System.Windows.Controls.TextBox { Text = "5" };
                    var paste = new ZeroUI.Wpf.Editors.ZSmartPasteBehavior()
                        .RegisterTextBox(tbName, "Customer", "Customer Name")
                        .RegisterTextBox(tbQty, "Quantity", "Qty");

                    var pasteRes = paste.ProposeAsync("Customer Name: Gamma Inc\nQty = 99").GetAwaiter().GetResult();
                    Assert.Equal(2, paste.ApplyProposals(pasteRes.Proposals));
                    Assert.Equal("Gamma Inc", tbName.Text);
                    Assert.Equal("99", tbQty.Text);
                    Assert.True(paste.UndoLastPaste());
                    Assert.Equal("Old", tbName.Text);
                    Assert.Equal("5", tbQty.Text);

                    // 3. ZAiDiffReviewOverlay
                    var overlay = new ZeroUI.Wpf.Overlays.ZAiDiffReviewOverlay { Width = 480, Height = 320 };
                    overlay.SetItems(SmartPasteEngine.ToDiffItems(pasteRes.Proposals));
                    overlay.Measure(new System.Windows.Size(480, 320));
                    overlay.Arrange(new System.Windows.Rect(0, 0, 480, 320));
                    overlay.AcceptAll();

                    IReadOnlyList<AiDiffItem>? applied = null;
                    overlay.ApplyRequested += (_, list) => applied = list;
                    overlay.Apply();
                    Assert.NotNull(applied);
                    Assert.Equal(2, applied!.Count);

                    overlay.RejectAll();
                    overlay.Apply();
                    Assert.Empty(applied!);

                    overlay.ApplySkin(ZeroSkinDefaults.CleanLight);
                    overlay.RefreshView();
                }
                catch (Exception ex) { failure = ex; }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            Assert.Null(failure);
        }
    }
}
