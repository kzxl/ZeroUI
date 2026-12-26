using System.Collections.Concurrent;
using System.Windows;
using System.Windows.Media;
using System.Windows.Shapes;
using ZeroUI.Core.Icons;
using ZeroUI.Core.Theme;

namespace ZeroUI.Wpf.Icons
{
    /// <summary>
    /// Thread-safe cached vector icon renderer for WPF backed by <see cref="ZeroSvgPaths"/>.
    /// Produces crisp, DPI-independent 16x16 monochrome stroke icons using frozen geometries.
    /// </summary>
    public static class ZeroWpfVectorIcons
    {
        private static readonly ConcurrentDictionary<IconKey, Geometry> GeometryCache =
            new ConcurrentDictionary<IconKey, Geometry>();

        /// <summary>
        /// Returns a frozen 16x16 <see cref="Geometry"/> for the requested <paramref name="key"/>.
        /// </summary>
        public static Geometry GetGeometry(IconKey key)
        {
            return GeometryCache.GetOrAdd(key, static k =>
            {
                Geometry geo = Geometry.Parse(ZeroSvgPaths.GetPath(k));
                if (geo.CanFreeze) geo.Freeze();
                return geo;
            });
        }

        /// <summary>
        /// Creates a crisp WPF <see cref="Path"/> icon element aligned to <see cref="ZeroDesignMetrics.IconStandard"/>.
        /// When <paramref name="stroke"/> is null, binds dynamically to <c>ZeroUI.TextPrimary</c>.
        /// </summary>
        public static Path CreateIcon(
            IconKey key,
            double size = ZeroDesignMetrics.IconStandard,
            Brush? stroke = null,
            double strokeThickness = 1.4)
        {
            var path = new Path
            {
                Data = GetGeometry(key),
                Width = size,
                Height = size,
                Stretch = Stretch.Uniform,
                StrokeThickness = strokeThickness,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                SnapsToDevicePixels = true,
                IsHitTestVisible = false,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            };

            if (stroke != null)
            {
                path.Stroke = stroke;
            }
            else
            {
                path.SetResourceReference(Shape.StrokeProperty, "ZeroUI.TextPrimary");
            }

            return path;
        }

        /// <summary>
        /// Draws a cached vector icon directly onto a WPF <see cref="DrawingContext"/> inside <paramref name="bounds"/>.
        /// </summary>
        public static void Draw(DrawingContext dc, IconKey key, Rect bounds, Brush brush, double strokeThickness = 1.4)
        {
            if (dc == null || bounds.Width <= 1 || bounds.Height <= 1) return;
            var pen = new Pen(brush, strokeThickness)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round,
                LineJoin = PenLineJoin.Round
            };
            pen.Freeze();

            dc.PushTransform(new TranslateTransform(bounds.X, bounds.Y));
            dc.PushTransform(new ScaleTransform(bounds.Width / 16.0, bounds.Height / 16.0));
            dc.DrawGeometry(null, pen, GetGeometry(key));
            dc.Pop();
            dc.Pop();
        }
    }
}
