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
    /// Combo editor item carrying optional image + display text + value.
    /// </summary>
    public sealed class ZImageComboBoxItem
    {
        public object? Value { get; set; }
        public string Text { get; set; } = string.Empty;
        public Image? Image { get; set; }

        public ZImageComboBoxItem() { }

        public ZImageComboBoxItem(object? value, string text, Image? image = null)
        {
            Value = value;
            Text = text;
            Image = image;
        }

        public override string ToString() => Text;
    }

    /// <summary>
    /// Image + text combo editor (<c>ZImageComboBoxEdit</c>) with leak-free theme synchronization.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Editors")]
    [Description("Combo box editor with image and text items")]
    [ToolboxBitmap(typeof(ZeroIcons), "ZeroComboBox.bmp")]
    public class ZImageComboBoxEdit : ControlBase, IZeroEditor
    {
        private readonly List<ZImageComboBoxItem> _items = new List<ZImageComboBoxItem>();
        private int _selectedIndex = -1;
        private readonly ZComboBox _inner;
        private bool _refreshing;
        private bool _hasError;
        private string? _errorText;

        public event EventHandler? EditValueChanged;
        public event EventHandler? SelectedIndexChanged;

        public ZImageComboBoxEdit()
        {
            Height = 28;
            _inner = new ZComboBox
            {
                Dock = DockStyle.Fill,
                ItemHeight = 28,
                Placeholder = string.Empty,
                ItemImageSelector = item => (item as ZImageComboBoxItem)?.Image
            };
            _inner.SelectedIndexChanged += (s, e) =>
            {
                if (_refreshing) return;
                _selectedIndex = _inner.SelectedIndex;
                IsModified = true;
                SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
                EditValueChanged?.Invoke(this, EventArgs.Empty);
            };
            Controls.Add(_inner);
            ApplyTheme(EffectiveSkin);
        }

        [Browsable(false)]
        public IList<ZImageComboBoxItem> Items => _items;

        [Browsable(false)]
        public object? EditValue
        {
            get => _selectedIndex >= 0 && _selectedIndex < _items.Count ? _items[_selectedIndex].Value : null;
            set
            {
                int idx = _items.FindIndex(i => Equals(i.Value, value));
                SelectedIndex = idx;
            }
        }

        public int SelectedIndex
        {
            get => _selectedIndex;
            set
            {
                _selectedIndex = value;
                if (_inner.SelectedIndex != value && value >= -1 && value < _inner.Items.Count)
                    _inner.SelectedIndex = value;
            }
        }

        [DefaultValue("")]
        public string Placeholder
        {
            get => _inner.Placeholder;
            set => _inner.Placeholder = value;
        }

        [DefaultValue(false)]
        public bool HasError
        {
            get => _hasError;
            set { _hasError = value; _inner.ShowErrorFrame = value; }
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
            get => !_inner.Enabled;
            set => _inner.Enabled = !value;
        }

        public void Reset() { SelectedIndex = -1; IsModified = false; HasError = false; _errorText = null; }
        public void Clear() => Reset();

        public void RefreshItems()
        {
            _refreshing = true;
            try
            {
                _inner.SetItems(_items);
                _inner.SelectedIndex = _selectedIndex;
            }
            finally
            {
                _refreshing = false;
            }
            _inner.Invalidate();
        }

        protected override void OnThemeChanged(ZeroSkin skin)
        {
            base.OnThemeChanged(skin);
            ApplyTheme(skin);
        }

        private void ApplyTheme(ZeroSkin skin)
        {
            if (IsDisposed || _inner == null) return;
            BackColor = Color.Transparent;
            Invalidate(true);
        }
    }
}
