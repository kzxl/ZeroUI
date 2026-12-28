using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using ZeroUI.Core.Theme;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Base
{
    /// <summary>
    /// Enterprise skinnable window with custom drawn caption bar, vector window buttons,
    /// border resize hit-testing, and local/global skin synchronization.
    /// Mirrors the capabilities of WPF <c>ZWindow</c> and <c>ZTitleBar</c>.
    /// </summary>
    [ToolboxItem(false)]
    public class ZForm : BaseForm, IZeroSkinnable
    {
        private const int WM_NCHITTEST = 0x0084;
        private const int HTCLIENT = 1;
        private const int HTCAPTION = 2;
        private const int HTLEFT = 10;
        private const int HTRIGHT = 11;
        private const int HTTOP = 12;
        private const int HTTOPLEFT = 13;
        private const int HTTOPRIGHT = 14;
        private const int HTBOTTOM = 15;
        private const int HTBOTTOMLEFT = 16;
        private const int HTBOTTOMRIGHT = 17;
        private const int ResizeGripSize = 6;
        private const int CaptionButtonWidth = 44;

        protected enum CaptionButtonKind
        {
            None,
            Minimize,
            Maximize,
            Close
        }

        private bool _enableCustomChrome = true;
        private int _titleBarHeight = 36;
        private string _subtitle = string.Empty;
        private bool _showIconInTitleBar = true;
        private bool _showMinimizeButton = true;
        private bool _showMaximizeButton = true;
        private bool _showCloseButton = true;
        private Control? _titleBarContent;
        private bool _useDefaultSkin = true;
        private ZeroSkin? _customSkin;
        private ZeroThemePalette? _localPalette;
        private CaptionButtonKind _hoveredButton = CaptionButtonKind.None;
        private CaptionButtonKind _pressedButton = CaptionButtonKind.None;

        public ZForm()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw, true);

            ApplyChromeMode();
            ApplyThemeColors();
        }

        #region IZeroSkinnable

        [Category("Appearance")]
        [DefaultValue(true)]
        [Description("Uses the global ZeroSkinManager theme when true, or CustomSkin when false.")]
        public bool UseDefaultSkin
        {
            get => _useDefaultSkin;
            set
            {
                if (_useDefaultSkin != value)
                {
                    _useDefaultSkin = value;
                    _localPalette = null;
                    ApplyThemeColors();
                }
            }
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public ZeroSkin? CustomSkin
        {
            get => _customSkin;
            set
            {
                if (_customSkin != value)
                {
                    _customSkin = value;
                    _localPalette = null;
                    if (!_useDefaultSkin)
                    {
                        ApplyThemeColors();
                    }
                }
            }
        }

        [Browsable(false)]
        public ZeroSkin EffectiveSkin => ZeroSkinManager.ResolveSkin(this);

        protected ZeroThemePalette ActivePalette
        {
            get
            {
                if (_useDefaultSkin) return ZeroTheme.Palette;
                if (_localPalette == null)
                    _localPalette = ZeroTheme.CreatePaletteFromSkin(EffectiveSkin);
                return _localPalette;
            }
        }

        public virtual void ApplySkin(ZeroSkin skin)
        {
            if (skin == null) throw new ArgumentNullException(nameof(skin));
            _customSkin = skin;
            _useDefaultSkin = false;
            _localPalette = ZeroTheme.CreatePaletteFromSkin(skin);
            ApplyThemeColors();
        }

        #endregion

        #region Custom Chrome Properties

        [Category("Appearance")]
        [DefaultValue(true)]
        [Description("Enables custom borderless title bar and crisp 1px outer border.")]
        public bool EnableCustomChrome
        {
            get => _enableCustomChrome;
            set
            {
                if (_enableCustomChrome != value)
                {
                    _enableCustomChrome = value;
                    ApplyChromeMode();
                    Invalidate();
                }
            }
        }

        [Category("Appearance")]
        [DefaultValue(36)]
        [Description("Height of the custom title bar in pixels.")]
        public int TitleBarHeight
        {
            get => _titleBarHeight;
            set
            {
                int clamped = Math.Max(26, Math.Min(72, value));
                if (_titleBarHeight != clamped)
                {
                    _titleBarHeight = clamped;
                    UpdateChromePadding();
                    LayoutTitleBarContent();
                    Invalidate();
                }
            }
        }

        [Category("Appearance")]
        [DefaultValue("")]
        [Description("Optional secondary caption text rendered beside the window title.")]
        public string Subtitle
        {
            get => _subtitle;
            set
            {
                string next = value ?? string.Empty;
                if (!string.Equals(_subtitle, next, StringComparison.Ordinal))
                {
                    _subtitle = next;
                    InvalidateTitleBar();
                }
            }
        }

        [Category("Appearance")]
        [DefaultValue(true)]
        public bool ShowIconInTitleBar
        {
            get => _showIconInTitleBar;
            set { _showIconInTitleBar = value; InvalidateTitleBar(); }
        }

        [Category("Appearance")]
        [DefaultValue(true)]
        public bool ShowMinimizeButton
        {
            get => _showMinimizeButton;
            set { _showMinimizeButton = value; MinimizeBox = value; LayoutTitleBarContent(); InvalidateTitleBar(); }
        }

        [Category("Appearance")]
        [DefaultValue(true)]
        public bool ShowMaximizeButton
        {
            get => _showMaximizeButton;
            set { _showMaximizeButton = value; MaximizeBox = value; LayoutTitleBarContent(); InvalidateTitleBar(); }
        }

        [Category("Appearance")]
        [DefaultValue(true)]
        public bool ShowCloseButton
        {
            get => _showCloseButton;
            set { _showCloseButton = value; ControlBox = value; LayoutTitleBarContent(); InvalidateTitleBar(); }
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Control? TitleBarContent
        {
            get => _titleBarContent;
            set
            {
                if (_titleBarContent == value) return;
                if (_titleBarContent != null && Controls.Contains(_titleBarContent))
                {
                    Controls.Remove(_titleBarContent);
                }
                _titleBarContent = value;
                if (_titleBarContent != null)
                {
                    Controls.Add(_titleBarContent);
                    _titleBarContent.BringToFront();
                    LayoutTitleBarContent();
                }
                InvalidateTitleBar();
            }
        }

        #endregion

        #region Chrome Layout & Hit Testing

        private void ApplyChromeMode()
        {
            if (IsDisposed) return;
            FormBorderStyle = _enableCustomChrome ? FormBorderStyle.None : FormBorderStyle.Sizable;
            UpdateChromePadding();
            LayoutTitleBarContent();
        }

        private void UpdateChromePadding()
        {
            if (IsDisposed) return;
            if (_enableCustomChrome)
            {
                int b = WindowState == FormWindowState.Maximized ? 0 : 1;
                Padding = new Padding(b, _titleBarHeight + b, b, b);
            }
            else
            {
                Padding = Padding.Empty;
            }
        }

        private int GetCaptionButtonsTotalWidth()
        {
            int count = 0;
            if (_showMinimizeButton) count++;
            if (_showMaximizeButton) count++;
            if (_showCloseButton) count++;
            return count * CaptionButtonWidth;
        }

        private Rectangle GetCaptionButtonRect(CaptionButtonKind kind)
        {
            if (!_enableCustomChrome || kind == CaptionButtonKind.None) return Rectangle.Empty;

            int b = WindowState == FormWindowState.Maximized ? 0 : 1;
            int right = Width - b;
            int h = Math.Max(1, _titleBarHeight);

            if (_showCloseButton)
            {
                right -= CaptionButtonWidth;
                if (kind == CaptionButtonKind.Close) return new Rectangle(right, b, CaptionButtonWidth, h);
            }
            if (_showMaximizeButton)
            {
                right -= CaptionButtonWidth;
                if (kind == CaptionButtonKind.Maximize) return new Rectangle(right, b, CaptionButtonWidth, h);
            }
            if (_showMinimizeButton)
            {
                right -= CaptionButtonWidth;
                if (kind == CaptionButtonKind.Minimize) return new Rectangle(right, b, CaptionButtonWidth, h);
            }
            return Rectangle.Empty;
        }

        private CaptionButtonKind HitTestCaptionButton(Point clientPt)
        {
            if (!_enableCustomChrome) return CaptionButtonKind.None;
            if (GetCaptionButtonRect(CaptionButtonKind.Close).Contains(clientPt)) return CaptionButtonKind.Close;
            if (GetCaptionButtonRect(CaptionButtonKind.Maximize).Contains(clientPt)) return CaptionButtonKind.Maximize;
            if (GetCaptionButtonRect(CaptionButtonKind.Minimize).Contains(clientPt)) return CaptionButtonKind.Minimize;
            return CaptionButtonKind.None;
        }

        private void LayoutTitleBarContent()
        {
            if (IsDisposed || _titleBarContent == null || _titleBarContent.IsDisposed) return;
            _titleBarContent.Visible = _enableCustomChrome;
            if (!_enableCustomChrome) return;

            int b = WindowState == FormWindowState.Maximized ? 0 : 1;
            int buttonsW = GetCaptionButtonsTotalWidth();
            int availRight = Width - b - buttonsW - 8;
            int desiredW = Math.Max(40, Math.Min(_titleBarContent.Width, Math.Max(40, availRight - 180)));
            int h = Math.Max(16, _titleBarHeight - 6);
            _titleBarContent.Bounds = new Rectangle(Math.Max(12, availRight - desiredW), b + (_titleBarHeight - h) / 2, desiredW, h);
        }

        private void InvalidateTitleBar()
        {
            if (IsDisposed || !_enableCustomChrome) return;
            Invalidate(new Rectangle(0, 0, Width, _titleBarHeight + 2));
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (IsDisposed) return;
            if (_enableCustomChrome)
            {
                UpdateChromePadding();
                LayoutTitleBarContent();
            }
            Invalidate();
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            InvalidateTitleBar();
        }

        protected override void ApplyThemeColors()
        {
            if (IsDisposed) return;
            var palette = ActivePalette;
            BackColor = palette.Surface;
            ForeColor = palette.TextPrimary;
            Invalidate(true);
        }

        protected override void WndProc(ref Message m)
        {
            if (_enableCustomChrome && m.Msg == WM_NCHITTEST && WindowState != FormWindowState.Maximized)
            {
                int lParam = m.LParam.ToInt32();
                int screenX = (short)(lParam & 0xFFFF);
                int screenY = (short)((lParam >> 16) & 0xFFFF);
                Point pt = PointToClient(new Point(screenX, screenY));

                bool left = pt.X < ResizeGripSize;
                bool right = pt.X >= Width - ResizeGripSize;
                bool top = pt.Y < ResizeGripSize;
                bool bottom = pt.Y >= Height - ResizeGripSize;

                if (top && left) { m.Result = (IntPtr)HTTOPLEFT; return; }
                if (top && right) { m.Result = (IntPtr)HTTOPRIGHT; return; }
                if (bottom && left) { m.Result = (IntPtr)HTBOTTOMLEFT; return; }
                if (bottom && right) { m.Result = (IntPtr)HTBOTTOMRIGHT; return; }
                if (left) { m.Result = (IntPtr)HTLEFT; return; }
                if (right) { m.Result = (IntPtr)HTRIGHT; return; }
                if (top) { m.Result = (IntPtr)HTTOP; return; }
                if (bottom) { m.Result = (IntPtr)HTBOTTOM; return; }

                if (pt.Y >= 0 && pt.Y < _titleBarHeight && HitTestCaptionButton(pt) == CaptionButtonKind.None)
                {
                    if (_titleBarContent == null || !_titleBarContent.Bounds.Contains(pt))
                    {
                        m.Result = (IntPtr)HTCAPTION;
                        return;
                    }
                }

                m.Result = (IntPtr)HTCLIENT;
                return;
            }

            if (_enableCustomChrome && m.Msg == WM_NCHITTEST && WindowState == FormWindowState.Maximized)
            {
                int lParam = m.LParam.ToInt32();
                Point pt = PointToClient(new Point((short)(lParam & 0xFFFF), (short)((lParam >> 16) & 0xFFFF)));
                if (pt.Y >= 0 && pt.Y < _titleBarHeight && HitTestCaptionButton(pt) == CaptionButtonKind.None)
                {
                    if (_titleBarContent == null || !_titleBarContent.Bounds.Contains(pt))
                    {
                        m.Result = (IntPtr)HTCAPTION;
                        return;
                    }
                }
            }

            base.WndProc(ref m);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!_enableCustomChrome) return;
            var hit = HitTestCaptionButton(e.Location);
            if (hit != _hoveredButton)
            {
                _hoveredButton = hit;
                InvalidateTitleBar();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoveredButton != CaptionButtonKind.None)
            {
                _hoveredButton = CaptionButtonKind.None;
                InvalidateTitleBar();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!_enableCustomChrome || e.Button != MouseButtons.Left) return;
            _pressedButton = HitTestCaptionButton(e.Location);
            if (_pressedButton != CaptionButtonKind.None)
            {
                InvalidateTitleBar();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (!_enableCustomChrome || e.Button != MouseButtons.Left) return;
            var hit = HitTestCaptionButton(e.Location);
            var pressed = _pressedButton;
            _pressedButton = CaptionButtonKind.None;
            if (pressed != CaptionButtonKind.None && hit == pressed)
            {
                ExecuteCaptionButton(pressed);
            }
            InvalidateTitleBar();
        }

        protected virtual void ExecuteCaptionButton(CaptionButtonKind kind)
        {
            if (IsDisposed) return;
            switch (kind)
            {
                case CaptionButtonKind.Minimize:
                    WindowState = FormWindowState.Minimized;
                    break;
                case CaptionButtonKind.Maximize:
                    WindowState = WindowState == FormWindowState.Maximized
                        ? FormWindowState.Normal
                        : FormWindowState.Maximized;
                    break;
                case CaptionButtonKind.Close:
                    Close();
                    break;
            }
        }

        public void ToggleMaximize() => ExecuteCaptionButton(CaptionButtonKind.Maximize);

        #endregion

        #region Rendering

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (!_enableCustomChrome || IsDisposed) return;

            var g = e.Graphics;
            var palette = ActivePalette;
            int b = WindowState == FormWindowState.Maximized ? 0 : 1;
            int titleW = Math.Max(0, Width - b * 2);

            // Title bar surface
            using (var barBrush = new SolidBrush(palette.SurfaceElevated))
            {
                g.FillRectangle(barBrush, b, b, titleW, _titleBarHeight);
            }

            // Bottom separator line
            using (var borderPen = new Pen(palette.Border, 1f))
            {
                g.DrawLine(borderPen, b, b + _titleBarHeight - 1, Width - b, b + _titleBarHeight - 1);
                if (b > 0)
                {
                    g.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1);
                }
            }

            // Icon + Title + Subtitle
            int textLeft = b + 12;
            if (_showIconInTitleBar && Icon != null)
            {
                int iconSize = Math.Min(18, _titleBarHeight - 10);
                int iconY = b + (_titleBarHeight - iconSize) / 2;
                g.DrawIcon(Icon, new Rectangle(textLeft, iconY, iconSize, iconSize));
                textLeft += iconSize + 8;
            }

            int buttonsW = GetCaptionButtonsTotalWidth();
            int maxTextW = Math.Max(20, Width - b - buttonsW - textLeft - 8);
            var titleRect = new Rectangle(textLeft, b, maxTextW, _titleBarHeight);
            using (var boldFont = new Font(Font.FontFamily, Font.Size, FontStyle.Bold))
            {
                TextRenderer.DrawText(
                    g,
                    Text ?? string.Empty,
                    boldFont,
                    titleRect,
                    palette.TextPrimary,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }

            if (!string.IsNullOrEmpty(_subtitle))
            {
                Size titleSize = TextRenderer.MeasureText(g, Text ?? string.Empty, Font);
                int subLeft = textLeft + titleSize.Width + 12;
                if (subLeft < Width - b - buttonsW - 40)
                {
                    var subRect = new Rectangle(subLeft, b, Width - b - buttonsW - subLeft - 8, _titleBarHeight);
                    TextRenderer.DrawText(
                        g,
                        _subtitle,
                        Font,
                        subRect,
                        palette.TextSecondary,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }
            }

            // Vector caption buttons
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (_showMinimizeButton) DrawCaptionButton(g, CaptionButtonKind.Minimize, palette);
            if (_showMaximizeButton) DrawCaptionButton(g, CaptionButtonKind.Maximize, palette);
            if (_showCloseButton) DrawCaptionButton(g, CaptionButtonKind.Close, palette);
        }

        private void DrawCaptionButton(Graphics g, CaptionButtonKind kind, ZeroThemePalette palette)
        {
            Rectangle rect = GetCaptionButtonRect(kind);
            if (rect.IsEmpty) return;

            bool isHovered = _hoveredButton == kind;
            bool isClose = kind == CaptionButtonKind.Close;
            if (isHovered)
            {
                Color hoverBg = isClose ? palette.Danger : palette.Hover;
                using (var bgBrush = new SolidBrush(hoverBg))
                {
                    g.FillRectangle(bgBrush, rect);
                }
            }

            Color glyphColor = (isHovered && isClose) ? palette.Surface : palette.TextPrimary;
            int cx = rect.X + rect.Width / 2;
            int cy = rect.Y + rect.Height / 2;
            using (var pen = new Pen(glyphColor, 1.3f))
            {
                if (kind == CaptionButtonKind.Minimize)
                {
                    g.DrawLine(pen, cx - 5, cy + 3, cx + 5, cy + 3);
                }
                else if (kind == CaptionButtonKind.Maximize)
                {
                    if (WindowState == FormWindowState.Maximized)
                    {
                        g.DrawRectangle(pen, cx - 3, cy - 5, 7, 7);
                        g.DrawRectangle(pen, cx - 5, cy - 2, 7, 7);
                    }
                    else
                    {
                        g.DrawRectangle(pen, cx - 5, cy - 5, 10, 10);
                    }
                }
                else if (kind == CaptionButtonKind.Close)
                {
                    g.DrawLine(pen, cx - 4, cy - 4, cx + 4, cy + 4);
                    g.DrawLine(pen, cx + 4, cy - 4, cx - 4, cy + 4);
                }
            }
        }

        #endregion

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _localPalette = null;
            }
            base.Dispose(disposing);
        }
    }
}
