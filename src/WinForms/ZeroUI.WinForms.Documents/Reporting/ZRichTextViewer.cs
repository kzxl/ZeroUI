using System;
using System.ComponentModel;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Documents
{
    /// <summary>
    /// Read-only rich/HTML document viewer with zoom toolbar, formatted heading/emphasis/list rendering,
    /// clipboard copy action, and dynamic theme synchronization.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Reporting & Documents")]
    [Description("Read-only rich text and basic HTML viewer with zoom toolbar")]
    public class ZRichTextViewer : Control
    {
        private readonly Panel _toolbar;
        private readonly Button _zoomOutBtn;
        private readonly Button _zoomInBtn;
        private readonly Button _resetZoomBtn;
        private readonly Button _copyBtn;
        private readonly Label _zoomLabel;
        private readonly RichTextBox _viewer;
        private string _htmlContent = string.Empty;
        private bool _showToolbar = true;
        private double _zoomLevel = 1.0;
        private readonly EventHandler _themeHandler;

        public ZRichTextViewer()
        {
            Size = new Size(560, 380);
            _toolbar = new Panel { Dock = DockStyle.Top, Height = 34, Padding = new Padding(6, 4, 6, 4) };
            _zoomOutBtn = new Button { Text = "−", Width = 30, Dock = DockStyle.Left, FlatStyle = FlatStyle.Flat };
            _zoomLabel = new Label { Text = "100%", Width = 54, Dock = DockStyle.Left, TextAlign = ContentAlignment.MiddleCenter };
            _zoomInBtn = new Button { Text = "+", Width = 30, Dock = DockStyle.Left, FlatStyle = FlatStyle.Flat };
            _resetZoomBtn = new Button { Text = "100%", Width = 52, Dock = DockStyle.Left, FlatStyle = FlatStyle.Flat };
            _copyBtn = new Button { Text = "Copy", Width = 60, Dock = DockStyle.Right, FlatStyle = FlatStyle.Flat };

            _zoomOutBtn.Click += (s, e) => ZoomLevel = Math.Max(0.5, Math.Round(_zoomLevel - 0.1, 2));
            _zoomInBtn.Click += (s, e) => ZoomLevel = Math.Min(3.0, Math.Round(_zoomLevel + 0.1, 2));
            _resetZoomBtn.Click += (s, e) => ZoomLevel = 1.0;
            _copyBtn.Click += (s, e) => CopyPlainText();

            _toolbar.Controls.Add(_copyBtn);
            _toolbar.Controls.Add(_resetZoomBtn);
            _toolbar.Controls.Add(_zoomInBtn);
            _toolbar.Controls.Add(_zoomLabel);
            _toolbar.Controls.Add(_zoomOutBtn);

            _viewer = new RichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                BorderStyle = BorderStyle.None,
                DetectUrls = true,
                ScrollBars = RichTextBoxScrollBars.Vertical
            };

            Controls.Add(_viewer);
            Controls.Add(_toolbar);

            _themeHandler = (s, e) => { if (!IsDisposed) ApplyTheme(); };
            ZeroTheme.ThemeChanged += _themeHandler;
            ApplyTheme();
        }

        [Category("Content")]
        [DefaultValue("")]
        public string HtmlContent
        {
            get => _htmlContent;
            set
            {
                _htmlContent = value ?? string.Empty;
                RenderHtmlContent();
            }
        }

        [Category("Appearance")]
        [DefaultValue(true)]
        public bool ShowToolbar
        {
            get => _showToolbar;
            set
            {
                _showToolbar = value;
                _toolbar.Visible = value;
            }
        }

        [Category("Appearance")]
        [DefaultValue(1.0)]
        public double ZoomLevel
        {
            get => _zoomLevel;
            set
            {
                double clamped = Math.Max(0.5, Math.Min(3.0, value <= 0 ? 1.0 : value));
                _zoomLevel = clamped;
                _viewer.ZoomFactor = (float)clamped;
                _zoomLabel.Text = $"{(int)Math.Round(clamped * 100)}%";
            }
        }

        public string PlainText => _viewer.Text;

        public void CopyPlainText()
        {
            if (!string.IsNullOrEmpty(_viewer.Text))
            {
                Clipboard.SetText(_viewer.Text);
            }
        }

        private void RenderHtmlContent()
        {
            _viewer.Clear();
            if (string.IsNullOrEmpty(_htmlContent)) return;

            string normalized = Regex.Replace(_htmlContent, @"<br\s*/?>", "\n", RegexOptions.IgnoreCase);
            normalized = Regex.Replace(normalized, @"</(p|div|h[1-6]|li)>", "\n", RegexOptions.IgnoreCase);
            normalized = Regex.Replace(normalized, @"<li[^>]*>", "• ", RegexOptions.IgnoreCase);

            var tokenRegex = new Regex(@"(<(/?)(h1|h2|h3|b|strong|i|em|u)[^>]*>)", RegexOptions.IgnoreCase);
            int boldDepth = 0, italicDepth = 0, underDepth = 0, headingLevel = 0;
            int cursor = 0;
            var p = ZeroTheme.Palette;

            foreach (Match m in tokenRegex.Matches(normalized))
            {
                if (m.Index > cursor)
                {
                    AppendChunk(normalized.Substring(cursor, m.Index - cursor), boldDepth > 0 || headingLevel > 0, italicDepth > 0, underDepth > 0, headingLevel, p.TextPrimary);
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
                AppendChunk(normalized.Substring(cursor), boldDepth > 0 || headingLevel > 0, italicDepth > 0, underDepth > 0, headingLevel, p.TextPrimary);
            }
            _viewer.Select(0, 0);
        }

        private void AppendChunk(string raw, bool bold, bool italic, bool underline, int headingLevel, Color color)
        {
            string text = Regex.Replace(raw, @"<[^>]+>", string.Empty);
            text = System.Net.WebUtility.HtmlDecode(text);
            if (text.Length == 0) return;

            FontStyle style = FontStyle.Regular;
            if (bold) style |= FontStyle.Bold;
            if (italic) style |= FontStyle.Italic;
            if (underline) style |= FontStyle.Underline;

            float size = headingLevel == 1 ? Font.Size + 6f : (headingLevel == 2 ? Font.Size + 3.5f : (headingLevel == 3 ? Font.Size + 1.5f : Font.Size));
            _viewer.SelectionStart = _viewer.TextLength;
            _viewer.SelectionLength = 0;
            _viewer.SelectionColor = color;
            using (var chunkFont = new Font(Font.FontFamily, size, style))
            {
                _viewer.SelectionFont = chunkFont;
                _viewer.AppendText(text);
            }
        }

        private void ApplyTheme()
        {
            if (IsDisposed || _toolbar == null || _viewer == null) return;
            var p = ZeroTheme.Palette;
            BackColor = p.Surface;
            _toolbar.BackColor = p.SurfaceElevated;
            _zoomLabel.ForeColor = p.TextPrimary;
            _viewer.BackColor = p.Surface;
            _viewer.ForeColor = p.TextPrimary;

            foreach (Button btn in new[] { _zoomOutBtn, _zoomInBtn, _resetZoomBtn, _copyBtn })
            {
                btn.BackColor = p.Surface;
                btn.ForeColor = p.TextPrimary;
                btn.FlatAppearance.BorderColor = p.Border;
                btn.FlatAppearance.BorderSize = 1;
            }
            if (!string.IsNullOrEmpty(_htmlContent)) RenderHtmlContent();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ZeroTheme.ThemeChanged -= _themeHandler;
            }
            base.Dispose(disposing);
        }
    }
}
