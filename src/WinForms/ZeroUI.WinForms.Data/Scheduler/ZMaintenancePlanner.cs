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
    [DefaultEvent("WorkOrderClicked")]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public class ZMaintenancePlanner : Control
    {
        public List<WorkOrder> WorkOrders { get; set; }
        public WorkOrderViewMode ViewMode { get; set; }

        public event EventHandler? WorkOrderClicked;
        protected virtual void OnWorkOrderClicked(EventArgs e) => WorkOrderClicked?.Invoke(this, e);

        public ZMaintenancePlanner()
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
