using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using ZeroUI.Core.Localization;
using ZeroUI.Wpf.Editors;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Wpf.Reporting
{
    /// <summary>
    /// Vector Document &amp; Report Print Preview Control for ZeroUI WPF.
    /// Uses ZeroUI <see cref="ZButton"/> toolbar actions, <c>Ctrl + Scroll</c> smooth zoom,
    /// Fit Page / Fit Width modes, orientation toggle, PNG export, keyboard shortcuts, and themed status bar.
    /// </summary>
    public class ZDocumentPreview : Control
    {
        public const double MinZoom = 0.25;
        public const double MaxZoom = 5.00;
        private const double WheelZoomStep = 1.15;

        private static readonly int[] ZoomPresets = { 25, 50, 75, 100, 125, 150, 200, 300, 400 };

        private readonly List<Visual> _pages = new List<Visual>();
        private readonly Border _toolbar;
        private readonly Border _statusBar;
        private readonly ScrollViewer _scrollViewer;
        private readonly Border _paperCanvas;
        private readonly TextBlock _pageStatusLabel;
        private readonly TextBlock _statusText;
        private readonly ComboBox _zoomCombo;
        private readonly Grid _rootGrid;

        private readonly ZButton _btnPrint;
        private readonly ZButton _btnOrientation;
        private readonly ZButton _btnFitPage;
        private readonly ZButton _btnFitWidth;
        private readonly ZButton _btnExportPng;
        private readonly ZButton _btnFirst;
        private readonly ZButton _btnPrev;
        private readonly ZButton _btnNext;
        private readonly ZButton _btnLast;

        private int _currentPageIndex;
        private double _zoomFactor = 1.0;
        private bool _suppressZoomComboSync;

        // Standard A4 Paper in DIP at 96 DPI: 210mm x 297mm ~= 794 x 1123 DIP
        private double _paperWidth = 794;
        private double _paperHeight = 1123;

        public event EventHandler? PrintRequested;
        public event EventHandler? ZoomChanged;

        public int PageCount => _pages.Count > 0 ? _pages.Count : 1;

        public int CurrentPageIndex
        {
            get => _currentPageIndex;
            set
            {
                int clamped = Math.Max(0, Math.Min(PageCount - 1, value));
                if (_currentPageIndex != clamped)
                {
                    _currentPageIndex = clamped;
                    UpdatePageDisplay();
                }
            }
        }

        public double ZoomFactor
        {
            get => _zoomFactor;
            set
            {
                double clamped = Math.Round(Math.Max(MinZoom, Math.Min(MaxZoom, value)), 2);
                _zoomFactor = clamped;
                ApplyZoom();
            }
        }

        public double PaperWidth
        {
            get => _paperWidth;
            set
            {
                _paperWidth = Math.Max(100, value);
                UpdatePageDisplay();
            }
        }

        public double PaperHeight
        {
            get => _paperHeight;
            set
            {
                _paperHeight = Math.Max(100, value);
                UpdatePageDisplay();
            }
        }

        public bool IsLandscape => _paperWidth > _paperHeight;

        public ZDocumentPreview()
        {
            Background = ZeroWpfTheme.BgPrimary;
            ClipToBounds = true;
            Focusable = true;

            _rootGrid = new Grid();
            AddLogicalChild(_rootGrid);
            _rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Toolbar
            _rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Viewport
            _rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Status bar

            // 1. ZeroUI Command Toolbar
            _toolbar = new Border
            {
                Background = ZeroWpfTheme.BgCard,
                BorderBrush = ZeroWpfTheme.BorderDefault,
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(10, 6, 10, 6)
            };

            var barPanel = new WrapPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            _btnPrint = CreateToolbarButton(Localizer.GetString(StringId.PrintButton), ButtonVariant.Primary, (_, _) => ExecutePrint());
            _btnPrint.ToolTip = "Print document (Ctrl+P)";
            barPanel.Children.Add(_btnPrint);

            _btnOrientation = CreateToolbarButton("Portrait", ButtonVariant.Secondary, (_, _) => ToggleOrientation());
            _btnOrientation.ToolTip = "Toggle Portrait / Landscape orientation";
            barPanel.Children.Add(_btnOrientation);

            _btnExportPng = CreateToolbarButton("Export PNG", ButtonVariant.Secondary, (_, _) => ShowExportPngDialog());
            _btnExportPng.ToolTip = "Export current page as PNG image";
            barPanel.Children.Add(_btnExportPng);

            barPanel.Children.Add(CreateSeparator());

            _btnFirst = CreateToolbarButton("|<", ButtonVariant.Ghost, (_, _) => CurrentPageIndex = 0);
            _btnFirst.ToolTip = "First page (Home)";
            _btnPrev = CreateToolbarButton("<", ButtonVariant.Ghost, (_, _) => CurrentPageIndex--);
            _btnPrev.ToolTip = "Previous page (PageUp)";

            _pageStatusLabel = new TextBlock
            {
                Text = "Page 1 of 1",
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(6, 0, 6, 0),
                Foreground = ZeroWpfTheme.TextPrimary,
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 12,
                FontWeight = FontWeights.SemiBold
            };

            _btnNext = CreateToolbarButton(">", ButtonVariant.Ghost, (_, _) => CurrentPageIndex++);
            _btnNext.ToolTip = "Next page (PageDown)";
            _btnLast = CreateToolbarButton(">|", ButtonVariant.Ghost, (_, _) => CurrentPageIndex = PageCount - 1);
            _btnLast.ToolTip = "Last page (End)";

            barPanel.Children.Add(_btnFirst);
            barPanel.Children.Add(_btnPrev);
            barPanel.Children.Add(_pageStatusLabel);
            barPanel.Children.Add(_btnNext);
            barPanel.Children.Add(_btnLast);

            barPanel.Children.Add(CreateSeparator());

            var btnZoomOut = CreateToolbarButton("-", ButtonVariant.Ghost, (_, _) => ZoomOut());
            btnZoomOut.ToolTip = "Zoom out (Ctrl+-)";
            var btnZoomIn = CreateToolbarButton("+", ButtonVariant.Ghost, (_, _) => ZoomIn());
            btnZoomIn.ToolTip = "Zoom in (Ctrl++)";

            _zoomCombo = new ComboBox
            {
                Width = 76,
                Height = 28,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(2, 0, 4, 0),
                IsEditable = false
            };
            foreach (int pct in ZoomPresets)
            {
                _zoomCombo.Items.Add($"{pct}%");
            }
            _zoomCombo.SelectedItem = "100%";
            _zoomCombo.SelectionChanged += (_, _) =>
            {
                if (_suppressZoomComboSync) return;
                if (_zoomCombo.SelectedItem is string str && int.TryParse(str.TrimEnd('%'), out int pct))
                {
                    ZoomFactor = pct / 100.0;
                }
            };

            _btnFitPage = CreateToolbarButton(Localizer.GetString(StringId.ZoomFit), ButtonVariant.Secondary, (_, _) => FitToPage());
            _btnFitPage.ToolTip = "Fit entire page inside viewport";
            _btnFitWidth = CreateToolbarButton("Fit Width", ButtonVariant.Secondary, (_, _) => FitToWidth());
            _btnFitWidth.ToolTip = "Fit page width inside viewport";

            barPanel.Children.Add(btnZoomOut);
            barPanel.Children.Add(_zoomCombo);
            barPanel.Children.Add(btnZoomIn);
            barPanel.Children.Add(_btnFitPage);
            barPanel.Children.Add(_btnFitWidth);

            _toolbar.Child = barPanel;
            Grid.SetRow(_toolbar, 0);
            _rootGrid.Children.Add(_toolbar);

            // 2. Document Paper Canvas within ScrollViewer
            _scrollViewer = new ScrollViewer
            {
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Background = ZeroWpfTheme.BgPrimary,
                Padding = new Thickness(24)
            };
            _scrollViewer.PreviewMouseWheel += OnPreviewMouseWheel;

            var canvasContainer = new Grid
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            _paperCanvas = new Border
            {
                Width = _paperWidth,
                Height = _paperHeight,
                Background = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(200, 200, 200)),
                BorderThickness = new Thickness(1),
                Effect = new System.Windows.Media.Effects.DropShadowEffect
                {
                    Color = Colors.Black,
                    Direction = 315,
                    ShadowDepth = 6,
                    Opacity = 0.35,
                    BlurRadius = 12
                }
            };

            canvasContainer.Children.Add(_paperCanvas);
            _scrollViewer.Content = canvasContainer;
            Grid.SetRow(_scrollViewer, 1);
            _rootGrid.Children.Add(_scrollViewer);

            // 3. Themed Status Bar
            _statusBar = new Border
            {
                Background = ZeroWpfTheme.BgCard,
                BorderBrush = ZeroWpfTheme.BorderDefault,
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(12, 4, 12, 4)
            };
            var statusDock = new DockPanel();
            _statusText = new TextBlock
            {
                Foreground = ZeroWpfTheme.TextPrimary,
                FontSize = 11.5,
                VerticalAlignment = VerticalAlignment.Center
            };
            var hintText = new TextBlock
            {
                Text = "Ctrl + Scroll to zoom",
                Foreground = ZeroWpfTheme.TextSecondary,
                FontSize = 11.5,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            DockPanel.SetDock(hintText, Dock.Right);
            statusDock.Children.Add(hintText);
            statusDock.Children.Add(_statusText);
            _statusBar.Child = statusDock;
            Grid.SetRow(_statusBar, 2);
            _rootGrid.Children.Add(_statusBar);

            PreviewKeyDown += OnPreviewKeyDown;

            AddVisualChild(_rootGrid);
            Localizer.CultureChanged += OnCultureChanged;
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;

            UpdateLocalizedStrings();
            ApplyZoom();
            UpdatePageDisplay();
        }

        protected override int VisualChildrenCount => 1;

        protected override Visual GetVisualChild(int index) => _rootGrid;

        protected override Size MeasureOverride(Size constraint)
        {
            _rootGrid.Measure(constraint);
            return _rootGrid.DesiredSize;
        }

        protected override Size ArrangeOverride(Size arrangeBounds)
        {
            _rootGrid.Arrange(new Rect(arrangeBounds));
            return arrangeBounds;
        }

        public void SetPages(IEnumerable<Visual> pages)
        {
            _pages.Clear();
            if (pages != null)
            {
                _pages.AddRange(pages);
            }
            _currentPageIndex = 0;
            UpdatePageDisplay();
        }

        public void ApplyCtrlWheelZoom(int wheelDelta)
        {
            if (wheelDelta == 0)
                return;

            double factor = wheelDelta > 0 ? WheelZoomStep : (1.0 / WheelZoomStep);
            ZoomFactor = _zoomFactor * factor;
        }

        public void ZoomIn() => ApplyCtrlWheelZoom(120);

        public void ZoomOut() => ApplyCtrlWheelZoom(-120);

        public void ResetZoom() => ZoomFactor = 1.0;

        public void FitToPage()
        {
            double vw = _scrollViewer.ViewportWidth > 80 ? _scrollViewer.ViewportWidth - 56 : Math.Max(300, ActualWidth - 64);
            double vh = _scrollViewer.ViewportHeight > 80 ? _scrollViewer.ViewportHeight - 56 : Math.Max(300, ActualHeight - 120);
            double zx = vw / Math.Max(1.0, _paperWidth);
            double zy = vh / Math.Max(1.0, _paperHeight);
            ZoomFactor = Math.Min(zx, zy);
        }

        public void FitToWidth()
        {
            double vw = _scrollViewer.ViewportWidth > 80 ? _scrollViewer.ViewportWidth - 64 : Math.Max(300, ActualWidth - 72);
            ZoomFactor = vw / Math.Max(1.0, _paperWidth);
        }

        public void ToggleOrientation()
        {
            double prevW = _paperWidth;
            _paperWidth = _paperHeight;
            _paperHeight = prevW;
            UpdatePageDisplay();
        }

        public bool ExportCurrentPageToPng(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                return false;

            int width = Math.Max(1, (int)Math.Round(_paperWidth));
            int height = Math.Max(1, (int)Math.Round(_paperHeight));
            var rtb = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);

            _paperCanvas.Measure(new Size(_paperWidth, _paperHeight));
            _paperCanvas.Arrange(new Rect(0, 0, _paperWidth, _paperHeight));
            rtb.Render(_paperCanvas);

            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(rtb));
            using var stream = File.Create(filePath);
            encoder.Save(stream);
            return true;
        }

        public void ExecutePrint()
        {
            PrintRequested?.Invoke(this, EventArgs.Empty);

            var dialog = new PrintDialog();
            if (dialog.ShowDialog() == true)
            {
                if (_pages.Count > 0 && _currentPageIndex < _pages.Count)
                {
                    dialog.PrintVisual(_pages[_currentPageIndex], "ZeroUI Document Print");
                }
                else
                {
                    dialog.PrintVisual(_paperCanvas, "ZeroUI Document Print");
                }
            }
        }

        private void OnPreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if ((Keyboard.Modifiers & ModifierKeys.Control) != 0)
            {
                ApplyCtrlWheelZoom(e.Delta);
                e.Handled = true;
            }
        }

        private void OnPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if ((Keyboard.Modifiers & ModifierKeys.Control) != 0)
            {
                switch (e.Key)
                {
                    case Key.Add:
                    case Key.OemPlus:
                        ZoomIn();
                        e.Handled = true;
                        return;
                    case Key.Subtract:
                    case Key.OemMinus:
                        ZoomOut();
                        e.Handled = true;
                        return;
                    case Key.D0:
                    case Key.NumPad0:
                        ResetZoom();
                        e.Handled = true;
                        return;
                    case Key.P:
                        ExecutePrint();
                        e.Handled = true;
                        return;
                }
            }

            switch (e.Key)
            {
                case Key.PageUp:
                    CurrentPageIndex--;
                    e.Handled = true;
                    break;
                case Key.PageDown:
                    CurrentPageIndex++;
                    e.Handled = true;
                    break;
                case Key.Home:
                    CurrentPageIndex = 0;
                    e.Handled = true;
                    break;
                case Key.End:
                    CurrentPageIndex = PageCount - 1;
                    e.Handled = true;
                    break;
            }
        }

        private void ShowExportPngDialog()
        {
            var dlg = new SaveFileDialog
            {
                Filter = "PNG Image (*.png)|*.png",
                FileName = $"document_page_{_currentPageIndex + 1}.png",
                Title = "Export Preview Page to PNG"
            };
            if (dlg.ShowDialog() == true)
            {
                ExportCurrentPageToPng(dlg.FileName);
            }
        }

        private void ApplyZoom()
        {
            _paperCanvas.LayoutTransform = new ScaleTransform(_zoomFactor, _zoomFactor);

            int pct = (int)Math.Round(_zoomFactor * 100);
            string label = $"{pct}%";
            _suppressZoomComboSync = true;
            try
            {
                if (_zoomCombo.Items.Contains(label))
                {
                    _zoomCombo.SelectedItem = label;
                }
                else
                {
                    _zoomCombo.SelectedIndex = -1;
                }
            }
            finally
            {
                _suppressZoomComboSync = false;
            }

            UpdateStatusBar();
            ZoomChanged?.Invoke(this, EventArgs.Empty);
        }

        private void UpdateLocalizedStrings()
        {
            _btnPrint.Content = Localizer.GetString(StringId.PrintButton);
            _btnFitPage.Content = Localizer.GetString(StringId.ZoomFit);
        }

        private void UpdatePageDisplay()
        {
            _pageStatusLabel.Text = Localizer.GetFormattedString(StringId.PrintStatusFormat, _currentPageIndex + 1, PageCount);
            _paperCanvas.Width = _paperWidth;
            _paperCanvas.Height = _paperHeight;
            _btnOrientation.Content = IsLandscape ? "Landscape" : "Portrait";

            _btnFirst.IsEnabled = _currentPageIndex > 0;
            _btnPrev.IsEnabled = _currentPageIndex > 0;
            _btnNext.IsEnabled = _currentPageIndex < PageCount - 1;
            _btnLast.IsEnabled = _currentPageIndex < PageCount - 1;

            if (_pages.Count > 0 && _currentPageIndex < _pages.Count)
            {
                var pageVisual = _pages[_currentPageIndex];
                if (pageVisual is UIElement uiElem)
                {
                    _paperCanvas.Child = uiElem;
                }
                else
                {
                    _paperCanvas.Child = new VisualHost(pageVisual);
                }
            }
            else
            {
                var sample = new Canvas();
                var text = new TextBlock
                {
                    Text = "Enterprise Document Print Preview\r\nReady for vector printing",
                    Foreground = Brushes.Gray,
                    FontSize = 16,
                    FontFamily = new FontFamily("Segoe UI"),
                    Margin = new Thickness(48, 48, 0, 0)
                };
                sample.Children.Add(text);
                _paperCanvas.Child = sample;
            }

            UpdateStatusBar();
        }

        private void UpdateStatusBar()
        {
            int pct = (int)Math.Round(_zoomFactor * 100);
            string orientation = IsLandscape ? "Landscape" : "Portrait";
            _statusText.Text = $"Page {_currentPageIndex + 1} of {PageCount}  |  Zoom: {pct}%  |  {Math.Round(_paperWidth)}x{Math.Round(_paperHeight)} {orientation}";
        }

        private void UpdateTheme()
        {
            Background = ZeroWpfTheme.BgPrimary;
            _toolbar.Background = ZeroWpfTheme.BgCard;
            _toolbar.BorderBrush = ZeroWpfTheme.BorderDefault;
            _statusBar.Background = ZeroWpfTheme.BgCard;
            _statusBar.BorderBrush = ZeroWpfTheme.BorderDefault;
            _scrollViewer.Background = ZeroWpfTheme.BgPrimary;
            _pageStatusLabel.Foreground = ZeroWpfTheme.TextPrimary;
            _statusText.Foreground = ZeroWpfTheme.TextPrimary;
        }

        private void OnCultureChanged(object? sender, EventArgs e)
        {
            UpdateLocalizedStrings();
            UpdatePageDisplay();
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            ZeroWpfTheme.ThemeChanged += UpdateTheme;
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            ZeroWpfTheme.ThemeChanged -= UpdateTheme;
        }

        private static ZButton CreateToolbarButton(string text, ButtonVariant variant, RoutedEventHandler onClick)
        {
            var btn = new ZButton
            {
                Content = text,
                Variant = variant,
                Height = 28,
                MinWidth = 30,
                Padding = new Thickness(9, 2, 9, 2),
                Margin = new Thickness(2, 0, 2, 0),
                FontSize = 12
            };
            btn.Click += onClick;
            return btn;
        }

        private static Border CreateSeparator()
        {
            return new Border
            {
                Width = 1,
                Height = 18,
                Background = ZeroWpfTheme.BorderDefault,
                Margin = new Thickness(6, 0, 6, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
        }

        private sealed class VisualHost : FrameworkElement
        {
            private readonly Visual _visual;
            public VisualHost(Visual visual) { _visual = visual; AddVisualChild(visual); }
            protected override int VisualChildrenCount => 1;
            protected override Visual GetVisualChild(int index) => _visual;
        }
    }

    internal static class PanelExtensions
    {
        public static void ControlsAdd(this Panel panel, UIElement element)
        {
            panel.Children.Add(element);
        }
    }
}
