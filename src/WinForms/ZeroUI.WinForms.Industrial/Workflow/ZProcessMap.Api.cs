using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;
using ZeroUI.Core.Icons;
using ZeroUI.Core.Process;
using ZeroUI.WinForms.Editors;
using ZeroUI.WinForms.Icons;
using ZeroUI.WinForms.Rendering;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Workflow
{
    public partial class ZProcessMap
    {
        #region Fluent Dynamic Builder API

        /// <summary>
        /// Clears all nodes, lanes, and connections from the process map.
        /// </summary>
        public void Clear()
        {
            _definition.Lanes.Clear();
            _definition.Nodes.Clear();
            _definition.Connections.Clear();
            _selectedNode = null;
            _hoveredNode = null;
            Invalidate();
            DefinitionChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// Programmatically adds a process task card node.
        /// </summary>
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
            Invalidate();
            DefinitionChanged?.Invoke(this, EventArgs.Empty);
            return node;
        }

        /// <summary>
        /// Programmatically adds a decision diamond node.
        /// </summary>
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
            Invalidate();
            DefinitionChanged?.Invoke(this, EventArgs.Empty);
            return node;
        }

        /// <summary>
        /// Programmatically adds a swimlane boundary.
        /// </summary>
        public ProcessFlowLane AddLane(string id, string title, double x, double y, double width, double height, string headerColorHex = "#64748B", string bgColorHex = "#F8FAFC")
        {
            var lane = new ProcessFlowLane(id, title, x, y, width, height)
            {
                HeaderColorHex = headerColorHex,
                BackgroundColorHex = bgColorHex
            };
            _definition.Lanes.Add(lane);
            Invalidate();
            DefinitionChanged?.Invoke(this, EventArgs.Empty);
            return lane;
        }

        /// <summary>
        /// Programmatically adds a directional orthogonal connection between two steps.
        /// </summary>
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
            Invalidate();
            DefinitionChanged?.Invoke(this, EventArgs.Empty);
            return conn;
        }

        #endregion

        #region Zoom and Viewport Navigation API

        /// <summary>
        /// Automatically scales and centers the diagram to fit perfectly inside the viewport.
        /// </summary>
        public void ZoomToFit(int padding = 40)
        {
            if (_definition.Nodes.Count == 0)
            {
                _zoom = 1.0f;
                _panOffset = new PointF(0, 0);
                Invalidate();
                return;
            }

            float minX = float.MaxValue;
            float minY = float.MaxValue;
            float maxX = float.MinValue;
            float maxY = float.MinValue;

            foreach (var node in _definition.Nodes)
            {
                minX = Math.Min(minX, (float)node.X);
                minY = Math.Min(minY, (float)node.Y);
                maxX = Math.Max(maxX, (float)(node.X + node.Width));
                maxY = Math.Max(maxY, (float)(node.Y + node.Height));
            }

            float contentWidth = maxX - minX;
            float contentHeight = maxY - minY;

            if (contentWidth <= 0 || contentHeight <= 0)
            {
                _zoom = 1.0f;
                _panOffset = new PointF(0, 0);
                Invalidate();
                return;
            }

            float availWidth = Math.Max(100, Width - padding * 2);
            float availHeight = Math.Max(100, Height - padding * 2);

            float targetZoom = Math.Min(availWidth / contentWidth, availHeight / contentHeight);
            targetZoom = Math.Max(0.25f, Math.Min(1.5f, targetZoom));

            _zoom = targetZoom;
            _panOffset = new PointF(
                padding + (availWidth - contentWidth * _zoom) / 2f - minX * _zoom,
                padding + (availHeight - contentHeight * _zoom) / 2f - minY * _zoom
            );

            Invalidate();
        }

        /// <summary>
        /// Zooms in towards the center of the control viewport.
        /// </summary>
        public void ZoomIn(float factor = 1.15f)
        {
            PointF center = new PointF(Width / 2f, Height / 2f);
            float oldZoom = _zoom;
            ZoomFactor = _zoom * factor;
            _panOffset = new PointF(
                center.X - (center.X - _panOffset.X) * (_zoom / oldZoom),
                center.Y - (center.Y - _panOffset.Y) * (_zoom / oldZoom)
            );
            Invalidate();
        }

        /// <summary>
        /// Zooms out away from the center of the control viewport.
        /// </summary>
        public void ZoomOut(float factor = 0.87f)
        {
            PointF center = new PointF(Width / 2f, Height / 2f);
            float oldZoom = _zoom;
            ZoomFactor = _zoom * factor;
            _panOffset = new PointF(
                center.X - (center.X - _panOffset.X) * (_zoom / oldZoom),
                center.Y - (center.Y - _panOffset.Y) * (_zoom / oldZoom)
            );
            Invalidate();
        }

        /// <summary>
        /// Resets the zoom level to 100% (1.0x).
        /// </summary>
        public void ResetZoom()
        {
            PointF center = new PointF(Width / 2f, Height / 2f);
            float oldZoom = _zoom;
            ZoomFactor = 1.0f;
            _panOffset = new PointF(
                center.X - (center.X - _panOffset.X) * (_zoom / oldZoom),
                center.Y - (center.Y - _panOffset.Y) * (_zoom / oldZoom)
            );
            Invalidate();
        }

        #endregion

        #region Export & Persistence Methods

        /// <summary>
        /// Renders the current diagram onto an off-screen high-resolution bitmap image.
        /// </summary>
        /// <param name="scale">Scale multiplier (e.g. 1.0f for normal, 2.0f or 3.0f for high-DPI print quality).</param>
        /// <param name="padding">Margin padding in pixels around the bounding box.</param>
        public Bitmap RenderToBitmap(float scale = 2.0f, int padding = 40)
        {
            float minX = float.MaxValue, minY = float.MaxValue;
            float maxX = float.MinValue, maxY = float.MinValue;

            foreach (var lane in _definition.Lanes)
            {
                minX = Math.Min(minX, (float)lane.X);
                minY = Math.Min(minY, (float)lane.Y);
                maxX = Math.Max(maxX, (float)(lane.X + lane.Width));
                maxY = Math.Max(maxY, (float)(lane.Y + lane.Height));
            }
            foreach (var node in _definition.Nodes)
            {
                minX = Math.Min(minX, (float)node.X);
                minY = Math.Min(minY, (float)node.Y);
                maxX = Math.Max(maxX, (float)(node.X + node.Width));
                maxY = Math.Max(maxY, (float)(node.Y + node.Height));
            }

            if (minX >= maxX || minY >= maxY)
            {
                minX = 0; minY = 0; maxX = 800; maxY = 600;
            }

            float contentW = (maxX - minX) + padding * 2;
            float contentH = (maxY - minY) + padding * 2;
            int bmpW = Math.Max(100, (int)(contentW * scale));
            int bmpH = Math.Max(100, (int)(contentH * scale));

            var bmp = new Bitmap(bmpW, bmpH);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;

                Color bg = ZeroTheme.Colors.Background;
                using (var bgBrush = new SolidBrush(bg))
                {
                    g.FillRectangle(bgBrush, 0, 0, bmpW, bmpH);
                }

                g.ScaleTransform(scale, scale);
                g.TranslateTransform(padding - minX, padding - minY);

                foreach (var lane in _definition.Lanes)
                {
                    DrawLane(g, lane);
                }
                foreach (var conn in _definition.Connections)
                {
                    DrawConnection(g, conn, false, false);
                }
                foreach (var node in _definition.Nodes)
                {
                    DrawNode(g, node, false, false);
                }
            }

            return bmp;
        }

        /// <summary>
        /// Exports the current diagram directly to an image file (PNG, JPEG, BMP).
        /// </summary>
        public void ExportAsImage(string filePath, System.Drawing.Imaging.ImageFormat? format = null, float scale = 2.0f)
        {
            if (string.IsNullOrWhiteSpace(filePath)) throw new ArgumentNullException(nameof(filePath));
            format ??= System.Drawing.Imaging.ImageFormat.Png;
            using var bmp = RenderToBitmap(scale);
            bmp.Save(filePath, format);
        }

        /// <summary>
        /// Exports the current process diagram definition to a clean JSON string.
        /// </summary>
        public string ExportJson(bool indented = true)
        {
            return ProcessFlowSerializer.ToJson(_definition, indented);
        }

        /// <summary>
        /// Imports and loads a process diagram definition from a JSON string.
        /// </summary>
        public void ImportJson(string json)
        {
            Definition = ProcessFlowSerializer.FromJson(json);
        }

        #endregion
    }
}
