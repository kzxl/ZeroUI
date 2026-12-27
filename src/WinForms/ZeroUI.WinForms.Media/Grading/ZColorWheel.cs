using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using ZeroUI.WinForms.Base;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Media
{
    /// <summary>
    /// Interactive HSV color grading wheel for WinForms matching WPF <c>ZColorWheel</c>.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Media")]
    [Description("Interactive HSV hue/saturation color grading wheel")]
    public class ZColorWheel : ControlBase
    {
        private float _hue;
        private float _saturation;
        private float _value = 1f;
        private float _thumbSize = 14f;
        private bool _showCrosshair = true;
        private bool _readOnly;
        private bool _isDragging;

        public event EventHandler<(float hue, float sat)>? ColorChanged;
        public event EventHandler<Color>? SelectedColorChanged;
        public event EventHandler? EditValueChanged;

        public ZColorWheel()
        {
            Size = new Size(180, 180);
            MinimumSize = new Size(64, 64);
            TabStop = true;
        }

        [Category("Color")]
        [DefaultValue(0f)]
        public float Hue
        {
            get => _hue;
            set
            {
                float norm = ((value % 360f) + 360f) % 360f;
                if (Math.Abs(_hue - norm) < 0.01f) return;
                _hue = norm;
                RaiseChanged();
            }
        }

        [Category("Color")]
        [DefaultValue(0f)]
        public float Saturation
        {
            get => _saturation;
            set
            {
                float clamped = Math.Max(0f, Math.Min(1f, value));
                if (Math.Abs(_saturation - clamped) < 0.001f) return;
                _saturation = clamped;
                RaiseChanged();
            }
        }

        [Category("Color")]
        [DefaultValue(1f)]
        public float Value
        {
            get => _value;
            set
            {
                float clamped = Math.Max(0f, Math.Min(1f, value));
                if (Math.Abs(_value - clamped) < 0.001f) return;
                _value = clamped;
                RaiseChanged();
            }
        }

        [Category("Appearance")]
        [DefaultValue(14f)]
        public float ThumbSize
        {
            get => _thumbSize;
            set { _thumbSize = Math.Max(6f, value); Invalidate(); }
        }

        [Category("Appearance")]
        [DefaultValue(true)]
        public bool ShowCrosshair
        {
            get => _showCrosshair;
            set { _showCrosshair = value; Invalidate(); }
        }

        [Category("Behavior")]
        [DefaultValue(false)]
        public bool ReadOnly
        {
            get => _readOnly;
            set => _readOnly = value;
        }

        [Browsable(false)]
        public Color SelectedColor => HsvToColor(_hue, _saturation, _value);

        public void SetHueSaturation(float hue, float saturation)
        {
            _hue = ((hue % 360f) + 360f) % 360f;
            _saturation = Math.Max(0f, Math.Min(1f, saturation));
            RaiseChanged();
        }

        private void RaiseChanged()
        {
            ColorChanged?.Invoke(this, (_hue, _saturation));
            SelectedColorChanged?.Invoke(this, SelectedColor);
            EditValueChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (_readOnly || e.Button != MouseButtons.Left) return;
            _isDragging = true;
            UpdateFromPoint(e.Location);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_isDragging && !_readOnly)
            {
                UpdateFromPoint(e.Location);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _isDragging = false;
        }

        private void UpdateFromPoint(Point pt)
        {
            float cx = Width / 2f;
            float cy = Height / 2f;
            float radius = Math.Max(8f, Math.Min(cx, cy) - _thumbSize * 0.7f);
            float dx = pt.X - cx;
            float dy = pt.Y - cy;
            float dist = (float)Math.Sqrt(dx * dx + dy * dy);
            float angle = (float)(Math.Atan2(dy, dx) * 180.0 / Math.PI);
            if (angle < 0f) angle += 360f;
            SetHueSaturation(angle, Math.Min(1f, dist / radius));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var p = ZeroTheme.Colors;

            float cx = Width / 2f;
            float cy = Height / 2f;
            float radius = Math.Max(8f, Math.Min(cx, cy) - _thumbSize * 0.7f);
            var wheelRect = new RectangleF(cx - radius, cy - radius, radius * 2f, radius * 2f);

            const int segments = 36;
            using (var gp = new GraphicsPath())
            {
                gp.AddEllipse(wheelRect);
                using var pgb = new PathGradientBrush(gp)
                {
                    CenterPoint = new PointF(cx, cy),
                    CenterColor = HsvToColor(0f, 0f, _value)
                };
                var surround = new Color[segments];
                var pts = new PointF[segments];
                for (int i = 0; i < segments; i++)
                {
                    float deg = i * (360f / segments);
                    double rad = deg * Math.PI / 180.0;
                    pts[i] = new PointF(cx + (float)Math.Cos(rad) * radius, cy + (float)Math.Sin(rad) * radius);
                    surround[i] = HsvToColor(deg, 1f, _value);
                }
                using var ringPath = new GraphicsPath();
                ringPath.AddPolygon(pts);
                using var ringBrush = new PathGradientBrush(ringPath)
                {
                    CenterPoint = new PointF(cx, cy),
                    CenterColor = HsvToColor(0f, 0f, _value),
                    SurroundColors = surround
                };
                g.SetClip(gp);
                g.FillEllipse(ringBrush, wheelRect);
                g.ResetClip();
            }

            using (var ringPen = new Pen(p.Border, 1.5f))
            {
                g.DrawEllipse(ringPen, wheelRect);
            }

            if (_showCrosshair)
            {
                using var crossPen = new Pen(Color.FromArgb(110, p.TextPrimary), 1f);
                g.DrawLine(crossPen, cx - 8f, cy, cx + 8f, cy);
                g.DrawLine(crossPen, cx, cy - 8f, cx, cy + 8f);
            }

            double tRad = _hue * Math.PI / 180.0;
            float tx = cx + (float)Math.Cos(tRad) * (_saturation * radius);
            float ty = cy + (float)Math.Sin(tRad) * (_saturation * radius);
            float half = _thumbSize / 2f;
            using (var fill = new SolidBrush(SelectedColor))
            using (var stroke = new Pen(p.TextPrimary, 2f))
            {
                g.FillEllipse(fill, tx - half, ty - half, _thumbSize, _thumbSize);
                g.DrawEllipse(stroke, tx - half, ty - half, _thumbSize, _thumbSize);
            }
        }

        public static Color HsvToColor(float hue, float saturation, float value)
        {
            float h = ((hue % 360f) + 360f) % 360f;
            float s = Math.Max(0f, Math.Min(1f, saturation));
            float v = Math.Max(0f, Math.Min(1f, value));
            float c = v * s;
            float x = c * (1f - Math.Abs(((h / 60f) % 2f) - 1f));
            float m = v - c;
            float r, g, b;
            if (h < 60f) { r = c; g = x; b = 0f; }
            else if (h < 120f) { r = x; g = c; b = 0f; }
            else if (h < 180f) { r = 0f; g = c; b = x; }
            else if (h < 240f) { r = 0f; g = x; b = c; }
            else if (h < 300f) { r = x; g = 0f; b = c; }
            else { r = c; g = 0f; b = x; }
            return Color.FromArgb(255, (int)Math.Round((r + m) * 255f), (int)Math.Round((g + m) * 255f), (int)Math.Round((b + m) * 255f));
        }
    }
}
