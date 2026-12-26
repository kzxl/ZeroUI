using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ZeroUI.Core.Icons;
using ZeroUI.Core.Process;
using ZeroUI.Wpf.Editors;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Wpf.Process
{
    public partial class ZProcessMap
    {

        #region Rendering Pipeline

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            double w = ActualWidth;
            double h = ActualHeight;
            if (w <= 0 || h <= 0) return;

            // 1. Background
            dc.DrawRectangle(ZeroWpfTheme.BgPrimary, null, new Rect(0, 0, w, h));

            // 2. Background Grid
            if (_showGrid)
            {
                DrawGrid(dc, w, h);
            }

            // 3. Transform Matrix for Pan & Zoom
            dc.PushTransform(new MatrixTransform(_zoom, 0, 0, _zoom, _panOffset.X, _panOffset.Y));

            // 4. Swimlanes
            foreach (var lane in _definition.Lanes)
            {
                DrawLane(dc, lane);
            }

            // 5. Connections (Orthogonal Lines & Arrowheads)
            foreach (var conn in _definition.Connections)
            {
                DrawConnection(dc, conn);
            }

            // 6. Nodes
            foreach (var node in _definition.Nodes)
            {
                DrawNode(dc, node, node == _selectedNode, node == _hoveredNode);
            }

            dc.Pop(); // Restore Transform

            // 7. HUD Overlays
            DrawHudOverlay(dc, w, h);
        }

        private void DrawGrid(DrawingContext dc, double w, double h)
        {
            double step = 25 * _zoom;
            if (step < 8) return;

            double startX = _panOffset.X % step;
            if (startX < 0) startX += step;
            double startY = _panOffset.Y % step;
            if (startY < 0) startY += step;

            var dotBrush = new SolidColorBrush(Color.FromArgb(28, 148, 163, 184));
            dotBrush.Freeze();

            for (double x = startX; x < w; x += step)
            {
                for (double y = startY; y < h; y += step)
                {
                    dc.DrawRectangle(dotBrush, null, new Rect(x - 1, y - 1, 2, 2));
                }
            }
        }

        private void DrawLane(DrawingContext dc, ProcessFlowLane lane)
        {
            var rect = new Rect(lane.X, lane.Y, lane.Width, lane.Height);
            Color bg = ParseColor(lane.BackgroundColorHex, Color.FromArgb(245, 248, 250, 252));
            bool isSelected = (lane == _selectedLane);
            Color border = isSelected ? Color.FromRgb(14, 165, 233) : Color.FromArgb(40, 148, 163, 184);

            var bgBrush = new SolidColorBrush(bg);
            bgBrush.Freeze();
            var borderPen = new Pen(new SolidColorBrush(border), isSelected ? 2.2 : 1.5)
            {
                DashStyle = isSelected ? DashStyles.Dash : DashStyles.Solid
            };
            borderPen.Freeze();

            dc.DrawRoundedRectangle(bgBrush, borderPen, rect, 12, 12);

            // Lane Header Bar
            var headerRect = new Rect(rect.X, rect.Y, rect.Width, 34);
            Color headerBg = ParseColor(lane.HeaderColorHex, Color.FromRgb(14, 165, 233));
            var headerBrush = new SolidColorBrush(Color.FromArgb(24, headerBg.R, headerBg.G, headerBg.B));
            headerBrush.Freeze();
            dc.DrawRoundedRectangle(headerBrush, null, headerRect, 12, 12);

            // Lane Header Title
            string title = "⚙ " + lane.Title.ToUpperInvariant();
            Color headerColor = ParseColor(lane.HeaderColorHex, Color.FromRgb(100, 116, 139));
            var font = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
            var headerText = new FormattedText(
                title,
                CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                font,
                11,
                new SolidColorBrush(headerColor),
                VisualTreeHelper.GetDpi(this).PixelsPerDip
            );

            dc.DrawText(headerText, new Point(rect.X + 16, rect.Y + 9));

            if (_isDesignMode && isSelected)
            {
                DrawLaneHandles(dc, rect);
            }
        }

        private void DrawLaneHandles(DrawingContext dc, Rect b)
        {
            double r = 5.0 / _zoom;
            Point[] points = new Point[]
            {
                new Point(b.Left, b.Top),
                new Point(b.Left + b.Width / 2, b.Top),
                new Point(b.Right, b.Top),
                new Point(b.Right, b.Top + b.Height / 2),
                new Point(b.Right, b.Bottom),
                new Point(b.Left + b.Width / 2, b.Bottom),
                new Point(b.Left, b.Bottom),
                new Point(b.Left, b.Top + b.Height / 2)
            };

            var fill = Brushes.White;
            var pen = new Pen(new SolidColorBrush(Color.FromRgb(14, 165, 233)), 1.8 / _zoom);
            pen.Freeze();

            foreach (var pt in points)
            {
                dc.DrawRectangle(fill, pen, new Rect(pt.X - r, pt.Y - r, r * 2, r * 2));
            }
        }

        private void DrawConnection(DrawingContext dc, ProcessFlowConnection conn)
        {
            var srcNode = _definition.Nodes.FirstOrDefault(n => n.Id == conn.SourceNodeId);
            var tgtNode = _definition.Nodes.FirstOrDefault(n => n.Id == conn.TargetNodeId);
            if (srcNode == null || tgtNode == null) return;

            Point p1 = GetPortLocation(srcNode, conn.SourcePort);
            Point p2 = GetPortLocation(tgtNode, conn.TargetPort);

            Color stroke = ParseColor(conn.StrokeColorHex, Color.FromRgb(14, 165, 233));
            var brush = new SolidColorBrush(stroke);
            brush.Freeze();
            var pen = new Pen(brush, conn.StrokeThickness);
            if (conn.IsDashed) pen.DashStyle = DashStyles.Dash;
            pen.Freeze();

            var points = CalculateOrthogonalRoute(p1, p2, conn.SourcePort, conn.TargetPort);
            if (points.Count >= 2)
            {
                var geometry = new StreamGeometry();
                using (var ctx = geometry.Open())
                {
                    ctx.BeginFigure(points[0], false, false);
                    for (int i = 1; i < points.Count; i++)
                    {
                        ctx.LineTo(points[i], true, false);
                    }
                }
                geometry.Freeze();
                dc.DrawGeometry(null, pen, geometry);

                // Arrowhead
                DrawArrowhead(dc, brush, points[points.Count - 2], points[points.Count - 1], conn.StrokeThickness);

                // Label
                if (!string.IsNullOrWhiteSpace(conn.Label))
                {
                    DrawConnectionLabel(dc, conn.Label, points, stroke);
                }
            }
        }

        private List<Point> CalculateOrthogonalRoute(Point p1, Point p2, ProcessPortPosition sp, ProcessPortPosition tp)
        {
            var list = new List<Point> { p1 };

            if (Math.Abs(p1.X - p2.X) < 4 && p2.Y > p1.Y)
            {
                list.Add(p2);
                return list;
            }

            if (sp == ProcessPortPosition.Bottom && tp == ProcessPortPosition.Top)
            {
                double midY = (p1.Y + p2.Y) / 2;
                list.Add(new Point(p1.X, midY));
                list.Add(new Point(p2.X, midY));
            }
            else if (sp == ProcessPortPosition.Right && tp == ProcessPortPosition.Top)
            {
                list.Add(new Point(p2.X, p1.Y));
            }
            else if (sp == ProcessPortPosition.Left && tp == ProcessPortPosition.Top)
            {
                list.Add(new Point(p2.X, p1.Y));
            }
            else if (sp == ProcessPortPosition.Left && tp == ProcessPortPosition.Right)
            {
                double midX = (p1.X + p2.X) / 2;
                list.Add(new Point(midX, p1.Y));
                list.Add(new Point(midX, p2.Y));
            }
            else
            {
                double midX = (p1.X + p2.X) / 2;
                list.Add(new Point(midX, p1.Y));
                list.Add(new Point(midX, p2.Y));
            }

            list.Add(p2);
            return list;
        }

        private void DrawArrowhead(DrawingContext dc, Brush brush, Point from, Point to, double thickness)
        {
            double arrowSize = 6.0 + thickness;
            double dx = to.X - from.X;
            double dy = to.Y - from.Y;
            double len = Math.Sqrt(dx * dx + dy * dy);
            if (len < 0.001) return;

            double uX = dx / len;
            double uY = dy / len;
            double vX = -uY;
            double vY = uX;

            Point pLeft = new Point(to.X - uX * arrowSize + vX * (arrowSize * 0.5), to.Y - uY * arrowSize + vY * (arrowSize * 0.5));
            Point pRight = new Point(to.X - uX * arrowSize - vX * (arrowSize * 0.5), to.Y - uY * arrowSize - vY * (arrowSize * 0.5));

            var geom = new StreamGeometry();
            using (var ctx = geom.Open())
            {
                ctx.BeginFigure(to, true, true);
                ctx.LineTo(pLeft, true, false);
                ctx.LineTo(pRight, true, false);
            }
            geom.Freeze();
            dc.DrawGeometry(brush, null, geom);
        }

        private void DrawConnectionLabel(DrawingContext dc, string label, List<Point> points, Color color)
        {
            int midIdx = points.Count / 2;
            Point a = points[midIdx - 1];
            Point b = points[midIdx];
            Point center = new Point((a.X + b.X) / 2, (a.Y + b.Y) / 2);

            var typeface = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
            var text = new FormattedText(
                label,
                CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                typeface,
                10,
                new SolidColorBrush(color),
                VisualTreeHelper.GetDpi(this).PixelsPerDip
            );

            var rect = new Rect(center.X - text.Width / 2 - 6, center.Y - text.Height / 2 - 3, text.Width + 12, text.Height + 6);
            var bgBrush = new SolidColorBrush(Color.FromArgb(245, 255, 255, 255));
            bgBrush.Freeze();
            var pen = new Pen(new SolidColorBrush(color), 1.2);
            pen.Freeze();

            dc.DrawRoundedRectangle(bgBrush, pen, rect, 4, 4);
            dc.DrawText(text, new Point(rect.X + 6, rect.Y + 3));
        }

        private void DrawNode(DrawingContext dc, ProcessFlowNode node, bool isSelected, bool isHovered)
        {
            var bounds = new Rect(node.X, node.Y, node.Width, node.Height);

            switch (node.Shape)
            {
                case ProcessNodeShape.DecisionDiamond:
                    DrawDecisionDiamond(dc, node, bounds, isSelected, isHovered);
                    break;
                case ProcessNodeShape.StartTerminal:
                case ProcessNodeShape.EndTerminal:
                    DrawTerminalNode(dc, node, bounds, isSelected, isHovered);
                    break;
                case ProcessNodeShape.TaskCard:
                default:
                    DrawTaskCard(dc, node, bounds, isSelected, isHovered);
                    break;
            }

            if (_isDesignMode && isSelected)
            {
                DrawPortDots(dc, node);
            }
        }

        private void DrawTaskCard(DrawingContext dc, ProcessFlowNode node, Rect bounds, bool isSelected, bool isHovered)
        {
            Color headerColor = ParseColor(node.HeaderColorHex, Color.FromRgb(59, 130, 246));
            Color borderColor = isSelected ? Color.FromRgb(59, 130, 246) : (isHovered ? headerColor : ParseColor(node.BorderColorHex, Color.FromRgb(203, 213, 225)));
            double borderWidth = isSelected ? 2.2 : (isHovered ? 1.8 : 1.0);

            // Card Background & Border
            var borderPen = new Pen(new SolidColorBrush(borderColor), borderWidth);
            if (isSelected && _isDesignMode) borderPen.DashStyle = DashStyles.Dash;
            borderPen.Freeze();

            var bgBrush = new SolidColorBrush(Colors.White);
            bgBrush.Freeze();
            dc.DrawRoundedRectangle(bgBrush, borderPen, bounds, 10, 10);

            // Header Background Ribbon
            var headerRect = new Rect(bounds.X, bounds.Y, bounds.Width, 28);
            var headerBg = new SolidColorBrush(Color.FromArgb(20, headerColor.R, headerColor.G, headerColor.B));
            headerBg.Freeze();
            dc.DrawRoundedRectangle(headerBg, null, headerRect, 10, 10);

            // Header Text (Icon + Title)
            var titleTypeface = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
            var titleText = new FormattedText(
                $"{node.IconGlyph} {node.Title}",
                CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                titleTypeface,
                11.5,
                new SolidColorBrush(headerColor),
                VisualTreeHelper.GetDpi(this).PixelsPerDip
            );
            dc.DrawText(titleText, new Point(bounds.X + 10, bounds.Y + 5));

            // Subtitle Description
            if (!string.IsNullOrWhiteSpace(node.Subtitle))
            {
                var subTypeface = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Regular, FontStretches.Normal);
                var subText = new FormattedText(
                    node.Subtitle,
                    CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight,
                    subTypeface,
                    10.5,
                    new SolidColorBrush(Color.FromRgb(71, 85, 105)),
                    VisualTreeHelper.GetDpi(this).PixelsPerDip
                )
                {
                    MaxTextWidth = Math.Max(10, bounds.Width - 20),
                    MaxTextHeight = Math.Max(10, bounds.Height - 34)
                };
                dc.DrawText(subText, new Point(bounds.X + 10, bounds.Y + 32));
            }

            // Action Badge Indicator
            if (!string.IsNullOrWhiteSpace(node.ActionKey))
            {
                var badgeTypeface = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Regular, FontStretches.Normal);
                var badgeText = new FormattedText(
                    "⚡ Action",
                    CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight,
                    badgeTypeface,
                    9.0,
                    new SolidColorBrush(Color.FromRgb(148, 163, 184)),
                    VisualTreeHelper.GetDpi(this).PixelsPerDip
                );
                dc.DrawText(badgeText, new Point(bounds.Right - 46, bounds.Bottom - 16));
            }
        }

        private void DrawDecisionDiamond(DrawingContext dc, ProcessFlowNode node, Rect bounds, bool isSelected, bool isHovered)
        {
            Point top = new Point(bounds.X + bounds.Width / 2, bounds.Y);
            Point right = new Point(bounds.Right, bounds.Y + bounds.Height / 2);
            Point bottom = new Point(bounds.X + bounds.Width / 2, bounds.Bottom);
            Point left = new Point(bounds.X, bounds.Y + bounds.Height / 2);

            Color accent = ParseColor(node.HeaderColorHex, Color.FromRgb(2, 132, 199));
            Color border = isSelected ? Color.FromRgb(59, 130, 246) : (isHovered ? accent : ParseColor(node.BorderColorHex, Color.FromRgb(56, 189, 248)));
            double thick = isSelected ? 2.5 : (isHovered ? 2.0 : 1.4);

            var geom = new StreamGeometry();
            using (var ctx = geom.Open())
            {
                ctx.BeginFigure(top, true, true);
                ctx.LineTo(right, true, false);
                ctx.LineTo(bottom, true, false);
                ctx.LineTo(left, true, false);
            }
            geom.Freeze();

            var fill = new SolidColorBrush(Color.FromRgb(245, 250, 255));
            fill.Freeze();
            var pen = new Pen(new SolidColorBrush(border), thick);
            if (isSelected && _isDesignMode) pen.DashStyle = DashStyles.Dash;
            pen.Freeze();

            dc.DrawGeometry(fill, pen, geom);

            // Centered Title Text
            string text = node.Title;
            if (!string.IsNullOrWhiteSpace(node.Subtitle)) text += "\n" + node.Subtitle;

            var typeface = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
            var formatted = new FormattedText(
                text,
                CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                typeface,
                11,
                new SolidColorBrush(accent),
                VisualTreeHelper.GetDpi(this).PixelsPerDip
            )
            {
                TextAlignment = TextAlignment.Center,
                MaxTextWidth = bounds.Width - 16
            };
            dc.DrawText(formatted, new Point(bounds.X + 8, bounds.Y + (bounds.Height - formatted.Height) / 2));
        }

        private void DrawTerminalNode(DrawingContext dc, ProcessFlowNode node, Rect bounds, bool isSelected, bool isHovered)
        {
            Color bg = ParseColor(node.HeaderColorHex, Color.FromRgb(22, 163, 74));
            var fill = new SolidColorBrush(bg);
            fill.Freeze();
            var pen = new Pen(isSelected ? Brushes.White : new SolidColorBrush(Color.FromArgb(40, 0, 0, 0)), 2.0);
            pen.Freeze();

            dc.DrawRoundedRectangle(fill, pen, bounds, bounds.Height / 2, bounds.Height / 2);

            var typeface = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
            var text = new FormattedText(
                node.Title,
                CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                typeface,
                11,
                Brushes.White,
                VisualTreeHelper.GetDpi(this).PixelsPerDip
            )
            {
                TextAlignment = TextAlignment.Center,
                MaxTextWidth = bounds.Width
            };
            dc.DrawText(text, new Point(bounds.X, bounds.Y + (bounds.Height - text.Height) / 2));
        }

        private void DrawPortDots(DrawingContext dc, ProcessFlowNode node)
        {
            var ports = new ProcessPortPosition[] { ProcessPortPosition.Top, ProcessPortPosition.Bottom, ProcessPortPosition.Left, ProcessPortPosition.Right };
            var brush = new SolidColorBrush(Color.FromRgb(59, 130, 246));
            brush.Freeze();
            var pen = new Pen(Brushes.White, 1.5);
            pen.Freeze();

            foreach (var p in ports)
            {
                var pt = GetPortLocation(node, p);
                dc.DrawEllipse(brush, pen, pt, 4, 4);
            }
        }

        private void DrawHudOverlay(DrawingContext dc, double w, double h)
        {
            // Title & Description
            var titleTypeface = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
            var titleText = new FormattedText(
                _definition.Title,
                CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                titleTypeface,
                13.5,
                ZeroWpfTheme.TextPrimary,
                VisualTreeHelper.GetDpi(this).PixelsPerDip
            );
            dc.DrawText(titleText, new Point(24, 16));

            if (!string.IsNullOrWhiteSpace(_definition.Description))
            {
                var descTypeface = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Regular, FontStretches.Normal);
                var descText = new FormattedText(
                    "ℹ " + _definition.Description,
                    CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight,
                    descTypeface,
                    11,
                    ZeroWpfTheme.TextSecondary,
                    VisualTreeHelper.GetDpi(this).PixelsPerDip
                );
                dc.DrawText(descText, new Point(w - descText.Width - 24, 18));
            }

            // Mode Badge - Theme-aware glass pill with high contrast indicator dot & typography
            string modeTag = _isDesignMode ? "DESIGN MODE" : "RUN MODE";
            string modeTips = _isDesignMode 
                ? "•  Drag ports to link  •  Right-click: Configure  •  Del: Remove" 
                : "•  Ctrl+Wheel: Zoom  •  Wheel: Pan  •  Double-click: Fit view";
            Color indicatorColor = _isDesignMode ? Color.FromRgb(245, 158, 11) : Color.FromRgb(16, 185, 129);

            var tagTypeface = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
            var tipTypeface = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Regular, FontStretches.Normal);
            double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;

            var tagText = new FormattedText(modeTag, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, tagTypeface, 10.5, new SolidColorBrush(indicatorColor), dpi);
            var tipText = new FormattedText(modeTips, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, tipTypeface, 10.5, ZeroWpfTheme.TextSecondary, dpi);

            double totalW = 10 + 8 + 6 + tagText.Width + 4 + tipText.Width + 12;
            var badgeRect = new Rect(16, h - 36, totalW, 26);

            var badgePen = new Pen(ZeroWpfTheme.BorderDefault, 1.0);
            badgePen.Freeze();
            dc.DrawRoundedRectangle(ZeroWpfTheme.BgCard, badgePen, badgeRect, 13, 13);

            // Indicator dot
            var dotBrush = new SolidColorBrush(indicatorColor);
            dotBrush.Freeze();
            dc.DrawEllipse(dotBrush, null, new Point(badgeRect.X + 14, badgeRect.Y + 13), 4, 4);

            // Mode Tag
            dc.DrawText(tagText, new Point(badgeRect.X + 24, badgeRect.Y + 5));

            // Tips
            dc.DrawText(tipText, new Point(badgeRect.X + 24 + tagText.Width + 4, badgeRect.Y + 5));

            // Zoom Info Pill (Bottom Right)
            var zoomText = new FormattedText(
                $"{(_zoom * 100):0}%",
                CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                tagTypeface,
                11,
                ZeroWpfTheme.TextPrimary,
                dpi
            );

            var zoomRect = new Rect(w - zoomText.Width - 32, h - 36, zoomText.Width + 24, 26);
            dc.DrawRoundedRectangle(ZeroWpfTheme.BgCard, badgePen, zoomRect, 13, 13);
            dc.DrawText(zoomText, new Point(zoomRect.X + 12, zoomRect.Y + 5));
        }

        #endregion
    }
}
