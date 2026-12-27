using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using ZeroUI.WinForms.Base;
using ZeroUI.WinForms.Rendering;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Media
{
    public enum CompareViewMode
    {
        SideBySide,
        SplitCurtain,
        FadeBlend
    }

    /// <summary>
    /// Before/After image comparator supporting side-by-side, interactive split curtain, and fade blend modes (WinForms).
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Media")]
    [Description("Compares Before and After images with split curtain, side-by-side, or blend modes")]
    public class ZCompareViewer : ControlBase
    {
        private Image? _beforeSource;
        private Image? _afterSource;
        private CompareViewMode _mode = CompareViewMode.SplitCurtain;
        private double _splitPosition = 0.5;
        private double _zoom = 1.0;
        private PointF _panOffset;
        private string _beforeLabel = "Before";
        private string _afterLabel = "After";
        private bool _showBadges = true;
        private bool _isDraggingSplit;

        public event EventHandler<double>? SplitPositionChanged;
        public event EventHandler<double>? ZoomChanged;
        public event EventHandler? EditValueChanged;

        public ZCompareViewer()
        {
            Size = new Size(420, 260);
            MinimumSize = new Size(100, 80);
            Cursor = Cursors.VSplit;
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Image? BeforeSource { get => _beforeSource; set { _beforeSource = value; Invalidate(); } }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Image? AfterSource { get => _afterSource; set { _afterSource = value; Invalidate(); } }

        [Category("Appearance")]
        [DefaultValue(CompareViewMode.SplitCurtain)]
        public CompareViewMode Mode { get => _mode; set { _mode = value; Invalidate(); } }

        [Category("Layout")]
        [DefaultValue(0.5d)]
        public double SplitPosition
        {
            get => _splitPosition;
            set
            {
                double clamped = Math.Max(0.0, Math.Min(1.0, value));
                if (Math.Abs(_splitPosition - clamped) < 0.0005) return;
                _splitPosition = clamped;
                SplitPositionChanged?.Invoke(this, _splitPosition);
                EditValueChanged?.Invoke(this, EventArgs.Empty);
                Invalidate();
            }
        }

        [Category("Layout")]
        [DefaultValue(1.0d)]
        public double Zoom
        {
            get => _zoom;
            set
            {
                double clamped = Math.Max(0.1, Math.Min(16.0, value));
                if (Math.Abs(_zoom - clamped) < 0.001) return;
                _zoom = clamped;
                ZoomChanged?.Invoke(this, _zoom);
                Invalidate();
            }
        }

        [Browsable(false)]
        public PointF PanOffset { get => _panOffset; set { _panOffset = value; Invalidate(); } }

        [Category("Appearance")]
        [DefaultValue("Before")]
        public string BeforeLabel { get => _beforeLabel; set { _beforeLabel = value ?? string.Empty; Invalidate(); } }

        [Category("Appearance")]
        [DefaultValue("After")]
        public string AfterLabel { get => _afterLabel; set { _afterLabel = value ?? string.Empty; Invalidate(); } }

        [Category("Appearance")]
        [DefaultValue(true)]
        public bool ShowBadges { get => _showBadges; set { _showBadges = value; Invalidate(); } }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || Width <= 0) return;
            _isDraggingSplit = true;
            SplitPosition = e.X / (double)Width;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_isDraggingSplit && Width > 0) SplitPosition = e.X / (double)Width;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _isDraggingSplit = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var p = ZeroTheme.Colors;

            using (var bg = new SolidBrush(p.Surface))
            {
                g.FillRectangle(bg, 0, 0, Width, Height);
            }

            if (_mode == CompareViewMode.SideBySide)
            {
                int half = Width / 2;
                if (_beforeSource != null) g.DrawImage(_beforeSource, new Rectangle(0, 0, half - 1, Height));
                if (_afterSource != null) g.DrawImage(_afterSource, new Rectangle(half + 1, 0, Math.Max(1, Width - half - 1), Height));
                using var div = new Pen(p.Primary, 2f);
                g.DrawLine(div, half, 0, half, Height);
            }
            else if (_mode == CompareViewMode.FadeBlend)
            {
                if (_beforeSource != null) g.DrawImage(_beforeSource, new Rectangle(0, 0, Width, Height));
                if (_afterSource != null)
                {
                    using var ia = new ImageAttributes();
                    var cm = new ColorMatrix { Matrix33 = (float)_splitPosition };
                    ia.SetColorMatrix(cm, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
                    g.DrawImage(_afterSource, new Rectangle(0, 0, Width, Height), 0, 0, _afterSource.Width, _afterSource.Height, GraphicsUnit.Pixel, ia);
                }
            }
            else
            {
                int splitX = (int)Math.Round(_splitPosition * Width);
                if (_afterSource != null) g.DrawImage(_afterSource, new Rectangle(0, 0, Width, Height));
                if (_beforeSource != null)
                {
                    var state = g.Save();
                    g.SetClip(new Rectangle(0, 0, splitX, Height));
                    g.DrawImage(_beforeSource, new Rectangle(0, 0, Width, Height));
                    g.Restore(state);
                }
                using var curtain = new Pen(p.Primary, 2f);
                g.DrawLine(curtain, splitX, 0, splitX, Height);
            }

            if (_showBadges)
            {
                var font = ZeroFontCache.Get("Segoe UI", 8f, FontStyle.Bold);
                DrawBadge(g, _beforeLabel, new Rectangle(8, 8, 64, 20), font, p);
                DrawBadge(g, _afterLabel, new Rectangle(Math.Max(8, Width - 72), 8, 64, 20), font, p);
            }

            using var border = new Pen(p.Border, 1f);
            g.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
        }

        private static void DrawBadge(Graphics g, string text, Rectangle rect, Font font, ZeroThemePalette p)
        {
            using var bg = new SolidBrush(Color.FromArgb(180, p.SurfaceElevated));
            g.FillRectangle(bg, rect);
            TextRenderer.DrawText(g, text, font, rect, p.TextPrimary, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }
}
