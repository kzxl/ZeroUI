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

namespace ZeroUI.WinForms.Documents
{
    /// <summary>
    /// Single-HWND owner-drawn inspector for AI agent execution traces.
    /// Displays step timeline, tool calls, latency/token totals, and inline Human-in-the-Loop Approve/Reject controls.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - AI & Agents")]
    [Description("Inspects agent execution steps, telemetry totals, and inline approval gates")]
    public class ZAgentRunInspector : ControlBase
    {
        private const int HeaderHeight = 52;
        private const int FooterHeight = 46;
        private const int RowBaseHeight = 52;
        private const int RowDetailExtra = 26;

        private AgentRunTrace? _trace;
        private int _selectedIndex = -1;
        private int _hoveredIndex = -1;
        private int _scrollOffset;
        private readonly List<Rectangle> _rowBounds = new List<Rectangle>();
        private Rectangle _approveRect;
        private Rectangle _rejectRect;
        private bool _approveHovered;
        private bool _rejectHovered;

        public event EventHandler<AgentRunStep>? StepSelected;
        public event EventHandler<AgentRunStep>? StepApproved;
        public event EventHandler<AgentRunStep>? StepRejected;

        public ZAgentRunInspector()
        {
            Size = new Size(420, 320);
            MinimumSize = new Size(240, 140);
            TabStop = true;
        }

        protected override bool DrawKeyboardFocusRing => true;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public AgentRunTrace? Trace
        {
            get => _trace;
            set
            {
                _trace = value;
                _selectedIndex = -1;
                _hoveredIndex = -1;
                _scrollOffset = 0;
                Invalidate();
            }
        }

        [Browsable(false)]
        public int SelectedStepIndex => _selectedIndex;

        public void RefreshView() => Invalidate();

        public bool ApprovePendingStep(string? note = null)
        {
            var pending = _trace?.PendingApprovalStep;
            if (pending == null || !_trace!.ApproveStep(pending.Id, note)) return false;
            StepApproved?.Invoke(this, pending);
            Invalidate();
            return true;
        }

        public bool RejectPendingStep(string? note = null)
        {
            var pending = _trace?.PendingApprovalStep;
            if (pending == null || !_trace!.RejectStep(pending.Id, note)) return false;
            StepRejected?.Invoke(this, pending);
            Invalidate();
            return true;
        }

        protected override void OnThemeChanged(ZeroSkin skin)
        {
            base.OnThemeChanged(skin);
            Invalidate();
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (_trace == null || _trace.Steps.Count == 0) return;

            int delta = e.Delta > 0 ? -36 : 36;
            int maxScroll = Math.Max(0, MeasureContentHeight() - GetBodyBounds().Height);
            _scrollOffset = Math.Max(0, Math.Min(maxScroll, _scrollOffset + delta));
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool dirty = false;

            bool newApproveHover = !_approveRect.IsEmpty && _approveRect.Contains(e.Location);
            bool newRejectHover = !_rejectRect.IsEmpty && _rejectRect.Contains(e.Location);
            if (newApproveHover != _approveHovered || newRejectHover != _rejectHovered)
            {
                _approveHovered = newApproveHover;
                _rejectHovered = newRejectHover;
                dirty = true;
            }

            int newHover = -1;
            for (int i = 0; i < _rowBounds.Count; i++)
            {
                if (_rowBounds[i].Contains(e.Location))
                {
                    newHover = i;
                    break;
                }
            }

            if (newHover != _hoveredIndex)
            {
                _hoveredIndex = newHover;
                dirty = true;
            }

            Cursor = (newApproveHover || newRejectHover || newHover >= 0) ? Cursors.Hand : Cursors.Default;
            if (dirty) Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoveredIndex != -1 || _approveHovered || _rejectHovered)
            {
                _hoveredIndex = -1;
                _approveHovered = false;
                _rejectHovered = false;
                Cursor = Cursors.Default;
                Invalidate();
            }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button != MouseButtons.Left) return;

            Focus();

            if (!_approveRect.IsEmpty && _approveRect.Contains(e.Location))
            {
                ApprovePendingStep();
                return;
            }

            if (!_rejectRect.IsEmpty && _rejectRect.Contains(e.Location))
            {
                RejectPendingStep();
                return;
            }

            if (_trace == null) return;
            for (int i = 0; i < _rowBounds.Count; i++)
            {
                if (_rowBounds[i].Contains(e.Location) && i < _trace.Steps.Count)
                {
                    _selectedIndex = i;
                    StepSelected?.Invoke(this, _trace.Steps[i]);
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
            var outer = new Rectangle(0, 0, Math.Max(0, Width - 1), Math.Max(0, Height - 1));

            using (var bgBrush = new SolidBrush(palette.CardBackground))
            using (var borderPen = new Pen(palette.Border, 1f))
            {
                g.FillRectangle(bgBrush, ClientRectangle);
                g.DrawRectangle(borderPen, outer);
            }

            DrawHeader(g, palette);

            bool hasPending = _trace?.PendingApprovalStep != null;
            var bodyBounds = GetBodyBounds();
            DrawSteps(g, palette, bodyBounds);

            if (hasPending)
            {
                DrawApprovalFooter(g, palette);
            }
            else
            {
                _approveRect = Rectangle.Empty;
                _rejectRect = Rectangle.Empty;
            }
        }

        private void DrawHeader(Graphics g, ZeroThemePalette palette)
        {
            var headerRect = new Rectangle(1, 1, Math.Max(0, Width - 2), HeaderHeight - 1);
            using (var headerBrush = new SolidBrush(palette.SurfaceElevated))
            using (var divPen = new Pen(palette.Divider, 1f))
            {
                g.FillRectangle(headerBrush, headerRect);
                g.DrawLine(divPen, 1, HeaderHeight, Width - 2, HeaderHeight);
            }

            string title = _trace?.Title ?? "No Active Agent Run";
            string meta = _trace == null
                ? "Attach an AgentRunTrace to inspect steps."
                : $"{_trace.Steps.Count} steps  |  {_trace.TotalTokens:N0} tok  |  {_trace.TotalLatencyMs:N0} ms";

            var titleFont = ZeroFontCache.Get("Segoe UI", 9.5f, FontStyle.Bold);
            var metaFont = ZeroFontCache.Get("Segoe UI", 8f, FontStyle.Regular);

            TextRenderer.DrawText(
                g,
                title,
                titleFont,
                new Rectangle(12, 8, Math.Max(20, Width - 128), 20),
                palette.TextPrimary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            TextRenderer.DrawText(
                g,
                meta,
                metaFont,
                new Rectangle(12, 28, Math.Max(20, Width - 24), 18),
                palette.TextSecondary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            if (_trace != null)
            {
                DrawStatusBadge(g, palette, _trace.Status);
            }
        }

        private void DrawStatusBadge(Graphics g, ZeroThemePalette palette, AgentRunStatus status)
        {
            (Color bg, Color fg, string label) = status switch
            {
                AgentRunStatus.Completed => (palette.Success, palette.OnSuccess, "Completed"),
                AgentRunStatus.WaitingApproval => (palette.Warning, palette.OnWarning, "Approval"),
                AgentRunStatus.Failed => (palette.Danger, palette.OnDanger, "Failed"),
                AgentRunStatus.Cancelled => (palette.BgDisabled, palette.TextMuted, "Cancelled"),
                AgentRunStatus.Running => (palette.Info, palette.OnInfo, "Running"),
                _ => (palette.BgDisabled, palette.TextMuted, "Idle")
            };

            var badgeFont = ZeroFontCache.Get("Segoe UI", 7.5f, FontStyle.Bold);
            int badgeW = Math.Max(70, TextRenderer.MeasureText(g, label, badgeFont).Width + 14);
            var badgeRect = new Rectangle(Math.Max(12, Width - badgeW - 12), 10, badgeW, 20);

            using (var path = ZeroUIConfig.CreateRoundedRectangle(badgeRect, 4))
            using (var brush = new SolidBrush(bg))
            {
                g.FillPath(brush, path);
            }

            TextRenderer.DrawText(
                g,
                label,
                badgeFont,
                badgeRect,
                fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        private void DrawSteps(Graphics g, ZeroThemePalette palette, Rectangle bodyBounds)
        {
            _rowBounds.Clear();
            if (bodyBounds.Height <= 0 || bodyBounds.Width <= 0) return;

            var oldClip = g.Clip;
            g.SetClip(bodyBounds);

            if (_trace == null || _trace.Steps.Count == 0)
            {
                ZeroVectorIcons.Draw(g, IconKey.Info, new RectangleF(bodyBounds.X + 14, bodyBounds.Y + 18, 16, 16), palette.TextMuted);
                TextRenderer.DrawText(
                    g,
                    "No execution steps recorded yet.",
                    ZeroFontCache.Get("Segoe UI", 9f, FontStyle.Regular),
                    new Rectangle(bodyBounds.X + 38, bodyBounds.Y + 14, Math.Max(20, bodyBounds.Width - 52), 24),
                    palette.TextMuted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                g.Clip = oldClip;
                return;
            }

            var titleFont = ZeroFontCache.Get("Segoe UI", 8.75f, FontStyle.Bold);
            var detailFont = ZeroFontCache.Get("Segoe UI", 8f, FontStyle.Regular);
            var metaFont = ZeroFontCache.Get("Segoe UI", 7.5f, FontStyle.Regular);

            int y = bodyBounds.Y + 6 - _scrollOffset;
            for (int i = 0; i < _trace.Steps.Count; i++)
            {
                var step = _trace.Steps[i];
                bool hasDetail = !string.IsNullOrWhiteSpace(step.Detail);
                int rowH = hasDetail ? RowBaseHeight + RowDetailExtra : RowBaseHeight;
                var rowRect = new Rectangle(bodyBounds.X + 8, y, Math.Max(20, bodyBounds.Width - 16), rowH - 4);
                _rowBounds.Add(rowRect);

                if (rowRect.Bottom >= bodyBounds.Y && rowRect.Top <= bodyBounds.Bottom)
                {
                    bool selected = i == _selectedIndex;
                    bool hovered = i == _hoveredIndex;

                    Color rowBg = selected ? Color.FromArgb(26, palette.Primary) : (hovered ? palette.Hover : palette.Surface);
                    Color rowBorder = selected ? palette.Primary : palette.BorderSubtle;

                    using (var path = ZeroUIConfig.CreateRoundedRectangle(rowRect, 4))
                    using (var bgBrush = new SolidBrush(rowBg))
                    using (var pen = new Pen(rowBorder, 1f))
                    {
                        g.FillPath(bgBrush, path);
                        g.DrawPath(pen, path);
                    }

                    (IconKey icon, Color iconColor) = ResolveStepVisual(step, palette);
                    ZeroVectorIcons.Draw(g, icon, new RectangleF(rowRect.X + 10, rowRect.Y + 12, 16, 16), iconColor);

                    string rightMeta = step.LatencyMs > 0 || step.TokensUsed > 0
                        ? $"{step.LatencyMs:N0} ms · {step.TokensUsed:N0} tok"
                        : step.Kind.ToString();

                    int metaW = Math.Min(130, TextRenderer.MeasureText(g, rightMeta, metaFont).Width + 8);
                    var titleRect = new Rectangle(rowRect.X + 34, rowRect.Y + 8, Math.Max(20, rowRect.Width - metaW - 46), 18);
                    TextRenderer.DrawText(g, step.Title, titleFont, titleRect, palette.TextPrimary,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                    var metaRect = new Rectangle(rowRect.Right - metaW - 8, rowRect.Y + 8, metaW, 18);
                    TextRenderer.DrawText(g, rightMeta, metaFont, metaRect, palette.TextMuted,
                        TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                    string subLine = !string.IsNullOrEmpty(step.ToolName)
                        ? $"Tool: {step.ToolName}"
                        : (step.Approved.HasValue ? (step.Approved.Value ? "Approved" : "Rejected") : step.Kind.ToString());
                    TextRenderer.DrawText(g, subLine, metaFont, new Rectangle(rowRect.X + 34, rowRect.Y + 26, Math.Max(20, rowRect.Width - 46), 16),
                        palette.TextSecondary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                    if (hasDetail)
                    {
                        var detailRect = new Rectangle(rowRect.X + 34, rowRect.Y + 44, Math.Max(20, rowRect.Width - 46), 24);
                        TextRenderer.DrawText(g, step.Detail!, detailFont, detailRect, palette.TextMuted,
                            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                    }
                }

                y += rowH;
            }

            g.Clip = oldClip;
        }

        private void DrawApprovalFooter(Graphics g, ZeroThemePalette palette)
        {
            int top = Height - FooterHeight;
            using (var bgBrush = new SolidBrush(palette.SurfaceElevated))
            using (var divPen = new Pen(palette.Divider, 1f))
            {
                g.FillRectangle(bgBrush, 1, top, Math.Max(0, Width - 2), FooterHeight - 1);
                g.DrawLine(divPen, 1, top, Width - 2, top);
            }

            var btnFont = ZeroFontCache.Get("Segoe UI", 8.5f, FontStyle.Bold);
            int btnH = 28;
            int btnY = top + (FooterHeight - btnH) / 2;

            _rejectRect = new Rectangle(Math.Max(12, Width - 96), btnY, 84, btnH);
            _approveRect = new Rectangle(Math.Max(12, _rejectRect.X - 92), btnY, 84, btnH);

            using (var appPath = ZeroUIConfig.CreateRoundedRectangle(_approveRect, 4))
            using (var appBrush = new SolidBrush(_approveHovered ? palette.PrimaryHover : palette.Success))
            {
                g.FillPath(appBrush, appPath);
            }
            TextRenderer.DrawText(g, "Approve", btnFont, _approveRect, palette.OnSuccess,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            using (var rejPath = ZeroUIConfig.CreateRoundedRectangle(_rejectRect, 4))
            using (var rejBrush = new SolidBrush(_rejectHovered ? palette.Danger : palette.Surface))
            using (var rejPen = new Pen(palette.Danger, 1f))
            {
                g.FillPath(rejBrush, rejPath);
                g.DrawPath(rejPen, rejPath);
            }
            TextRenderer.DrawText(g, "Reject", btnFont, _rejectRect, _rejectHovered ? palette.OnDanger : palette.Danger,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            TextRenderer.DrawText(
                g,
                "Awaiting approval",
                ZeroFontCache.Get("Segoe UI", 8f, FontStyle.Bold),
                new Rectangle(12, top, Math.Max(10, _approveRect.X - 18), FooterHeight),
                palette.Warning,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        private static (IconKey icon, Color color) ResolveStepVisual(AgentRunStep step, ZeroThemePalette palette)
        {
            if (step.RequiresApproval && !step.Approved.HasValue) return (IconKey.Warning, palette.Warning);
            if (step.Approved == false) return (IconKey.Close, palette.Danger);

            return step.Kind switch
            {
                AgentRunStepKind.Completed => (IconKey.Success, palette.Success),
                AgentRunStepKind.Failed => (IconKey.Error, palette.Danger),
                AgentRunStepKind.ToolCall => (IconKey.Settings, palette.Info),
                AgentRunStepKind.ToolResult => (IconKey.Document, palette.Primary),
                AgentRunStepKind.ApprovalWait => (IconKey.Warning, palette.Warning),
                _ => (IconKey.Info, palette.TextSecondary)
            };
        }

        private Rectangle GetBodyBounds()
        {
            bool hasPending = _trace?.PendingApprovalStep != null;
            int bottomPad = hasPending ? FooterHeight + 1 : 1;
            return new Rectangle(1, HeaderHeight + 1, Math.Max(0, Width - 2), Math.Max(0, Height - HeaderHeight - bottomPad));
        }

        private int MeasureContentHeight()
        {
            if (_trace == null) return 0;
            int total = 12;
            for (int i = 0; i < _trace.Steps.Count; i++)
            {
                total += string.IsNullOrWhiteSpace(_trace.Steps[i].Detail) ? RowBaseHeight : RowBaseHeight + RowDetailExtra;
            }
            return total;
        }
    }
}
