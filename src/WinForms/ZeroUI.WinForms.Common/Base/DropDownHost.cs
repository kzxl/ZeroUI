using System;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Base
{
    public enum DropDownAlignment
    {
        Below,
        Above,
        Auto
    }

    /// <summary>
    /// Lightweight non-activating drop-down popup host for ZeroUI editors.
    /// Provides screen boundary clamping, automatic DropUp/DropDown flipping,
    /// seamless focus management, and unified theme styling.
    /// </summary>
    public class DropDownHost : ToolStripDropDown
    {
        private Control? _content;
        private ToolStripControlHost? _host;
        private Control? _owner;
        private OwnerPressFilter? _pressFilter;
        private bool _dismissalPending;
        private int _dismissalTick;

        public Control? Content
        {
            get => _content;
            set
            {
                if (_content != value)
                {
                    Items.Clear();
                    _content = value;
                    if (_content != null)
                    {
                        _host = new ToolStripControlHost(_content)
                        {
                            Margin = Padding.Empty,
                            Padding = Padding.Empty,
                            AutoSize = false
                        };
                        Items.Add(_host);
                    }
                }
            }
        }

        public DropDownHost()
        {
            AutoClose = true;
            DropShadowEnabled = true;
            DoubleBuffered = true;
            Margin = Padding.Empty;
            Padding = Padding.Empty;
            TabStop = false;
        }

        /// <summary>
        /// When true, omits WS_EX_NOACTIVATE so hosted interactive inputs (e.g. memo editors) can receive keyboard focus.
        /// Default is false to preserve non-activating dropdown behavior.
        /// </summary>
        public bool AllowActivation { get; set; }

        /// <summary>
        /// True while the mouse press that dismissed this popup is still being delivered to its owner editor.
        /// The framework closes the popup before the owner receives the click, so without this guard a toggle
        /// handler would see a closed popup and immediately reopen it.
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool IsDismissedByOwnerPress { get; private set; }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                // Add WS_EX_TOOLWINDOW and optionally WS_EX_NOACTIVATE
                int exStyle = 0x00000080; // WS_EX_TOOLWINDOW
                if (!AllowActivation)
                {
                    exStyle |= 0x08000000; // WS_EX_NOACTIVATE
                }
                cp.ExStyle |= unchecked(exStyle);
                return cp;
            }
        }

        /// <summary>
        /// Displays the dropdown positioned relative to the owner editor with automatic boundary detection.
        /// Ignored while <see cref="IsDismissedByOwnerPress"/> is true, so pressing the owner again closes the popup.
        /// </summary>
        public void ShowDropDown(Control owner, int width, int height, DropDownAlignment alignment = DropDownAlignment.Auto)
        {
            if (owner == null || !owner.IsHandleCreated || _content == null || _host == null)
            {
                return;
            }

            if (IsDismissedByOwnerPress && ReferenceEquals(owner, _owner))
            {
                return;
            }

            TrackOwnerPress(owner);

            _content.Size = new Size(width, height);
            _host.Size = new Size(width, height);
            Size = new Size(width, height);

            Point screenPt = owner.PointToScreen(Point.Empty);
            Rectangle workArea = Screen.FromControl(owner).WorkingArea;

            int popupX = screenPt.X;
            int popupY = screenPt.Y + owner.Height;

            // Horizontal Clamping
            if (popupX + width > workArea.Right)
            {
                popupX = workArea.Right - width;
            }
            if (popupX < workArea.Left)
            {
                popupX = workArea.Left;
            }

            // Vertical Alignment and Auto-Flip
            if (alignment == DropDownAlignment.Above ||
                (alignment == DropDownAlignment.Auto && (popupY + height > workArea.Bottom) && (screenPt.Y - height >= workArea.Top)))
            {
                // Flip upward (DropUp mode)
                popupY = screenPt.Y - height;
            }
            else
            {
                if (popupY + height > workArea.Bottom)
                {
                    popupY = workArea.Bottom - height;
                }
            }

            Show(popupX, popupY);
        }

        /// <summary>
        /// Raised for key presses while the popup is open. The framework redirects keyboard input from the owner
        /// editor to the open popup, so list-style editors handle navigation keys here.
        /// </summary>
        public event KeyEventHandler? PopupKeyDown;

        protected override bool ProcessCmdKey(ref Message m, Keys keyData)
        {
            if (PopupKeyDown != null && m.Msg == 0x0100) // WM_KEYDOWN
            {
                var args = new KeyEventArgs(keyData);
                PopupKeyDown(this, args);
                if (args.Handled) return true;
            }
            return base.ProcessCmdKey(ref m, keyData);
        }

        protected override void OnClosed(ToolStripDropDownClosedEventArgs e)
        {
            base.OnClosed(e);
            if (_pressFilter == null) return;

            // Clicking outside reports AppClicked, or AppFocusChange when the popup held keyboard focus.
            // Either way the press itself has not been dispatched yet; the filter identifies its target.
            if (e.CloseReason == ToolStripDropDownCloseReason.AppClicked ||
                e.CloseReason == ToolStripDropDownCloseReason.AppFocusChange)
            {
                _dismissalPending = true;
                _dismissalTick = Environment.TickCount;
            }
            else
            {
                StopTrackingOwnerPress();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) StopTrackingOwnerPress();
            base.Dispose(disposing);
        }

        #region Owner Press Tracking

        private void TrackOwnerPress(Control owner)
        {
            StopTrackingOwnerPress();
            _owner = owner;
            _pressFilter = new OwnerPressFilter(this);
            Application.AddMessageFilter(_pressFilter);
        }

        private void StopTrackingOwnerPress()
        {
            if (_pressFilter != null)
            {
                Application.RemoveMessageFilter(_pressFilter);
                _pressFilter = null;
            }
            _dismissalPending = false;
            IsDismissedByOwnerPress = false;
        }

        private void OnMouseButtonMessage(IntPtr hwnd, bool isDown)
        {
            var owner = _owner;
            if (owner == null || owner.IsDisposed || !owner.IsHandleCreated)
            {
                StopTrackingOwnerPress();
                return;
            }

            if (isDown)
            {
                // Only a press generated before the popup closed can be the one that dismissed it.
                // The framework may filter the same message twice, so this must not consume any state.
                IsDismissedByOwnerPress = _dismissalPending &&
                    unchecked(GetMessageTime() - _dismissalTick) <= 0 &&
                    (hwnd == owner.Handle || IsChild(owner.Handle, hwnd));

                if (!IsDismissedByOwnerPress && !Visible) StopTrackingOwnerPress();
            }
            else if (IsDismissedByOwnerPress)
            {
                // Posted so the owner's MouseUp and Click handlers still see the guard.
                var filter = _pressFilter;
                owner.BeginInvoke((Action)(() =>
                {
                    if (ReferenceEquals(filter, _pressFilter) && !Visible) StopTrackingOwnerPress();
                }));
            }
        }

        [DllImport("user32.dll")]
        private static extern bool IsChild(IntPtr hWndParent, IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int GetMessageTime();

        private sealed class OwnerPressFilter : IMessageFilter
        {
            private readonly DropDownHost _dropDown;

            public OwnerPressFilter(DropDownHost dropDown) => _dropDown = dropDown;

            public bool PreFilterMessage(ref Message m)
            {
                switch (m.Msg)
                {
                    case 0x0201: // WM_LBUTTONDOWN
                    case 0x0204: // WM_RBUTTONDOWN
                    case 0x0207: // WM_MBUTTONDOWN
                        _dropDown.OnMouseButtonMessage(m.HWnd, isDown: true);
                        break;
                    case 0x0202: // WM_LBUTTONUP
                    case 0x0205: // WM_RBUTTONUP
                    case 0x0208: // WM_MBUTTONUP
                        _dropDown.OnMouseButtonMessage(m.HWnd, isDown: false);
                        break;
                }
                return false;
            }
        }

        #endregion

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            // Draw 1px clean theme border
            var palette = ZeroTheme.Colors;
            using (var pen = new Pen(palette.Border, 1f))
            {
                e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            }
        }
    }

}

