using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Data
{
    /// <summary>
    /// Split master-detail container with draggable themed divider, min-size clamping,
    /// and horizontal/vertical orientation switching.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Data")]
    [Description("Themed split master-detail layout container with draggable splitter")]
    public class ZMasterDetail : Control
    {
        private Control? _masterControl;
        private Control? _detailControl;
        private Orientation _orientation = Orientation.Vertical;
        private int _splitterPosition = 260;
        private int _splitterWidth = 6;
        private int _minMasterSize = 100;
        private int _minDetailSize = 100;
        private bool _dragging;
        private readonly EventHandler _themeHandler;

        public event EventHandler? MasterSelectionChanged;

        public ZMasterDetail()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw, true);
            Size = new Size(720, 420);
            _themeHandler = (s, e) => { if (!IsDisposed) Invalidate(); };
            ZeroTheme.ThemeChanged += _themeHandler;
        }

        [Browsable(false)]
        public Control? MasterControl
        {
            get => _masterControl;
            set
            {
                if (_masterControl == value) return;
                if (_masterControl != null && Controls.Contains(_masterControl))
                    Controls.Remove(_masterControl);
                _masterControl = value;
                if (_masterControl != null) Controls.Add(_masterControl);
                UpdateLayoutBounds();
            }
        }

        [Browsable(false)]
        public Control? DetailControl
        {
            get => _detailControl;
            set
            {
                if (_detailControl == value) return;
                if (_detailControl != null && Controls.Contains(_detailControl))
                    Controls.Remove(_detailControl);
                _detailControl = value;
                if (_detailControl != null) Controls.Add(_detailControl);
                UpdateLayoutBounds();
            }
        }

        [DefaultValue(Orientation.Vertical)]
        public Orientation Orientation
        {
            get => _orientation;
            set { _orientation = value; UpdateLayoutBounds(); Invalidate(); }
        }

        [DefaultValue(260)]
        public int SplitterPosition
        {
            get => _splitterPosition;
            set
            {
                _splitterPosition = ClampSplitter(value);
                UpdateLayoutBounds();
                Invalidate();
            }
        }

        [DefaultValue(6)]
        public int SplitterWidth
        {
            get => _splitterWidth;
            set { _splitterWidth = Math.Max(3, Math.Min(16, value)); UpdateLayoutBounds(); Invalidate(); }
        }

        [DefaultValue(100)]
        public int MinMasterSize
        {
            get => _minMasterSize;
            set { _minMasterSize = Math.Max(40, value); _splitterPosition = ClampSplitter(_splitterPosition); UpdateLayoutBounds(); }
        }

        [DefaultValue(100)]
        public int MinDetailSize
        {
            get => _minDetailSize;
            set { _minDetailSize = Math.Max(40, value); _splitterPosition = ClampSplitter(_splitterPosition); UpdateLayoutBounds(); }
        }

        protected virtual void OnMasterSelectionChanged(EventArgs e) => MasterSelectionChanged?.Invoke(this, e);
        public void RaiseMasterSelectionChanged() => OnMasterSelectionChanged(EventArgs.Empty);

        private int ClampSplitter(int pos)
        {
            int total = _orientation == Orientation.Vertical ? Width : Height;
            int max = Math.Max(_minMasterSize, total - _splitterWidth - _minDetailSize);
            if (total <= _minMasterSize + _minDetailSize + _splitterWidth) return Math.Max(0, pos);
            return Math.Max(_minMasterSize, Math.Min(max, pos));
        }

        private Rectangle GetSplitterRect()
        {
            int pos = ClampSplitter(_splitterPosition);
            return _orientation == Orientation.Vertical
                ? new Rectangle(pos, 0, _splitterWidth, Height)
                : new Rectangle(0, pos, Width, _splitterWidth);
        }

        private void UpdateLayoutBounds()
        {
            if (IsDisposed) return;
            int pos = ClampSplitter(_splitterPosition);
            if (_orientation == Orientation.Vertical)
            {
                if (_masterControl != null && !_masterControl.IsDisposed)
                    _masterControl.Bounds = new Rectangle(0, 0, Math.Max(0, pos), Math.Max(0, Height));
                int detailLeft = pos + _splitterWidth;
                if (_detailControl != null && !_detailControl.IsDisposed)
                    _detailControl.Bounds = new Rectangle(detailLeft, 0, Math.Max(0, Width - detailLeft), Math.Max(0, Height));
            }
            else
            {
                if (_masterControl != null && !_masterControl.IsDisposed)
                    _masterControl.Bounds = new Rectangle(0, 0, Math.Max(0, Width), Math.Max(0, pos));
                int detailTop = pos + _splitterWidth;
                if (_detailControl != null && !_detailControl.IsDisposed)
                    _detailControl.Bounds = new Rectangle(0, detailTop, Math.Max(0, Width), Math.Max(0, Height - detailTop));
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateLayoutBounds();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && GetSplitterRect().Contains(e.Location))
            {
                _dragging = true;
                Capture = true;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging)
            {
                int target = _orientation == Orientation.Vertical ? e.X : e.Y;
                _splitterPosition = ClampSplitter(target);
                UpdateLayoutBounds();
                Invalidate();
            }
            else
            {
                bool over = GetSplitterRect().Contains(e.Location);
                Cursor = over
                    ? (_orientation == Orientation.Vertical ? Cursors.VSplit : Cursors.HSplit)
                    : Cursors.Default;
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_dragging)
            {
                _dragging = false;
                Capture = false;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (IsDisposed) return;
            var p = ZeroTheme.Palette;
            var sr = GetSplitterRect();
            using (var bg = new SolidBrush(p.Surface))
            using (var bar = new SolidBrush(p.Border))
            {
                e.Graphics.FillRectangle(bg, ClientRectangle);
                e.Graphics.FillRectangle(bar, sr);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ZeroTheme.ThemeChanged -= _themeHandler;
            }
            base.Dispose(disposing);
        }
    }
}
