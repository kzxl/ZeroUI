using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;
using ZeroUI.Core.Icons;
using ZeroUI.Core.Process;
using ZeroUI.WinForms.Editors;
using ZeroUI.WinForms.Icons;
using ZeroUI.WinForms.Rendering;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Workflow
{
    public partial class ZProcessMap
    {
        #region Rendering Pipeline

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.InterpolationMode = InterpolationMode.HighQualityBilinear;

            // 1. Background
            Color bg = ZeroTheme.Colors.Background;
            using (var b = new SolidBrush(bg))
            {
                g.FillRectangle(b, ClientRectangle);
            }

            // 2. Background Grid
            if (_showGrid)
            {
                DrawGrid(g);
            }

            // 3. Save Matrix & Apply Pan/Zoom Transform
            var state = g.Save();
            g.TranslateTransform(_panOffset.X, _panOffset.Y);
            g.ScaleTransform(_zoom, _zoom);

            // 4. Swimlanes
            foreach (var lane in _definition.Lanes)
            {
                DrawLane(g, lane);
            }

            // 5. Connections (Orthogonal Lines & Branch Labels)
            foreach (var conn in _definition.Connections)
            {
                DrawConnection(g, conn, conn == _selectedConnection, conn == _hoveredConnection);
            }

            // 6. Nodes (Task Cards, Decision Diamonds, Terminals)
            foreach (var node in _definition.Nodes)
            {
                bool isSel = (node == _selectedNode) || _selectedNodes.Contains(node);
                DrawNode(g, node, isSel, node == _hoveredNode);
            }

            // 6b. Ports & Rubberband Wire in Design Mode
            if (_isDesignMode)
            {
                if (_hoveredNode != null)
                {
                    DrawPortDots(g, _hoveredNode, _hoveredNode == _hoveredPortNode ? _hoveredPort : null);
                }
                if (_selectedNode != null && _selectedNode != _hoveredNode)
                {
                    DrawPortDots(g, _selectedNode, _selectedNode == _hoveredPortNode ? _hoveredPort : null);
                }

                if (_isConnecting && _connectSourceNode != null)
                {
                    PointF p1 = GetPortLocation(_connectSourceNode, _connectSourcePort);
                    PointF p2 = _connectCurrentMouse;
                    using var rubberPen = new Pen(Color.FromArgb(245, 158, 11), 2.5f) { DashStyle = DashStyle.Dash };
                    g.DrawLine(rubberPen, p1, p2);
                    DrawArrowhead(g, rubberPen, p1, p2);
                }

                // 6c. Rubber-band marquee selection box
                if (_isMarqueeSelecting)
                {
                    var mRect = GetMarqueeBoundsWorld();
                    if (mRect.Width > 1 && mRect.Height > 1)
                    {
                        using var mFill = new SolidBrush(Color.FromArgb(35, ZeroTheme.Colors.Primary));
                        using var mPen = new Pen(ZeroTheme.Colors.Primary, 1.2f / _zoom) { DashStyle = DashStyle.Dash };
                        g.FillRectangle(mFill, mRect);
                        g.DrawRectangle(mPen, mRect.X, mRect.Y, mRect.Width, mRect.Height);
                    }
                }
            }

            g.Restore(state);

            // 7. HUD Overlays (Title banner, mode badge, zoom info)
            DrawHudOverlay(g);

            // 8. Bird-Eye Minimap Radar Overlay
            if (_showMinimap)
            {
                DrawMinimap(g, ZeroTheme.Colors);
            }
        }

        private void DrawGrid(Graphics g)
        {
            float step = 25f * _zoom;
            if (step < 8f) return;

            float startX = _panOffset.X % step;
            if (startX < 0) startX += step;
            float startY = _panOffset.Y % step;
            if (startY < 0) startY += step;

            Color dotColor = Color.FromArgb(30, ZeroTheme.Colors.TextSecondary);
            using (var brush = new SolidBrush(dotColor))
            {
                for (float x = startX; x < Width; x += step)
                {
                    for (float y = startY; y < Height; y += step)
                    {
                        g.FillRectangle(brush, x - 1, y - 1, 2, 2);
                    }
                }
            }
        }

        private void DrawLane(Graphics g, ProcessFlowLane lane)
        {
            var bounds = new RectangleF((float)lane.X, (float)lane.Y, (float)lane.Width, (float)lane.Height);
            Color bg = ParseColor(lane.BackgroundColorHex, Color.FromArgb(248, 250, 252));
            bool isSelected = (lane == _selectedLane);
            bool isHovered = (lane == _hoveredLane);
            Color border = isSelected ? ZeroTheme.Colors.Primary : (isHovered ? ParseColor(lane.HeaderColorHex, ZeroTheme.Colors.Primary) : Color.FromArgb(40, ZeroTheme.Colors.Border));
            float borderWidth = isSelected ? 2.2f : (isHovered ? 1.8f : 1.5f);

            using (var path = GetRoundedRectPath(bounds, 12))
            {
                using (var fillBrush = new SolidBrush(bg))
                {
                    g.FillPath(fillBrush, path);
                }
                using (var pen = new Pen(border, borderWidth))
                {
                    if (isSelected && _isDesignMode) pen.DashStyle = DashStyle.Dash;
                    g.DrawPath(pen, path);
                }
            }

            // Lane Header Bar
            var headerRect = new RectangleF(bounds.X, bounds.Y, bounds.Width, 34);
            using (var headerPath = GetTopRoundedRectPath(headerRect, 12))
            using (var headerFill = new SolidBrush(Color.FromArgb(20, ParseColor(lane.HeaderColorHex, ZeroTheme.Colors.Primary))))
            {
                g.FillPath(headerFill, headerPath);
            }

            // Lane Header Tag
            string title = "⚙ " + lane.Title.ToUpperInvariant();
            Color headerColor = ParseColor(lane.HeaderColorHex, ZeroTheme.Colors.TextSecondary);
            var font = ZeroFontCache.Get(Font.FontFamily.Name, 8.5f, FontStyle.Bold);
            using (var brush = new SolidBrush(headerColor))
            {
                g.DrawString(title, font, brush, bounds.X + 16, bounds.Y + 9);
            }

            // Draw 8 resize handles in design mode when selected
            if (_isDesignMode && isSelected)
            {
                DrawLaneHandles(g, bounds);
            }
        }

        private void DrawLaneHandles(Graphics g, RectangleF b)
        {
            float r = 5f / _zoom;
            PointF[] points = new PointF[]
            {
                new PointF(b.Left, b.Top),
                new PointF(b.Left + b.Width / 2, b.Top),
                new PointF(b.Right, b.Top),
                new PointF(b.Right, b.Top + b.Height / 2),
                new PointF(b.Right, b.Bottom),
                new PointF(b.Left + b.Width / 2, b.Bottom),
                new PointF(b.Left, b.Bottom),
                new PointF(b.Left, b.Top + b.Height / 2)
            };

            using var fill = new SolidBrush(Color.White);
            using var stroke = new Pen(ZeroTheme.Colors.Primary, 1.8f / _zoom);
            foreach (var pt in points)
            {
                var hRect = new RectangleF(pt.X - r, pt.Y - r, r * 2, r * 2);
                g.FillRectangle(fill, hRect);
                g.DrawRectangle(stroke, hRect.X, hRect.Y, hRect.Width, hRect.Height);
            }
        }

        private void DrawConnection(Graphics g, ProcessFlowConnection conn, bool isSelected = false, bool isHovered = false)
        {
            var srcNode = _definition.Nodes.FirstOrDefault(n => n.Id == conn.SourceNodeId);
            var tgtNode = _definition.Nodes.FirstOrDefault(n => n.Id == conn.TargetNodeId);
            if (srcNode == null || tgtNode == null) return;

            PointF p1 = GetPortLocation(srcNode, conn.SourcePort);
            PointF p2 = GetPortLocation(tgtNode, conn.TargetPort);

            Color stroke = isSelected
                ? Color.FromArgb(245, 158, 11)
                : (isHovered ? Color.FromArgb(59, 130, 246) : ParseColor(conn.StrokeColorHex, Color.FromArgb(14, 165, 233)));
            float thick = (float)conn.StrokeThickness + (isSelected || isHovered ? 1.5f : 0f);

            using (var pen = new Pen(stroke, thick))
            {
                if (conn.IsDashed) pen.DashStyle = DashStyle.Dash;

                // Orthogonal routing with caching
                string cacheKey = $"{conn.Id}_{p1.X:0.0}_{p1.Y:0.0}_{p2.X:0.0}_{p2.Y:0.0}_{(int)conn.SourcePort}_{(int)conn.TargetPort}";
                if (!_routeCache.TryGetValue(cacheKey, out var points))
                {
                    points = CalculateOrthogonalRoute(p1, p2, conn.SourcePort, conn.TargetPort);
                    _routeCache[cacheKey] = points;
                }

                if (points.Length >= 2)
                {
                    g.DrawLines(pen, points);

                    // Draw arrowhead at end point
                    DrawArrowhead(g, pen, points[points.Length - 2], points[points.Length - 1]);

                    // Draw transition label capsule if present
                    if (!string.IsNullOrWhiteSpace(conn.Label))
                    {
                        DrawConnectionLabel(g, conn.Label, points, stroke);
                    }
                }
            }
        }

        private PointF[] CalculateOrthogonalRoute(PointF p1, PointF p2, ProcessPortPosition sp, ProcessPortPosition tp)
        {
            var list = new List<PointF>();
            list.Add(p1);

            // Same vertical line
            if (Math.Abs(p1.X - p2.X) < 4 && p2.Y > p1.Y)
            {
                list.Add(p2);
                return list.ToArray();
            }

            if (sp == ProcessPortPosition.Bottom && tp == ProcessPortPosition.Top)
            {
                float midY = (p1.Y + p2.Y) / 2;
                list.Add(new PointF(p1.X, midY));
                list.Add(new PointF(p2.X, midY));
            }
            else if (sp == ProcessPortPosition.Right && tp == ProcessPortPosition.Top)
            {
                list.Add(new PointF(p2.X, p1.Y));
            }
            else if (sp == ProcessPortPosition.Left && tp == ProcessPortPosition.Top)
            {
                list.Add(new PointF(p2.X, p1.Y));
            }
            else if (sp == ProcessPortPosition.Left && tp == ProcessPortPosition.Right)
            {
                float midX = (p1.X + p2.X) / 2;
                list.Add(new PointF(midX, p1.Y));
                list.Add(new PointF(midX, p2.Y));
            }
            else
            {
                float midX = (p1.X + p2.X) / 2;
                list.Add(new PointF(midX, p1.Y));
                list.Add(new PointF(midX, p2.Y));
            }

            list.Add(p2);
            return list.ToArray();
        }

        private void DrawArrowhead(Graphics g, Pen pen, PointF from, PointF to)
        {
            float arrowSize = 6.0f + pen.Width;
            float dx = to.X - from.X;
            float dy = to.Y - from.Y;
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (len < 0.001f) return;

            float uX = dx / len;
            float uY = dy / len;
            float vX = -uY;
            float vY = uX;

            PointF pLeft = new PointF(to.X - uX * arrowSize + vX * (arrowSize * 0.5f), to.Y - uY * arrowSize + vY * (arrowSize * 0.5f));
            PointF pRight = new PointF(to.X - uX * arrowSize - vX * (arrowSize * 0.5f), to.Y - uY * arrowSize - vY * (arrowSize * 0.5f));

            using (var brush = new SolidBrush(pen.Color))
            {
                g.FillPolygon(brush, new PointF[] { to, pLeft, pRight });
            }
        }

        private void DrawConnectionLabel(Graphics g, string label, PointF[] points, Color color)
        {
            // Pick midpoint segment
            int midIdx = points.Length / 2;
            PointF a = points[midIdx - 1];
            PointF b = points[midIdx];
            PointF center = new PointF((a.X + b.X) / 2, (a.Y + b.Y) / 2);

            var font = ZeroFontCache.Get(Font.FontFamily.Name, 7.5f, FontStyle.Bold);
            var sz = g.MeasureString(label, font);
            var rect = new RectangleF(center.X - sz.Width / 2 - 6, center.Y - sz.Height / 2 - 3, sz.Width + 12, sz.Height + 6);

            using (var path = GetRoundedRectPath(rect, 4))
            {
                Color connBg = ZeroTheme.IsDark ? Color.FromArgb(240, 24, 28, 44) : Color.FromArgb(245, 255, 255, 255);
                using (var fill = new SolidBrush(connBg))
                {
                    g.FillPath(fill, path);
                }
                using (var pen = new Pen(color, 1.2f))
                {
                    g.DrawPath(pen, path);
                }
            }

            using (var brush = new SolidBrush(color))
            {
                g.DrawString(label, font, brush, rect.X + 6, rect.Y + 3);
            }
        }

        private void DrawNode(Graphics g, ProcessFlowNode node, bool isSelected, bool isHovered)
        {
            var bounds = new RectangleF((float)node.X, (float)node.Y, (float)node.Width, (float)node.Height);

            switch (node.Shape)
            {
                case ProcessNodeShape.DecisionDiamond:
                    DrawDecisionDiamond(g, node, bounds, isSelected, isHovered);
                    break;
                case ProcessNodeShape.StartTerminal:
                case ProcessNodeShape.EndTerminal:
                    DrawTerminalNode(g, node, bounds, isSelected, isHovered);
                    break;
                case ProcessNodeShape.TaskCard:
                default:
                    DrawTaskCard(g, node, bounds, isSelected, isHovered);
                    break;
            }

            // Design mode connection port dots
            if (_isDesignMode && isSelected)
            {
                DrawPortDots(g, node);
            }
        }

        private void DrawTaskCard(Graphics g, ProcessFlowNode node, RectangleF bounds, bool isSelected, bool isHovered)
        {
            float cornerRadius = 10f;
            Color headerColor = ParseColor(node.HeaderColorHex, ZeroTheme.Colors.Primary);
            Color borderColor = isSelected ? ZeroTheme.Colors.Primary : (isHovered ? headerColor : ParseColor(node.BorderColorHex, ZeroTheme.Colors.Border));
            float borderWidth = isSelected ? 2.2f : (isHovered ? 1.8f : 1.0f);

            // Card Shadow if hovered
            if (isHovered)
            {
                var shadowRect = bounds;
                shadowRect.Offset(0, 3);
                using (var shadowPath = GetRoundedRectPath(shadowRect, cornerRadius))
                using (var shadowBrush = new SolidBrush(Color.FromArgb(20, 0, 0, 0)))
                {
                    g.FillPath(shadowBrush, shadowPath);
                }
            }

            using (var path = GetRoundedRectPath(bounds, cornerRadius))
            {
                // Background fill
                using (var fill = new SolidBrush(Color.White))
                {
                    g.FillPath(fill, path);
                }

                // Header stripe (top ~30px)
                float headerHeight = 28f;
                var headerRect = new RectangleF(bounds.X, bounds.Y, bounds.Width, headerHeight);
                using (var headerPath = GetTopRoundedRectPath(headerRect, cornerRadius))
                using (var headerFill = new SolidBrush(Color.FromArgb(16, headerColor)))
                {
                    g.FillPath(headerFill, headerPath);
                }

                // Border
                using (var pen = new Pen(borderColor, borderWidth))
                {
                    if (isSelected && _isDesignMode) pen.DashStyle = DashStyle.Dash;
                    g.DrawPath(pen, path);
                }
            }

            // Icon + Title in Header
            var titleFont = ZeroFontCache.Get(Font.FontFamily.Name, 8.8f, FontStyle.Bold);
            using (var titleBrush = new SolidBrush(headerColor))
            {
                string headerText = $"{node.IconGlyph} {node.Title}";
                g.DrawString(headerText, titleFont, titleBrush, bounds.X + 10, bounds.Y + 6);
            }

            // Subtitle / Description Body
            if (!string.IsNullOrWhiteSpace(node.Subtitle))
            {
                var bodyRect = new RectangleF(bounds.X + 10, bounds.Y + 32, bounds.Width - 20, bounds.Height - 36);
                var bodyFont = ZeroFontCache.Get(Font.FontFamily.Name, 8.0f, FontStyle.Regular);
                using (var bodyBrush = new SolidBrush(Color.FromArgb(71, 85, 105)))
                using (var sf = new StringFormat { Trimming = StringTrimming.EllipsisWord })
                {
                    g.DrawString(node.Subtitle, bodyFont, bodyBrush, bodyRect, sf);
                }
            }

            // Action Indicator Badge (small link icon on bottom-right if bound)
            if (!string.IsNullOrWhiteSpace(node.ActionKey))
            {
                var badgeFont = ZeroFontCache.Get(Font.FontFamily.Name, 7.0f, FontStyle.Regular);
                using (var badgeBrush = new SolidBrush(Color.FromArgb(148, 163, 184)))
                {
                    g.DrawString("⚡ Action", badgeFont, badgeBrush, bounds.Right - 48, bounds.Bottom - 16);
                }
            }
        }

        private void DrawDecisionDiamond(Graphics g, ProcessFlowNode node, RectangleF bounds, bool isSelected, bool isHovered)
        {
            PointF top = new PointF(bounds.X + bounds.Width / 2, bounds.Y);
            PointF right = new PointF(bounds.Right, bounds.Y + bounds.Height / 2);
            PointF bottom = new PointF(bounds.X + bounds.Width / 2, bounds.Bottom);
            PointF left = new PointF(bounds.X, bounds.Y + bounds.Height / 2);
            PointF[] diamond = new PointF[] { top, right, bottom, left };

            Color accent = ParseColor(node.HeaderColorHex, Color.FromArgb(2, 132, 199));
            Color border = isSelected ? ZeroTheme.Colors.Primary : (isHovered ? accent : ParseColor(node.BorderColorHex, Color.FromArgb(56, 189, 248)));
            float thick = isSelected ? 2.5f : (isHovered ? 2.0f : 1.4f);

            // Fill
            using (var fill = new SolidBrush(Color.FromArgb(245, 250, 255)))
            {
                g.FillPolygon(fill, diamond);
            }

            // Border
            using (var pen = new Pen(border, thick))
            {
                if (isSelected && _isDesignMode) pen.DashStyle = DashStyle.Dash;
                g.DrawPolygon(pen, diamond);
            }

            // Text Center
            var titleFont = ZeroFontCache.Get(Font.FontFamily.Name, 8.5f, FontStyle.Bold);
            var subFont = ZeroFontCache.Get(Font.FontFamily.Name, 7.5f, FontStyle.Regular);
            using (var titleBrush = new SolidBrush(accent))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                string text = node.Title;
                if (!string.IsNullOrWhiteSpace(node.Subtitle))
                {
                    text += "\n" + node.Subtitle;
                }
                g.DrawString(text, string.IsNullOrWhiteSpace(node.Subtitle) ? titleFont : subFont, titleBrush, bounds, sf);
            }
        }

        private void DrawTerminalNode(Graphics g, ProcessFlowNode node, RectangleF bounds, bool isSelected, bool isHovered)
        {
            float corner = bounds.Height / 2;
            Color bg = ParseColor(node.HeaderColorHex, ZeroTheme.Colors.Success);

            using (var path = GetRoundedRectPath(bounds, corner))
            {
                using (var fill = new SolidBrush(bg))
                {
                    g.FillPath(fill, path);
                }
                using (var pen = new Pen(isSelected ? Color.White : Color.FromArgb(40, Color.Black), 2f))
                {
                    g.DrawPath(pen, path);
                }
            }

            var font = ZeroFontCache.Get(Font.FontFamily.Name, 8.5f, FontStyle.Bold);
            using (var brush = new SolidBrush(Color.White))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.DrawString(node.Title, font, brush, bounds, sf);
            }
        }

        private void DrawPortDots(Graphics g, ProcessFlowNode node, ProcessPortPosition? activePort = null)
        {
            var ports = new ProcessPortPosition[] { ProcessPortPosition.Top, ProcessPortPosition.Bottom, ProcessPortPosition.Left, ProcessPortPosition.Right };
            using (var fillDefault = new SolidBrush(ZeroTheme.Colors.Primary))
            using (var fillActive = new SolidBrush(Color.FromArgb(245, 158, 11)))
            using (var borderPen = new Pen(Color.White, 1.5f))
            {
                foreach (var p in ports)
                {
                    var pt = GetPortLocation(node, p);
                    bool isActive = (p == activePort);
                    float r = isActive ? 6f : 4f;
                    g.FillEllipse(isActive ? fillActive : fillDefault, pt.X - r, pt.Y - r, r * 2, r * 2);
                    g.DrawEllipse(borderPen, pt.X - r, pt.Y - r, r * 2, r * 2);
                }
            }
        }

        private void DrawHudOverlay(Graphics g)
        {
            // 1. Top Title Bar
            if (_showTitle && !string.IsNullOrWhiteSpace(_definition.Title))
            {
                string title = _definition.Title;
                string desc = _definition.Description;
                var titleFont = ZeroFontCache.Get(Font.FontFamily.Name, 10.5f, FontStyle.Bold);
                var descFont = ZeroFontCache.Get(Font.FontFamily.Name, 8.0f, FontStyle.Regular);
                using (var titleBrush = new SolidBrush(ZeroTheme.Colors.TextPrimary))
                using (var descBrush = new SolidBrush(ZeroTheme.Colors.TextSecondary))
                {
                    g.DrawString(title, titleFont, titleBrush, 24, 16);
                    if (!string.IsNullOrWhiteSpace(desc) && !_showControlBar)
                    {
                        g.DrawString("ℹ " + desc, descFont, descBrush, Width - g.MeasureString("ℹ " + desc, descFont).Width - 24, 18);
                    }
                }
            }

            // Top Control Bar [ 👁 Xem | ✏ Thiết kế | 💾 Lưu 🔴 | 📐 Căn layout | 🔄 Mặc định ]
            if (_showControlBar)
            {
                DrawControlBar(g);
            }

            // 2. Mode Badge (Bottom Left) - Theme-aware glass pill with high contrast status dot & text
            bool isDark = ZeroTheme.IsDark;
            Color hudBgColor = isDark ? Color.FromArgb(240, 24, 28, 44) : Color.FromArgb(250, 255, 255, 255);
            Color hudBorderColor = isDark ? Color.FromArgb(64, 74, 108) : Color.FromArgb(203, 213, 225);
            Color hudTextColor = isDark ? Color.FromArgb(241, 245, 249) : Color.FromArgb(15, 23, 42);
            Color hudHighlightColor = isDark ? Color.FromArgb(50, 62, 95) : Color.FromArgb(226, 232, 240);
            Color hudHighlightTextColor = isDark ? Color.FromArgb(255, 255, 255) : Color.FromArgb(15, 23, 42);
            Color hudDividerColor = isDark ? Color.FromArgb(45, 52, 78) : Color.FromArgb(226, 232, 240);

            string modeTag = _isDesignMode ? "DESIGN MODE" : "RUN MODE";
            string modeTips = _isDesignMode 
                ? "•  Drag ports to link  •  Right-click: Configure  •  Del: Remove" 
                : "•  Ctrl+Wheel: Zoom  •  Wheel: Pan  •  Double-click: Fit view";
            Color indicatorColor = _isDesignMode ? Color.FromArgb(245, 158, 11) : Color.FromArgb(16, 185, 129);

            var tagFont = ZeroFontCache.Get(Font.FontFamily.Name, 8.0f, FontStyle.Bold);
            var tipFont = ZeroFontCache.Get(Font.FontFamily.Name, 8.0f, FontStyle.Regular);
            {
                float tagW = g.MeasureString(modeTag, tagFont).Width;
                float tipW = g.MeasureString(modeTips, tipFont).Width;
                float totalW = 10 + 8 + 6 + tagW + 4 + tipW + 12;
                var rect = new RectangleF(16, Height - 36, totalW, 26);

                using (var path = GetRoundedRectPath(rect, 13))
                using (var fill = new SolidBrush(hudBgColor))
                using (var border = new Pen(hudBorderColor, 1.0f))
                using (var dotBrush = new SolidBrush(indicatorColor))
                using (var tagBrush = new SolidBrush(indicatorColor))
                using (var tipBrush = new SolidBrush(isDark ? Color.FromArgb(203, 213, 225) : Color.FromArgb(71, 85, 105)))
                {
                    g.FillPath(fill, path);
                    g.DrawPath(border, path);

                    // Indicator dot
                    g.FillEllipse(dotBrush, rect.X + 10, rect.Y + 9, 8, 8);

                    // Mode Tag (Bold, color-coded)
                    g.DrawString(modeTag, tagFont, tagBrush, rect.X + 24, rect.Y + 5);

                    // Tips
                    g.DrawString(modeTips, tipFont, tipBrush, rect.X + 24 + tagW + 4, rect.Y + 5);
                }
            }

            // 3. Floating Interactive Zoom HUD (Bottom Right) - Theme-adaptive high-contrast pill
            var hudRect = GetZoomHudRect();
            using (var hudPath = GetRoundedRectPath(hudRect, 14))
            using (var hudBg = new SolidBrush(hudBgColor))
            using (var hudBorder = new Pen(hudBorderColor, 1.0f))
            using (var hudTextBrush = new SolidBrush(hudTextColor))
            using (var hudHighlightTextBrush = new SolidBrush(hudHighlightTextColor))
            using (var highlightBrush = new SolidBrush(hudHighlightColor))
            using (var dividerPen = new Pen(hudDividerColor, 1.0f))
            {
                var boldIconFont = ZeroFontCache.Get(Font.FontFamily.Name, 11f, FontStyle.Bold);
                var btnTextFont = ZeroFontCache.Get(Font.FontFamily.Name, 8.5f, FontStyle.Bold);
                var fitFont = ZeroFontCache.Get(Font.FontFamily.Name, 8.0f, FontStyle.Bold);

                g.FillPath(hudBg, hudPath);

                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

                var rZoomOut = new RectangleF(hudRect.X, hudRect.Y, 36, hudRect.Height);
                var rReset = new RectangleF(hudRect.X + 36, hudRect.Y, 60, hudRect.Height);
                var rZoomIn = new RectangleF(hudRect.X + 96, hudRect.Y, 36, hudRect.Height);
                var rFit = new RectangleF(hudRect.X + 132, hudRect.Y, 48, hudRect.Height);

                bool isZoomOutHover = _hoveredHudButton == ZoomHudButton.ZoomOut;
                bool isResetHover = _hoveredHudButton == ZoomHudButton.ResetZoom;
                bool isZoomInHover = _hoveredHudButton == ZoomHudButton.ZoomIn;
                bool isFitHover = _hoveredHudButton == ZoomHudButton.Fit;

                // Clip hover fills and dividers seamlessly to the outer pill path (no inner floating frames)
                var oldClip = g.Clip;
                g.SetClip(hudPath, CombineMode.Intersect);

                if (isZoomOutHover) g.FillRectangle(highlightBrush, rZoomOut);
                if (isResetHover) g.FillRectangle(highlightBrush, rReset);
                if (isZoomInHover) g.FillRectangle(highlightBrush, rZoomIn);
                if (isFitHover) g.FillRectangle(highlightBrush, rFit);

                // Subtle button dividers
                g.DrawLine(dividerPen, hudRect.X + 36, hudRect.Y + 6, hudRect.X + 36, hudRect.Bottom - 6);
                g.DrawLine(dividerPen, hudRect.X + 96, hudRect.Y + 6, hudRect.X + 96, hudRect.Bottom - 6);
                g.DrawLine(dividerPen, hudRect.X + 132, hudRect.Y + 6, hudRect.X + 132, hudRect.Bottom - 6);

                g.Clip = oldClip;

                // Outer pill border drawn seamlessly over fills
                g.DrawPath(hudBorder, hudPath);

                // Button Glyphs & Text
                g.DrawString("−", boldIconFont, isZoomOutHover ? hudHighlightTextBrush : hudTextBrush, rZoomOut, sf);
                string zoomText = $"{(_zoom * 100):0}%";
                g.DrawString(zoomText, btnTextFont, isResetHover ? hudHighlightTextBrush : hudTextBrush, rReset, sf);
                g.DrawString("+", boldIconFont, isZoomInHover ? hudHighlightTextBrush : hudTextBrush, rZoomIn, sf);
                g.DrawString("Fit", fitFont, isFitHover ? hudHighlightTextBrush : hudTextBrush, rFit, sf);
            }
        }

        private void DrawControlBar(Graphics g)
        {
            var barRect = GetControlBarRect();
            bool isDark = ZeroTheme.IsDark;
            Color hudBgColor = isDark ? Color.FromArgb(240, 24, 28, 44) : Color.FromArgb(250, 255, 255, 255);
            Color hudBorderColor = isDark ? Color.FromArgb(64, 74, 108) : Color.FromArgb(203, 213, 225);
            Color hudTextColor = isDark ? Color.FromArgb(241, 245, 249) : Color.FromArgb(15, 23, 42);
            Color hudHighlightColor = isDark ? Color.FromArgb(50, 62, 95) : Color.FromArgb(226, 232, 240);
            Color hudHighlightTextColor = isDark ? Color.FromArgb(255, 255, 255) : Color.FromArgb(15, 23, 42);
            Color hudDividerColor = isDark ? Color.FromArgb(45, 52, 78) : Color.FromArgb(226, 232, 240);

            using var path = GetRoundedRectPath(barRect, 14);
            using var bgBrush = new SolidBrush(hudBgColor);
            using var borderPen = new Pen(hudBorderColor, 1.0f);
            using var dividerPen = new Pen(hudDividerColor, 1.0f);
            using var activeBgBrush = new SolidBrush(Color.FromArgb(isDark ? 65 : 35, ZeroTheme.Colors.Primary));
            using var hoverBgBrush = new SolidBrush(hudHighlightColor);
            using var textBrush = new SolidBrush(hudTextColor);
            using var activeTextBrush = new SolidBrush(ZeroTheme.Colors.Primary);
            using var hoverTextBrush = new SolidBrush(hudHighlightTextColor);
            using var badgeBrush = new SolidBrush(Color.FromArgb(239, 68, 68));
            var font = ZeroFontCache.Get(Font.FontFamily.Name, 8.5f, FontStyle.Bold);

            var oldClip = g.Clip;
            g.SetClip(path, CombineMode.Intersect);

            g.FillPath(bgBrush, path);

            var segments = GetControlBarSegments();
            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

            for (int i = 0; i < segments.Length; i++)
            {
                var seg = segments[i];
                bool isHover = (_hoveredControlBarButton == seg.Btn);

                if (seg.IsActive)
                {
                    g.FillRectangle(activeBgBrush, seg.Rect);
                }
                else if (isHover)
                {
                    g.FillRectangle(hoverBgBrush, seg.Rect);
                }

                if (i > 0)
                {
                    g.DrawLine(dividerPen, seg.Rect.X, seg.Rect.Y + 6, seg.Rect.X, seg.Rect.Bottom - 6);
                }

                var currentBrush = seg.IsActive ? activeTextBrush : (isHover ? hoverTextBrush : textBrush);
                
                // Draw crisp vector icon
                var iconRect = new Rectangle((int)seg.Rect.X + 8, (int)(seg.Rect.Y + (seg.Rect.Height - 14) / 2), 14, 14);
                ZeroIcon.Draw(g, seg.Icon, iconRect, currentBrush.Color);

                // Draw label text
                var textRect = new RectangleF(seg.Rect.X + 24, seg.Rect.Y, seg.Rect.Width - 26, seg.Rect.Height);
                var sfLeft = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center };
                g.DrawString(seg.Text, font, currentBrush, textRect, sfLeft);

                if (seg.HasBadge)
                {
                    float bx = seg.Rect.Right - 15f;
                    float by = seg.Rect.Y + 7f;
                    g.FillEllipse(badgeBrush, bx, by, 7f, 7f);
                }
            }

            g.Clip = oldClip;
            g.DrawPath(borderPen, path);
        }

        private RectangleF GetControlBarRect()
        {
            float totalW = 304f;
            float h = 30f;
            float x = Math.Max(260f, Width - totalW - 20f);
            float y = 14f;
            return new RectangleF(x, y, totalW, h);
        }

        private (RectangleF Rect, ControlBarButton Btn, IconKey Icon, string Text, bool IsActive, bool HasBadge)[] GetControlBarSegments()
        {
            var r = GetControlBarRect();
            float curX = r.X;
            return new (RectangleF Rect, ControlBarButton Btn, IconKey Icon, string Text, bool IsActive, bool HasBadge)[]
            {
                (new RectangleF(curX, r.Y, 68, r.Height), ControlBarButton.View, IconKey.Document, "View", !_isDesignMode, false),
                (new RectangleF(curX += 68, r.Y, 86, r.Height), ControlBarButton.Design, IconKey.Edit, "Design", _isDesignMode, false),
                (new RectangleF(curX += 86, r.Y, 64, r.Height), ControlBarButton.Save, IconKey.Save, "Save", false, _isDirty),
                (new RectangleF(curX += 64, r.Y, 86, r.Height), ControlBarButton.Reset, IconKey.Refresh, "Reset", false, false)
            };
        }

        private ControlBarButton HitTestControlBar(PointF screenPt)
        {
            if (!_showControlBar) return ControlBarButton.None;
            var r = GetControlBarRect();
            if (!r.Contains(screenPt)) return ControlBarButton.None;

            var segments = GetControlBarSegments();
            foreach (var seg in segments)
            {
                if (seg.Rect.Contains(screenPt))
                {
                    return seg.Btn;
                }
            }
            return ControlBarButton.None;
        }

        private RectangleF GetZoomHudRect()
        {
            return new RectangleF(Width - 196, Height - 38, 180, 30);
        }

        private ZoomHudButton HitTestZoomHud(PointF screenPt)
        {
            var hud = GetZoomHudRect();
            if (!hud.Contains(screenPt)) return ZoomHudButton.None;

            float relX = screenPt.X - hud.X;
            if (relX < 36) return ZoomHudButton.ZoomOut;
            if (relX < 96) return ZoomHudButton.ResetZoom;
            if (relX < 132) return ZoomHudButton.ZoomIn;
            return ZoomHudButton.Fit;
        }

        #region Minimap Radar Implementation

        private RectangleF GetMinimapRect()
        {
            float w = 180f;
            float h = 120f;
            float x = Width - 196f;
            float y = Height - 38f - h - 8f; // Sits directly above Zoom HUD
            return new RectangleF(x, y, w, h);
        }

        private void GetMinimapTransform(out float scale, out float offsetX, out float offsetY, out RectangleF innerRect, out RectangleF worldBounds)
        {
            var miniRect = GetMinimapRect();
            float innerPadding = 6f;
            innerRect = new RectangleF(miniRect.X + innerPadding, miniRect.Y + innerPadding + 14f, miniRect.Width - innerPadding * 2, miniRect.Height - innerPadding * 2 - 14f);

            float minX = float.MaxValue, minY = float.MaxValue;
            float maxX = float.MinValue, maxY = float.MinValue;

            foreach (var lane in _definition.Lanes)
            {
                minX = Math.Min(minX, (float)lane.X);
                minY = Math.Min(minY, (float)lane.Y);
                maxX = Math.Max(maxX, (float)(lane.X + lane.Width));
                maxY = Math.Max(maxY, (float)(lane.Y + lane.Height));
            }
            foreach (var node in _definition.Nodes)
            {
                minX = Math.Min(minX, (float)node.X);
                minY = Math.Min(minY, (float)node.Y);
                maxX = Math.Max(maxX, (float)(node.X + node.Width));
                maxY = Math.Max(maxY, (float)(node.Y + node.Height));
            }

            if (minX >= maxX || minY >= maxY)
            {
                minX = 0; minY = 0; maxX = 1200; maxY = 800;
            }

            float margin = 60f;
            minX -= margin; minY -= margin; maxX += margin; maxY += margin;
            float worldW = maxX - minX;
            float worldH = maxY - minY;
            worldBounds = new RectangleF(minX, minY, worldW, worldH);

            scale = Math.Min(innerRect.Width / worldW, innerRect.Height / worldH);
            offsetX = innerRect.X + (innerRect.Width - worldW * scale) / 2f - minX * scale;
            offsetY = innerRect.Y + (innerRect.Height - worldH * scale) / 2f - minY * scale;
        }

        private void DrawMinimap(Graphics g, ZeroThemePalette colors)
        {
            var miniRect = GetMinimapRect();
            if (miniRect.Width < 20 || miniRect.Height < 20) return;

            bool isDark = ZeroTheme.IsDark;
            Color hudBgColor = isDark ? Color.FromArgb(235, 20, 24, 38) : Color.FromArgb(240, 255, 255, 255);
            Color hudBorderColor = isDark ? Color.FromArgb(64, 74, 108) : Color.FromArgb(203, 213, 225);
            Color hudHeaderColor = isDark ? Color.FromArgb(148, 163, 184) : Color.FromArgb(100, 116, 139);

            using var miniPath = GetRoundedRectPath(miniRect, 10);
            using var bgBrush = new SolidBrush(hudBgColor);
            using var borderPen = new Pen(hudBorderColor, 1.0f);

            g.FillPath(bgBrush, miniPath);
            g.DrawPath(borderPen, miniPath);

            // Radar Header Label
            var headerFont = ZeroFontCache.Get(Font.FontFamily.Name, 7.0f, FontStyle.Bold);
            using (var headerBrush = new SolidBrush(hudHeaderColor))
            {
                g.DrawString("◈ NAVIGATOR", headerFont, headerBrush, miniRect.X + 8, miniRect.Y + 4);
            }

            GetMinimapTransform(out float scale, out float offsetX, out float offsetY, out var innerRect, out _);
            if (scale <= 0.0001f) return;

            RectangleF WorldToMiniRect(RectangleF r) =>
                new RectangleF(r.X * scale + offsetX, r.Y * scale + offsetY, Math.Max(2f, r.Width * scale), Math.Max(2f, r.Height * scale));

            var oldClip = g.Clip;
            g.SetClip(miniPath, CombineMode.Intersect);

            // 1. Draw swimlanes in minimap
            using (var laneBrush = new SolidBrush(Color.FromArgb(isDark ? 30 : 25, colors.Primary)))
            using (var lanePen = new Pen(Color.FromArgb(isDark ? 50 : 40, colors.Border), 1.0f))
            {
                foreach (var lane in _definition.Lanes)
                {
                    var lr = WorldToMiniRect(new RectangleF((float)lane.X, (float)lane.Y, (float)lane.Width, (float)lane.Height));
                    g.FillRectangle(laneBrush, lr);
                    g.DrawRectangle(lanePen, lr.X, lr.Y, lr.Width, lr.Height);
                }
            }

            // 2. Draw connections in minimap
            using (var connPen = new Pen(Color.FromArgb(isDark ? 70 : 60, colors.TextSecondary), 1.0f))
            {
                foreach (var conn in _definition.Connections)
                {
                    var src = _definition.Nodes.FirstOrDefault(n => n.Id == conn.SourceNodeId);
                    var tgt = _definition.Nodes.FirstOrDefault(n => n.Id == conn.TargetNodeId);
                    if (src != null && tgt != null)
                    {
                        var p1 = GetPortLocation(src, conn.SourcePort);
                        var p2 = GetPortLocation(tgt, conn.TargetPort);
                        g.DrawLine(connPen, p1.X * scale + offsetX, p1.Y * scale + offsetY, p2.X * scale + offsetX, p2.Y * scale + offsetY);
                    }
                }
            }

            // 3. Draw nodes in minimap
            using (var nodeBrush = new SolidBrush(Color.FromArgb(200, colors.Primary)))
            using (var selBrush = new SolidBrush(Color.FromArgb(240, 245, 158, 11)))
            {
                foreach (var node in _definition.Nodes)
                {
                    var nr = WorldToMiniRect(new RectangleF((float)node.X, (float)node.Y, (float)node.Width, (float)node.Height));
                    bool isSel = (node == _selectedNode) || _selectedNodes.Contains(node);
                    g.FillRectangle(isSel ? selBrush : nodeBrush, nr);
                }
            }

            // 4. Draw viewport camera frustum
            var vpTL = ScreenToWorld(new PointF(0, 0));
            var vpBR = ScreenToWorld(new PointF(Width, Height));
            var vpWorld = new RectangleF(vpTL.X, vpTL.Y, vpBR.X - vpTL.X, vpBR.Y - vpTL.Y);
            var vpMini = WorldToMiniRect(vpWorld);

            using (var vpFill = new SolidBrush(Color.FromArgb(isDark ? 45 : 30, colors.Primary)))
            using (var vpPen = new Pen(colors.Primary, 1.5f))
            {
                g.FillRectangle(vpFill, vpMini);
                g.DrawRectangle(vpPen, vpMini.X, vpMini.Y, vpMini.Width, vpMini.Height);
            }

            g.Clip = oldClip;
        }

        private void PanToMinimapPoint(PointF mousePt)
        {
            var miniRect = GetMinimapRect();
            if (!miniRect.Contains(mousePt) && !_isDraggingMinimap) return;

            GetMinimapTransform(out float scale, out float offsetX, out float offsetY, out _, out _);
            if (scale <= 0.0001f) return;

            float worldX = (mousePt.X - offsetX) / scale;
            float worldY = (mousePt.Y - offsetY) / scale;

            _panOffset = new PointF(Width / 2f - worldX * _zoom, Height / 2f - worldY * _zoom);
            Invalidate();
        }

        #endregion

        #endregion

        #region Geometry & Port Helpers

        public PointF GetPortLocation(ProcessFlowNode node, ProcessPortPosition port)
        {
            var pt = ProcessMapEngine.GetPortLocation(node, port);
            return new PointF((float)pt.X, (float)pt.Y);
        }

        private static GraphicsPath GetRoundedRectPath(RectangleF rect, float radius)
        {
            var path = new GraphicsPath();
            float d = radius * 2;
            if (d > rect.Width) d = rect.Width;
            if (d > rect.Height) d = rect.Height;

            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static GraphicsPath GetTopRoundedRectPath(RectangleF rect, float radius)
        {
            var path = new GraphicsPath();
            float d = radius * 2;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddLine(rect.Right, rect.Bottom, rect.X, rect.Bottom);
            path.CloseFigure();
            return path;
        }

        private static Color ParseColor(string hex, Color fallback)
        {
            if (string.IsNullOrWhiteSpace(hex)) return fallback;
            try
            {
                return ColorTranslator.FromHtml(hex);
            }
            catch
            {
                return fallback;
            }
        }

        private static Bitmap CreateLaneColorSwatch(Color headerColor, Color bgColor)
        {
            var bmp = new Bitmap(16, 16);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var brush = new SolidBrush(bgColor))
                    g.FillRectangle(brush, 0, 0, 16, 16);
                using (var brush = new SolidBrush(headerColor))
                    g.FillRectangle(brush, 0, 0, 16, 5);
                using (var pen = new Pen(headerColor, 1.2f))
                    g.DrawRectangle(pen, 0, 0, 15, 15);
            }
            return bmp;
        }

        #endregion

    }
}
