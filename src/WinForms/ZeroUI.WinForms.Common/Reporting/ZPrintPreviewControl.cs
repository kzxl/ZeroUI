using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Printing;
using System.Windows.Forms;
using ZeroUI.Core.Localization;
using ZeroUI.Core.Theme;
using ZeroUI.WinForms.Base;
using ZeroUI.WinForms.Navigation;
using ZeroUI.WinForms.Overlays;
using ZeroUI.WinForms.Ribbon;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Reporting
{
    /// <summary>
    /// Native <see cref="PrintPreviewControl"/> subclass that intercepts <c>Ctrl + MouseWheel</c>
    /// to drive smooth zoom without simultaneously scrolling the preview surface.
    /// </summary>
    internal sealed class ZoomablePrintPreviewControl : PrintPreviewControl
    {
        private const int WM_MOUSEWHEEL = 0x020A;

        public event EventHandler<int>? CtrlMouseWheelZoom;

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_MOUSEWHEEL && (ModifierKeys & Keys.Control) != 0)
            {
                int delta = (short)((long)m.WParam >> 16);
                if (delta != 0)
                {
                    CtrlMouseWheelZoom?.Invoke(this, delta);
                }
                return;
            }

            base.WndProc(ref m);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            base.OnMouseDown(e);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            var hostForm = FindForm();
            if (hostForm != null && Form.ActiveForm == hostForm)
            {
                Focus();
            }
            base.OnMouseEnter(e);
        }
    }

    /// <summary>
    /// ZeroUI-native print preview surface combining <see cref="ZToolBar"/>, <see cref="ZContextMenu"/>,
    /// <see cref="ZRibbonStatusBar"/>, and <c>Ctrl + Scroll</c> vector zoom.
    /// </summary>
    [ToolboxItem(false)]
    public class ZPrintPreviewControl : ControlBase
    {
        public const double MinZoom = 0.20;
        public const double MaxZoom = 4.00;
        private const double WheelZoomStep = 1.15;

        private static readonly double[] ZoomPresets = { 0.25, 0.50, 0.75, 1.00, 1.25, 1.50, 2.00, 3.00, 4.00 };

        private readonly ZToolBar _toolbar;
        private readonly ZoomablePrintPreviewControl _previewControl;
        private readonly ZRibbonStatusBar _statusBar;

        private readonly ToolbarButton _btnPrint;
        private readonly ToolbarButton _btnQuickPrint;
        private readonly ToolbarButton _btnPageSetup;
        private readonly ToolbarButton _btnOrientation;
        private readonly ToolbarButton _btnFirstPage;
        private readonly ToolbarButton _btnPrevPage;
        private readonly ToolbarDropdown _ddPage;
        private readonly ToolbarButton _btnNextPage;
        private readonly ToolbarButton _btnLastPage;
        private readonly ToolbarButton _btnZoomOut;
        private readonly ToolbarDropdown _ddZoom;
        private readonly ToolbarButton _btnZoomIn;
        private readonly ToolbarButton _btnFitPage;
        private readonly ToolbarButton _btnFitWidth;
        private readonly ToolbarDropdown _ddLayout;
        private readonly ToolbarButton _btnExportPng;
        private readonly ToolbarButton _btnRefresh;
        private readonly ToolbarButton _btnClose;

        private PrintDocument? _document;
        private int _totalPages;
        private int _countingPages;
        private bool _countingActive;
        private int _pageRows = 1;
        private int _pageColumns = 1;
        private bool _showCloseButton;

        public event EventHandler? ZoomChanged;
        public event EventHandler? PageChanged;
        public event EventHandler? CloseRequested;

        public ZPrintPreviewControl()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw, true);

            Size = new Size(920, 620);

            _previewControl = new ZoomablePrintPreviewControl
            {
                Dock = DockStyle.Fill,
                AutoZoom = true,
                UseAntiAlias = true,
                Rows = 1,
                Columns = 1,
                BackColor = ZeroTheme.Colors.Background
            };
            _previewControl.CtrlMouseWheelZoom += (_, delta) => ApplyCtrlWheelZoom(delta);
            _previewControl.StartPageChanged += (_, _) =>
            {
                UpdateStatusAndButtons();
                PageChanged?.Invoke(this, EventArgs.Empty);
            };

            _toolbar = new ZToolBar
            {
                Dock = DockStyle.Top,
                Height = 42,
                BackColor = ZeroTheme.Colors.Surface,
                BorderColor = ZeroTheme.Colors.Border
            };

            _btnPrint = _toolbar.AddButton(Localizer.GetString(StringId.PrintButton), null, (_, _) => Print(showDialog: true), "Ctrl+P");
            _btnPrint.IsPrimary = true;
            _btnPrint.Tooltip = "Open print dialog (Ctrl+P)";

            _btnQuickPrint = _toolbar.AddButton("Quick Print", null, (_, _) => Print(showDialog: false));
            _btnQuickPrint.Tooltip = "Print directly using the default printer";

            _btnPageSetup = _toolbar.AddButton("Page Setup", null, (_, _) => ShowPageSetup());
            _btnPageSetup.Tooltip = "Configure paper size, margins, and orientation";

            _btnOrientation = _toolbar.AddButton("Portrait", null, (_, _) => ToggleOrientation());
            _btnOrientation.Tooltip = "Toggle Portrait / Landscape orientation";

            _toolbar.AddSeparator();

            _btnFirstPage = _toolbar.AddButton("|<", null, (_, _) => FirstPage(), "Home");
            _btnFirstPage.Tooltip = "First page (Home)";

            _btnPrevPage = _toolbar.AddButton("<", null, (_, _) => PreviousPage(), "PageUp");
            _btnPrevPage.Tooltip = "Previous page (PageUp)";

            _ddPage = _toolbar.AddDropdown("Page 1 / 1", null, (_, _) => ShowPageMenu());
            _ddPage.Tooltip = "Jump to page";

            _btnNextPage = _toolbar.AddButton(">", null, (_, _) => NextPage(), "PageDown");
            _btnNextPage.Tooltip = "Next page (PageDown)";

            _btnLastPage = _toolbar.AddButton(">|", null, (_, _) => LastPage(), "End");
            _btnLastPage.Tooltip = "Last page (End)";

            _toolbar.AddSeparator();

            _btnZoomOut = _toolbar.AddButton("-", null, (_, _) => ZoomOut(), "Ctrl+-");
            _btnZoomOut.Tooltip = "Zoom out (Ctrl+-)";

            _ddZoom = _toolbar.AddDropdown("Auto", null, (_, _) => ShowZoomMenu());
            _ddZoom.Tooltip = "Select zoom percentage";

            _btnZoomIn = _toolbar.AddButton("+", null, (_, _) => ZoomIn(), "Ctrl++");
            _btnZoomIn.Tooltip = "Zoom in (Ctrl++)";

            _btnFitPage = _toolbar.AddButton(Localizer.GetString(StringId.ZoomFit), null, (_, _) => FitToPage());
            _btnFitPage.Tooltip = "Fit whole page to viewport";

            _btnFitWidth = _toolbar.AddButton("Fit Width", null, (_, _) => FitToWidth());
            _btnFitWidth.Tooltip = "Fit page width to viewport";

            _toolbar.AddSeparator();

            _ddLayout = _toolbar.AddDropdown("Layout: 1x1", null, (_, _) => ShowLayoutMenu());
            _ddLayout.Tooltip = "Select multi-page grid layout";

            _toolbar.AddSeparator();

            _btnExportPng = _toolbar.AddButton("Export PNG", null, (_, _) => ShowExportPngDialog());
            _btnExportPng.Tooltip = "Export current page as PNG image";

            _toolbar.AddSpacer();

            _btnRefresh = _toolbar.AddButton("Refresh", null, (_, _) => InvalidatePreview());
            _btnRefresh.Tooltip = "Regenerate preview";

            _btnClose = _toolbar.AddButton("Close", null, (_, _) => CloseRequested?.Invoke(this, EventArgs.Empty), "Esc");
            _btnClose.Tooltip = "Close preview (Esc)";
            _btnClose.IsVisible = _showCloseButton;

            _statusBar = new ZRibbonStatusBar
            {
                Dock = DockStyle.Bottom,
                Height = 26
            };
            _statusBar.RightItems.Add(new RibbonStatusItem { Text = "Ctrl + Scroll to zoom" });

            // Docking order: Fill first, Bottom second, Top last
            Controls.Add(_previewControl);
            Controls.Add(_statusBar);
            Controls.Add(_toolbar);

            Localizer.CultureChanged += OnCultureChanged;
            ApplyThemePalette(ZeroTheme.Colors);
            UpdateStatusAndButtons();
        }

        [Category("Printing")]
        public PrintDocument? Document
        {
            get => _document;
            set
            {
                if (ReferenceEquals(_document, value))
                    return;

                DetachDocumentEvents(_document);
                _document = value;
                _totalPages = 0;
                AttachDocumentEvents(_document);

                _previewControl.StartPage = 0;
                _previewControl.Document = value;
                UpdateStatusAndButtons();
            }
        }

        [Category("Printing")]
        public double Zoom
        {
            get => _previewControl.Zoom;
            set
            {
                double clamped = Math.Round(Math.Max(MinZoom, Math.Min(MaxZoom, value)), 2);
                _previewControl.AutoZoom = false;
                _previewControl.Zoom = clamped;
                UpdateStatusAndButtons();
                ZoomChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        [Category("Printing")]
        [DefaultValue(true)]
        public bool AutoZoom
        {
            get => _previewControl.AutoZoom;
            set
            {
                _previewControl.AutoZoom = value;
                UpdateStatusAndButtons();
                ZoomChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        [Category("Printing")]
        [DefaultValue(0)]
        public int StartPage
        {
            get => _previewControl.StartPage;
            set => GoToPage(value);
        }

        [Browsable(false)]
        public int TotalPages => _totalPages;

        [Category("Layout")]
        [DefaultValue(1)]
        public int PageRows
        {
            get => _pageRows;
            set => SetPageLayout(value, _pageColumns);
        }

        [Category("Layout")]
        [DefaultValue(1)]
        public int PageColumns
        {
            get => _pageColumns;
            set => SetPageLayout(_pageRows, value);
        }

        [Category("Appearance")]
        [DefaultValue(false)]
        public bool ShowCloseButton
        {
            get => _showCloseButton;
            set
            {
                _showCloseButton = value;
                _btnClose.IsVisible = value;
                _toolbar.Invalidate();
            }
        }

        public void ApplyCtrlWheelZoom(int wheelDelta)
        {
            if (wheelDelta == 0)
                return;

            double current = _previewControl.AutoZoom ? EstimateFitPageZoom() : _previewControl.Zoom;
            double factor = wheelDelta > 0 ? WheelZoomStep : (1.0 / WheelZoomStep);
            double next = Math.Round(Math.Max(MinZoom, Math.Min(MaxZoom, current * factor)), 2);

            _previewControl.AutoZoom = false;
            _previewControl.Zoom = next;
            UpdateStatusAndButtons();
            ZoomChanged?.Invoke(this, EventArgs.Empty);
        }

        public void ZoomIn()
        {
            ApplyCtrlWheelZoom(120);
        }

        public void ZoomOut()
        {
            ApplyCtrlWheelZoom(-120);
        }

        public void ResetZoom()
        {
            Zoom = 1.0;
        }

        public void FitToPage()
        {
            _previewControl.AutoZoom = true;
            UpdateStatusAndButtons();
            ZoomChanged?.Invoke(this, EventArgs.Empty);
        }

        public void FitToWidth()
        {
            double paperWidthPx = GetEffectivePaperWidthPixels();
            int cols = Math.Max(1, _pageColumns);
            int scrollbarReserve = 28;
            double viewportW = Math.Max(100, _previewControl.ClientSize.Width - scrollbarReserve - (cols + 1) * 16);
            double targetZoom = viewportW / Math.Max(1.0, paperWidthPx * cols);
            Zoom = targetZoom;
        }

        public void SetPageLayout(int rows, int columns)
        {
            _pageRows = Math.Max(1, Math.Min(3, rows));
            _pageColumns = Math.Max(1, Math.Min(3, columns));
            _previewControl.Rows = _pageRows;
            _previewControl.Columns = _pageColumns;
            UpdateStatusAndButtons();
        }

        public void ToggleOrientation()
        {
            if (_document == null)
                return;

            _document.DefaultPageSettings.Landscape = !_document.DefaultPageSettings.Landscape;
            InvalidatePreview();
        }

        public void FirstPage() => GoToPage(0);

        public void PreviousPage() => GoToPage(_previewControl.StartPage - 1);

        public void NextPage() => GoToPage(_previewControl.StartPage + 1);

        public void LastPage()
        {
            int target = _totalPages > 0 ? _totalPages - 1 : _previewControl.StartPage;
            GoToPage(target);
        }

        public void GoToPage(int zeroBasedPage)
        {
            int maxPage = _totalPages > 0 ? _totalPages - 1 : Math.Max(0, zeroBasedPage);
            int clamped = Math.Max(0, Math.Min(maxPage, zeroBasedPage));
            _previewControl.StartPage = clamped;
            UpdateStatusAndButtons();
            PageChanged?.Invoke(this, EventArgs.Empty);
        }

        public void Print(bool showDialog = true)
        {
            if (_document == null)
                return;

            if (!showDialog)
            {
                _document.Print();
                return;
            }

            using var dlg = new PrintDialog
            {
                Document = _document,
                UseEXDialog = true,
                AllowSomePages = true
            };
            if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
            {
                _document.Print();
            }
        }

        public void ShowPageSetup()
        {
            if (_document == null)
                return;

            using var dlg = new PageSetupDialog
            {
                Document = _document,
                EnableMetric = true,
                AllowMargins = true,
                AllowOrientation = true,
                AllowPaper = true
            };
            if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
            {
                InvalidatePreview();
            }
        }

        public void InvalidatePreview()
        {
            _previewControl.InvalidatePreview();
            UpdateStatusAndButtons();
        }

        public Image? ExportPageToImage(int pageIndex)
        {
            if (_document == null || pageIndex < 0)
                return null;

            var originalController = _document.PrintController;
            var previewController = new PreviewPrintController { UseAntiAlias = true };

            try
            {
                _document.PrintController = previewController;
                _document.Print();
                var pages = previewController.GetPreviewPageInfo();
                if (pages == null || pageIndex >= pages.Length)
                    return null;

                var source = pages[pageIndex].Image;
                return source != null ? new Bitmap(source) : null;
            }
            finally
            {
                _document.PrintController = originalController;
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            switch (keyData)
            {
                case Keys.Control | Keys.Add:
                case Keys.Control | Keys.Oemplus:
                    ZoomIn();
                    return true;

                case Keys.Control | Keys.Subtract:
                case Keys.Control | Keys.OemMinus:
                    ZoomOut();
                    return true;

                case Keys.Control | Keys.D0:
                case Keys.Control | Keys.NumPad0:
                    ResetZoom();
                    return true;

                case Keys.Control | Keys.P:
                    Print(showDialog: true);
                    return true;

                case Keys.PageUp:
                    PreviousPage();
                    return true;

                case Keys.PageDown:
                    NextPage();
                    return true;

                case Keys.Home:
                    FirstPage();
                    return true;

                case Keys.End:
                    LastPage();
                    return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnThemeChanged(ZeroSkin skin)
        {
            base.OnThemeChanged(skin);
            ApplyThemePalette(ZeroTheme.Colors);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Localizer.CultureChanged -= OnCultureChanged;
                DetachDocumentEvents(_document);
                _document = null;
            }
            base.Dispose(disposing);
        }

        private void OnCultureChanged(object? sender, EventArgs e)
        {
            _btnPrint.Text = Localizer.GetString(StringId.PrintButton);
            _btnFitPage.Text = Localizer.GetString(StringId.ZoomFit);
            UpdateStatusAndButtons();
        }

        private void AttachDocumentEvents(PrintDocument? doc)
        {
            if (doc == null) return;
            doc.BeginPrint += OnDocumentBeginPrint;
            doc.PrintPage += OnDocumentPrintPage;
            doc.EndPrint += OnDocumentEndPrint;
        }

        private void DetachDocumentEvents(PrintDocument? doc)
        {
            if (doc == null) return;
            doc.BeginPrint -= OnDocumentBeginPrint;
            doc.PrintPage -= OnDocumentPrintPage;
            doc.EndPrint -= OnDocumentEndPrint;
        }

        private void OnDocumentBeginPrint(object sender, PrintEventArgs e)
        {
            _countingPages = 0;
            _countingActive = true;
        }

        private void OnDocumentPrintPage(object sender, PrintPageEventArgs e)
        {
            if (_countingActive)
            {
                _countingPages++;
            }
        }

        private void OnDocumentEndPrint(object sender, PrintEventArgs e)
        {
            if (_countingActive)
            {
                _countingActive = false;
                _totalPages = Math.Max(0, _countingPages);
                if (IsHandleCreated && !IsDisposed)
                {
                    BeginInvoke(new Action(UpdateStatusAndButtons));
                }
                else
                {
                    UpdateStatusAndButtons();
                }
            }
        }

        private void ShowPageMenu()
        {
            var menu = new ZContextMenu();
            int count = Math.Max(1, _totalPages);
            int limit = Math.Min(count, 40);
            for (int i = 0; i < limit; i++)
            {
                int page = i;
                string label = i == _previewControl.StartPage ? $"Page {i + 1} (Current)" : $"Page {i + 1}";
                menu.AddAction(label, () => GoToPage(page));
            }
            if (count > limit)
            {
                menu.AddSeparator();
                menu.AddAction($"Last Page ({count})", LastPage);
            }
            ShowMenuBelow(_ddPage, menu);
        }

        private void ShowZoomMenu()
        {
            var menu = new ZContextMenu();
            foreach (double preset in ZoomPresets)
            {
                double target = preset;
                int pct = (int)Math.Round(preset * 100);
                bool active = !_previewControl.AutoZoom && Math.Abs(_previewControl.Zoom - target) < 0.01;
                menu.AddAction(active ? $"{pct}%  [Active]" : $"{pct}%", () => Zoom = target);
            }
            menu.AddSeparator();
            menu.AddAction("Fit Page", FitToPage);
            menu.AddAction("Fit Width", FitToWidth);
            ShowMenuBelow(_ddZoom, menu);
        }

        private void ShowLayoutMenu()
        {
            var menu = new ZContextMenu();
            menu.AddAction("1 Page (1x1)", () => SetPageLayout(1, 1));
            menu.AddAction("2 Pages (1x2)", () => SetPageLayout(1, 2));
            menu.AddAction("4 Pages (2x2)", () => SetPageLayout(2, 2));
            menu.AddAction("6 Pages (2x3)", () => SetPageLayout(2, 3));
            ShowMenuBelow(_ddLayout, menu);
        }

        private void ShowExportPngDialog()
        {
            if (_document == null)
                return;

            using var dlg = new SaveFileDialog
            {
                Filter = "PNG Image (*.png)|*.png",
                FileName = $"{SafeFileName(_document.DocumentName)}_page_{_previewControl.StartPage + 1}.png",
                Title = "Export Preview Page to PNG"
            };
            if (dlg.ShowDialog(FindForm()) != DialogResult.OK)
                return;

            using var img = ExportPageToImage(_previewControl.StartPage);
            if (img != null)
            {
                img.Save(dlg.FileName, ImageFormat.Png);
            }
        }

        private void ShowMenuBelow(ToolbarItem item, ZContextMenu menu)
        {
            var pos = item.Bounds.Width > 0
                ? _toolbar.PointToScreen(new Point(item.Bounds.Left, item.Bounds.Bottom))
                : _toolbar.PointToScreen(new Point(120, _toolbar.Height));
            menu.Show(pos);
        }

        private double EstimateFitPageZoom()
        {
            double paperW = GetEffectivePaperWidthPixels();
            double paperH = GetEffectivePaperHeightPixels();
            double vw = Math.Max(100, _previewControl.ClientSize.Width - 32);
            double vh = Math.Max(100, _previewControl.ClientSize.Height - 32);
            double zx = vw / Math.Max(1.0, paperW * _pageColumns);
            double zy = vh / Math.Max(1.0, paperH * _pageRows);
            return Math.Max(MinZoom, Math.Min(MaxZoom, Math.Min(zx, zy)));
        }

        private double GetEffectivePaperWidthPixels()
        {
            double dpiX = 96.0 * Math.Max(1.0, ZeroDpi.GetScaleFactor(this));
            if (_document == null) return 8.27 * dpiX;
            var bounds = _document.DefaultPageSettings.Bounds;
            return (bounds.Width / 100.0) * dpiX;
        }

        private double GetEffectivePaperHeightPixels()
        {
            double dpiY = 96.0 * Math.Max(1.0, ZeroDpi.GetScaleFactor(this));
            if (_document == null) return 11.69 * dpiY;
            var bounds = _document.DefaultPageSettings.Bounds;
            return (bounds.Height / 100.0) * dpiY;
        }

        private void UpdateStatusAndButtons()
        {
            bool hasDoc = _document != null;
            int pageNum = _previewControl.StartPage + 1;
            int total = _totalPages > 0 ? _totalPages : Math.Max(1, pageNum);
            bool isLandscape = _document?.DefaultPageSettings.Landscape == true;
            string paperName = _document?.DefaultPageSettings.PaperSize?.PaperName ?? "A4";
            string orientationText = isLandscape ? "Landscape" : "Portrait";
            string zoomText = _previewControl.AutoZoom ? "Auto" : $"{Math.Round(_previewControl.Zoom * 100)}%";

            _btnPrint.IsEnabled = hasDoc;
            _btnQuickPrint.IsEnabled = hasDoc;
            _btnPageSetup.IsEnabled = hasDoc;
            _btnOrientation.IsEnabled = hasDoc;
            _btnOrientation.Text = orientationText;
            _btnExportPng.IsEnabled = hasDoc;
            _btnRefresh.IsEnabled = hasDoc;

            _btnFirstPage.IsEnabled = hasDoc && _previewControl.StartPage > 0;
            _btnPrevPage.IsEnabled = hasDoc && _previewControl.StartPage > 0;
            _btnNextPage.IsEnabled = hasDoc && (_totalPages == 0 || _previewControl.StartPage < _totalPages - 1);
            _btnLastPage.IsEnabled = hasDoc && _totalPages > 0 && _previewControl.StartPage < _totalPages - 1;

            _ddPage.Text = $"Page {pageNum} / {total}";
            _ddZoom.Text = zoomText;
            _btnFitPage.IsSelected = _previewControl.AutoZoom;
            _ddLayout.Text = $"Layout: {_pageRows}x{_pageColumns}";

            _statusBar.SetStatusText($"Page {pageNum} of {total}  |  Zoom: {zoomText}  |  {paperName} {orientationText}");
            _toolbar.Invalidate();
        }

        private void ApplyThemePalette(ZeroThemePalette colors)
        {
            BackColor = colors.Background;
            if (_toolbar != null)
            {
                _toolbar.BackColor = colors.Surface;
                _toolbar.BorderColor = colors.Border;
                _toolbar.Invalidate();
            }
            if (_previewControl != null)
            {
                _previewControl.BackColor = colors.Background;
            }
            _statusBar?.Invalidate();
        }

        private static string SafeFileName(string? name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return "document";

            char[] invalid = System.IO.Path.GetInvalidFileNameChars();
            string cleaned = name!.Trim();
            foreach (char c in invalid)
            {
                cleaned = cleaned.Replace(c, '_');
            }
            return string.IsNullOrWhiteSpace(cleaned) ? "document" : cleaned;
        }
    }
}
