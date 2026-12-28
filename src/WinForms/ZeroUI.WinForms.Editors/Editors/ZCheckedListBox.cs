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
    /// Multi-select checked list box editor with leak-free theme synchronization.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Editors")]
    [Description("Checked list box for multi-value selection")]
    [ToolboxBitmap(typeof(ZeroIcons), "ZeroCheckedComboBox.bmp")]
    public class ZCheckedListBox : ControlBase, IZeroEditor
    {
        private readonly CheckedListBox _list = new CheckedListBox
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.None,
            CheckOnClick = true
        };
        private bool _hasError;
        private string? _errorText;

        public event EventHandler? EditValueChanged;
        public event ItemCheckEventHandler? ItemCheck;

        public ZCheckedListBox()
        {
            Height = 120;
            Padding = new Padding(1);
            _list.ItemCheck += (s, e) =>
            {
                ItemCheck?.Invoke(this, e);
                if (IsHandleCreated && !IsDisposed)
                {
                    BeginInvoke(new Action(() =>
                    {
                        if (IsDisposed) return;
                        IsModified = true;
                        EditValueChanged?.Invoke(this, EventArgs.Empty);
                    }));
                }
            };
            Controls.Add(_list);
            ApplyTheme(EffectiveSkin);
        }

        [Browsable(false)]
        public CheckedListBox.ObjectCollection Items => _list.Items;

        [Browsable(false)]
        public CheckedListBox.CheckedItemCollection CheckedItems => _list.CheckedItems;

        [Browsable(false)]
        public object? EditValue
        {
            get
            {
                var selected = new List<object>();
                foreach (var item in _list.CheckedItems)
                    selected.Add(item);
                return selected;
            }
            set
            {
                for (int i = 0; i < _list.Items.Count; i++)
                    _list.SetItemChecked(i, false);

                if (value is IEnumerable<object> objs)
                {
                    foreach (var obj in objs)
                    {
                        int idx = _list.Items.IndexOf(obj);
                        if (idx >= 0) _list.SetItemChecked(idx, true);
                    }
                }
            }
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
            get => !_list.Enabled;
            set => _list.Enabled = !value;
        }

        public void CheckAll()
        {
            for (int i = 0; i < _list.Items.Count; i++) _list.SetItemChecked(i, true);
            IsModified = true;
            EditValueChanged?.Invoke(this, EventArgs.Empty);
        }

        public void UncheckAll()
        {
            for (int i = 0; i < _list.Items.Count; i++) _list.SetItemChecked(i, false);
            IsModified = true;
            EditValueChanged?.Invoke(this, EventArgs.Empty);
        }

        public void Reset()
        {
            for (int i = 0; i < _list.Items.Count; i++)
                _list.SetItemChecked(i, false);
            IsModified = false;
            HasError = false;
            _errorText = null;
        }

        public void Clear()
        {
            _list.Items.Clear();
            IsModified = false;
        }

        protected override void OnThemeChanged(ZeroSkin skin)
        {
            base.OnThemeChanged(skin);
            ApplyTheme(skin);
        }

        private void ApplyTheme(ZeroSkin skin)
        {
            if (IsDisposed || _list == null) return;
            var p = CurrentPalette;
            _list.BackColor = p.Surface;
            _list.ForeColor = p.TextPrimary;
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
