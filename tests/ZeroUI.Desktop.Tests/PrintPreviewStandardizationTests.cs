using System;
using System.Drawing;
using System.Drawing.Printing;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using Xunit;
using WfReporting = ZeroUI.WinForms.Reporting;
using WpfReporting = ZeroUI.Wpf.Reporting;

namespace ZeroUI.Desktop.Tests
{
    public class PrintPreviewStandardizationTests
    {
        private static PrintDocument CreateTwoPageDocument()
        {
            var doc = new PrintDocument { DocumentName = "TestReport" };
            int page = 0;
            doc.BeginPrint += (_, _) => page = 0;
            doc.PrintPage += (_, e) =>
            {
                page++;
                e.Graphics?.DrawString($"Sample Page {page}", new Font("Segoe UI", 14f), Brushes.Black, 60, 60);
                e.HasMorePages = page < 2;
            };
            return doc;
        }

        [Fact]
        public void WinForms_ZPrintPreviewControl_CtrlWheelZoom_Layout_Orientation_Navigation_Export_Work()
        {
            Exception? error = null;
            var t = new Thread(() =>
            {
                try
                {
                    using var doc = CreateTwoPageDocument();
                    using var preview = new WfReporting.ZPrintPreviewControl { Size = new System.Drawing.Size(960, 640), Document = doc };

                    // Export triggers BeginPrint/PrintPage/EndPrint and counts pages cleanly
                    using (var img = preview.ExportPageToImage(0))
                    {
                        Assert.NotNull(img);
                        Assert.True(img!.Width > 0 && img.Height > 0);
                    }
                    Assert.Equal(2, preview.TotalPages);

                    // Ctrl+Scroll zoom disables AutoZoom and scales smoothly
                    preview.AutoZoom = true;
                    preview.ApplyCtrlWheelZoom(120);
                    Assert.False(preview.AutoZoom);
                    double z1 = preview.Zoom;
                    preview.ApplyCtrlWheelZoom(120);
                    Assert.True(preview.Zoom > z1);
                    preview.ApplyCtrlWheelZoom(-120);
                    Assert.True(preview.Zoom <= z1 + 0.02);

                    // Clamping bounds
                    preview.Zoom = 99.0;
                    Assert.Equal(WfReporting.ZPrintPreviewControl.MaxZoom, preview.Zoom);
                    preview.Zoom = 0.01;
                    Assert.Equal(WfReporting.ZPrintPreviewControl.MinZoom, preview.Zoom);

                    // Reset, Fit modes, Multi-page layout, Orientation
                    preview.ResetZoom();
                    Assert.Equal(1.0, preview.Zoom);
                    preview.FitToWidth();
                    Assert.False(preview.AutoZoom);
                    Assert.InRange(preview.Zoom, WfReporting.ZPrintPreviewControl.MinZoom, WfReporting.ZPrintPreviewControl.MaxZoom);
                    preview.FitToPage();
                    Assert.True(preview.AutoZoom);

                    preview.SetPageLayout(2, 2);
                    Assert.Equal(2, preview.PageRows);
                    Assert.Equal(2, preview.PageColumns);

                    bool initialLandscape = doc.DefaultPageSettings.Landscape;
                    preview.ToggleOrientation();
                    Assert.Equal(!initialLandscape, doc.DefaultPageSettings.Landscape);

                    // Navigation
                    preview.NextPage();
                    Assert.Equal(1, preview.StartPage);
                    preview.NextPage();
                    Assert.Equal(1, preview.StartPage); // clamped
                    preview.FirstPage();
                    Assert.Equal(0, preview.StartPage);
                    preview.LastPage();
                    Assert.Equal(1, preview.StartPage);
                    preview.PreviousPage();
                    Assert.Equal(0, preview.StartPage);

                    // Paint smoke check
                    using (var bmp = new Bitmap(960, 640))
                        preview.DrawToBitmap(bmp, new Rectangle(0, 0, 960, 640));

                    // ZPrintPreviewDialog uses skinnable ZForm chrome
                    using var dlg = new WfReporting.ZPrintPreviewDialog { Document = doc };
                    Assert.True(dlg.EnableCustomChrome);
                    Assert.True(dlg.PreviewControl.ShowCloseButton);
                }
                catch (Exception ex) { error = ex; }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();
            if (error != null) throw new Exception("WinForms ZPrintPreviewControl test failed", error);
        }

        [Fact]
        public void WinForms_ZDocumentPreview_DelegatesToZeroUIPreviewControl()
        {
            Exception? error = null;
            var t = new Thread(() =>
            {
                try
                {
                    using var doc = CreateTwoPageDocument();
                    using var dp = new WfReporting.ZDocumentPreview { Document = doc };
                    Assert.Same(doc, dp.Document);
                    Assert.NotNull(dp.PreviewControl);

                    dp.Zoom = 1.25;
                    Assert.Equal(1.25, dp.Zoom);
                    Assert.False(dp.AutoZoom);

                    dp.ApplyCtrlWheelZoom(120);
                    Assert.True(dp.Zoom > 1.25);

                    dp.InvalidatePreview();
                    dp.FitToPage();
                    Assert.True(dp.AutoZoom);
                }
                catch (Exception ex) { error = ex; }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();
            if (error != null) throw new Exception("WinForms ZDocumentPreview delegation test failed", error);
        }

        [Fact]
        public void Wpf_ZDocumentPreview_CtrlWheelZoom_FitModes_Orientation_AndNavigation_Work()
        {
            Exception? error = null;
            var t = new Thread(() =>
            {
                try
                {
                    var dp = new WpfReporting.ZDocumentPreview();
                    dp.SetPages(new[]
                    {
                        new Border { Child = new TextBlock { Text = "Page 1" } },
                        new Border { Child = new TextBlock { Text = "Page 2" } }
                    });
                    dp.Measure(new System.Windows.Size(1000, 700));
                    dp.Arrange(new Rect(0, 0, 1000, 700));

                    Assert.Equal(2, dp.PageCount);
                    dp.CurrentPageIndex = 1;
                    Assert.Equal(1, dp.CurrentPageIndex);
                    dp.CurrentPageIndex = 99;
                    Assert.Equal(1, dp.CurrentPageIndex);
                    dp.CurrentPageIndex = -5;
                    Assert.Equal(0, dp.CurrentPageIndex);

                    double initialZoom = dp.ZoomFactor;
                    dp.ApplyCtrlWheelZoom(120);
                    Assert.True(dp.ZoomFactor > initialZoom);
                    dp.ApplyCtrlWheelZoom(-120);
                    Assert.InRange(dp.ZoomFactor, initialZoom - 0.05, initialZoom + 0.05);

                    dp.ZoomFactor = 99.0;
                    Assert.Equal(WpfReporting.ZDocumentPreview.MaxZoom, dp.ZoomFactor);
                    dp.ZoomFactor = 0.01;
                    Assert.Equal(WpfReporting.ZDocumentPreview.MinZoom, dp.ZoomFactor);

                    dp.FitToWidth();
                    Assert.InRange(dp.ZoomFactor, WpfReporting.ZDocumentPreview.MinZoom, WpfReporting.ZDocumentPreview.MaxZoom);
                    dp.FitToPage();
                    Assert.InRange(dp.ZoomFactor, WpfReporting.ZDocumentPreview.MinZoom, WpfReporting.ZDocumentPreview.MaxZoom);

                    double origW = dp.PaperWidth;
                    double origH = dp.PaperHeight;
                    dp.ToggleOrientation();
                    Assert.Equal(origH, dp.PaperWidth);
                    Assert.Equal(origW, dp.PaperHeight);
                    Assert.True(dp.IsLandscape);
                }
                catch (Exception ex) { error = ex; }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();
            if (error != null) throw new Exception("WPF ZDocumentPreview test failed", error);
        }
    }
}
