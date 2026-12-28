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
    public class ZShiftPlanner : FrameworkElement
    {
        public List<Employee> Employees { get; set; } = new List<Employee>();
        public List<Shift> Shifts { get; set; } = new List<Shift>();
        public TimeSpan DateRange { get; set; }

        public event EventHandler? ShiftChanged;
        protected virtual void OnShiftChanged(EventArgs e) => ShiftChanged?.Invoke(this, e);

        public ZShiftPlanner()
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
