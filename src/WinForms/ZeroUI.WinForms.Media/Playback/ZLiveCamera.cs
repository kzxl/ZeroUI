using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Media
{
    [ToolboxItem(false)]
    [Category("ZeroUI")]
    
    [EditorBrowsable(EditorBrowsableState.Never)]
    public class ZLiveCamera : Control
    {
        public string? StreamUrl { get; set; }
        public bool IsPlaying { get; set; }
        public bool ShowControls { get; set; }

public ZLiveCamera()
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

        public void Play() { }
        public void Pause() { }
        public void TakeSnapshot() { }
    }

}
