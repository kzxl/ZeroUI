using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Editors
{
    /// <summary>
    /// Contract between <see cref="ComboListControl"/> and the editor hosting it.
    /// </summary>
    internal interface IComboListOwner
    {
        IList<object> Items { get; }
        int SelectedIndex { get; }
        int MaxDropDownItems { get; }
        Font ListFont { get; }
        ZeroThemePalette ListPalette { get; }
        Image? GetItemImage(object? item);
        void CommitListSelection(int index);
        void CloseDropDown();
    }

    /// <summary>
    /// Scrollable popup list shared by the ZeroUI combo-style editors.
    /// </summary>
    internal sealed class ComboListControl : Control
    {
        private readonly IComboListOwner _owner;
        private int _hoveredIndex = -1;
        private int _scrollOffset = 0;
        private int _itemHeight = 32;
        private readonly VScrollBar _vScrollBar;
        private string _typedText = string.Empty;
        private int _typedTick;

        public int ItemHeight
        {
            get => _itemHeight;
            set => _itemHeight = value;
        }

        public ComboListControl(IComboListOwner owner)
        {
            _owner = owner;
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw, true);

            Font = owner.ListFont;
            UpdateTheme();

            _vScrollBar = new VScrollBar
            {
                Dock = DockStyle.Right,
                Width = 10,
                Visible = false
            };
            _vScrollBar.Scroll += (s, e) =>
            {
                _scrollOffset = _vScrollBar.Value;
                Invalidate();
            };
            Controls.Add(_vScrollBar);

            MouseWheel += (s, e) =>
            {
                if (!_vScrollBar.Visible) return;
                int delta = e.Delta > 0 ? -1 : 1;
                int newVal = Math.Max(0, Math.Min(_vScrollBar.Maximum, _scrollOffset + delta));
                if (newVal != _scrollOffset)
                {
                    _scrollOffset = newVal;
                    _vScrollBar.Value = _scrollOffset;
                    Invalidate();
                }
            };
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateScrollBar();
        }

        public void UpdateTheme()
        {
            var palette = _owner.ListPalette;
            BackColor = palette.CardBackground;
            Invalidate();
        }

        private void UpdateScrollBar()
        {
            int count = _owner.Items.Count;
            int visibleCount = Height > 0 ? (Height / _itemHeight) : Math.Min(count, _owner.MaxDropDownItems);

            if (count > visibleCount && visibleCount > 0)
            {
                _vScrollBar.Visible = true;
                _vScrollBar.Maximum = count - visibleCount;
                _vScrollBar.LargeChange = 1;
                _vScrollBar.Value = Math.Max(0, Math.Min(_vScrollBar.Maximum, _scrollOffset));
            }
            else
            {
                _vScrollBar.Visible = false;
                _scrollOffset = 0;
            }
        }

        public void RefreshList()
        {
            Font = _owner.ListFont;
            _hoveredIndex = -1;
            _scrollOffset = 0;
            UpdateScrollBar();

            if (_owner.SelectedIndex >= 0)
            {
                _hoveredIndex = _owner.SelectedIndex;
                int visibleCount = Height > 0 ? (Height / _itemHeight) : Math.Min(_owner.Items.Count, _owner.MaxDropDownItems);
                if (_hoveredIndex >= visibleCount && _vScrollBar.Visible)
                {
                    _scrollOffset = Math.Min(_vScrollBar.Maximum, _hoveredIndex - visibleCount + 1);
                    _vScrollBar.Value = _scrollOffset;
                }
            }
            Invalidate();
        }

        public void SelectNext()
        {
            int count = _owner.Items.Count;
            if (count == 0) return;
            _hoveredIndex = (_hoveredIndex + 1) % count;
            EnsureVisible(_hoveredIndex);
            Invalidate();
        }

        public void SelectPrevious()
        {
            int count = _owner.Items.Count;
            if (count == 0) return;
            _hoveredIndex = (_hoveredIndex - 1 + count) % count;
            EnsureVisible(_hoveredIndex);
            Invalidate();
        }

        public void ConfirmSelection()
        {
            if (_hoveredIndex >= 0 && _hoveredIndex < _owner.Items.Count)
            {
                _owner.CommitListSelection(_hoveredIndex);
            }
        }

        #region Type-Ahead

        private const int TypeAheadTimeoutMs = 1000;

        /// <summary>True while a further key press extends the text typed so far.</summary>
        public bool IsTypingAhead =>
            _typedText.Length > 0 && unchecked(Environment.TickCount - _typedTick) < TypeAheadTimeoutMs;

        /// <summary>Forgets the typed text, so the next character starts a new search.</summary>
        public void ResetTypeAhead() => _typedText = string.Empty;

        /// <summary>
        /// Adds a typed character and returns the matching item index, or -1. Characters typed in quick succession
        /// form a prefix; repeating one character cycles through the items that start with it.
        /// </summary>
        public int FindTyped(char typed, int currentIndex)
        {
            if (!IsTypingAhead) _typedText = string.Empty;
            if (char.IsControl(typed) || (typed == ' ' && _typedText.Length == 0)) return -1;

            _typedText += typed;
            _typedTick = Environment.TickCount;

            // A single character moves on from the current item; a longer prefix may keep it.
            int match = FindPrefix(_typedText, _typedText.Length == 1 ? currentIndex + 1 : currentIndex);
            if (match < 0 && _typedText.Trim(typed).Length == 0)
            {
                match = FindPrefix(typed.ToString(), currentIndex + 1);
            }
            return match;
        }

        /// <summary>Highlights the item matching the typed text without committing it.</summary>
        public void HighlightTyped(char typed)
        {
            int match = FindTyped(typed, _hoveredIndex);
            if (match < 0) return;
            _hoveredIndex = match;
            EnsureVisible(match);
            Invalidate();
        }

        private int FindPrefix(string prefix, int start)
        {
            var items = _owner.Items;
            for (int i = 0; i < items.Count; i++)
            {
                int index = (Math.Max(0, start) + i) % items.Count;
                string text = items[index]?.ToString() ?? string.Empty;
                if (text.StartsWith(prefix, StringComparison.CurrentCultureIgnoreCase)) return index;
            }
            return -1;
        }

        #endregion

        private void EnsureVisible(int index)
        {
            int visibleCount = Height / _itemHeight;
            if (index < _scrollOffset)
            {
                _scrollOffset = index;
                if (_vScrollBar.Visible) _vScrollBar.Value = _scrollOffset;
            }
            else if (index >= _scrollOffset + visibleCount)
            {
                _scrollOffset = index - visibleCount + 1;
                if (_vScrollBar.Visible) _vScrollBar.Value = Math.Min(_vScrollBar.Maximum, _scrollOffset);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int index = (e.Y / _itemHeight) + _scrollOffset;
            if (index >= 0 && index < _owner.Items.Count && index != _hoveredIndex)
            {
                _hoveredIndex = index;
                Invalidate();
            }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button == MouseButtons.Left)
            {
                int index = (e.Y / _itemHeight) + _scrollOffset;
                if (index >= 0 && index < _owner.Items.Count)
                {
                    // Close first: selection handlers may rebuild the UI and dispose the owner.
                    _owner.CloseDropDown();
                    _owner.CommitListSelection(index);
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            var palette = _owner.ListPalette;
            int count = _owner.Items.Count;
            int renderW = _vScrollBar.Visible ? Width - _vScrollBar.Width : Width;
            int visibleCount = (Height / _itemHeight) + 1;

            using var selBgBrush = new SolidBrush(Color.FromArgb(40, palette.Primary));
            using var hoverBgBrush = new SolidBrush(Color.FromArgb(20, palette.Primary));
            using var borderPen = new Pen(palette.Border, 1f);

            // Draw outer border
            g.DrawRectangle(borderPen, 0, 0, Width - 1, Height - 1);

            for (int i = 0; i < visibleCount; i++)
            {
                int itemIdx = _scrollOffset + i;
                if (itemIdx >= count) break;

                int itemY = i * _itemHeight;
                var itemRect = new Rectangle(2, itemY, renderW - 4, _itemHeight);

                bool isSelected = (itemIdx == _owner.SelectedIndex);
                bool isHovered = (itemIdx == _hoveredIndex);

                if (isSelected)
                {
                    g.FillRectangle(selBgBrush, itemRect);
                    // Left indicator bar
                    using var barBrush = new SolidBrush(palette.Primary);
                    g.FillRectangle(barBrush, 2, itemY + 4, 3, _itemHeight - 8);
                }
                else if (isHovered)
                {
                    g.FillRectangle(hoverBgBrush, itemRect);
                }

                string label = _owner.Items[itemIdx]?.ToString() ?? "";
                Color txtColor = isSelected ? palette.Primary : palette.TextPrimary;

                int textX = 12;
                var image = _owner.GetItemImage(_owner.Items[itemIdx]);
                if (image != null)
                {
                    g.DrawImage(image, textX, itemY + (_itemHeight - 16) / 2, 16, 16);
                    textX += 22;
                }

                var textRect = new Rectangle(textX, itemY, Math.Max(0, renderW - textX - 8), _itemHeight);
                var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.WordEllipsis | TextFormatFlags.NoPrefix;
                TextRenderer.DrawText(g, label, Font, textRect, txtColor, flags);
            }
        }
    }
}
