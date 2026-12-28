using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using ZeroUI.Core.Editors;
using ZeroUI.Core.Input;
using ZeroUI.Core.Theme;
using ZeroUI.WinForms.Base;
using ZeroUI.WinForms.Icons;
using ZeroUI.WinForms.Rendering;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Editors
{
    public enum ZeroComboBoxStyle
    {
        DropDownList,
        DropDown
    }

    /// <summary>
    /// Modern anti-aliased flat ComboBox control for ZeroUI.
    /// Canonical drop-in replacement for standard <see cref="System.Windows.Forms.ComboBox"/>.
    /// Supports lightweight dropdown selection, keyboard navigation, enum binding, and theme synchronization.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Editors")]
    [DefaultProperty("SelectedIndex")]
    [DefaultEvent("SelectedIndexChanged")]
    [Description("Modern theme-aware ComboBox dropdown control adhering to the canonical Z-prefix standard")]
    [ToolboxBitmap(typeof(ZeroIcons), "ZeroComboBox.bmp")]
    public class ZComboBox : ControlBase, IZeroEditor, IComboListOwner
    {
        private readonly List<object> _items = new List<object>();
        private readonly SelectionModel<object> _selection = new SelectionModel<object>();
        private string _placeholder = "Select an option...";
        private int _maxDropDownItems = 8;
        private int _itemHeight = 32;
        private ZeroComboBoxStyle _dropDownStyle = ZeroComboBoxStyle.DropDownList;

        private bool _isHovered = false;
        private bool _isFocused = false;
        private bool _isDroppedDown = false;

        private readonly DropDownHost _dropdown;
        private readonly ComboListControl _listControl;

        public event EventHandler? SelectedIndexChanged;
        public event EventHandler? DropDownOpened;
        public event EventHandler? DropDownClosed;
        public event EventHandler? EditValueChanged;

        [Category("Behavior")]
        [DefaultValue(false)]
        public bool IsModified { get; set; } = false;

        [Category("Behavior")]
        [DefaultValue(false)]
        public bool ReadOnly { get; set; } = false;

        [Browsable(false)]
        public object? EditValue
        {
            get => SelectedItem;
            set
            {
                if (value == null)
                {
                    SelectedIndex = -1;
                }
                else
                {
                    int idx = _items.IndexOf(value);
                    if (idx >= 0)
                    {
                        SelectedIndex = idx;
                    }
                    else
                    {
                        // Match by ToString()
                        string valStr = value.ToString() ?? "";
                        idx = _items.FindIndex(item => item?.ToString() == valStr);
                        SelectedIndex = idx;
                    }
                }
            }
        }

        public void Reset()
        {
            SelectedIndex = _items.Count > 0 ? 0 : -1;
            IsModified = false;
        }

        public void Clear()
        {
            SelectedIndex = -1;
            IsModified = false;
        }

        public ZComboBox()
        {
            SetStyle(ControlStyles.Selectable, true);

            Size = new Size(220, 36);
            Cursor = Cursors.Hand;
            Font = ZeroFontCache.Get("Segoe UI", 9.5f, FontStyle.Regular);
            BackColor = Color.Transparent;

            _selection.SetSource(_items);
            _selection.SelectionChanged += (s, e) =>
            {
                IsModified = true;
                Invalidate();
                SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
                EditValueChanged?.Invoke(this, EventArgs.Empty);
            };

            _listControl = new ComboListControl(this);
            _dropdown = new DropDownHost
            {
                Content = _listControl
            };
            _dropdown.PopupKeyDown += (s, e) => HandleNavigationKey(e);
            _dropdown.KeyPress += (s, e) => HandleTypedCharacter(e);
            _dropdown.Opened += (s, e) =>
            {
                _isDroppedDown = true;
                Invalidate();
                DropDownOpened?.Invoke(this, EventArgs.Empty);
            };
            _dropdown.Closed += (s, e) =>
            {
                _isDroppedDown = false;
                Invalidate();
                DropDownClosed?.Invoke(this, EventArgs.Empty);
            };

            ZeroUIConfig.CornerStyleChanged += OnCornerStyleChanged;
            ZeroUIConfig.FontChanged += OnDefaultFontChanged;
        }

        private void OnCornerStyleChanged(object? sender, EventArgs e) => Invalidate();

        private void OnDefaultFontChanged(object? sender, EventArgs e)
        {
            Font = ZeroUIConfig.DefaultFont;
            _listControl.Font = ZeroUIConfig.DefaultFont;
            Invalidate();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ZeroUIConfig.CornerStyleChanged -= OnCornerStyleChanged;
                ZeroUIConfig.FontChanged -= OnDefaultFontChanged;
                _dropdown.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Shared List Contract

        private bool _showErrorFrame;

        /// <summary>Optional 16x16 image lookup used by image-aware editors built on this control.</summary>
        internal Func<object?, Image?>? ItemImageSelector { get; set; }

        /// <summary>Renders the frame in the danger color for composite editors that report validation errors.</summary>
        internal bool ShowErrorFrame
        {
            get => _showErrorFrame;
            set { _showErrorFrame = value; Invalidate(); }
        }

        Font IComboListOwner.ListFont => Font;
        ZeroThemePalette IComboListOwner.ListPalette => CurrentPalette;
        Image? IComboListOwner.GetItemImage(object? item) => ItemImageSelector?.Invoke(item);
        void IComboListOwner.CommitListSelection(int index) => SelectedIndex = index;

        #endregion

        protected override void OnThemeChanged(ZeroSkin skin)
        {
            base.OnThemeChanged(skin);
            BackColor = Color.Transparent;
            _listControl?.UpdateTheme();
            Invalidate();
        }

        [Browsable(false)]
        public SelectionModel<object> Selection => _selection;

        [Category("Data")]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
        [Description("The items in the combo box")]
        public IList<object> Items => _items;

        [Category("Appearance")]
        [DefaultValue("Select an option...")]
        public string Placeholder
        {
            get => _placeholder;
            set
            {
                _placeholder = value ?? "";
                Invalidate();
            }
        }

        [Category("Behavior")]
        [DefaultValue(ZeroComboBoxStyle.DropDownList)]
        public ZeroComboBoxStyle DropDownStyle
        {
            get => _dropDownStyle;
            set => _dropDownStyle = value;
        }

        [Category("Behavior")]
        [DefaultValue(8)]
        public int MaxDropDownItems
        {
            get => _maxDropDownItems;
            set => _maxDropDownItems = Math.Max(1, value);
        }

        [Category("Behavior")]
        [DefaultValue(32)]
        public int ItemHeight
        {
            get => _itemHeight;
            set
            {
                _itemHeight = Math.Max(20, value);
                _listControl.ItemHeight = _itemHeight;
            }
        }

        [Category("Behavior")]
        [DefaultValue(-1)]
        public int SelectedIndex
        {
            get => _selection.SelectedIndex;
            set => _selection.SelectIndex(value);
        }

        [Browsable(false)]
        public object? SelectedItem
        {
            get => _selection.SelectedItem;
            set => _selection.SelectItem(value);
        }

        [Browsable(false)]
        public string SelectedText => SelectedItem?.ToString() ?? "";

        [Browsable(false)]
        public bool IsDroppedDown => _isDroppedDown;

        /// <summary>
        /// Populates items from an enum type.
        /// </summary>
        public void BindEnum<T>() where T : Enum
        {
            _items.Clear();
            foreach (var val in Enum.GetValues(typeof(T)))
            {
                _items.Add(val);
            }
            _selection.SelectIndex(_items.Count > 0 ? 0 : -1);
        }

        /// <summary>
        /// Populates items from an enumerable source.
        /// </summary>
        public void SetItems(IEnumerable items)
        {
            _items.Clear();
            if (items != null)
            {
                foreach (var item in items)
                {
                    _items.Add(item);
                }
            }
            if (_selection.SelectedIndex >= _items.Count)
            {
                _selection.SelectIndex(_items.Count > 0 ? 0 : -1);
            }
            else
            {
                Invalidate();
            }
        }

        public void ShowDropDown()
        {
            if (_items.Count == 0 || !Enabled) return;

            int visibleCount = Math.Min(_items.Count, _maxDropDownItems);
            int popH = visibleCount * _itemHeight + 4;
            int popW = Math.Max(Width, 160);

            _listControl.Size = new Size(popW, popH);
            _dropdown.ShowDropDown(this, popW, popH);
            _listControl.RefreshList();
        }

        public void CloseDropDown()
        {
            if (_isDroppedDown)
            {
                _dropdown.Close();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            Focus();
            if (_isDroppedDown) CloseDropDown();
            else ShowDropDown();
        }

        protected override bool IsInputKey(Keys keyData)
        {
            switch (keyData & Keys.KeyCode)
            {
                case Keys.Up:
                case Keys.Down:
                    return true;
                case Keys.Enter:
                case Keys.Escape:
                    return _isDroppedDown;
                default:
                    return base.IsInputKey(keyData);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            HandleNavigationKey(e);
        }

        protected override bool IsInputChar(char charCode) => !char.IsControl(charCode) || base.IsInputChar(charCode);

        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            base.OnKeyPress(e);
            if (!e.Handled) HandleTypedCharacter(e);
        }

        /// <summary>
        /// Selects the item matching the typed text, or only highlights it while the list is open.
        /// </summary>
        private void HandleTypedCharacter(KeyPressEventArgs e)
        {
            if (char.IsControl(e.KeyChar) || ReadOnly || !Enabled) return;
            e.Handled = true;

            if (_isDroppedDown)
            {
                _listControl.HighlightTyped(e.KeyChar);
                return;
            }

            int match = _listControl.FindTyped(e.KeyChar, SelectedIndex);
            if (match >= 0) SelectedIndex = match;
        }

        private void HandleNavigationKey(KeyEventArgs e)
        {
            // Within a typed prefix such as "Fit W", the space is text rather than a confirmation.
            if (e.KeyCode == Keys.Space && _listControl.IsTypingAhead) return;
            if (e.KeyCode == Keys.Down || e.KeyCode == Keys.Up || e.KeyCode == Keys.Enter || e.KeyCode == Keys.Escape)
            {
                _listControl.ResetTypeAhead();
            }

            if (e.KeyCode == Keys.Down || (e.Alt && e.KeyCode == Keys.Down))
            {
                if (!_isDroppedDown) ShowDropDown();
                else _listControl.SelectNext();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Up)
            {
                if (_isDroppedDown) _listControl.SelectPrevious();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                if (!_isDroppedDown) ShowDropDown();
                else
                {
                    CloseDropDown();
                    _listControl.ConfirmSelection();
                }
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Escape)
            {
                CloseDropDown();
                e.Handled = true;
            }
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

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            _isFocused = true;
            Invalidate();
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            _isFocused = false;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            var palette = CurrentPalette;
            int effRadius = ZeroUIConfig.GetEffectiveRadius(6);

            Color borderColor;
            Color bgColor;

            if (!Enabled)
            {
                borderColor = palette.BorderSubtle;
                bgColor = palette.BgDisabled;
            }
            else if (_showErrorFrame)
            {
                borderColor = palette.Danger;
                bgColor = palette.BgInput;
            }
            else if (_isDroppedDown || _isFocused)
            {
                borderColor = palette.FocusRing;
                bgColor = palette.BgInput;
            }
            else if (_isHovered)
            {
                borderColor = palette.PrimaryHover;
                bgColor = palette.BgInput;
            }
            else
            {
                borderColor = palette.Border;
                bgColor = palette.BgInput;
            }

            // Fill and border span the full client area so the frame aligns with sibling editors
            float penWidth = Enabled && (_isDroppedDown || _isFocused) ? 1.5f : 1.0f;
            PaintHelper.DrawRoundedSurface(g, ClientRectangle, effRadius, bgColor, borderColor, penWidth);

            // Text
            bool compact = Height <= 28;
            int textLeft = compact ? 8 : 12;
            int textRight = Width - (compact ? 24 : 32);
            var image = SelectedItem != null ? ItemImageSelector?.Invoke(SelectedItem) : null;
            if (image != null)
            {
                g.DrawImage(image, textLeft, (Height - 16) / 2, 16, 16);
                textLeft += 22;
            }
            var textRect = new Rectangle(textLeft, 0, Math.Max(10, textRight - textLeft), Height);

            string displayText = SelectedItem != null ? SelectedItem.ToString()! : _placeholder;
            Color textColor = !Enabled
                ? palette.TextMuted
                : (SelectedItem != null ? palette.TextPrimary : palette.TextSecondary);

            var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.WordEllipsis | TextFormatFlags.NoPrefix;
            TextRenderer.DrawText(g, displayText, Font, textRect, textColor, flags);

            // Vector Chevron (▼ or ▲)
            Color chevColor = Enabled ? palette.TextSecondary : palette.TextMuted;
            using var chevBrush = new SolidBrush(chevColor);
            float cx = Width - (compact ? 14 : 18);
            float cy = Height / 2f;

            if (_isDroppedDown)
            {
                // Arrow up ▲
                PointF[] pts = new[]
                {
                    new PointF(cx - 4f, cy + 2f),
                    new PointF(cx + 4f, cy + 2f),
                    new PointF(cx, cy - 3f)
                };
                g.FillPolygon(chevBrush, pts);
            }
            else
            {
                // Arrow down ▼
                PointF[] pts = new[]
                {
                    new PointF(cx - 4f, cy - 2f),
                    new PointF(cx + 4f, cy - 2f),
                    new PointF(cx, cy + 3f)
                };
                g.FillPolygon(chevBrush, pts);
            }
        }
    }

    #region Backward Compatibility Shims (5-Release Deprecation Policy)
#endregion
}
