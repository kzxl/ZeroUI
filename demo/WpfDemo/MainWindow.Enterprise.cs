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
        private void SetupEnterpriseControls()
        {
            // Configure DemoTreeList columns
            DemoTreeList.Columns.Add(new ZeroColumn("Component / Asset", 210, CellAlignment.Left));
            DemoTreeList.Columns.Add(new ZeroColumn("Asset Tag", 85, CellAlignment.Center));
            DemoTreeList.Columns.Add(new ZeroColumn("Status", 80, CellAlignment.Center));
            DemoTreeList.Columns.Add(new ZeroColumn("OEE %", 75, CellAlignment.Right));
            DemoTreeList.Columns.Add(new ZeroColumn("Next Maintenance", 115, CellAlignment.Center));

            // Populate hierarchical model
            var model = new TreeModel();

            // Root 1: Gigafactory
            var root1 = new TreeNode("🏭 North American Gigafactory", "FAC-001", "Online", "94.2%", "2026-11-15");
            var line1 = new TreeNode("⚙️ Assembly Line 01 (Welding)", "LNE-010", "Running", "96.5%", "2026-10-01");
            line1.AddChild(new TreeNode("🦾 KUKA Titan Welder Arm", "ROB-101", "Running", "98.1%", "2026-09-20"));
            line1.AddChild(new TreeNode("🦾 Fanuc M-20iA Feed Cell", "ROB-102", "Running", "97.4%", "2026-09-28"));
            line1.AddChild(new TreeNode("📷 Cognex In-Sight 3D Vision", "CAM-105", "Running", "99.2%", "2026-12-10"));

            var line2 = new TreeNode("📦 Packaging & Case Packing", "LNE-020", "Standby", "91.8%", "2026-09-18");
            line2.AddChild(new TreeNode("🤖 Omron Delta High-Speed Robot", "ROB-201", "Standby", "93.4%", "2026-09-22"));
            line2.AddChild(new TreeNode("🌀 Automated Stretch Wrapper", "WRP-202", "Running", "95.0%", "2026-10-15"));

            root1.AddChild(line1);
            root1.AddChild(line2);
            model.AddRoot(root1);

            // Root 2: European Distribution Hub
            var root2 = new TreeNode("🌐 European Logistics Center", "FAC-002", "Online", "88.9%", "2026-10-30");
            var asrs = new TreeNode("🏗️ High-Bay ASRS Storage Bay A", "ASRS-01", "Running", "99.5%", "2026-12-01");
            asrs.AddChild(new TreeNode("🪜 Dual-Mast Crane Stacker 01", "CRN-301", "Running", "99.1%", "2026-11-10"));
            asrs.AddChild(new TreeNode("🪜 Dual-Mast Crane Stacker 02", "CRN-302", "Running", "98.7%", "2026-11-12"));

            var agvFleet = new TreeNode("🚜 Autonomous Mobile Robots (AMR)", "AMR-GRP", "Running", "86.4%", "2026-09-15");
            agvFleet.AddChild(new TreeNode("🤖 Tugger AMR Unit #04", "AMR-004", "Charging", "82.0%", "2026-09-16"));
            agvFleet.AddChild(new TreeNode("🤖 Forklift AMR Unit #09", "AMR-009", "Running", "91.5%", "2026-09-25"));

            root2.AddChild(asrs);
            root2.AddChild(agvFleet);
            model.AddRoot(root2);

            DemoTreeList.Model = model;

            // PropertyGrid initial object
            var cellConfig = new RoboticCellConfig
            {
                CellName = "KUKA Titan Heavy Welder ROB-101",
                AssetTag = "AST-ROB-101",
                ControllerIp = "192.168.1.101",
                ModbusPort = 502,
                TargetCycleTimeSec = 14.5,
                MaxPayloadKg = 1000.0,
                IsSafetyCurtainActive = true,
                AutoRestartOnClear = false,
                EmergencyStopTripped = false,
                OperatingMode = "Continuous Auto-Weld"
            };
            DemoPropertyGrid.SelectedObject = cellConfig;

            // Wire up TreeList selection to update PropertyGrid and Breadcrumb
            DemoTreeList.NodeSelected += (s, node) =>
            {
                // Build Breadcrumb path
                var pathStack = new List<string>();
                var curr = node;
                while (curr != null)
                {
                    string rawText = curr.GetValue(0);
                    int spIdx = rawText.IndexOf(' ');
                    pathStack.Insert(0, spIdx >= 0 ? rawText.Substring(spIdx + 1) : rawText);
                    curr = curr.Parent;
                }
                DemoBreadcrumb.Path = string.Join(" / ", pathStack);

                // Update PropertyGrid
                var nodeConfig = new RoboticCellConfig
                {
                    CellName = node.GetValue(0),
                    AssetTag = node.GetValue(1),
                    OperatingMode = node.GetValue(2),
                    TargetCycleTimeSec = 12.0,
                    IsSafetyCurtainActive = true
                };
                DemoPropertyGrid.SelectedObject = nodeConfig;
            };
        }

        #region Pivot Grid OLAP Setup

        private void SetupPivotGrid()
        {
            ComboPivotAgg.ItemsSource = new[] { "Sum of Revenue", "Average Revenue", "Count of Orders" };
            ComboPivotAgg.SelectedIndex = 0;
            RebuildPivotData(GroupSummaryType.Sum);
        }

        private void RebuildPivotData(GroupSummaryType summaryType)
        {
            DemoPivotGrid.Engine.RowDimensions.Clear();
            DemoPivotGrid.Engine.ColumnDimensions.Clear();
            DemoPivotGrid.Engine.Measures.Clear();

            DemoPivotGrid.Engine.RowDimensions.Add(new PivotDimension(0, "Region"));
            DemoPivotGrid.Engine.ColumnDimensions.Add(new PivotDimension(1, "Quarter"));

            string formatStr = summaryType == GroupSummaryType.Count ? "{0:N0}" : "${0:N2}";
            DemoPivotGrid.Engine.Measures.Add(new PivotMeasure(2, "Revenue", summaryType, formatStr));

            // Generate sample regional sales data
            string[] regions = { "North America", "Europe EMEA", "Asia-Pacific", "Latin America", "Middle East" };
            string[] quarters = { "Q1 2026", "Q2 2026", "Q3 2026", "Q4 2026" };

            var rawRows = new List<(string Region, string Quarter, double Amount)>();
            var rand = new Random(101);

            foreach (var reg in regions)
            {
                foreach (var qtr in quarters)
                {
                    int orders = rand.Next(10, 30);
                    for (int i = 0; i < orders; i++)
                    {
                        double amount = rand.Next(1200, 85000);
                        rawRows.Add((reg, qtr, amount));
                    }
                }
            }

            DemoPivotGrid.Engine.Compute(rawRows.Count,
                (r, field) => field == 0 ? rawRows[r].Region : (field == 1 ? rawRows[r].Quarter : rawRows[r].Amount.ToString()),
                (r, field) => field == 2 ? rawRows[r].Amount : 1.0);

            DemoPivotGrid.RefreshData();
        }

        private void ComboPivotAgg_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DemoPivotGrid == null || ComboPivotAgg == null) return;
            GroupSummaryType agg = ComboPivotAgg.SelectedIndex switch
            {
                1 => GroupSummaryType.Average,
                2 => GroupSummaryType.Count,
                _ => GroupSummaryType.Sum
            };
            RebuildPivotData(agg);
        }

        private void BtnRefreshPivot_Click(object sender, RoutedEventArgs e)
        {
            GroupSummaryType agg = ComboPivotAgg.SelectedIndex switch
            {
                1 => GroupSummaryType.Average,
                2 => GroupSummaryType.Count,
                _ => GroupSummaryType.Sum
            };
            RebuildPivotData(agg);
        }

        #endregion

        #region Gantt Chart Setup

        private void SetupGanttChart()
        {
            DemoGanttChart.ProjectStart = DateTime.Today.AddDays(-3);
            DemoGanttChart.ProjectEnd = DateTime.Today.AddDays(30);
            DemoGanttChart.PixelsPerDay = 38.0;

            var baseDate = DateTime.Today;

            var t1 = new GanttTaskItem(1, "1. Process Safety & Hazard Audit", baseDate.AddDays(-2), baseDate.AddDays(3), 1.0f, false, "HSE Team") { BarColor = 0xFF10B981 };
            var t2 = new GanttTaskItem(2, "2. SMT Stencil & Tooling Setup", baseDate.AddDays(2), baseDate.AddDays(7), 0.85f, false, "Tooling Lead") { BarColor = 0xFF3B82F6 };
            t2.PredecessorIds.Add(1);

            var t3 = new GanttTaskItem(3, "3. Pilot Lot SMT Component Placement", baseDate.AddDays(7), baseDate.AddDays(14), 0.50f, false, "Line Operator A") { BarColor = 0xFF8B5CF6 };
            t3.PredecessorIds.Add(2);

            var t4 = new GanttTaskItem(4, "4. Nitrogen Reflow Oven Thermal Profiling", baseDate.AddDays(12), baseDate.AddDays(18), 0.25f, false, "Thermal Specialist") { BarColor = 0xFFF59E0B };
            t4.PredecessorIds.Add(3);

            var t5 = new GanttTaskItem(5, "★ Factory Acceptance Gate (FAT)", baseDate.AddDays(19), baseDate.AddDays(19), 0.0f, true, "Executive Committee") { BarColor = 0xFFEF4444 };
            t5.PredecessorIds.Add(4);

            var t6 = new GanttTaskItem(6, "5. Mass Production Ramp & Packaging", baseDate.AddDays(20), baseDate.AddDays(28), 0.0f, false, "Shift Supervisor") { BarColor = 0xFF06B6D4 };
            t6.PredecessorIds.Add(5);

            DemoGanttChart.Tasks.Add(t1);
            DemoGanttChart.Tasks.Add(t2);
            DemoGanttChart.Tasks.Add(t3);
            DemoGanttChart.Tasks.Add(t4);
            DemoGanttChart.Tasks.Add(t5);
            DemoGanttChart.Tasks.Add(t6);
        }

        private void BtnGanttZoomIn_Click(object sender, RoutedEventArgs e)
        {
            DemoGanttChart.PixelsPerDay = Math.Min(100.0, DemoGanttChart.PixelsPerDay * 1.25);
        }

        private void BtnGanttZoomOut_Click(object sender, RoutedEventArgs e)
        {
            DemoGanttChart.PixelsPerDay = Math.Max(12.0, DemoGanttChart.PixelsPerDay * 0.8);
        }

        private void BtnGanttAddDemo_Click(object sender, RoutedEventArgs e)
        {
            int nextId = DemoGanttChart.Tasks.Count + 1;
            var lastTask = DemoGanttChart.Tasks.Count > 0 ? DemoGanttChart.Tasks[DemoGanttChart.Tasks.Count - 1] : null;
            DateTime start = lastTask != null ? lastTask.EndDate.AddDays(1) : DateTime.Today;
            DateTime end = start.AddDays(5);

            var newTask = new GanttTaskItem(nextId, $"Task {nextId}: Quality Burn-in & Aging", start, end, 0.1f, false, "QC Team") { BarColor = 0xFF6366F1 };
            if (lastTask != null) newTask.PredecessorIds.Add(lastTask.Id);

            DemoGanttChart.Tasks.Add(newTask);
        }

        #endregion

    }
}
