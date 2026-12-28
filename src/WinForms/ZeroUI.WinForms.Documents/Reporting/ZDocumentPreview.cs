using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Printing;
using System.Windows.Forms;
using ZeroUI.WinForms.Icons;

namespace ZeroUI.WinForms.Reporting
{
    /// <summary>
    /// Enterprise Print Preview and Page Layout control for ZeroUI WinForms.
    /// Wraps <see cref="ZPrintPreviewControl"/> to provide a ZeroUI toolbar, <c>Ctrl + Scroll</c> zoom,
    /// page setup, orientation toggle, multi-page layouts, PNG export, and status bar telemetry.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Reporting & Documents")]
    [DefaultProperty("Document")]
    [Description("Enterprise vector print preview control with ZeroUI toolbar, Ctrl+Scroll zoom, and printer dispatch")]
    [ToolboxBitmap(typeof(ZeroIcons), "DocumentPreviewControl.bmp")]
    public class ZDocumentPreview : Control
    {
        private readonly ZPrintPreviewControl _previewControl;

        [Browsable(false)]
        public ZPrintPreviewControl PreviewControl => _previewControl;

        [Category("Printing")]
        public PrintDocument? Document
        {
            get => _previewControl.Document;
            set => _previewControl.Document = value;
        }

        [Category("Printing")]
        public double Zoom
        {
            get => _previewControl.Zoom;
            set => _previewControl.Zoom = value;
        }

        [Category("Printing")]
        [DefaultValue(true)]
        public bool AutoZoom
        {
            get => _previewControl.AutoZoom;
            set => _previewControl.AutoZoom = value;
        }

        [Category("Printing")]
        public int StartPage
        {
            get => _previewControl.StartPage;
            set => _previewControl.StartPage = value;
        }

        [Browsable(false)]
        public int TotalPages => _previewControl.TotalPages;

        [Category("Layout")]
        [DefaultValue(1)]
        public int PageRows
        {
            get => _previewControl.PageRows;
            set => _previewControl.PageRows = value;
        }

        [Category("Layout")]
        [DefaultValue(1)]
        public int PageColumns
        {
            get => _previewControl.PageColumns;
            set => _previewControl.PageColumns = value;
        }

        public ZDocumentPreview()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw, true);
            DoubleBuffered = true;
            Size = new Size(760, 560);

            _previewControl = new ZPrintPreviewControl
            {
                Dock = DockStyle.Fill,
                ShowCloseButton = false
            };
            Controls.Add(_previewControl);
        }

        public void Print() => _previewControl.Print(showDialog: true);

        public void ZoomIn() => _previewControl.ZoomIn();

        public void ZoomOut() => _previewControl.ZoomOut();

        public void ResetZoom() => _previewControl.ResetZoom();

        public void FitToPage() => _previewControl.FitToPage();

        public void FitToWidth() => _previewControl.FitToWidth();

        public void ApplyCtrlWheelZoom(int wheelDelta) => _previewControl.ApplyCtrlWheelZoom(wheelDelta);

        public void SetPageLayout(int rows, int columns) => _previewControl.SetPageLayout(rows, columns);

        public void ToggleOrientation() => _previewControl.ToggleOrientation();

        public Image? ExportPageToImage(int pageIndex) => _previewControl.ExportPageToImage(pageIndex);

        public void InvalidatePreview() => _previewControl.InvalidatePreview();
    }
}
