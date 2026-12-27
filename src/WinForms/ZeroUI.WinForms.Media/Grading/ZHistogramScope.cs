using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using ZeroUI.WinForms.Base;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Media
{
    public enum HistogramChannelMode
    {
        RgbOverlay,
        Luminance,
        Red,
        Green,
        Blue
    }

    public enum HistogramScopeType
    {
        Histogram,
        Waveform,
        Parade
    }

    public sealed class HistogramZoneDragEventArgs : EventArgs
    {
        public int ZoneIndex { get; set; }
        public string ZoneName { get; set; } = string.Empty;
        public double DeltaX { get; set; }
        public double NormalizedDelta { get; set; }
    }

    /// <summary>
    /// Direct-rendered RGB/Luminance histogram scope control for WinForms matching WPF <c>ZHistogramScope</c>.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Media")]
    [Description("RGB and luminance histogram scope for image exposure inspection")]
    public class ZHistogramScope : ControlBase
    {
        private int[]? _redChannel;
        private int[]? _greenChannel;
        private int[]? _blueChannel;
        private int[]? _lumaChannel;
        private HistogramChannelMode _channelMode = HistogramChannelMode.RgbOverlay;
        private HistogramScopeType _scopeType = HistogramScopeType.Histogram;
        private double _shadowClipPercent;
        private double _highlightClipPercent;
        private bool _readOnly;

        public event EventHandler<HistogramZoneDragEventArgs>? ZoneDragged;
        public event EventHandler<int>? ZoneReset;
        public event EventHandler? EditValueChanged;

        public ZHistogramScope()
        {
            Size = new Size(260, 120);
            MinimumSize = new Size(100, 60);
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int[]? RedChannel { get => _redChannel; set { _redChannel = value; Invalidate(); } }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int[]? GreenChannel { get => _greenChannel; set { _greenChannel = value; Invalidate(); } }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int[]? BlueChannel { get => _blueChannel; set { _blueChannel = value; Invalidate(); } }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int[]? LumaChannel { get => _lumaChannel; set { _lumaChannel = value; Invalidate(); } }

        [Category("Appearance")]
        [DefaultValue(HistogramChannelMode.RgbOverlay)]
        public HistogramChannelMode ChannelMode { get => _channelMode; set { _channelMode = value; Invalidate(); } }

        [Category("Appearance")]
        [DefaultValue(HistogramScopeType.Histogram)]
        public HistogramScopeType ScopeType { get => _scopeType; set { _scopeType = value; Invalidate(); } }

        [Browsable(false)]
        public double ShadowClipPercent { get => _shadowClipPercent; set { _shadowClipPercent = value; Invalidate(); } }

        [Browsable(false)]
        public double HighlightClipPercent { get => _highlightClipPercent; set { _highlightClipPercent = value; Invalidate(); } }

        [Category("Behavior")]
        [DefaultValue(false)]
        public bool ReadOnly { get => _readOnly; set => _readOnly = value; }

        public void ComputeFromBitmap(Bitmap bitmap)
        {
            if (bitmap == null) return;
            var r = new int[256];
            var g = new int[256];
            var b = new int[256];
            var l = new int[256];
            int stepX = Math.Max(1, bitmap.Width / 128);
            int stepY = Math.Max(1, bitmap.Height / 128);
            int total = 0;

            for (int y = 0; y < bitmap.Height; y += stepY)
            {
                for (int x = 0; x < bitmap.Width; x += stepX)
                {
                    var px = bitmap.GetPixel(x, y);
                    r[px.R]++;
                    g[px.G]++;
                    b[px.B]++;
                    int lum = Math.Min(255, Math.Max(0, (int)(0.2126 * px.R + 0.7152 * px.G + 0.0722 * px.B)));
                    l[lum]++;
                    total++;
                }
            }

            _redChannel = r;
            _greenChannel = g;
            _blueChannel = b;
            _lumaChannel = l;
            if (total > 0)
            {
                _shadowClipPercent = (l[0] * 100.0) / total;
                _highlightClipPercent = (l[255] * 100.0) / total;
            }
            EditValueChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }

        public void RaiseZoneReset(int zoneIndex)
        {
            if (!_readOnly) ZoneReset?.Invoke(this, zoneIndex);
        }

        public void RaiseZoneDragged(int zoneIndex, string zoneName, double deltaX, double normalizedDelta)
        {
            if (!_readOnly)
            {
                ZoneDragged?.Invoke(this, new HistogramZoneDragEventArgs
                {
                    ZoneIndex = zoneIndex,
                    ZoneName = zoneName,
                    DeltaX = deltaX,
                    NormalizedDelta = normalizedDelta
                });
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var p = ZeroTheme.Colors;

            var rect = new RectangleF(1f, 1f, Math.Max(1f, Width - 3f), Math.Max(1f, Height - 3f));
            using (var bg = new SolidBrush(p.Surface))
            using (var border = new Pen(p.Border, 1f))
            {
                g.FillRectangle(bg, rect);
                g.DrawRectangle(border, rect.X, rect.Y, rect.Width, rect.Height);
            }

            using (var grid = new Pen(p.Divider, 1f))
            {
                for (int i = 1; i < 4; i++)
                {
                    float x = rect.Left + rect.Width * (i / 4f);
                    g.DrawLine(grid, x, rect.Top, x, rect.Bottom);
                }
            }

            if (_channelMode == HistogramChannelMode.Luminance)
            {
                DrawChannel(g, rect, _lumaChannel, Color.FromArgb(140, p.TextPrimary));
            }
            else if (_channelMode == HistogramChannelMode.Red)
            {
                DrawChannel(g, rect, _redChannel, Color.FromArgb(150, 220, 68, 55));
            }
            else if (_channelMode == HistogramChannelMode.Green)
            {
                DrawChannel(g, rect, _greenChannel, Color.FromArgb(150, 52, 168, 83));
            }
            else if (_channelMode == HistogramChannelMode.Blue)
            {
                DrawChannel(g, rect, _blueChannel, Color.FromArgb(150, 66, 133, 244));
            }
            else
            {
                DrawChannel(g, rect, _redChannel, Color.FromArgb(100, 220, 68, 55));
                DrawChannel(g, rect, _greenChannel, Color.FromArgb(100, 52, 168, 83));
                DrawChannel(g, rect, _blueChannel, Color.FromArgb(100, 66, 133, 244));
            }
        }

        private static void DrawChannel(Graphics g, RectangleF rect, int[]? bins, Color color)
        {
            if (bins == null || bins.Length < 2) return;
            int max = 1;
            for (int i = 0; i < bins.Length; i++) if (bins[i] > max) max = bins[i];

            var pts = new PointF[bins.Length + 2];
            pts[0] = new PointF(rect.Left, rect.Bottom);
            for (int i = 0; i < bins.Length; i++)
            {
                float fx = i / (float)(bins.Length - 1);
                float fy = bins[i] / (float)max;
                pts[i + 1] = new PointF(rect.Left + fx * rect.Width, rect.Bottom - fy * (rect.Height - 4f));
            }
            pts[pts.Length - 1] = new PointF(rect.Right, rect.Bottom);
            using var brush = new SolidBrush(color);
            g.FillPolygon(brush, pts);
        }
    }
}
