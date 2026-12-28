using System.ComponentModel;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ZeroUI.Wpf.Theme;
using ZeroUI.Core.Workflow;

namespace ZeroUI.Wpf.Workflow
{
    [EditorBrowsable(EditorBrowsableState.Never)]
    public class ZOrgChart : FrameworkElement
    {
        public OrgNode? RootNode { get; set; }
        public OrgChartOrientation Orientation { get; set; }
        public int NodeSpacing { get; set; }

        public event EventHandler? NodeClicked;
        protected virtual void OnNodeClicked(EventArgs e) => NodeClicked?.Invoke(this, e);

        public ZOrgChart()
        {
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            ZeroWpfTheme.ThemeChanged += OnThemeChanged;
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            ZeroWpfTheme.ThemeChanged -= OnThemeChanged;
        }

        private void OnThemeChanged() => InvalidateVisual();

        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);
            // drawingContext.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, ActualWidth, ActualHeight));
        }

}

}
