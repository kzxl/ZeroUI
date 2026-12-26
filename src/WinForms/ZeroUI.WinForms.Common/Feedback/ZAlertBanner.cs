using System;

using ZeroUI.Core.Icons;
using ZeroUI.WinForms.Icons;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using ZeroUI.WinForms.Rendering;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Feedback
{
    public enum ZeroAlertSeverity

    {
        Info,
        Success,
        Warning,
        Error
    }

    /// <summary>
    /// Modern dismissible alert banner for factory floor stoppage, defect alarms, and system broadcasts.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Industrial & SCADA")]
    [DefaultProperty("Title")]
    [DefaultEvent("Closed")]
    [Description("Dismissible alert banner for factory floor stoppages and system notifications")]
    [ToolboxBitmap(typeof(ZeroIcons), "ZeroAlertBanner.bmp")]
    public class ZAlertBanner : Control
    {

        private ZeroAlertSeverity _severity = ZeroAlertSeverity.Warning;
        private string _title = "Alert Title";
        private string _message = "Alert detailed notification message.";
        private bool _isClosable = true;
        private Rectangle _closeRect;
        private bool _isCloseHovered = false;

        public event EventHandler? Closed;

        public ZAlertBanner()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor, true);

            Size = new Size(500, 48);
            Dock = DockStyle.Top;
            Font = ZeroFontCache.Get("Segoe UI", 9f);

            ZeroTheme.ThemeChanged += OnThemeChanged;
        }

        private void OnThemeChanged(object? sender, EventArgs e) => Invalidate();

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ZeroTheme.ThemeChanged -= OnThemeChanged;
            }
            base.Dispose(disposing);
        }

        [Category("Appearance")]
        [DefaultValue(ZeroAlertSeverity.Warning)]
        public ZeroAlertSeverity Severity
        {
            get => _severity;
            set { _severity = value; Invalidate(); }
        }

        [Category("Appearance")]
        [DefaultValue("Alert Title")]
        public string Title
        {
            get => _title;
            set { _title = value; Invalidate(); }
        }

        [Category("Appearance")]
        [DefaultValue("Alert detailed notification message.")]
        public string Message
        {
            get => _message;
            set { _message = value; Invalidate(); }
        }

        [Category("Behavior")]
        [DefaultValue(true)]
        public bool IsClosable
        {
            get => _isClosable;
            set { _isClosable = value; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            var (bgCol, borderCol, iconCol, iconChar) = GetThemeColors(_severity);

            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);

            // 1. Draw Background & Rounded Border
            using (var path = CreateRoundedRectangle(rect, 6))
            {
                using var bgBrush = new SolidBrush(bgCol);
                g.FillPath(bgBrush, path);

                using var borderPen = new Pen(borderCol, 1f);
                g.DrawPath(borderPen, path);
            }

            // 2. Draw Severity Vector Icon (16px)
            int iconX = 14;
            int centerY = Height / 2;
            IconKey severityKey = _severity switch
            {
                ZeroAlertSeverity.Success => IconKey.Success,
                ZeroAlertSeverity.Warning => IconKey.Warning,
                ZeroAlertSeverity.Error => IconKey.Error,
                _ => IconKey.Info
            };
            ZeroVectorIcons.Draw(g, severityKey, new RectangleF(iconX, centerY - 8f, 16f, 16f), iconCol);

            // 3. Draw Title & Message
            int textLeft = iconX + 26;
            int textRight = _isClosable ? Width - 36 : Width - 14;
            int textWidth = Math.Max(20, textRight - textLeft);

            var titleFont = ZeroFontCache.Get("Segoe UI", 9f, FontStyle.Bold);
            Size titleSize = TextRenderer.MeasureText(g, _title, titleFont);
            var palette = ZeroTheme.Colors;

            if (string.IsNullOrEmpty(_message))
            {
                Rectangle singleRect = new Rectangle(textLeft, 0, textWidth, Height);
                TextRenderer.DrawText(g, _title, titleFont, singleRect, palette.TextPrimary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
            else
            {
                // Title and message inline or stacked
                Rectangle titleRect = new Rectangle(textLeft, 0, titleSize.Width + 4, Height);
                TextRenderer.DrawText(g, _title + ":", titleFont, titleRect, palette.TextPrimary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

                int msgLeft = titleRect.Right + 4;
                var msgFont = ZeroFontCache.Get("Segoe UI", 9f, FontStyle.Regular);
                Rectangle msgRect = new Rectangle(msgLeft, 0, textRight - msgLeft, Height);
                TextRenderer.DrawText(g, _message, msgFont, msgRect, palette.TextSecondary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }

            // 4. Draw Close Button (16px vector icon)
            if (_isClosable)
            {
                _closeRect = new Rectangle(Width - 28, centerY - 10, 20, 20);
                Color closeColor = _isCloseHovered ? palette.TextPrimary : palette.TextSecondary;
                ZeroVectorIcons.Draw(g, IconKey.Close, new RectangleF(_closeRect.X + 3f, _closeRect.Y + 3f, 14f, 14f), closeColor);
            }
            else
            {
                _closeRect = Rectangle.Empty;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!_closeRect.IsEmpty && _closeRect.Contains(e.Location))
            {
                if (!_isCloseHovered)
                {
                    _isCloseHovered = true;
                    Cursor = Cursors.Hand;
                    Invalidate(_closeRect);
                }
            }
            else if (_isCloseHovered)
            {
                _isCloseHovered = false;
                Cursor = Cursors.Default;
                Invalidate(_closeRect);
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_isCloseHovered)
            {
                _isCloseHovered = false;
                Cursor = Cursors.Default;
                Invalidate(_closeRect);
            }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button == MouseButtons.Left && !_closeRect.IsEmpty && _closeRect.Contains(e.Location))
            {
                Visible = false;
                Closed?.Invoke(this, EventArgs.Empty);
            }
        }

        private static (Color bg, Color border, Color icon, string glyph) GetThemeColors(ZeroAlertSeverity severity)
        {
            var palette = ZeroTheme.Colors;
            return severity switch
            {
                ZeroAlertSeverity.Success => (Color.FromArgb(ZeroTheme.IsDark ? 35 : 28, palette.Success), palette.Success, palette.Success, "✔"),
                ZeroAlertSeverity.Warning => (Color.FromArgb(ZeroTheme.IsDark ? 35 : 28, palette.Warning), palette.Warning, palette.Warning, "⚠"),
                ZeroAlertSeverity.Error => (Color.FromArgb(ZeroTheme.IsDark ? 35 : 28, palette.Danger), palette.Danger, palette.Danger, "✖"),
                _ => (Color.FromArgb(ZeroTheme.IsDark ? 35 : 28, palette.Info), palette.Info, palette.Info, "ℹ")
            };
        }

        private static GraphicsPath CreateRoundedRectangle(Rectangle rect, int radius) =>
            ZeroUIConfig.CreateRoundedRectangle(rect, radius);
    }

#region Backward Compatibility Shims (5-Release Deprecation Policy)

#endregion
}
