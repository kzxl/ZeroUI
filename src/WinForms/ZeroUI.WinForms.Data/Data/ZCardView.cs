using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Windows.Forms;
using ZeroUI.Core.Theme;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Data
{
    /// <summary>
    /// Responsive virtual-scrolling card view container with search filtering,
    /// hover/selection highlights, keyboard arrow navigation, and theme synchronization.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Data")]
    [Description("Responsive multi-column card view with search, selection, and theme sync")]
    public class ZCardView : Control
    {
        private object? _itemsSource;
        private readonly List<object> _items = new List<object>();
        private readonly List<object> _filtered = new List<object>();
        private int _columnCount = 3;
        private int _cardSpacing = 10;
        private int _cardHeight = 92;
        private int _selectedIndex = -1;
        private int _hoveredIndex = -1;
        private string _titleMember = string.Empty;
        private string _subtitleMember = string.Empty;
        private string _searchText = string.Empty;
        private int _scrollY;
        private readonly EventHandler _themeHandler;

        public event EventHandler? CardClicked;
        public event EventHandler? SelectedIndexChanged;

        public ZCardView()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.Selectable, true);
            Size = new Size(640, 360);
            _themeHandler = (s, e) => { if (!IsDisposed) Invalidate(); };
            ZeroTheme.ThemeChanged += _themeHandler;
        }

        [Browsable(false)]
        public object? ItemsSource
        {
            get => _itemsSource;
            set { _itemsSource = value; ReloadItems(); }
        }

        [Browsable(false)]
        public Action? CardTemplate { get; set; }

        [DefaultValue(3)]
        public int ColumnCount
        {
            get => _columnCount;
            set { _columnCount = Math.Max(1, value); Invalidate(); }
        }

        [DefaultValue(10)]
        public int CardSpacing
        {
            get => _cardSpacing;
            set { _cardSpacing = Math.Max(0, value); Invalidate(); }
        }

        [DefaultValue(92)]
        public int CardHeight
        {
            get => _cardHeight;
            set { _cardHeight = Math.Max(48, value); Invalidate(); }
        }

        [DefaultValue("")]
        public string TitleMember
        {
            get => _titleMember;
            set { _titleMember = value ?? string.Empty; ApplyFilter(); }
        }

        [DefaultValue("")]
        public string SubtitleMember
        {
            get => _subtitleMember;
            set { _subtitleMember = value ?? string.Empty; Invalidate(); }
        }

        [DefaultValue("")]
        public string SearchText
        {
            get => _searchText;
            set { _searchText = value ?? string.Empty; ApplyFilter(); }
        }

        [Browsable(false)]
        public int SelectedIndex
        {
            get => _selectedIndex;
            set
            {
                int clamped = value >= -1 && value < _filtered.Count ? value : -1;
                if (_selectedIndex != clamped)
                {
                    _selectedIndex = clamped;
                    SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
                    Invalidate();
                }
            }
        }

        [Browsable(false)]
        public object? SelectedItem => _selectedIndex >= 0 && _selectedIndex < _filtered.Count ? _filtered[_selectedIndex] : null;

        [Browsable(false)]
        public int VisibleCardCount => _filtered.Count;

        protected virtual void OnCardClicked(EventArgs e) => CardClicked?.Invoke(this, e);

        public void ReloadItems()
        {
            _items.Clear();
            if (_itemsSource is IEnumerable seq)
            {
                foreach (var obj in seq)
                {
                    if (obj != null) _items.Add(obj);
                }
            }
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            _filtered.Clear();
            string q = _searchText.Trim();
            foreach (var item in _items)
            {
                if (string.IsNullOrEmpty(q))
                {
                    _filtered.Add(item);
                    continue;
                }
                string title = GetMemberText(item, _titleMember, item.ToString() ?? string.Empty);
                string sub = GetMemberText(item, _subtitleMember, string.Empty);
                if (title.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    sub.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    _filtered.Add(item);
                }
            }
            if (_selectedIndex >= _filtered.Count) _selectedIndex = _filtered.Count - 1;
            _scrollY = 0;
            Invalidate();
        }

        private static string GetMemberText(object item, string member, string fallback)
        {
            if (string.IsNullOrEmpty(member)) return fallback;
            PropertyInfo? prop = item.GetType().GetProperty(member, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            return prop?.GetValue(item)?.ToString() ?? fallback;
        }

        private Rectangle GetCardBounds(int index)
        {
            int cols = Math.Max(1, _columnCount);
            int availW = Math.Max(40, Width - _cardSpacing * (cols + 1));
            int cardW = availW / cols;
            int row = index / cols;
            int col = index % cols;
            int x = _cardSpacing + col * (cardW + _cardSpacing);
            int y = _cardSpacing + row * (_cardHeight + _cardSpacing) - _scrollY;
            return new Rectangle(x, y, cardW, _cardHeight);
        }

        private int HitTestCard(Point pt)
        {
            for (int i = 0; i < _filtered.Count; i++)
            {
                var r = GetCardBounds(i);
                if (r.Bottom < 0 || r.Top > Height) continue;
                if (r.Contains(pt)) return i;
            }
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hit = HitTestCard(e.Location);
            if (hit != _hoveredIndex)
            {
                _hoveredIndex = hit;
                Cursor = hit >= 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            int hit = HitTestCard(e.Location);
            if (hit >= 0)
            {
                SelectedIndex = hit;
                OnCardClicked(EventArgs.Empty);
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            int cols = Math.Max(1, _columnCount);
            int totalRows = (_filtered.Count + cols - 1) / cols;
            int totalH = _cardSpacing + totalRows * (_cardHeight + _cardSpacing);
            int maxScroll = Math.Max(0, totalH - Height);
            _scrollY = Math.Max(0, Math.Min(maxScroll, _scrollY - (e.Delta / 4)));
            Invalidate();
        }

        protected override bool IsInputKey(Keys keyData)
        {
            if (keyData == Keys.Left || keyData == Keys.Right || keyData == Keys.Up || keyData == Keys.Down)
                return true;
            return base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (_filtered.Count == 0) return;
            int cols = Math.Max(1, _columnCount);
            if (e.KeyCode == Keys.Right && _selectedIndex < _filtered.Count - 1) SelectedIndex++;
            else if (e.KeyCode == Keys.Left && _selectedIndex > 0) SelectedIndex--;
            else if (e.KeyCode == Keys.Down && _selectedIndex + cols < _filtered.Count) SelectedIndex += cols;
            else if (e.KeyCode == Keys.Up && _selectedIndex - cols >= 0) SelectedIndex -= cols;
            else if (e.KeyCode == Keys.Enter && _selectedIndex >= 0) OnCardClicked(EventArgs.Empty);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (IsDisposed) return;

            var g = e.Graphics;
            var p = ZeroTheme.Palette;
            g.Clear(p.Surface);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            if (_filtered.Count == 0)
            {
                TextRenderer.DrawText(g, "No cards to display", Font, ClientRectangle, p.TextSecondary,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }

            using (var boldFont = new Font(Font.FontFamily, Font.Size + 0.5f, FontStyle.Bold))
            {
                for (int i = 0; i < _filtered.Count; i++)
                {
                    Rectangle r = GetCardBounds(i);
                    if (r.Bottom < 0 || r.Top > Height) continue;

                    bool selected = i == _selectedIndex;
                    bool hovered = i == _hoveredIndex && !selected;
                    Color bg = selected ? p.Hover : (hovered ? p.SurfaceElevated : p.SurfaceElevated);
                    Color border = selected ? p.Primary : p.Border;

                    using (var bgBrush = new SolidBrush(bg))
                    using (var borderPen = new Pen(border, selected ? 1.5f : 1f))
                    {
                        g.FillRectangle(bgBrush, r);
                        g.DrawRectangle(borderPen, r.X, r.Y, r.Width - 1, r.Height - 1);
                    }

                    string title = GetMemberText(_filtered[i], _titleMember, _filtered[i].ToString() ?? string.Empty);
                    string sub = GetMemberText(_filtered[i], _subtitleMember, string.Empty);

                    TextRenderer.DrawText(g, title, boldFont,
                        new Rectangle(r.X + 12, r.Y + 12, Math.Max(0, r.Width - 24), 24),
                        p.TextPrimary, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                    if (!string.IsNullOrEmpty(sub))
                    {
                        TextRenderer.DrawText(g, sub, Font,
                            new Rectangle(r.X + 12, r.Y + 40, Math.Max(0, r.Width - 24), Math.Max(0, r.Height - 50)),
                            p.TextSecondary, TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                    }
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ZeroTheme.ThemeChanged -= _themeHandler;
            }
            base.Dispose(disposing);
        }
    }
}
