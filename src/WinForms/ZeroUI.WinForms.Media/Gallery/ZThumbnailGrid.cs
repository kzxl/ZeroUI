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
    public sealed class ThumbnailGridItemModel
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Title { get; set; } = string.Empty;
        public Image? Thumbnail { get; set; }
        public bool IsSelected { get; set; }
        public object? Tag { get; set; }
    }

    public sealed class ThumbnailGridItemClickEventArgs : EventArgs
    {
        public ThumbnailGridItemClickEventArgs(ThumbnailGridItemModel item) => Item = item;
        public ThumbnailGridItemModel Item { get; }
    }

    /// <summary>
    /// Multi-column thumbnail gallery grid with selection and empty-state rendering (WinForms).
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Media")]
    [Description("Multi-column media thumbnail gallery grid with selection support")]
    public class ZThumbnailGrid : ControlBase
    {
        private readonly List<ThumbnailGridItemModel> _items = new List<ThumbnailGridItemModel>();
        private readonly List<Rectangle> _itemBounds = new List<Rectangle>();
        private int _thumbnailWidth = 120;
        private int _thumbnailHeight = 96;
        private bool _allowMultiSelect;
        private string _emptyMessage = "No media items";
        private bool _readOnly;
        private int _activeIndex = -1;

        public event EventHandler<ThumbnailGridItemClickEventArgs>? ItemClicked;
        public event EventHandler<object>? ItemRightClicked;
        public event EventHandler<object>? ItemDoubleClicked;
        public event EventHandler<ThumbnailGridItemModel?>? ActiveItemChanged;
        public event EventHandler? SelectionChanged;
        public event EventHandler? EditValueChanged;

        public ZThumbnailGrid()
        {
            Size = new Size(420, 260);
            MinimumSize = new Size(120, 100);
        }

        [Browsable(false)]
        public IList<ThumbnailGridItemModel> Items => _items;

        [Category("Layout")]
        [DefaultValue(120)]
        public int ThumbnailWidth { get => _thumbnailWidth; set { _thumbnailWidth = Math.Max(48, value); Invalidate(); } }

        [Category("Layout")]
        [DefaultValue(96)]
        public int ThumbnailHeight { get => _thumbnailHeight; set { _thumbnailHeight = Math.Max(40, value); Invalidate(); } }

        [Category("Behavior")]
        [DefaultValue(false)]
        public bool AllowMultiSelect { get => _allowMultiSelect; set => _allowMultiSelect = value; }

        [Category("Appearance")]
        [DefaultValue("No media items")]
        public string EmptyMessage { get => _emptyMessage; set { _emptyMessage = value ?? string.Empty; Invalidate(); } }

        [Category("Behavior")]
        [DefaultValue(false)]
        public bool ReadOnly { get => _readOnly; set => _readOnly = value; }

        [Browsable(false)]
        public ThumbnailGridItemModel? ActiveItem => _activeIndex >= 0 && _activeIndex < _items.Count ? _items[_activeIndex] : null;

        public void SetItems(IEnumerable<ThumbnailGridItemModel>? items)
        {
            _items.Clear();
            if (items != null) _items.AddRange(items);
            _activeIndex = -1;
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
                        if (!_allowMultiSelect)
                            for (int j = 0; j < _items.Count; j++) _items[j].IsSelected = false;
                        _items[i].IsSelected = true;
                        _activeIndex = i;
                        ItemClicked?.Invoke(this, new ThumbnailGridItemClickEventArgs(_items[i]));
                        ActiveItemChanged?.Invoke(this, _items[i]);
                        SelectionChanged?.Invoke(this, EventArgs.Empty);
                        EditValueChanged?.Invoke(this, EventArgs.Empty);
                        Invalidate();
                    }
                    return;
                }
            }
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            for (int i = 0; i < _itemBounds.Count && i < _items.Count; i++)
            {
                if (_itemBounds[i].Contains(e.Location))
                {
                    ItemDoubleClicked?.Invoke(this, _items[i]);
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
            var font = ZeroFontCache.Get("Segoe UI", 8.5f, FontStyle.Regular);
            if (_items.Count == 0)
            {
                TextRenderer.DrawText(g, _emptyMessage, font, ClientRectangle, p.TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                return;
            }

            int gap = 8;
            int cols = Math.Max(1, (Width - gap) / (_thumbnailWidth + gap));
            for (int i = 0; i < _items.Count; i++)
            {
                int col = i % cols;
                int row = i / cols;
                var r = new Rectangle(gap + col * (_thumbnailWidth + gap), gap + row * (_thumbnailHeight + gap), _thumbnailWidth, _thumbnailHeight);
                _itemBounds.Add(r);
                var item = _items[i];

                using var cardBg = new SolidBrush(p.SurfaceElevated);
                g.FillRectangle(cardBg, r);
                if (item.Thumbnail != null)
                {
                    g.DrawImage(item.Thumbnail, new Rectangle(r.Left + 2, r.Top + 2, r.Width - 4, Math.Max(12, r.Height - 22)));
                }
                using var pen = new Pen(item.IsSelected || i == _activeIndex ? p.Primary : p.Border, item.IsSelected || i == _activeIndex ? 2f : 1f);
                g.DrawRectangle(pen, r);
                TextRenderer.DrawText(g, item.Title, font, new Rectangle(r.Left + 4, r.Bottom - 18, r.Width - 8, 16), p.TextPrimary, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }
    }
}
