using System.ComponentModel;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ZeroUI.Wpf.Theme;
using ZeroUI.Core.Workflow;

namespace ZeroUI.Wpf.Workflow
{
    [EditorBrowsable(EditorBrowsableState.Never)]
    public class ZFlowDesigner : FrameworkElement
    {
        public List<FlowNode> Nodes { get; set; } = new List<FlowNode>();
        public List<FlowEdge> Edges { get; set; } = new List<FlowEdge>();
        public bool AllowEdit { get; set; }

        public event EventHandler? NodeAdded;
        protected virtual void OnNodeAdded(EventArgs e) => NodeAdded?.Invoke(this, e);
        public event EventHandler? EdgeAdded;
        protected virtual void OnEdgeAdded(EventArgs e) => EdgeAdded?.Invoke(this, e);
        public event EventHandler? SelectionChanged;
        protected virtual void OnSelectionChanged(EventArgs e) => SelectionChanged?.Invoke(this, e);

        public ZFlowDesigner()
        {
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            ZeroWpfTheme.ThemeChanged += OnThemeChanged;
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            ZeroWpfTheme.ThemeChanged -= OnThemeChanged;
        }

        private void OnThemeChanged() => InvalidateVisual();

        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);
            // drawingContext.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, ActualWidth, ActualHeight));
        }

}

}
