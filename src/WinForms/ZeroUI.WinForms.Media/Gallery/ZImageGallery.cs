using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using ZeroUI.WinForms.Theme;
using ZeroUI.Core.Media;

namespace ZeroUI.WinForms.Media
{
    [ToolboxItem(false)]
    [Category("ZeroUI")]
    [DefaultEvent("ImageChanged")]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public class ZImageGallery : Control
    {
        public List<GalleryImage> Images { get; set; }
        public int SelectedIndex { get; set; }
        public bool ShowThumbnailStrip { get; set; }
        public int SlideShowInterval { get; set; }

        public event EventHandler? ImageChanged;
        protected virtual void OnImageChanged(EventArgs e) => ImageChanged?.Invoke(this, e);

        public ZImageGallery()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            ZeroTheme.ThemeChanged += OnThemeChanged;
        }

        private void OnThemeChanged(object sender, EventArgs e) => Invalidate();

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                ZeroTheme.ThemeChanged -= OnThemeChanged;
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.Clear(ZeroTheme.Colors.Surface);
        }

}

}
