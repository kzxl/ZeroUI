using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using ZeroUI.Core.Media;
using ZeroUI.WinForms.Base;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Media
{
    /// <summary>
    /// Interactive Fritsch-Carlson monotone cubic tone curve editor powered by shared <see cref="CurveMath"/>.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Media")]
    [Description("Interactive tone curve editor with 256-bin LUT generation")]
    public class ZCurveEditor : ControlBase
    {
        private List<(float x, float y)> _points = new List<(float x, float y)> { (0f, 0f), (1f, 1f) };
        private float[] _lut = CurveMath.BuildLut(null);
        private float[]? _backgroundHistogram;
        private int _gridDivisions = 4;
        private bool _showDiagonal = true;
        private bool _readOnly;
        private int _draggingIndex = -1;

        public event EventHandler<string>? CurveChanged;
        public event EventHandler? EditValueChanged;

        public ZCurveEditor()
        {
            Size = new Size(240, 200);
            MinimumSize = new Size(100, 100);
            TabStop = true;
        }

        [Category("Data")]
        [DefaultValue("0,0;1,1")]
        public string CurveData
        {
            get => CurveMath.Serialize(_points);
            set
            {
                var parsed = CurveMath.Parse(value);
                _points = CurveMath.Normalize(parsed);
                _lut = CurveMath.BuildLut(_points);
                CurveChanged?.Invoke(this, CurveData);
                EditValueChanged?.Invoke(this, EventArgs.Empty);
                Invalidate();
            }
        }

        [Browsable(false)]
        public bool IsIdentity => CurveMath.IsIdentity(_points);

        [Browsable(false)]
        public float[] Lut => _lut;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public float[]? BackgroundHistogram
        {
            get => _backgroundHistogram;
            set { _backgroundHistogram = value; Invalidate(); }
        }

        [Category("Appearance")]
        [DefaultValue(4)]
        public int GridDivisions
        {
            get => _gridDivisions;
            set { _gridDivisions = Math.Max(1, Math.Min(16, value)); Invalidate(); }
        }

        [Category("Appearance")]
        [DefaultValue(true)]
        public bool ShowDiagonal
        {
            get => _showDiagonal;
            set { _showDiagonal = value; Invalidate(); }
        }

        [Category("Behavior")]
        [DefaultValue(false)]
        public bool ReadOnly
        {
            get => _readOnly;
            set => _readOnly = value;
        }

        public void ResetCurve()
        {
            _points = new List<(float x, float y)> { (0f, 0f), (1f, 1f) };
            _lut = CurveMath.BuildLut(_points);
            CurveChanged?.Invoke(this, CurveData);
            EditValueChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }

        public void SetPoints(IReadOnlyList<(float x, float y)> points)
        {
            _points = CurveMath.Normalize(points);
            _lut = CurveMath.BuildLut(_points);
            CurveChanged?.Invoke(this, CurveData);
            EditValueChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (_readOnly || e.Button != MouseButtons.Left) return;

            var norm = ToNormalized(e.Location);
            int hit = FindPointIndex(e.Location, 10f);
            if (hit >= 0)
            {
                _draggingIndex = hit;
                return;
            }

            _points.Add(norm);
            _points = CurveMath.Normalize(_points);
            _draggingIndex = _points.FindIndex(pt => Math.Abs(pt.x - norm.x) < 1e-4f && Math.Abs(pt.y - norm.y) < 1e-4f);
            RebuildAndNotify();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_draggingIndex < 0 || _draggingIndex >= _points.Count || _readOnly) return;

            var norm = ToNormalized(e.Location);
            float minX = _draggingIndex == 0 ? 0f : _points[_draggingIndex - 1].x + 0.01f;
            float maxX = _draggingIndex == _points.Count - 1 ? 1f : _points[_draggingIndex + 1].x - 0.01f;
            norm.x = Math.Max(minX, Math.Min(maxX, norm.x));
            _points[_draggingIndex] = norm;
            RebuildAndNotify();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _draggingIndex = -1;
        }

        private void RebuildAndNotify()
        {
            _lut = CurveMath.BuildLut(_points);
            CurveChanged?.Invoke(this, CurveData);
            EditValueChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }

        private int FindPointIndex(Point pt, float radius)
        {
            for (int i = 0; i < _points.Count; i++)
            {
                var px = ToScreen(_points[i]);
                float dx = pt.X - px.X;
                float dy = pt.Y - px.Y;
                if (dx * dx + dy * dy <= radius * radius) return i;
            }
            return -1;
        }

        private RectangleF PlotRect => new RectangleF(10f, 10f, Math.Max(16f, Width - 20f), Math.Max(16f, Height - 20f));

        private PointF ToScreen((float x, float y) norm)
        {
            var r = PlotRect;
            return new PointF(r.Left + norm.x * r.Width, r.Bottom - norm.y * r.Height);
        }

        private (float x, float y) ToNormalized(Point pt)
        {
            var r = PlotRect;
            float nx = Math.Max(0f, Math.Min(1f, (pt.X - r.Left) / r.Width));
            float ny = Math.Max(0f, Math.Min(1f, (r.Bottom - pt.Y) / r.Height));
            return (nx, ny);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var p = ZeroTheme.Colors;
            var r = PlotRect;

            using (var bg = new SolidBrush(p.Surface))
            using (var border = new Pen(p.Border, 1f))
            {
                g.FillRectangle(bg, r);
                g.DrawRectangle(border, r.X, r.Y, r.Width, r.Height);
            }

            if (_backgroundHistogram != null && _backgroundHistogram.Length > 1)
            {
                using var histBrush = new SolidBrush(Color.FromArgb(40, p.TextMuted));
                var poly = new PointF[_backgroundHistogram.Length + 2];
                poly[0] = new PointF(r.Left, r.Bottom);
                for (int i = 0; i < _backgroundHistogram.Length; i++)
                {
                    float fx = i / (float)(_backgroundHistogram.Length - 1);
                    float fy = Math.Max(0f, Math.Min(1f, _backgroundHistogram[i]));
                    poly[i + 1] = new PointF(r.Left + fx * r.Width, r.Bottom - fy * r.Height);
                }
                poly[poly.Length - 1] = new PointF(r.Right, r.Bottom);
                g.FillPolygon(histBrush, poly);
            }

            using (var gridPen = new Pen(p.Divider, 1f))
            {
                for (int i = 1; i < _gridDivisions; i++)
                {
                    float f = i / (float)_gridDivisions;
                    g.DrawLine(gridPen, r.Left + r.Width * f, r.Top, r.Left + r.Width * f, r.Bottom);
                    g.DrawLine(gridPen, r.Left, r.Top + r.Height * f, r.Right, r.Top + r.Height * f);
                }
            }

            if (_showDiagonal)
            {
                using var diagPen = new Pen(Color.FromArgb(110, p.TextMuted), 1f) { DashStyle = DashStyle.Dash };
                g.DrawLine(diagPen, r.Left, r.Bottom, r.Right, r.Top);
            }

            var curvePts = new PointF[CurveMath.LutSize];
            for (int k = 0; k < CurveMath.LutSize; k++)
            {
                curvePts[k] = ToScreen((k / (float)(CurveMath.LutSize - 1), _lut[k]));
            }
            using (var curvePen = new Pen(p.Primary, 2f))
            {
                g.DrawLines(curvePen, curvePts);
            }

            using (var thumbFill = new SolidBrush(p.SurfaceElevated))
            using (var thumbPen = new Pen(p.Primary, 1.75f))
            {
                for (int i = 0; i < _points.Count; i++)
                {
                    var sp = ToScreen(_points[i]);
                    g.FillEllipse(thumbFill, sp.X - 4.5f, sp.Y - 4.5f, 9f, 9f);
                    g.DrawEllipse(thumbPen, sp.X - 4.5f, sp.Y - 4.5f, 9f, 9f);
                }
            }
        }
    }
}
