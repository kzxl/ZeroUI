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
    [DefaultEvent("CaptureCompleted")]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public class ZScreenCapture : Control
    {
        public ZeroUI.Core.Media.ScreenCaptureMode CaptureMode { get; set; }
        public Image? LastCapture { get; set; }

        public event EventHandler? CaptureCompleted;
        protected virtual void OnCaptureCompleted(EventArgs e) => CaptureCompleted?.Invoke(this, e);

        public ZScreenCapture()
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

        public void StartCapture() { }
    }

}
