using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace ZeroUI.WinForms.Industrial
{    /// <summary>
    /// ZComfortZoneChart WinForms control.
    /// </summary>
    [ToolboxItem(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public class ZComfortZoneChart : Control
    {        public double Temperature { get; set; }
        public double Humidity { get; set; }
        public System.Drawing.RectangleF ComfortZone { get; set; }
        public bool ShowCurrentPoint { get; set; }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
        }
    }

}
