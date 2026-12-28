using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using ZeroUI.Core.Theme;
using ZeroUI.WinForms.Base;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Ribbon
{
    public class RibbonStatusItem
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Text { get; set; } = string.Empty;
        public string? BadgeText { get; set; }
        public bool Enabled { get; set; } = true;
        public bool Visible { get; set; } = true;
        public object? Tag { get; set; }
        public event EventHandler? Click;

        internal void RaiseClick() => Click?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Dock-bottom enterprise status bar paired with <see cref="ZRibbon"/>.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Navigation")]
    [Description("Themed bottom status bar with left/right item groups and badge counters.")]
    public class ZRibbonStatusBar : ControlBase
    {
        private readonly List<RibbonStatusItem> _leftItems = new List<RibbonStatusItem>();
        private readonly List<RibbonStatusItem> _rightItems = new List<RibbonStatusItem>();
        private readonly List<(Rectangle Rect, RibbonStatusItem Item)> _hitAreas = new List<(Rectangle, RibbonStatusItem)>();

        public event EventHandler<RibbonStatusItem>? StatusItemClick;

        public ZRibbonStatusBar()
        {
            Dock = DockStyle.Bottom;
            Height = 26;
            DoubleBuffered = true;
        }

        [Browsable(false)]
        public List<RibbonStatusItem> LeftItems => _leftItems;

        [Browsable(false)]
        public List<RibbonStatusItem> RightItems => _rightItems;

        public void SetStatusText(string text)
        {
            var primary = _leftItems.Find(i => i.Id == "status-primary");
            if (primary == null)
            {
                primary = new RibbonStatusItem { Id = "status-primary" };
                _leftItems.Insert(0, primary);
            }
            primary.Text = text ?? string.Empty;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            foreach (var hit in _hitAreas)
            {
                if (hit.Rect.Contains(e.Location) && hit.Item.Enabled)
                {
                    hit.Item.RaiseClick();
                    StatusItemClick?.Invoke(this, hit.Item);
                    return;
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (IsDisposed) return;

            var g = e.Graphics;
            var p = CurrentPalette;
            _hitAreas.Clear();

            using (var bg = new SolidBrush(p.SurfaceElevated))
            using (var border = new Pen(p.Border, 1f))
            {
                g.FillRectangle(bg, ClientRectangle);
                g.DrawLine(border, 0, 0, Width, 0);
            }

            int lx = 8;
            foreach (var item in _leftItems)
            {
                if (item == null || !item.Visible) continue;
                string caption = string.IsNullOrEmpty(item.BadgeText) ? item.Text : $"{item.Text} ({item.BadgeText})";
                int w = Math.Max(24, TextRenderer.MeasureText(g, caption, Font).Width + 12);
                var rect = new Rectangle(lx, 1, w, Math.Max(1, Height - 2));
                _hitAreas.Add((rect, item));
                TextRenderer.DrawText(g, caption, Font, rect, item.Enabled ? p.TextPrimary : p.TextSecondary,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                lx = rect.Right + 6;
            }

            int rx = Width - 8;
            for (int i = _rightItems.Count - 1; i >= 0; i--)
            {
                var item = _rightItems[i];
                if (item == null || !item.Visible) continue;
                string caption = string.IsNullOrEmpty(item.BadgeText) ? item.Text : $"{item.Text} ({item.BadgeText})";
                int w = Math.Max(24, TextRenderer.MeasureText(g, caption, Font).Width + 12);
                rx -= w;
                var rect = new Rectangle(rx, 1, w, Math.Max(1, Height - 2));
                _hitAreas.Add((rect, item));
                TextRenderer.DrawText(g, caption, Font, rect, item.Enabled ? p.TextPrimary : p.TextSecondary,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                rx -= 6;
            }
        }

        protected override void OnThemeChanged(ZeroSkin skin)
        {
            base.OnThemeChanged(skin);
            if (!IsDisposed) Invalidate();
        }
    }
}
