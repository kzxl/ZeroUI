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
    [DefaultEvent("SelectionChanged")]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public class ZFlowDesigner : Control
    {
        public List<FlowNode> Nodes { get; set; }
        public List<FlowEdge> Edges { get; set; }
        public bool AllowEdit { get; set; }

        public event EventHandler? NodeAdded;
        protected virtual void OnNodeAdded(EventArgs e) => NodeAdded?.Invoke(this, e);
        public event EventHandler? EdgeAdded;
        protected virtual void OnEdgeAdded(EventArgs e) => EdgeAdded?.Invoke(this, e);
        public event EventHandler? SelectionChanged;
        protected virtual void OnSelectionChanged(EventArgs e) => SelectionChanged?.Invoke(this, e);

        public ZFlowDesigner()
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
