using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using ZeroUI.WinForms.Theme;
using ZeroUI.Core.Scheduler;

namespace ZeroUI.WinForms.Scheduler
{
    [ToolboxItem(false)]
    [Category("ZeroUI")]
    [DefaultEvent("SlotClicked")]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public class ZResourceBoard : Control
    {
        public List<ResourceRow> Resources { get; set; }
        public int TimeSlotWidth { get; set; }
        public bool ShowConflicts { get; set; }

        public event EventHandler? SlotClicked;
        protected virtual void OnSlotClicked(EventArgs e) => SlotClicked?.Invoke(this, e);

        public ZResourceBoard()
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
