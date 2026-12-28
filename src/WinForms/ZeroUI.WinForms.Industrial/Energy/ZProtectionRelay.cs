using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace ZeroUI.WinForms.Industrial
{    /// <summary>
    /// ZProtectionRelay WinForms control.
    /// </summary>
    [ToolboxItem(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public class ZProtectionRelay : Control
    {        public string RelayState { get; set; } = string.Empty;
        public string TripCode { get; set; } = string.Empty;
        public bool ResetEnabled { get; set; }
        public event EventHandler ResetClicked;
        protected virtual void OnResetClicked(EventArgs e) => ResetClicked?.Invoke(this, e);
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
        }
    }

}
