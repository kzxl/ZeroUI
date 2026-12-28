using System;
using System.Collections.Generic;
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
    /// Most-recently-used text editor with dropdown history and themed border.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Editors")]
    [Description("Text editor that remembers recent values")]
    [ToolboxBitmap(typeof(ZeroIcons), "ZeroTextEdit.bmp")]
    public class ZMruEdit : ControlBase, IZeroEditor
    {
        private readonly ComboBox _inner = new ComboBox { Dock = DockStyle.Fill, FlatStyle = FlatStyle.Flat };
        private readonly List<string> _history = new List<string>();
        private int _maxHistory = 12;
        private string _placeholder = string.Empty;
        private bool _hasError;
        private string? _errorText;

        public event EventHandler? EditValueChanged;

        public ZMruEdit()
        {
            Height = 28;
            Padding = new Padding(1);
            _inner.DropDownStyle = ComboBoxStyle.DropDown;
            _inner.TextChanged += (s, e) =>
            {
                IsModified = true;
                EditValueChanged?.Invoke(this, EventArgs.Empty);
            };
            _inner.Leave += (s, e) => RememberCurrent();
            _inner.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter) RememberCurrent();
            };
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
            _inner.Items.Clear();
        }

        public void RememberCurrent()
        {
            string text = _inner.Text?.Trim() ?? string.Empty;
            if (text.Length == 0) return;
            _history.RemoveAll(h => string.Equals(h, text, StringComparison.OrdinalIgnoreCase));
            _history.Insert(0, text);
            while (_history.Count > _maxHistory)
                _history.RemoveAt(_history.Count - 1);
            _inner.BeginUpdate();
            _inner.Items.Clear();
            foreach (var h in _history)
                _inner.Items.Add(h);
            _inner.EndUpdate();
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
            _inner.BackColor = p.Surface;
            _inner.ForeColor = p.TextPrimary;
            BackColor = p.Surface;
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
    }
}
