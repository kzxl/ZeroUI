using System.ComponentModel;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ZeroUI.Wpf.Theme;
using ZeroUI.Core.Scheduler;

namespace ZeroUI.Wpf.Scheduler
{
    [EditorBrowsable(EditorBrowsableState.Never)]
    public class ZMaintenancePlanner : FrameworkElement
    {
        public List<WorkOrder> WorkOrders { get; set; } = new List<WorkOrder>();
        public WorkOrderViewMode ViewMode { get; set; }

        public event EventHandler? WorkOrderClicked;
        protected virtual void OnWorkOrderClicked(EventArgs e) => WorkOrderClicked?.Invoke(this, e);

        public ZMaintenancePlanner()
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
