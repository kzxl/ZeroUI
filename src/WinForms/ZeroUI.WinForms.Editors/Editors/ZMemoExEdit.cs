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
    /// Single-line summary display with themed multi-line memo popup editor hosted via <see cref="DropDownHost"/>.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Editors")]
    [Description("Memo editor with popup multi-line text area")]
    [ToolboxBitmap(typeof(ZeroIcons), "ZeroMemoEdit.bmp")]
    public class ZMemoExEdit : ControlBase, IZeroEditor
    {
        private readonly TextBox _display = new TextBox { Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, ReadOnly = true };
        private readonly Button _btn = new Button { Dock = DockStyle.Right, Width = 28, Text = "…", FlatStyle = FlatStyle.Flat };
        private readonly DropDownHost _dropDownHost = new DropDownHost { AllowActivation = true };
        private readonly Panel _popupPanel = new Panel { Padding = new Padding(6) };
        private readonly TextBox _memoBox = new TextBox { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.FixedSingle };
        private readonly Panel _footerPanel = new Panel { Dock = DockStyle.Bottom, Height = 34, Padding = new Padding(0, 6, 0, 0) };
        private readonly Button _okButton = new Button { Text = "OK", Dock = DockStyle.Right, Width = 72, FlatStyle = FlatStyle.Flat };
        private readonly Button _cancelButton = new Button { Text = "Cancel", Dock = DockStyle.Right, Width = 72, FlatStyle = FlatStyle.Flat };
        private string _value = string.Empty;
        private string _placeholder = string.Empty;
        private bool _hasError;
        private string? _errorText;

        public event EventHandler? EditValueChanged;

        public ZMemoExEdit()
        {
            Height = 28;
            Padding = new Padding(6, 4, 1, 4);
            _btn.Click += (s, e) => ToggleMemoPopup();
            _display.Click += (s, e) => { if (!ReadOnly) ToggleMemoPopup(); };
            _okButton.Click += (s, e) => CommitPopup();
            _cancelButton.Click += (s, e) => ClosePopup();
            _memoBox.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape)
                {
                    ClosePopup();
                    e.Handled = true;
                }
            };

            _footerPanel.Controls.Add(_okButton);
            _footerPanel.Controls.Add(_cancelButton);
            _popupPanel.Controls.Add(_memoBox);
            _popupPanel.Controls.Add(_footerPanel);
            _dropDownHost.Content = _popupPanel;

            Controls.Add(_display);
            Controls.Add(_btn);
            ApplyTheme(EffectiveSkin);
        }

        [Browsable(false)]
        public object? EditValue
        {
            get => _value;
            set
            {
                string next = value?.ToString() ?? string.Empty;
                _value = next;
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

        [Browsable(false)]
        public bool IsDroppedDown => _dropDownHost.Visible;

        public bool IsModified { get; set; }

        public bool ReadOnly
        {
            get => !_btn.Enabled;
            set { _btn.Enabled = !value; _memoBox.ReadOnly = value; }
        }

        public void Reset() { EditValue = string.Empty; IsModified = false; HasError = false; _errorText = null; }
        public void Clear() => Reset();

        public void ShowPopup()
        {
            if (IsDisposed || !IsHandleCreated || _dropDownHost.Visible) return;
            _memoBox.Text = _value;
            _memoBox.ReadOnly = ReadOnly;
            _okButton.Visible = !ReadOnly;
            ApplyTheme(EffectiveSkin);
            _dropDownHost.ShowDropDown(this, Math.Max(Width, 340), 220);
            _memoBox.Focus();
            _memoBox.SelectionStart = _memoBox.Text.Length;
        }

        public void ClosePopup()
        {
            if (_dropDownHost.Visible) _dropDownHost.Close();
        }

        private void ToggleMemoPopup()
        {
            if (_dropDownHost.Visible) ClosePopup();
            else ShowPopup();
        }

        private void CommitPopup()
        {
            if (!ReadOnly) EditValue = _memoBox.Text;
            ClosePopup();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (!ReadOnly && Enabled && (keyData == (Keys.Alt | Keys.Down) || keyData == Keys.F4))
            {
                ToggleMemoPopup();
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
            if (string.IsNullOrEmpty(_value))
            {
                _display.Text = _placeholder;
                _display.ForeColor = CurrentPalette.TextSecondary;
            }
            else
            {
                _display.Text = _value.Replace("\r\n", " ").Replace('\n', ' ');
                _display.ForeColor = CurrentPalette.TextPrimary;
            }
        }

        protected override void OnThemeChanged(ZeroSkin skin)
        {
            base.OnThemeChanged(skin);
            ApplyTheme(skin);
        }

        private void ApplyTheme(ZeroSkin skin)
        {
            if (IsDisposed || _display == null || _btn == null || _popupPanel == null) return;
            var p = CurrentPalette;
            BackColor = p.Surface;
            _display.BackColor = p.Surface;
            UpdateDisplayText();
            _btn.BackColor = p.SurfaceElevated;
            _btn.ForeColor = p.TextPrimary;
            _btn.FlatAppearance.BorderSize = 0;
            _popupPanel.BackColor = p.SurfaceElevated;
            _footerPanel.BackColor = p.SurfaceElevated;
            _memoBox.BackColor = p.Surface;
            _memoBox.ForeColor = p.TextPrimary;
            _okButton.BackColor = p.Primary;
            _okButton.ForeColor = p.Surface;
            _okButton.FlatAppearance.BorderSize = 0;
            _cancelButton.BackColor = p.Surface;
            _cancelButton.ForeColor = p.TextPrimary;
            _cancelButton.FlatAppearance.BorderColor = p.Border;
            _cancelButton.FlatAppearance.BorderSize = 1;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (IsDisposed) return;
            var p = CurrentPalette;
            Color border = _hasError ? p.Danger : p.Border;
            using (var pen = new Pen(border, 1f))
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
