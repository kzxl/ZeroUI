using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using ZeroUI.Core.AiMl;
using ZeroUI.Core.Icons;
using ZeroUI.Core.Theme;
using ZeroUI.WinForms.Base;
using ZeroUI.WinForms.Icons;
using ZeroUI.WinForms.Rendering;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Overlays
{
    /// <summary>
    /// Single-HWND owner-drawn overlay for reviewing AI-proposed before/after changes.
    /// Supports per-item Accept/Reject, bulk Accept All / Reject All, Apply, and Dismiss.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - AI & Agents")]
    [Description("Inline before/after diff review overlay for AI-proposed edits")]
    public class ZAiDiffReviewOverlay : ControlBase
    {
        private const int HeaderHeight = 48;
        private const int FooterHeight = 46;
        private const int RowHeight = 58;

        private readonly List<AiDiffItem> _items = new List<AiDiffItem>();
        private readonly List<(Rectangle AcceptRect, Rectangle RejectRect)> _rowButtons = new List<(Rectangle, Rectangle)>();
        private string _title = "AI Diff Review";
        private int _scrollOffset;

        private Rectangle _acceptAllRect;
        private Rectangle _rejectAllRect;
        private Rectangle _applyRect;
        private Rectangle _dismissRect;

        public event EventHandler<AiDiffItem>? ItemStatusChanged;
        public event EventHandler<IReadOnlyList<AiDiffItem>>? ApplyRequested;
        public event EventHandler? DismissRequested;

        public ZAiDiffReviewOverlay()
        {
            Size = new Size(480, 340);
            MinimumSize = new Size(320, 160);
            TabStop = true;
        }

        protected override bool DrawKeyboardFocusRing => true;

        [Category("Appearance")]
        [DefaultValue("AI Diff Review")]
        public string Title
        {
            get => _title;
            set { _title = value ?? string.Empty; Invalidate(); }
        }

        [Browsable(false)]
        public IList<AiDiffItem> Items => _items;

        public void SetItems(IEnumerable<AiDiffItem>? items)
        {
            _items.Clear();
            if (items != null)
            {
                _items.AddRange(items);
            }
            _scrollOffset = 0;
            Invalidate();
        }

        public void AcceptAll()
        {
            SetAllStatus(AiDiffStatus.Accepted);
        }

        public void RejectAll()
        {
            SetAllStatus(AiDiffStatus.Rejected);
        }

        public bool SetItemStatus(string itemId, AiDiffStatus status)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                if (string.Equals(_items[i].Id, itemId, StringComparison.Ordinal))
                {
                    _items[i].Status = status;
                    ItemStatusChanged?.Invoke(this, _items[i]);
                    Invalidate();
                    return true;
                }
            }
            return false;
        }

        public void Apply()
        {
            var accepted = new List<AiDiffItem>();
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].Status == AiDiffStatus.Accepted)
                {
                    accepted.Add(_items[i]);
                }
            }
            ApplyRequested?.Invoke(this, accepted);
        }

        public void Dismiss() => DismissRequested?.Invoke(this, EventArgs.Empty);

        public void RefreshView() => Invalidate();

        private void SetAllStatus(AiDiffStatus status)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                _items[i].Status = status;
                ItemStatusChanged?.Invoke(this, _items[i]);
            }
            Invalidate();
        }

        protected override void OnThemeChanged(ZeroSkin skin)
        {
            base.OnThemeChanged(skin);
            Invalidate();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            int delta = e.Delta > 0 ? -40 : 40;
            int maxScroll = Math.Max(0, (_items.Count * RowHeight + 12) - Math.Max(0, Height - HeaderHeight - FooterHeight));
            _scrollOffset = Math.Max(0, Math.Min(maxScroll, _scrollOffset + delta));
            Invalidate();
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left) return;
            Focus();

            if (!_acceptAllRect.IsEmpty && _acceptAllRect.Contains(e.Location)) { AcceptAll(); return; }
            if (!_rejectAllRect.IsEmpty && _rejectAllRect.Contains(e.Location)) { RejectAll(); return; }
            if (!_applyRect.IsEmpty && _applyRect.Contains(e.Location)) { Apply(); return; }
            if (!_dismissRect.IsEmpty && _dismissRect.Contains(e.Location)) { Dismiss(); return; }

            for (int i = 0; i < _rowButtons.Count && i < _items.Count; i++)
            {
                if (_rowButtons[i].AcceptRect.Contains(e.Location))
                {
                    _items[i].Status = AiDiffStatus.Accepted;
                    ItemStatusChanged?.Invoke(this, _items[i]);
                    Invalidate();
                    return;
                }
                if (_rowButtons[i].RejectRect.Contains(e.Location))
                {
                    _items[i].Status = AiDiffStatus.Rejected;
                    ItemStatusChanged?.Invoke(this, _items[i]);
                    Invalidate();
                    return;
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            var palette = CurrentPalette;
            using (var bgBrush = new SolidBrush(palette.CardBackground))
            using (var borderPen = new Pen(palette.Border, 1f))
            {
                g.FillRectangle(bgBrush, ClientRectangle);
                g.DrawRectangle(borderPen, 0, 0, Math.Max(0, Width - 1), Math.Max(0, Height - 1));
            }

            DrawHeader(g, palette);
            DrawRows(g, palette);
            DrawFooter(g, palette);
        }

        private void DrawHeader(Graphics g, ZeroThemePalette palette)
        {
            using (var bg = new SolidBrush(palette.SurfaceElevated))
            using (var div = new Pen(palette.Divider, 1f))
            {
                g.FillRectangle(bg, 1, 1, Math.Max(0, Width - 2), HeaderHeight - 1);
                g.DrawLine(div, 1, HeaderHeight, Width - 2, HeaderHeight);
            }

            int accepted = 0, rejected = 0;
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].Status == AiDiffStatus.Accepted) accepted++;
                else if (_items[i].Status == AiDiffStatus.Rejected) rejected++;
            }
            int pending = _items.Count - accepted - rejected;

            var titleFont = ZeroFontCache.Get("Segoe UI", 9.5f, FontStyle.Bold);
            var countFont = ZeroFontCache.Get("Segoe UI", 8f, FontStyle.Regular);

            TextRenderer.DrawText(g, _title, titleFont, new Rectangle(12, 6, Math.Max(20, Width - 24), 20),
                palette.TextPrimary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, $"{accepted} accepted  |  {pending} pending  |  {rejected} rejected", countFont,
                new Rectangle(12, 26, Math.Max(20, Width - 24), 16), palette.TextSecondary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        private void DrawRows(Graphics g, ZeroThemePalette palette)
        {
            _rowButtons.Clear();
            var body = new Rectangle(1, HeaderHeight + 1, Math.Max(0, Width - 2), Math.Max(0, Height - HeaderHeight - FooterHeight - 2));
            if (body.Height <= 0 || body.Width <= 0) return;

            var oldClip = g.Clip;
            g.SetClip(body);

            if (_items.Count == 0)
            {
                ZeroVectorIcons.Draw(g, IconKey.Info, new RectangleF(body.X + 14, body.Y + 18, 16, 16), palette.TextMuted);
                TextRenderer.DrawText(g, "No proposed changes to review.", ZeroFontCache.Get("Segoe UI", 9f, FontStyle.Regular),
                    new Rectangle(body.X + 38, body.Y + 14, Math.Max(20, body.Width - 52), 24),
                    palette.TextMuted, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                g.Clip = oldClip;
                return;
            }

            var pathFont = ZeroFontCache.Get("Segoe UI", 8.5f, FontStyle.Bold);
            var valFont = ZeroFontCache.Get("Segoe UI", 8f, FontStyle.Regular);
            var btnFont = ZeroFontCache.Get("Segoe UI", 7.5f, FontStyle.Bold);

            int y = body.Y + 6 - _scrollOffset;
            for (int i = 0; i < _items.Count; i++)
            {
                var item = _items[i];
                var rowRect = new Rectangle(body.X + 8, y, Math.Max(20, body.Width - 16), RowHeight - 4);
                var rejRect = new Rectangle(rowRect.Right - 64, rowRect.Y + 14, 56, 26);
                var accRect = new Rectangle(rejRect.X - 62, rowRect.Y + 14, 56, 26);
                _rowButtons.Add((accRect, rejRect));

                if (rowRect.Bottom >= body.Y && rowRect.Top <= body.Bottom)
                {
                    Color border = item.Status switch
                    {
                        AiDiffStatus.Accepted => palette.Success,
                        AiDiffStatus.Rejected => palette.Danger,
                        _ => palette.BorderSubtle
                    };

                    using (var path = ZeroUIConfig.CreateRoundedRectangle(rowRect, 4))
                    using (var bg = new SolidBrush(palette.Surface))
                    using (var pen = new Pen(border, 1f))
                    {
                        g.FillPath(bg, path);
                        g.DrawPath(pen, path);
                    }

                    int textW = Math.Max(20, accRect.X - rowRect.X - 18);
                    TextRenderer.DrawText(g, item.TargetPath, pathFont, new Rectangle(rowRect.X + 10, rowRect.Y + 6, textW, 18),
                        palette.TextPrimary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                    string diffLine = $"{item.BeforeValue ?? "(empty)"}  ->  {item.AfterValue ?? "(empty)"}";
                    TextRenderer.DrawText(g, diffLine, valFont, new Rectangle(rowRect.X + 10, rowRect.Y + 28, textW, 18),
                        palette.TextSecondary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                    DrawMiniButton(g, accRect, "Accept", btnFont,
                        item.Status == AiDiffStatus.Accepted ? palette.Success : palette.Surface,
                        item.Status == AiDiffStatus.Accepted ? palette.OnSuccess : palette.Success,
                        palette.Success);
                    DrawMiniButton(g, rejRect, "Reject", btnFont,
                        item.Status == AiDiffStatus.Rejected ? palette.Danger : palette.Surface,
                        item.Status == AiDiffStatus.Rejected ? palette.OnDanger : palette.Danger,
                        palette.Danger);
                }

                y += RowHeight;
            }

            g.Clip = oldClip;
        }

        private void DrawFooter(Graphics g, ZeroThemePalette palette)
        {
            int top = Height - FooterHeight;
            using (var bg = new SolidBrush(palette.SurfaceElevated))
            using (var div = new Pen(palette.Divider, 1f))
            {
                g.FillRectangle(bg, 1, top, Math.Max(0, Width - 2), FooterHeight - 1);
                g.DrawLine(div, 1, top, Width - 2, top);
            }

            var font = ZeroFontCache.Get("Segoe UI", 8f, FontStyle.Bold);
            int btnY = top + (FooterHeight - 28) / 2;

            _acceptAllRect = new Rectangle(12, btnY, 78, 28);
            _rejectAllRect = new Rectangle(96, btnY, 74, 28);
            _dismissRect = new Rectangle(Math.Max(180, Width - 82), btnY, 70, 28);
            _applyRect = new Rectangle(Math.Max(180, _dismissRect.X - 78), btnY, 72, 28);

            DrawMiniButton(g, _acceptAllRect, "Accept All", font, palette.Surface, palette.TextPrimary, palette.Border);
            DrawMiniButton(g, _rejectAllRect, "Reject All", font, palette.Surface, palette.TextPrimary, palette.Border);
            DrawMiniButton(g, _applyRect, "Apply", font, palette.Primary, palette.OnPrimary, palette.Primary);
            DrawMiniButton(g, _dismissRect, "Dismiss", font, palette.Surface, palette.TextSecondary, palette.Border);
        }

        private static void DrawMiniButton(Graphics g, Rectangle rect, string text, Font font, Color bg, Color fg, Color border)
        {
            using (var path = ZeroUIConfig.CreateRoundedRectangle(rect, 4))
            using (var brush = new SolidBrush(bg))
            using (var pen = new Pen(border, 1f))
            {
                g.FillPath(brush, path);
                g.DrawPath(pen, path);
            }
            TextRenderer.DrawText(g, text, font, rect, fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }
}
