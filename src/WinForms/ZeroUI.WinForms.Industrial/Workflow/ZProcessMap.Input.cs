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
        #region Mouse Interaction & Events

        private ProcessFlowNode? HitTestNode(PointF worldPt)
        {
            for (int i = _definition.Nodes.Count - 1; i >= 0; i--)
            {
                var n = _definition.Nodes[i];
                var rect = new RectangleF((float)n.X, (float)n.Y, (float)n.Width, (float)n.Height);
                if (rect.Contains(worldPt))
                {
                    return n;
                }
            }
            return null;
        }

        public bool HitTestPort(PointF worldPt, out ProcessFlowNode? hitNode, out ProcessPortPosition hitPort)
        {
            hitNode = null;
            hitPort = ProcessPortPosition.Center;
            if (!_isDesignMode) return false;

            float threshold = 12f / _zoom;
            var ports = new[] { ProcessPortPosition.Top, ProcessPortPosition.Bottom, ProcessPortPosition.Left, ProcessPortPosition.Right };

            var candidates = new List<ProcessFlowNode>();
            if (_hoveredNode != null) candidates.Add(_hoveredNode);
            if (_selectedNode != null && _selectedNode != _hoveredNode) candidates.Add(_selectedNode);
            foreach (var n in _definition.Nodes)
            {
                if (!candidates.Contains(n)) candidates.Add(n);
            }

            foreach (var node in candidates)
            {
                foreach (var p in ports)
                {
                    var pt = GetPortLocation(node, p);
                    float dx = worldPt.X - pt.X;
                    float dy = worldPt.Y - pt.Y;
                    if ((dx * dx + dy * dy) <= threshold * threshold)
                    {
                        hitNode = node;
                        hitPort = p;
                        return true;
                    }
                }
            }
            return false;
        }

        public ProcessFlowConnection? HitTestConnection(PointF worldPt)
        {
            float threshold = 8f / _zoom;
            foreach (var conn in _definition.Connections)
            {
                var srcNode = _definition.Nodes.FirstOrDefault(n => n.Id == conn.SourceNodeId);
                var tgtNode = _definition.Nodes.FirstOrDefault(n => n.Id == conn.TargetNodeId);
                if (srcNode == null || tgtNode == null) continue;

                PointF p1 = GetPortLocation(srcNode, conn.SourcePort);
                PointF p2 = GetPortLocation(tgtNode, conn.TargetPort);
                var points = CalculateOrthogonalRoute(p1, p2, conn.SourcePort, conn.TargetPort);
                for (int i = 0; i < points.Length - 1; i++)
                {
                    if (DistanceToLineSegment(worldPt, points[i], points[i + 1]) <= threshold)
                    {
                        return conn;
                    }
                }
            }
            return null;
        }

        private static float DistanceToLineSegment(PointF pt, PointF a, PointF b)
        {
            float dx = b.X - a.X;
            float dy = b.Y - a.Y;
            float lenSq = dx * dx + dy * dy;
            if (lenSq < 0.0001f)
            {
                float ddx = pt.X - a.X;
                float ddy = pt.Y - a.Y;
                return (float)Math.Sqrt(ddx * ddx + ddy * ddy);
            }
            float t = Math.Max(0, Math.Min(1, ((pt.X - a.X) * dx + (pt.Y - a.Y) * dy) / lenSq));
            PointF proj = new PointF(a.X + t * dx, a.Y + t * dy);
            float px = pt.X - proj.X;
            float py = pt.Y - proj.Y;
            return (float)Math.Sqrt(px * px + py * py);
        }

        private static ProcessPortPosition GetBestSourcePort(ProcessFlowNode from, ProcessFlowNode to)
        {
            double dx = to.X - from.X;
            double dy = to.Y - from.Y;
            if (Math.Abs(dx) > Math.Abs(dy))
            {
                return dx > 0 ? ProcessPortPosition.Right : ProcessPortPosition.Left;
            }
            else
            {
                return dy > 0 ? ProcessPortPosition.Bottom : ProcessPortPosition.Top;
            }
        }

        private static ProcessPortPosition GetBestTargetPort(ProcessFlowNode from, ProcessFlowNode to, ProcessPortPosition sp)
        {
            return sp switch
            {
                ProcessPortPosition.Right => ProcessPortPosition.Left,
                ProcessPortPosition.Left => ProcessPortPosition.Right,
                ProcessPortPosition.Bottom => ProcessPortPosition.Top,
                ProcessPortPosition.Top => ProcessPortPosition.Bottom,
                _ => ProcessPortPosition.Top
            };
        }

        private void ApplyLaneResize(float dx, float dy)
        {
            if (_selectedLane == null) return;
            const float minW = 160f;
            const float minH = 100f;

            float x = _laneInitialBounds.X;
            float y = _laneInitialBounds.Y;
            float w = _laneInitialBounds.Width;
            float h = _laneInitialBounds.Height;

            switch (_activeLaneHandle)
            {
                case LaneResizeHandle.HeaderMove:
                    _selectedLane.X = Math.Max(0, x + dx);
                    _selectedLane.Y = Math.Max(0, y + dy);
                    foreach (var kvp in _laneNodeInitialPositions)
                    {
                        var n = _definition.Nodes.FirstOrDefault(node => node.Id == kvp.Key);
                        if (n != null)
                        {
                            n.X = Math.Max(0, kvp.Value.X + dx);
                            n.Y = Math.Max(0, kvp.Value.Y + dy);
                        }
                    }
                    break;

                case LaneResizeHandle.Right:
                    _selectedLane.Width = Math.Max(minW, w + dx);
                    break;

                case LaneResizeHandle.Bottom:
                    _selectedLane.Height = Math.Max(minH, h + dy);
                    break;

                case LaneResizeHandle.BottomRight:
                    _selectedLane.Width = Math.Max(minW, w + dx);
                    _selectedLane.Height = Math.Max(minH, h + dy);
                    break;

                case LaneResizeHandle.Left:
                    float newWLeft = w - dx;
                    if (newWLeft >= minW)
                    {
                        _selectedLane.X = x + dx;
                        _selectedLane.Width = newWLeft;
                    }
                    else
                    {
                        _selectedLane.X = x + (w - minW);
                        _selectedLane.Width = minW;
                    }
                    break;

                case LaneResizeHandle.Top:
                    float newHTop = h - dy;
                    if (newHTop >= minH)
                    {
                        _selectedLane.Y = y + dy;
                        _selectedLane.Height = newHTop;
                    }
                    else
                    {
                        _selectedLane.Y = y + (h - minH);
                        _selectedLane.Height = minH;
                    }
                    break;

                case LaneResizeHandle.TopLeft:
                    float newWTL = w - dx;
                    if (newWTL >= minW)
                    {
                        _selectedLane.X = x + dx;
                        _selectedLane.Width = newWTL;
                    }
                    else
                    {
                        _selectedLane.X = x + (w - minW);
                        _selectedLane.Width = minW;
                    }

                    float newHTL = h - dy;
                    if (newHTL >= minH)
                    {
                        _selectedLane.Y = y + dy;
                        _selectedLane.Height = newHTL;
                    }
                    else
                    {
                        _selectedLane.Y = y + (h - minH);
                        _selectedLane.Height = minH;
                    }
                    break;

                case LaneResizeHandle.TopRight:
                    _selectedLane.Width = Math.Max(minW, w + dx);
                    float newHTR = h - dy;
                    if (newHTR >= minH)
                    {
                        _selectedLane.Y = y + dy;
                        _selectedLane.Height = newHTR;
                    }
                    else
                    {
                        _selectedLane.Y = y + (h - minH);
                        _selectedLane.Height = minH;
                    }
                    break;

                case LaneResizeHandle.BottomLeft:
                    float newWBL = w - dx;
                    if (newWBL >= minW)
                    {
                        _selectedLane.X = x + dx;
                        _selectedLane.Width = newWBL;
                    }
                    else
                    {
                        _selectedLane.X = x + (w - minW);
                        _selectedLane.Width = minW;
                    }
                    _selectedLane.Height = Math.Max(minH, h + dy);
                    break;
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();

            // 0a. Check Top Control Bar interaction
            if (e.Button == MouseButtons.Left && _showControlBar)
            {
                var barBtn = HitTestControlBar(e.Location);
                if (barBtn != ControlBarButton.None)
                {
                    switch (barBtn)
                    {
                        case ControlBarButton.View:
                            IsDesignMode = false;
                            break;
                        case ControlBarButton.Design:
                            IsDesignMode = true;
                            break;
                        case ControlBarButton.Save:
                            IsDirty = false;
                            SaveRequested?.Invoke(this, EventArgs.Empty);
                            break;
                        case ControlBarButton.Reset:
                            ResetRequested?.Invoke(this, EventArgs.Empty);
                            break;
                    }
                    Invalidate();
                    return;
                }
            }

            // 0b. Check Zoom HUD interaction
            var hudBtn = HitTestZoomHud(e.Location);
            if (hudBtn != ZoomHudButton.None)
            {
                switch (hudBtn)
                {
                    case ZoomHudButton.ZoomOut:
                        ZoomOut();
                        break;
                    case ZoomHudButton.ResetZoom:
                        ResetZoom();
                        break;
                    case ZoomHudButton.ZoomIn:
                        ZoomIn();
                        break;
                    case ZoomHudButton.Fit:
                        ZoomToFit();
                        break;
                }
                return;
            }

            PointF worldPt = ScreenToWorld(e.Location);

            // 0c. Check Minimap radar interaction
            if (_showMinimap && e.Button == MouseButtons.Left && GetMinimapRect().Contains(e.Location))
            {
                _isDraggingMinimap = true;
                Capture = true;
                PanToMinimapPoint(e.Location);
                return;
            }

            if (e.Button == MouseButtons.Middle || (e.Button == MouseButtons.Right && _selectedNode == null && _selectedConnection == null && _selectedLane == null && _selectedNodes.Count == 0))
            {
                _isPanning = true;
                _panStartMouse = e.Location;
                _panStartOffset = _panOffset;
                Capture = true;
                return;
            }

            if (e.Button == MouseButtons.Left)
            {
                // 1. Check if starting connection drag from a port in design mode
                if (_isDesignMode && HitTestPort(worldPt, out var pNode, out var pPort) && pNode != null)
                {
                    _isConnecting = true;
                    _connectSourceNode = pNode;
                    _connectSourcePort = pPort;
                    _connectCurrentMouse = worldPt;
                    Capture = true;
                    Invalidate();
                    return;
                }

                // 2. Check if interacting with SelectedLane handles in design mode
                if (_isDesignMode && _selectedLane != null)
                {
                    var handle = HitTestLaneHandle(_selectedLane, worldPt);
                    if (handle != LaneResizeHandle.None)
                    {
                        _activeLaneHandle = handle;
                        _laneResizeStartMouse = worldPt;
                        _laneInitialBounds = new RectangleF((float)_selectedLane.X, (float)_selectedLane.Y, (float)_selectedLane.Width, (float)_selectedLane.Height);
                        _laneNodeInitialPositions.Clear();
                        foreach (var n in _definition.Nodes.Where(n => n.LaneId == _selectedLane.Id || _selectedLane.Contains(n.X + n.Width / 2, n.Y + n.Height / 2)))
                        {
                            _laneNodeInitialPositions[n.Id] = new PointF((float)n.X, (float)n.Y);
                        }
                        Capture = true;
                        Invalidate();
                        return;
                    }
                }

                // 3. Check if clicking on node
                var hit = HitTestNode(worldPt);
                if (hit != null)
                {
                    bool isModifier = ModifierKeys.HasFlag(Keys.Control) || ModifierKeys.HasFlag(Keys.Shift);
                    if (isModifier)
                    {
                        if (_selectedNodes.Contains(hit))
                        {
                            _selectedNodes.Remove(hit);
                            _selectedNode = _selectedNodes.LastOrDefault();
                        }
                        else
                        {
                            _selectedNodes.Add(hit);
                            _selectedNode = hit;
                        }
                    }
                    else
                    {
                        if (!_selectedNodes.Contains(hit))
                        {
                            _selectedNodes.Clear();
                            _selectedNodes.Add(hit);
                            _selectedNode = hit;
                        }
                    }

                    _selectedLane = null;
                    _selectedConnection = null;

                    if (_isDesignMode)
                    {
                        _isDraggingNode = true;
                        _nodeDragStartMouse = e.Location;
                        _nodeDragStartPos = new PointF((float)hit.X, (float)hit.Y);
                        _multiNodeDragInitialPositions.Clear();
                        foreach (var node in _selectedNodes)
                        {
                            _multiNodeDragInitialPositions[node.Id] = new PointF((float)node.X, (float)node.Y);
                        }
                        Capture = true;
                    }
                    Invalidate();
                    return;
                }

                // 4. Check if clicking on connection line
                var hitConn = HitTestConnection(worldPt);
                if (hitConn != null)
                {
                    _selectedConnection = hitConn;
                    _selectedNode = null;
                    _selectedNodes.Clear();
                    SelectedLane = null;
                    Invalidate();
                    return;
                }

                // 5. Check if clicking on Swimlane
                var hitLane = HitTestLane(worldPt);
                if (hitLane != null)
                {
                    SelectedLane = hitLane;
                    _selectedNode = null;
                    _selectedNodes.Clear();
                    _selectedConnection = null;

                    if (_isDesignMode && (worldPt.Y <= hitLane.Y + 36 || ModifierKeys.HasFlag(Keys.Shift)))
                    {
                        _activeLaneHandle = LaneResizeHandle.HeaderMove;
                        _laneResizeStartMouse = worldPt;
                        _laneInitialBounds = new RectangleF((float)hitLane.X, (float)hitLane.Y, (float)hitLane.Width, (float)hitLane.Height);
                        _laneNodeInitialPositions.Clear();
                        foreach (var n in _definition.Nodes.Where(n => n.LaneId == hitLane.Id || hitLane.Contains(n.X + n.Width / 2, n.Y + n.Height / 2)))
                        {
                            _laneNodeInitialPositions[n.Id] = new PointF((float)n.X, (float)n.Y);
                        }
                        Capture = true;
                    }
                    Invalidate();
                    return;
                }

                // 6. Clicking on blank canvas
                _selectedNode = null;
                _selectedNodes.Clear();
                SelectedLane = null;
                _selectedConnection = null;

                if (_isDesignMode && !ModifierKeys.HasFlag(Keys.Space))
                {
                    _isMarqueeSelecting = true;
                    _marqueeStartWorld = worldPt;
                    _marqueeCurrentWorld = worldPt;
                    Capture = true;
                    Invalidate();
                }
                else
                {
                    _isPanning = true;
                    _panStartMouse = e.Location;
                    _panStartOffset = _panOffset;
                    Capture = true;
                    Invalidate();
                }
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            // Check Minimap drag
            if (_isDraggingMinimap)
            {
                PanToMinimapPoint(e.Location);
                return;
            }

            // Check Control Bar hover
            if (_showControlBar)
            {
                var barBtn = HitTestControlBar(e.Location);
                if (barBtn != _hoveredControlBarButton)
                {
                    _hoveredControlBarButton = barBtn;
                    Invalidate();
                }
                if (barBtn != ControlBarButton.None)
                {
                    Cursor = Cursors.Hand;
                    return;
                }
            }

            // Check Zoom HUD hover
            var hudBtn = HitTestZoomHud(e.Location);
            if (hudBtn != _hoveredHudButton)
            {
                _hoveredHudButton = hudBtn;
                Invalidate();
            }
            if (hudBtn != ZoomHudButton.None)
            {
                Cursor = Cursors.Hand;
                return;
            }

            // Check Minimap hover
            if (_showMinimap && GetMinimapRect().Contains(e.Location))
            {
                Cursor = Cursors.Hand;
                return;
            }

            PointF worldPt = ScreenToWorld(e.Location);

            if (_isMarqueeSelecting)
            {
                _marqueeCurrentWorld = worldPt;
                var mRect = GetMarqueeBoundsWorld();
                _selectedNodes.Clear();
                foreach (var node in _definition.Nodes)
                {
                    var nRect = new RectangleF((float)node.X, (float)node.Y, (float)node.Width, (float)node.Height);
                    if (mRect.IntersectsWith(nRect))
                    {
                        _selectedNodes.Add(node);
                    }
                }
                _selectedNode = _selectedNodes.LastOrDefault();
                Invalidate();
                return;
            }

            if (_activeLaneHandle != LaneResizeHandle.None && _selectedLane != null && _isDesignMode)
            {
                float dx = worldPt.X - _laneResizeStartMouse.X;
                float dy = worldPt.Y - _laneResizeStartMouse.Y;
                ApplyLaneResize(dx, dy);
                Invalidate();
                return;
            }

            if (_isConnecting)
            {
                _connectCurrentMouse = worldPt;
                HitTestPort(worldPt, out _hoveredPortNode, out var hp);
                _hoveredPort = hp;
                Cursor = Cursors.Cross;
                Invalidate();
                return;
            }

            if (_isPanning)
            {
                _panOffset = new PointF(
                    _panStartOffset.X + (e.X - _panStartMouse.X),
                    _panStartOffset.Y + (e.Y - _panStartMouse.Y)
                );
                Invalidate();
                return;
            }

            if (_isDraggingNode && _isDesignMode)
            {
                float dx = (e.X - _nodeDragStartMouse.X) / _zoom;
                float dy = (e.Y - _nodeDragStartMouse.Y) / _zoom;

                foreach (var node in _selectedNodes)
                {
                    if (_multiNodeDragInitialPositions.TryGetValue(node.Id, out var initPos))
                    {
                        node.X = Math.Max(0, initPos.X + dx);
                        node.Y = Math.Max(0, initPos.Y + dy);
                    }
                }
                InvalidateRouteCache();
                IsDirty = true;
                Invalidate();
                return;
            }

            // Check lane handles cursor in design mode
            if (_isDesignMode && _selectedLane != null && !_isPanning && !_isDraggingNode && !_isConnecting)
            {
                var handle = HitTestLaneHandle(_selectedLane, worldPt);
                _hoveredLaneHandle = handle;
                switch (handle)
                {
                    case LaneResizeHandle.TopLeft:
                    case LaneResizeHandle.BottomRight:
                        Cursor = Cursors.SizeNWSE;
                        return;
                    case LaneResizeHandle.TopRight:
                    case LaneResizeHandle.BottomLeft:
                        Cursor = Cursors.SizeNESW;
                        return;
                    case LaneResizeHandle.Top:
                    case LaneResizeHandle.Bottom:
                        Cursor = Cursors.SizeNS;
                        return;
                    case LaneResizeHandle.Left:
                    case LaneResizeHandle.Right:
                        Cursor = Cursors.SizeWE;
                        return;
                    case LaneResizeHandle.HeaderMove:
                        Cursor = Cursors.SizeAll;
                        return;
                }
            }

            // Design mode port hovering
            if (_isDesignMode)
            {
                if (HitTestPort(worldPt, out var pNode, out var pPort))
                {
                    Cursor = Cursors.Cross;
                    if (_hoveredPortNode != pNode || _hoveredPort != pPort)
                    {
                        _hoveredPortNode = pNode;
                        _hoveredPort = pPort;
                        Invalidate();
                    }
                    return;
                }
                else if (_hoveredPortNode != null || _hoveredPort != null)
                {
                    _hoveredPortNode = null;
                    _hoveredPort = null;
                    Invalidate();
                }
            }

            // Connection line hovering
            var hoveredConn = HitTestConnection(worldPt);
            if (hoveredConn != _hoveredConnection)
            {
                _hoveredConnection = hoveredConn;
                Invalidate();
            }

            // Node hovering
            var hovered = HitTestNode(worldPt);
            if (hovered != _hoveredNode)
            {
                _hoveredNode = hovered;
                if (_hoveredNode != null)
                {
                    Cursor = _isDesignMode ? Cursors.SizeAll : Cursors.Hand;
                }
                else if (_hoveredConnection != null)
                {
                    Cursor = Cursors.Hand;
                }
                else
                {
                    Cursor = Cursors.Default;
                }
                Invalidate();
            }

            // Lane hovering
            var hoveredLane = HitTestLane(worldPt);
            if (hoveredLane != _hoveredLane)
            {
                _hoveredLane = hoveredLane;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            Capture = false;

            if (_isDraggingMinimap)
            {
                _isDraggingMinimap = false;
                return;
            }

            if (_isMarqueeSelecting)
            {
                _isMarqueeSelecting = false;
                Invalidate();
                return;
            }

            if (_activeLaneHandle != LaneResizeHandle.None)
            {
                _activeLaneHandle = LaneResizeHandle.None;
                InvalidateRouteCache();
                IsDirty = true;
                DefinitionChanged?.Invoke(this, EventArgs.Empty);
                Invalidate();
                return;
            }

            if (_isConnecting)
            {
                _isConnecting = false;
                PointF worldPt = ScreenToWorld(e.Location);
                var targetNode = HitTestNode(worldPt);
                if (targetNode != null && _connectSourceNode != null && targetNode.Id != _connectSourceNode.Id)
                {
                    ProcessPortPosition targetPort;
                    if (HitTestPort(worldPt, out var tNode, out var tPort) && tNode?.Id == targetNode.Id)
                    {
                        targetPort = tPort;
                    }
                    else
                    {
                        targetPort = GetBestTargetPort(_connectSourceNode, targetNode, _connectSourcePort);
                    }

                    AddConnection(_connectSourceNode.Id, targetNode.Id, "", "#0EA5E9", _connectSourcePort, targetPort);
                }

                _connectSourceNode = null;
                _hoveredPort = null;
                _hoveredPortNode = null;
                Invalidate();
                return;
            }

            bool wasDragging = _isDraggingNode;
            _isPanning = false;
            _isDraggingNode = false;

            if (wasDragging)
            {
                _multiNodeDragInitialPositions.Clear();
                InvalidateRouteCache();
                IsDirty = true;
                DefinitionChanged?.Invoke(this, EventArgs.Empty);
            }

            PointF worldPtAfter = ScreenToWorld(e.Location);
            var hit = HitTestNode(worldPtAfter);

            if (e.Button == MouseButtons.Left && !wasDragging && hit != null)
            {
                NodeClicked?.Invoke(this, hit);

                if (_autoExecuteAction && !string.IsNullOrWhiteSpace(hit.ActionKey) && !_isDesignMode)
                {
                    var ctx = new ProcessActionContext(hit, this);
                    ActionTriggered?.Invoke(this, ctx);
                    if (!ctx.Handled)
                    {
                        ProcessActionRegistry.Execute(hit.ActionKey, ctx);
                    }
                }
            }
            else if (e.Button == MouseButtons.Right && _isDesignMode)
            {
                _rightClickLocation = worldPtAfter;

                // Check connection right-click
                var hitConn = HitTestConnection(worldPtAfter);
                if (hitConn != null)
                {
                    _selectedConnection = hitConn;
                    _selectedNode = null;
                    _selectedNodes.Clear();
                    SelectedLane = null;
                    Invalidate();
                    _connContextMenu.Show(this, e.Location);
                    return;
                }

                // Check node right-click
                if (hit != null)
                {
                    if (!_selectedNodes.Contains(hit))
                    {
                        _selectedNodes.Clear();
                        _selectedNodes.Add(hit);
                        _selectedNode = hit;
                    }
                    SelectedLane = null;
                    _selectedConnection = null;
                    Invalidate();
                    _contextMenu.Show(this, e.Location);
                    return;
                }

                // Check lane right-click
                var hitLane = HitTestLane(worldPtAfter);
                if (hitLane != null)
                {
                    SelectedLane = hitLane;
                    _selectedNode = null;
                    _selectedNodes.Clear();
                    _selectedConnection = null;
                    Invalidate();
                    _contextMenu.Show(this, e.Location);
                    return;
                }

                // Blank canvas right-click
                _selectedNode = null;
                _selectedNodes.Clear();
                SelectedLane = null;
                _selectedConnection = null;
                Invalidate();
                _contextMenu.Show(this, e.Location);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (_isDesignMode && e.KeyCode == Keys.Delete)
            {
                if (_selectedConnection != null)
                {
                    _definition.Connections.Remove(_selectedConnection);
                    _selectedConnection = null;
                    Invalidate();
                    DefinitionChanged?.Invoke(this, EventArgs.Empty);
                    e.Handled = true;
                }
                else if (_selectedNodes.Count > 0 || _selectedNode != null)
                {
                    OnDeleteNodeClicked(this, EventArgs.Empty);
                    e.Handled = true;
                }
                else if (_selectedLane != null)
                {
                    foreach (var n in _definition.Nodes.Where(n => n.LaneId == _selectedLane.Id))
                    {
                        n.LaneId = null;
                    }
                    _definition.Lanes.Remove(_selectedLane);
                    _selectedLane = null;
                    IsDirty = true;
                    Invalidate();
                    DefinitionChanged?.Invoke(this, EventArgs.Empty);
                    e.Handled = true;
                }
            }
        }

        private PointF _rightClickLocation;

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoveredHudButton != ZoomHudButton.None || _hoveredControlBarButton != ControlBarButton.None)
            {
                _hoveredHudButton = ZoomHudButton.None;
                _hoveredControlBarButton = ControlBarButton.None;
                Invalidate();
            }
        }

        protected override void OnDoubleClick(EventArgs e)
        {
            base.OnDoubleClick(e);
            if (_selectedLane != null && _selectedNode == null && _selectedConnection == null)
            {
                ShowConfigureLaneDialog(_selectedLane);
                return;
            }
            if (_selectedNode == null && _selectedConnection == null)
            {
                ZoomToFit();
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);

            bool isCtrl = (ModifierKeys & Keys.Control) == Keys.Control;
            bool isShift = (ModifierKeys & Keys.Shift) == Keys.Shift;

            // When WheelZoomRequiresCtrl is true and Ctrl is not pressed, perform smooth panning
            if (_wheelZoomRequiresCtrl && !isCtrl)
            {
                if (_enableWheelPan)
                {
                    float delta = e.Delta;
                    if (isShift)
                    {
                        _panOffset = new PointF(_panOffset.X + delta, _panOffset.Y);
                    }
                    else
                    {
                        _panOffset = new PointF(_panOffset.X, _panOffset.Y + delta);
                    }
                    Invalidate();
                }
                return;
            }

            // Zoom centering around mouse point
            float oldZoom = _zoom;
            float zoomDelta = e.Delta > 0 ? 1.15f : 0.87f;
            ZoomFactor = _zoom * zoomDelta;

            PointF mouse = e.Location;
            _panOffset = new PointF(
                mouse.X - (mouse.X - _panOffset.X) * (_zoom / oldZoom),
                mouse.Y - (mouse.Y - _panOffset.Y) * (_zoom / oldZoom)
            );
            Invalidate();
        }

        #endregion

        #region Context Menu & Customization Handlers

        private void OnContextMenuOpening(object? sender, CancelEventArgs e)
        {
            bool hasNode = _selectedNode != null || _selectedNodes.Count > 0;
            bool hasLane = _selectedLane != null;
            bool isSingleNode = _selectedNodes.Count <= 1;

            // Lane operations
            _mnuCreateLaneFromSelection.Visible = hasNode;
            _mnuAddNewLane.Visible = true;
            _mnuRenameLane.Visible = hasLane;
            _mnuChangeLaneColor.Visible = hasLane;
            _mnuDeleteLane.Visible = hasLane;
            _mnuFitLanes.Visible = true;
            _mnuAutoArrange.Visible = true;

            // Alignment operations (2 or more nodes selected)
            _mnuAlignSteps.Visible = _selectedNodes.Count >= 2;

            // Node operations
            _mnuAddStep.Visible = !hasNode && !hasLane;
            _mnuConnectTo.Visible = hasNode && isSingleNode;
            _mnuEditTitle.Visible = hasNode && isSingleNode;
            _mnuAssignAction.Visible = hasNode && isSingleNode;
            _mnuChangeShape.Visible = hasNode;
            _mnuDeleteNode.Visible = hasNode;

            if (!hasNode || _selectedNode == null)
            {
                return;
            }

            // Populate "Connect to Step..." submenu
            _mnuConnectTo.DropDownItems.Clear();
            var otherNodes = _definition.Nodes.Where(n => n.Id != _selectedNode.Id).ToList();
            if (otherNodes.Count == 0)
            {
                _mnuConnectTo.DropDownItems.Add(new ToolStripMenuItem("(No other steps)") { Enabled = false });
            }
            else
            {
                foreach (var target in otherNodes)
                {
                    var tgt = target;
                    var item = new ToolStripMenuItem($"{MenuIcons.ArrowRight} {tgt.Title}", null, (s, ev) =>
                    {
                        if (_selectedNode != null)
                        {
                            var sp = GetBestSourcePort(_selectedNode, tgt);
                            var tp = GetBestTargetPort(_selectedNode, tgt, sp);
                            AddConnection(_selectedNode.Id, tgt.Id, "", "#0EA5E9", sp, tp);
                        }
                    });
                    _mnuConnectTo.DropDownItems.Add(item);
                }
            }

            // Populate actions submenu from ProcessActionRegistry
            _mnuAssignAction.DropDownItems.Clear();
            var actions = ProcessActionRegistry.GetAllActions();

            var mnuNone = new ToolStripMenuItem("(None / Clear Action)", null, (s, ev) =>
            {
                if (_selectedNode != null)
                {
                    _selectedNode.ActionKey = string.Empty;
                    Invalidate();
                }
            });
            _mnuAssignAction.DropDownItems.Add(mnuNone);
            _mnuAssignAction.DropDownItems.Add(new ToolStripSeparator());

            if (actions.Count == 0)
            {
                var emptyItem = new ToolStripMenuItem("(No registered actions in catalog)") { Enabled = false };
                _mnuAssignAction.DropDownItems.Add(emptyItem);
            }
            else
            {
                // Group by category
                var groups = actions.GroupBy(a => a.Category);
                foreach (var grp in groups)
                {
                    var catMenu = new ToolStripMenuItem(grp.Key);
                    foreach (var act in grp)
                    {
                        string actionKey = act.Key;
                        var actItem = new ToolStripMenuItem(act.Title, null, (s, ev) =>
                        {
                            if (_selectedNode != null)
                            {
                                _selectedNode.ActionKey = actionKey;
                                Invalidate();
                            }
                        })
                        {
                            Checked = (_selectedNode?.ActionKey == actionKey)
                        };
                        catMenu.DropDownItems.Add(actItem);
                    }
                    _mnuAssignAction.DropDownItems.Add(catMenu);
                }
            }
        }

        private void OnEditTitleClicked(object? sender, EventArgs e)
        {
            if (_selectedNode == null) return;

            using (var dlg = new Form())
            {
                dlg.Text = "Configure Process Node";
                dlg.Size = new Size(400, 260);
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;

                var lbl1 = new Label { Text = "Title:", Top = 16, Left = 16, Width = 80 };
                var txtTitle = new ZTextBox { Text = _selectedNode.Title, Top = 14, Left = 100, Width = 260, Height = 30 };

                var lbl2 = new Label { Text = "Subtitle:", Top = 50, Left = 16, Width = 80 };
                var txtSub = new ZMemoEdit { Text = _selectedNode.Subtitle, Top = 48, Left = 100, Width = 260, Height = 60 };

                var lbl3 = new Label { Text = "Icon Glyph:", Top = 120, Left = 16, Width = 80 };
                var txtIcon = new ZTextBox { Text = _selectedNode.IconGlyph, Top = 118, Left = 100, Width = 80, Height = 30 };

                var btnOk = new ZButton { Text = "OK", ButtonStyle = ZeroButtonStyle.Primary, DialogResult = DialogResult.OK, Top = 170, Left = 190, Width = 80, Height = 30 };
                var btnCancel = new ZButton { Text = "Cancel", ButtonStyle = ZeroButtonStyle.Secondary, DialogResult = DialogResult.Cancel, Top = 170, Left = 280, Width = 80, Height = 30 };

                dlg.Controls.AddRange(new Control[] { lbl1, txtTitle, lbl2, txtSub, lbl3, txtIcon, btnOk, btnCancel });
                dlg.AcceptButton = btnOk;
                dlg.CancelButton = btnCancel;

                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _selectedNode.Title = txtTitle.Text;
                    _selectedNode.Subtitle = txtSub.Text;
                    _selectedNode.IconGlyph = txtIcon.Text;
                    Invalidate();
                    DefinitionChanged?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        private void SetSelectedNodeShape(ProcessNodeShape shape)
        {
            var targets = new List<ProcessFlowNode>();
            if (_selectedNodes.Count > 0)
            {
                targets.AddRange(_selectedNodes);
            }
            else if (_selectedNode != null)
            {
                targets.Add(_selectedNode);
            }

            if (targets.Count == 0) return;

            foreach (var node in targets)
            {
                node.Shape = shape;
            }
            Invalidate();
            DefinitionChanged?.Invoke(this, EventArgs.Empty);
        }

        private void OnDeleteNodeClicked(object? sender, EventArgs e)
        {
            var targets = new List<ProcessFlowNode>();
            if (_selectedNodes.Count > 0)
            {
                targets.AddRange(_selectedNodes);
            }
            else if (_selectedNode != null)
            {
                targets.Add(_selectedNode);
            }

            if (targets.Count == 0) return;

            foreach (var node in targets)
            {
                string id = node.Id;
                _definition.Nodes.Remove(node);
                _definition.Connections.RemoveAll(c => c.SourceNodeId == id || c.TargetNodeId == id);
            }

            _selectedNode = null;
            _selectedNodes.Clear();
            InvalidateRouteCache();
            IsDirty = true;
            Invalidate();
            DefinitionChanged?.Invoke(this, EventArgs.Empty);
        }

        private void OnEditConnLabelClicked(object? sender, EventArgs e)
        {
            if (_selectedConnection == null) return;
            using (var dlg = new Form())
            {
                dlg.Text = "Configure Connection Label";
                dlg.Size = new Size(380, 160);
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;

                var lbl = new Label { Text = "Branch Label (e.g. Approved, Rejected, In Stock):", Top = 16, Left = 16, Width = 340 };
                var txtLabel = new ZTextBox { Text = _selectedConnection.Label, Top = 42, Left = 16, Width = 330, Height = 30 };
                var btnOk = new ZButton { Text = "OK", ButtonStyle = ZeroButtonStyle.Primary, DialogResult = DialogResult.OK, Top = 80, Left = 170, Width = 80, Height = 30 };
                var btnCancel = new ZButton { Text = "Cancel", ButtonStyle = ZeroButtonStyle.Secondary, DialogResult = DialogResult.Cancel, Top = 80, Left = 266, Width = 80, Height = 30 };

                dlg.Controls.AddRange(new Control[] { lbl, txtLabel, btnOk, btnCancel });
                dlg.AcceptButton = btnOk;
                dlg.CancelButton = btnCancel;

                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    _selectedConnection.Label = txtLabel.Text.Trim();
                    Invalidate();
                    DefinitionChanged?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        private void OnDeleteConnClicked(object? sender, EventArgs e)
        {
            if (_selectedConnection == null) return;
            _definition.Connections.Remove(_selectedConnection);
            _selectedConnection = null;
            Invalidate();
            DefinitionChanged?.Invoke(this, EventArgs.Empty);
        }

        private void OnAddStepClicked(object? sender, EventArgs e)
        {
            int nextIndex = _definition.Nodes.Count + 1;
            var newNode = new ProcessFlowNode(
                Guid.NewGuid().ToString("N"),
                $"Step {nextIndex}",
                "Process description",
                _rightClickLocation.X,
                _rightClickLocation.Y,
                220,
                75
            )
            {
                Shape = ProcessNodeShape.TaskCard,
                HeaderColorHex = "#3B82F6",
                IconGlyph = "📄"
            };

            _definition.Nodes.Add(newNode);
            SelectedNode = newNode;
            Invalidate();
            DefinitionChanged?.Invoke(this, EventArgs.Empty);
        }

        #endregion

    }
}
