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
        private readonly ComboBox _inner;
        private string _placeholder = string.Empty;
        private bool _hasError;
        private string? _errorText;

        public event EventHandler? EditValueChanged;
        public event EventHandler? SelectedIndexChanged;

        public ZImageComboBoxEdit()
        {
            Height = 28;
            Padding = new Padding(1);
            _inner = new ComboBox
            {
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDownList,
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = 22,
                IntegralHeight = false
            };
            _inner.DrawItem += OnDrawItem;
            _inner.SelectedIndexChanged += (s, e) =>
            {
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
            get => _placeholder;
            set { _placeholder = value ?? string.Empty; _inner.Invalidate(); }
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
            get => !_inner.Enabled;
            set => _inner.Enabled = !value;
        }

        public void Reset() { SelectedIndex = -1; IsModified = false; HasError = false; _errorText = null; }
        public void Clear() => Reset();

        public void RefreshItems()
        {
            _inner.BeginUpdate();
            _inner.Items.Clear();
            foreach (var item in _items)
                _inner.Items.Add(item);
            _inner.EndUpdate();
            if (_selectedIndex >= 0 && _selectedIndex < _inner.Items.Count)
                _inner.SelectedIndex = _selectedIndex;
        }

        private void OnDrawItem(object? sender, DrawItemEventArgs e)
        {
            var p = CurrentPalette;
            bool selected = (e.State & DrawItemState.Selected) != 0;
            using (var bg = new SolidBrush(selected ? p.Hover : p.Surface))
            {
                e.Graphics.FillRectangle(bg, e.Bounds);
            }
            if (e.Index < 0 || e.Index >= _items.Count)
            {
                if (!string.IsNullOrEmpty(_placeholder))
                {
                    TextRenderer.DrawText(e.Graphics, _placeholder, Font, e.Bounds, p.TextSecondary,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                }
                return;
            }
            var item = _items[e.Index];
            int x = e.Bounds.X + 4;
            if (item.Image != null)
            {
                e.Graphics.DrawImage(item.Image, x, e.Bounds.Y + 3, 16, 16);
                x += 20;
            }
            TextRenderer.DrawText(e.Graphics, item.Text, Font,
                new Rectangle(x, e.Bounds.Y, Math.Max(0, e.Bounds.Right - x), e.Bounds.Height),
                p.TextPrimary,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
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
            _inner.Invalidate();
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
