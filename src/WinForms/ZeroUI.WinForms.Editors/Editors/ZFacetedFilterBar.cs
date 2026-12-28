using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using ZeroUI.Core.Theme;
using ZeroUI.Core.Workflow;
using ZeroUI.WinForms.Base;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Editors
{
    /// <summary>
    /// Interactive multi-dimension faceted filter bar rendering selectable pill chips with count badges
    /// and a batch clear action. Mirrors WPF <c>ZFacetedFilterBar</c>.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Editors")]
    [Description("Interactive faceted pill-chip filter bar with count badges and clear action")]
    public class ZFacetedFilterBar : ControlBase
    {
        private readonly List<(Facet Facet, Rectangle Bounds)> _chipRects = new List<(Facet, Rectangle)>();
        private Rectangle _clearRect = Rectangle.Empty;
        private List<Facet> _facets = new List<Facet>();
        private int _hoveredIndex = -1;
        private bool _hoverClear;

        public event EventHandler? FilterChanged;

        public ZFacetedFilterBar()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw, true);
            Size = new Size(560, 40);
            Padding = new Padding(8, 6, 8, 6);
        }

        [Browsable(false)]
        public List<Facet> Facets
        {
            get => _facets;
            set
            {
                _facets = value ?? new List<Facet>();
                Invalidate();
            }
        }

        [Browsable(false)]
        public IReadOnlyList<string> SelectedKeys =>
            _facets.Where(f => f != null && f.IsSelected).Select(f => f.Key).ToList();

        public void ToggleFacet(string key)
        {
            if (string.IsNullOrEmpty(key)) return;
            var facet = _facets.FirstOrDefault(f => f != null && string.Equals(f.Key, key, StringComparison.OrdinalIgnoreCase));
            if (facet == null) return;
            facet.IsSelected = !facet.IsSelected;
            OnFilterChanged(EventArgs.Empty);
            Invalidate();
        }

        public void ClearAll()
        {
            bool any = false;
            foreach (var f in _facets)
            {
                if (f != null && f.IsSelected)
                {
                    f.IsSelected = false;
                    any = true;
                }
            }
            if (any)
            {
                OnFilterChanged(EventArgs.Empty);
                Invalidate();
            }
        }

        protected virtual void OnFilterChanged(EventArgs e) => FilterChanged?.Invoke(this, e);

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int hit = -1;
            for (int i = 0; i < _chipRects.Count; i++)
            {
                if (_chipRects[i].Bounds.Contains(e.Location)) { hit = i; break; }
            }
            bool overClear = !_clearRect.IsEmpty && _clearRect.Contains(e.Location);
            if (hit != _hoveredIndex || overClear != _hoverClear)
            {
                _hoveredIndex = hit;
                _hoverClear = overClear;
                Cursor = (hit >= 0 || overClear) ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoveredIndex != -1 || _hoverClear)
            {
                _hoveredIndex = -1;
                _hoverClear = false;
                Cursor = Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;

            if (!_clearRect.IsEmpty && _clearRect.Contains(e.Location))
            {
                ClearAll();
                return;
            }

            for (int i = 0; i < _chipRects.Count; i++)
            {
                if (_chipRects[i].Bounds.Contains(e.Location))
                {
                    var f = _chipRects[i].Facet;
                    f.IsSelected = !f.IsSelected;
                    OnFilterChanged(EventArgs.Empty);
                    Invalidate();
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
            g.Clear(p.Surface);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            _chipRects.Clear();
            _clearRect = Rectangle.Empty;

            if (_facets.Count == 0)
            {
                TextRenderer.DrawText(g, "No active facets", Font, ClientRectangle, p.TextSecondary,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                return;
            }

            int x = Padding.Left;
            int y = Padding.Top;
            int chipH = Math.Max(24, Height - Padding.Vertical);
            bool anySelected = false;

            for (int i = 0; i < _facets.Count; i++)
            {
                var facet = _facets[i];
                if (facet == null) continue;
                if (facet.IsSelected) anySelected = true;

                string label = string.IsNullOrEmpty(facet.Label) ? facet.Key : facet.Label;
                string caption = facet.Count > 0 ? $"{label} ({facet.Count})" : label;
                Size textSz = TextRenderer.MeasureText(g, caption, Font);
                int chipW = textSz.Width + 20;

                if (x + chipW > Width - Padding.Right - 64 && x > Padding.Left)
                {
                    break;
                }

                var rect = new Rectangle(x, y, chipW, chipH);
                _chipRects.Add((facet, rect));

                bool hovered = i == _hoveredIndex;
                Color bg = facet.IsSelected ? p.Primary : (hovered ? p.Hover : p.SurfaceElevated);
                Color border = facet.IsSelected ? p.Primary : p.Border;
                Color fg = facet.IsSelected ? p.Surface : p.TextPrimary;

                using (var bgBrush = new SolidBrush(bg))
                using (var borderPen = new Pen(border, 1f))
                {
                    g.FillRectangle(bgBrush, rect);
                    g.DrawRectangle(borderPen, rect.X, rect.Y, rect.Width - 1, rect.Height - 1);
                }

                TextRenderer.DrawText(g, caption, Font, rect, fg,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                x += chipW + 6;
            }

            if (anySelected)
            {
                string clearText = "Clear all";
                Size clearSz = TextRenderer.MeasureText(g, clearText, Font);
                _clearRect = new Rectangle(Math.Max(x + 4, Width - Padding.Right - clearSz.Width - 12), y, clearSz.Width + 12, chipH);
                TextRenderer.DrawText(g, clearText, Font, _clearRect,
                    _hoverClear ? p.Danger : p.Primary,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }

        protected override void OnThemeChanged(ZeroSkin skin)
        {
            base.OnThemeChanged(skin);
            if (!IsDisposed) Invalidate();
        }
    }
}
