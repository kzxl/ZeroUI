using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using ZeroUI.Core.Editors;
using ZeroUI.Core.Theme;
using ZeroUI.WinForms.Base;
using ZeroUI.WinForms.Icons;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Editors
{
    /// <summary>
    /// Editor that hosts an arbitrary popup control inside <see cref="DropDownHost"/> with automatic boundary clamping.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Editors")]
    [Description("Popup container editor hosting a custom drop-down control")]
    [ToolboxBitmap(typeof(ZeroIcons), "ZeroButtonEdit.bmp")]
    public class ZPopupContainerEdit : ControlBase, IZeroEditor
    {
        private readonly TextBox _text = new TextBox { Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, ReadOnly = true };
        private readonly Button _btn = new Button { Dock = DockStyle.Right, Width = 28, Text = "▾", FlatStyle = FlatStyle.Flat };
        private readonly DropDownHost _dropDownHost = new DropDownHost { AllowActivation = true };
        private Control? _popupContent;
        private object? _editValue;
        private string _placeholder = string.Empty;
        private bool _hasError;
        private string? _errorText;

        public event EventHandler? EditValueChanged;
        public event EventHandler? PopupOpening;
        public event EventHandler? PopupClosed;

        public ZPopupContainerEdit()
        {
            Height = 28;
            Padding = new Padding(6, 4, 1, 4);
            _btn.Click += (s, e) => TogglePopup();
            _text.Click += (s, e) => { if (!ReadOnly) TogglePopup(); };
            _dropDownHost.Closed += (s, e) => PopupClosed?.Invoke(this, EventArgs.Empty);
            Controls.Add(_text);
            Controls.Add(_btn);
            ApplyTheme(EffectiveSkin);
        }

        [Browsable(false)]
        public Control? PopupControl
        {
            get => _popupContent;
            set
            {
                _popupContent = value;
                _dropDownHost.Content = value;
            }
        }

        [Browsable(false)]
        public bool IsDroppedDown => _dropDownHost.Visible;

        [Browsable(false)]
        public object? EditValue
        {
            get => _editValue;
            set
            {
                _editValue = value;
                UpdateDisplayText();
                IsModified = true;
                EditValueChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        [DefaultValue("")]
        public string Placeholder
        {
            get => _placeholder;
            set { _placeholder = value ?? string.Empty; UpdateDisplayText(); }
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

        public bool IsModified { get; set; }

        public bool ReadOnly
        {
            get => !_btn.Enabled;
            set { _btn.Enabled = !value; _text.ReadOnly = true; }
        }

        public void Reset() { EditValue = null; IsModified = false; HasError = false; _errorText = null; }
        public void Clear() => Reset();

        public void ShowPopup()
        {
            if (IsDisposed || !IsHandleCreated || _popupContent == null || _dropDownHost.Visible) return;
            PopupOpening?.Invoke(this, EventArgs.Empty);
            int w = Math.Max(Width, Math.Max(220, _popupContent.Width));
            int h = Math.Max(160, _popupContent.Height);
            _dropDownHost.ShowDropDown(this, w, h);
        }

        public void ClosePopup()
        {
            if (_dropDownHost.Visible)
            {
                _dropDownHost.Close();
            }
        }

        private void TogglePopup()
        {
            if (_dropDownHost.Visible) ClosePopup();
            else ShowPopup();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (!ReadOnly && Enabled && (keyData == (Keys.Alt | Keys.Down) || keyData == Keys.F4))
            {
                TogglePopup();
                return true;
            }
            if (keyData == Keys.Escape && _dropDownHost.Visible)
            {
                ClosePopup();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void UpdateDisplayText()
        {
            string str = _editValue?.ToString() ?? string.Empty;
            if (string.IsNullOrEmpty(str))
            {
                _text.Text = _placeholder;
                _text.ForeColor = CurrentPalette.TextSecondary;
            }
            else
            {
                _text.Text = str;
                _text.ForeColor = CurrentPalette.TextPrimary;
            }
        }

        protected override void OnThemeChanged(ZeroSkin skin)
        {
            base.OnThemeChanged(skin);
            ApplyTheme(skin);
        }

        private void ApplyTheme(ZeroSkin skin)
        {
            if (IsDisposed || _text == null || _btn == null) return;
            var p = CurrentPalette;
            BackColor = p.Surface;
            _text.BackColor = p.Surface;
            UpdateDisplayText();
            _btn.BackColor = p.SurfaceElevated;
            _btn.ForeColor = p.TextPrimary;
            _btn.FlatAppearance.BorderSize = 0;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (IsDisposed) return;
            var p = CurrentPalette;
            using (var pen = new Pen(_hasError ? p.Danger : p.Border, 1f))
            {
                e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _dropDownHost.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
