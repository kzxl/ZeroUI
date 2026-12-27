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
    /// Thumbnail minimap viewport navigator with drag-to-pan synchronization (WinForms).
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Media")]
    [Description("Thumbnail overview navigator showing current zoomed viewport region")]
    public class ZMiniMapNavigator : ControlBase
    {
        private Image? _imageSource;
        private RectangleF _viewportRect = new RectangleF(0.2f, 0.2f, 0.4f, 0.4f);
        private bool _showDimOutside = true;
        private bool _readOnly;
        private bool _isDragging;

        public event EventHandler<RectangleF>? ViewportMoved;
        public event EventHandler? EditValueChanged;

        public ZMiniMapNavigator()
        {
            Size = new Size(180, 120);
            MinimumSize = new Size(64, 48);
            Cursor = Cursors.Hand;
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Image? ImageSource { get => _imageSource; set { _imageSource = value; Invalidate(); } }

        [Category("Layout")]
        public RectangleF ViewportRect
        {
            get => _viewportRect;
            set
            {
                _viewportRect = ClampRect(value);
                ViewportMoved?.Invoke(this, _viewportRect);
                EditValueChanged?.Invoke(this, EventArgs.Empty);
                Invalidate();
            }
        }

        [Category("Appearance")]
        [DefaultValue(true)]
        public bool ShowDimOutside { get => _showDimOutside; set { _showDimOutside = value; Invalidate(); } }

        [Category("Behavior")]
        [DefaultValue(false)]
        public bool ReadOnly { get => _readOnly; set => _readOnly = value; }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (_readOnly || e.Button != MouseButtons.Left) return;
            _isDragging = true;
            MoveViewportTo(e.Location);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_isDragging && !_readOnly) MoveViewportTo(e.Location);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _isDragging = false;
        }

        private void MoveViewportTo(Point pt)
        {
            if (Width <= 0 || Height <= 0) return;
            float nx = (pt.X / (float)Width) - _viewportRect.Width / 2f;
            float ny = (pt.Y / (float)Height) - _viewportRect.Height / 2f;
            ViewportRect = new RectangleF(nx, ny, _viewportRect.Width, _viewportRect.Height);
        }

        private static RectangleF ClampRect(RectangleF r)
        {
            float w = Math.Max(0.05f, Math.Min(1f, r.Width));
            float h = Math.Max(0.05f, Math.Min(1f, r.Height));
            return new RectangleF(Math.Max(0f, Math.Min(1f - w, r.X)), Math.Max(0f, Math.Min(1f - h, r.Y)), w, h);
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

            if (_imageSource != null)
            {
                g.DrawImage(_imageSource, new Rectangle(0, 0, Width, Height));
            }

            var vp = new RectangleF(_viewportRect.X * Width, _viewportRect.Y * Height, _viewportRect.Width * Width, _viewportRect.Height * Height);
            if (_showDimOutside)
            {
                using var region = new Region(new RectangleF(0, 0, Width, Height));
                region.Exclude(vp);
                using var dim = new SolidBrush(Color.FromArgb(120, 0, 0, 0));
                g.FillRegion(dim, region);
            }

            using (var vpPen = new Pen(p.Primary, 1.5f))
            {
                g.DrawRectangle(vpPen, vp.X, vp.Y, vp.Width, vp.Height);
            }

            using (var border = new Pen(p.Border, 1f))
            {
                g.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
            }
        }
    }
}
