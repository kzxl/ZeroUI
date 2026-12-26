using System;

namespace ZeroUI.Core.Process
{
    /// <summary>
    /// Platform-neutral 2D floating-point coordinate.
    /// </summary>
    public readonly struct ZeroPoint2D
    {
        public readonly double X;
        public readonly double Y;

        public ZeroPoint2D(double x, double y)
        {
            X = x;
            Y = y;
        }
    }

    /// <summary>
    /// Platform-neutral 2D axis-aligned bounding box.
    /// </summary>
    public readonly struct ZeroRect2D
    {
        public readonly double X;
        public readonly double Y;
        public readonly double Width;
        public readonly double Height;

        public ZeroRect2D(double x, double y, double width, double height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        public bool IsEmpty => Width <= 0 || Height <= 0;
    }

    /// <summary>
    /// Pure geometry and viewport camera math shared by WinForms and WPF <c>ZProcessMap</c>.
    /// </summary>
    public static class ProcessMapEngine
    {
        public static ZeroPoint2D GetPortLocation(ProcessFlowNode node, ProcessPortPosition port)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));

            double x = node.X;
            double y = node.Y;
            double w = node.Width;
            double h = node.Height;

            return port switch
            {
                ProcessPortPosition.Top => new ZeroPoint2D(x + (w * 0.5), y),
                ProcessPortPosition.Bottom => new ZeroPoint2D(x + (w * 0.5), y + h),
                ProcessPortPosition.Left => new ZeroPoint2D(x, y + (h * 0.5)),
                ProcessPortPosition.Right => new ZeroPoint2D(x + w, y + (h * 0.5)),
                _ => new ZeroPoint2D(x + (w * 0.5), y + (h * 0.5))
            };
        }

        public static ZeroPoint2D WorldToScreen(double wx, double wy, double panX, double panY, double zoom)
        {
            return new ZeroPoint2D((wx * zoom) + panX, (wy * zoom) + panY);
        }

        public static ZeroPoint2D ScreenToWorld(double sx, double sy, double panX, double panY, double zoom)
        {
            double safeZoom = zoom <= 0 ? 1.0 : zoom;
            return new ZeroPoint2D((sx - panX) / safeZoom, (sy - panY) / safeZoom);
        }

        public static ZeroRect2D ComputeContentBounds(ProcessFlowDefinition definition, double padding = 40.0)
        {
            if (definition == null || (definition.Nodes.Count == 0 && definition.Lanes.Count == 0))
            {
                return new ZeroRect2D(0, 0, 0, 0);
            }

            double minX = double.MaxValue;
            double minY = double.MaxValue;
            double maxX = double.MinValue;
            double maxY = double.MinValue;

            for (int i = 0; i < definition.Lanes.Count; i++)
            {
                var lane = definition.Lanes[i];
                if (lane.X < minX) minX = lane.X;
                if (lane.Y < minY) minY = lane.Y;
                if (lane.X + lane.Width > maxX) maxX = lane.X + lane.Width;
                if (lane.Y + lane.Height > maxY) maxY = lane.Y + lane.Height;
            }

            for (int i = 0; i < definition.Nodes.Count; i++)
            {
                var node = definition.Nodes[i];
                if (node.X < minX) minX = node.X;
                if (node.Y < minY) minY = node.Y;
                if (node.X + node.Width > maxX) maxX = node.X + node.Width;
                if (node.Y + node.Height > maxY) maxY = node.Y + node.Height;
            }

            return new ZeroRect2D(
                minX - padding,
                minY - padding,
                (maxX - minX) + (padding * 2.0),
                (maxY - minY) + (padding * 2.0));
        }

        public static (double Zoom, double PanX, double PanY) ComputeZoomToFit(
            ZeroRect2D contentBounds,
            double viewportWidth,
            double viewportHeight,
            double minZoom = 0.25,
            double maxZoom = 2.0)
        {
            if (contentBounds.IsEmpty || viewportWidth <= 0 || viewportHeight <= 0)
            {
                return (1.0, 0.0, 0.0);
            }

            double zoomX = viewportWidth / contentBounds.Width;
            double zoomY = viewportHeight / contentBounds.Height;
            double zoom = Math.Max(minZoom, Math.Min(maxZoom, Math.Min(zoomX, zoomY)));

            double panX = ((viewportWidth - (contentBounds.Width * zoom)) * 0.5) - (contentBounds.X * zoom);
            double panY = ((viewportHeight - (contentBounds.Height * zoom)) * 0.5) - (contentBounds.Y * zoom);

            return (zoom, panX, panY);
        }
    }
}
