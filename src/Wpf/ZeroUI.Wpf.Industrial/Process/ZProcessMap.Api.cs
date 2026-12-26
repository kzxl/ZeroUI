using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ZeroUI.Core.Icons;
using ZeroUI.Core.Process;
using ZeroUI.Wpf.Editors;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Wpf.Process
{
    public partial class ZProcessMap
    {
        #region Fluent Builder API & Persistence

        public void Clear()
        {
            _definition.Lanes.Clear();
            _definition.Nodes.Clear();
            _definition.Connections.Clear();
            _selectedNode = null;
            _hoveredNode = null;
            InvalidateVisual();
            DefinitionChanged?.Invoke(this, EventArgs.Empty);
        }

        public ProcessFlowNode AddNode(string id, string title, string subtitle, double x, double y, double width = 220, double height = 75, string actionKey = "", string icon = "📄", string headerColorHex = "#3B82F6", string? laneId = null)
        {
            var node = new ProcessFlowNode(id, title, subtitle, x, y, width, height)
            {
                Shape = ProcessNodeShape.TaskCard,
                ActionKey = actionKey,
                IconGlyph = icon,
                HeaderColorHex = headerColorHex,
                LaneId = laneId
            };
            _definition.Nodes.Add(node);
            InvalidateVisual();
            DefinitionChanged?.Invoke(this, EventArgs.Empty);
            return node;
        }

        public ProcessFlowNode AddDecision(string id, string title, string subtitle, double x, double y, double width = 180, double height = 80, string actionKey = "", string headerColorHex = "#0284C7", string? laneId = null)
        {
            var node = new ProcessFlowNode(id, title, subtitle, x, y, width, height)
            {
                Shape = ProcessNodeShape.DecisionDiamond,
                ActionKey = actionKey,
                IconGlyph = "🔍",
                HeaderColorHex = headerColorHex,
                BorderColorHex = "#38BDF8",
                LaneId = laneId
            };
            _definition.Nodes.Add(node);
            InvalidateVisual();
            DefinitionChanged?.Invoke(this, EventArgs.Empty);
            return node;
        }

        public ProcessFlowLane AddLane(string id, string title, double x, double y, double width, double height, string headerColorHex = "#64748B", string bgColorHex = "#F8FAFC")
        {
            var lane = new ProcessFlowLane(id, title, x, y, width, height)
            {
                HeaderColorHex = headerColorHex,
                BackgroundColorHex = bgColorHex
            };
            _definition.Lanes.Add(lane);
            InvalidateVisual();
            DefinitionChanged?.Invoke(this, EventArgs.Empty);
            return lane;
        }

        public ProcessFlowConnection AddConnection(string sourceNodeId, string targetNodeId, string label = "", string strokeColorHex = "#0EA5E9", ProcessPortPosition sourcePort = ProcessPortPosition.Bottom, ProcessPortPosition targetPort = ProcessPortPosition.Top, bool isDashed = false)
        {
            var conn = new ProcessFlowConnection(sourceNodeId, targetNodeId, label, strokeColorHex)
            {
                SourcePort = sourcePort,
                TargetPort = targetPort,
                IsDashed = isDashed,
                RoutingMode = ProcessRoutingMode.Orthogonal
            };
            _definition.Connections.Add(conn);
            InvalidateVisual();
            DefinitionChanged?.Invoke(this, EventArgs.Empty);
            return conn;
        }

        public void ZoomToFit(double padding = 40)
        {
            if (_definition.Nodes.Count == 0)
            {
                _zoom = 1.0;
                _panOffset = new Point(0, 0);
                InvalidateVisual();
                return;
            }

            double minX = double.MaxValue;
            double minY = double.MaxValue;
            double maxX = double.MinValue;
            double maxY = double.MinValue;

            foreach (var node in _definition.Nodes)
            {
                minX = Math.Min(minX, node.X);
                minY = Math.Min(minY, node.Y);
                maxX = Math.Max(maxX, node.X + node.Width);
                maxY = Math.Max(maxY, node.Y + node.Height);
            }

            double contentWidth = maxX - minX;
            double contentHeight = maxY - minY;

            if (contentWidth <= 0 || contentHeight <= 0)
            {
                _zoom = 1.0;
                _panOffset = new Point(0, 0);
                InvalidateVisual();
                return;
            }

            double availWidth = Math.Max(100, ActualWidth - padding * 2);
            double availHeight = Math.Max(100, ActualHeight - padding * 2);

            double targetZoom = Math.Min(availWidth / contentWidth, availHeight / contentHeight);
            targetZoom = Math.Max(0.25, Math.Min(1.5, targetZoom));

            _zoom = targetZoom;
            _panOffset = new Point(
                padding + (availWidth - contentWidth * _zoom) / 2.0 - minX * _zoom,
                padding + (availHeight - contentHeight * _zoom) / 2.0 - minY * _zoom
            );

            InvalidateVisual();
        }

        public void ZoomIn(double factor = 1.15)
        {
            Point center = new Point(ActualWidth / 2.0, ActualHeight / 2.0);
            double oldZoom = _zoom;
            ZoomFactor = _zoom * factor;
            _panOffset = new Point(
                center.X - (center.X - _panOffset.X) * (_zoom / oldZoom),
                center.Y - (center.Y - _panOffset.Y) * (_zoom / oldZoom)
            );
            InvalidateVisual();
        }

        public void ZoomOut(double factor = 0.87)
        {
            Point center = new Point(ActualWidth / 2.0, ActualHeight / 2.0);
            double oldZoom = _zoom;
            ZoomFactor = _zoom * factor;
            _panOffset = new Point(
                center.X - (center.X - _panOffset.X) * (_zoom / oldZoom),
                center.Y - (center.Y - _panOffset.Y) * (_zoom / oldZoom)
            );
            InvalidateVisual();
        }

        public void ResetZoom()
        {
            Point center = new Point(ActualWidth / 2.0, ActualHeight / 2.0);
            double oldZoom = _zoom;
            ZoomFactor = 1.0;
            _panOffset = new Point(
                center.X - (center.X - _panOffset.X) * (_zoom / oldZoom),
                center.Y - (center.Y - _panOffset.Y) * (_zoom / oldZoom)
            );
            InvalidateVisual();
        }

        public string ExportJson(bool indented = true)
        {
            return ProcessFlowSerializer.ToJson(_definition, indented);
        }

        public void ImportJson(string json)
        {
            Definition = ProcessFlowSerializer.FromJson(json);
        }

        #endregion
    }
}
