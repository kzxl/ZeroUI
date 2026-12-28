using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ZeroUI.WinForms.Theme
{
    /// <summary>
    /// High-performance GDI+ graphics routines and styling helpers for ZeroUI WinForms controls.
    /// Standardizes anti-aliased card backgrounds, status badges, focus rings, and borders.
    /// </summary>
    public static class PaintHelper
    {
        /// <summary>
        /// Draws a crisp anti-aliased rounded surface with optional border whose stroke lies
        /// strictly inside <paramref name="bounds"/> on all four edges (no right/bottom clipping).
        /// </summary>
        public static void DrawRoundedSurface(Graphics g, Rectangle bounds, int radius, Color fillColor, Color borderColor, float borderWidth = 1f)
        {
            if (g == null || bounds.Width <= 0 || bounds.Height <= 0) return;

            var oldSmoothing = g.SmoothingMode;
            var oldPixelOffset = g.PixelOffsetMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            try
            {
                bool hasBorder = borderColor != Color.Transparent && borderWidth > 0f;
                bool hasFill = fillColor != Color.Transparent;

                if (hasBorder)
                {
                    float inset = borderWidth / 2f;
                    var strokeRect = new RectangleF(
                        bounds.X + inset,
                        bounds.Y + inset,
                        Math.Max(0.5f, bounds.Width - borderWidth),
                        Math.Max(0.5f, bounds.Height - borderWidth));

                    if (radius > 0)
                    {
                        float strokeRadius = Math.Max(0.5f, radius - inset);
                        using var path = Theme.ZeroUIConfig.CreateRoundedRectangleF(strokeRect, strokeRadius);
                        if (hasFill)
                        {
                            using var brush = new SolidBrush(fillColor);
                            g.FillPath(brush, path);
                        }
                        using var pen = new Pen(borderColor, borderWidth);
                        g.DrawPath(pen, path);
                    }
                    else
                    {
                        if (hasFill)
                        {
                            using var brush = new SolidBrush(fillColor);
                            g.FillRectangle(brush, bounds);
                        }
                        using var pen = new Pen(borderColor, borderWidth);
                        g.DrawRectangle(pen, strokeRect.X, strokeRect.Y, strokeRect.Width, strokeRect.Height);
                    }
                }
                else if (hasFill)
                {
                    if (radius > 0)
                    {
                        var fillRect = new RectangleF(bounds.X, bounds.Y, bounds.Width, bounds.Height);
                        using var path = Theme.ZeroUIConfig.CreateRoundedRectangleF(fillRect, radius);
                        using var brush = new SolidBrush(fillColor);
                        g.FillPath(brush, path);
                    }
                    else
                    {
                        using var brush = new SolidBrush(fillColor);
                        g.FillRectangle(brush, bounds);
                    }
                }
            }
            finally
            {
                g.PixelOffsetMode = oldPixelOffset;
                g.SmoothingMode = oldSmoothing;
            }
        }

        /// <summary>
        /// Draws a smooth anti-aliased card surface with rounded corners and border.
        /// </summary>
        public static void DrawCard(Graphics g, Rectangle bounds, Color backColor, Color borderColor, int cornerRadius = 4)
        {
            DrawRoundedSurface(g, bounds, cornerRadius, backColor, borderColor, 1f);
        }

        /// <summary>
        /// Draws a standardized industrial status pill badge (e.g. NORMAL, FAULT, ACTIVE).
        /// </summary>
        public static void DrawStatusBadge(Graphics g, Rectangle bounds, string text, Font font, Color statusColor, Color textColor, int cornerRadius = 3)
        {
            if (g == null || bounds.Width <= 0 || bounds.Height <= 0) return;

            var oldSmoothing = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // Semi-transparent badge background (20% opacity)
            Color pillFill = Color.FromArgb(40, statusColor);
            using (var path = CreateRoundedRectangle(bounds, cornerRadius))
            {
                using (var fillBrush = new SolidBrush(pillFill))
                {
                    g.FillPath(fillBrush, path);
                }
                using (var borderPen = new Pen(statusColor, 1f))
                {
                    g.DrawPath(borderPen, path);
                }
            }

            TextRenderer.DrawText(
                g,
                text,
                font,
                bounds,
                textColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);

            g.SmoothingMode = oldSmoothing;
        }

        /// <summary>
        /// Draws a crisp accessibility-compliant solid focus ring (WCAG 2.1 AA non-text contrast >= 3:1).
        /// </summary>
        public static void DrawFocusRing(Graphics g, Rectangle bounds, Color focusColor, int cornerRadius = 4)
        {
            if (g == null || bounds.Width <= 4 || bounds.Height <= 4) return;

            var oldSmoothing = g.SmoothingMode;
            var oldPixelOffset = g.PixelOffsetMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            try
            {
                const float penWidth = 1.5f;
                const float inset = 2f;
                var focusRect = new RectangleF(
                    bounds.X + inset,
                    bounds.Y + inset,
                    bounds.Width - (inset * 2f),
                    bounds.Height - (inset * 2f));
                using var pen = new Pen(focusColor, penWidth);
                if (cornerRadius > 0)
                {
                    using var path = Theme.ZeroUIConfig.CreateRoundedRectangleF(focusRect, Math.Max(0.5f, cornerRadius - inset));
                    g.DrawPath(pen, path);
                }
                else
                {
                    g.DrawRectangle(pen, focusRect.X, focusRect.Y, focusRect.Width, focusRect.Height);
                }
            }
            finally
            {
                g.PixelOffsetMode = oldPixelOffset;
                g.SmoothingMode = oldSmoothing;
            }
        }

        /// <summary>
        /// Draws a standardized industrial container card box with subtle theme-aware alpha fill and a header title.
        /// </summary>
        public static void DrawCardBox(Graphics g, Rectangle bounds, string title, Font titleFont, ZeroThemePalette palette)
        {
            if (g == null || bounds.Width <= 0 || bounds.Height <= 0) return;

            using (var boxBrush = new SolidBrush(Color.FromArgb(12, palette.TextPrimary)))
            using (var borderPen = new Pen(palette.Border, 1f))
            {
                g.FillRectangle(boxBrush, bounds);
                g.DrawRectangle(borderPen, bounds);
                if (!string.IsNullOrEmpty(title) && titleFont != null)
                {
                    Rectangle titleRect = new Rectangle(bounds.X + 14, bounds.Y + 8, Math.Max(10, bounds.Width - 28), 18);
                    TextRenderer.DrawText(g, title, titleFont, titleRect, palette.TextSecondary,
                        TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.EndEllipsis);
                }
            }
        }

        /// <summary>
        /// Draws a standardized KPI summary cell with a secondary small label and a prominent value.
        /// </summary>
        public static void DrawKpiCell(Graphics g, Rectangle bounds, string label, string value, Color valueColor, Font labelFont, Font valueFont, ZeroThemePalette palette)
        {
            if (g == null || bounds.Width <= 0 || bounds.Height <= 0) return;

            if (!string.IsNullOrEmpty(label) && labelFont != null)
            {
                Rectangle lblRect = new Rectangle(bounds.X + 10, bounds.Y + 5, Math.Max(10, bounds.Width - 16), 16);
                TextRenderer.DrawText(g, label, labelFont, lblRect, palette.TextSecondary,
                    TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.EndEllipsis);
            }
            if (!string.IsNullOrEmpty(value) && valueFont != null)
            {
                Rectangle valRect = new Rectangle(bounds.X + 10, bounds.Y + 22, Math.Max(10, bounds.Width - 16), Math.Max(16, bounds.Height - 24));
                TextRenderer.DrawText(g, value, valueFont, valRect, valueColor,
                    TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.EndEllipsis);
            }
        }

        /// <summary>
        /// Draws a two-column key-value data row aligned across a card panel with overlap prevention.
        /// </summary>
        public static void DrawDataRow(Graphics g, Rectangle bounds, string label, string value, Color labelColor, Color valueColor, Font labelFont, Font valueFont)
        {
            if (g == null || bounds.Width <= 0 || bounds.Height <= 0) return;

            Size valSize = (!string.IsNullOrEmpty(value) && valueFont != null)
                ? TextRenderer.MeasureText(g, value, valueFont)
                : Size.Empty;

            if (!string.IsNullOrEmpty(label) && labelFont != null)
            {
                int maxLabelW = Math.Max(10, bounds.Width - valSize.Width - 8);
                Rectangle labelRect = new Rectangle(bounds.X, bounds.Y, maxLabelW, bounds.Height);
                TextRenderer.DrawText(g, label, labelFont, labelRect, labelColor,
                    TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.EndEllipsis);
            }

            if (valSize.Width > 0 && valueFont != null)
            {
                int valX = Math.Max(bounds.X, bounds.Right - valSize.Width);
                int valW = Math.Min(valSize.Width, bounds.Right - valX);
                Rectangle valRect = new Rectangle(valX, bounds.Y, valW, bounds.Height);
                TextRenderer.DrawText(g, value, valueFont, valRect, valueColor,
                    TextFormatFlags.Right | TextFormatFlags.Top | TextFormatFlags.EndEllipsis);
            }
        }

        /// <summary>
        /// Draws a small circular status LED indicator with an adjacent caption.
        /// </summary>
        public static void DrawLedIndicator(Graphics g, int x, int y, Color ledColor, string label, Font font)
        {
            if (g == null) return;

            using (var brush = new SolidBrush(ledColor))
            {
                g.FillEllipse(brush, x, y, 10, 10);
            }

            if (!string.IsNullOrEmpty(label) && font != null)
            {
                TextRenderer.DrawText(g, label, font, new Point(x + 14, y - 2), ledColor);
            }
        }

        /// <summary>
        /// Creates a GraphicsPath for a rounded rectangle.
        /// </summary>
        public static GraphicsPath CreateRoundedRectangle(Rectangle rect, int radius)
        {
            var path = new GraphicsPath();
            if (radius <= 0)
            {
                path.AddRectangle(rect);
                return path;
            }

            int diameter = radius * 2;
            Size size = new Size(diameter, diameter);
            Rectangle arc = new Rectangle(rect.Location, size);

            // Top-left
            path.AddArc(arc, 180, 90);

            // Top-right
            arc.X = rect.Right - diameter;
            path.AddArc(arc, 270, 90);

            // Bottom-right
            arc.Y = rect.Bottom - diameter;
            path.AddArc(arc, 0, 90);

            // Bottom-left
            arc.X = rect.Left;
            path.AddArc(arc, 90, 90);

            path.CloseFigure();
            return path;
        }
    }

    /// <summary>
    /// Backward-compatibility alias for <see cref="PaintHelper"/>.
    /// </summary>
    public static class ZeroPaintHelper
    {
        public static void DrawCard(Graphics g, Rectangle bounds, Color backColor, Color borderColor, int cornerRadius = 4)
            => PaintHelper.DrawCard(g, bounds, backColor, borderColor, cornerRadius);

        public static void DrawStatusBadge(Graphics g, Rectangle bounds, string text, Font font, Color statusColor, Color textColor, int cornerRadius = 3)
            => PaintHelper.DrawStatusBadge(g, bounds, text, font, statusColor, textColor, cornerRadius);

        public static void DrawFocusRing(Graphics g, Rectangle bounds, Color focusColor, int cornerRadius = 4)
            => PaintHelper.DrawFocusRing(g, bounds, focusColor, cornerRadius);

        public static GraphicsPath CreateRoundedRectangle(Rectangle rect, int radius)
            => PaintHelper.CreateRoundedRectangle(rect, radius);
    }
}
