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
    /// Calibrated optical measurement ruler displaying distance or angle with configurable scale factor (WinForms).
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Media")]
    [Description("Calibrated distance and angle measurement caliper overlay")]
    public class ZMeasurementRuler : ControlBase
    {
        private double _calibrationFactor = 1.0;
        private MeasurementUnit _unit = MeasurementUnit.Pixel;
        private MeasurementMode _mode = MeasurementMode.LinearDistance;
        private PointF _startPoint = new PointF(20f, 40f);
        private PointF _endPoint = new PointF(140f, 40f);
        private double _measuredValue;
        private string _formattedResult = "120.00 px";
        private bool _isDragging;

        public event EventHandler<double>? MeasurementChanged;

        public ZMeasurementRuler()
        {
            Size = new Size(280, 120);
            MinimumSize = new Size(80, 40);
            Recalculate();
        }

        [Category("Measurement")]
        [DefaultValue(1.0d)]
        public double CalibrationFactor { get => _calibrationFactor; set { _calibrationFactor = Math.Max(0.0001, value); Recalculate(); } }

        [Category("Measurement")]
        [DefaultValue(MeasurementUnit.Pixel)]
        public MeasurementUnit Unit { get => _unit; set { _unit = value; Recalculate(); } }

        [Category("Measurement")]
        [DefaultValue(MeasurementMode.LinearDistance)]
        public MeasurementMode Mode { get => _mode; set { _mode = value; Recalculate(); } }

        [Browsable(false)]
        public double MeasuredValue => _measuredValue;

        [Browsable(false)]
        public string FormattedResult => _formattedResult;

        public void SetEndpoints(PointF start, PointF end)
        {
            _startPoint = start;
            _endPoint = end;
            Recalculate();
        }

        private void Recalculate()
        {
            double dx = _endPoint.X - _startPoint.X;
            double dy = _endPoint.Y - _startPoint.Y;
            if (_mode == MeasurementMode.ThreePointAngle)
            {
                _measuredValue = Math.Atan2(dy, dx) * (180.0 / Math.PI);
                _formattedResult = $"{_measuredValue:F2}°";
            }
            else
            {
                double distPx = Math.Sqrt(dx * dx + dy * dy);
                _measuredValue = distPx * _calibrationFactor;
                string suffix = _unit == MeasurementUnit.Millimeter ? "mm"
                    : (_unit == MeasurementUnit.Centimeter ? "cm"
                    : (_unit == MeasurementUnit.Inch ? "in"
                    : (_unit == MeasurementUnit.Micrometer ? "um" : "px")));
                _formattedResult = $"{_measuredValue:F2} {suffix}";
            }
            MeasurementChanged?.Invoke(this, _measuredValue);
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            _isDragging = true;
            _startPoint = e.Location;
            _endPoint = e.Location;
            Recalculate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!_isDragging) return;
            _endPoint = e.Location;
            Recalculate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _isDragging = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var p = ZeroTheme.Colors;

            using (var bg = new SolidBrush(p.Surface))
            using (var border = new Pen(p.Border, 1f))
            {
                g.FillRectangle(bg, 0, 0, Width - 1, Height - 1);
                g.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
            }

            using (var linePen = new Pen(p.Primary, 2f))
            using (var dotBrush = new SolidBrush(p.Primary))
            {
                g.DrawLine(linePen, _startPoint, _endPoint);
                g.FillEllipse(dotBrush, _startPoint.X - 4f, _startPoint.Y - 4f, 8f, 8f);
                g.FillEllipse(dotBrush, _endPoint.X - 4f, _endPoint.Y - 4f, 8f, 8f);
            }

            var mid = new PointF((_startPoint.X + _endPoint.X) * 0.5f, (_startPoint.Y + _endPoint.Y) * 0.5f);
            var font = ZeroFontCache.Get("Consolas", 8.5f, FontStyle.Bold);
            var sz = TextRenderer.MeasureText(_formattedResult, font);
            var badge = new Rectangle((int)mid.X - sz.Width / 2 - 4, Math.Max(4, (int)mid.Y - sz.Height - 6), sz.Width + 8, sz.Height + 2);
            using (var bBg = new SolidBrush(p.SurfaceElevated))
            using (var bPen = new Pen(p.Primary, 1f))
            {
                g.FillRectangle(bBg, badge);
                g.DrawRectangle(bPen, badge);
            }
            TextRenderer.DrawText(g, _formattedResult, font, badge, p.TextPrimary, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }
}
