using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using ZeroUI.Core.Input;
using ZeroUI.Core.Theme;
using ZeroUI.WinForms.Base;
using ZeroUI.WinForms.Icons;
using ZeroUI.WinForms.Rendering;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Editors
{
    /// <summary>
    /// Modern Segmented Control (Pill switcher) for ZeroUI providing clean, compact view and filter switching.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Editors")]
    [DefaultEvent("SelectedIndexChanged")]
    [DefaultProperty("SelectedIndex")]
    [Description("Segmented pill switcher for view and filter options")]
    [ToolboxBitmap(typeof(ZeroIcons), "ZeroSegmented.bmp")]
    public class ZSegmented : ControlBase
    {
        private string[] _items = new[] { "All", "Daily", "Weekly", "Monthly" };
        private readonly SelectionModel<string> _selection = new SelectionModel<string> { WrapAround = false };
        private int _hoveredIndex = -1;

        public event EventHandler? SelectedIndexChanged;

        public ZSegmented()
        {
            Size = new Size(320, 34);
            Font = new Font("Segoe UI", 9f, FontStyle.Regular);
            Cursor = Cursors.Hand;
            BackColor = Color.Transparent;

            _selection.SetSource(() => _items.Length, idx => _items[idx]);
            _selection.SelectIndex(0);
            _selection.SelectionChanged += (s, e) =>
            {
                Invalidate();
                SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
            };

            ZeroUIConfig.CornerStyleChanged += (s, e) =>
            {
                UpdateRegion();
                Invalidate();
            };
            ZeroUIConfig.FontChanged += (s, e) =>
            {
                Font = new Font(ZeroUIConfig.DefaultFont.FontFamily, 9f, FontStyle.Regular);
                UpdateRegion();
                Invalidate();
            };
        }

        protected override void OnThemeChanged(ZeroSkin skin)
        {
            base.OnThemeChanged(skin);
            BackColor = Color.Transparent;
            Invalidate();
        }

        [Browsable(false)]
        public SelectionModel<string> Selection => _selection;

        [Category("Data")]
        public string[] Items
        {
            get => _items;
            set
            {
                _items = value ?? Array.Empty<string>();
                if (_selection.SelectedIndex >= _items.Length)
                {
                    _selection.SelectIndex(Math.Max(0, _items.Length - 1));
                }
                Invalidate();
            }
        }

        [Category("Behavior")]
        [DefaultValue(0)]
        public int SelectedIndex
        {
            get => _selection.SelectedIndex;
            set => _selection.SelectIndex(value);
        }

        [Browsable(false)]
        public string? SelectedItem => _selection.SelectedItem;

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int idx = GetIndexAt(e.X);
            if (_hoveredIndex != idx)
            {
                _hoveredIndex = idx;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hoveredIndex = -1;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            int idx = GetIndexAt(e.X);
            if (idx >= 0 && idx < _items.Length)
            {
                SelectedIndex = idx;
            }
        }

        private int GetIndexAt(int x)
        {
            if (_items.Length == 0) return -1;
            int itemW = (Width - 4) / _items.Length;
            if (itemW <= 0) return -1;
            int idx = (x - 2) / itemW;
            return Math.Max(0, Math.Min(_items.Length - 1, idx));
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateRegion();
            Invalidate();
        }

        private void UpdateRegion()
        {
            if (Region != null) Region = null;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            var oldSmoothing = g.SmoothingMode;
            var oldPixelOffset = g.PixelOffsetMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            var palette = CurrentPalette;
            int effRadius = ZeroUIConfig.GetEffectiveRadius(6);

            // 1. Draw Track Background & Border strictly inside ClientRectangle
            PaintHelper.DrawRoundedSurface(g, new Rectangle(0, 0, Width, Height), effRadius, palette.HeaderBackground, palette.Border, 1f);

            if (_items.Length == 0)
            {
                g.PixelOffsetMode = oldPixelOffset;
                g.SmoothingMode = oldSmoothing;
                return;
            }

            float itemW = (float)(Width - 4) / _items.Length;
            float itemH = Math.Max(1f, Height - 4f);

            // 2. Draw Active Pill
            if (SelectedIndex >= 0 && SelectedIndex < _items.Length)
            {
                var pillRect = new RectangleF(2.5f + (SelectedIndex * itemW), 2.5f, Math.Max(1f, itemW - 1f), Math.Max(1f, itemH - 1f));
                float effPillRadius = Math.Max(0f, ZeroUIConfig.GetEffectiveRadius(5) - 0.5f);
                using (var pillPath = CreateRoundedRectangleF(pillRect, effPillRadius))
                {
                    using var pillBrush = new SolidBrush(palette.Surface);
                    g.FillPath(pillBrush, pillPath);

                    using var shadowPen = new Pen(palette.Border, 1f);
                    g.DrawPath(shadowPen, pillPath);
                }
            }

            g.PixelOffsetMode = oldPixelOffset;
            g.SmoothingMode = oldSmoothing;

            // 3. Draw Item Texts (using cached bold font)
            for (int i = 0; i < _items.Length; i++)
            {
                Rectangle itemRect = new Rectangle((int)(2 + (i * itemW)), 2, (int)itemW, (int)itemH);
                bool isSelected = (i == SelectedIndex);
                Color textColor = isSelected ? palette.TextPrimary : palette.TextSecondary;
                Font itemFont = isSelected ? ZeroFontCache.Get(Font.FontFamily.Name, Font.Size, FontStyle.Bold) : Font;

                TextRenderer.DrawText(
                    g,
                    _items[i],
                    itemFont,
                    itemRect,
                    textColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }
        }

        private static GraphicsPath CreateRoundedRectangle(Rectangle rect, int radius) =>
            ZeroUIConfig.CreateRoundedRectangle(rect, radius);

        private static GraphicsPath CreateRoundedRectangleF(RectangleF rect, float radius) =>
            ZeroUIConfig.CreateRoundedRectangleF(rect, radius);
    }

}
