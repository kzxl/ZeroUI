using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using ZeroUI.Core.Data;
using ZeroUI.Core.Editors;
using ZeroUI.Core.Pivot;
using ZeroUI.Core.Theme;
using ZeroUI.Core.Workflow;
using ZeroUI.WinForms.Base;
using ZeroUI.WinForms.Containers;
using ZeroUI.WinForms.Data;
using ZeroUI.WinForms.Docking;
using ZeroUI.WinForms.Documents;
using ZeroUI.WinForms.Editors;
using ZeroUI.WinForms.Feedback;
using ZeroUI.WinForms.Layout;
using ZeroUI.WinForms.Navigation;
using ZeroUI.WinForms.Overlays;
using ZeroUI.WinForms.PivotGrid;
using ZeroUI.WinForms.Ribbon;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.Samples.WinformDemo.Forms
{
    public sealed partial class MainForm : BaseForm
    {
        private sealed class SuiteEquipmentRecord
        {
            public string AssetId { get; set; } = string.Empty;
            public string Name { get; set; } = string.Empty;
            public string Line { get; set; } = string.Empty;
            public string Status { get; set; } = string.Empty;
            public double PowerKw { get; set; }
            public int VoltageV { get; set; }
        }

        private sealed class SuiteSalesRecord
        {
            public string Plant { get; set; } = string.Empty;
            public string Month { get; set; } = string.Empty;
            public string Product { get; set; } = string.Empty;
            public double Revenue { get; set; }
        }

        private sealed class SuiteStatusCard
        {
            public string Title { get; set; } = string.Empty;
            public string Subtitle { get; set; } = string.Empty;
            public string StatusKey { get; set; } = string.Empty;
        }

        private void InitializeStandardizedSuite(TabPageEx parent)
        {
            var tabs = new TabControlEx
            {
                Dock = DockStyle.Fill,
                Orientation = TabOrientation.Horizontal,
                TabHeight = 36,
                TabStyle = TabStyle.Pill
            };

            var tabRibbon = new TabPageEx("Ribbon & ZForm", "🎀", p => BuildSuiteRibbonTab(p));
            var tabLayoutMdi = new TabPageEx("Layout & Tabbed MDI", "📐", p => BuildSuiteLayoutMdiTab(p));
            var tabScheduler = new TabPageEx("ZScheduler", "📅", p => BuildSuiteSchedulerTab(p));
            var tabPivotVGrid = new TabPageEx("ZPivotGrid & ZVGrid", "📊", p => BuildSuitePivotAndVGridTab(p));
            var tabWave6 = new TabPageEx("Wave 6 Controls", "✨", p => BuildSuiteWave6ControlsTab(p));

            tabs.AddTab(tabRibbon);
            tabs.AddTab(tabLayoutMdi);
            tabs.AddTab(tabScheduler);
            tabs.AddTab(tabPivotVGrid);
            tabs.AddTab(tabWave6);

            parent.Controls.Add(tabs);
        }

        private void BuildSuiteRibbonTab(TabPageEx parent)
        {
            var ribbon = new ZRibbon
            {
                Dock = DockStyle.Top,
                Height = 138,
                ShowApplicationButton = true,
                ApplicationButtonText = "File",
                ShowQuickAccessToolbar = true
            };

            var home = ribbon.AddPage("Home");
            var grpActions = home.AddGroup("Document");
            var itemSave = new RibbonItem("Save");
            itemSave.Click += (s, e) => ZToastNotification.Success(this, "Ribbon Save triggered.");
            var itemRefresh = new RibbonItem("Refresh");
            itemRefresh.Click += (s, e) => ZToastNotification.Info(this, "Ribbon Refresh triggered.");
            grpActions.Items.Add(itemSave);
            grpActions.Items.Add(itemRefresh);

            var ops = ribbon.AddPage("Operations");
            var grpLine = ops.AddGroup("Production");
            var itemStart = new RibbonItem("Start Line");
            itemStart.Click += (s, e) => ZToastNotification.Success(this, "Production line started.");
            grpLine.Items.Add(itemStart);

            var qatSave = new RibbonItem("Save");
            qatSave.Click += (s, e) => ZToastNotification.Success(this, "QAT Save clicked.");
            var qatUndo = new RibbonItem("Undo");
            qatUndo.Click += (s, e) => ZToastNotification.Info(this, "QAT Undo clicked.");
            ribbon.AddQuickAccessItem(qatSave);
            ribbon.AddQuickAccessItem(qatUndo);

            var backstage = new Panel { Padding = new Padding(24), BackColor = ZeroTheme.Colors.Surface };
            var lblBs = new Label
            {
                Text = "Backstage Workspace View\n\nManage project files, export snapshots, and configure shell preferences.",
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = ZeroTheme.Colors.TextPrimary,
                AutoSize = true,
                Location = new Point(24, 24)
            };
            var btnCloseBs = new ZButton
            {
                Text = "Close Backstage",
                ButtonStyle = ZeroButtonStyle.Primary,
                Size = new Size(160, 34),
                Location = new Point(24, 110)
            };
            btnCloseBs.Click += (s, e) => ribbon.CloseBackstage();
            backstage.Controls.Add(lblBs);
            backstage.Controls.Add(btnCloseBs);
            ribbon.BackstageContent = backstage;

            var childRibbon = new ZRibbon();
            var childPage = childRibbon.AddPage("Orders (Merged)");
            var childGroup = childPage.AddGroup("Dispatch");
            var itemApprove = new RibbonItem("Approve Batch");
            itemApprove.Click += (s, e) => ZToastNotification.Success(this, "Merged ribbon action executed.");
            childGroup.Items.Add(itemApprove);

            var statusBar = new ZRibbonStatusBar
            {
                Dock = DockStyle.Bottom,
                Height = 28
            };
            statusBar.SetStatusText("Ready — Wave 7 Ribbon Shell");
            statusBar.RightItems.Add(new RibbonStatusItem { Text = "Connected" });
            statusBar.RightItems.Add(new RibbonStatusItem { Text = "Shift A", BadgeText = "3" });

            var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16) };
            var card = new ZCard
            {
                Dock = DockStyle.Top,
                Height = 160,
                Title = "Enterprise Shell Controls (ZRibbon, ZRibbonStatusBar & ZForm)",
                Subtitle = "Test Quick Access Toolbar, Backstage overlay, MDI ribbon merging, minimize mode, and custom-chrome skinnable ZForm"
            };

            var flow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(12, 16, 12, 12),
                WrapContents = true
            };

            var btnBackstage = new ZButton { Text = "Toggle Backstage", ButtonStyle = ZeroButtonStyle.Primary, Size = new Size(155, 34) };
            btnBackstage.Click += (s, e) =>
            {
                if (ribbon.IsBackstageOpen) ribbon.CloseBackstage();
                else ribbon.OpenBackstage();
            };

            var btnMerge = new ZButton { Text = "Merge Child Ribbon", ButtonStyle = ZeroButtonStyle.Secondary, Size = new Size(165, 34) };
            btnMerge.Click += (s, e) =>
            {
                if (ribbon.IsMerged)
                {
                    ribbon.UnmergeRibbon();
                    btnMerge.Text = "Merge Child Ribbon";
                    statusBar.SetStatusText("Child ribbon unmerged");
                }
                else
                {
                    ribbon.MergeRibbon(childRibbon);
                    btnMerge.Text = "Unmerge Child Ribbon";
                    statusBar.SetStatusText("Child ribbon merged (Orders tab active)");
                }
            };

            var btnMinimize = new ZButton { Text = "Toggle Minimize", ButtonStyle = ZeroButtonStyle.Secondary, Size = new Size(150, 34) };
            btnMinimize.Click += (s, e) =>
            {
                ribbon.IsMinimized = !ribbon.IsMinimized;
                ribbon.Height = ribbon.IsMinimized ? 56 : 138;
                statusBar.SetStatusText(ribbon.IsMinimized ? "Ribbon minimized" : "Ribbon expanded");
            };

            var btnLaunchZForm = new ZButton { Text = "Launch Skinnable ZForm", ButtonStyle = ZeroButtonStyle.Success, Size = new Size(195, 34) };
            btnLaunchZForm.Click += (s, e) =>
            {
                var dlg = new ZForm
                {
                    Text = "Operations Console",
                    Subtitle = "Skinnable Custom Chrome",
                    EnableCustomChrome = true,
                    Size = new Size(640, 420),
                    StartPosition = FormStartPosition.CenterParent
                };

                bool isLight = false;
                var btnSkin = new ZButton
                {
                    Text = "Switch to Light Skin",
                    Size = new Size(150, 26),
                    ButtonStyle = ZeroButtonStyle.Secondary
                };
                btnSkin.Click += (bs, be) =>
                {
                    isLight = !isLight;
                    dlg.ApplySkin(isLight ? ZeroSkinDefaults.CleanLight : ZeroSkinDefaults.ObsidianDark);
                    btnSkin.Text = isLight ? "Switch to Dark Skin" : "Switch to Light Skin";
                };
                dlg.TitleBarContent = btnSkin;

                var info = new Label
                {
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Font = new Font("Segoe UI", 11f),
                    Text = "ZForm custom chrome mirrors WPF ZWindow.\nUse the title bar button to toggle local skin override."
                };
                dlg.Controls.Add(info);
                dlg.Show(this);
            };

            flow.Controls.Add(btnBackstage);
            flow.Controls.Add(btnMerge);
            flow.Controls.Add(btnMinimize);
            flow.Controls.Add(btnLaunchZForm);
            card.ContentPanel.Controls.Add(flow);
            body.Controls.Add(card);

            // Order matters for WinForms docking: Fill first, then Bottom, then Top
            parent.Controls.Add(body);
            parent.Controls.Add(statusBar);
            parent.Controls.Add(ribbon);
        }

        private void BuildSuiteLayoutMdiTab(TabPageEx parent)
        {
            var split = new ZSplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterDistance = 520,
                SplitterWidth = 8,
                MinSizePanel1 = 260,
                MinSizePanel2 = 260
            };

            // Left: ZLayoutControl with Tabbed Group + Customization + JSON Snapshot
            var layoutToolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42, Padding = new Padding(6, 5, 6, 4) };
            var layout = new ZLayoutControl { Dock = DockStyle.Fill };

            var gOrder = layout.AddGroup("Order Details", columnsCount: 2);
            gOrder.IsTabbedGroup = true;
            gOrder.TabKey = "order";
            gOrder.ActiveTabIndex = 0;
            gOrder.AddItem("Order Code", new TextBox { Text = "ORD-2026-1024" }, isRequired: true);
            gOrder.AddItem("Customer", new TextBox { Text = "Northwind Industrial" });
            gOrder.AddItem("Priority", new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Items = { "Normal", "High", "Urgent" }, SelectedIndex = 1 });

            var gAudit = layout.AddGroup("Audit Trail", columnsCount: 1, isCollapsible: true);
            gAudit.AddItem("Inspector", new TextBox { Text = "QA-Team-01" });
            gAudit.AddItem("Notes", new TextBox { Text = "Passed initial dimensional checks." });

            layout.CaptureDefaultLayoutSnapshot();
            string savedLayoutJson = string.Empty;

            var btnCustomize = new ZButton { Text = "Customize", Size = new Size(96, 30), ButtonStyle = ZeroButtonStyle.Primary };
            btnCustomize.Click += (s, e) => layout.ShowCustomizationDialog(this);

            var btnSaveLayout = new ZButton { Text = "Save JSON", Size = new Size(92, 30), ButtonStyle = ZeroButtonStyle.Secondary };
            btnSaveLayout.Click += (s, e) =>
            {
                savedLayoutJson = layout.ExportLayoutJson();
                ZToastNotification.Success(this, $"Saved layout JSON ({savedLayoutJson.Length} chars).");
            };

            var btnResetLayout = new ZButton { Text = "Reset", Size = new Size(76, 30), ButtonStyle = ZeroButtonStyle.Secondary };
            btnResetLayout.Click += (s, e) =>
            {
                layout.ResetLayoutToDefaults();
                ZToastNotification.Info(this, "Layout reset to default snapshot.");
            };

            var btnRestoreLayout = new ZButton { Text = "Restore JSON", Size = new Size(106, 30), ButtonStyle = ZeroButtonStyle.Secondary };
            btnRestoreLayout.Click += (s, e) =>
            {
                if (string.IsNullOrEmpty(savedLayoutJson))
                {
                    ZToastNotification.Warning(this, "Click 'Save JSON' first.");
                    return;
                }
                layout.ImportLayoutJson(savedLayoutJson);
                ZToastNotification.Success(this, "Restored layout from JSON.");
            };

            layoutToolbar.Controls.AddRange(new Control[] { btnCustomize, btnSaveLayout, btnResetLayout, btnRestoreLayout });
            split.Panel1.Controls.Add(layout);
            split.Panel1.Controls.Add(layoutToolbar);

            // Right: ZDocumentHost Tabbed MDI Workspace
            var mdiToolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42, Padding = new Padding(6, 5, 6, 4) };
            var docHost = new ZDocumentHost { Dock = DockStyle.Fill };
            int docCounter = 3;

            Control MakeDocSurface(string title, string detail)
            {
                var panel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16), BackColor = ZeroTheme.Colors.Surface };
                panel.Controls.Add(new Label
                {
                    Dock = DockStyle.Fill,
                    Text = $"{title}\n\n{detail}",
                    Font = new Font("Segoe UI", 10f),
                    ForeColor = ZeroTheme.Colors.TextPrimary
                });
                return panel;
            }

            docHost.AddDocument("Order #1024", MakeDocSurface("Production Order #1024", "Status: Scheduled | Quantity: 2,500 units | Line: SMT-A"));
            docHost.AddDocument("QC Inspection", MakeDocSurface("Quality Inspection Report", "Cpk: 1.67 | Sample Size: 120 | Result: Pass"));
            docHost.AddDocument("Shift Log", MakeDocSurface("Operator Shift Log", "Shift 1 handoff complete. All interlocks green."));
            docHost.DocumentClosed += (s, title) => ZToastNotification.Info(this, $"Closed document: {title}");

            var btnAddDoc = new ZButton { Text = "+ Add Doc", Size = new Size(92, 30), ButtonStyle = ZeroButtonStyle.Primary };
            btnAddDoc.Click += (s, e) =>
            {
                docCounter++;
                docHost.AddDocument($"Report #{docCounter}", MakeDocSurface($"Dynamic Report #{docCounter}", $"Created at {DateTime.Now:HH:mm:ss}"));
            };

            var btnModeTabbed = new ZButton { Text = "Tabbed", Size = new Size(76, 30), ButtonStyle = ZeroButtonStyle.Secondary };
            btnModeTabbed.Click += (s, e) => docHost.DocumentMode = DocumentWorkspaceMode.Tabbed;

            var btnModeTileV = new ZButton { Text = "Tile V", Size = new Size(68, 30), ButtonStyle = ZeroButtonStyle.Secondary };
            btnModeTileV.Click += (s, e) => docHost.DocumentMode = DocumentWorkspaceMode.TileVertical;

            var btnModeTileH = new ZButton { Text = "Tile H", Size = new Size(68, 30), ButtonStyle = ZeroButtonStyle.Secondary };
            btnModeTileH.Click += (s, e) => docHost.DocumentMode = DocumentWorkspaceMode.TileHorizontal;

            var btnCloseOthers = new ZButton { Text = "Close Others", Size = new Size(102, 30), ButtonStyle = ZeroButtonStyle.Danger };
            btnCloseOthers.Click += (s, e) =>
            {
                if (docHost.ActiveDocument is TabPageEx active)
                {
                    int closed = docHost.CloseOtherDocuments(active);
                    ZToastNotification.Info(this, $"Closed {closed} other document(s).");
                }
            };

            mdiToolbar.Controls.AddRange(new Control[] { btnAddDoc, btnModeTabbed, btnModeTileV, btnModeTileH, btnCloseOthers });
            split.Panel2.Controls.Add(docHost);
            split.Panel2.Controls.Add(mdiToolbar);

            parent.Controls.Add(split);
        }

        private void BuildSuiteSchedulerTab(TabPageEx parent)
        {
            var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, Padding = new Padding(8, 6, 8, 4) };
            var scheduler = new ZScheduler { Dock = DockStyle.Fill, GroupByResource = true };

            scheduler.Resources.Add(new SchedulerResource("RES-A", "SMT Line A"));
            scheduler.Resources.Add(new SchedulerResource("RES-B", "Assembly B"));
            scheduler.Resources.Add(new SchedulerResource("RES-C", "QC Lab"));

            var baseTime = DateTime.Today.AddHours(8);
            var recurring = scheduler.CreateEvent("Daily Calibration", baseTime, baseTime.AddHours(1), "RES-A");
            recurring.Recurrence = new SchedulerRecurrenceRule
            {
                Frequency = SchedulerRecurrenceFrequency.Daily,
                Interval = 1,
                Count = 5
            };
            recurring.ReminderMinutesBefore = 15;

            var ev1 = scheduler.CreateEvent("Batch Run #402", baseTime.AddHours(2), baseTime.AddHours(5), "RES-B");
            ev1.ReminderMinutesBefore = 30;
            var ev2 = scheduler.CreateEvent("OQC Sampling", baseTime.AddHours(3), baseTime.AddHours(4.5), "RES-C");
            ev2.ReminderMinutesBefore = 15;

            scheduler.EventCreated += (s, e) => ZToastNotification.Success(this, $"Event created: {e.Event.Subject}");

            foreach (var view in new[] { SchedulerView.Day, SchedulerView.WorkWeek, SchedulerView.Week, SchedulerView.Month, SchedulerView.Agenda })
            {
                var targetView = view;
                var btnView = new ZButton { Text = view.ToString(), Size = new Size(90, 30), ButtonStyle = ZeroButtonStyle.Secondary };
                btnView.Click += (s, e) => scheduler.ActiveView = targetView;
                toolbar.Controls.Add(btnView);
            }

            var chkGroup = new CheckBox
            {
                Text = "Group by Resource",
                Checked = true,
                AutoSize = true,
                Margin = new Padding(10, 7, 8, 0),
                ForeColor = ZeroTheme.Colors.TextPrimary
            };
            chkGroup.CheckedChanged += (s, e) => scheduler.GroupByResource = chkGroup.Checked;

            int newEventCounter = 1;
            var btnAddEvent = new ZButton { Text = "+ Add Event", Size = new Size(105, 30), ButtonStyle = ZeroButtonStyle.Primary };
            btnAddEvent.Click += (s, e) =>
            {
                var start = DateTime.Today.AddHours(9 + (newEventCounter % 6));
                var resId = (newEventCounter % 3) switch { 0 => "RES-A", 1 => "RES-B", _ => "RES-C" };
                scheduler.CreateEvent($"Work Order #{newEventCounter++}", start, start.AddHours(1.5), resId);
            };

            var btnReminders = new ZButton { Text = "Check Reminders", Size = new Size(130, 30), ButtonStyle = ZeroButtonStyle.Success };
            btnReminders.Click += (s, e) =>
            {
                var due = scheduler.CheckDueReminders(baseTime.AddHours(2));
                ZToastNotification.Info(this, $"{due.Count} reminder(s) due as of {baseTime.AddHours(2):HH:mm}.");
            };

            toolbar.Controls.Add(chkGroup);
            toolbar.Controls.Add(btnAddEvent);
            toolbar.Controls.Add(btnReminders);

            parent.Controls.Add(scheduler);
            parent.Controls.Add(toolbar);
        }

        private void BuildSuitePivotAndVGridTab(TabPageEx parent)
        {
            var split = new ZSplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Horizontal,
                SplitterDistance = 300,
                SplitterWidth = 8,
                MinSizePanel1 = 180,
                MinSizePanel2 = 160
            };

            var salesData = new List<SuiteSalesRecord>
            {
                new SuiteSalesRecord { Plant = "North", Month = "Jan", Product = "PLC-X1", Revenue = 18400 },
                new SuiteSalesRecord { Plant = "North", Month = "Feb", Product = "PLC-X1", Revenue = 21200 },
                new SuiteSalesRecord { Plant = "North", Month = "Mar", Product = "Sensor-S4", Revenue = 15600 },
                new SuiteSalesRecord { Plant = "South", Month = "Jan", Product = "HMI-7", Revenue = 24900 },
                new SuiteSalesRecord { Plant = "South", Month = "Feb", Product = "HMI-7", Revenue = 19800 },
                new SuiteSalesRecord { Plant = "South", Month = "Mar", Product = "PLC-X1", Revenue = 27500 },
                new SuiteSalesRecord { Plant = "East", Month = "Jan", Product = "Drive-V2", Revenue = 12300 },
                new SuiteSalesRecord { Plant = "East", Month = "Feb", Product = "Sensor-S4", Revenue = 14100 },
                new SuiteSalesRecord { Plant = "East", Month = "Mar", Product = "Drive-V2", Revenue = 16800 },
                new SuiteSalesRecord { Plant = "West", Month = "Jan", Product = "PLC-X1", Revenue = 9400 },
                new SuiteSalesRecord { Plant = "West", Month = "Feb", Product = "HMI-7", Revenue = 11200 },
                new SuiteSalesRecord { Plant = "West", Month = "Mar", Product = "Sensor-S4", Revenue = 8900 }
            };

            var pivotToolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42, Padding = new Padding(6, 5, 6, 4) };
            var pivot = new ZPivotGrid { Dock = DockStyle.Fill, EnableDrillDown = true };
            var fPlant = pivot.AddField("Plant", PivotArea.RowArea, "Plant");
            pivot.AddField("Month", PivotArea.ColumnArea, "Month");
            var fRevenue = pivot.AddField("Revenue", PivotArea.DataArea, "Revenue ($)", PivotSummaryType.Sum);
            pivot.DataSource = salesData;

            var cmbSummary = new ComboBox { Width = 175, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(4, 5, 6, 0) };
            cmbSummary.Items.AddRange(new object[]
            {
                PivotSummaryType.Sum,
                PivotSummaryType.RunningTotal,
                PivotSummaryType.PercentOfRowTotal,
                PivotSummaryType.PercentOfColumnTotal,
                PivotSummaryType.PercentOfGrandTotal
            });
            cmbSummary.SelectedIndex = 0;
            cmbSummary.SelectedIndexChanged += (s, e) =>
            {
                if (cmbSummary.SelectedItem is PivotSummaryType st)
                {
                    fRevenue.SummaryType = st;
                    pivot.DataSource = null;
                    pivot.DataSource = salesData;
                }
            };

            var chkTop3 = new CheckBox
            {
                Text = "Top 3 + Others",
                AutoSize = true,
                Margin = new Padding(8, 7, 8, 0),
                ForeColor = ZeroTheme.Colors.TextPrimary
            };
            chkTop3.CheckedChanged += (s, e) =>
            {
                fPlant.TopValueCount = chkTop3.Checked ? 3 : 0;
                fPlant.TopValueShowOthers = chkTop3.Checked;
                pivot.DataSource = null;
                pivot.DataSource = salesData;
            };

            var btnDrill = new ZButton { Text = "Drill-Down (0,0)", Size = new Size(125, 30), ButtonStyle = ZeroButtonStyle.Primary };
            btnDrill.Click += (s, e) =>
            {
                var records = pivot.GetDrillDownRecords(0, 0);
                ZToastNotification.Info(this, $"Drill-down cell (0,0): {records.Count} backing record(s).");
            };

            var btnExportCsv = new ZButton { Text = "Export CSV", Size = new Size(100, 30), ButtonStyle = ZeroButtonStyle.Secondary };
            btnExportCsv.Click += (s, e) =>
            {
                using var dlg = new ShowcaseCodeDialog("ZPivotGrid CSV Export", pivot.ExportToCsv());
                dlg.ShowDialog(this);
            };

            pivotToolbar.Controls.Add(new Label { Text = "Summary:", AutoSize = true, Margin = new Padding(4, 9, 2, 0), ForeColor = ZeroTheme.Colors.TextSecondary });
            pivotToolbar.Controls.Add(cmbSummary);
            pivotToolbar.Controls.Add(chkTop3);
            pivotToolbar.Controls.Add(btnDrill);
            pivotToolbar.Controls.Add(btnExportCsv);

            split.Panel1.Controls.Add(pivot);
            split.Panel1.Controls.Add(pivotToolbar);

            // Bottom: ZVGrid Vertical Multi-Record Grid
            var lblVGrid = new Label
            {
                Dock = DockStyle.Top,
                Height = 28,
                Text = "  ZVGrid — Vertical Multi-Record Equipment Inspector (double-click any cell to edit inline)",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = ZeroTheme.Colors.TextPrimary,
                TextAlign = ContentAlignment.MiddleLeft
            };

            var vgrid = new ZVGrid { Dock = DockStyle.Fill, AutoGenerateRows = false };
            var catId = new VGridRowDefinition("Identification", "Identification", isCategory: true);
            catId.Children.Add(new VGridRowDefinition("AssetId", "Asset ID"));
            catId.Children.Add(new VGridRowDefinition("Name", "Equipment Name"));
            catId.Children.Add(new VGridRowDefinition("Line", "Production Line"));
            catId.Children.Add(new VGridRowDefinition("Status", "Status"));

            var catElec = new VGridRowDefinition("Electrical", "Electrical", isCategory: true);
            catElec.Children.Add(new VGridRowDefinition("PowerKw", "Power (kW)"));
            catElec.Children.Add(new VGridRowDefinition("VoltageV", "Voltage (V)"));

            vgrid.Rows.Add(catId);
            vgrid.Rows.Add(catElec);
            vgrid.ItemsSource = new List<SuiteEquipmentRecord>
            {
                new SuiteEquipmentRecord { AssetId = "M-101", Name = "Pick & Place A", Line = "SMT-1", Status = "Running", PowerKw = 12.5, VoltageV = 380 },
                new SuiteEquipmentRecord { AssetId = "M-102", Name = "Reflow Oven", Line = "SMT-1", Status = "Running", PowerKw = 28.0, VoltageV = 400 },
                new SuiteEquipmentRecord { AssetId = "M-103", Name = "AOI Scanner", Line = "QC-2", Status = "Standby", PowerKw = 4.2, VoltageV = 220 }
            };
            vgrid.RebuildVisibleLayout();
            vgrid.CellValueChanged += (s, e) =>
            {
                ZToastNotification.Info(this, $"ZVGrid updated {e.Row.FieldName} (record #{e.RecordIndex + 1}) -> {e.NewValue}");
            };

            split.Panel2.Controls.Add(vgrid);
            split.Panel2.Controls.Add(lblVGrid);

            parent.Controls.Add(split);
        }

        private void BuildSuiteWave6ControlsTab(TabPageEx parent)
        {
            var allCards = new List<SuiteStatusCard>
            {
                new SuiteStatusCard { Title = "SMT Line 01", Subtitle = "OEE 94.2% • Active Lot #204", StatusKey = "running" },
                new SuiteStatusCard { Title = "Reflow Oven B", Subtitle = "245°C Nominal • Nitrogen On", StatusKey = "running" },
                new SuiteStatusCard { Title = "Palletizer #02", Subtitle = "Awaiting Upstream Buffer", StatusKey = "standby" },
                new SuiteStatusCard { Title = "Chiller Loop C", Subtitle = "Scheduled Filter Swap", StatusKey = "maintenance" },
                new SuiteStatusCard { Title = "AGV Unit #09", Subtitle = "Battery Low • Returning", StatusKey = "critical" },
                new SuiteStatusCard { Title = "AOI Station #4", Subtitle = "FPY 99.6% • Zero Defects", StatusKey = "running" }
            };

            var split = new ZSplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterDistance = 600,
                SplitterWidth = 8,
                MinSizePanel1 = 300,
                MinSizePanel2 = 260
            };

            // Left: ZFacetedFilterBar + ZCardView
            var facetBar = new ZFacetedFilterBar { Dock = DockStyle.Top, Height = 44 };
            facetBar.Facets.Add(new Facet { Key = "running", Label = "Running", Count = allCards.Count(c => c.StatusKey == "running") });
            facetBar.Facets.Add(new Facet { Key = "standby", Label = "Standby", Count = allCards.Count(c => c.StatusKey == "standby") });
            facetBar.Facets.Add(new Facet { Key = "maintenance", Label = "Maintenance", Count = allCards.Count(c => c.StatusKey == "maintenance") });
            facetBar.Facets.Add(new Facet { Key = "critical", Label = "Critical", Count = allCards.Count(c => c.StatusKey == "critical") });

            var cardView = new ZCardView
            {
                Dock = DockStyle.Fill,
                TitleMember = "Title",
                SubtitleMember = "Subtitle",
                ColumnCount = 3,
                ItemsSource = allCards
            };

            facetBar.FilterChanged += (s, e) =>
            {
                if (facetBar.SelectedKeys.Count == 0)
                {
                    cardView.ItemsSource = allCards;
                }
                else
                {
                    cardView.ItemsSource = allCards.Where(c => facetBar.SelectedKeys.Contains(c.StatusKey)).ToList();
                }
            };

            split.Panel1.Controls.Add(cardView);
            split.Panel1.Controls.Add(facetBar);

            // Right: ZPopover + ZRichTextViewer + Hardened Editors
            var rightTop = new Panel { Dock = DockStyle.Top, Height = 190, Padding = new Padding(10) };
            var btnPopover = new ZButton { Text = "Open ZPopover", Location = new Point(10, 8), Size = new Size(140, 32), ButtonStyle = ZeroButtonStyle.Primary };
            var popover = new ZPopover { Title = "Live Station Status", Placement = PopoverPlacement.Bottom };
            popover.SetTextContent("All optical interlocks active. Cycle time nominal at 14.2s.");
            btnPopover.Click += (s, e) =>
            {
                if (popover.IsOpen) popover.HidePopover();
                else popover.ShowFor(btnPopover, 280, 100);
            };

            var lblMemo = new Label { Text = "ZMemoExEdit:", Location = new Point(10, 52), AutoSize = true, ForeColor = ZeroTheme.Colors.TextSecondary };
            var memo = new ZMemoExEdit { Location = new Point(115, 48), Size = new Size(220, 32), Placeholder = "Enter inspection notes..." };
            memo.EditValue = "Batch verified — OK";

            var lblMru = new Label { Text = "ZMruEdit:", Location = new Point(10, 92), AutoSize = true, ForeColor = ZeroTheme.Colors.TextSecondary };
            var mru = new ZMruEdit { Location = new Point(115, 88), Size = new Size(220, 32), MaxHistory = 5 };
            mru.EditValue = "LOT-2026-A01";
            mru.RememberCurrent();
            mru.EditValue = "LOT-2026-B04";
            mru.RememberCurrent();

            var lblImgCombo = new Label { Text = "ZImageCombo:", Location = new Point(10, 134), AutoSize = true, ForeColor = ZeroTheme.Colors.TextSecondary };
            var imgCombo = new ZImageComboBoxEdit { Location = new Point(115, 130), Size = new Size(220, 32), Placeholder = "Select state..." };
            imgCombo.Items.Add(new ZImageComboBoxItem("OK", "Operational"));
            imgCombo.Items.Add(new ZImageComboBoxItem("WARN", "Warning"));
            imgCombo.Items.Add(new ZImageComboBoxItem("ERR", "Fault"));
            imgCombo.RefreshItems();
            imgCombo.EditValue = "OK";

            rightTop.Controls.AddRange(new Control[] { btnPopover, lblMemo, memo, lblMru, mru, lblImgCombo, imgCombo });

            var richViewer = new ZRichTextViewer
            {
                Dock = DockStyle.Fill,
                ShowToolbar = true,
                ZoomLevel = 1.0,
                HtmlContent = "<h2>Wave 6 Rich Status Report</h2><p>Line status: <b>Nominal</b></p><p>First-pass yield: <b>99.6%</b> across 4 active stations.</p>"
            };

            split.Panel2.Controls.Add(richViewer);
            split.Panel2.Controls.Add(rightTop);

            parent.Controls.Add(split);
        }
    }
}
