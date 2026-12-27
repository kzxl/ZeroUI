using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using ZeroUI.WinForms.Base;
using ZeroUI.WinForms.Rendering;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Media
{
    public sealed class FilmstripItemModel
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Title { get; set; } = string.Empty;
        public Image? Thumbnail { get; set; }
        public bool IsSelected { get; set; }
        public object? Tag { get; set; }
    }

    public sealed class FilmstripItemClickEventArgs : EventArgs
    {
        public FilmstripItemClickEventArgs(FilmstripItemModel item) => Item = item;
        public FilmstripItemModel Item { get; }
    }

    /// <summary>
    /// Horizontal scrollable thumbnail filmstrip with active selection indicator (WinForms).
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Media")]
    [Description("Horizontal filmstrip scroller for media frames and thumbnails")]
    public class ZFilmstripScroller : ControlBase
    {
        private readonly List<FilmstripItemModel> _items = new List<FilmstripItemModel>();
        private readonly List<Rectangle> _itemBounds = new List<Rectangle>();
        private int _itemWidth = 96;
        private int _itemHeight = 72;
        private int _scrollOffset;
        private int _activeIndex = -1;
        private bool _allowMultiSelect;
        private bool _readOnly;

        public event EventHandler<FilmstripItemClickEventArgs>? ItemClicked;
        public event EventHandler<FilmstripItemModel>? ItemRightClicked;
        public event EventHandler<FilmstripItemModel?>? ActiveItemChanged;
        public event EventHandler? SelectionChanged;
        public event EventHandler? EditValueChanged;

        public ZFilmstripScroller()
        {
            Size = new Size(460, 96);
            MinimumSize = new Size(120, 64);
        }

        [Browsable(false)]
        public IList<FilmstripItemModel> Items => _items;

        [Category("Layout")]
        [DefaultValue(96)]
        public int ItemWidth { get => _itemWidth; set { _itemWidth = Math.Max(32, value); Invalidate(); } }

        [Category("Layout")]
        [DefaultValue(72)]
        public int ItemHeight { get => _itemHeight; set { _itemHeight = Math.Max(24, value); Invalidate(); } }

        [Category("Behavior")]
        [DefaultValue(false)]
        public bool AllowMultiSelect { get => _allowMultiSelect; set => _allowMultiSelect = value; }

        [Category("Behavior")]
        [DefaultValue(false)]
        public bool ReadOnly { get => _readOnly; set => _readOnly = value; }

        [Browsable(false)]
        public FilmstripItemModel? ActiveItem => _activeIndex >= 0 && _activeIndex < _items.Count ? _items[_activeIndex] : null;

        public void AddItem(FilmstripItemModel item)
        {
            if (item == null) return;
            _items.Add(item);
            Invalidate();
        }

        public void ClearItems()
        {
            _items.Clear();
            _activeIndex = -1;
            _scrollOffset = 0;
            Invalidate();
        }

        public void SelectIndex(int index)
        {
            if (index < 0 || index >= _items.Count) return;
            if (!_allowMultiSelect)
            {
                for (int i = 0; i < _items.Count; i++) _items[i].IsSelected = false;
            }
            _items[index].IsSelected = true;
            _activeIndex = index;
            ActiveItemChanged?.Invoke(this, _items[index]);
            SelectionChanged?.Invoke(this, EventArgs.Empty);
            EditValueChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            int totalW = _items.Count * (_itemWidth + 6);
            int maxScroll = Math.Max(0, totalW - Width + 12);
            _scrollOffset = Math.Max(0, Math.Min(maxScroll, _scrollOffset - e.Delta / 2));
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            for (int i = 0; i < _itemBounds.Count && i < _items.Count; i++)
            {
                if (_itemBounds[i].Contains(e.Location))
                {
                    if (e.Button == MouseButtons.Right)
                    {
                        ItemRightClicked?.Invoke(this, _items[i]);
                    }
                    else if (!_readOnly)
                    {
                        SelectIndex(i);
                        ItemClicked?.Invoke(this, new FilmstripItemClickEventArgs(_items[i]));
                    }
                    return;
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var p = ZeroTheme.Colors;

            using (var bg = new SolidBrush(p.Surface))
            using (var border = new Pen(p.Border, 1f))
            {
                g.FillRectangle(bg, 0, 0, Width - 1, Height - 1);
                g.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
            }

            _itemBounds.Clear();
            int x = 8 - _scrollOffset;
            int y = Math.Max(4, (Height - _itemHeight) / 2);
            var font = ZeroFontCache.Get("Segoe UI", 7.75f, FontStyle.Regular);

            for (int i = 0; i < _items.Count; i++)
            {
                var r = new Rectangle(x, y, _itemWidth, _itemHeight);
                _itemBounds.Add(r);
                if (r.Right >= 0 && r.Left <= Width)
                {
                    var item = _items[i];
                    using var cardBg = new SolidBrush(p.SurfaceElevated);
                    g.FillRectangle(cardBg, r);
                    if (item.Thumbnail != null) g.DrawImage(item.Thumbnail, r);
                    using var pen = new Pen(item.IsSelected || i == _activeIndex ? p.Primary : p.Border, item.IsSelected || i == _activeIndex ? 2f : 1f);
                    g.DrawRectangle(pen, r);
                    if (!string.IsNullOrEmpty(item.Title))
                    {
                        var labelRect = new Rectangle(r.Left + 2, r.Bottom - 16, r.Width - 4, 15);
                        using var labelBg = new SolidBrush(Color.FromArgb(170, p.Surface));
                        g.FillRectangle(labelBg, labelRect);
                        TextRenderer.DrawText(g, item.Title, font, labelRect, p.TextPrimary, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                    }
                }
                x += _itemWidth + 6;
            }
        }
    }
}
