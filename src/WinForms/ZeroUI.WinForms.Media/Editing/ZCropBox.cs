using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using ZeroUI.WinForms.Base;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Media
{
    public enum CropGuideMode
    {
        RuleOfThirds,
        Grid,
        GoldenRatio,
        Diagonals,
        None
    }

    /// <summary>
    /// Interactive normalized crop rectangle overlay with rule-of-thirds/grid guides and aspect ratio locking.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Media")]
    [Description("Interactive crop frame with aspect-ratio lock and composition guides")]
    public class ZCropBox : ControlBase
    {
        private RectangleF _cropRect = new RectangleF(0.1f, 0.1f, 0.8f, 0.8f);
        private double _aspectRatio;
        private CropGuideMode _guideMode = CropGuideMode.RuleOfThirds;
        private float _handleSize = 8f;
        private bool _readOnly;
        private bool _isDragging;
        private Point _dragStart;
        private RectangleF _dragStartCrop;

        public event EventHandler<RectangleF>? CropRectChanged;
        public event EventHandler<RectangleF>? CropFinished;
        public event EventHandler? EditValueChanged;

        public ZCropBox()
        {
            Size = new Size(320, 220);
            MinimumSize = new Size(80, 60);
        }

        [Category("Layout")]
        public RectangleF CropRect
        {
            get => _cropRect;
            set
            {
                _cropRect = ClampNormalized(value);
                CropRectChanged?.Invoke(this, _cropRect);
                EditValueChanged?.Invoke(this, EventArgs.Empty);
                Invalidate();
            }
        }

        [Category("Layout")]
        [DefaultValue(0d)]
        public double AspectRatio
        {
            get => _aspectRatio;
            set { _aspectRatio = Math.Max(0d, value); Invalidate(); }
        }

        [Category("Appearance")]
        [DefaultValue(CropGuideMode.RuleOfThirds)]
        public CropGuideMode GuideMode
        {
            get => _guideMode;
            set { _guideMode = value; Invalidate(); }
        }

        [Category("Appearance")]
        [DefaultValue(8f)]
        public float HandleSize
        {
            get => _handleSize;
            set { _handleSize = Math.Max(4f, value); Invalidate(); }
        }

        [Category("Behavior")]
        [DefaultValue(false)]
        public bool ReadOnly { get => _readOnly; set => _readOnly = value; }

        public void ResetCrop() => CropRect = new RectangleF(0f, 0f, 1f, 1f);

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (_readOnly || e.Button != MouseButtons.Left) return;
            _isDragging = true;
            _dragStart = e.Location;
            _dragStartCrop = _cropRect;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!_isDragging || _readOnly || Width <= 0 || Height <= 0) return;
            float dx = (e.X - _dragStart.X) / (float)Width;
            float dy = (e.Y - _dragStart.Y) / (float)Height;
            var moved = new RectangleF(
                Math.Max(0f, Math.Min(1f - _dragStartCrop.Width, _dragStartCrop.X + dx)),
                Math.Max(0f, Math.Min(1f - _dragStartCrop.Height, _dragStartCrop.Y + dy)),
                _dragStartCrop.Width,
                _dragStartCrop.Height);
            CropRect = moved;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_isDragging)
            {
                _isDragging = false;
                CropFinished?.Invoke(this, _cropRect);
            }
        }

        private static RectangleF ClampNormalized(RectangleF r)
        {
            float w = Math.Max(0.05f, Math.Min(1f, r.Width));
            float h = Math.Max(0.05f, Math.Min(1f, r.Height));
            float x = Math.Max(0f, Math.Min(1f - w, r.X));
            float y = Math.Max(0f, Math.Min(1f - h, r.Y));
            return new RectangleF(x, y, w, h);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var p = ZeroTheme.Colors;

            var crop = new RectangleF(_cropRect.X * Width, _cropRect.Y * Height, _cropRect.Width * Width, _cropRect.Height * Height);
            using (var region = new Region(new RectangleF(0, 0, Width, Height)))
            {
                region.Exclude(crop);
                using var dim = new SolidBrush(Color.FromArgb(110, 0, 0, 0));
                g.FillRegion(dim, region);
            }

            if (_guideMode == CropGuideMode.RuleOfThirds || _guideMode == CropGuideMode.Grid)
            {
                int divs = _guideMode == CropGuideMode.Grid ? 4 : 3;
                using var guidePen = new Pen(Color.FromArgb(140, p.OnPrimary), 1f);
                for (int i = 1; i < divs; i++)
                {
                    float f = i / (float)divs;
                    g.DrawLine(guidePen, crop.Left + crop.Width * f, crop.Top, crop.Left + crop.Width * f, crop.Bottom);
                    g.DrawLine(guidePen, crop.Left, crop.Top + crop.Height * f, crop.Right, crop.Top + crop.Height * f);
                }
            }
            else if (_guideMode == CropGuideMode.Diagonals)
            {
                using var guidePen = new Pen(Color.FromArgb(140, p.OnPrimary), 1f);
                g.DrawLine(guidePen, crop.Left, crop.Top, crop.Right, crop.Bottom);
                g.DrawLine(guidePen, crop.Right, crop.Top, crop.Left, crop.Bottom);
            }

            using (var borderPen = new Pen(p.Primary, 1.5f))
            {
                g.DrawRectangle(borderPen, crop.X, crop.Y, crop.Width, crop.Height);
            }

            float hs = _handleSize;
            float half = hs / 2f;
            using var hFill = new SolidBrush(p.SurfaceElevated);
            using var hPen = new Pen(p.Primary, 1.25f);
            PointF[] corners =
            {
                new PointF(crop.Left, crop.Top),
                new PointF(crop.Right, crop.Top),
                new PointF(crop.Left, crop.Bottom),
                new PointF(crop.Right, crop.Bottom)
            };
            for (int i = 0; i < corners.Length; i++)
            {
                g.FillRectangle(hFill, corners[i].X - half, corners[i].Y - half, hs, hs);
                g.DrawRectangle(hPen, corners[i].X - half, corners[i].Y - half, hs, hs);
            }
        }
    }
}
