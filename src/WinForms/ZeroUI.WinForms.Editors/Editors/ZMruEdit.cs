using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using ZeroUI.Core.Editors;
using ZeroUI.Core.Theme;
using ZeroUI.WinForms.Base;
using ZeroUI.WinForms.Icons;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Editors
{
    /// <summary>
    /// Most-recently-used text editor with dropdown history and themed border.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Editors")]
    [Description("Text editor that remembers recent values")]
    [ToolboxBitmap(typeof(ZeroIcons), "ZeroTextEdit.bmp")]
    public class ZMruEdit : ControlBase, IZeroEditor, IComboListOwner
    {
        private const int ChevronWidth = 26;
        private const int MaxVisibleItems = 8;

        private readonly TextBox _inner = new TextBox { BorderStyle = BorderStyle.None };
        private readonly List<object> _listItems = new List<object>();
        private readonly ComboListControl _list;
        private readonly DropDownHost _dropdown;
        private bool _isHovered;
        private readonly List<string> _history = new List<string>();
        private int _maxHistory = 12;
        private string _placeholder = string.Empty;
        private bool _hasError;
        private string? _errorText;

        public event EventHandler? EditValueChanged;

        public ZMruEdit()
        {
            Height = 28;
            _list = new ComboListControl(this) { ItemHeight = 28 };
            _dropdown = new DropDownHost { Content = _list };
            _dropdown.PopupKeyDown += OnPopupKeyDown;
            _dropdown.Opened += (s, e) => Invalidate();
            _dropdown.Closed += (s, e) => Invalidate();
            _inner.TextChanged += (s, e) =>
            {
                IsModified = true;
                EditValueChanged?.Invoke(this, EventArgs.Empty);
            };
            _inner.Leave += (s, e) => RememberCurrent();
            _inner.GotFocus += (s, e) => Invalidate();
            _inner.LostFocus += (s, e) => Invalidate();
            _inner.KeyDown += OnInnerKeyDown;
            Controls.Add(_inner);
            ApplyTheme(EffectiveSkin);
        }

        [DefaultValue(12)]
        public int MaxHistory
        {
            get => _maxHistory;
            set => _maxHistory = Math.Max(1, value);
        }

        [Browsable(false)]
        public IReadOnlyList<string> History => _history;

        [DefaultValue("")]
        public string Placeholder
        {
            get => _placeholder;
            set => _placeholder = value ?? string.Empty;
        }

        [DefaultValue(false)]
        public bool HasError
        {
            get => _hasError;
            set { _hasError = value; Invalidate(); }
        }

        [DefaultValue(null)]
        public string? ErrorText
        {
            get => _errorText;
            set { _errorText = value; HasError = !string.IsNullOrEmpty(value); }
        }

        [Browsable(false)]
        public object? EditValue
        {
            get => _inner.Text;
            set => _inner.Text = value?.ToString() ?? string.Empty;
        }

        public bool IsModified { get; set; }

        public bool ReadOnly
        {
            get => !_inner.Enabled;
            set => _inner.Enabled = !value;
        }

        public void Reset() { _inner.Text = string.Empty; IsModified = false; HasError = false; _errorText = null; }
        public void Clear() => Reset();

        public void ClearHistory()
        {
            _history.Clear();
            SyncListItems();
        }

        public void RememberCurrent()
        {
            string text = _inner.Text?.Trim() ?? string.Empty;
            if (text.Length == 0) return;
            _history.RemoveAll(h => string.Equals(h, text, StringComparison.OrdinalIgnoreCase));
            _history.Insert(0, text);
            while (_history.Count > _maxHistory)
                _history.RemoveAt(_history.Count - 1);
            SyncListItems();
        }

        protected override void OnThemeChanged(ZeroSkin skin)
        {
            base.OnThemeChanged(skin);
            ApplyTheme(skin);
        }

        private void ApplyTheme(ZeroSkin skin)
        {
            if (IsDisposed || _inner == null) return;
            var p = CurrentPalette;
            BackColor = Color.Transparent;
            _inner.BackColor = p.BgInput;
            _inner.ForeColor = p.TextPrimary;
            _list?.UpdateTheme();
            Invalidate();
        }

        #region History Popup

        internal bool IsDroppedDown => _dropdown.Visible;

        internal void ShowDropDown()
        {
            if (ReadOnly || !Enabled || _history.Count == 0 || _dropdown.Visible) return;

            int height = Math.Min(_history.Count, MaxVisibleItems) * _list.ItemHeight + 4;
            _dropdown.ShowDropDown(this, Math.Max(Width, 160), height);
            if (_dropdown.Visible) _list.RefreshList();
        }

        internal void CloseDropDown()
        {
            if (_dropdown.Visible) _dropdown.Close();
        }

        IList<object> IComboListOwner.Items => _listItems;
        int IComboListOwner.SelectedIndex => _history.FindIndex(h => string.Equals(h, _inner.Text, StringComparison.OrdinalIgnoreCase));
        int IComboListOwner.MaxDropDownItems => MaxVisibleItems;
        Font IComboListOwner.ListFont => Font;
        ZeroThemePalette IComboListOwner.ListPalette => CurrentPalette;
        Image? IComboListOwner.GetItemImage(object? item) => null;

        void IComboListOwner.CloseDropDown() => CloseDropDown();

        void IComboListOwner.CommitListSelection(int index)
        {
            _inner.Text = _history[index];
            _inner.Focus();
            _inner.SelectAll();
        }

        private void SyncListItems()
        {
            _listItems.Clear();
            _listItems.AddRange(_history);
        }

        private void OnPopupKeyDown(object? sender, KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.Up:
                case Keys.Down:
                case Keys.Enter:
                case Keys.Escape:
                case Keys.F4:
                    OnInnerKeyDown(sender, e);
                    e.Handled = true;
                    break;
                case Keys.ShiftKey:
                case Keys.ControlKey:
                case Keys.Menu:
                    break;
                default:
                    // Editing keys belong to the text box: close the history list and replay the key there.
                    CloseDropDown();
                    PostMessage(_inner.Handle, 0x0100, (IntPtr)(int)e.KeyCode, (IntPtr)(1 | (MapVirtualKey((uint)e.KeyCode, 0) << 16)));
                    e.Handled = true;
                    break;
            }
        }

        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern uint MapVirtualKey(uint code, uint mapType);

        private void OnInnerKeyDown(object? sender, KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.Down:
                    if (_dropdown.Visible) _list.SelectNext();
                    else ShowDropDown();
                    break;
                case Keys.F4:
                    if (_dropdown.Visible) CloseDropDown();
                    else ShowDropDown();
                    break;
                case Keys.Up when _dropdown.Visible:
                    _list.SelectPrevious();
                    break;
                case Keys.Escape when _dropdown.Visible:
                    CloseDropDown();
                    break;
                case Keys.Enter:
                    if (_dropdown.Visible)
                    {
                        CloseDropDown();
                        _list.ConfirmSelection();
                    }
                    RememberCurrent();
                    return;
                default:
                    return;
            }
            e.Handled = true;
        }

        #endregion

        #region Layout & Rendering

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            if (_inner == null) return;
            int h = _inner.PreferredHeight;
            _inner.SetBounds(8, Math.Max(0, (Height - h) / 2), Math.Max(10, Width - 8 - ChevronWidth), h);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || ReadOnly) return;
            _inner.Focus();
            if (e.X < Width - ChevronWidth) return;
            if (_dropdown.Visible) CloseDropDown();
            else ShowDropDown();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _isHovered = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _isHovered = false;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (IsDisposed) return;
            var g = e.Graphics;
            var p = CurrentPalette;
            bool active = _inner.Focused || _dropdown.Visible;
            Color border = _hasError ? p.Danger : (active ? p.FocusRing : (_isHovered ? p.PrimaryHover : p.Border));
            PaintHelper.DrawRoundedSurface(g, ClientRectangle, ZeroUIConfig.GetEffectiveRadius(6), p.BgInput, border, active ? 1.5f : 1f);

            g.SmoothingMode = SmoothingMode.AntiAlias;
            float cx = Width - 14f;
            float cy = Height / 2f;
            float dir = _dropdown.Visible ? -1f : 1f;
            using var brush = new SolidBrush(ReadOnly || !Enabled ? p.TextMuted : p.TextSecondary);
            g.FillPolygon(brush, new[]
            {
                new PointF(cx - 4f, cy - 2f * dir),
                new PointF(cx + 4f, cy - 2f * dir),
                new PointF(cx, cy + 3f * dir)
            });
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _dropdown.Dispose();
            base.Dispose(disposing);
        }

        #endregion
    }
}
