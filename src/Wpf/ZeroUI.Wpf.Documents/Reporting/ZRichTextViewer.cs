using System;
using System.Net;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Wpf.Documents
{
    /// <summary>
    /// Read-only rich/HTML document viewer with zoom toolbar, formatted heading/emphasis/list rendering,
    /// clipboard copy action, and dynamic theme synchronization.
    /// </summary>
    public class ZRichTextViewer : Control
    {
        private readonly DockPanel _root;
        private readonly Border _toolbar;
        private readonly TextBlock _zoomLabel;
        private readonly FlowDocumentScrollViewer _docViewer;
        private readonly FlowDocument _document;
        private string _htmlContent = string.Empty;
        private bool _showToolbar = true;
        private double _zoomLevel = 1.0;

        public ZRichTextViewer()
        {
            _root = new DockPanel();

            var barPanel = new DockPanel { LastChildFill = false };
            var zoomOut = new Button { Content = "−", Width = 30, Margin = new Thickness(0, 0, 4, 0) };
            _zoomLabel = new TextBlock { Text = "100%", Width = 48, VerticalAlignment = VerticalAlignment.Center, TextAlignment = TextAlignment.Center };
            var zoomIn = new Button { Content = "+", Width = 30, Margin = new Thickness(4, 0, 6, 0) };
            var resetZoom = new Button { Content = "100%", Width = 50, Margin = new Thickness(0, 0, 4, 0) };
            var copyBtn = new Button { Content = "Copy", Width = 58 };

            zoomOut.Click += (s, e) => ZoomLevel = Math.Max(0.5, Math.Round(_zoomLevel - 0.1, 2));
            zoomIn.Click += (s, e) => ZoomLevel = Math.Min(3.0, Math.Round(_zoomLevel + 0.1, 2));
            resetZoom.Click += (s, e) => ZoomLevel = 1.0;
            copyBtn.Click += (s, e) => CopyPlainText();

            DockPanel.SetDock(zoomOut, Dock.Left);
            DockPanel.SetDock(_zoomLabel, Dock.Left);
            DockPanel.SetDock(zoomIn, Dock.Left);
            DockPanel.SetDock(resetZoom, Dock.Left);
            DockPanel.SetDock(copyBtn, Dock.Right);

            barPanel.Children.Add(zoomOut);
            barPanel.Children.Add(_zoomLabel);
            barPanel.Children.Add(zoomIn);
            barPanel.Children.Add(resetZoom);
            barPanel.Children.Add(copyBtn);

            _toolbar = new Border
            {
                Padding = new Thickness(8, 5, 8, 5),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Child = barPanel
            };
            DockPanel.SetDock(_toolbar, Dock.Top);
            _root.Children.Add(_toolbar);

            _document = new FlowDocument { PagePadding = new Thickness(16), FontSize = 13 };
            _docViewer = new FlowDocumentScrollViewer
            {
                Document = _document,
                IsToolBarVisible = false,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto
            };
            _root.Children.Add(_docViewer);

            AddVisualChild(_root);
            AddLogicalChild(_root);

            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
            OnThemeChanged();
        }

        protected override int VisualChildrenCount => 1;
        protected override Visual GetVisualChild(int index) => _root;

        protected override Size MeasureOverride(Size availableSize)
        {
            _root.Measure(availableSize);
            return _root.DesiredSize;
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            _root.Arrange(new Rect(finalSize));
            return finalSize;
        }

        public string HtmlContent
        {
            get => _htmlContent;
            set
            {
                _htmlContent = value ?? string.Empty;
                RenderHtmlContent();
            }
        }

        public bool ShowToolbar
        {
            get => _showToolbar;
            set
            {
                _showToolbar = value;
                _toolbar.Visibility = value ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        public double ZoomLevel
        {
            get => _zoomLevel;
            set
            {
                double clamped = Math.Max(0.5, Math.Min(3.0, value <= 0 ? 1.0 : value));
                _zoomLevel = clamped;
                _docViewer.Zoom = clamped * 100.0;
                _zoomLabel.Text = $"{(int)Math.Round(clamped * 100)}%";
            }
        }

        public string PlainText => new TextRange(_document.ContentStart, _document.ContentEnd).Text;

        public void CopyPlainText()
        {
            string text = PlainText;
            if (!string.IsNullOrEmpty(text)) Clipboard.SetText(text);
        }

        private void RenderHtmlContent()
        {
            _document.Blocks.Clear();
            if (string.IsNullOrEmpty(_htmlContent)) return;

            string normalized = Regex.Replace(_htmlContent, @"<br\s*/?>", "\n", RegexOptions.IgnoreCase);
            normalized = Regex.Replace(normalized, @"</(p|div|h[1-6]|li)>", "\n", RegexOptions.IgnoreCase);
            normalized = Regex.Replace(normalized, @"<li[^>]*>", "• ", RegexOptions.IgnoreCase);

            var para = new Paragraph { Margin = new Thickness(0, 0, 0, 6) };
            var tokenRegex = new Regex(@"(<(/?)(h1|h2|h3|b|strong|i|em|u)[^>]*>)", RegexOptions.IgnoreCase);
            int boldDepth = 0, italicDepth = 0, underDepth = 0, headingLevel = 0;
            int cursor = 0;

            foreach (Match m in tokenRegex.Matches(normalized))
            {
                if (m.Index > cursor)
                {
                    AppendRun(para, normalized.Substring(cursor, m.Index - cursor), boldDepth > 0 || headingLevel > 0, italicDepth > 0, underDepth > 0, headingLevel);
                }

                bool closing = m.Groups[2].Value == "/";
                string tag = m.Groups[3].Value.ToLowerInvariant();
                if (tag == "b" || tag == "strong") boldDepth = Math.Max(0, boldDepth + (closing ? -1 : 1));
                else if (tag == "i" || tag == "em") italicDepth = Math.Max(0, italicDepth + (closing ? -1 : 1));
                else if (tag == "u") underDepth = Math.Max(0, underDepth + (closing ? -1 : 1));
                else if (tag == "h1") headingLevel = closing ? 0 : 1;
                else if (tag == "h2") headingLevel = closing ? 0 : 2;
                else if (tag == "h3") headingLevel = closing ? 0 : 3;

                cursor = m.Index + m.Length;
            }
            if (cursor < normalized.Length)
            {
                AppendRun(para, normalized.Substring(cursor), boldDepth > 0 || headingLevel > 0, italicDepth > 0, underDepth > 0, headingLevel);
            }
            _document.Blocks.Add(para);
        }

        private void AppendRun(Paragraph para, string raw, bool bold, bool italic, bool underline, int headingLevel)
        {
            string text = WebUtility.HtmlDecode(Regex.Replace(raw, @"<[^>]+>", string.Empty));
            if (text.Length == 0) return;

            var run = new Run(text)
            {
                Foreground = ZeroWpfTheme.TextPrimary,
                FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
                FontStyle = italic ? FontStyles.Italic : FontStyles.Normal,
                FontSize = headingLevel == 1 ? 22 : (headingLevel == 2 ? 18 : (headingLevel == 3 ? 15 : 13))
            };
            if (underline) run.TextDecorations = TextDecorations.Underline;
            para.Inlines.Add(run);
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            ZeroWpfTheme.ThemeChanged += OnThemeChanged;
            OnThemeChanged();
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            ZeroWpfTheme.ThemeChanged -= OnThemeChanged;
        }

        private void OnThemeChanged()
        {
            if (!Dispatcher.CheckAccess()) return;
            _root.Background = ZeroWpfTheme.BgPrimary;
            _toolbar.Background = ZeroWpfTheme.BgCard;
            _toolbar.BorderBrush = ZeroWpfTheme.BorderDefault;
            _zoomLabel.Foreground = ZeroWpfTheme.TextPrimary;
            _document.Background = ZeroWpfTheme.BgPrimary;
            _document.Foreground = ZeroWpfTheme.TextPrimary;
            if (!string.IsNullOrEmpty(_htmlContent)) RenderHtmlContent();
        }
    }
}
