using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using ZeroUI.WinForms.Base;
using ZeroUI.WinForms.Rendering;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Media
{
    public sealed class PaletteSwatchItem
    {
        public Color Color { get; set; }
        public string Label { get; set; } = string.Empty;
        public string Hex => $"#{Color.R:X2}{Color.G:X2}{Color.B:X2}";
        public double Weight { get; set; }
    }

    public sealed class PaletteSwatchClickEventArgs : EventArgs
    {
        public PaletteSwatchClickEventArgs(PaletteSwatchItem item) => Item = item;
        public PaletteSwatchItem Item { get; }
        public bool Handled { get; set; }
    }

    /// <summary>
    /// Dominant color swatch strip with hex readouts and optional click-to-copy (WinForms).
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Media")]
    [Description("Displays dominant image color swatches with hex codes and click-to-copy")]
    public class ZDominantPalette : ControlBase
    {
        private readonly List<PaletteSwatchItem> _swatches = new List<PaletteSwatchItem>();
        private readonly List<Rectangle> _swatchRects = new List<Rectangle>();
        private string _title = "Dominant Palette";
        private bool _allowCopyOnClick = true;
        private bool _isReadOnly;

        public event EventHandler<PaletteSwatchClickEventArgs>? SwatchClicked;
        public event EventHandler<string>? SwatchCopied;
        public event EventHandler? EditValueChanged;

        public ZDominantPalette()
        {
            Size = new Size(340, 86);
            MinimumSize = new Size(120, 54);
            Cursor = Cursors.Hand;
        }

        [Category("Appearance")]
        [DefaultValue("Dominant Palette")]
        public string Title
        {
            get => _title;
            set { _title = value ?? string.Empty; Invalidate(); }
        }

        [Category("Behavior")]
        [DefaultValue(true)]
        public bool AllowCopyOnClick
        {
            get => _allowCopyOnClick;
            set => _allowCopyOnClick = value;
        }

        [Category("Behavior")]
        [DefaultValue(false)]
        public bool IsReadOnly
        {
            get => _isReadOnly;
            set => _isReadOnly = value;
        }

        [Browsable(false)]
        public IReadOnlyList<PaletteSwatchItem> Swatches => _swatches;

        public void SetSwatches(IEnumerable<PaletteSwatchItem>? items)
        {
            _swatches.Clear();
            if (items != null) _swatches.AddRange(items);
            EditValueChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }

        /// <summary>
        /// Extracts top quantized dominant colors from a bitmap using fast bucket sampling.
        /// </summary>
        public void ExtractFromBitmap(Bitmap bitmap, int maxSwatches = 6)
        {
            if (bitmap == null || maxSwatches <= 0) return;
            var buckets = new Dictionary<int, (long r, long g, long b, int count)>();
            int stepX = Math.Max(1, bitmap.Width / 48);
            int stepY = Math.Max(1, bitmap.Height / 48);

            for (int y = 0; y < bitmap.Height; y += stepY)
            {
                for (int x = 0; x < bitmap.Width; x += stepX)
                {
                    var px = bitmap.GetPixel(x, y);
                    int key = ((px.R >> 4) << 8) | ((px.G >> 4) << 4) | (px.B >> 4);
                    if (buckets.TryGetValue(key, out var cur))
                        buckets[key] = (cur.r + px.R, cur.g + px.G, cur.b + px.B, cur.count + 1);
                    else
                        buckets[key] = (px.R, px.G, px.B, 1);
                }
            }

            int total = Math.Max(1, buckets.Values.Sum(v => v.count));
            var items = buckets.Values
                .OrderByDescending(v => v.count)
                .Take(maxSwatches)
                .Select(v => new PaletteSwatchItem
                {
                    Color = Color.FromArgb(255, (int)(v.r / v.count), (int)(v.g / v.count), (int)(v.b / v.count)),
                    Weight = v.count / (double)total
                })
                .ToList();

            SetSwatches(items);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            for (int i = 0; i < _swatchRects.Count && i < _swatches.Count; i++)
            {
                if (_swatchRects[i].Contains(e.Location))
                {
                    var item = _swatches[i];
                    SwatchClicked?.Invoke(this, new PaletteSwatchClickEventArgs(item));
                    if (_allowCopyOnClick && !_isReadOnly)
                    {
                        try { Clipboard.SetText(item.Hex); } catch { /* headless STA guard */ }
                        SwatchCopied?.Invoke(this, item.Hex);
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

            var titleFont = ZeroFontCache.Get("Segoe UI", 8.5f, FontStyle.Bold);
            var hexFont = ZeroFontCache.Get("Consolas", 7.75f, FontStyle.Regular);
            TextRenderer.DrawText(g, _title, titleFont, new Rectangle(8, 4, Width - 16, 18), p.TextSecondary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            _swatchRects.Clear();
            if (_swatches.Count == 0) return;

            int gap = 6;
            int availW = Math.Max(20, Width - 16 - gap * (_swatches.Count - 1));
            int sw = Math.Max(24, availW / _swatches.Count);
            int sh = Math.Max(20, Height - 44);
            int x = 8;

            for (int i = 0; i < _swatches.Count; i++)
            {
                var r = new Rectangle(x, 24, sw, sh);
                _swatchRects.Add(r);
                using (var fill = new SolidBrush(_swatches[i].Color))
                using (var pen = new Pen(p.Border, 1f))
                {
                    g.FillRectangle(fill, r);
                    g.DrawRectangle(pen, r);
                }
                TextRenderer.DrawText(g, _swatches[i].Hex, hexFont, new Rectangle(x - 2, r.Bottom + 2, sw + 4, 14), p.TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix);
                x += sw + gap;
            }
        }
    }
}
