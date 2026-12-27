using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using ZeroUI.WinForms.Base;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Media
{
    public enum MaskGizmoType
    {
        Linear,
        Radial
    }

    /// <summary>
    /// Interactive linear/radial mask feathering gizmo overlay for WinForms matching WPF <c>ZMaskGizmoOverlay</c>.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Media")]
    [Description("Linear or radial gradient mask gizmo overlay")]
    public class ZMaskGizmoOverlay : ControlBase
    {
        private MaskGizmoType _gizmoType = MaskGizmoType.Radial;
        private PointF _centerPoint = new PointF(0.5f, 0.5f);
        private PointF _endPoint = new PointF(0.5f, 0.8f);
        private double _radiusX = 0.25;
        private double _radiusY = 0.25;
        private double _feather = 0.4;
        private bool _readOnly;
        private bool _isDragging;

        public event EventHandler? GizmoChanged;
        public event EventHandler? EditValueChanged;

        public ZMaskGizmoOverlay()
        {
            Size = new Size(280, 200);
            MinimumSize = new Size(80, 60);
        }

        [Category("Appearance")]
        [DefaultValue(MaskGizmoType.Radial)]
        public MaskGizmoType GizmoType { get => _gizmoType; set { _gizmoType = value; RaiseChanged(); } }

        [Category("Layout")]
        public PointF CenterPoint { get => _centerPoint; set { _centerPoint = value; RaiseChanged(); } }

        [Category("Layout")]
        public PointF EndPoint { get => _endPoint; set { _endPoint = value; RaiseChanged(); } }

        [Category("Layout")]
        [DefaultValue(0.25d)]
        public double RadiusX { get => _radiusX; set { _radiusX = Math.Max(0.02, Math.Min(1.0, value)); RaiseChanged(); } }

        [Category("Layout")]
        [DefaultValue(0.25d)]
        public double RadiusY { get => _radiusY; set { _radiusY = Math.Max(0.02, Math.Min(1.0, value)); RaiseChanged(); } }

        [Category("Appearance")]
        [DefaultValue(0.4d)]
        public double Feather { get => _feather; set { _feather = Math.Max(0.0, Math.Min(1.0, value)); RaiseChanged(); } }

        [Category("Behavior")]
        [DefaultValue(false)]
        public bool ReadOnly { get => _readOnly; set => _readOnly = value; }

        private void RaiseChanged()
        {
            GizmoChanged?.Invoke(this, EventArgs.Empty);
            EditValueChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (_readOnly || e.Button != MouseButtons.Left || Width <= 0 || Height <= 0) return;
            _isDragging = true;
            CenterPoint = new PointF(e.X / (float)Width, e.Y / (float)Height);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!_isDragging || _readOnly || Width <= 0 || Height <= 0) return;
            CenterPoint = new PointF(
                Math.Max(0f, Math.Min(1f, e.X / (float)Width)),
                Math.Max(0f, Math.Min(1f, e.Y / (float)Height)));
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

            float cx = _centerPoint.X * Width;
            float cy = _centerPoint.Y * Height;

            using var solidPen = new Pen(p.Primary, 1.5f);
            using var dashPen = new Pen(Color.FromArgb(160, p.Primary), 1f) { DashStyle = DashStyle.Dash };
            using var pinFill = new SolidBrush(p.Primary);

            if (_gizmoType == MaskGizmoType.Radial)
            {
                float rx = (float)(_radiusX * Width);
                float ry = (float)(_radiusY * Height);
                float frx = rx * (float)(1.0 + _feather * 0.5);
                float fry = ry * (float)(1.0 + _feather * 0.5);
                g.DrawEllipse(solidPen, cx - rx, cy - ry, rx * 2f, ry * 2f);
                g.DrawEllipse(dashPen, cx - frx, cy - fry, frx * 2f, fry * 2f);
            }
            else
            {
                float ex = _endPoint.X * Width;
                float ey = _endPoint.Y * Height;
                g.DrawLine(solidPen, cx, cy, ex, ey);
                g.FillEllipse(pinFill, ex - 4f, ey - 4f, 8f, 8f);
            }

            g.FillEllipse(pinFill, cx - 5f, cy - 5f, 10f, 10f);
        }
    }
}
