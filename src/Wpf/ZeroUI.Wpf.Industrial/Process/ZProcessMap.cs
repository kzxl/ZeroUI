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
using ZeroUI.Wpf.Theme;
using ZeroUI.Wpf.Editors;

namespace ZeroUI.Wpf.Process
{
    /// <summary>
    /// High-performance interactive business process map and workflow navigation control for WPF.
    /// Supports multi-lane workflow visualization, card tasks, decision diamonds,
    /// orthogonal transition arrows with branching labels, UserControl action triggers,
    /// and interactive design-mode customization.
    /// </summary>
    public partial class ZProcessMap : FrameworkElement
    {
        private ProcessFlowDefinition _definition = new ProcessFlowDefinition();
        private bool _isDesignMode = false;
        private bool _showGrid = true;
        private bool _autoExecuteAction = true;
        private bool _wheelZoomRequiresCtrl = true;
        private bool _enableWheelPan = true;

        private double _zoom = 1.0;
        private Point _panOffset = new Point(0, 0);

        private bool _isPanning = false;
        private Point _panStartMouse;
        private Point _panStartOffset;

        private ProcessFlowNode? _selectedNode;
        private ProcessFlowNode? _hoveredNode;
        private bool _isDraggingNode = false;
        private Point _nodeDragStartMouse;
        private Point _nodeDragStartPos;
        private Point _rightClickLocation;

        private ProcessFlowLane? _selectedLane;
        private ProcessFlowLane? _hoveredLane;
        private enum LaneResizeHandle
        {
            None,
            HeaderMove,
            TopLeft,
            Top,
            TopRight,
            Right,
            BottomRight,
            Bottom,
            BottomLeft,
            Left
        }
        private LaneResizeHandle _activeLaneHandle = LaneResizeHandle.None;
        private LaneResizeHandle _hoveredLaneHandle = LaneResizeHandle.None;
        private Point _laneResizeStartMouse;
        private Rect _laneInitialBounds;
        private Dictionary<string, Point> _laneNodeInitialPositions = new Dictionary<string, Point>();

        private ContextMenu _contextMenu = null!;

        public event EventHandler<ProcessFlowNode>? NodeClicked;
        public event EventHandler<ProcessFlowLane>? LaneClicked;
        public event EventHandler<ProcessActionContext>? ActionTriggered;
        public event EventHandler? DefinitionChanged;

        public ZProcessMap()
        {
            ClipToBounds = true;
            Focusable = true;
            Cursor = Cursors.Arrow;

            InitContextMenu();

            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        #region Public Properties

        public ProcessFlowDefinition Definition
        {
            get => _definition;
            set
            {
                _definition = value ?? new ProcessFlowDefinition();
                _selectedNode = null;
                _hoveredNode = null;
                InvalidateVisual();
                DefinitionChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public bool IsDesignMode
        {
            get => _isDesignMode;
            set
            {
                _isDesignMode = value;
                Cursor = Cursors.Arrow;
                InvalidateVisual();
            }
        }

        public bool ShowGrid
        {
            get => _showGrid;
            set
            {
                _showGrid = value;
                InvalidateVisual();
            }
        }

        public bool AutoExecuteAction
        {
            get => _autoExecuteAction;
            set => _autoExecuteAction = value;
        }

        public bool WheelZoomRequiresCtrl
        {
            get => _wheelZoomRequiresCtrl;
            set => _wheelZoomRequiresCtrl = value;
        }

        public bool EnableWheelPan
        {
            get => _enableWheelPan;
            set => _enableWheelPan = value;
        }

        public double ZoomFactor
        {
            get => _zoom;
            set
            {
                _zoom = Math.Max(0.2, Math.Min(3.0, value));
                InvalidateVisual();
            }
        }

        public Point PanOffset
        {
            get => _panOffset;
            set
            {
                _panOffset = value;
                InvalidateVisual();
            }
        }

        public ProcessFlowNode? SelectedNode
        {
            get => _selectedNode;
            set
            {
                if (_selectedNode != value)
                {
                    _selectedNode = value;
                    if (_selectedNode != null) _selectedLane = null;
                    InvalidateVisual();
                }
            }
        }

        public ProcessFlowLane? SelectedLane
        {
            get => _selectedLane;
            set
            {
                if (_selectedLane != value)
                {
                    _selectedLane = value;
                    if (_selectedLane != null) _selectedNode = null;
                    InvalidateVisual();
                    if (_selectedLane != null) LaneClicked?.Invoke(this, _selectedLane);
                }
            }
        }

        public void CreateLaneFromSelectedNodes(string title = "1. SALES & R&D ENGINEERING")
        {
            var targets = new List<ProcessFlowNode>();
            if (_selectedNode != null) targets.Add(_selectedNode);
            var lane = _definition.CreateLaneFromSelection(targets, title);
            SelectedLane = lane;
            SelectedNode = null;
            InvalidateVisual();
            DefinitionChanged?.Invoke(this, EventArgs.Empty);
        }

        public void AutoArrangeLayout(bool horizontal = true)
        {
            _definition.AutoArrangeLayout(horizontal);
            InvalidateVisual();
            DefinitionChanged?.Invoke(this, EventArgs.Empty);
        }

        public void FitLanesToNodes()
        {
            _definition.FitLanesToNodes();
            InvalidateVisual();
            DefinitionChanged?.Invoke(this, EventArgs.Empty);
        }

        public ProcessFlowLane? HitTestLane(Point worldPt)
        {
            for (int i = _definition.Lanes.Count - 1; i >= 0; i--)
            {
                var lane = _definition.Lanes[i];
                if (worldPt.X >= lane.X && worldPt.X <= lane.X + lane.Width &&
                    worldPt.Y >= lane.Y && worldPt.Y <= lane.Y + lane.Height)
                {
                    return lane;
                }
            }
            return null;
        }

        private LaneResizeHandle HitTestLaneHandle(ProcessFlowLane lane, Point worldPt)
        {
            double hs = 10 / _zoom;
            double x = lane.X;
            double y = lane.Y;
            double w = lane.Width;
            double h = lane.Height;

            if (new Rect(x - hs, y - hs, hs * 2, hs * 2).Contains(worldPt)) return LaneResizeHandle.TopLeft;
            if (new Rect(x + w - hs, y - hs, hs * 2, hs * 2).Contains(worldPt)) return LaneResizeHandle.TopRight;
            if (new Rect(x + w - hs, y + h - hs, hs * 2, hs * 2).Contains(worldPt)) return LaneResizeHandle.BottomRight;
            if (new Rect(x - hs, y + h - hs, hs * 2, hs * 2).Contains(worldPt)) return LaneResizeHandle.BottomLeft;

            if (new Rect(x + w / 2 - hs, y - hs, hs * 2, hs * 2).Contains(worldPt)) return LaneResizeHandle.Top;
            if (new Rect(x + w / 2 - hs, y + h - hs, hs * 2, hs * 2).Contains(worldPt)) return LaneResizeHandle.Bottom;
            if (new Rect(x - hs, y + h / 2 - hs, hs * 2, hs * 2).Contains(worldPt)) return LaneResizeHandle.Left;
            if (new Rect(x + w - hs, y + h / 2 - hs, hs * 2, hs * 2).Contains(worldPt)) return LaneResizeHandle.Right;

            if (worldPt.X >= x && worldPt.X <= x + w && worldPt.Y >= y && worldPt.Y <= y + 34)
            {
                return LaneResizeHandle.HeaderMove;
            }

            return LaneResizeHandle.None;
        }

        private void ApplyLaneResize(double dx, double dy)
        {
            if (_selectedLane == null) return;
            const double minW = 160;
            const double minH = 100;

            double x = _laneInitialBounds.X;
            double y = _laneInitialBounds.Y;
            double w = _laneInitialBounds.Width;
            double h = _laneInitialBounds.Height;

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
                    double newWLeft = w - dx;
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
                    double newHTop = h - dy;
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
                    double newWTL = w - dx;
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

                    double newHTL = h - dy;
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
                    double newHTR = h - dy;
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
                    double newWBL = w - dx;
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

        #endregion

        #region Coordinate Transforms

        public Point ScreenToWorld(Point screen)
        {
            var pt = ProcessMapEngine.ScreenToWorld(screen.X, screen.Y, _panOffset.X, _panOffset.Y, _zoom);
            return new Point(pt.X, pt.Y);
        }

        public Point WorldToScreen(Point world)
        {
            var pt = ProcessMapEngine.WorldToScreen(world.X, world.Y, _panOffset.X, _panOffset.Y, _zoom);
            return new Point(pt.X, pt.Y);
        }

        #endregion



        #region Helpers & Ports

        public Point GetPortLocation(ProcessFlowNode node, ProcessPortPosition port)
        {
            var pt = ProcessMapEngine.GetPortLocation(node, port);
            return new Point(pt.X, pt.Y);
        }

        private static Color ParseColor(string hex, Color fallback)
        {
            if (string.IsNullOrWhiteSpace(hex)) return fallback;
            try
            {
                return (Color)ColorConverter.ConvertFromString(hex);
            }
            catch
            {
                return fallback;
            }
        }

        #endregion


    
    private void OnLoaded(object sender, System.Windows.RoutedEventArgs e)
    {
        ZeroWpfTheme.ThemeChanged += OnThemeChanged;
    }

    private void OnUnloaded(object sender, System.Windows.RoutedEventArgs e)
    {
        ZeroWpfTheme.ThemeChanged -= OnThemeChanged;
    }
    private void OnThemeChanged() => InvalidateVisual();
}
    #region Backward Compatibility Shims (5-Release Deprecation Policy)

#endregion

}
