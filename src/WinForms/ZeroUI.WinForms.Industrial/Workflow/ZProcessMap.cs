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
using ZeroUI.WinForms.Icons;
using ZeroUI.WinForms.Rendering;
using ZeroUI.WinForms.Theme;
using ZeroUI.WinForms.Editors;

namespace ZeroUI.WinForms.Workflow
{
    /// <summary>
    /// High-performance interactive business flowchart and process map control.
    /// Supports multi-lane workflow visualization, card tasks, decision diamonds,
    /// orthogonal transition arrows with branching labels, UserControl action triggers,
    /// and interactive design-mode customization.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Industrial & SCADA")]
    [DefaultEvent("NodeClicked")]
    [Description("Interactive Business Process Flowchart & Navigation Map control with custom action binding")]
    [ToolboxBitmap(typeof(ZeroIcons), "ProcessMap.bmp")]
    public partial class ZProcessMap : Control
    {
        private ProcessFlowDefinition _definition = new ProcessFlowDefinition();
        private bool _isDesignMode = false;
        private bool _showGrid = true;
        private bool _autoExecuteAction = true;

        private float _zoom = 1.0f;
        private PointF _panOffset = new PointF(0, 0);

        private bool _isPanning = false;
        private PointF _panStartMouse;
        private PointF _panStartOffset;

        private ProcessFlowNode? _selectedNode;
        private ProcessFlowNode? _hoveredNode;
        private bool _isDraggingNode = false;
        private PointF _nodeDragStartMouse;
        private PointF _nodeDragStartPos;

        private bool _isConnecting = false;
        private ProcessFlowNode? _connectSourceNode;
        private ProcessPortPosition _connectSourcePort;
        private PointF _connectCurrentMouse;
        private ProcessPortPosition? _hoveredPort;
        private ProcessFlowNode? _hoveredPortNode;

        private ProcessFlowConnection? _selectedConnection;
        private ProcessFlowConnection? _hoveredConnection;

        private enum ZoomHudButton
        {
            None,
            ZoomOut,
            ResetZoom,
            ZoomIn,
            Fit
        }

        private bool _wheelZoomRequiresCtrl = true;
        private bool _enableWheelPan = true;
        private ZoomHudButton _hoveredHudButton = ZoomHudButton.None;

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
        private PointF _laneResizeStartMouse;
        private RectangleF _laneInitialBounds;
        private Dictionary<string, PointF> _laneNodeInitialPositions = new Dictionary<string, PointF>();

        private enum ControlBarButton
        {
            None,
            View,
            Design,
            Save,
            Reset
        }
        private ControlBarButton _hoveredControlBarButton = ControlBarButton.None;
        private bool _showTitle = true;
        private bool _showControlBar = false;
        private bool _isDirty = false;

        private ContextMenuStrip _contextMenu = null!;
        private ToolStripMenuItem _mnuEditTitle = null!;
        private ToolStripMenuItem _mnuConnectTo = null!;
        private ToolStripMenuItem _mnuAssignAction = null!;
        private ToolStripMenuItem _mnuChangeShape = null!;
        private ToolStripMenuItem _mnuDeleteNode = null!;
        private ToolStripMenuItem _mnuAddStep = null!;

        private ToolStripMenuItem _mnuCreateLaneFromSelection = null!;
        private ToolStripMenuItem _mnuAddNewLane = null!;
        private ToolStripMenuItem _mnuDeleteLane = null!;
        private ToolStripMenuItem _mnuFitLanes = null!;
        private ToolStripMenuItem _mnuAutoArrange = null!;
        private ToolStripMenuItem _mnuRenameLane = null!;
        private ToolStripMenuItem _mnuChangeLaneColor = null!;
        private ToolStripMenuItem _mnuAlignSteps = null!;

        private ContextMenuStrip _connContextMenu = null!;
        private ToolStripMenuItem _mnuEditConnLabel = null!;
        private ToolStripMenuItem _mnuDeleteConn = null!;
        private ToolStripMenuItem _mnuChangeConnColor = null!;

        // Route Caching
        private readonly Dictionary<string, PointF[]> _routeCache = new Dictionary<string, PointF[]>();

        // Minimap Radar Overlay
        private bool _showMinimap = true;
        private bool _isDraggingMinimap = false;

        // Multi-Node Selection & Rubber-band Marquee Box
        private readonly HashSet<ProcessFlowNode> _selectedNodes = new HashSet<ProcessFlowNode>();
        private bool _isMarqueeSelecting = false;
        private PointF _marqueeStartWorld;
        private PointF _marqueeCurrentWorld;
        private readonly Dictionary<string, PointF> _multiNodeDragInitialPositions = new Dictionary<string, PointF>();

        public event EventHandler<ProcessFlowNode>? NodeClicked;
        public event EventHandler<ProcessFlowLane>? LaneClicked;
        public event EventHandler<ProcessActionContext>? ActionTriggered;
        public event EventHandler? DefinitionChanged;
        public event EventHandler? SaveRequested;
        public event EventHandler? ResetRequested;

        public ZProcessMap()
        {
            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.Selectable |
                ControlStyles.SupportsTransparentBackColor, true);

            Size = new Size(900, 600);
            Font = new Font("Segoe UI", 9f);
            BackColor = Color.FromArgb(248, 250, 252);

            InitContextMenu();

            ZeroTheme.ThemeChanged += OnThemeChanged;
        }

        private void InitContextMenu()
        {
            _contextMenu = new ContextMenuStrip();
            _mnuEditTitle = new ToolStripMenuItem("Edit Title & Subtitle...", null, OnEditTitleClicked);
            _mnuConnectTo = new ToolStripMenuItem(MenuIcons.Format(MenuIcons.Connect, "Connect to Step..."), null);
            _mnuAssignAction = new ToolStripMenuItem("Assign Navigation Action...", null);
            _mnuChangeShape = new ToolStripMenuItem("Change Shape", null);

            var mnuShapeCard = new ToolStripMenuItem("Task Card", null, (s, e) => SetSelectedNodeShape(ProcessNodeShape.TaskCard));
            var mnuShapeDiamond = new ToolStripMenuItem("Decision Diamond", null, (s, e) => SetSelectedNodeShape(ProcessNodeShape.DecisionDiamond));
            var mnuShapeStart = new ToolStripMenuItem("Start Terminal", null, (s, e) => SetSelectedNodeShape(ProcessNodeShape.StartTerminal));
            var mnuShapeEnd = new ToolStripMenuItem("End Terminal", null, (s, e) => SetSelectedNodeShape(ProcessNodeShape.EndTerminal));
            _mnuChangeShape.DropDownItems.AddRange(new ToolStripItem[] { mnuShapeCard, mnuShapeDiamond, mnuShapeStart, mnuShapeEnd });

            _mnuDeleteNode = new ToolStripMenuItem("Delete Step", null, OnDeleteNodeClicked);
            _mnuAddStep = new ToolStripMenuItem("Add New Step Here", null, OnAddStepClicked);

            _mnuCreateLaneFromSelection = new ToolStripMenuItem(MenuIcons.Format(MenuIcons.Frame, "Create Frame from Selection"), null, (s, e) => CreateLaneFromSelectedNodes());
            _mnuAddNewLane = new ToolStripMenuItem(MenuIcons.Format(MenuIcons.Add, "Add New Swimlane..."), null, (s, e) =>
            {
                PointF world = _rightClickLocation;
                var newLane = new ProcessFlowLane("lane_" + Guid.NewGuid().ToString("N").Substring(0, 8), "1. BUSINESS & DESIGN", world.X, world.Y, 680, 340);
                _definition.Lanes.Add(newLane);
                SelectedLane = newLane;
                SelectedNode = null;
                IsDirty = true;
                Invalidate();
                DefinitionChanged?.Invoke(this, EventArgs.Empty);
            });
            _mnuFitLanes = new ToolStripMenuItem(MenuIcons.Format(MenuIcons.FitToContent, "Fit Lanes to Nodes"), null, (s, e) => FitLanesToNodes());
            _mnuAutoArrange = new ToolStripMenuItem(MenuIcons.Format(MenuIcons.AutoLayout, "Auto-Arrange Flow"), null, (s, e) => AutoArrangeLayout(true));
            var mnuAutoH = new ToolStripMenuItem("Horizontal Flow (Left-to-Right)", null, (s, e) => AutoArrangeLayout(true));
            var mnuAutoV = new ToolStripMenuItem("Vertical Flow (Top-to-Bottom)", null, (s, e) => AutoArrangeLayout(false));
            _mnuAutoArrange.DropDownItems.AddRange(new ToolStripItem[] { mnuAutoH, mnuAutoV });
            _mnuDeleteLane = new ToolStripMenuItem(MenuIcons.Format(MenuIcons.Delete, "Delete Swimlane"), null, (s, e) =>
            {
                if (_selectedLane != null)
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
                }
            });
            _mnuRenameLane = new ToolStripMenuItem(MenuIcons.Format(MenuIcons.Rename, "Configure Swimlane..."), null, (s, e) =>
            {
                if (_selectedLane != null) ShowConfigureLaneDialog(_selectedLane);
            });

            _mnuChangeLaneColor = new ToolStripMenuItem(MenuIcons.Format(MenuIcons.Palette, "Change Swimlane Color"), null);
            foreach (var preset in ProcessFlowLane.DefaultPresets)
            {
                var p = preset;
                var hColor = ParseColor(p.HeaderHex, Color.FromArgb(100, 116, 139));
                var bColor = ParseColor(p.BgHex, Color.FromArgb(248, 250, 252));
                var icon = CreateLaneColorSwatch(hColor, bColor);
                var itm = new ToolStripMenuItem(p.Name, icon, (s, e) =>
                {
                    if (_selectedLane != null)
                    {
                        _selectedLane.HeaderColorHex = p.HeaderHex;
                        _selectedLane.BackgroundColorHex = p.BgHex;
                        IsDirty = true;
                        Invalidate();
                        DefinitionChanged?.Invoke(this, EventArgs.Empty);
                    }
                });
                _mnuChangeLaneColor.DropDownItems.Add(itm);
            }

            _mnuChangeLaneColor.DropDownItems.Add(new ToolStripSeparator());

            var mnuCustomLaneHeader = new ToolStripMenuItem("🎨 Custom Header / Border Color...", null, (s, e) =>
            {
                if (_selectedLane == null) return;
                var initial = ParseColor(_selectedLane.HeaderColorHex, Color.FromArgb(100, 116, 139));
                var chosen = ZColorPicker.PickColor(this, initial, "Choose Swimlane Header Color");
                if (chosen.HasValue)
                {
                    _selectedLane.HeaderColorHex = $"#{chosen.Value.R:X2}{chosen.Value.G:X2}{chosen.Value.B:X2}";
                    IsDirty = true;
                    Invalidate();
                    DefinitionChanged?.Invoke(this, EventArgs.Empty);
                }
            });
            _mnuChangeLaneColor.DropDownItems.Add(mnuCustomLaneHeader);

            var mnuCustomLaneBg = new ToolStripMenuItem("🎨 Custom Background Color...", null, (s, e) =>
            {
                if (_selectedLane == null) return;
                var initial = ParseColor(_selectedLane.BackgroundColorHex, Color.FromArgb(248, 250, 252));
                var chosen = ZColorPicker.PickColor(this, initial, "Choose Swimlane Background Color");
                if (chosen.HasValue)
                {
                    _selectedLane.BackgroundColorHex = $"#{chosen.Value.R:X2}{chosen.Value.G:X2}{chosen.Value.B:X2}";
                    IsDirty = true;
                    Invalidate();
                    DefinitionChanged?.Invoke(this, EventArgs.Empty);
                }
            });
            _mnuChangeLaneColor.DropDownItems.Add(mnuCustomLaneBg);

            // Multi-node Alignment Submenu
            _mnuAlignSteps = new ToolStripMenuItem(MenuIcons.Format(MenuIcons.AlignLeft, "Align Steps"), null);
            var mnuAlignLeft = new ToolStripMenuItem("Align Left", null, (s, e) => AlignSelectedNodes(ProcessNodeAlignment.Left));
            var mnuAlignCenter = new ToolStripMenuItem("Align Center (Horizontal)", null, (s, e) => AlignSelectedNodes(ProcessNodeAlignment.Center));
            var mnuAlignRight = new ToolStripMenuItem("Align Right", null, (s, e) => AlignSelectedNodes(ProcessNodeAlignment.Right));
            var mnuAlignTop = new ToolStripMenuItem("Align Top", null, (s, e) => AlignSelectedNodes(ProcessNodeAlignment.Top));
            var mnuAlignMiddle = new ToolStripMenuItem("Align Middle (Vertical)", null, (s, e) => AlignSelectedNodes(ProcessNodeAlignment.Middle));
            var mnuAlignBottom = new ToolStripMenuItem("Align Bottom", null, (s, e) => AlignSelectedNodes(ProcessNodeAlignment.Bottom));
            var mnuDistH = new ToolStripMenuItem("Distribute Horizontally", null, (s, e) => DistributeSelectedNodes(true));
            var mnuDistV = new ToolStripMenuItem("Distribute Vertically", null, (s, e) => DistributeSelectedNodes(false));

            _mnuAlignSteps.DropDownItems.AddRange(new ToolStripItem[] {
                mnuAlignLeft, mnuAlignCenter, mnuAlignRight,
                new ToolStripSeparator(),
                mnuAlignTop, mnuAlignMiddle, mnuAlignBottom,
                new ToolStripSeparator(),
                mnuDistH, mnuDistV
            });

            _contextMenu.Items.AddRange(new ToolStripItem[] {
                _mnuCreateLaneFromSelection,
                _mnuAddStep,
                _mnuAddNewLane,
                new ToolStripSeparator(),
                _mnuConnectTo,
                _mnuEditTitle,
                _mnuRenameLane,
                _mnuChangeLaneColor,
                _mnuAssignAction,
                _mnuChangeShape,
                _mnuAlignSteps,
                new ToolStripSeparator(),
                _mnuAutoArrange,
                _mnuFitLanes,
                new ToolStripSeparator(),
                _mnuDeleteNode,
                _mnuDeleteLane
            });

            _contextMenu.Opening += OnContextMenuOpening;

            // Connection context menu
            _connContextMenu = new ContextMenuStrip();
            _mnuEditConnLabel = new ToolStripMenuItem(MenuIcons.Format(MenuIcons.Edit, "Edit Branch Label..."), null, OnEditConnLabelClicked);
            _mnuChangeConnColor = new ToolStripMenuItem(MenuIcons.Format(MenuIcons.Palette, "Change Line Color"), null);

            var colors = new (string Name, string Hex)[]
            {
                ("Sky Blue (Default)", "#0EA5E9"),
                ("Emerald Green (Pass/Approve)", "#10B981"),
                ("Rose Red (Reject/Fail)", "#EF4444"),
                ("Amber Orange (Warning)", "#F59E0B"),
                ("Purple (Alternative)", "#8B5CF6")
            };
            foreach (var c in colors)
            {
                string hex = c.Hex;
                var itm = new ToolStripMenuItem(c.Name, null, (s, e) =>
                {
                    if (_selectedConnection != null)
                    {
                        _selectedConnection.StrokeColorHex = hex;
                        Invalidate();
                        DefinitionChanged?.Invoke(this, EventArgs.Empty);
                    }
                });
                _mnuChangeConnColor.DropDownItems.Add(itm);
            }

            _mnuChangeConnColor.DropDownItems.Add(new ToolStripSeparator());
            var mnuCustomConn = new ToolStripMenuItem("🎨 Custom Line Color...", null, (s, e) =>
            {
                if (_selectedConnection == null) return;
                var initial = ParseColor(_selectedConnection.StrokeColorHex, Color.FromArgb(14, 165, 233));
                var chosen = ZColorPicker.PickColor(this, initial, "Choose Connection Line Color");
                if (chosen.HasValue)
                {
                    _selectedConnection.StrokeColorHex = $"#{chosen.Value.R:X2}{chosen.Value.G:X2}{chosen.Value.B:X2}";
                    Invalidate();
                    DefinitionChanged?.Invoke(this, EventArgs.Empty);
                }
            });
            _mnuChangeConnColor.DropDownItems.Add(mnuCustomConn);

            var mnuToggleDashed = new ToolStripMenuItem("➖ Toggle Dashed Style", null, (s, e) =>
            {
                if (_selectedConnection != null)
                {
                    _selectedConnection.IsDashed = !_selectedConnection.IsDashed;
                    Invalidate();
                    DefinitionChanged?.Invoke(this, EventArgs.Empty);
                }
            });

            _mnuDeleteConn = new ToolStripMenuItem("🗑 Delete Connection", null, OnDeleteConnClicked);

            _connContextMenu.Items.AddRange(new ToolStripItem[] {
                _mnuEditConnLabel,
                _mnuChangeConnColor,
                mnuToggleDashed,
                new ToolStripSeparator(),
                _mnuDeleteConn
            });
        }

        #region Public Properties

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public ProcessFlowDefinition Definition
        {
            get => _definition;
            set
            {
                _definition = value ?? new ProcessFlowDefinition();
                _selectedNode = null;
                _selectedNodes.Clear();
                _selectedLane = null;
                _selectedConnection = null;
                _hoveredNode = null;
                InvalidateRouteCache();
                Invalidate();
                DefinitionChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        [Category("Behavior")]
        [DefaultValue(false)]
        [Description("Enables visual drag-and-drop workflow editing and connection reconfiguration.")]
        public bool IsDesignMode
        {
            get => _isDesignMode;
            set
            {
                _isDesignMode = value;
                Cursor = Cursors.Default;
                Invalidate();
            }
        }

        [Category("Appearance")]
        [DefaultValue(true)]
        [Description("Displays the background grid dots for spatial alignment.")]
        public bool ShowGrid
        {
            get => _showGrid;
            set
            {
                _showGrid = value;
                Invalidate();
            }
        }

        [Category("Behavior")]
        [DefaultValue(true)]
        [Description("Automatically executes navigation action or launches UserControl on node click.")]
        public bool AutoExecuteAction
        {
            get => _autoExecuteAction;
            set => _autoExecuteAction = value;
        }

        [Category("Behavior")]
        [DefaultValue(true)]
        [Description("Requires holding the CTRL key to zoom with the mouse wheel.")]
        public bool WheelZoomRequiresCtrl
        {
            get => _wheelZoomRequiresCtrl;
            set => _wheelZoomRequiresCtrl = value;
        }

        [Category("Behavior")]
        [DefaultValue(true)]
        [Description("Enables panning the canvas using the mouse wheel.")]
        public bool EnableWheelPan
        {
            get => _enableWheelPan;
            set => _enableWheelPan = value;
        }

        [Category("Appearance")]
        [DefaultValue(1.0f)]
        public float ZoomFactor
        {
            get => _zoom;
            set
            {
                _zoom = Math.Max(0.2f, Math.Min(3.0f, value));
                Invalidate();
            }
        }

        [Browsable(false)]
        public PointF PanOffset
        {
            get => _panOffset;
            set
            {
                _panOffset = value;
                Invalidate();
            }
        }

        [Browsable(false)]
        public ProcessFlowNode? SelectedNode
        {
            get => _selectedNode;
            set
            {
                if (_selectedNode != value)
                {
                    _selectedNode = value;
                    _selectedNodes.Clear();
                    if (_selectedNode != null)
                    {
                        _selectedNodes.Add(_selectedNode);
                        _selectedLane = null;
                    }
                    Invalidate();
                }
            }
        }

        [Browsable(false)]
        public IReadOnlyCollection<ProcessFlowNode> SelectedNodes => _selectedNodes;

        [Category("Appearance")]
        [DefaultValue(true)]
        [Description("Displays the bird-eye minimap radar navigation overlay in the bottom right corner.")]
        public bool ShowMinimap
        {
            get => _showMinimap;
            set { _showMinimap = value; Invalidate(); }
        }

        [Category("Appearance")]
        [DefaultValue(true)]
        [Description("Displays the workflow title and description HUD banner in the top left corner.")]
        public bool ShowTitle
        {
            get => _showTitle;
            set { _showTitle = value; Invalidate(); }
        }

public void InvalidateRouteCache()
        {
            _routeCache.Clear();
        }

        public void AlignSelectedNodes(ProcessNodeAlignment alignment)
        {
            if (_selectedNodes.Count < 2) return;
            ProcessFlowDefinition.AlignNodes(_selectedNodes, alignment);
            InvalidateRouteCache();
            IsDirty = true;
            Invalidate();
            DefinitionChanged?.Invoke(this, EventArgs.Empty);
        }

        public void DistributeSelectedNodes(bool horizontally)
        {
            if (_selectedNodes.Count < 3) return;
            ProcessFlowDefinition.DistributeNodes(_selectedNodes, horizontally);
            InvalidateRouteCache();
            IsDirty = true;
            Invalidate();
            DefinitionChanged?.Invoke(this, EventArgs.Empty);
        }

        [Browsable(false)]
        public ProcessFlowLane? SelectedLane
        {
            get => _selectedLane;
            set
            {
                if (_selectedLane != value)
                {
                    _selectedLane = value;
                    if (_selectedLane != null) _selectedNode = null;
                    Invalidate();
                    if (_selectedLane != null) LaneClicked?.Invoke(this, _selectedLane);
                }
            }
        }

        [Category("Appearance")]
        [DefaultValue(false)]
        [Description("Displays the top segmented mode and action toolbar (View, Design, Save, Auto-Layout, Reset).")]
        public bool ShowControlBar
        {
            get => _showControlBar;
            set { _showControlBar = value; Invalidate(); }
        }

        [Category("Behavior")]
        [DefaultValue(false)]
        [Description("Indicates whether there are unsaved workflow changes (displays a red badge dot on the Save button).")]
        public bool IsDirty
        {
            get => _isDirty;
            set { _isDirty = value; Invalidate(); }
        }

        public void CreateLaneFromSelectedNodes(string title = "1. BUSINESS & DESIGN (SALES / R&D)")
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
            var lane = _definition.CreateLaneFromSelection(targets, title);
            SelectedLane = lane;
            SelectedNode = null;
            _selectedNodes.Clear();
            InvalidateRouteCache();
            IsDirty = true;
            Invalidate();
            DefinitionChanged?.Invoke(this, EventArgs.Empty);
        }

        public void AutoArrangeLayout(bool horizontal = true)
        {
            _definition.AutoArrangeLayout(horizontal);
            InvalidateRouteCache();
            IsDirty = true;
            Invalidate();
            DefinitionChanged?.Invoke(this, EventArgs.Empty);
        }

        public void FitLanesToNodes()
        {
            _definition.FitLanesToNodes();
            InvalidateRouteCache();
            IsDirty = true;
            Invalidate();
            DefinitionChanged?.Invoke(this, EventArgs.Empty);
        }

        public ProcessFlowLane? HitTestLane(PointF worldPt)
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

        private LaneResizeHandle HitTestLaneHandle(ProcessFlowLane lane, PointF worldPt)
        {
            float hs = 10f / _zoom;
            float x = (float)lane.X;
            float y = (float)lane.Y;
            float w = (float)lane.Width;
            float h = (float)lane.Height;

            if (new RectangleF(x - hs, y - hs, hs * 2, hs * 2).Contains(worldPt)) return LaneResizeHandle.TopLeft;
            if (new RectangleF(x + w - hs, y - hs, hs * 2, hs * 2).Contains(worldPt)) return LaneResizeHandle.TopRight;
            if (new RectangleF(x + w - hs, y + h - hs, hs * 2, hs * 2).Contains(worldPt)) return LaneResizeHandle.BottomRight;
            if (new RectangleF(x - hs, y + h - hs, hs * 2, hs * 2).Contains(worldPt)) return LaneResizeHandle.BottomLeft;

            if (new RectangleF(x + w / 2 - hs, y - hs, hs * 2, hs * 2).Contains(worldPt)) return LaneResizeHandle.Top;
            if (new RectangleF(x + w / 2 - hs, y + h - hs, hs * 2, hs * 2).Contains(worldPt)) return LaneResizeHandle.Bottom;
            if (new RectangleF(x - hs, y + h / 2 - hs, hs * 2, hs * 2).Contains(worldPt)) return LaneResizeHandle.Left;
            if (new RectangleF(x + w - hs, y + h / 2 - hs, hs * 2, hs * 2).Contains(worldPt)) return LaneResizeHandle.Right;

            // Header bar (top 34px)
            if (worldPt.X >= x && worldPt.X <= x + w && worldPt.Y >= y && worldPt.Y <= y + 34)
            {
                return LaneResizeHandle.HeaderMove;
            }

            return LaneResizeHandle.None;
        }

        public void ShowConfigureLaneDialog(ProcessFlowLane lane)
        {
            if (lane == null) return;

            using (var dlg = new Form())
            {
                dlg.Text = "Configure Swimlane / Group Frame";
                dlg.Font = new Font("Segoe UI", 9f);
                dlg.Size = new Size(520, 460);
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.BackColor = Color.FromArgb(248, 250, 252);

                string selectedHeaderHex = lane.HeaderColorHex;
                string selectedBgHex = lane.BackgroundColorHex;

                var lblTitle = new Label { Text = "Lane Title:", Top = 16, Left = 20, AutoSize = true, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
                var txtTitle = new ZTextBox { Text = lane.Title, Top = 38, Left = 20, Width = 464, Height = 32 };

                var lblPresets = new Label { Text = "Color Theme Presets:", Top = 74, Left = 20, AutoSize = true, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
                var flowPresets = new FlowLayoutPanel
                {
                    Top = 96,
                    Left = 20,
                    Width = 464,
                    Height = 44,
                    WrapContents = false,
                    AutoScroll = true
                };

                var toolTip = new ToolTip();

                // Custom ColorPickEdit Pickers
                var lblHeaderPicker = new Label { Text = "Header / Accent Color:", Top = 148, Left = 20, AutoSize = true, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
                var cpeHeader = new ZColorPicker
                {
                    Top = 170,
                    Left = 20,
                    Width = 220,
                    Height = 34,
                    SelectedColor = ParseColor(selectedHeaderHex, Color.FromArgb(100, 116, 139))
                };

                var lblBgPicker = new Label { Text = "Background Color:", Top = 148, Left = 254, AutoSize = true, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
                var cpeBg = new ZColorPicker
                {
                    Top = 170,
                    Left = 254,
                    Width = 230,
                    Height = 34,
                    SelectedColor = ParseColor(selectedBgHex, Color.FromArgb(248, 250, 252))
                };

                // Mini Preview Panel
                var lblPreview = new Label { Text = "Live Preview:", Top = 214, Left = 20, AutoSize = true, Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
                var pnlPreview = new Panel
                {
                    Top = 236,
                    Left = 20,
                    Width = 464,
                    Height = 118,
                    BackColor = Color.White,
                    BorderStyle = BorderStyle.FixedSingle
                };

                cpeHeader.ColorChanged += (s, e) =>
                {
                    selectedHeaderHex = cpeHeader.HexCode;
                    pnlPreview.Invalidate();
                };

                cpeBg.ColorChanged += (s, e) =>
                {
                    selectedBgHex = cpeBg.HexCode;
                    pnlPreview.Invalidate();
                };

                pnlPreview.Paint += (s, pe) =>
                {
                    var g = pe.Graphics;
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    var b = new RectangleF(10, 10, pnlPreview.Width - 20, pnlPreview.Height - 20);
                    Color bg = ParseColor(selectedBgHex, Color.FromArgb(248, 250, 252));
                    Color header = ParseColor(selectedHeaderHex, Color.FromArgb(100, 116, 139));

                    using (var path = GetRoundedRectPath(b, 8))
                    {
                        using (var fillBrush = new SolidBrush(bg)) g.FillPath(fillBrush, path);
                        using (var pen = new Pen(header, 1.8f)) g.DrawPath(pen, path);
                    }

                    var hb = new RectangleF(b.X, b.Y, b.Width, 26);
                    using (var hPath = GetTopRoundedRectPath(hb, 8))
                    using (var hBrush = new SolidBrush(Color.FromArgb(24, header)))
                    {
                        g.FillPath(hBrush, hPath);
                    }

                    string previewTitle = "⚙ " + (string.IsNullOrWhiteSpace(txtTitle.Text) ? "LANE" : txtTitle.Text.Trim().ToUpperInvariant());
                    using (var font = new Font("Segoe UI", 8.5f, FontStyle.Bold))
                    using (var brush = new SolidBrush(header))
                    {
                        g.DrawString(previewTitle, font, brush, b.X + 12, b.Y + 6);
                    }
                };

                txtTitle.TextChanged += (s, e) => pnlPreview.Invalidate();

                foreach (var preset in ProcessFlowLane.DefaultPresets)
                {
                    var p = preset;
                    var btnSwatch = new Button
                    {
                        Width = 44,
                        Height = 32,
                        Margin = new Padding(2),
                        FlatStyle = FlatStyle.Flat,
                        Cursor = Cursors.Hand
                    };
                    btnSwatch.FlatAppearance.BorderSize = 1;
                    btnSwatch.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
                    toolTip.SetToolTip(btnSwatch, p.Name);

                    Color hColor = ParseColor(p.HeaderHex, Color.FromArgb(100, 116, 139));
                    Color bColor = ParseColor(p.BgHex, Color.FromArgb(248, 250, 252));

                    btnSwatch.Paint += (s, pe) =>
                    {
                        var g = pe.Graphics;
                        using (var bgBrush = new SolidBrush(bColor))
                            g.FillRectangle(bgBrush, 0, 0, btnSwatch.Width, btnSwatch.Height);
                        using (var hBrush = new SolidBrush(hColor))
                            g.FillRectangle(hBrush, 0, 0, btnSwatch.Width, 10);
                        using (var borderPen = new Pen(hColor, 1.5f))
                            g.DrawRectangle(borderPen, 0, 0, btnSwatch.Width - 1, btnSwatch.Height - 1);
                    };

                    btnSwatch.Click += (s, e) =>
                    {
                        selectedHeaderHex = p.HeaderHex;
                        selectedBgHex = p.BgHex;
                        cpeHeader.SelectedColor = ParseColor(p.HeaderHex, Color.FromArgb(100, 116, 139));
                        cpeBg.SelectedColor = ParseColor(p.BgHex, Color.FromArgb(248, 250, 252));
                        pnlPreview.Invalidate();
                    };

                    flowPresets.Controls.Add(btnSwatch);
                }

                var btnOk = new ZButton { Text = "Save", ButtonStyle = ZeroButtonStyle.Primary, DialogResult = DialogResult.OK, Top = 370, Left = 296, Width = 90, Height = 32 };
                var btnCancel = new ZButton { Text = "Cancel", ButtonStyle = ZeroButtonStyle.Secondary, DialogResult = DialogResult.Cancel, Top = 370, Left = 394, Width = 90, Height = 32 };

                dlg.Controls.AddRange(new Control[]
                {
                    lblTitle, txtTitle,
                    lblPresets, flowPresets,
                    lblHeaderPicker, cpeHeader, lblBgPicker, cpeBg,
                    lblPreview, pnlPreview,
                    btnOk, btnCancel
                });
                dlg.AcceptButton = btnOk;
                dlg.CancelButton = btnCancel;

                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    lane.Title = txtTitle.Text.Trim();
                    lane.HeaderColorHex = selectedHeaderHex;
                    lane.BackgroundColorHex = selectedBgHex;
                    IsDirty = true;
                    Invalidate();
                    DefinitionChanged?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        private void ShowRenameLaneDialog(ProcessFlowLane lane) => ShowConfigureLaneDialog(lane);

        #endregion

        #region Coordinate Transforms

        public PointF ScreenToWorld(PointF screen)
        {
            var pt = ProcessMapEngine.ScreenToWorld(screen.X, screen.Y, _panOffset.X, _panOffset.Y, _zoom);
            return new PointF((float)pt.X, (float)pt.Y);
        }

        public PointF WorldToScreen(PointF world)
        {
            var pt = ProcessMapEngine.WorldToScreen(world.X, world.Y, _panOffset.X, _panOffset.Y, _zoom);
            return new PointF((float)pt.X, (float)pt.Y);
        }

        public RectangleF WorldToScreen(RectangleF world)
        {
            var p = WorldToScreen(new PointF(world.X, world.Y));
            return new RectangleF(p.X, p.Y, world.Width * _zoom, world.Height * _zoom);
        }

        public RectangleF GetMarqueeBoundsWorld()
        {
            float minX = Math.Min(_marqueeStartWorld.X, _marqueeCurrentWorld.X);
            float minY = Math.Min(_marqueeStartWorld.Y, _marqueeCurrentWorld.Y);
            float width = Math.Abs(_marqueeCurrentWorld.X - _marqueeStartWorld.X);
            float height = Math.Abs(_marqueeCurrentWorld.Y - _marqueeStartWorld.Y);
            return new RectangleF(minX, minY, width, height);
        }

        #endregion


    
    private void OnThemeChanged(object? sender, EventArgs e) => Invalidate();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            ZeroTheme.ThemeChanged -= OnThemeChanged;
        }
        base.Dispose(disposing);
    }

}

#region Backward Compatibility Shims (5-Release Deprecation Policy)

#endregion
}
