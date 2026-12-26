using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using ZeroUI.WinForms.Theme;
using ZeroUI.Core.Media;

namespace ZeroUI.WinForms.Media
{
    [ToolboxItem(true)]
    [Category("ZeroUI")]
    [DefaultEvent("AnnotationAdded")]
    public class ZPdfAnnotator : Control
    {
        public string? DocumentPath { get; set; }
        public List<PdfAnnotation> Annotations { get; set; }
        public PdfAnnotationMode AnnotationMode { get; set; }

        public event EventHandler? AnnotationAdded;
        protected virtual void OnAnnotationAdded(EventArgs e) => AnnotationAdded?.Invoke(this, e);

        public ZPdfAnnotator()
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
