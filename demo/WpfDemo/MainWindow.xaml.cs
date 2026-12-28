using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using ZeroUI.Core.Common;
using ZeroUI.Core.Data;
using ZeroUI.Core.Input.Date;
using ZeroUI.Core.Scene;
using ZeroUI.Core.Theme;
using ZeroUI.Core.Signal;
using ZeroUI.Core.Memory;
using ZeroUI.Core.Automation;
using ZeroUI.Core.Pivot;
using ZeroUI.Core.Range;
using ZeroUI.Demo.Data;
using ZeroUI.Wpf.Range;
using ZeroUI.Wpf.Charts.Model;
using ZeroUI.Wpf.Editors;
using ZeroUI.Wpf.Industrial;
using ZeroUI.Wpf.Docking;
using ZeroUI.Wpf.Diagram;
using ZeroUI.Wpf.DataGrid;
using ZeroUI.Wpf.Charts;
using ZeroUI.Wpf.Navigation;
using ZeroUI.Wpf.Overlays;
using ZeroUI.Wpf.Reporting;
using ZeroUI.Wpf.Feedback;
using ZeroUI.Wpf.Theme;
using ZeroUI.Core.Scada.Safety;
using ZeroUI.Core.Editors;
using ZeroUI.Core.Scada;
using ZeroUI.Core.Notification;
using ZeroUI.Wpf.Rendering;
using ZeroUI.Wpf.Layout;

namespace ZeroUI.Samples.WpfDemo
{
    public partial class MainWindow : Window
    {
        private InventorySource? _inventorySource;
        private DispatcherTimer? _telemetryTimer;
        private DispatcherTimer? _scadaSimTimer;
        private bool _isSimulating = true;
        private System.Threading.CancellationTokenSource? _filterCts;

        // Telemetry tracking
        private int _frameCount = 0;
        private Stopwatch _fpsStopwatch = Stopwatch.StartNew();
        private double _currentFps = 0.0;
        private int _initialGc0 = 0;
        private int _initialGc1 = 0;
        private int _initialGc2 = 0;

        // SCADA Simulation State
        private double _simRpm = 1840;
        private double _simPressure = 145;
        private int _simTaktSeconds = 265;
        private int _simCycles = 1842;
        private bool _isScopePaused = false;
        private double _scopeAngle = 0.0;

        public MainWindow()
        {
            InitializeComponent();
            SetupNavigationRail();
            SetupColumns();
            SetupCharts();
            SetupTelemetry();
            SetupScadaSimulation();
            SetupSafetyDemo();
            SetupEnterpriseControls();
            SetupPivotGrid();
            SetupGanttChart();
            SetupDockAndDiagram();
            SetupSignalScope();
            SetupHexInspector();
            SetupStateExecutor();
            SetupEnterpriseCommercialSuite();
            SetupDesignToolsDemo();
            SetupSecurityDemo();
            SetupAiOcrDemo();
            SetupStandardizedSuite();

            CompositionTarget.Rendering += OnCompositionRendering;

            // Setup Skin Selector & Studio
            RefreshSkinSelector();
            ZeroSkinManager.SkinChanged += skin =>
            {
                Dispatcher.Invoke(() =>
                {
                    if (ComboSkinSelector.SelectedItem != skin)
                    {
                        ComboSkinSelector.SelectedItem = skin;
                    }
                    ApplySkin(skin);
                });
            };
            ZeroSkinManager.RegistryChanged += () =>
            {
                Dispatcher.Invoke(RefreshSkinSelector);
            };

            // Load initial 100k records for instant wow factor
            LoadData(100000);
            ApplySkin(ZeroSkinManager.CurrentSkin);

            // Populate Radio Group options
            RadioDispatchMode.Items = new[] { "Standard JIT Dispatch", "High-Priority Hotlot", "Hold for Quality Audit" };
            RadioSamplingTier.Items = new[] { "Level I (10%)", "Level II (Normal 100%)", "Level III (Tightened)" };

            // Populate Segmented options
            SegPeriod.Items = new[] { "Real-Time 1s", "Shift 8h", "Daily", "Weekly", "Quarterly" };
            SegFilter.Items = new[] { "All Units", "Running", "Degraded", "Faulted" };

            // Setup DatePickers
            DatePickerStart.SelectedDate = DateTime.Today;
            DatePickerEnd.SelectedDate = DateTime.Today.AddDays(14);

            // Setup DateRangePicker
            DemoDateRangePicker.SetRange(DateTime.Today.AddDays(-7), DateTime.Today);

            // Populate Lookup with 5,000 industrial items
            var lookupItems = new List<LookUpItem>(5000);
            for (int i = 1; i <= 5000; i++)
            {
                lookupItems.Add(new LookUpItem(
                    key: $"AST-{i:D5}",
                    displayText: $"Transducer Transmitter PT-{i:D4}",
                    subText: $"Building {((i % 5) + 1)} • Line {((char)('A' + (i % 6)))} • Modbus ID {i % 254 + 1}",
                    category: i % 10 == 0 ? "Calibrated" : (i % 7 == 0 ? "Inspect" : "Active")
                ));
            }
            DemoAssetLookup.SetItems(lookupItems);

            // Populate TokenEdit autocomplete suggestions
            DemoNodeTokenEdit.AvailableTokens = new[]
            {
                "PLC-01", "PLC-02", "Modbus-Gateway", "HighPriority", "LowLatency",
                "OPC-UA", "SCADA-Master", "LineA", "LineB", "SafetyInterlock", "ISA-95"
            };

            // Setup SCADA Plant Mimic Scene
            var plantScene = new ZeroScene();
            var tk1 = ZeroSceneNode.CreateTank("TK-101", "Raw Chemical TK-101", 60, 50, 95, 140);
            tk1.Value = 76.5;
            tk1.State = ScadaNodeState.Running;
            plantScene.AddNode(tk1);

            var tk2 = ZeroSceneNode.CreateTank("TK-102", "Catalyst Mix TK-102", 320, 50, 95, 140);
            tk2.Value = 44.0;
            tk2.State = ScadaNodeState.Running;
            plantScene.AddNode(tk2);

            var tk3 = ZeroSceneNode.CreateTank("TK-103", "Finished Yield TK-103", 580, 50, 95, 140);
            tk3.Value = 89.2;
            tk3.State = ScadaNodeState.Warning;
            plantScene.AddNode(tk3);

            var p1 = ZeroSceneNode.CreatePump("P-101A", "Primary Feed P-101A", 205, 105, 24);
            p1.Value = 1450;
            p1.State = ScadaNodeState.Running;
            plantScene.AddNode(p1);

            var p2 = ZeroSceneNode.CreatePump("P-102A", "Transfer Pump P-102A", 465, 105, 24);
            p2.Value = 1780;
            p2.State = ScadaNodeState.Running;
            plantScene.AddNode(p2);

            var v1 = ZeroSceneNode.CreateValve("XV-101", "Inlet Valve XV-101", 210, 65);
            v1.State = ScadaNodeState.Running;
            plantScene.AddNode(v1);

            var v2 = ZeroSceneNode.CreateValve("XV-102", "Transfer Valve XV-102", 470, 65);
            v2.State = ScadaNodeState.Running;
            plantScene.AddNode(v2);

            var tt1 = ZeroSceneNode.CreateSensor("TT-101", "Tank Temp 68.5°C", 72, 210, "°C");
            tt1.Value = 68.5;
            plantScene.AddNode(tt1);

            var pt2 = ZeroSceneNode.CreateSensor("PT-102", "Line Press 4.2 Bar", 332, 210, "Bar");
            pt2.Value = 4.2;
            plantScene.AddNode(pt2);

            PlantCanvas.Scene = plantScene;

            // Setup Recirculation Header Polyline Pipeline
            RecircPipeFlow.FluidType = ZeroFluidType.CoolingWater;
            RecircPipeFlow.SetPoints(new[]
            {
                new Point(30, 20),
                new Point(220, 20),
                new Point(220, 75),
                new Point(450, 75),
                new Point(450, 25),
                new Point(680, 25),
                new Point(680, 85),
                new Point(920, 85)
            });

            // Register Windows Action Center Notification Bridge
            WindowsNotificationBridge.RegisterMainWindow(this);
            ComboDeliveryMode.ItemsSource = Enum.GetValues(typeof(ZeroNotificationDeliveryMode));
            ComboDeliveryMode.SelectedItem = ToastStackManager.DeliveryMode;
            ChkRouteAlarmsToSystem.IsChecked = ToastStackManager.RouteAlarmsToSystem;
        }

        private void RefreshSkinSelector()
        {
            var cur = ZeroSkinManager.CurrentSkin;
            ComboSkinSelector.ItemsSource = null;
            ComboSkinSelector.ItemsSource = ZeroSkinManager.AvailableSkins;
            ComboSkinSelector.SelectedItem = cur;
        }

        private void BtnSkinStudio_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SkinStudioDialog { Owner = this };
            dialog.ShowDialog();
        }

        private void SetupNavigationRail()
        {
            MainNavRail.Items.Clear();
            MainNavRail.Items.Add(new SideNavItem("c0", "Parity Suite (W6-8)", "🚀", "NEW STANDARDIZED", 5));
            MainNavRail.Items.Add(new SideNavItem("c1", "Big Data & Grids", "⚡", "DATA & BENCHMARK", 3));
            MainNavRail.Items.Add(new SideNavItem("c2", "Industrial Verticals", "🏭", "VERTICAL DOMAINS", 7));
            MainNavRail.Items.Add(new SideNavItem("c3", "SCADA & Edge", "⚙️", "AUTOMATION & SCADA", 5));
            MainNavRail.Items.Add(new SideNavItem("c4", "Network & Infra", "🌐", "AUTOMATION & SCADA", 6));
            MainNavRail.Items.Add(new SideNavItem("c5", "MES Smart Factory", "📦", "MANUFACTURING & OPS", 2));
            MainNavRail.Items.Add(new SideNavItem("c6", "Analytics & Signals", "📊", "ANALYTICS & DIAGNOSTICS", 4));
            MainNavRail.Items.Add(new SideNavItem("c7", "Form Editors & UI", "🎨", "UI TOOLKIT & CONTROLS", 5));
            MainNavRail.Items.Add(new SideNavItem("c8", "AI & Vision Studio", "🤖", "AI & COMPUTER VISION", 2));

            MainNavRail.SelectedIndex = 0;
            MainNavRail.ItemSelected += (s, e) =>
            {
                if (MainTabs.SelectedIndex != e.Index && e.Index >= 0 && e.Index < MainTabs.Items.Count)
                {
                    MainTabs.SelectedIndex = e.Index;
                }
            };

            MainTabs.SelectionChanged += (s, e) =>
            {
                if (e.Source == MainTabs && MainNavRail.SelectedIndex != MainTabs.SelectedIndex && MainTabs.SelectedIndex >= 0)
                {
                    MainNavRail.SelectedIndex = MainTabs.SelectedIndex;
                }
            };
        }

        private void SetupColumns()
        {
            VirtualGrid.Columns.Clear();

            var colActive = new ZeroColumn("Active", 65, CellAlignment.Center)
            {
                ColumnType = GridColumnType.Boolean,
                Summary = SummaryType.Count,
                SummaryFormat = "{0:N0} total"
            };
            var colCategory = new ZeroColumn("Category", 145, CellAlignment.Left) { AllowGrouping = true };
            var colId = new ZeroColumn("ID", 75, CellAlignment.Right) { ReadOnly = true, IsPinned = true };
            var colCode = new ZeroColumn("Material Code", 125, CellAlignment.Left) { ReadOnly = true, IsPinned = true };
            var colName = new ZeroColumn("Description / Component Name", 230, CellAlignment.Left);
            var colQty = new ZeroColumn("Quantity", 90, CellAlignment.Right)
            {
                ColumnType = GridColumnType.Numeric,
                Summary = SummaryType.Sum,
                SummaryFormat = "{0:N0}",
                CustomValidator = val =>
                {
                    if (int.TryParse(val.Replace(",", ""), out int q) && q >= 0 && q <= 100000)
                        return (true, null);
                    return (false, "Quantity must be an integer between 0 and 100,000");
                }
            };
            var colPrice = new ZeroColumn("Unit Price ($)", 115, CellAlignment.Right)
            {
                ColumnType = GridColumnType.Numeric,
                Summary = SummaryType.Average,
                SummaryFormat = "Avg: ${0:N2}",
                CustomValidator = val =>
                {
                    if (double.TryParse(val.Replace(",", ""), out double p) && p >= 0)
                        return (true, null);
                    return (false, "Unit Price must be non-negative");
                }
            };
            var colTotal = new ZeroColumn("Total Amount ($)", 135, CellAlignment.Right) { ReadOnly = true, Summary = SummaryType.Sum, SummaryFormat = "${0:N2}" };
            var colYield = new ZeroColumn("Yield %", 120, CellAlignment.Center)
            {
                ColumnType = GridColumnType.Numeric,
                Summary = SummaryType.Average,
                SummaryFormat = "Avg: {0:P0}"
            };
            var colLot = new ZeroColumn("Lot Number", 120, CellAlignment.Center)
            {
                ColumnType = GridColumnType.Masked,
                Mask = "LOT-000000",
                CustomValidator = val =>
                {
                    if (string.IsNullOrWhiteSpace(val) || val.Contains("_"))
                        return (false, "Lot number must have 6 digits (e.g. LOT-202601)");
                    return (true, null);
                }
            };
            var colStatus = new ZeroColumn("Inspection Status", 135, CellAlignment.Center);

            VirtualGrid.Columns.Add(colActive);
            VirtualGrid.Columns.Add(colCategory);
            VirtualGrid.Columns.Add(colId);
            VirtualGrid.Columns.Add(colCode);
            VirtualGrid.Columns.Add(colName);
            VirtualGrid.Columns.Add(colQty);
            VirtualGrid.Columns.Add(colPrice);
            VirtualGrid.Columns.Add(colTotal);
            VirtualGrid.Columns.Add(colYield);
            VirtualGrid.Columns.Add(colLot);
            VirtualGrid.Columns.Add(colStatus);

            VirtualGrid.ShowFooter = true;
            VirtualGrid.ShowGroupPanel = true;
            VirtualGrid.SelectionMode = ZeroGridSelectionMode.MultiRow;

            // Enterprise Group Summaries
            VirtualGrid.GroupSummaries.Add(new GroupSummaryItem(-1, GroupSummaryType.Count, null, "Items"));
            VirtualGrid.GroupSummaries.Add(new GroupSummaryItem(5, GroupSummaryType.Sum, "{0:N0}", "Total Qty"));
            VirtualGrid.GroupSummaries.Add(new GroupSummaryItem(6, GroupSummaryType.Average, "${0:N2}", "Avg Price"));
            VirtualGrid.GroupSummaries.Add(new GroupSummaryItem(7, GroupSummaryType.Sum, "${0:N2}", "Total Amount"));

            // Conditional Formatting Rule: Highlight high quantity
            VirtualGrid.ConditionalRules.Add(new ConditionalFormattingRule(
                columnIndex: 5,
                op: ConditionOperator.GreaterThan,
                value1: 400,
                backColor: 0x4010B981,
                textColor: 0xFF34D399
            ));

            VirtualGrid.CellValueChanged += (s, args) =>
            {
                TxtLatency.Text = $"Cell edited: [{args.VisualRowIndex},{args.ColumnIndex}] = \"{args.NewValue}\"";
            };

            VirtualGrid.SelectionChanged += (s, e) =>
            {
                if (MainDetailDrawer.IsOpen)
                {
                    UpdateWpfDrawerSelection();
                }
            };

            VirtualGrid.MouseLeftButtonDown += (s, e) =>
            {
                if (e.ClickCount == 2)
                {
                    UpdateWpfDrawerSelection();
                    MainDetailDrawer.Open();
                }
            };

            // Header sort click
            VirtualGrid.ColumnHeaderClicked += async (s, colIdx) =>
            {
                await VirtualGrid.SortByColumnAsync(colIdx);
            };

            VirtualGrid.SortingStarted += (s, e) =>
            {
                TxtLatency.Text = "Sorting... ⏳";
            };

            VirtualGrid.SortingCompleted += (s, elapsed) =>
            {
                TxtLatency.Text = $"{elapsed.TotalMilliseconds:0.#} ms (Sort)";
            };

            // Search Bar wireup
            GridSearch.DensityChanged += (s, density) => VirtualGrid.Density = density;
            GridSearch.SearchTriggered += (s, query) => FilterData(query);
            GridSearch.ExportTriggered += (s, e) =>
            {
                MessageBox.Show($"Exported {VirtualGrid.IndexMap.ActiveCount:N0} rows to CSV successfully!", "ZeroUI Export", MessageBoxButton.OK, MessageBoxImage.Information);
            };

            // Pagination wireup
            GridPager.PageSizeChanged += (s, size) => VirtualGrid.InvalidateVisual();
        }

        private async void LoadData(int count)
        {
            if (count >= 10_000_000)
            {
                BtnLoad10M_Click(this, new RoutedEventArgs());
                return;
            }

            var sw = Stopwatch.StartNew();
            TxtLatency.Text = "Generating...";
            var items = await Task.Run(() => InventorySource.Generate(count));
            _inventorySource = new InventorySource(items);
            VirtualGrid.DataSource = _inventorySource;
            sw.Stop();

            TxtCapacity.Text = $"{count:N0} Rows";
            GridSearch.SetMatchCount(count, count);
            GridPager.UpdateTotalRecords(count);

            _initialGc0 = GC.CollectionCount(0);
            _initialGc1 = GC.CollectionCount(1);
            _initialGc2 = GC.CollectionCount(2);

            TxtLatency.Text = $"{sw.ElapsedMilliseconds} ms (Init)";
        }

        private async void FilterData(string query)
        {
            _filterCts?.Cancel();
            _filterCts = new System.Threading.CancellationTokenSource();
            var token = _filterCts.Token;

            var ds = VirtualGrid.DataSource;
            if (ds == null) return;

            int total = ds.TotalRowCount;
            if (string.IsNullOrWhiteSpace(query))
            {
                VirtualGrid.IndexMap.ResetIdentity(total);
                GridSearch.SetMatchCount(total, total);
                GridPager.UpdateTotalRecords(total);
                VirtualGrid.ClearRowSelection();
                VirtualGrid.InvalidateVisual();
                return;
            }

            try
            {
                var matches = new List<int>();
                if (_inventorySource != null)
                {
                    var items = _inventorySource.Items;
                    await Task.Run(() =>
                    {
                        for (int i = 0; i < items.Length; i++)
                        {
                            if ((i & 0x7FFF) == 0 && token.IsCancellationRequested) return;
                            if (items[i].ItemName.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                                items[i].ItemCode.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                                items[i].Category.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                                items[i].LotNumber.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                matches.Add(i);
                            }
                        }
                    }, token);
                }
                else
                {
                    await Task.Run(() =>
                    {
                        CellValueBuffer buf = new CellValueBuffer();
                        int limit = Math.Min(total, 500_000);
                        for (int i = 0; i < limit && matches.Count < 50_000; i++)
                        {
                            if ((i & 0x7FFF) == 0 && token.IsCancellationRequested) return;
                            buf.Reset();
                            ds.GetCellValue(i, 1, ref buf);
                            if (buf.Text.ToString().IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                matches.Add(i);
                                continue;
                            }
                            buf.Reset();
                            ds.GetCellValue(i, 2, ref buf);
                            if (buf.Text.ToString().IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                matches.Add(i);
                            }
                        }
                    }, token);
                }

                if (!token.IsCancellationRequested)
                {
                    int matchCount = matches.Count;
                    int[] buffer = matches.ToArray();
                    VirtualGrid.IndexMap.SetUnderlyingBuffer(buffer, matchCount);
                    GridSearch.SetMatchCount(matchCount, total);
                    GridPager.UpdateTotalRecords(matchCount);
                    VirtualGrid.ClearRowSelection();
                    VirtualGrid.InvalidateVisual();
                }
            }
            catch (OperationCanceledException) { }
        }

        private void SetupTelemetry()
        {
            _telemetryTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
            _telemetryTimer.Tick += (s, e) =>
            {
                TxtFps.Text = $"{_currentFps:0} FPS";

                int cur0 = GC.CollectionCount(0);
                int cur1 = GC.CollectionCount(1);
                int cur2 = GC.CollectionCount(2);
                int delta0 = cur0 - _initialGc0;
                int delta1 = cur1 - _initialGc1;
                int delta2 = cur2 - _initialGc2;

                TxtGc.Text = $"{delta0} / {delta1} / {delta2}";

                long ramBytes = Process.GetCurrentProcess().WorkingSet64;
                TxtRam.Text = $"{ramBytes / (1024.0 * 1024.0):0.#} MB";
            };
            _telemetryTimer.Start();
        }

        private int _scopeStep = 0;

        private void OnCompositionRendering(object? sender, EventArgs e)
        {
            _frameCount++;
            if (_fpsStopwatch.ElapsedMilliseconds >= 500)
            {
                _currentFps = (_frameCount * 1000.0) / _fpsStopwatch.ElapsedMilliseconds;
                _frameCount = 0;
                _fpsStopwatch.Restart();

                if (DemoD3DCanvas != null && DemoD3DCanvas.IsRenderingActive && TxtD3DFps != null)
                {
                    TxtD3DFps.Text = $"FPS: {DemoD3DCanvas.CurrentFps:F1}";
                }
            }

            // High-Speed Real-Time Oscilloscope Streaming (60 - 144 FPS)
            if (DemoSignalScope != null && DemoSignalScope.IsVisible && DemoSignalScope.Channels.Count >= 4 && !_isScopePaused)
            {
                for (int s = 0; s < 40; s++)
                {
                    _scopeAngle += 0.04;
                    float ch1 = (float)(Math.Sin(_scopeAngle) * 3.3 + (Random.Shared.NextDouble() - 0.5) * 0.15);
                    float ch2 = (float)(Math.Sin(_scopeAngle * 2.8) * 1.8 + Math.Cos(_scopeAngle * 6.5) * 0.6);
                    float ch3 = (_scopeStep % 160 < 80) ? 1.0f : 0.0f;
                    float ch4 = (_scopeStep % 60 < 30) ? 1.0f : 0.0f;
                    _scopeStep++;

                    DemoSignalScope.Channels[0].Buffer.Write(ch1);
                    DemoSignalScope.Channels[1].Buffer.Write(ch2);
                    DemoSignalScope.Channels[2].Buffer.Write(ch3);
                    DemoSignalScope.Channels[3].Buffer.Write(ch4);
                }
                DemoSignalScope.InvalidateVisual();
            }

            // Enterprise Switch Faceplate 60-144 FPS LED Animation
            if (DemoSwitchFaceplate != null && DemoSwitchFaceplate.IsVisible)
            {
                DemoSwitchFaceplate.InvalidateVisual();
            }
        }

        private void SetupScadaSimulation()
        {
            var rand = new Random();
            _scadaSimTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
            _scadaSimTimer.Tick += (s, e) =>
            {
                if (!_isSimulating) return;

                // Turbine speed random walk
                _simRpm += (rand.NextDouble() - 0.49) * 35;
                if (_simRpm < 1200) _simRpm = 1200;
                if (_simRpm > 3400) _simRpm = 3400;
                SpindleGauge.Value = _simRpm;

                // Hydraulic pressure
                _simPressure += (rand.NextDouble() - 0.5) * 4;
                _simPressure = Math.Max(90, Math.Min(230, _simPressure));
                PressureGauge.Value = _simPressure;

                // Takt Timer
                if (rand.Next(0, 10) == 0)
                {
                    _simTaktSeconds--;
                    if (_simTaktSeconds <= 0)
                    {
                        _simTaktSeconds = 300;
                        _simCycles++;
                        CycleCounterDisplay.Value = $"{_simCycles}";
                    }
                    int min = _simTaktSeconds / 60;
                    int sec = _simTaktSeconds % 60;
                    TaktTimerDisplay.Value = $"{min:00}:{sec:00}";
                }

                // Random yellow warning alert on andon tower
                if (_simRpm > 2900)
                {
                    AndonTower.YellowOn = true;
                    AndonTower.RedBlink = true;
                }
                else
                {
                    AndonTower.YellowOn = false;
                    AndonTower.RedBlink = false;
                }

                // Dynamic packet burst traffic fluctuations for switch faceplate
                if (DemoSwitchFaceplate != null && DemoSwitchFaceplate.IsVisible)
                {
                    var ports = DemoSwitchFaceplate.Layout.Ports;
                    if (ports.Count > 0)
                    {
                        for (int k = 0; k < 3; k++)
                        {
                            int pIdx = rand.Next(0, ports.Count);
                            var p = ports[pIdx];
                            if (p.IsLinkUp)
                            {
                                p.RxBytesPerSec = rand.NextDouble() > 0.15 ? rand.Next(1024 * 10, 1024 * 1024 * 80) : 0;
                                p.TxBytesPerSec = rand.NextDouble() > 0.20 ? rand.Next(1024 * 5, 1024 * 1024 * 40) : 0;
                            }
                        }
                    }
                }
            };
            _scadaSimTimer.Start();
        }

        private void ComboSkinSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ComboSkinSelector.SelectedItem is ZeroSkin skin && skin != ZeroSkinManager.CurrentSkin)
            {
                ZeroSkinManager.ApplySkin(skin);
            }
        }

        private void ApplySkin(ZeroSkin skin)
        {
            RootGrid.Background = ZeroWpfTheme.BgPrimary;
            HeaderBar.Background = ZeroWpfTheme.BgCard;
            HeaderBar.BorderBrush = ZeroWpfTheme.BorderDefault;
            HudBorder.Background = ZeroWpfTheme.BgCard;
            HudBorder.BorderBrush = ZeroWpfTheme.BorderDefault;

            BtnSkinStudio.Background = ZeroWpfTheme.PrimaryAccent;
            BtnSkinStudio.Foreground = ZeroWpfTheme.SelectionForeground;

            BtnAbout.Background = ZeroWpfTheme.BgInput;
            BtnAbout.Foreground = ZeroWpfTheme.TextPrimary;

            BtnLoad100K.Background = ZeroWpfTheme.BgInput;
            BtnLoad100K.Foreground = ZeroWpfTheme.TextPrimary;

            BtnLoad1M.Background = ZeroWpfTheme.PrimaryAccent;
            BtnLoad1M.Foreground = ZeroWpfTheme.SelectionForeground;

            BtnLoad10M.Background = ZeroWpfTheme.SecondaryAccent;
            BtnLoad10M.Foreground = ZeroWpfTheme.SelectionForeground;

            BtnGroupCategory.Background = ZeroWpfTheme.BgInput;
            BtnGroupCategory.Foreground = ZeroWpfTheme.TextPrimary;

            BtnClearGrouping.Background = ZeroWpfTheme.BgInput;
            BtnClearGrouping.Foreground = ZeroWpfTheme.TextPrimary;

            BtnToggleExpand.Background = ZeroWpfTheme.BgInput;
            BtnToggleExpand.Foreground = ZeroWpfTheme.TextPrimary;

            BtnSortPrice.Background = ZeroWpfTheme.BgInput;
            BtnSortPrice.Foreground = ZeroWpfTheme.TextPrimary;

            BtnSortQuantity.Background = ZeroWpfTheme.BgInput;
            BtnSortQuantity.Foreground = ZeroWpfTheme.TextPrimary;

            BtnTogglePinning.Background = ZeroWpfTheme.BgInput;
            BtnTogglePinning.Foreground = ZeroWpfTheme.TextPrimary;

            BtnToggleFooter.Background = ZeroWpfTheme.BgInput;
            BtnToggleFooter.Foreground = ZeroWpfTheme.TextPrimary;

            BtnLoadGenericList.Background = ZeroWpfTheme.BgInput;
            BtnLoadGenericList.Foreground = ZeroWpfTheme.TextPrimary;

            BtnClearGrid.Background = ZeroWpfTheme.BgInput;
            BtnClearGrid.Foreground = ZeroWpfTheme.TextPrimary;

            BtnToggleGroupPanel.Background = ZeroWpfTheme.BgInput;
            BtnToggleGroupPanel.Foreground = ZeroWpfTheme.TextPrimary;

            BtnToggleSummaries.Background = ZeroWpfTheme.BgInput;
            BtnToggleSummaries.Foreground = ZeroWpfTheme.TextPrimary;

            BtnRefreshPivot.Background = ZeroWpfTheme.PrimaryAccent;
            BtnRefreshPivot.Foreground = ZeroWpfTheme.SelectionForeground;

            BtnGanttZoomIn.Background = ZeroWpfTheme.BgInput;
            BtnGanttZoomIn.Foreground = ZeroWpfTheme.TextPrimary;

            BtnGanttZoomOut.Background = ZeroWpfTheme.BgInput;
            BtnGanttZoomOut.Foreground = ZeroWpfTheme.TextPrimary;

            BtnGanttAddDemo.Background = ZeroWpfTheme.PrimaryAccent;
            BtnGanttAddDemo.Foreground = ZeroWpfTheme.SelectionForeground;

            BtnAddNode.Background = ZeroWpfTheme.PrimaryAccent;
            BtnAddNode.Foreground = ZeroWpfTheme.SelectionForeground;

            BtnResetDiagram.Background = ZeroWpfTheme.BgInput;
            BtnResetDiagram.Foreground = ZeroWpfTheme.TextPrimary;

            BtnToggleScopeCursors.Background = ZeroWpfTheme.BgInput;
            BtnToggleScopeCursors.Foreground = ZeroWpfTheme.TextPrimary;

            BtnScopeHold.Background = ZeroWpfTheme.PrimaryAccent;
            BtnScopeHold.Foreground = ZeroWpfTheme.SelectionForeground;

            BtnRandomizePacket.Background = ZeroWpfTheme.PrimaryAccent;
            BtnRandomizePacket.Foreground = ZeroWpfTheme.SelectionForeground;

            BtnStateStep.Background = ZeroWpfTheme.PrimaryAccent;
            BtnStateStep.Foreground = ZeroWpfTheme.SelectionForeground;

            BtnStatePause.Background = ZeroWpfTheme.BgInput;
            BtnStatePause.Foreground = ZeroWpfTheme.TextPrimary;

            BtnStateReset.Background = ZeroWpfTheme.BgInput;
            BtnStateReset.Foreground = ZeroWpfTheme.TextPrimary;

            BtnToggleSim.Background = ZeroWpfTheme.BgInput;
            BtnToggleSim.Foreground = ZeroWpfTheme.TextPrimary;

            VirtualGrid.InvalidateVisual();
            BarChart.InvalidateVisual();
            AreaChart.InvalidateVisual();
            CandleChart.InvalidateVisual();
            DonutChart.InvalidateVisual();
            MesHeatmap.InvalidateVisual();
            MainNavRail.Refresh();
        }

        private void BtnLoad100K_Click(object sender, RoutedEventArgs e) => LoadData(100000);

        private void BtnLoad1M_Click(object sender, RoutedEventArgs e) => LoadData(1000000);

        private void BtnLoad10M_Click(object sender, RoutedEventArgs e)
        {
            var sw = Stopwatch.StartNew();
            var source = new ProceduralSource(10000000);
            _inventorySource = null;
            VirtualGrid.DataSource = source;
            sw.Stop();

            TxtCapacity.Text = "10,000,000 Rows (Limitless)";
            GridSearch.SetMatchCount(10000000, 10000000);
            GridPager.UpdateTotalRecords(10000000);

            _initialGc0 = GC.CollectionCount(0);
            _initialGc1 = GC.CollectionCount(1);
            _initialGc2 = GC.CollectionCount(2);

            TxtLatency.Text = $"{sw.ElapsedMilliseconds} ms (Init)";
        }

        private void BtnGroupCategory_Click(object sender, RoutedEventArgs e)
        {
            VirtualGrid.GroupBy(1);
            TxtLatency.Text = $"Grouped by Category ({VirtualGrid.VisualRowCount:N0} visual rows)";
        }

        private void BtnClearGrouping_Click(object sender, RoutedEventArgs e)
        {
            VirtualGrid.ClearGrouping();
            TxtLatency.Text = $"Grouping cleared ({VirtualGrid.VisualRowCount:N0} rows)";
        }

        private void BtnToggleGroupPanel_Click(object sender, RoutedEventArgs e)
        {
            VirtualGrid.ShowGroupPanel = !VirtualGrid.ShowGroupPanel;
            TxtLatency.Text = $"Group Panel {(VirtualGrid.ShowGroupPanel ? "Shown" : "Hidden")}";
        }

        private void BtnToggleSummaries_Click(object sender, RoutedEventArgs e)
        {
            if (VirtualGrid.GroupSummaries.Count > 0)
            {
                VirtualGrid.GroupSummaries.Clear();
                TxtLatency.Text = "Group summaries cleared";
            }
            else
            {
                VirtualGrid.GroupSummaries.Add(new GroupSummaryItem(-1, GroupSummaryType.Count, null, "Items"));
                VirtualGrid.GroupSummaries.Add(new GroupSummaryItem(5, GroupSummaryType.Sum, "{0:N0}", "Total Qty"));
                VirtualGrid.GroupSummaries.Add(new GroupSummaryItem(6, GroupSummaryType.Average, "${0:N2}", "Avg Price"));
                VirtualGrid.GroupSummaries.Add(new GroupSummaryItem(7, GroupSummaryType.Sum, "${0:N2}", "Total Amount"));
                TxtLatency.Text = "Group summaries enabled";
            }
            VirtualGrid.RecalculateGroupSummaries();
            VirtualGrid.InvalidateVisual();
        }

        private bool _allGroupsExpanded = true;
        private void BtnToggleExpand_Click(object sender, RoutedEventArgs e)
        {
            if (_allGroupsExpanded)
            {
                VirtualGrid.CollapseAllGroups();
                _allGroupsExpanded = false;
                BtnToggleExpand.Content = "➕ Expand All";
            }
            else
            {
                VirtualGrid.ExpandAllGroups();
                _allGroupsExpanded = true;
                BtnToggleExpand.Content = "➖ Collapse All";
            }
        }

        private async void BtnSortPrice_Click(object sender, RoutedEventArgs e)
        {
            await VirtualGrid.SortByColumnAsync(6);
        }

        private async void BtnSortQuantity_Click(object sender, RoutedEventArgs e)
        {
            await VirtualGrid.SortByColumnAsync(5);
        }

        private void BtnClearGrid_Click(object sender, RoutedEventArgs e)
        {
            VirtualGrid.DataSource = null;
            TxtCapacity.Text = "0 Rows";
            GridSearch.SetMatchCount(0, 0);
            GridPager.UpdateTotalRecords(0);
        }

        private void BtnToggleSim_Click(object sender, RoutedEventArgs e)
        {
            _isSimulating = !_isSimulating;
            BtnToggleSim.Content = _isSimulating ? "⏸ Pause Simulation" : "▶ Resume Simulation";
        }

        private void BtnTogglePinning_Click(object sender, RoutedEventArgs e)
        {
            if (VirtualGrid.Columns.Count > 3)
            {
                bool newState = !VirtualGrid.Columns[2].IsPinned;
                VirtualGrid.Columns[2].IsPinned = newState;
                VirtualGrid.Columns[3].IsPinned = newState;
                BtnTogglePinning.Content = newState ? "📌 Unpin Columns" : "📌 Pin Columns";
                VirtualGrid.InvalidateVisual();
            }
        }

        private void BtnToggleFooter_Click(object sender, RoutedEventArgs e)
        {
            VirtualGrid.ShowFooter = !VirtualGrid.ShowFooter;
            BtnToggleFooter.Content = VirtualGrid.ShowFooter ? "∑ Hide Footer" : "∑ Show Footer";
        }

        private void BtnLoadGenericList_Click(object sender, RoutedEventArgs e)
        {
            var sw = Stopwatch.StartNew();
            var list = new System.Collections.Generic.List<DemoProduct>(5000);
            for (int i = 1; i <= 5000; i++)
            {
                list.Add(new DemoProduct
                {
                    Id = i,
                    Code = $"PRD-{i:00000}",
                    Name = $"Industrial Sensor Model #{i}",
                    Quantity = 50 + (i % 200),
                    Price = 120000 + (i * 150),
                    Category = (i % 2 == 0) ? "Optics" : "Electronics",
                    InStock = (i % 5 != 0)
                });
            }

            VirtualGrid.SetDataSource(list, autoGenerateColumns: true);
            if (VirtualGrid.Columns.Count >= 5)
            {
                VirtualGrid.Columns[0].IsPinned = true;
                VirtualGrid.Columns[1].IsPinned = true;
                VirtualGrid.Columns[3].Summary = SummaryType.Sum;
                VirtualGrid.Columns[3].SummaryFormat = "{0:N0}";
                VirtualGrid.Columns[4].Summary = SummaryType.Average;
                VirtualGrid.Columns[4].SummaryFormat = "Avg: {0:N0}";
            }
            VirtualGrid.ShowFooter = true;

            _inventorySource = null;
            sw.Stop();

            TxtCapacity.Text = $"{list.Count:N0} Objects (ListSource)";
            GridSearch.SetMatchCount(list.Count, list.Count);
            GridPager.UpdateTotalRecords(list.Count);
            TxtLatency.Text = $"{sw.ElapsedMilliseconds} ms (Generic List Adapter)";
        }

        private void BtnAbout_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(
                "ZeroUI ⚡ High-Performance WPF Desktop Suite\n\n" +
                "• Powered by ZeroUI.Core engine (VirtualViewport2D, RowIndexMap, PrefixSumArray).\n" +
                "• Single-Visual Direct DrawingContext rendering (0 Visual Tree overhead).\n" +
                "• In-Place Editing: Flyweight floating editor overlay with Tab/Enter commit.\n" +
                "• Fixed / Pinned Columns: Freeze columns to the left with elevation shadow.\n" +
                "• Multi-Row Selection: Multi-row select & Ctrl+C clipboard TSV copy.\n" +
                "• Summary Footer: Real-time footer aggregation (Sum, Count, Avg, Min, Max).\n" +
                "• Universal Generic Adapter: ListSource<T> for IList<T>.\n" +
                "• 100% Zero-Allocation hotpaths on scroll and render.\n" +
                "• Supports both .NET Framework 4.6.2 and .NET 8.0-windows.\n\n" +
                "Developed with Deepmind Advanced Agentic Engineering.",
                "ZeroUI Architecture Overview", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private async void BtnTour_Click(object sender, RoutedEventArgs e)
        {
            var tour = new ZTour(this);
            tour.AddStep(new ZTourStep
            {
                Title = "Welcome to ZeroUI!",
                Description = "Enterprise high-performance, zero-allocation desktop UI suite engineered for large-scale mission-critical applications.",
                Placement = ZTourPlacement.Center,
                Target = null
            });

            tour.AddStep(new ZTourStep
            {
                Title = "Theme & Skin Selector",
                Description = "Instantly switch visual themes (Dark, Light, Cyberpunk, High-Contrast) in real time with zero layout flicker or UI reloads.",
                Placement = ZTourPlacement.Bottom,
                Target = ComboSkinSelector
            });

            tour.AddStep(new ZTourStep
            {
                Title = "Cluster Navigation Rail",
                Description = "Seamlessly browse 7 enterprise clusters: Virtual DataGrid, Industrial SCADA, Real-time Charts, In-Memory Reporting, and Optimization Tools.",
                Placement = ZTourPlacement.Right,
                Target = MainNavRail
            });

            tour.AddStep(new ZTourStep
            {
                Title = "Diagnostics HUD",
                Description = "Toggle real-time telemetry overlay to monitor render FPS, drawing throughput, and memory consumption directly on the canvas.",
                Placement = ZTourPlacement.Bottom,
                Target = BtnToggleHUD
            });

            tour.AddStep(new ZTourStep
            {
                Title = "Drawers & Overlays",
                Description = "Explore slide-out drawers, contextual popovers, and interactive guided walkthroughs powered by the ZTour component.",
                Placement = ZTourPlacement.Bottom,
                Target = BtnDetailDrawer
            });

            await tour.StartAsync();
        }

        private bool _isBanded = false;

        private void BtnBandedHeaders_Click(object sender, RoutedEventArgs e)
        {
            _isBanded = !_isBanded;
            VirtualGrid.Bands.Clear();

            if (_isBanded && VirtualGrid.Columns.Count >= 7)
            {
                // Band 1: Master Identification (cols 0, 1)
                var bandMaster = new GridBand("📦 Product Master & Identification");
                bandMaster.AddColumn(VirtualGrid.Columns[0]);
                bandMaster.AddColumn(VirtualGrid.Columns[1]);

                // Band 2: Commercial & Inventory (cols 2, 3, 4, 5)
                var bandCommercial = new GridBand("💰 Commercial & Inventory Metrics");
                bandCommercial.AddColumn(VirtualGrid.Columns[2]);
                bandCommercial.AddColumn(VirtualGrid.Columns[3]);
                bandCommercial.AddColumn(VirtualGrid.Columns[4]);
                bandCommercial.AddColumn(VirtualGrid.Columns[5]);

                // Band 3: Categorization & Status (cols 6..)
                var bandCategory = new GridBand("🏷️ Categorization");
                for (int i = 6; i < VirtualGrid.Columns.Count; i++)
                {
                    bandCategory.AddColumn(VirtualGrid.Columns[i]);
                }

                VirtualGrid.Bands.Add(bandMaster);
                VirtualGrid.Bands.Add(bandCommercial);
                VirtualGrid.Bands.Add(bandCategory);

                if (VirtualGrid.Columns.Count > 6)
                {
                    VirtualGrid.Columns[6].AllowCellMerge = true;
                }

                BtnBandedHeaders.Content = "🏛️ Multi-Tier Bands: ON";
            }
            else
            {
                if (VirtualGrid.Columns.Count > 6)
                {
                    VirtualGrid.Columns[6].AllowCellMerge = false;
                }
                BtnBandedHeaders.Content = "🏛️ Multi-Tier Bands";
            }

            VirtualGrid.InvalidateVisual();
        }

        private void BtnBlockSelection_Click(object sender, RoutedEventArgs e)
        {
            if (VirtualGrid.SelectionMode == ZeroGridSelectionMode.Block)
            {
                VirtualGrid.SelectionMode = ZeroGridSelectionMode.SingleRow;
                BtnBlockSelection.Content = "📐 Block Marquee";
            }
            else
            {
                VirtualGrid.SelectionMode = ZeroGridSelectionMode.Block;
                BtnBlockSelection.Content = "📐 Block Marquee: ON";
            }
        }

        private void BtnExpandAllTree_Click(object sender, RoutedEventArgs e)
        {
            DemoTreeList.Model.ExpandAll();
            DemoTreeList.InvalidateVisual();
        }

        private void BtnCollapseAllTree_Click(object sender, RoutedEventArgs e)
        {
            DemoTreeList.Model.CollapseAll();
            DemoTreeList.InvalidateVisual();
        }

    }

    public class RoboticCellConfig
    {
        [Category("1. Identification")]
        [DisplayName("Asset Cell Name")]
        [Description("Descriptive human-readable identifier of the automated machinery or work cell.")]
        public string CellName { get; set; } = "Workstation Cell";

        [Category("1. Identification")]
        [DisplayName("Asset Tag Code")]
        [Description("Global enterprise asset barcode / ERP registration identifier.")]
        public string AssetTag { get; set; } = "AST-001";

        [Category("2. Industrial Network")]
        [DisplayName("Fieldbus IP Address")]
        [Description("IPv4 static endpoint assigned on the machine OT subnet.")]
        public string ControllerIp { get; set; } = "192.168.1.100";

        [Category("2. Industrial Network")]
        [DisplayName("Modbus TCP Port")]
        [Description("Port number for Modbus or OPC-UA fieldbus telemetry ingestion.")]
        public int ModbusPort { get; set; } = 502;

        [Category("3. Process Kinematics")]
        [DisplayName("Target Cycle (sec)")]
        [Description("Expected takt time per finished workpiece assembly in seconds.")]
        public double TargetCycleTimeSec { get; set; } = 15.0;

        [Category("3. Process Kinematics")]
        [DisplayName("Max Rated Payload (kg)")]
        [Description("Maximum allowable mechanical lifting payload on robot end effector.")]
        public double MaxPayloadKg { get; set; } = 500.0;

        [Category("3. Process Kinematics")]
        [DisplayName("Operational Mode")]
        [Description("Current supervisory state machine operation mode.")]
        public string OperatingMode { get; set; } = "Automatic";

        [Category("4. Safety & Interlocks")]
        [DisplayName("Optoelectronic Light Curtain")]
        [Description("Active optical safety curtain barrier protecting human operator envelope.")]
        public bool IsSafetyCurtainActive { get; set; } = true;

        [Category("4. Safety & Interlocks")]
        [DisplayName("Auto Restart on Clear")]
        [Description("Automatically resume production cycle after safety zone breach reset.")]
        public bool AutoRestartOnClear { get; set; } = false;

        [Category("4. Safety & Interlocks")]
        [DisplayName("Emergency Stop Latched")]
        [Description("Hardware SIL-3 E-Stop circuit trip indicator.")]
        public bool EmergencyStopTripped { get; set; } = false;
    }

    public class DemoProduct
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public double Price { get; set; }
        public double Total => Quantity * Price;
        public string Category { get; set; } = string.Empty;
        public bool InStock { get; set; }
    }
}
