using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using ZeroUI.Core.Common;
using ZeroUI.Core.Data;
using ZeroUI.Core.Editors;
using ZeroUI.Core.Pivot;
using ZeroUI.Wpf.Docking;
using ZeroUI.Wpf.Feedback;
using ZeroUI.Wpf.Overlays;
using ZeroUI.Wpf.Ribbon;
using ZeroUI.Wpf.TreeList;

namespace ZeroUI.Samples.WpfDemo
{
    public partial class MainWindow : Window
    {
        private string _w7SavedLayoutJson = string.Empty;
        private string _w7SavedTreeLayoutJson = string.Empty;
        private int _w7DocCounter = 3;
        private int _w8EventCounter = 1;
        private ZRibbon? _w7ChildRibbon;
        private PivotGridField? _w8PlantField;
        private PivotGridField? _w8RevField;
        private List<SuiteSalesItem> _w8SalesData = new List<SuiteSalesItem>();

        private sealed class SuiteBomItem
        {
            public string Id { get; set; } = string.Empty;
            public string? ParentId { get; set; }
            public string Name { get; set; } = string.Empty;
            public double Qty { get; set; }
        }

        private sealed class SuiteSalesItem
        {
            public string Plant { get; set; } = string.Empty;
            public string Month { get; set; } = string.Empty;
            public double Revenue { get; set; }
        }

        private sealed class SuiteMachineSpec
        {
            public string AssetId { get; set; } = string.Empty;
            public string Name { get; set; } = string.Empty;
            public string Line { get; set; } = string.Empty;
            public double PowerKw { get; set; }
            public int VoltageV { get; set; }
        }

        private sealed class SuiteCardItem
        {
            public string Title { get; set; } = string.Empty;
            public string Subtitle { get; set; } = string.Empty;
        }

        private sealed class SuiteLookupItem
        {
            public string Id { get; set; } = string.Empty;
            public string Name { get; set; } = string.Empty;
        }

        private void SetupStandardizedSuite()
        {
            // 1. ZRibbon & ZRibbonStatusBar
            var home = Wave7Ribbon.AddPage("Home");
            var grpDoc = home.AddGroup("Document");
            var btnSave = new RibbonItem("Save");
            btnSave.Click += (s, e) => ZToastNotification.Success(this, "WPF Ribbon Save clicked.");
            grpDoc.AddItem(btnSave);
            grpDoc.AddItem(new RibbonItem("Refresh"));

            var ops = Wave7Ribbon.AddPage("Operations");
            ops.AddGroup("Line").AddItem(new RibbonItem("Start"));

            Wave7Ribbon.AddQuickAccessItem(new RibbonItem("Undo"));
            Wave7Ribbon.AddQuickAccessItem(new RibbonItem("Redo"));

            Wave7Ribbon.BackstageContent = new StackPanel
            {
                Margin = new Thickness(24),
                Children =
                {
                    new TextBlock { Text = "WPF Ribbon Backstage View", FontSize = 18, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 12) },
                    new TextBlock { Text = "Manage shell state, export workspace layouts, and configure preferences.", Margin = new Thickness(0, 0, 0, 16) }
                }
            };

            _w7ChildRibbon = new ZRibbon();
            _w7ChildRibbon.AddPage("Orders (Merged)").AddGroup("Dispatch").AddItem(new RibbonItem("Approve"));

            Wave7StatusBar.SetStatusText("Ready — Wave 7 WPF Ribbon Shell");
            Wave7StatusBar.RightItems.Add(new RibbonStatusItem { Text = "Connected" });
            Wave7StatusBar.RightItems.Add(new RibbonStatusItem { Text = "Shift 1", BadgeText = "3" });
            Wave7StatusBar.RebuildItems();

            // 2. ZLayoutControl
            var g1 = Wave7LayoutControl.AddGroup("Order Parameters", columnsCount: 2);
            g1.IsTabbedGroup = true;
            g1.AddItem("Order Code", new TextBox { Text = "ORD-2026-1024", Height = 26 }, isRequired: true);
            g1.AddItem("Customer", new TextBox { Text = "Northwind Industrial", Height = 26 });
            var g2 = Wave7LayoutControl.AddGroup("Audit Metadata", columnsCount: 1);
            g2.AddItem("Inspector", new TextBox { Text = "QA-Lead", Height = 26 });
            g2.AddItem("Notes", new TextBox { Text = "Dimensional inspection passed.", Height = 26 });
            Wave7LayoutControl.IsCustomizationMode = true;

            // 3. ZDocumentHost
            Wave7DocHost.AddDocument("Dashboard", MakeWpfDocCard("Operations Dashboard", "OEE: 94.2% | Active Lines: 4"));
            Wave7DocHost.AddDocument("Alarms", MakeWpfDocCard("Active Alarms", "0 critical, 1 warning (Feeder Low)"));
            Wave7DocHost.AddDocument("Batch Log", MakeWpfDocCard("Batch Execution Log", "Batch #402 running normally."));

            // 4. WPF ZTreeList Full Parity
            var bom = new List<SuiteBomItem>
            {
                new SuiteBomItem { Id = "1", ParentId = null, Name = "Assembly Unit", Qty = 0 },
                new SuiteBomItem { Id = "2", ParentId = "1", Name = "Booster Pump", Qty = 3 },
                new SuiteBomItem { Id = "3", ParentId = "1", Name = "Check Valve", Qty = 7 },
                new SuiteBomItem { Id = "4", ParentId = "1", Name = "Pressure Sensor", Qty = 4 }
            };
            Wave7TreeList.SetDataSource(bom, "Id", "ParentId");
            int qtyCol = FindTreeQtyColumn();
            if (qtyCol >= 0)
            {
                Wave7TreeList.RecalculateRollups(qtyCol);
                Wave7TreeList.SetColumnSummary(qtyCol, WpfTreeListSummaryType.Sum);
            }

            // 5. ZScheduler (5 views)
            Wave8Scheduler.Resources.Add(new SchedulerResource("R1", "Mixer 1"));
            Wave8Scheduler.Resources.Add(new SchedulerResource("R2", "Line B"));
            Wave8Scheduler.Resources.Add(new SchedulerResource("R3", "QC Lab"));
            var baseStart = DateTime.Today.AddHours(8);
            var recEv = Wave8Scheduler.CreateEvent("Daily Calibration", baseStart, baseStart.AddHours(1), "R1");
            recEv.Recurrence = new SchedulerRecurrenceRule
            {
                Frequency = SchedulerRecurrenceFrequency.Daily,
                Interval = 1,
                Count = 5
            };
            recEv.ReminderMinutesBefore = 15;
            Wave8Scheduler.CreateEvent("Batch Run #402", baseStart.AddHours(2), baseStart.AddHours(5), "R2");
            Wave8Scheduler.CreateEvent("OQC Verification", baseStart.AddHours(3), baseStart.AddHours(4.5), "R3");

            // 6. ZPivotGrid
            _w8SalesData = new List<SuiteSalesItem>
            {
                new SuiteSalesItem { Plant = "North", Month = "Jan", Revenue = 18400 },
                new SuiteSalesItem { Plant = "North", Month = "Feb", Revenue = 21200 },
                new SuiteSalesItem { Plant = "North", Month = "Mar", Revenue = 15600 },
                new SuiteSalesItem { Plant = "South", Month = "Jan", Revenue = 24900 },
                new SuiteSalesItem { Plant = "South", Month = "Feb", Revenue = 19800 },
                new SuiteSalesItem { Plant = "South", Month = "Mar", Revenue = 27500 },
                new SuiteSalesItem { Plant = "East", Month = "Jan", Revenue = 12300 },
                new SuiteSalesItem { Plant = "East", Month = "Feb", Revenue = 14100 },
                new SuiteSalesItem { Plant = "West", Month = "Jan", Revenue = 9400 },
                new SuiteSalesItem { Plant = "West", Month = "Feb", Revenue = 11200 }
            };
            _w8PlantField = Wave8PivotGrid.AddField("Plant", PivotArea.RowArea, "Plant");
            Wave8PivotGrid.AddField("Month", PivotArea.ColumnArea, "Month");
            _w8RevField = Wave8PivotGrid.AddField("Revenue", PivotArea.DataArea, "Revenue ($)", PivotSummaryType.Sum);
            Wave8PivotGrid.DataSource = _w8SalesData;

            ComboW8PivotSummary.ItemsSource = new[]
            {
                PivotSummaryType.Sum,
                PivotSummaryType.RunningTotal,
                PivotSummaryType.PercentOfRowTotal,
                PivotSummaryType.PercentOfColumnTotal,
                PivotSummaryType.PercentOfGrandTotal
            };
            ComboW8PivotSummary.SelectedIndex = 0;

            // 7. ZVGrid
            var catId = new VGridRowDefinition("Identification", "Identification", isCategory: true);
            catId.Children.Add(new VGridRowDefinition("AssetId", "Asset ID"));
            catId.Children.Add(new VGridRowDefinition("Name", "Equipment Name"));
            catId.Children.Add(new VGridRowDefinition("Line", "Line"));
            var catElec = new VGridRowDefinition("Electrical", "Electrical", isCategory: true);
            catElec.Children.Add(new VGridRowDefinition("PowerKw", "Power (kW)"));
            catElec.Children.Add(new VGridRowDefinition("VoltageV", "Voltage (V)"));
            Wave8VGrid.Rows.Add(catId);
            Wave8VGrid.Rows.Add(catElec);
            Wave8VGrid.ItemsSource = new List<SuiteMachineSpec>
            {
                new SuiteMachineSpec { AssetId = "M-101", Name = "Pick & Place A", Line = "SMT-1", PowerKw = 12.5, VoltageV = 380 },
                new SuiteMachineSpec { AssetId = "M-102", Name = "Reflow Oven", Line = "SMT-1", PowerKw = 28.0, VoltageV = 400 },
                new SuiteMachineSpec { AssetId = "M-103", Name = "AOI Scanner", Line = "QC-2", PowerKw = 4.2, VoltageV = 220 }
            };
            Wave8VGrid.CellValueChanged += (s, e) =>
            {
                ZToastNotification.Info(this, $"ZVGrid updated {e.Row.FieldName} (record #{e.RecordIndex + 1}) -> {e.NewValue}");
            };

            // 8. Wave 6 Editors & Controls
            W6CalcEdit.EvaluateExpression("(15 + 5) * 3");

            W6ImageCombo.Items.Add(new ZeroUI.Wpf.Editors.ZImageComboBoxItem(1, "Low", null, "●"));
            W6ImageCombo.Items.Add(new ZeroUI.Wpf.Editors.ZImageComboBoxItem(2, "Normal", null, "◆"));
            W6ImageCombo.Items.Add(new ZeroUI.Wpf.Editors.ZImageComboBoxItem(3, "High", null, "▲"));
            W6ImageCombo.RefreshItems();
            W6ImageCombo.EditValue = 2;

            W6MemoEdit.EditValue = "Inspection notes verified.";

            W6MruEdit.MaxHistory = 5;
            W6MruEdit.EditValue = "LOT-2026-A01";
            W6MruEdit.RememberCurrent();
            W6MruEdit.EditValue = "LOT-2026-B04";
            W6MruEdit.RememberCurrent();

            W6PopupEdit.PopupControl = new TextBlock { Text = "Custom popup payload", Margin = new Thickness(12) };
            W6PopupEdit.EditValue = "Selected Item";

            W6GridLookup.GridView.Columns.Add(new ZeroColumn("Id", "ID", 70));
            W6GridLookup.GridView.Columns.Add(new ZeroColumn("Name", "Equipment", 150));
            W6GridLookup.ItemsSource = new List<SuiteLookupItem>
            {
                new SuiteLookupItem { Id = "E1", Name = "Boiler" },
                new SuiteLookupItem { Id = "E2", Name = "Chiller" },
                new SuiteLookupItem { Id = "E3", Name = "Compressor" }
            };
            W6GridLookup.EditValue = "E1";

            W6TreeLookup.EditValue = "Plant Root";

            W6CheckedList.Items.Add("Pump A");
            W6CheckedList.Items.Add("Valve B");
            W6CheckedList.Items.Add("Sensor C");
            W6CheckedList.CheckAll();

            W6Popover.PopoverContent = "Optical interlocks active. Cycle nominal.";

            W6CardView.ItemsSource = new List<SuiteCardItem>
            {
                new SuiteCardItem { Title = "SMT Line 01", Subtitle = "OEE 94.2% • Running" },
                new SuiteCardItem { Title = "Reflow Oven B", Subtitle = "245°C • Nitrogen On" },
                new SuiteCardItem { Title = "AOI Station #4", Subtitle = "FPY 99.6% • Zero Defects" },
                new SuiteCardItem { Title = "Palletizer #2", Subtitle = "Standby • Buffer Ready" }
            };

            W6RichViewer.HtmlContent = "<h2>Wave 6 Rich Status Report</h2><p>Overall status: <b>Nominal</b></p><p>Active stations: <b>4 / 4</b></p>";

            var miniData = new List<SuiteMachineSpec>
            {
                new SuiteMachineSpec { AssetId = "M-101", Name = "Pick & Place A", Line = "SMT-1", PowerKw = 12.5, VoltageV = 380 },
                new SuiteMachineSpec { AssetId = "M-102", Name = "Reflow Oven", Line = "SMT-1", PowerKw = 28.0, VoltageV = 400 },
                new SuiteMachineSpec { AssetId = "M-103", Name = "AOI Scanner", Line = "QC-2", PowerKw = 4.2, VoltageV = 220 }
            };
            W6MiniGrid.SetDataSource(miniData, autoGenerateColumns: true);
        }

        private static Border MakeWpfDocCard(string title, string detail)
        {
            return new Border
            {
                Padding = new Thickness(16),
                Child = new StackPanel
                {
                    Children =
                    {
                        new TextBlock { Text = title, FontSize = 14, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 8) },
                        new TextBlock { Text = detail, TextWrapping = TextWrapping.Wrap }
                    }
                }
            };
        }

        private int FindTreeQtyColumn()
        {
            for (int c = 0; c < Wave7TreeList.Columns.Count; c++)
                if (Wave7TreeList.Columns[c].FieldName == "Qty") return c;
            return -1;
        }

        private void BtnW7ToggleBackstage_Click(object sender, RoutedEventArgs e)
        {
            if (Wave7Ribbon.IsBackstageOpen) Wave7Ribbon.CloseBackstage();
            else Wave7Ribbon.OpenBackstage();
        }

        private void BtnW7MergeRibbon_Click(object sender, RoutedEventArgs e)
        {
            if (_w7ChildRibbon == null) return;
            if (Wave7Ribbon.IsMerged)
            {
                Wave7Ribbon.UnmergeRibbon();
                BtnW7MergeRibbon.Content = "Merge Child Ribbon";
                Wave7StatusBar.SetStatusText("Child ribbon unmerged");
            }
            else
            {
                Wave7Ribbon.MergeRibbon(_w7ChildRibbon);
                BtnW7MergeRibbon.Content = "Unmerge Child Ribbon";
                Wave7StatusBar.SetStatusText("Child ribbon merged");
            }
        }

        private void BtnW7ReorderGroups_Click(object sender, RoutedEventArgs e)
        {
            if (Wave7LayoutControl.Groups.Count >= 2)
                Wave7LayoutControl.ReorderGroup(1, 0);
        }

        private void BtnW7ExportLayout_Click(object sender, RoutedEventArgs e)
        {
            _w7SavedLayoutJson = Wave7LayoutControl.ExportLayoutJson();
            ZToastNotification.Success(this, $"Saved layout JSON ({_w7SavedLayoutJson.Length} chars).");
        }

        private void BtnW7ResetLayout_Click(object sender, RoutedEventArgs e)
        {
            Wave7LayoutControl.ResetLayoutToDefaults();
            ZToastNotification.Info(this, "ZLayoutControl reset to defaults.");
        }

        private void BtnW7RestoreLayout_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_w7SavedLayoutJson))
            {
                ZToastNotification.Info(this, "Save layout JSON first.");
                return;
            }
            Wave7LayoutControl.ImportLayoutJson(_w7SavedLayoutJson);
            ZToastNotification.Success(this, "ZLayoutControl restored from JSON.");
        }

        private void BtnW7AddDoc_Click(object sender, RoutedEventArgs e)
        {
            _w7DocCounter++;
            Wave7DocHost.AddDocument($"Report #{_w7DocCounter}", MakeWpfDocCard($"Report #{_w7DocCounter}", $"Created at {DateTime.Now:HH:mm:ss}"));
        }

        private void BtnW7ModeTabbed_Click(object sender, RoutedEventArgs e) => Wave7DocHost.DocumentMode = DocumentWorkspaceMode.Tabbed;
        private void BtnW7ModeTileV_Click(object sender, RoutedEventArgs e) => Wave7DocHost.DocumentMode = DocumentWorkspaceMode.TileVertical;
        private void BtnW7ModeTileH_Click(object sender, RoutedEventArgs e) => Wave7DocHost.DocumentMode = DocumentWorkspaceMode.TileHorizontal;

        private void BtnW7CloseOthers_Click(object sender, RoutedEventArgs e)
        {
            if (Wave7DocHost.ActiveDocument != null)
            {
                int closed = Wave7DocHost.CloseOtherDocuments(Wave7DocHost.ActiveDocument);
                ZToastNotification.Info(this, $"Closed {closed} other document(s).");
            }
        }

        private void BtnW7TreeRollup_Click(object sender, RoutedEventArgs e)
        {
            int qtyCol = FindTreeQtyColumn();
            if (qtyCol >= 0)
            {
                Wave7TreeList.RecalculateRollups(qtyCol);
                ZToastNotification.Success(this, $"Rollup recalculated: {Wave7TreeList.GetColumnSummaryText(qtyCol)}");
            }
        }

        private void BtnW7TreeFind_Click(object sender, RoutedEventArgs e)
        {
            var found = Wave7TreeList.FindNode("Pump");
            ZToastNotification.Info(this, found != null ? $"Found node: {found.GetValue(0)}" : "Node not found.");
        }

        private void BtnW7TreeCsv_Click(object sender, RoutedEventArgs e)
        {
            string csv = Wave7TreeList.ExportToCsv();
            ZToastNotification.Success(this, $"Exported TreeList CSV ({csv.Length} chars).");
        }

        private void BtnW7TreeSaveLayout_Click(object sender, RoutedEventArgs e)
        {
            _w7SavedTreeLayoutJson = Wave7TreeList.SaveLayoutToJson();
            ZToastNotification.Success(this, $"Saved TreeList layout ({_w7SavedTreeLayoutJson.Length} chars).");
        }

        private void BtnW7TreeRestoreLayout_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_w7SavedTreeLayoutJson))
            {
                ZToastNotification.Info(this, "Save TreeList layout first.");
                return;
            }
            Wave7TreeList.RestoreLayoutFromJson(_w7SavedTreeLayoutJson);
            ZToastNotification.Success(this, "Restored TreeList layout.");
        }

        private void BtnW8SchedView_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button b && b.Tag is string tag && Enum.TryParse<SchedulerView>(tag, out var view))
                Wave8Scheduler.ActiveView = view;
        }

        private void ChkW8SchedGroupRes_Changed(object sender, RoutedEventArgs e)
        {
            if (Wave8Scheduler != null)
                Wave8Scheduler.GroupByResource = ChkW8SchedGroupRes.IsChecked == true;
        }

        private void BtnW8SchedAddEvent_Click(object sender, RoutedEventArgs e)
        {
            var start = DateTime.Today.AddHours(9 + (_w8EventCounter % 6));
            var resId = (_w8EventCounter % 3) switch { 0 => "R1", 1 => "R2", _ => "R3" };
            Wave8Scheduler.CreateEvent($"Work Order #{_w8EventCounter++}", start, start.AddHours(1.5), resId);
        }

        private void BtnW8SchedReminders_Click(object sender, RoutedEventArgs e)
        {
            var due = Wave8Scheduler.CheckDueReminders(DateTime.Today.AddHours(10));
            ZToastNotification.Info(this, $"{due.Count} reminder(s) due as of 10:00.");
        }

        private void ComboW8PivotSummary_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_w8RevField == null || ComboW8PivotSummary.SelectedItem is not PivotSummaryType st) return;
            _w8RevField.SummaryType = st;
            Wave8PivotGrid.DataSource = null;
            Wave8PivotGrid.DataSource = _w8SalesData;
        }

        private void ChkW8PivotTop3_Changed(object sender, RoutedEventArgs e)
        {
            if (_w8PlantField == null) return;
            _w8PlantField.TopValueCount = ChkW8PivotTop3.IsChecked == true ? 3 : 0;
            _w8PlantField.TopValueShowOthers = ChkW8PivotTop3.IsChecked == true;
            Wave8PivotGrid.DataSource = null;
            Wave8PivotGrid.DataSource = _w8SalesData;
        }

        private void BtnW8PivotDrill_Click(object sender, RoutedEventArgs e)
        {
            var records = Wave8PivotGrid.GetDrillDownRecords(0, 0);
            ZToastNotification.Info(this, $"Drill-down cell (0,0): {records.Count} backing record(s).");
        }

        private void BtnW8PivotCsv_Click(object sender, RoutedEventArgs e)
        {
            string csv = Wave8PivotGrid.ExportToCsv();
            ZToastNotification.Success(this, $"Exported Pivot CSV ({csv.Length} chars).");
        }

        private void BtnW6Popover_Click(object sender, RoutedEventArgs e)
        {
            if (W6Popover.IsOpen) W6Popover.HidePopover();
            else W6Popover.ShowFor(BtnW6Popover);
        }

        private void BtnW6BestFit_Click(object sender, RoutedEventArgs e)
        {
            W6MiniGrid.BestFitColumns();
            ZToastNotification.Info(this, "Applied Best Fit Columns on W6MiniGrid.");
        }
    }
}
