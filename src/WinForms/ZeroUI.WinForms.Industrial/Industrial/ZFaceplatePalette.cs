using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace ZeroUI.WinForms.Industrial
{    public class FaceplateTemplate { public string Name { get; set; } = string.Empty; public string Glyph { get; set; } = string.Empty; public string Type { get; set; } = string.Empty; }
    /// <summary>
    /// ZFaceplatePalette WinForms control.
    /// </summary>
    [ToolboxItem(false)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public class ZFaceplatePalette : Control
    {        public System.Collections.Generic.List<FaceplateTemplate> Templates { get; set; } = new System.Collections.Generic.List<FaceplateTemplate>();
        public event EventHandler TemplateSelected;
        protected virtual void OnTemplateSelected(EventArgs e) => TemplateSelected?.Invoke(this, e);
        public event EventHandler TemplateDragStarted;
        protected virtual void OnTemplateDragStarted(EventArgs e) => TemplateDragStarted?.Invoke(this, e);
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
        }
    }

}
