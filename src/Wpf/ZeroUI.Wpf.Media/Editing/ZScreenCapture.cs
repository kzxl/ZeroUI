using System.ComponentModel;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ZeroUI.Wpf.Theme;
using ZeroUI.Core.Media;

namespace ZeroUI.Wpf.Media
{
    [EditorBrowsable(EditorBrowsableState.Never)]
    public class ZScreenCapture : FrameworkElement
    {
        public ScreenCaptureMode CaptureMode { get; set; }
        public object? LastCapture { get; set; }

        public event EventHandler? CaptureCompleted;
        protected virtual void OnCaptureCompleted(EventArgs e) => CaptureCompleted?.Invoke(this, e);

        public ZScreenCapture()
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

        public void StartCapture() { }
    }

}
