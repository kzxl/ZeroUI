using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace ZeroUI.WinForms.Industrial
{    public class SoeEvent { public DateTime Timestamp { get; set; } public string Source { get; set; } = string.Empty; public string Description { get; set; } = string.Empty; public int Priority { get; set; } }
    /// <summary>
    /// ZEventChronicle WinForms control.
    /// </summary>
    [ToolboxItem(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public class ZEventChronicle : Control
    {        public System.Collections.Generic.List<SoeEvent> Events { get; set; } = new System.Collections.Generic.List<SoeEvent>();
        public TimeSpan TimeRange { get; set; }
        public bool ShowFilter { get; set; }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
        }
    }

}
