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
    public class ZImageGallery : FrameworkElement
    {
        public List<GalleryImage> Images { get; set; } = new List<GalleryImage>();
        public int SelectedIndex { get; set; }
        public bool ShowThumbnailStrip { get; set; }
        public int SlideShowInterval { get; set; }

        public event EventHandler? ImageChanged;
        protected virtual void OnImageChanged(EventArgs e) => ImageChanged?.Invoke(this, e);

        public ZImageGallery()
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
