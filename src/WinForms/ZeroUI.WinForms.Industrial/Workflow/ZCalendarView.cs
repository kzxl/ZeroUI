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
    [DefaultEvent("DateClicked")]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public class ZCalendarView : Control
    {
        public List<CalendarEvent> Events { get; set; }
        public DateTime CurrentMonth { get; set; }
        public bool ShowWeekNumbers { get; set; }

        public event EventHandler? DateClicked;
        protected virtual void OnDateClicked(EventArgs e) => DateClicked?.Invoke(this, e);
        public event EventHandler? EventClicked;
        protected virtual void OnEventClicked(EventArgs e) => EventClicked?.Invoke(this, e);

        public ZCalendarView()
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
