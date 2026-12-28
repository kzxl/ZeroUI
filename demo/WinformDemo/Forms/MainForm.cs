using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

using ZeroUI.Core.Analytics;
using ZeroUI.Core.Common;
using ZeroUI.Core.Data;
using ZeroUI.Core.Editors;
using ZeroUI.Core.Icons;
using ZeroUI.Core.Input.Date;
using ZeroUI.Core.Rendering;
using ZeroUI.Core.Runtime;
using ZeroUI.Core.Scada;
using ZeroUI.Core.Theme;
using ZeroUI.Demo.Data;
using ZeroUI.Samples.WinformDemo.Diagnostics;
using ZeroUI.WinForms.Base;
using ZeroUI.WinForms.Charts;
using ZeroUI.WinForms.Charts.Model;
using ZeroUI.WinForms.DataGrid;
using ZeroUI.WinForms.Editors;
using ZeroUI.WinForms.Feedback;
using ZeroUI.WinForms.Containers;
using ZeroUI.WinForms.Data;
using ZeroUI.Core.Barcode;
using ZeroUI.Core.Pivot;
using ZeroUI.WinForms.PivotGrid;
using ZeroUI.WinForms.Industrial;
using ZeroUI.WinForms.Layout;
using ZeroUI.WinForms.Media;
using ZeroUI.WinForms.Navigation;
using ZeroUI.WinForms.Overlays;
using ZeroUI.WinForms.Reporting;
using ZeroUI.WinForms.Theme;
using ZeroUI.WinForms.Workflow;
using ZeroCard = ZeroUI.WinForms.Containers.ZCard;
using ZeroGridCard = ZeroUI.WinForms.Containers.ZGridCard;
using ZeroDescriptions = ZeroUI.WinForms.Containers.ZDescriptions;
using ZeroDescriptionItem = ZeroUI.WinForms.Containers.DescriptionItem;
using ZeroTabControl = ZeroUI.WinForms.Navigation.TabControlEx;
using ZeroTabPage = ZeroUI.WinForms.Navigation.TabPageEx;
using ZeroToolbar = ZeroUI.WinForms.Navigation.ZToolBar;
using ZeroSteps = ZeroUI.WinForms.Workflow.ZStepsControl;
using ZeroStepItem = ZeroUI.WinForms.Workflow.StepsControlItem;
using ZeroStepStatus = ZeroUI.WinForms.Workflow.StepsControlStatus;
using ZeroStepGlyph = ZeroUI.WinForms.Workflow.StepsControlGlyph;
using ZeroListView = ZeroUI.WinForms.Data.ZListView;
using TreeNode = ZeroUI.WinForms.Data.ZTreeNode;
using BarcodeBox = ZeroUI.WinForms.Editors.ZBarcodeBox;
using TabPageEx = ZeroUI.WinForms.Navigation.TabPageEx;
using System.Drawing.Printing;
using ZeroUI.WinForms.Warehouse;
using ZeroUI.WinForms.Warehouse.Models;
using ZeroUI.WinForms.Validation;
using ZeroUI.Core.Validation;
using ZeroUI.Core.Communication;
using ZeroUI.Core.Historian;
using ZeroUI.Core.Scene;
using ZeroUI.Core.Network;
using ZeroUI.WinForms.Network;
using ZeroUI.WinForms.Docking;
using ZeroUI.Core.Range;
using ZeroUI.Core.Pdf;
using ZeroUI.Core.Spreadsheet;
using ZeroUI.Core.Scada.Safety;
using ZeroUI.Core.Notification;

namespace ZeroUI.Samples.WinformDemo.Forms


{
    public sealed partial class MainForm : BaseForm
    {
        private readonly PerformanceMonitor _perfMonitor = new PerformanceMonitor();
        private readonly System.Windows.Forms.Timer _hudTimer = new System.Windows.Forms.Timer();
        private readonly System.Windows.Forms.Timer _autoScrollTimer = new System.Windows.Forms.Timer();

        private InventoryItem[] _dataset = Array.Empty<InventoryItem>();
        private InventorySource? _zeroSource;

        // UI Controls
        private Panel _topPanel = null!;
        private Panel _hudPanel = null!;

        // Vertical Master Navigation & Modular Feature Clusters
        private TabControlEx _mainNav = null!;
        private TabPageEx _clusterBenchmark = null!;
        private TabPageEx _clusterIndustrial = null!;
        private TabPageEx _clusterMes = null!;
        private TabPageEx _clusterWarehouse = null!;
        private TabPageEx _clusterScada = null!;
        private TabPageEx _clusterAnalytics = null!;
        private TabPageEx _clusterComponents = null!;
        private TabPageEx _clusterScadaSynoptic = null!;
        private TabPageEx _clusterNetwork = null!;
        private TabPageEx _tabScadaClosedLoop = null!;
        private TabPageEx _tabScadaPid = null!;
        private TabPageEx _tabScadaAlarms = null!;
        private TabPageEx _tabScadaTags = null!;
        private TabPageEx _tabScadaOverview = null!;
        private TabPageEx _tabIndustrialRuntime = null!;
        private TabPageEx _tabScadaSafety = null!;
        private TabPageEx _tabSecuritySuite = null!;
        private TabPageEx _clusterAiOcr = null!;
        private TabPageEx _clusterStandardized = null!;

        // Sub-tabs
        private TabControlEx _subTabsBenchmark = null!;
        private TabPageEx _tabZero = null!;
        private TabPageEx _tabDgv = null!;

        private TabControlEx _subTabsWarehouse = null!;
        private TabPageEx _tabWhBarcode = null!;
        private TabPageEx _tabWhLot = null!;
        private TabPageEx _tabWhRacks = null!;

        private TabPageEx _tabControls = null!;
        private TabPageEx _tabMes = null!;
        private TabPageEx _tabProcessCards = null!;
        private TabPageEx _tabScada = null!;
        private TabPageEx _tabWms = null!;
        private TabPageEx _tabAdvanced = null!;
        private TabPageEx _tabCommercial = null!;
        private TabPageEx _tabOfficeDocs = null!;
        private TabPageEx _tabCharts = null!;
        private TabPageEx _tabLayout = null!;
        private TabPageEx _tabMasterDetail = null!;
        private TabPageEx _tabPivot = null!;
        private TabPageEx _tabDesignRAD = null!;

        private ZGrid _zeroGrid = null!;
        private DataGridView _dgv = null!;

        private ZGridSearchBar _searchBar = null!;
        private ZGridPagination _pagination = null!;
        private ZToolBar _mainToolbar = null!;
        private ToolbarButton _btnThemeToggle = null!;
        private ToolbarDropdown _btnSkinsDropdown = null!;
        private ZDrawer _drawer = null!;
        private ZDescriptions _descDrawer = null!;
        private ZStepsControl _mesSteps = null!;

        private ZListView _showcaseLog = null!;
        private System.Windows.Forms.Timer? _logGenTimer;
        private System.Windows.Forms.Timer? _scadaSimTimer;
        private System.Windows.Forms.Timer? _closedLoopTimer;
        private System.Windows.Forms.Timer? _industrialRuntimeTimer;
        private string? _savedGridLayout;

        // Enterprise-Standard Showcase Subsystems
        private ShowcaseFeatureExplorer _featureExplorer = null!;
        private ShowcaseOptionsPanel _optionsPanel = null!;
        private Panel _bottomDescriptionBar = null!;
        private Label _lblFeatureTitle = null!;
        private Label _lblFeatureDescription = null!;
        private string _activeFeatureCode = "";
        private TabControlEx _subTabsComponents = null!;
        private TabControlEx _subTabsScada = null!;
        private TabControlEx _subTabsMes = null!;
        private TabControlEx _subTabsNetwork = null!;

        // Top Action Controls
        private Label _lblTitle = null!;
        private Button _btn100k = null!;
        private Button _btn500k = null!;
        private Button _btn1M = null!;
        private Button _btn10M = null!;

        // HUD Labels
        private Label _lblStatus = null!;
        private Label _lblFps = null!;
        private Label _lblLatency = null!;
        private Label _lblRam = null!;
        private Label _lblGc = null!;
        private Button _btnAutoScroll = null!;

        // Stress Test State
        private bool _isStressTesting = false;
        private int _stressTestElapsedTicks = 0;
        private int _stressTestDirection = 1;
        private int _baselineGen0 = 0;
        private Stopwatch _scrollStopwatch = new Stopwatch();
        private int _scrollFrames = 0;

        public MainForm()
        {
            // Initialize central UI thread marshaler & animation sync context
            var syncContext = WindowsFormsSynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
            SynchronizationContext.SetSynchronizationContext(syncContext);
            UiDispatcher.Initialize(syncContext);
            ZeroAnimationClock.SetSynchronizationContext(syncContext);

            InitializeComponents();

            // Register Windows OS Action Center notification bridge
            WindowsNotificationBridge.RegisterMainForm(this);

            // Synchronize application shell with central ZeroSkinManager
            ZeroSkinManager.SkinChanged += skin =>
            {
                if (IsHandleCreated && InvokeRequired)
                {
                    BeginInvoke(new Action(() => ApplyGlobalThemeToForm(skin)));
                }
                else
                {
                    ApplyGlobalThemeToForm(skin);
                }
            };

            ApplyGlobalThemeToForm(ZeroSkinManager.CurrentSkin);

            _hudTimer.Interval = 200;
            _hudTimer.Tick += (s, e) => UpdateHud();
            _hudTimer.Start();

            _autoScrollTimer.Interval = 16; // ~60 Hz tick
            _autoScrollTimer.Tick += AutoScrollTick;

            // Defer initial dataset generation until user explicitly navigates to DataGrid
            // Shown += (s, e) => LoadDataset(100_000);
        }


        private void InitializeComponents()
        {
            Text = "⚡ ZeroUI Demo Center — Enterprise & Industrial Controls Showcase";
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96F, 96F);
            Size = new Size(1280, 800);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            BackColor = Color.FromArgb(245, 246, 250);

            // 1. Top Enterprise Showcase Banner
            _topPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 56,
                BackColor = Color.FromArgb(24, 26, 40),
                Padding = new Padding(14, 8, 14, 8)
            };

            var brandBadge = new Label
            {
                Text = "⚡ ZERO UI",
                BackColor = Color.FromArgb(18, 86, 209),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                AutoSize = false,
                Size = new Size(88, 26),
                TextAlign = ContentAlignment.MiddleCenter,
                Location = new Point(14, 15)
            };
            _topPanel.Controls.Add(brandBadge);

            _lblTitle = new Label
            {
                Text = "DEMO CENTER — ENTERPRISE SUITE & SCADA",
                ForeColor = ZeroTheme.Colors.TextPrimary,
                Font = new Font("Segoe UI", 11.5f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(108, 10)
            };
            _topPanel.Controls.Add(_lblTitle);

            var lblSubtitle = new Label
            {
                Text = "High-Performance Virtual Grid, Industrial Process Mimics, & Enterprise Components",
                ForeColor = Color.FromArgb(150, 160, 180),
                Font = new Font("Segoe UI", 8.25f, FontStyle.Regular),
                AutoSize = true,
                Location = new Point(110, 32)
            };
            _topPanel.Controls.Add(lblSubtitle);

            int btnX = 540;
            _btn100k = CreateActionButton("100K", btnX, () => LoadDataset(100_000));
            _btn100k.Size = new Size(68, 30);
            btnX += 74;
            _btn500k = CreateActionButton("500K", btnX, () => LoadDataset(500_000));
            _btn500k.Size = new Size(68, 30);
            btnX += 74;
            _btn1M = CreateActionButton("1M", btnX, () => LoadDataset(1_000_000));
            _btn1M.Size = new Size(68, 30);
            btnX += 74;
            _btn10M = CreateActionButton("🔥 10M", btnX, () => LoadDataset(10_000_000));
            _btn10M.Size = new Size(76, 30);
            _btn10M.BackColor = ZeroTheme.Colors.Danger;
            _btn10M.ForeColor = Color.White;
            btnX += 82;

            _btnAutoScroll = new Button
            {
                Text = "🚀 Stress Test",
                Location = new Point(btnX, 13),
                Size = new Size(130, 30),
                BackColor = ZeroTheme.Colors.Primary,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            _btnAutoScroll.FlatAppearance.BorderSize = 0;
            _btnAutoScroll.Click += (s, e) => ToggleStressTest();
            _topPanel.Controls.Add(_btnAutoScroll);

            btnX += 138;
            var btnTourGuide = new Button
            {
                Text = "🧭 Tour Guide",
                Location = new Point(btnX, 13),
                Size = new Size(115, 30),
                BackColor = Color.FromArgb(16, 185, 129),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnTourGuide.FlatAppearance.BorderSize = 0;
            btnTourGuide.Click += (s, e) => StartWinFormsTour();
            _topPanel.Controls.Add(btnTourGuide);

            _topPanel.Controls.Add(_btn100k);
            _topPanel.Controls.Add(_btn500k);
            _topPanel.Controls.Add(_btn1M);
            _topPanel.Controls.Add(_btn10M);

            // 2. Metric HUD Sub-Panel (Integrated into Bottom Description Bar)
            _hudPanel = new Panel
            {
                Dock = DockStyle.Right,
                Width = 500,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 4, 8, 4)
            };

            _lblStatus = CreateMetricLabel("Data: Ready", 10);
            _lblFps = CreateMetricLabel("FPS: --", 120);
            _lblLatency = CreateMetricLabel("Latency: -- ms", 200);
            _lblRam = CreateMetricLabel("RAM: -- MB", 310);
            _lblGc = CreateMetricLabel("GC Gen0: --", 405);

            _hudPanel.Controls.Add(_lblStatus);
            _hudPanel.Controls.Add(_lblFps);
            _hudPanel.Controls.Add(_lblLatency);
            _hudPanel.Controls.Add(_lblRam);
            _hudPanel.Controls.Add(_lblGc);

            // 2.1. Bottom Feature Description & Telemetry Bar
            _bottomDescriptionBar = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 56,
                BackColor = Color.FromArgb(24, 26, 40),
                Padding = new Padding(14, 6, 14, 6)
            };

            var descTextContainer = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent
            };

            _lblFeatureTitle = new Label
            {
                Dock = DockStyle.Top,
                Height = 22,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = Color.White,
                Text = "⚡ Virtual Grid (10M Rows)"
            };

            _lblFeatureDescription = new Label
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Regular),
                ForeColor = Color.FromArgb(170, 180, 195),
                Text = "ZeroUI ZGrid achieves zero-allocation high-frequency scrolling over 10,000,000 records."
            };

            descTextContainer.Controls.Add(_lblFeatureDescription);
            descTextContainer.Controls.Add(_lblFeatureTitle);

            _bottomDescriptionBar.Controls.Add(descTextContainer);
            _bottomDescriptionBar.Controls.Add(_hudPanel);

            // 2.5. ZeroToolbar (Modern Enterprise Action Bar)
            _mainToolbar = new ZToolBar
            {
                Dock = DockStyle.Top,
                Height = 42,
                BackColor = Color.White
            };

            _mainToolbar.AddButton("Previous", "◀", (s, e) => _featureExplorer?.SelectPrevious());
            _mainToolbar.AddButton("Next", "▶", (s, e) => _featureExplorer?.SelectNext());
            _mainToolbar.AddSeparator();

            _mainToolbar.AddButton("View C# Code", "</>", (s, e) =>
            {
                var dlg = new ShowcaseCodeDialog(_lblFeatureTitle?.Text ?? "Feature", _activeFeatureCode);
                dlg.ShowDialog(this);
            });

            _mainToolbar.AddButton("Options", "⚙️", (s, e) =>
            {
                if (_optionsPanel != null)
                {
                    _optionsPanel.Visible = !_optionsPanel.Visible;
                }
            });
            _mainToolbar.AddSeparator();

            var btnNew = _mainToolbar.AddButton("New Order", "➕", (s, e) =>
            {
                var formPanel = new Panel { Dock = DockStyle.Fill };
                var desc = new ZDescriptions { Dock = DockStyle.Fill, Columns = 1, RowHeight = 32 };
                desc.Add("Order Code", "ORD-2026-9081");
                desc.Add("Target Product", "B1030 MAX (Rev 2.0)");
                desc.Add("Quantity", "10,000 units");
                desc.Add("Due Date", DateTime.Today.AddDays(7).ToString("yyyy-MM-dd"));
                formPanel.Controls.Add(desc);

                ZModalDialog.Show(this, "Create Production Order", formPanel, onOk: () =>
                {
                    ZToastNotification.Success(this, "Work Order ORD-2026-9081 created successfully!");
                });
            });
            btnNew.IsPrimary = true;

            _mainToolbar.AddButton("Detail Drawer", "📋", (s, e) =>
            {
                UpdateDrawerFromSelection();
                _drawer.Toggle();
            });

            _mainToolbar.AddButton("Export CSV", "📊", (s, e) => _searchBar.TriggerExport());
            _mainToolbar.AddButton("Refresh", "🔄", (s, e) =>
            {
                LoadDataset(100_000);
                ZToastNotification.Info(this, "Dataset refreshed successfully.");
            });

            _mainToolbar.AddSeparator();

            _mainToolbar.AddDropdown("Views", "👁", (s, e) =>
            {
                ZToastNotification.Info(this, "Views: Standard Grid, Pivot Analysis, Production Line View");
            });

            _mainToolbar.AddDropdown("Tools", "🛠", (s, e) =>
            {
                ZToastNotification.Info(this, "Diagnostic Tools: GC Zero-Alloc Profiler, Memory DC Monitor");
            });

            var btnAlerts = _mainToolbar.AddButton("Alerts", "🔔", (s, e) =>
            {
                ZToastNotification.Warning(this, "Active Alert: SMT Feeder BOA472 low stock warning.");
            });
            btnAlerts.BadgeCount = 3;

            _mainToolbar.AddSeparator();

            _mainToolbar.AddDropdown("Grid Options", "⚙", (s, e) =>
            {
                var menu = new ZContextMenu();
                menu.AddSearch("Filter grid options...", text =>
                {
                    if (!string.IsNullOrEmpty(text))
                    {
                        _lblStatus.Text = $"Filter option: {text}";
                    }
                });
                menu.AddSeparator();
                menu.AddToggle("Checkbox Column", _zeroGrid.ShowCheckBoxSelectorColumn, val =>
                {
                    _zeroGrid.ShowCheckBoxSelectorColumn = val;
                    _lblStatus.Text = $"Selection Checkbox: {(val ? "Visible" : "Hidden")}";
                }, subtitle: "Enable multi-row checkbox selection");
                menu.AddToggle("Auto Filter Row", _zeroGrid.ShowAutoFilterRow, val =>
                {
                    _zeroGrid.ShowAutoFilterRow = val;
                    _lblStatus.Text = $"Auto Filter Row: {(val ? "Enabled" : "Disabled")}";
                }, subtitle: "Header row instant column filtering");
                menu.AddSlider("Row Height", 24, 60, _zeroGrid.RowHeight, val =>
                {
                    _zeroGrid.RowHeight = val;
                    _lblStatus.Text = $"Grid Row Height: {val}px";
                }, unit: "px");
                menu.AddSeparator();
                menu.AddAction("Best Fit Columns", () =>
                {
                    _zeroGrid.BestFitColumns();
                    ZToastNotification.Info(this, "Auto-sized all columns to fit content (Best Fit).");
                }, IconKey.AutoLayout);
                menu.AddAction("Save Column Layout (JSON)", () =>
                {
                    _savedGridLayout = _zeroGrid.SaveLayoutToJson();
                    ZToastNotification.Success(this, "Saved column layout to JSON.");
                }, IconKey.Save);
                menu.AddAction("Restore Column Layout (JSON)", () =>
                {
                    if (!string.IsNullOrEmpty(_savedGridLayout))
                    {
                        _zeroGrid.RestoreLayoutFromJson(_savedGridLayout);
                        ZToastNotification.Success(this, "Restored column layout from JSON.");
                    }
                    else
                    {
                        ZToastNotification.Warning(this, "No saved layout found. Save layout first.");
                    }
                }, IconKey.Refresh);

                Point pos;
                if (s is ToolbarItem tbItem && tbItem.Bounds.Width > 0)
                {
                    pos = _mainToolbar.PointToScreen(new Point(tbItem.Bounds.Left, tbItem.Bounds.Bottom));
                }
                else
                {
                    pos = _mainToolbar.PointToScreen(new Point(Math.Max(100, _mainToolbar.Width / 3), _mainToolbar.Height));
                }
                menu.Show(pos);
            });

            _mainToolbar.AddSpacer(); // Elastic right spacer

            _btnSkinsDropdown = _mainToolbar.AddDropdown($"🎨 {ZeroSkinManager.CurrentSkin.DisplayName}", null, (s, e) =>
            {
                ShowSkinGalleryMenu();
            });

            _btnThemeToggle = _mainToolbar.AddButton(ZeroTheme.IsDark ? "☀️ Light Mode" : "🌙 Dark Mode", null, (s, e) =>
            {
                ZeroTheme.ToggleTheme();
            });

            _mainToolbar.AddButton("Corners: Rounded", "📐", (s, e) =>
            {
                var btn = s as ToolbarButton;
                ZeroUIConfig.ToggleRoundedCornersAnimated(this, () =>
                {
                    if (btn != null)
                    {
                        btn.Text = ZeroUIConfig.RoundedCorners ? "Corners: Rounded" : "Corners: Sharp";
                    }
                    ZToastNotification.Info(this, $"Global corner style changed: {(ZeroUIConfig.RoundedCorners ? "Rounded (6px)" : "Sharp (0px)")}");
                });
            });

            _mainToolbar.AddButton("Fullscreen", "⛶", (s, e) =>
            {
                WindowState = (WindowState == FormWindowState.Maximized) ? FormWindowState.Normal : FormWindowState.Maximized;
            });

            _mainToolbar.AddButton("Settings", "⚙️", (s, e) =>
            {
                OpenGlobalSettingsDialog();
            });

            _mainToolbar.AddButton("Help", "❓", (s, e) =>
            {
                ZToastNotification.Info(this, "Repository: https://github.com/kzxl/ZeroUI");
            });

            // 3. Setup Side Drawer
            _drawer = new ZDrawer
            {
                Title = "Material & Lot Specification",
                Subtitle = "Deep inspection for selected inventory entity",
                DrawerWidth = 420
            };
            _descDrawer = new ZDescriptions { Dock = DockStyle.Fill, Columns = 1, RowHeight = 32 };
            _descDrawer.Add("Part Number", "BOA437-SMT-V2");
            _descDrawer.Add("Category", "Microcontroller / Active");
            _descDrawer.Add("Standard Cost", "$14.20");
            _descDrawer.Add("Lead Time", "3 Days");
            _descDrawer.Add("Safety Stock", "500 Units");
            _descDrawer.Add("Supplier", "Foxconn Precision Co.");
            _descDrawer.Add("Inspection Status", "Passed OQC", Color.FromArgb(16, 185, 129));
            _drawer.ContentPanel.Controls.Add(_descDrawer);

            // 4. Vertical Master Navigation (Modular Feature Clusters)
            _mainNav = new TabControlEx
            {
                Dock = DockStyle.Fill,
                Orientation = TabOrientation.Vertical,
                TabWidth = 260,
                TabHeight = 46,
                TabStyle = TabStyle.Underline,
                ShowHeader = false
            };

            // Cluster 1: Core Benchmarks
            _clusterBenchmark = new TabPageEx("Core Benchmarks", "⚡");
            _subTabsBenchmark = new TabControlEx
            {
                Dock = DockStyle.Fill,
                Orientation = TabOrientation.Horizontal,
                TabHeight = 36,
                TabStyle = TabStyle.Pill
            };
            _tabZero = new TabPageEx("ZeroGrid (1M Rows)", "⚡");
            _tabDgv = new TabPageEx("Standard DataGridView (Virtual)", "🐢");
            _subTabsBenchmark.AddTab(_tabZero);
            _subTabsBenchmark.AddTab(_tabDgv);
            _clusterBenchmark.Controls.Add(_subTabsBenchmark);

            // Cluster 2: MES Production (Lazy)
            _clusterMes = new TabPageEx("MES & Smart Factory", "🏭", page => InitializeMesCluster(page)) { BadgeCount = 3 };

            // Cluster 3: Warehouse & Logistics Suite (Lazy)
            _clusterWarehouse = new TabPageEx("Warehouse & Logistics", "📦", page => InitializeWarehouseCluster(page)) { BadgeCount = 4 };

            // Cluster 4: SCADA & Telemetry (Lazy)
            _clusterScada = new TabPageEx("SCADA & Telemetry", "🔬", _ => InitializeScadaHub());
            _tabScada = _clusterScada;

            // Cluster 5: Analytics & Charts (Lazy)
            _clusterAnalytics = new TabPageEx("Analytics & Charts", "📊", _ => InitializeChartsDashboard());
            _tabCharts = _clusterAnalytics;

            // Cluster 6: UI Component Catalog (Lazy)
            _clusterComponents = new TabPageEx("UI Component Catalog", "🎨", page => InitializeComponentsCluster(page));

            // Cluster 7: SCADA Process & P&ID Synoptic (Phased Real-Time Automation - Lazy)
            _clusterScadaSynoptic = new TabPageEx("SCADA Process & P&ID", "🏭", page => InitializeScadaSynopticCluster(page));

            // Cluster 8: Network & IT/OT Infrastructure (Phase 12 Suite - Lazy)
            _clusterNetwork = new TabPageEx("Network & Infrastructure", "🌐", page => InitializeNetworkInfrastructure(page)) { BadgeCount = 6 };

            // Cluster 9: Industrial Domain Verticals (Phases 13, 15, 16, 17 - Lazy)
            _clusterIndustrial = new TabPageEx("Industrial Verticals", "🏭", page => InitializeIndustrialVerticals(page)) { BadgeCount = 7 };

            // Cluster 10: AI Assistant & Computer Vision Studio (Phase 8 Suite - Lazy)
            _clusterAiOcr = new TabPageEx("AI & Vision Studio", "🤖", page => InitializeAiOcrCluster(page)) { BadgeCount = 2 };

            // Cluster 11: Standardized Suite (Wave 6-8 Parity Showcase - Lazy)
            _clusterStandardized = new TabPageEx("Standardized Suite (W6-8)", "🚀", page => InitializeStandardizedSuite(page)) { BadgeCount = 5 };

            // Build benchmark views (active suite at startup)
            InitializeZeroGrid();
            InitializeDataGridView();

            _tabZero.Controls.Add(_zeroGrid);
            _tabZero.Controls.Add(_pagination);
            _tabZero.Controls.Add(_searchBar);
            _tabDgv.Controls.Add(_dgv);

            // Add all clusters to master vertical navigation
            _mainNav.AddTab(_clusterStandardized);
            _mainNav.AddTab(_clusterBenchmark);
            _mainNav.AddTab(_clusterIndustrial);
            _mainNav.AddTab(_clusterScadaSynoptic);
            _mainNav.AddTab(_clusterNetwork);
            _mainNav.AddTab(_clusterMes);
            _mainNav.AddTab(_clusterWarehouse);
            _mainNav.AddTab(_clusterAnalytics);
            _mainNav.AddTab(_clusterComponents);
            _mainNav.AddTab(_clusterAiOcr);

            // Start autonomous background PLC driver
            SimulatedPlcDriver.Start();

            _subTabsBenchmark.SelectedIndexChanged += (s, e) =>
            {
                _scrollFrames = 0;
                _scrollStopwatch.Restart();
                if (_subTabsBenchmark.SelectedTab == _tabZero && _dataset.Length == 0)
                {
                    LoadDataset(100_000);
                }
                else if (_subTabsBenchmark.SelectedTab == _tabDgv && _dgv.RowCount != _dataset.Length && _dataset.Length > 0)
                {
                    try
                    {
                        _dgv.SuspendLayout();
                        _dgv.Rows.Clear();
                        _dgv.RowCount = _dataset.Length;
                        _dgv.ResumeLayout();
                    }
                    catch { }
                }
            };

            // Setup Enterprise Feature Explorer & Options Panel
            _featureExplorer = new ShowcaseFeatureExplorer
            {
                Dock = DockStyle.Left,
                Width = 340
            };
            _featureExplorer.FeatureSelected += OnFeatureSelected;

            _optionsPanel = new ShowcaseOptionsPanel
            {
                Dock = DockStyle.Right,
                Width = 270
            };
            _optionsPanel.DatasetLoadRequested += count => LoadDataset(count);
            _optionsPanel.StressTestToggled += () => ToggleStressTest();
            _optionsPanel.ExportCsvRequested += () => _searchBar.TriggerExport();
            _optionsPanel.FindPanelToggled += val => { if (_searchBar != null) _searchBar.Visible = val; };
            _optionsPanel.BindGrid(_zeroGrid);

            // Assembly Form Layout
            Controls.Add(_drawer);
            Controls.Add(_mainNav);
            Controls.Add(_optionsPanel);
            Controls.Add(_featureExplorer);
            Controls.Add(_bottomDescriptionBar);
            Controls.Add(_mainToolbar);
            Controls.Add(_topPanel);

            _featureExplorer.SelectFeature("feat_standardized_suite");
        }

        private void OnFeatureSelected(ShowcaseFeatureItem item)
        {
            if (item == null) return;

            if (_lblFeatureTitle != null) _lblFeatureTitle.Text = $"{item.Icon} {item.Title}";
            if (_lblFeatureDescription != null) _lblFeatureDescription.Text = item.Description;
            _activeFeatureCode = item.CodeSnippet;

            switch (item.Key)
            {
                case "feat_standardized_suite":
                    _mainNav.SelectedTab = _clusterStandardized;
                    _optionsPanel.Visible = false;
                    break;

                // 1. UI COMPONENT CATALOG & EDITORS
                case "feat_components":
                case "feat_editors_core":
                case "feat_commercial_suite":
                case "feat_commercial_query":
                case "feat_commercial_editors":
                case "feat_commercial_wizard":
                case "feat_office_docs":
                case "feat_office_pdf":
                case "feat_office_spreadsheet":
                case "feat_tree_list":
                case "feat_nav_ribbon":
                case "feat_master_detail":
                case "feat_pivot":
                    _mainNav.SelectedTab = _clusterComponents;
                    _optionsPanel.Visible = false;
                    break;

                case "feat_design_rad":
                    _mainNav.SelectedTab = _clusterComponents;
                    _subTabsComponents.SelectedTab = _tabDesignRAD;
                    _optionsPanel.Visible = false;
                    break;

                // 2. DATA & GRIDS
                case "feat_datagrid":
                case "feat_virtual_10m":
                case "feat_autofilter":
                case "feat_grouping_summaries":
                case "feat_banded_headers":
                    _mainNav.SelectedTab = _clusterBenchmark;
                    _subTabsBenchmark.SelectedTab = _tabZero;
                    if (_dataset.Length == 0)
                    {
                        LoadDataset(100_000);
                    }
                    _optionsPanel.Visible = true;
                    _optionsPanel.BindGrid(_zeroGrid);
                    break;

                case "feat_standard_dgv":
                    _mainNav.SelectedTab = _clusterBenchmark;
                    _subTabsBenchmark.SelectedTab = _tabDgv;
                    if (_dataset.Length == 0)
                    {
                        LoadDataset(100_000);
                    }
                    _optionsPanel.Visible = false;
                    break;

                // 3. ANALYTICS & CHARTS
                case "feat_analytics":
                case "feat_analytics_charts":
                case "feat_analytics_spc":
                    _mainNav.SelectedTab = _clusterAnalytics;
                    _optionsPanel.Visible = false;
                    break;

                // 4. MES & OPERATIONS
                case "feat_mes":
                case "feat_mes_dashboard":
                case "feat_workflow_kanban":
                    _mainNav.SelectedTab = _clusterMes;
                    _optionsPanel.Visible = false;
                    break;

                // 5. WAREHOUSE & LOGISTICS
                case "feat_warehouse":
                case "feat_barcode_station":
                case "feat_warehouse_lot":
                case "feat_warehouse_racks":
                    _mainNav.SelectedTab = _clusterWarehouse;
                    _optionsPanel.Visible = false;
                    break;

                // 6. SCADA PROCESS & P&ID
                case "feat_scada":
                case "feat_scada_synoptic":
                case "feat_scada_pid":
                case "feat_scada_alarms":
                case "feat_scada_tags":
                case "feat_scada_gauges":
                case "feat_scada_interlock":
                    _mainNav.SelectedTab = _clusterScadaSynoptic;
                    _optionsPanel.Visible = false;
                    break;

                // 7. NETWORK & INFRASTRUCTURE
                case "feat_network":
                case "feat_net_rack":
                case "feat_net_topology":
                case "feat_net_chassis":
                case "feat_net_ipam":
                case "feat_net_fieldbus":
                    _mainNav.SelectedTab = _clusterNetwork;
                    _optionsPanel.Visible = false;
                    break;

                // 8. INDUSTRIAL DOMAIN VERTICALS
                case "feat_industrial":
                case "feat_workflow_gantt":
                case "feat_vert_energy":
                case "feat_vert_petrochem":
                case "feat_vert_pharma":
                case "feat_vert_water":
                case "feat_vert_bms":
                case "feat_vert_life_sciences":
                case "feat_vert_robotics":
                    _mainNav.SelectedTab = _clusterIndustrial;
                    _optionsPanel.Visible = false;
                    break;

                default:
                    _mainNav.SelectedTab = _clusterComponents;
                    _optionsPanel.Visible = false;
                    break;
            }
        }

        public void SelectTabByIndex(int index)
        {
            if (_mainNav != null && index >= 0 && index < _mainNav.TabPages.Count)
            {
                _mainNav.SelectedIndex = index;
            }
        }

        public void LoadDatasetPublic(int count) => LoadDataset(count);

        public void ToggleThemePublic() => ZeroTheme.ToggleTheme();

        public void ScrollGridToRowPublic(int rowIndex)
        {
            try
            {
                if (_zeroGrid != null && rowIndex >= 0)
                {
                    _zeroGrid.ScrollToRow(rowIndex);
                }
            }
            catch { }
        }

        public void SelectSubTabByIndex(int masterIndex, int subIndex)
        {
            SelectTabByIndex(masterIndex);
            if (_mainNav != null && masterIndex >= 0 && masterIndex < _mainNav.TabPages.Count)
            {
                var page = _mainNav.TabPages[masterIndex];
                SetChildTab(page, subIndex);
            }
        }

        private static bool SetChildTab(Control parent, int index)
        {
            foreach (Control c in parent.Controls)
            {
                if (c is TabControlEx tc && index >= 0 && index < tc.TabPages.Count)
                {
                    tc.SelectedIndex = index;
                    return true;
                }
                if (c.HasChildren && SetChildTab(c, index))
                    return true;
            }
            return false;
        }

        private void ShowSkinGalleryMenu()
        {
            var menu = new ZContextMenu();
            var curSkin = ZeroSkinManager.CurrentSkin;

            foreach (var sk in ZeroSkinManager.AvailableSkins)
            {
                var target = sk;
                string icon = sk.Name switch
                {
                    "obsidian_dark" => "🌙",
                    "clean_light" => "☀️",
                    "nordic_slate" => "❄️",
                    "cyberpunk_neon" => "⚡",
                    "emerald_industrial" => "🟢",
                    "solar_amber" => "🟠",
                    "amethyst_violet" => "🟣",
                    "crimson_ruby" => "🔴",
                    "oled_midnight" => "⬛",
                    _ => "🎨"
                };

                bool isCur = string.Equals(sk.Name, curSkin.Name, StringComparison.OrdinalIgnoreCase);
                string label = isCur ? $"{sk.DisplayName}  ✓" : sk.DisplayName;

                menu.AddAction(label, () =>
                {
                    ZeroSkinManager.ApplySkin(target);
                    ZToastNotification.Info(this, $"Applied Skin: {target.DisplayName} ({(target.IsDark ? "Dark" : "Light")})");
                }, icon: icon);
            }

            menu.Show(Cursor.Position);
        }

        private void ApplyGlobalThemeToForm(ZeroSkin skin)
        {
            var colors = ZeroTheme.Colors;

            this.BackColor = colors.Background;
            if (_topPanel != null) _topPanel.BackColor = colors.HeaderBackground;
            if (_hudPanel != null) _hudPanel.BackColor = colors.Background;
            if (_bottomDescriptionBar != null)
            {
                _bottomDescriptionBar.BackColor = skin.IsDark ? Color.FromArgb(20, 22, 32) : Color.FromArgb(240, 242, 246);
            }
            if (_lblFeatureTitle != null) _lblFeatureTitle.ForeColor = colors.TextPrimary;
            if (_lblFeatureDescription != null) _lblFeatureDescription.ForeColor = colors.TextSecondary;
            if (_featureExplorer != null) _featureExplorer.ApplyTheme(skin);

            if (_mainToolbar != null)
            {
                _mainToolbar.BackColor = colors.Surface;
                _mainToolbar.BorderColor = colors.Border;
            }

            if (_lblTitle != null) _lblTitle.ForeColor = colors.TextPrimary;

            if (_btn100k != null) { _btn100k.BackColor = colors.Surface; _btn100k.ForeColor = colors.TextPrimary; }
            if (_btn500k != null) { _btn500k.BackColor = colors.Surface; _btn500k.ForeColor = colors.TextPrimary; }
            if (_btn1M != null) { _btn1M.BackColor = colors.Surface; _btn1M.ForeColor = colors.TextPrimary; }
            if (_btn10M != null) { _btn10M.BackColor = colors.Danger; _btn10M.ForeColor = Color.White; }
            if (_btnAutoScroll != null) { _btnAutoScroll.BackColor = colors.Primary; _btnAutoScroll.ForeColor = Color.White; }

            Color hudMetricColor = skin.IsDark ? colors.Success : Color.FromArgb(22, 101, 52);
            if (_lblStatus != null) _lblStatus.ForeColor = hudMetricColor;
            if (_lblFps != null) _lblFps.ForeColor = hudMetricColor;
            if (_lblLatency != null) _lblLatency.ForeColor = hudMetricColor;
            if (_lblRam != null) _lblRam.ForeColor = hudMetricColor;
            if (_lblGc != null) _lblGc.ForeColor = hudMetricColor;

            if (_clusterBenchmark != null) _clusterBenchmark.BackColor = colors.Background;
            if (_clusterIndustrial != null) _clusterIndustrial.BackColor = colors.Background;
            if (_clusterMes != null) _clusterMes.BackColor = colors.Background;
            if (_clusterWarehouse != null) _clusterWarehouse.BackColor = colors.Background;
            if (_clusterScada != null) _clusterScada.BackColor = colors.Background;
            if (_clusterAnalytics != null) _clusterAnalytics.BackColor = colors.Background;
            if (_clusterComponents != null) _clusterComponents.BackColor = colors.Background;
            if (_clusterScadaSynoptic != null) _clusterScadaSynoptic.BackColor = colors.Background;
            if (_clusterStandardized != null) _clusterStandardized.BackColor = colors.Background;

            if (_btnThemeToggle != null)
            {
                _btnThemeToggle.Text = skin.IsDark ? "☀️ Light Mode" : "🌙 Dark Mode";
            }
            if (_btnSkinsDropdown != null)
            {
                _btnSkinsDropdown.Text = $"🎨 {skin.DisplayName}";
            }

            if (_dgv != null)
            {
                _dgv.BackgroundColor = colors.Background;
                _dgv.DefaultCellStyle.BackColor = colors.Surface;
                _dgv.DefaultCellStyle.ForeColor = colors.TextPrimary;
                _dgv.DefaultCellStyle.SelectionBackColor = colors.Hover;
                _dgv.DefaultCellStyle.SelectionForeColor = colors.TextPrimary;
                _dgv.ColumnHeadersDefaultCellStyle.BackColor = colors.HeaderBackground;
                _dgv.ColumnHeadersDefaultCellStyle.ForeColor = colors.TextPrimary;
                _dgv.GridColor = colors.Border;
            }

            ApplyRecursiveTheme(this, colors);

            Invalidate(true);
        }

        private void ApplyRecursiveTheme(Control parent, ZeroThemePalette colors)
        {
            if (parent == null) return;

            foreach (Control c in parent.Controls)
            {
                if (c == _topPanel || c == _hudPanel || c == _mainToolbar) continue;

                if (c is TabPageEx tabPage)
                {
                    tabPage.BackColor = colors.Background;
                }
                else if (c is ZCard card)
                {
                    card.BackColor = colors.CardBackground;
                }
                else if (c.GetType() == typeof(Panel))
                {
                    var p = (Panel)c;
                    if (p.BackColor != Color.Transparent)
                    {
                        p.BackColor = (p.Name == "leftShowcasePanel") ? colors.Surface : colors.Background;
                    }
                }
                else if (c is Label lbl)
                {
                    if (lbl != _lblFps && lbl != _lblLatency && lbl != _lblRam && lbl != _lblGc && lbl != _lblStatus && lbl != _lblTitle)
                    {
                        lbl.ForeColor = colors.TextPrimary;
                    }
                }

                if (c.HasChildren && !(c is ZGrid) && !(c is ZToolBar) && !(c is ZTreeList))
                {
                    ApplyRecursiveTheme(c, colors);
                }
            }
        }

        private Button CreateActionButton(string text, int x, Action onClick)
        {
            var colors = ZeroTheme.Colors;
            Button btn = new Button
            {
                Text = text,
                Location = new Point(x, 10),
                Size = new Size(100, 34),
                BackColor = colors.Surface,
                ForeColor = colors.TextPrimary,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.Click += (s, e) => onClick();
            return btn;
        }

        private Label CreateMetricLabel(string text, int x)
        {
            var colors = ZeroTheme.Colors;
            Color metricColor = ZeroTheme.IsDark ? colors.Success : Color.FromArgb(22, 101, 52);
            return new Label
            {
                Text = text,
                ForeColor = metricColor,
                Font = new Font("Consolas", 10f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(x, 12)
            };
        }

        private void InitializeMesCluster(TabPageEx cluster)
        {
            _subTabsMes = new TabControlEx
            {
                Dock = DockStyle.Fill,
                Orientation = TabOrientation.Horizontal,
                TabHeight = 36,
                TabStyle = TabStyle.Pill
            };
            _tabMes = new TabPageEx("Live Production Dashboard", "🏭", _ => InitializeMesDashboard());
            _tabProcessCards = new TabPageEx("MOP & Work Order Cards", "📋", p => InitializeProcessCards(p));
            _subTabsMes.AddTab(_tabMes);
            _subTabsMes.AddTab(_tabProcessCards);
            cluster.Controls.Add(_subTabsMes);
        }

        private void InitializeWarehouseCluster(TabPageEx cluster)
        {
            _subTabsWarehouse = new TabControlEx
            {
                Dock = DockStyle.Fill,
                Orientation = TabOrientation.Horizontal,
                TabHeight = 36,
                TabStyle = TabStyle.Pill
            };
            void InitWhWorkstation()
            {
                if (_tabWhBarcode != null && _tabWhBarcode.IsInitialized) return;
                if (_tabWhBarcode != null) _tabWhBarcode.IsInitialized = true;
                if (_tabWhLot != null) _tabWhLot.IsInitialized = true;
                InitializeWarehouseWorkstation();
            }
            _tabWhBarcode = new TabPageEx("Receiving & Barcode Station", "🔍", _ => InitWhWorkstation());
            _tabWhLot = new TabPageEx("FIFO/FEFO Lot Allocation", "📋", _ => InitWhWorkstation());
            _tabWhRacks = new TabPageEx("Storage Racks & Tanks", "🏢", _ => InitializeWmsCenter());
            _tabWms = _tabWhRacks;
            _subTabsWarehouse.AddTab(_tabWhBarcode);
            _subTabsWarehouse.AddTab(_tabWhLot);
            _subTabsWarehouse.AddTab(_tabWhRacks);
            cluster.Controls.Add(_subTabsWarehouse);
        }

        private void InitializeComponentsCluster(TabPageEx cluster)
        {
            _subTabsComponents = new TabControlEx
            {
                Dock = DockStyle.Fill,
                Orientation = TabOrientation.Horizontal,
                TabHeight = 36,
                TabStyle = TabStyle.Pill
            };
            _tabControls = new TabPageEx("Core Controls", "🎛️", _ => InitializeComponentsShowcase());
            _tabCommercial = new TabPageEx("Commercial Suite", "🏢", _ => InitializeCommercialSuite());
            _tabOfficeDocs = new TabPageEx("Office & Docs", "📄", p => InitializeOfficeDocsSuite(p));
            _tabAdvanced = new TabPageEx("Data Hierarchy & Inspector", "🌳", _ => InitializeAdvancedSuite());
            _tabPivot = new TabPageEx("Pivot Grid", "📊", p => InitializePivotGridShowcase(p));
            _tabLayout = new TabPageEx("Layout & Workspaces", "📐", p => InitializeLayoutShowcase(p));
            _tabMasterDetail = new TabPageEx("Master-Detail LookUp", "📑", p => InitializeMasterDetailDemo(p));
            _tabDesignRAD = new TabPageEx("Visual Designers & RAD", "🛠️", p => InitializeDesignerRadDemo(p));
            _subTabsComponents.AddTab(_tabControls);
            _subTabsComponents.AddTab(_tabCommercial);
            _subTabsComponents.AddTab(_tabOfficeDocs);
            _subTabsComponents.AddTab(_tabAdvanced);
            _subTabsComponents.AddTab(_tabPivot);
            _subTabsComponents.AddTab(_tabLayout);
            _subTabsComponents.AddTab(_tabMasterDetail);
            _subTabsComponents.AddTab(_tabDesignRAD);
            cluster.Controls.Add(_subTabsComponents);
        }

        private void InitializeScadaSynopticCluster(TabPageEx cluster)
        {
            _subTabsScada = new TabControlEx
            {
                Dock = DockStyle.Fill,
                Orientation = TabOrientation.Horizontal,
                TabHeight = 36,
                TabStyle = TabStyle.Pill
            };
            _tabScadaClosedLoop = new TabPageEx("Closed-Loop Batch Process", "🔄", p => InitializeScadaClosedLoopProcess(p));
            _tabScadaPid = new TabPageEx("Phase 1: P&ID Process Flow", "🔄", p => InitializeScadaProcessFlow(p));
            _tabScadaAlarms = new TabPageEx("Phase 2: ISA-18.2 Alarms & PID", "🚨", p => InitializeScadaAlarmsAndPid(p));
            _tabScadaTags = new TabPageEx("Phase 3: Real-Time Tag Engine", "⚡", p => InitializeScadaTagEngineMonitor(p));
            _tabScadaOverview = new TabPageEx("Phase 4: Plant Overview & HMI", "🎛️", p => InitializeScadaHmiOverview(p));
            _tabIndustrialRuntime = new TabPageEx("Phase 5: Industrial Edge Runtime", "⚙️", p => InitializeIndustrialRuntimeOverview(p));
            _tabScadaSafety = new TabPageEx("Phase 6: Safety & Annunciators", "🚨", p => InitializeScadaSafetyCluster(p));
            _tabSecuritySuite = new TabPageEx("Phase 7: Security & Users", "🛡️", p => InitializeSecuritySuiteCluster(p));
            _subTabsScada.AddTab(_tabScadaClosedLoop);
            _subTabsScada.AddTab(_tabScadaPid);
            _subTabsScada.AddTab(_tabScadaAlarms);
            _subTabsScada.AddTab(_tabScadaTags);
            _subTabsScada.AddTab(_tabScadaOverview);
            _subTabsScada.AddTab(_tabIndustrialRuntime);
            _subTabsScada.AddTab(_tabScadaSafety);
            _subTabsScada.AddTab(_tabSecuritySuite);
            cluster.Controls.Add(_subTabsScada);
        }

        public ZTour StartWinFormsTourPublic()
        {
            var tour = new ZTour(this);
            tour.AddStep(new ZTourStep
            {
                Title = "ZeroUI Enterprise Suite",
                Description = "High-performance, Zero-Alloc desktop UI suite engineered for large-scale mission-critical industrial applications.",
                Placement = ZTourPlacement.Center,
                Target = null
            });

            tour.AddStep(new ZTourStep
            {
                Title = "High-Volume Data Benchmark",
                Description = "Ingest 100K to 10M records instantly with sub-millisecond virtual viewport rendering and zero garbage collection overhead.",
                Placement = ZTourPlacement.Bottom,
                Target = _btn1M
            });

            tour.AddStep(new ZTourStep
            {
                Title = "60 FPS Virtual Scroll Stress Test",
                Description = "Continuous scrolling benchmarks confirming zero Gen0 allocations and rock-solid 144Hz frame stability.",
                Placement = ZTourPlacement.Bottom,
                Target = _btnAutoScroll
            });

            tour.AddStep(new ZTourStep
            {
                Title = "Enterprise Modular Navigation",
                Description = "Seamlessly navigate 7 enterprise clusters: Virtual Grid, SCADA Mimics, MES Kanban, Warehouse, and RAD Designers.",
                Placement = ZTourPlacement.Right,
                Target = _mainNav
            });

            tour.Start();
            return tour;
        }

        private void StartWinFormsTour()
        {
            StartWinFormsTourPublic();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _industrialRuntimeTimer?.Stop();
            _closedLoopTimer?.Stop();
            _scadaSimTimer?.Stop();
            _logGenTimer?.Stop();
            _hudTimer?.Stop();
            _autoScrollTimer?.Stop();
            SimulatedPlcDriver.Stop();
            base.OnFormClosing(e);
        }
    }
}







