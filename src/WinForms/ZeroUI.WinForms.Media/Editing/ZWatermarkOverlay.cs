using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using ZeroUI.Core.Media;
using ZeroUI.WinForms.Base;
using ZeroUI.WinForms.Rendering;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Media
{
    /// <summary>
    /// Security watermark overlay supporting text, logo image, opacity, rotation, and tiled placement (WinForms).
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Media")]
    [Description("Renders positioned or tiled text/logo watermarks over media surfaces")]
    public class ZWatermarkOverlay : ControlBase
    {
        private string _watermarkText = "CONFIDENTIAL";
        private Image? _logoSource;
        private WatermarkPlacement _placement = WatermarkPlacement.DiagonalTiled;
        private double _watermarkOpacity = 0.25;
        private double _rotationAngle = -28.0;
        private double _watermarkFontSize = 16.0;
        private Color _textColor = Color.Empty;
        private double _tileSpacing = 120.0;

        public ZWatermarkOverlay()
        {
            Size = new Size(320, 200);
            MinimumSize = new Size(40, 40);
        }

        [Category("Appearance")]
        [DefaultValue("CONFIDENTIAL")]
        public string WatermarkText { get => _watermarkText; set { _watermarkText = value ?? string.Empty; Invalidate(); } }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Image? LogoSource { get => _logoSource; set { _logoSource = value; Invalidate(); } }

        [Category("Appearance")]
        [DefaultValue(WatermarkPlacement.DiagonalTiled)]
        public WatermarkPlacement Placement { get => _placement; set { _placement = value; Invalidate(); } }

        [Category("Appearance")]
        [DefaultValue(0.25d)]
        public double WatermarkOpacity { get => _watermarkOpacity; set { _watermarkOpacity = Math.Max(0.0, Math.Min(1.0, value)); Invalidate(); } }

        [Category("Appearance")]
        [DefaultValue(-28.0d)]
        public double RotationAngle { get => _rotationAngle; set { _rotationAngle = value; Invalidate(); } }

        [Category("Appearance")]
        [DefaultValue(16.0d)]
        public double WatermarkFontSize { get => _watermarkFontSize; set { _watermarkFontSize = Math.Max(6.0, value); Invalidate(); } }

        [Category("Appearance")]
        public Color TextColor { get => _textColor; set { _textColor = value; Invalidate(); } }

        [Category("Layout")]
        [DefaultValue(120.0d)]
        public double TileSpacing { get => _tileSpacing; set { _tileSpacing = Math.Max(40.0, value); Invalidate(); } }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var p = ZeroTheme.Colors;

            int alpha = Math.Max(0, Math.Min(255, (int)Math.Round(_watermarkOpacity * 255.0)));
            Color baseColor = _textColor.IsEmpty ? p.TextMuted : _textColor;
            using var brush = new SolidBrush(Color.FromArgb(alpha, baseColor));
            var font = ZeroFontCache.Get("Segoe UI", (float)_watermarkFontSize, FontStyle.Bold);

            if (string.IsNullOrEmpty(_watermarkText)) return;

            if (_placement == WatermarkPlacement.DiagonalTiled)
            {
                float step = (float)_tileSpacing;
                for (float y = step * 0.5f; y < Height + step; y += step)
                {
                    for (float x = step * 0.5f; x < Width + step; x += step)
                    {
                        DrawRotatedText(g, _watermarkText, font, brush, x, y, (float)_rotationAngle);
                    }
                }
            }
            else
            {
                float x = Width * 0.5f;
                float y = Height * 0.5f;
                if (_placement == WatermarkPlacement.TopLeft) { x = 80f; y = 24f; }
                else if (_placement == WatermarkPlacement.TopRight) { x = Math.Max(80f, Width - 80f); y = 24f; }
                else if (_placement == WatermarkPlacement.BottomLeft) { x = 80f; y = Math.Max(24f, Height - 24f); }
                else if (_placement == WatermarkPlacement.BottomRight) { x = Math.Max(80f, Width - 80f); y = Math.Max(24f, Height - 24f); }
                DrawRotatedText(g, _watermarkText, font, brush, x, y, _placement == WatermarkPlacement.Center ? (float)_rotationAngle : 0f);
            }
        }

        private static void DrawRotatedText(Graphics g, string text, Font font, Brush brush, float x, float y, float angle)
        {
            var state = g.Save();
            g.TranslateTransform(x, y);
            g.RotateTransform(angle);
            var size = g.MeasureString(text, font);
            g.DrawString(text, font, brush, -size.Width * 0.5f, -size.Height * 0.5f);
            g.Restore(state);
        }
    }
}
