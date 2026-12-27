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
        private void InitializeLayoutShowcase(TabPageEx parent)
        {
            // Root SplitContainer: Left = ZeroAccordion navigation tree, Right = Layout & Workspace Panels
            var splitRoot = new ZSplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterDistance = 270,
                SplitterWidth = 8,
                MinSizePanel1 = 180,
                MinSizePanel2 = 300
            };

            // 1. Left Panel: ZeroAccordion (Single-HWND)
            var accordion = new ZAccordion
            {
                Dock = DockStyle.Fill,
                ShowSearchBox = true,
                SearchPlaceholder = "Filter modules & views..."
            };

            var grpWh = accordion.AddGroup("Warehouse Operations", "📦", isExpanded: true);
            grpWh.BadgeText = "4 alerts";
            grpWh.AddItem("Receiving Inspection", "📥", (s, e) => ZToastNotification.Info(this, "Navigating to Receiving Inspection..."), "New");
            grpWh.AddItem("FIFO/FEFO Lot Allocator", "📋", (s, e) => ZToastNotification.Info(this, "Navigating to FIFO/FEFO Allocator..."));
            grpWh.AddItem("Smart Storage Racks", "🏢", (s, e) => ZToastNotification.Info(this, "Navigating to Smart Storage Racks..."));
            grpWh.AddItem("Barcode Workstation", "🔍", (s, e) => ZToastNotification.Info(this, "Navigating to Barcode Workstation..."));

            var grpMes = accordion.AddGroup("Production MES", "🏭", isExpanded: true);
            grpMes.BadgeText = "Running";
            grpMes.AddItem("Live Line Dispatching", "⚡", (s, e) => ZToastNotification.Info(this, "Navigating to Live Line Dispatching..."));
            grpMes.AddItem("Takt Timer & Cycle HUD", "⏱️", (s, e) => ZToastNotification.Info(this, "Navigating to Takt Timer HUD..."));
            grpMes.AddItem("AOI Inspection Defect Matrix", "🎯", (s, e) => ZToastNotification.Info(this, "Navigating to AOI Defect Matrix..."), "Critical");

            var grpQa = accordion.AddGroup("Quality & Analytics", "📊", isExpanded: false);
            grpQa.AddItem("SPC X-Bar Six Sigma Chart", "📈", (s, e) => ZToastNotification.Info(this, "Navigating to SPC Chart..."));
            grpQa.AddItem("Thermal Line ZHeatmap", "🔥", (s, e) => ZToastNotification.Info(this, "Navigating to Line ZHeatmap..."));
            grpQa.AddItem("Lot Traceability ZTimeline", "⏳", (s, e) => ZToastNotification.Info(this, "Navigating to Traceability ZTimeline..."));

            var grpCfg = accordion.AddGroup("System Administration", "⚙️", isExpanded: false);
            grpCfg.AddItem("Theme & Visual Skins", "🎨", (s, e) => ZToastNotification.Info(this, "Navigating to Theme Settings..."));
            grpCfg.AddItem("Diagnostic Log Terminal", "💻", (s, e) => ZToastNotification.Info(this, "Navigating to Log Terminal..."));

            splitRoot.Panel1.Controls.Add(accordion);

            // 2. Right Panel: ZeroStackPanel holding TablePanel and Showcase Sections
            var rightStack = new ZStackPanel
            {
                Dock = DockStyle.Fill,
                Orientation = StackOrientation.Vertical,
                Alignment = StackAlignment.Stretch,
                Spacing = 16,
                Padding = new Padding(16),
                AutoScroll = true
            };

            // Section 1: ZeroTablePanel Showcase Card
            var cardTable = new ZCard
            {
                StepNumber = 1,
                Title = "ZTablePanel (Responsive Grid with Zero-Alloc Layout Math)",
                Subtitle = "WPF-style columns & rows (Star %, Pixel, Auto) calculating instant flicker-free layouts",
                Height = 220
            };

            var tablePanel = new ZTablePanel
            {
                Dock = DockStyle.Fill,
                ShowGridLines = true,
                CellSpacing = 8,
                Padding = new Padding(8)
            };
            tablePanel.Columns.Add(TableColumnDefinition.Percent(35f));
            tablePanel.Columns.Add(TableColumnDefinition.Percent(35f));
            tablePanel.Columns.Add(TableColumnDefinition.Percent(30f));

            tablePanel.Rows.Add(TableRowDefinition.Absolute(36));
            tablePanel.Rows.Add(TableRowDefinition.Absolute(36));
            tablePanel.Rows.Add(TableRowDefinition.Absolute(38));

            // Row 0
            var btnOrder = new ZButton { Text = "Submit Dispatch Order", ButtonStyle = ZeroButtonStyle.Primary, Height = 34 };
            btnOrder.Click += (s, e) => ZToastNotification.Success(this, "Dispatch order submitted via ZTablePanel!");
            var numQty = new ZSpinEdit { Prefix = "Qty: ", Value = 2500, MinValue = 1, MaxValue = 100000, DecimalPlaces = 0, Height = 34 };
            var swAuto = new ZToggleSwitch { Text = "Auto Lot", Checked = true, Height = 34 };

            tablePanel.SetCell(btnOrder, 0, 0);
            tablePanel.SetCell(numQty, 0, 1);
            tablePanel.SetCell(swAuto, 0, 2);

            // Row 1
            var txtSearch = new ZSearchControl { PlaceholderText = "Filter part SKU or Lot...", Height = 34 };
            var segMode = new ZSegmented { Height = 34, Items = new[] { "FIFO", "FEFO", "LIFO" } };
            segMode.SelectedIndex = 0;
            var btnAbort = new ZButton { Text = "Emergency Stop", ButtonStyle = ZeroButtonStyle.Danger, Height = 34 };
            btnAbort.Click += (s, e) => ZToastNotification.Warning(this, "Line dispatch operation aborted!");

            tablePanel.SetCell(txtSearch, 1, 0);
            tablePanel.SetCell(segMode, 1, 1);
            tablePanel.SetCell(btnAbort, 1, 2);

            // Row 2 (Spanning 3 columns)
            var alertBanner = new ZAlertBanner
            {
                Title = "Zero Allocation Guarantee",
                Message = "ZTablePanel arranges child boundaries purely in memory with 0 handle cascades and 0 GC allocations on resize.",
                Severity = ZeroAlertSeverity.Info,
                Height = 36
            };
            tablePanel.SetCell(alertBanner, 2, 0, rowSpan: 1, colSpan: 3);

            cardTable.ContentPanel.Controls.Add(tablePanel);
            rightStack.Controls.Add(cardTable);

            // Section 2: ZeroScrollBar Showcase Card
            var cardScroll = new ZCard
            {
                StepNumber = 2,
                Title = "ZScrollBar (Flat Anti-Aliased Custom Scrollbar)",
                Subtitle = "Replaces Win32 scrollbars with rounded pill geometry and dark/light theme integration",
                Height = 130
            };

            var scrollContainer = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12) };
            var lblScrollVal = new Label
            {
                Text = "Interactive Scroll Value: 42%",
                ForeColor = Color.FromArgb(79, 70, 229),
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                Location = new Point(12, 10),
                AutoSize = true
            };

            var hScrollBar = new ZScrollBar
            {
                Orientation = ScrollBarOrientation.Horizontal,
                Location = new Point(12, 42),
                Size = new Size(460, 14),
                Minimum = 0,
                Maximum = 100,
                Value = 42,
                LargeChange = 10
            };
            hScrollBar.ValueChanged += (s, e) =>
            {
                lblScrollVal.Text = $"Interactive Scroll Value: {hScrollBar.Value}%";
            };

            scrollContainer.Controls.Add(lblScrollVal);
            scrollContainer.Controls.Add(hScrollBar);
            cardScroll.ContentPanel.Controls.Add(scrollContainer);
            rightStack.Controls.Add(cardScroll);

            // Section 3: ZeroSplashScreen Showcase Card
            var cardSplash = new ZCard
            {
                StepNumber = 3,
                Title = "SplashScreen (Thread-Safe Non-Blocking Splash Manager)",
                Subtitle = "Runs on independent background STA thread for 60 FPS flicker-free animation during heavy app boot",
                Height = 120
            };

            var splashContainer = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12) };
            var btnLaunchSplash = new ZButton
            {
                Text = "🚀 Launch Enterprise Splash Screen Demo",
                ButtonStyle = ZeroButtonStyle.Primary,
                Location = new Point(12, 12),
                Size = new Size(320, 38)
            };
            btnLaunchSplash.Click += (s, e) =>
            {
                SplashScreen.Show(
                    "MDS MES Smart Factory Suite",
                    "ZeroUI High-Performance Enterprise Edition",
                    "Starting ZeroUI Core Engine...");

                var worker = new System.ComponentModel.BackgroundWorker();
                worker.DoWork += (ws, we) =>
                {
                    System.Threading.Thread.Sleep(500);
                    SplashScreen.SetStatus("Connecting to MES Database...", 30);
                    System.Threading.Thread.Sleep(600);
                    SplashScreen.SetStatus("Loading cached BOM models & lots...", 70);
                    System.Threading.Thread.Sleep(600);
                    SplashScreen.SetStatus("Initialization complete. Launching workspace...", 100);
                    System.Threading.Thread.Sleep(500);
                    SplashScreen.Close();
                };
                worker.RunWorkerAsync();
            };

            var lblSplashDesc = new Label
            {
                Text = "Click to run 4-step splash simulation on background thread without blocking main UI.",
                Location = new Point(345, 22),
                AutoSize = true,
                ForeColor = Color.FromArgb(148, 163, 184)
            };

            splashContainer.Controls.Add(btnLaunchSplash);
            splashContainer.Controls.Add(lblSplashDesc);
            cardSplash.ContentPanel.Controls.Add(splashContainer);
            rightStack.Controls.Add(cardSplash);

            // Section 4: ZeroDockManager Layout Persistence Card
            var cardDock = new ZCard
            {
                StepNumber = 4,
                Title = "ZDockManager (Visual Studio-Style Docking & Layout Persistence)",
                Subtitle = "Diamond HUD docking guide, floating overlays, splitter sizing, and pure JSON Save/Restore layout engine",
                Height = 360
            };

            var dockContainer = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };
            var dockToolbar = new Panel { Dock = DockStyle.Top, Height = 38, BackColor = Color.Transparent };

            var dockManager = new ZDockManager { Dock = DockStyle.Fill };

            var pnlLeft = new DockPanelControl { Title = "Solution Explorer", DockPosition = DockPosition.Left, PanelKey = "SolutionExplorer", Width = 220 };
            var treeMock = new TreeView { Dock = DockStyle.Fill, BackColor = ZeroTheme.Colors.Surface, ForeColor = ZeroTheme.Colors.TextPrimary, BorderStyle = BorderStyle.None };
            treeMock.Nodes.Add("📁 ZeroUI.Core");
            treeMock.Nodes.Add("📁 ZeroUI.WinForms");
            treeMock.Nodes.Add("📁 ZeroUI.Wpf");
            pnlLeft.Controls.Add(treeMock);
            dockManager.AddPanel(pnlLeft);

            var pnlDoc = new DockPanelControl { Title = "ProcessController.cs", DockPosition = DockPosition.Document, PanelKey = "ZCodeEditor" };
            var txtCodeMock = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                BackColor = ZeroTheme.Colors.Surface,
                ForeColor = ZeroTheme.Colors.TextPrimary,
                Font = new Font("Consolas", 9.5f),
                BorderStyle = BorderStyle.None,
                Text = "// ZeroUI Process Automation Controller\r\npublic void ProcessTelemetry(Span<byte> packet)\r\n{\r\n    var header = MemoryMarshal.Read<Header>(packet);\r\n    Log(header.SequenceNumber);\r\n}"
            };
            pnlDoc.Controls.Add(txtCodeMock);
            dockManager.AddPanel(pnlDoc);

            var pnlRight = new DockPanelControl { Title = "Properties & Telemetry", DockPosition = DockPosition.Right, PanelKey = "PropertiesInspector", Width = 220 };
            var descMock = new ZDescriptions { Dock = DockStyle.Fill, Columns = 1, RowHeight = 28 };
            descMock.Add("Engine", "Hardware Accelerated");
            descMock.Add("Allocations", "0 bytes GC Gen0");
            descMock.Add("FPS", "60 Hz VSync");
            pnlRight.Controls.Add(descMock);
            dockManager.AddPanel(pnlRight);

            string? savedDockLayout = null;

            var btnSaveDock = new ZButton
            {
                Text = "💾 Save Dock Layout (JSON)",
                ButtonStyle = ZeroButtonStyle.Primary,
                Location = new Point(4, 3),
                Size = new Size(210, 32)
            };
            btnSaveDock.Click += (s, e) =>
            {
                savedDockLayout = dockManager.SaveLayoutToJson();
                ZToastNotification.Success(this, "Dock layout configuration saved to JSON.", "Layout Persisted");
            };

            var btnRestoreDock = new ZButton
            {
                Text = "📂 Restore Dock Layout (JSON)",
                ButtonStyle = ZeroButtonStyle.Secondary,
                Location = new Point(222, 3),
                Size = new Size(220, 32)
            };
            btnRestoreDock.Click += (s, e) =>
            {
                if (!string.IsNullOrEmpty(savedDockLayout))
                {
                    dockManager.RestoreLayoutFromJson(savedDockLayout);
                    ZToastNotification.Success(this, "Dock layout restored successfully from JSON!", "Layout Restored");
                }
                else
                {
                    ZToastNotification.Warning(this, "No saved layout found. Click 'Save Dock Layout' first.", "No Layout Saved");
                }
            };

            dockToolbar.Controls.Add(btnSaveDock);
            dockToolbar.Controls.Add(btnRestoreDock);

            dockContainer.Controls.Add(dockManager);
            dockContainer.Controls.Add(dockToolbar);
            dockManager.BringToFront();
            cardDock.ContentPanel.Controls.Add(dockContainer);
            rightStack.Controls.Add(cardDock);

            // Section 5: Multi-Toast Stacking & Overlay Queue
            var cardToast = new ZCard
            {
                StepNumber = 5,
                Title = "ToastStackManager (Multi-Toast Stacking & Glide Relocation)",
                Subtitle = "Non-blocking floating notifications with multi-corner anchor, glide repositioning, FIFO queue, and pause on hover"
            };

            var toastFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(12),
                AutoScroll = false
            };

            var btnToastSuccess = new ZButton { Text = "✔ Success Toast", ButtonStyle = ZeroButtonStyle.Success, Size = new Size(150, 34) };
            btnToastSuccess.Click += (s, e) => ZToastNotification.Success(this, "Batch #8091 successfully released to shopfloor.", "Production Order");

            var btnToastInfo = new ZButton { Text = "ℹ️ Info Toast", ButtonStyle = ZeroButtonStyle.Primary, Size = new Size(140, 34) };
            btnToastInfo.Click += (s, e) => ZToastNotification.Info(this, "OPC-UA server synchronized at 10 ms cycle.", "Fieldbus Status");

            var btnToastWarning = new ZButton { Text = "⚠ Warning Toast", ButtonStyle = ZeroButtonStyle.Secondary, Size = new Size(150, 34) };
            btnToastWarning.Click += (s, e) => ZToastNotification.Warning(this, "Thermal threshold approaching USL warning limit (82.5°C).", "Thermal Warning");

            var btnToastError = new ZButton { Text = "✕ Error Toast", ButtonStyle = ZeroButtonStyle.Danger, Size = new Size(140, 34) };
            btnToastError.Click += (s, e) => ZToastNotification.Error(this, "Emergency Stop circuit tripped on Conveyor CV-401!", "E-STOP Fault");

            var btnToastAlarm = new ZButton { Text = "⚡ Alarm Toast", ButtonStyle = ZeroButtonStyle.Danger, Size = new Size(140, 34) };
            btnToastAlarm.Click += (s, e) => ZToastNotification.Alarm(this, "CRITICAL: Exothermic Reactor RX-401 overpressure surge (94.8 PSI)!", "Safety Alarm");

            var btnToastClear = new ZButton { Text = "🗑 Clear All", ButtonStyle = ZeroButtonStyle.Secondary, Size = new Size(120, 34) };
            btnToastClear.Click += (s, e) =>
            {
                ToastStackManager.Clear();
                ZToastNotification.Info(this, "All active and queued toast notifications cleared.");
            };

            toastFlow.Controls.Add(btnToastSuccess);
            toastFlow.Controls.Add(btnToastInfo);
            toastFlow.Controls.Add(btnToastWarning);
            toastFlow.Controls.Add(btnToastError);
            toastFlow.Controls.Add(btnToastAlarm);
            toastFlow.Controls.Add(btnToastClear);

            cardToast.ContentPanel.Controls.Add(toastFlow);
            rightStack.Controls.Add(cardToast);

            splitRoot.Panel2.Controls.Add(rightStack);
            parent.Controls.Add(splitRoot);
        }

    }
}
