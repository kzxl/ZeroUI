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
        #region Context Menu

        private void InitContextMenu()
        {
            _contextMenu = new ContextMenu();
            _contextMenu.Opened += OnContextMenuOpened;
        }

        private void OnContextMenuOpened(object sender, RoutedEventArgs e)
        {
            _contextMenu.Items.Clear();

            if (_selectedLane != null)
            {
                var lane = _selectedLane;
                var mnuRename = new MenuItem { Header = MenuIcons.Format(MenuIcons.Rename, "Configure Swimlane...") };
                mnuRename.Click += (s, ev) => ShowRenameLaneDialog(lane);
                _contextMenu.Items.Add(mnuRename);

                var mnuColor = new MenuItem { Header = MenuIcons.Format(MenuIcons.Palette, "Change Swimlane Color") };
                foreach (var preset in ProcessFlowLane.DefaultPresets)
                {
                    var p = preset;
                    var itm = new MenuItem { Header = p.Name };
                    itm.Click += (s, ev) =>
                    {
                        lane.HeaderColorHex = p.HeaderHex;
                        lane.BackgroundColorHex = p.BgHex;
                        InvalidateVisual();
                        DefinitionChanged?.Invoke(this, EventArgs.Empty);
                    };
                    mnuColor.Items.Add(itm);
                }

                mnuColor.Items.Add(new Separator());

                var mnuCustomHeader = new MenuItem { Header = "Custom Header / Border Color..." };
                mnuCustomHeader.Click += (s, ev) =>
                {
                    var chosen = ZColorPicker.PickColor(Window.GetWindow(this), ParseColor(lane.HeaderColorHex, Colors.Gray), "Choose Swimlane Header Color");
                    if (chosen.HasValue)
                    {
                        lane.HeaderColorHex = $"#{chosen.Value.R:X2}{chosen.Value.G:X2}{chosen.Value.B:X2}";
                        InvalidateVisual();
                        DefinitionChanged?.Invoke(this, EventArgs.Empty);
                    }
                };
                mnuColor.Items.Add(mnuCustomHeader);

                var mnuCustomBg = new MenuItem { Header = "Custom Background Color..." };
                mnuCustomBg.Click += (s, ev) =>
                {
                    var chosen = ZColorPicker.PickColor(Window.GetWindow(this), ParseColor(lane.BackgroundColorHex, Color.FromRgb(248, 250, 252)), "Choose Swimlane Background Color");
                    if (chosen.HasValue)
                    {
                        lane.BackgroundColorHex = $"#{chosen.Value.R:X2}{chosen.Value.G:X2}{chosen.Value.B:X2}";
                        InvalidateVisual();
                        DefinitionChanged?.Invoke(this, EventArgs.Empty);
                    }
                };
                mnuColor.Items.Add(mnuCustomBg);

                _contextMenu.Items.Add(mnuColor);

                var mnuFit = new MenuItem { Header = MenuIcons.Format(MenuIcons.FitToContent, "Fit Lanes to Nodes") };
                mnuFit.Click += (s, ev) => FitLanesToNodes();
                _contextMenu.Items.Add(mnuFit);

                var mnuAuto = new MenuItem { Header = MenuIcons.Format(MenuIcons.AutoLayout, "Auto-Arrange Flow") };
                mnuAuto.Click += (s, ev) => AutoArrangeLayout(true);
                _contextMenu.Items.Add(mnuAuto);

                _contextMenu.Items.Add(new Separator());

                var mnuDeleteLane = new MenuItem { Header = MenuIcons.Format(MenuIcons.Delete, "Delete Swimlane") };
                mnuDeleteLane.Click += (s, ev) =>
                {
                    if (_selectedLane != null)
                    {
                        foreach (var n in _definition.Nodes.Where(n => n.LaneId == _selectedLane.Id))
                        {
                            n.LaneId = null;
                        }
                        _definition.Lanes.Remove(_selectedLane);
                        _selectedLane = null;
                        InvalidateVisual();
                        DefinitionChanged?.Invoke(this, EventArgs.Empty);
                    }
                };
                _contextMenu.Items.Add(mnuDeleteLane);
                return;
            }

            if (_selectedNode == null)
            {
                var mnuAdd = new MenuItem { Header = MenuIcons.Format(MenuIcons.Add, "Add New Step Here") };
                mnuAdd.Click += (s, ev) =>
                {
                    int nextIdx = _definition.Nodes.Count + 1;
                    var newNode = new ProcessFlowNode(
                        Guid.NewGuid().ToString("N"),
                        $"Step {nextIdx}",
                        "Process description",
                        _rightClickLocation.X,
                        _rightClickLocation.Y,
                        220,
                        75
                    )
                    {
                        Shape = ProcessNodeShape.TaskCard,
                        HeaderColorHex = "#3B82F6",
                        IconGlyph = MenuIcons.Document
                    };
                    _definition.Nodes.Add(newNode);
                    SelectedNode = newNode;
                    InvalidateVisual();
                    DefinitionChanged?.Invoke(this, EventArgs.Empty);
                };
                _contextMenu.Items.Add(mnuAdd);

                var mnuAddLane = new MenuItem { Header = MenuIcons.Format(MenuIcons.Add, "Add New Swimlane...") };
                mnuAddLane.Click += (s, ev) =>
                {
                    var newLane = new ProcessFlowLane("lane_" + Guid.NewGuid().ToString("N").Substring(0, 8), "1. BUSINESS & DESIGN", _rightClickLocation.X, _rightClickLocation.Y, 680, 340);
                    _definition.Lanes.Add(newLane);
                    SelectedLane = newLane;
                    SelectedNode = null;
                    InvalidateVisual();
                    DefinitionChanged?.Invoke(this, EventArgs.Empty);
                };
                _contextMenu.Items.Add(mnuAddLane);

                _contextMenu.Items.Add(new Separator());

                var mnuAutoCanvas = new MenuItem { Header = MenuIcons.Format(MenuIcons.AutoLayout, "Auto-Arrange Flow") };
                mnuAutoCanvas.Click += (s, ev) => AutoArrangeLayout(true);
                _contextMenu.Items.Add(mnuAutoCanvas);

                var mnuFitCanvas = new MenuItem { Header = MenuIcons.Format(MenuIcons.FitToContent, "Fit Lanes to Nodes") };
                mnuFitCanvas.Click += (s, ev) => FitLanesToNodes();
                _contextMenu.Items.Add(mnuFitCanvas);

                return;
            }

            // Node Context Menu
            var mnuCreateLane = new MenuItem { Header = MenuIcons.Format(MenuIcons.Frame, "Create Frame from Selection") };
            mnuCreateLane.Click += (s, ev) => CreateLaneFromSelectedNodes();
            _contextMenu.Items.Add(mnuCreateLane);
            _contextMenu.Items.Add(new Separator());

            // Connect to Step Submenu
            var mnuConnect = new MenuItem { Header = MenuIcons.Format(MenuIcons.Connect, "Connect to Step...") };
            var otherNodes = _definition.Nodes.Where(n => n.Id != _selectedNode.Id).ToList();
            if (otherNodes.Count == 0)
            {
                mnuConnect.Items.Add(new MenuItem { Header = "(No other steps)", IsEnabled = false });
            }
            else
            {
                foreach (var target in otherNodes)
                {
                    var tgt = target;
                    var item = new MenuItem { Header = $"{MenuIcons.ArrowRight} {tgt.Title}" };
                    item.Click += (s, ev) =>
                    {
                        if (_selectedNode != null)
                        {
                            var sp = ProcessPortPosition.Right;
                            var tp = ProcessPortPosition.Left;
                            if (_selectedNode.X > tgt.X)
                            {
                                sp = ProcessPortPosition.Left;
                                tp = ProcessPortPosition.Right;
                            }
                            else if (Math.Abs(_selectedNode.X - tgt.X) < 100)
                            {
                                sp = _selectedNode.Y < tgt.Y ? ProcessPortPosition.Bottom : ProcessPortPosition.Top;
                                tp = _selectedNode.Y < tgt.Y ? ProcessPortPosition.Top : ProcessPortPosition.Bottom;
                            }
                            AddConnection(_selectedNode.Id, tgt.Id, "", "#0EA5E9", sp, tp);
                        }
                    };
                    mnuConnect.Items.Add(item);
                }
            }
            _contextMenu.Items.Add(mnuConnect);

            // Node Context Menu
            var mnuEdit = new MenuItem { Header = "Edit Title & Subtitle..." };
            mnuEdit.Click += (s, ev) => ShowEditTitleDialog();
            _contextMenu.Items.Add(mnuEdit);

            // Assign Action Submenu
            var mnuAction = new MenuItem { Header = "Assign Navigation Action" };
            var mnuClearAction = new MenuItem { Header = "(None / Clear Action)" };
            mnuClearAction.Click += (s, ev) =>
            {
                if (_selectedNode != null)
                {
                    _selectedNode.ActionKey = string.Empty;
                    InvalidateVisual();
                }
            };
            mnuAction.Items.Add(mnuClearAction);
            mnuAction.Items.Add(new Separator());

            var actions = ProcessActionRegistry.GetAllActions();
            if (actions.Count == 0)
            {
                mnuAction.Items.Add(new MenuItem { Header = "(No registered actions)", IsEnabled = false });
            }
            else
            {
                var groups = actions.GroupBy(a => a.Category);
                foreach (var grp in groups)
                {
                    var catMenu = new MenuItem { Header = grp.Key };
                    foreach (var act in grp)
                    {
                        string actionKey = act.Key;
                        var actItem = new MenuItem
                        {
                            Header = act.Title,
                            IsChecked = (_selectedNode?.ActionKey == actionKey)
                        };
                        actItem.Click += (s, ev) =>
                        {
                            if (_selectedNode != null)
                            {
                                _selectedNode.ActionKey = actionKey;
                                InvalidateVisual();
                            }
                        };
                        catMenu.Items.Add(actItem);
                    }
                    mnuAction.Items.Add(catMenu);
                }
            }
            _contextMenu.Items.Add(mnuAction);

            // Change Shape Submenu
            var mnuShape = new MenuItem { Header = "Change Shape" };
            AddShapeOption(mnuShape, "Task Card", ProcessNodeShape.TaskCard);
            AddShapeOption(mnuShape, "Decision Diamond", ProcessNodeShape.DecisionDiamond);
            AddShapeOption(mnuShape, "Start Terminal", ProcessNodeShape.StartTerminal);
            AddShapeOption(mnuShape, "End Terminal", ProcessNodeShape.EndTerminal);
            _contextMenu.Items.Add(mnuShape);

            _contextMenu.Items.Add(new Separator());

            var mnuDelete = new MenuItem { Header = "Delete Step" };
            mnuDelete.Click += (s, ev) =>
            {
                if (_selectedNode != null)
                {
                    string id = _selectedNode.Id;
                    _definition.Nodes.Remove(_selectedNode);
                    _definition.Connections.RemoveAll(c => c.SourceNodeId == id || c.TargetNodeId == id);
                    _selectedNode = null;
                    InvalidateVisual();
                    DefinitionChanged?.Invoke(this, EventArgs.Empty);
                }
            };
            _contextMenu.Items.Add(mnuDelete);
        }

        private void AddShapeOption(MenuItem parent, string title, ProcessNodeShape shape)
        {
            var item = new MenuItem { Header = title };
            item.Click += (s, ev) =>
            {
                if (_selectedNode != null)
                {
                    _selectedNode.Shape = shape;
                    InvalidateVisual();
                    DefinitionChanged?.Invoke(this, EventArgs.Empty);
                }
            };
            parent.Items.Add(item);
        }

        private void ShowEditTitleDialog()
        {
            if (_selectedNode == null) return;

            var win = new Window
            {
                Title = "Configure Process Node",
                Width = 380,
                Height = 260,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                ResizeMode = ResizeMode.NoResize,
                Background = ZeroWpfTheme.BgCard
            };

            var stack = new StackPanel { Margin = new Thickness(16) };

            stack.Children.Add(new TextBlock { Text = "Title:", Foreground = ZeroWpfTheme.TextPrimary, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 4) });
            var txtTitle = new ZTextBox { Text = _selectedNode.Title, Margin = new Thickness(0, 0, 0, 10), Padding = new Thickness(4), Height = 30 };
            stack.Children.Add(txtTitle);

            stack.Children.Add(new TextBlock { Text = "Subtitle / Description:", Foreground = ZeroWpfTheme.TextPrimary, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 4) });
            var txtSub = new ZTextBox { Text = _selectedNode.Subtitle, Height = 60, TextWrapping = TextWrapping.Wrap, AcceptsReturn = true, Margin = new Thickness(0, 0, 0, 10), Padding = new Thickness(4) };
            stack.Children.Add(txtSub);

            var btnPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 6, 0, 0) };
            var btnOk = new ZButton { Content = "OK", Variant = ButtonVariant.Primary, Width = 75, Height = 28, Margin = new Thickness(0, 0, 8, 0), IsDefault = true };
            var btnCancel = new ZButton { Content = "Cancel", Variant = ButtonVariant.Secondary, Width = 75, Height = 28, IsCancel = true };

            btnOk.Click += (s, e) =>
            {
                _selectedNode.Title = txtTitle.Text;
                _selectedNode.Subtitle = txtSub.Text;
                InvalidateVisual();
                DefinitionChanged?.Invoke(this, EventArgs.Empty);
                win.DialogResult = true;
                win.Close();
            };

            btnPanel.Children.Add(btnOk);
            btnPanel.Children.Add(btnCancel);
            stack.Children.Add(btnPanel);

            win.Content = stack;
            win.ShowDialog();
        }

        private void ShowRenameLaneDialog(ProcessFlowLane lane)
        {
            if (lane == null) return;

            var win = new Window
            {
                Title = "Configure Swimlane / Group Frame",
                Width = 460,
                Height = 390,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                ResizeMode = ResizeMode.NoResize,
                Background = ZeroWpfTheme.BgCard
            };

            string selectedHeaderHex = lane.HeaderColorHex;
            string selectedBgHex = lane.BackgroundColorHex;

            var stack = new StackPanel { Margin = new Thickness(16) };
            stack.Children.Add(new TextBlock { Text = "Lane Title:", Foreground = ZeroWpfTheme.TextPrimary, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 4) });
            var txtTitle = new ZTextBox { Text = lane.Title, Margin = new Thickness(0, 0, 0, 12), Padding = new Thickness(4), Height = 30 };
            stack.Children.Add(txtTitle);

            var cpeHeader = new ZColorPicker { SelectedColor = ParseColor(selectedHeaderHex, Colors.Gray), Height = 32 };
            var cpeBg = new ZColorPicker { SelectedColor = ParseColor(selectedBgHex, Color.FromRgb(248, 250, 252)), Height = 32 };

            cpeHeader.ColorChanged += (s, c) =>
            {
                selectedHeaderHex = $"#{c.R:X2}{c.G:X2}{c.B:X2}";
            };

            cpeBg.ColorChanged += (s, c) =>
            {
                selectedBgHex = $"#{c.R:X2}{c.G:X2}{c.B:X2}";
            };

            stack.Children.Add(new TextBlock { Text = "Color Theme Presets:", Foreground = ZeroWpfTheme.TextPrimary, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 6) });
            var wrapPresets = new WrapPanel { Margin = new Thickness(0, 0, 0, 14) };

            Border? selectedBorder = null;

            foreach (var preset in ProcessFlowLane.DefaultPresets)
            {
                var p = preset;
                Color hColor = ParseColor(p.HeaderHex, Color.FromRgb(100, 116, 139));
                Color bColor = ParseColor(p.BgHex, Color.FromRgb(248, 250, 252));

                var border = new Border
                {
                    Width = 40,
                    Height = 28,
                    Margin = new Thickness(3),
                    CornerRadius = new CornerRadius(4),
                    BorderThickness = new Thickness(selectedHeaderHex == p.HeaderHex ? 2.5 : 1.2),
                    BorderBrush = new SolidColorBrush(selectedHeaderHex == p.HeaderHex ? Colors.Black : hColor),
                    Background = new SolidColorBrush(bColor),
                    Cursor = Cursors.Hand,
                    ToolTip = p.Name
                };

                var topBar = new Border
                {
                    Height = 8,
                    VerticalAlignment = VerticalAlignment.Top,
                    CornerRadius = new CornerRadius(3, 3, 0, 0),
                    Background = new SolidColorBrush(hColor)
                };
                border.Child = topBar;

                if (selectedHeaderHex == p.HeaderHex)
                {
                    selectedBorder = border;
                }

                border.MouseLeftButtonDown += (s, e) =>
                {
                    if (selectedBorder != null)
                    {
                        selectedBorder.BorderThickness = new Thickness(1.2);
                        selectedBorder.BorderBrush = new SolidColorBrush(ParseColor(selectedHeaderHex, Colors.Gray));
                    }
                    selectedHeaderHex = p.HeaderHex;
                    selectedBgHex = p.BgHex;
                    selectedBorder = border;
                    border.BorderThickness = new Thickness(2.5);
                    border.BorderBrush = new SolidColorBrush(Colors.Black);
                    cpeHeader.SelectedColor = ParseColor(p.HeaderHex, Colors.Gray);
                    cpeBg.SelectedColor = ParseColor(p.BgHex, Color.FromRgb(248, 250, 252));
                };

                wrapPresets.Children.Add(border);
            }
            stack.Children.Add(wrapPresets);

            var pickersPanel = new Grid { Margin = new Thickness(0, 0, 0, 14) };
            pickersPanel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            pickersPanel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16, GridUnitType.Pixel) });
            pickersPanel.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var headerCol = new StackPanel();
            headerCol.Children.Add(new TextBlock { Text = "Header / Accent:", Foreground = ZeroWpfTheme.TextPrimary, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 4) });
            headerCol.Children.Add(cpeHeader);
            Grid.SetColumn(headerCol, 0);

            var bgCol = new StackPanel();
            bgCol.Children.Add(new TextBlock { Text = "Background Color:", Foreground = ZeroWpfTheme.TextPrimary, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 4) });
            bgCol.Children.Add(cpeBg);
            Grid.SetColumn(bgCol, 2);

            pickersPanel.Children.Add(headerCol);
            pickersPanel.Children.Add(bgCol);
            stack.Children.Add(pickersPanel);

            var btnPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 6, 0, 0) };
            var btnOk = new ZButton { Content = "Save", Variant = ButtonVariant.Primary, Width = 75, Height = 28, Margin = new Thickness(0, 0, 8, 0), IsDefault = true };
            var btnCancel = new ZButton { Content = "Cancel", Variant = ButtonVariant.Secondary, Width = 75, Height = 28, IsCancel = true };

            btnOk.Click += (s, e) =>
            {
                lane.Title = txtTitle.Text.Trim();
                lane.HeaderColorHex = selectedHeaderHex;
                lane.BackgroundColorHex = selectedBgHex;
                InvalidateVisual();
                DefinitionChanged?.Invoke(this, EventArgs.Empty);
                win.DialogResult = true;
                win.Close();
            };

            btnPanel.Children.Add(btnOk);
            btnPanel.Children.Add(btnCancel);
            stack.Children.Add(btnPanel);

            win.Content = stack;
            win.ShowDialog();
        }

        #endregion

        #region Mouse Interaction

        private ProcessFlowNode? HitTestNode(Point worldPt)
        {
            for (int i = _definition.Nodes.Count - 1; i >= 0; i--)
            {
                var n = _definition.Nodes[i];
                var rect = new Rect(n.X, n.Y, n.Width, n.Height);
                if (rect.Contains(worldPt))
                {
                    return n;
                }
            }
            return null;
        }

        protected override void OnMouseDown(MouseButtonEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            Point screenPt = e.GetPosition(this);
            Point worldPt = ScreenToWorld(screenPt);

            if (e.ChangedButton == MouseButton.Middle || (e.ChangedButton == MouseButton.Right && !_isDesignMode))
            {
                _isPanning = true;
                _panStartMouse = screenPt;
                _panStartOffset = _panOffset;
                CaptureMouse();
                e.Handled = true;
                return;
            }

            if (e.ClickCount == 2 && e.ChangedButton == MouseButton.Left)
            {
                if (HitTestNode(worldPt) == null && HitTestLane(worldPt) == null)
                {
                    ZoomToFit();
                    e.Handled = true;
                    return;
                }
            }

            if (e.ChangedButton == MouseButton.Left)
            {
                // 1. Check if interacting with SelectedLane handles in design mode
                if (_isDesignMode && _selectedLane != null)
                {
                    var handle = HitTestLaneHandle(_selectedLane, worldPt);
                    if (handle != LaneResizeHandle.None)
                    {
                        _activeLaneHandle = handle;
                        _laneResizeStartMouse = worldPt;
                        _laneInitialBounds = new Rect(_selectedLane.X, _selectedLane.Y, _selectedLane.Width, _selectedLane.Height);
                        _laneNodeInitialPositions.Clear();
                        foreach (var n in _definition.Nodes.Where(n => n.LaneId == _selectedLane.Id || _selectedLane.Contains(n.X + n.Width / 2, n.Y + n.Height / 2)))
                        {
                            _laneNodeInitialPositions[n.Id] = new Point(n.X, n.Y);
                        }
                        CaptureMouse();
                        e.Handled = true;
                        return;
                    }
                }

                // 2. Check if clicking on node
                var hit = HitTestNode(worldPt);
                if (hit != null)
                {
                    SelectedNode = hit;
                    SelectedLane = null;
                    if (_isDesignMode)
                    {
                        _isDraggingNode = true;
                        _nodeDragStartMouse = screenPt;
                        _nodeDragStartPos = new Point(hit.X, hit.Y);
                        CaptureMouse();
                    }
                    e.Handled = true;
                    return;
                }

                // 3. Check if clicking on Swimlane
                var hitLane = HitTestLane(worldPt);
                if (hitLane != null)
                {
                    SelectedLane = hitLane;
                    SelectedNode = null;
                    if (_isDesignMode && (worldPt.Y <= hitLane.Y + 36 || Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)))
                    {
                        _activeLaneHandle = LaneResizeHandle.HeaderMove;
                        _laneResizeStartMouse = worldPt;
                        _laneInitialBounds = new Rect(hitLane.X, hitLane.Y, hitLane.Width, hitLane.Height);
                        _laneNodeInitialPositions.Clear();
                        foreach (var n in _definition.Nodes.Where(n => n.LaneId == hitLane.Id || hitLane.Contains(n.X + n.Width / 2, n.Y + n.Height / 2)))
                        {
                            _laneNodeInitialPositions[n.Id] = new Point(n.X, n.Y);
                        }
                        CaptureMouse();
                    }
                    e.Handled = true;
                    return;
                }

                // 4. Blank canvas
                SelectedNode = null;
                SelectedLane = null;
                _isPanning = true;
                _panStartMouse = screenPt;
                _panStartOffset = _panOffset;
                CaptureMouse();
                e.Handled = true;
            }
            else if (e.ChangedButton == MouseButton.Right && _isDesignMode)
            {
                _rightClickLocation = worldPt;
                var hitNode = HitTestNode(worldPt);
                if (hitNode != null)
                {
                    SelectedNode = hitNode;
                    SelectedLane = null;
                }
                else
                {
                    var hitLane = HitTestLane(worldPt);
                    SelectedLane = hitLane;
                    SelectedNode = null;
                }
                _contextMenu.PlacementTarget = this;
                _contextMenu.IsOpen = true;
                e.Handled = true;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Point screenPt = e.GetPosition(this);
            Point worldPt = ScreenToWorld(screenPt);

            if (_activeLaneHandle != LaneResizeHandle.None && _selectedLane != null && _isDesignMode)
            {
                ApplyLaneResize(worldPt.X - _laneResizeStartMouse.X, worldPt.Y - _laneResizeStartMouse.Y);
                InvalidateVisual();
                return;
            }

            if (_isPanning)
            {
                _panOffset = new Point(
                    _panStartOffset.X + (screenPt.X - _panStartMouse.X),
                    _panStartOffset.Y + (screenPt.Y - _panStartMouse.Y)
                );
                InvalidateVisual();
                return;
            }

            if (_isDraggingNode && _selectedNode != null && _isDesignMode)
            {
                double dx = (screenPt.X - _nodeDragStartMouse.X) / _zoom;
                double dy = (screenPt.Y - _nodeDragStartMouse.Y) / _zoom;
                _selectedNode.X = Math.Max(0, _nodeDragStartPos.X + dx);
                _selectedNode.Y = Math.Max(0, _nodeDragStartPos.Y + dy);
                InvalidateVisual();
                return;
            }

            if (_isDesignMode && _selectedLane != null && !_isPanning && !_isDraggingNode)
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

            var hovered = HitTestNode(worldPt);
            var hLane = HitTestLane(worldPt);
            bool laneChanged = (hLane != _hoveredLane);
            _hoveredLane = hLane;

            if (hovered != _hoveredNode || laneChanged)
            {
                _hoveredNode = hovered;
                Cursor = _hoveredNode != null ? (_isDesignMode ? Cursors.SizeAll : Cursors.Hand) : Cursors.Arrow;
                InvalidateVisual();
            }
        }

        protected override void OnMouseUp(MouseButtonEventArgs e)
        {
            base.OnMouseUp(e);
            ReleaseMouseCapture();

            if (_activeLaneHandle != LaneResizeHandle.None)
            {
                _activeLaneHandle = LaneResizeHandle.None;
                DefinitionChanged?.Invoke(this, EventArgs.Empty);
                InvalidateVisual();
                return;
            }

            bool wasDragging = _isDraggingNode;
            _isPanning = false;
            _isDraggingNode = false;

            Point worldPt = ScreenToWorld(e.GetPosition(this));
            var hit = HitTestNode(worldPt);

            if (e.ChangedButton == MouseButton.Left && !wasDragging && hit != null)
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
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (_isDesignMode && e.Key == Key.Delete)
            {
                if (_selectedNode != null)
                {
                    string id = _selectedNode.Id;
                    _definition.Nodes.Remove(_selectedNode);
                    _definition.Connections.RemoveAll(c => c.SourceNodeId == id || c.TargetNodeId == id);
                    _selectedNode = null;
                    InvalidateVisual();
                    DefinitionChanged?.Invoke(this, EventArgs.Empty);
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
                    InvalidateVisual();
                    DefinitionChanged?.Invoke(this, EventArgs.Empty);
                    e.Handled = true;
                }
            }
        }

protected override void OnMouseWheel(MouseWheelEventArgs e)
        {
            base.OnMouseWheel(e);

            bool isCtrl = (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control;
            bool isShift = (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift;

            if (_wheelZoomRequiresCtrl && !isCtrl)
            {
                if (_enableWheelPan)
                {
                    double delta = e.Delta;
                    if (isShift)
                    {
                        _panOffset = new Point(_panOffset.X + delta, _panOffset.Y);
                    }
                    else
                    {
                        _panOffset = new Point(_panOffset.X, _panOffset.Y + delta);
                    }
                    InvalidateVisual();
                    e.Handled = true;
                }
                return;
            }

            double oldZoom = _zoom;
            double zoomDelta = e.Delta > 0 ? 1.15 : 0.87;
            ZoomFactor = _zoom * zoomDelta;

            Point mouse = e.GetPosition(this);
            _panOffset = new Point(
                mouse.X - (mouse.X - _panOffset.X) * (_zoom / oldZoom),
                mouse.Y - (mouse.Y - _panOffset.Y) * (_zoom / oldZoom)
            );
            InvalidateVisual();
            e.Handled = true;
        }

        #endregion

    }
}
