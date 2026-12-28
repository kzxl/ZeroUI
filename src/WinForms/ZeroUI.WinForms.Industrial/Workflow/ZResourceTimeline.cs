using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using ZeroUI.WinForms.Theme;
using ZeroUI.Core.Workflow;

namespace ZeroUI.WinForms.Workflow
{
    [ToolboxItem(false)]
    [Category("ZeroUI")]
    [DefaultEvent("AllocationClicked")]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public class ZResourceTimeline : Control
    {
        public List<Resource> Resources { get; set; }
        public TimeSpan TimeRange { get; set; }

        public event EventHandler? AllocationClicked;
        protected virtual void OnAllocationClicked(EventArgs e) => AllocationClicked?.Invoke(this, e);

        public ZResourceTimeline()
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
