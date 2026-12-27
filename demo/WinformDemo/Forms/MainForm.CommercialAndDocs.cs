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
        private void InitializeCommercialSuite()
        {
            var mainContainer = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(12),
                BackColor = Color.Transparent
            };

            // 1. Top Banner
            var banner = new ZAlertBanner
            {
                Dock = DockStyle.Top,
                Severity = ZeroAlertSeverity.Success,
                Title = "🏢 ENTERPRISE COMMERCIAL CONTROL SUITE (100% HARDWARE ACCELERATED)",
                Message = "ZeroUI features 8 commercial-grade controls with Zero external dependencies: Visual Query Builder (ZFilterControl), Embedded GridLookup (ZGridLookupEdit), Multi-Select CheckedComboBox (ZCheckedComboBox), Tag/Chip Editor (ZTokenEdit), Color Swatch Picker (ZColorPicker), Sequential Workflow Wizard (ZWizard), Six Sigma Outlier SPC Chart (ZBoxPlotChart), Vector Print Preview (ZDocumentPreview), 60 FPS Shimmer Loading (ZSkeleton), and Non-Intrusive Overlays (ZToastNotification & ZModalDialog)."
            };

            var bannerSpacer = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = Color.Transparent };

            // SECTION 1: Visual Query Builder & Enterprise Form Editors (Height = 440)
            var sec1 = new Panel { Dock = DockStyle.Top, Height = 440, BackColor = Color.Transparent, Padding = new Padding(0, 0, 0, 10) };

            // Left Card: ZeroFilterControl
            var cardFilter = new ZCard
            {
                Dock = DockStyle.Left,
                Width = 560,
                Title = "Visual Query Builder (ZFilterControl)",
                Subtitle = "Hierarchical AND/OR expression tree generator"
            };

            var filterControl = new ZFilterControl
            {
                Dock = DockStyle.Fill
            };
            filterControl.AvailableFields.AddRange(new[] { "PartNumber", "Category", "UnitCost", "StockQty", "Status", "Supplier" });
            filterControl.RootGroup.Operator = FilterGroupOperator.And;
            filterControl.RootGroup.AddCondition("Status", FilterComparisonOperator.Equals, "Active");
            var subGroup = filterControl.RootGroup.AddGroup(FilterGroupOperator.Or);
            subGroup.AddCondition("UnitCost", FilterComparisonOperator.GreaterThanOrEqual, "15.00");
            subGroup.AddCondition("StockQty", FilterComparisonOperator.LessThanOrEqual, "100");
            filterControl.RebuildTreeUI();

            var filterBottom = new Panel { Dock = DockStyle.Bottom, Height = 42, BackColor = Color.Transparent, Padding = new Padding(6, 4, 6, 4) };
            var lblSqlResult = new Label
            {
                Dock = DockStyle.Fill,
                ForeColor = ZeroTheme.Colors.TextSecondary,
                Font = new Font("Consolas", 8.5f, FontStyle.Regular),
                TextAlign = ContentAlignment.MiddleLeft,
                Text = "SQL WHERE: " + filterControl.RootGroup.ToSqlWhere()
            };
            var btnApplyFilter = new ZButton
            {
                Dock = DockStyle.Right,
                Width = 130,
                Text = "⚡ Apply Filter",
                ButtonStyle = ZeroButtonStyle.Primary
            };
            btnApplyFilter.Click += (s, e) =>
            {
                string sql = filterControl.RootGroup.ToSqlWhere();
                lblSqlResult.Text = "SQL WHERE: " + sql;
                ZToastNotification.Info(this, "Compiled SQL: " + sql);
            };
            var btnResetFilter = new ZButton
            {
                Dock = DockStyle.Right,
                Width = 90,
                Text = "🔄 Reset",
                ButtonStyle = ZeroButtonStyle.Secondary
            };
            btnResetFilter.Click += (s, e) =>
            {
                filterControl.RootGroup.Children.Clear();
                filterControl.RootGroup.AddCondition("Status", FilterComparisonOperator.Equals, "Active");
                filterControl.RebuildTreeUI();
                lblSqlResult.Text = "SQL WHERE: " + filterControl.RootGroup.ToSqlWhere();
                ZToastNotification.Info(this, "Filter criteria reset to default.");
            };
            var filterSpacer = new Panel { Dock = DockStyle.Right, Width = 8, BackColor = Color.Transparent };

            filterBottom.Controls.Add(lblSqlResult);
            filterBottom.Controls.Add(btnResetFilter);
            filterBottom.Controls.Add(filterSpacer);
            filterBottom.Controls.Add(btnApplyFilter);

            cardFilter.ContentPanel.Controls.Add(filterControl);
            cardFilter.ContentPanel.Controls.Add(filterBottom);

            var splitSec1 = new Panel { Dock = DockStyle.Left, Width = 12, BackColor = Color.Transparent };

            // Right Card: Enterprise Form Editors
            var cardEditors = new ZCard
            {
                Dock = DockStyle.Fill,
                Title = "Enterprise Form Editors",
                Subtitle = "GridLookup, CheckedComboBox, ZTokenEdit, and ColorPicker"
            };

            var pnlEditors = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 8, 12, 8), AutoScroll = false };

            // Editor 1: GridLookupEdit with Quick-Create Footer
            var lblGridLookup = new Label { Text = "Multi-Column GridLookup (ZGridLookupEdit with +Add New):", Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), ForeColor = ZeroTheme.Colors.TextPrimary, AutoSize = true, Location = new Point(8, 8) };
            var gridLookup = new ZGridLookupEdit
            {
                Location = new Point(8, 28),
                Width = 480,
                Height = 34,
                Placeholder = "Search & select industrial component (50 items)...",
                DisplayMember = "ItemName",
                ShowAddNewButton = true,
                AddNewButtonText = "➕ Quick Add Material"
            };
            var lookupSampleItems = new List<InventoryItem>(50);
            string[] lookupCats = new[] { "Microcontroller", "Memory IC", "Transceiver", "Power MOSFET", "Optocoupler" };
            for (int i = 1; i <= 50; i++)
            {
                lookupSampleItems.Add(new InventoryItem(
                    i,
                    $"PART-{i:D4}",
                    $"{lookupCats[i % lookupCats.Length]} Model #{i}",
                    100 + i * 25,
                    2.50 + (i * 0.75),
                    $"LOT-2026-B{i:D2}",
                    i % 5 == 0 ? "Under QC" : "Approved"
                ));
            }
            gridLookup.SetDataSource(lookupSampleItems);
            gridLookup.ProcessNewValue += (s, e) =>
            {
                ZToastNotification.Success(this, $"Quick Add requested for new material: {e.DisplayText}");
                e.Handled = true;
            };
            gridLookup.SelectionChanged += (s, e) =>
            {
                if (!string.IsNullOrEmpty(gridLookup.SelectedText))
                {
                    ZToastNotification.Success(this, $"GridLookup selected: {gridLookup.SelectedText}");
                }
            };

            // Editor 2: SearchLookUpEdit with Multi-Select & Tokens
            var lblSearchLookup = new Label { Text = "High-Capacity Search Lookup (ZSearchLookUpEdit with Multi-Select):", Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), ForeColor = ZeroTheme.Colors.TextPrimary, AutoSize = true, Location = new Point(8, 70) };
            var searchLookup = new ZSearchLookUpEdit
            {
                Location = new Point(8, 90),
                Width = 480,
                Height = 34,
                Placeholder = "Multi-select catalog items (50,000+ items)...",
                DisplayMember = "ItemName",
                MultiSelect = true,
                ShowTokens = true
            };
            searchLookup.SetDataSource(lookupSampleItems);
            searchLookup.SelectionChanged += (s, e) =>
            {
                if (searchLookup.SelectedValues.Count > 0)
                {
                    ZToastNotification.Info(this, $"SearchLookUp: {searchLookup.SelectedValues.Count} items selected.");
                }
            };

            // Editor 3: CheckedComboBoxEdit with Token badges
            var lblCheckedCombo = new Label { Text = "Multi-Select CheckedComboBox (ZCheckedComboBox with Token badges):", Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), ForeColor = ZeroTheme.Colors.TextPrimary, AutoSize = true, Location = new Point(8, 132) };
            var checkedCombo = new ZCheckedComboBox
            {
                Location = new Point(8, 152),
                Width = 480,
                Height = 34,
                Placeholder = "Select manufacturing processes...",
                DisplayMode = CheckedComboDisplayMode.Tokens
            };
            checkedCombo.Items.Add(new ZCheckedComboBox.CheckedItem("SMT", "SMT Surface Mount Line 01", true));
            checkedCombo.Items.Add(new ZCheckedComboBox.CheckedItem("THT", "Through-Hole Soldering Wave", false));
            checkedCombo.Items.Add(new ZCheckedComboBox.CheckedItem("AOI", "AOI Automated Optical Inspection", true));
            checkedCombo.Items.Add(new ZCheckedComboBox.CheckedItem("XRAY", "3D X-Ray Inspection (BGA)", false));
            checkedCombo.Items.Add(new ZCheckedComboBox.CheckedItem("ICT", "In-Circuit Testing (ICT Fluke)", false));
            checkedCombo.Items.Add(new ZCheckedComboBox.CheckedItem("BURN", "48h Thermal Burn-In Chamber", false));
            checkedCombo.ItemCheck += (s, e) =>
            {
                ZToastNotification.Info(this, $"Process {(e.NewValue ? "enabled" : "disabled")}: {e.Item}");
            };

            // Editor 4: TokenEdit with Auto-Complete
            var lblTokenEdit = new Label { Text = "Tag & Chip Editor (ZTokenEdit with Auto-Complete):", Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), ForeColor = ZeroTheme.Colors.TextPrimary, AutoSize = true, Location = new Point(8, 194) };
            var tokenEdit = new ZTokenEdit
            {
                Location = new Point(8, 214),
                Width = 480,
                Height = 34,
                Placeholder = "Type tag name or select suggestions...",
                AutocompleteSource = new[] { "ISO-9001:2015", "RoHS-3", "AEC-Q200", "Class-3 Medical", "UL-94V0", "CE-Mark", "ITAR-Compliant", "Mil-Spec-810H" }
            };
            tokenEdit.AddToken("ISO-9001:2015");
            tokenEdit.AddToken("RoHS-3");
            tokenEdit.AddToken("AEC-Q200");
            tokenEdit.AddToken("Class-3 Medical");
            tokenEdit.TokenAdded += (s, e) => ZToastNotification.Success(this, $"Added tag: {e.Token}");
            tokenEdit.TokenRemoved += (s, e) => ZToastNotification.Warning(this, $"Removed tag: {e.Token}");

            // Editor 5: ZeroColorPicker
            var lblColorPicker = new Label { Text = "Color Swatch & Palette Picker (ZColorPicker):", Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), ForeColor = ZeroTheme.Colors.TextPrimary, AutoSize = true, Location = new Point(8, 256) };
            var colorPicker = new ZColorPicker
            {
                Location = new Point(8, 276),
                Width = 220,
                Height = 34,
                SelectedColor = Color.FromArgb(79, 70, 229)
            };
            colorPicker.ColorChanged += (s, e) =>
            {
                ZToastNotification.Info(this, $"Theme accent selected: #{colorPicker.SelectedColor.R:X2}{colorPicker.SelectedColor.G:X2}{colorPicker.SelectedColor.B:X2}");
            };

            pnlEditors.Controls.Add(lblGridLookup);
            pnlEditors.Controls.Add(gridLookup);
            pnlEditors.Controls.Add(lblSearchLookup);
            pnlEditors.Controls.Add(searchLookup);
            pnlEditors.Controls.Add(lblCheckedCombo);
            pnlEditors.Controls.Add(checkedCombo);
            pnlEditors.Controls.Add(lblTokenEdit);
            pnlEditors.Controls.Add(tokenEdit);
            pnlEditors.Controls.Add(lblColorPicker);
            pnlEditors.Controls.Add(colorPicker);
            cardEditors.ContentPanel.Controls.Add(pnlEditors);

            sec1.Controls.Add(cardEditors);
            sec1.Controls.Add(splitSec1);
            sec1.Controls.Add(cardFilter);

            // SECTION 2: Process Workflow Sequence & Six Sigma SPC Chart (Height = 340)
            var sec2 = new Panel { Dock = DockStyle.Top, Height = 340, BackColor = Color.Transparent, Padding = new Padding(0, 0, 0, 10) };

            // Left Card: ZeroWizard
            var cardWizard = new ZCard
            {
                Dock = DockStyle.Left,
                Width = 560,
                Title = "Process Workflow Sequence (ZWizard)",
                Subtitle = "Multi-step guided dispatch sequence with validation"
            };

            var wizard = new ZWizard { Dock = DockStyle.Fill };
            
            // Wizard Step 1
            var wPage1 = new ZWizardPage("1. Work Order Setup", "Configure order parameters and production cell.", "📋");
            var pnlW1 = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 12, 16, 12) };
            var lblW1A = new Label { Text = "Work Order Identifier:", ForeColor = ZeroTheme.Colors.TextPrimary, AutoSize = true, Location = new Point(10, 10) };
            var txtW1Order = new ZTextBox { Text = "WO-2026-904", Location = new Point(10, 30), Width = 300, Height = 32 };
            var lblW1B = new Label { Text = "Designated Robotic Workcell:", ForeColor = ZeroTheme.Colors.TextPrimary, AutoSize = true, Location = new Point(10, 70) };
            var cmbW1Cell = new ZComboBox { Location = new Point(10, 90), Width = 300, Height = 32 };
            cmbW1Cell.Items.Add("Robotic Cell A (Kuka KR-16)");
            cmbW1Cell.Items.Add("Robotic Cell B (Fanuc M-20iA)");
            cmbW1Cell.Items.Add("AOI Cell #04 (Keyence 3D)");
            cmbW1Cell.Items.Add("SMT Line #02 High-Speed");
            cmbW1Cell.SelectedIndex = 0;
            pnlW1.Controls.Add(lblW1A);
            pnlW1.Controls.Add(txtW1Order);
            pnlW1.Controls.Add(lblW1B);
            pnlW1.Controls.Add(cmbW1Cell);
            wPage1.Controls.Add(pnlW1);

            // Wizard Step 2
            var wPage2 = new ZWizardPage("2. Statistical Limits", "Define SPC tolerance limits for real-time AOI.", "🔬");
            var pnlW2 = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 12, 16, 12) };
            var descW2 = new ZDescriptions { Dock = DockStyle.Fill, Columns = 2, RowHeight = 28 };
            descW2.Add("Upper Spec Limit (USL)", "12.080 mm");
            descW2.Add("Target Dimension", "12.000 mm");
            descW2.Add("Lower Spec Limit (LSL)", "11.920 mm");
            descW2.Add("Tolerance Band", "± 0.080 mm");
            descW2.Add("Cpk Capability Index", "1.67 (Capable)");
            descW2.Add("Inspection Policy", "100% 3D Automated");
            pnlW2.Controls.Add(descW2);
            wPage2.Controls.Add(pnlW2);

            // Wizard Step 3
            var wPage3 = new ZWizardPage("3. Authorization & Launch", "Review order dispatch and confirm safety locks.", "🚀");
            var pnlW3 = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16, 12, 16, 12) };
            var bannerW3 = new ZAlertBanner
            {
                Dock = DockStyle.Fill,
                Severity = ZeroAlertSeverity.Info,
                Title = "READY FOR DISPATCH CONFIRMATION",
                Message = "All safety light curtains, feeder magazines, and vision calibrations have been verified. Click 'Finish' below to initiate the robotic workcell cycle."
            };
            pnlW3.Controls.Add(bannerW3);
            wPage3.Controls.Add(pnlW3);

            wizard.AddPage(wPage1);
            wizard.AddPage(wPage2);
            wizard.AddPage(wPage3);
            wizard.Finished += (s, e) =>
            {
                ZToastNotification.Success(this, "Production Order WO-2026-904 successfully launched via Wizard!");
            };

            cardWizard.ContentPanel.Controls.Add(wizard);

            var splitSec2 = new Panel { Dock = DockStyle.Left, Width = 12, BackColor = Color.Transparent };

            // Right Card: ZeroBoxPlotChart
            var cardBoxPlot = new ZCard
            {
                Dock = DockStyle.Fill,
                Title = "Six Sigma SPC Tolerance Distribution (ZBoxPlotChart)",
                Subtitle = "Outlier detection, quartiles (Q1, Med, Q3), and specification limits"
            };

            var boxPlot = new ZBoxPlotChart
            {
                Dock = DockStyle.Fill,
                ChartTitle = "SPC Tolerance Distribution (Six Sigma)",
                UpperSpecLimit = 12.08,
                LowerSpecLimit = 11.92
            };
            boxPlot.AddPoint(new BoxPlotDataPoint("Batch A", 11.94, 11.98, 12.01, 12.03, 12.06, Color.FromArgb(129, 140, 248)));
            boxPlot.AddPoint(new BoxPlotDataPoint("Batch B", 11.95, 11.99, 12.00, 12.02, 12.05, Color.FromArgb(56, 189, 248)));
            var ptC = new BoxPlotDataPoint("Batch C", 11.91, 11.97, 12.02, 12.04, 12.09, Color.FromArgb(248, 113, 113));
            ptC.Outliers.Add(12.11);
            boxPlot.AddPoint(ptC);
            boxPlot.AddPoint(new BoxPlotDataPoint("Batch D", 11.96, 11.99, 12.01, 12.03, 12.06, Color.FromArgb(52, 211, 153)));
            boxPlot.AddPoint(new BoxPlotDataPoint("Batch E", 11.93, 11.98, 12.00, 12.02, 12.07, Color.FromArgb(251, 191, 36)));

            cardBoxPlot.ContentPanel.Controls.Add(boxPlot);

            sec2.Controls.Add(cardBoxPlot);
            sec2.Controls.Add(splitSec2);
            sec2.Controls.Add(cardWizard);

            // SECTION 3: Vector Print Preview & Overlays / Shimmer Skeleton (Height = 440)
            var sec3 = new Panel { Dock = DockStyle.Top, Height = 440, BackColor = Color.Transparent, Padding = new Padding(0, 0, 0, 10) };

            // Left Card: ZeroPrintPreview
            var cardPrint = new ZCard
            {
                Dock = DockStyle.Left,
                Width = 560,
                Title = "Vector Document Print Preview (ZDocumentPreview)",
                Subtitle = "Interactive zoom, page navigation, and printer spool dispatch"
            };

            var printPreview = new ZDocumentPreview { Dock = DockStyle.Fill };
            var printDoc = new PrintDocument();
            printDoc.DocumentName = "Certificate_Of_Analysis_ISO9001";
            printDoc.PrintPage += (s, e) =>
            {
                var g = e.Graphics;
                if (g == null) return;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

                // Border & Header
                using (var penDark = new Pen(Color.FromArgb(30, 41, 59), 2f))
                {
                    g.DrawRectangle(penDark, 40, 40, 740, 1040);
                    g.DrawLine(penDark, 40, 120, 780, 120);
                }

                using (var fontTitle = new Font("Segoe UI", 16f, FontStyle.Bold))
                using (var brushTitle = new SolidBrush(Color.FromArgb(15, 23, 42)))
                {
                    g.DrawString("CERTIFICATE OF CONFORMANCE & ANALYSIS", fontTitle, brushTitle, 50, 50);
                }

                using (var fontSub = new Font("Segoe UI", 9.5f, FontStyle.Regular))
                using (var brushSub = new SolidBrush(Color.FromArgb(100, 116, 139)))
                {
                    g.DrawString("Standard Industrial Quality Control Report  |  ISO 9001:2015 Compliant", fontSub, brushSub, 52, 85);
                }

                // Inner Details Box
                using (var brushBox = new SolidBrush(Color.FromArgb(248, 250, 252)))
                using (var penBox = new Pen(Color.FromArgb(226, 232, 240), 1f))
                {
                    g.FillRectangle(brushBox, 60, 140, 700, 800);
                    g.DrawRectangle(penBox, 60, 140, 700, 800);
                }

                using (var fontBody = new Font("Segoe UI", 10.5f, FontStyle.Regular))
                using (var fontBodyBold = new Font("Segoe UI", 11f, FontStyle.Bold))
                using (var brushBody = new SolidBrush(Color.FromArgb(51, 65, 85)))
                using (var brushPass = new SolidBrush(Color.FromArgb(22, 101, 52)))
                {
                    g.DrawString("Batch Lot Number: LOT-2026-0904-MESX", fontBodyBold, brushBody, 80, 170);
                    g.DrawString("Inspection Station: AOI Workcell #04 (Robotic Cell A)", fontBody, brushBody, 80, 210);
                    g.DrawString("Total Units Inspected: 5,000 units  |  Defect Rate: 0.02% (Pass: 4,999, NG: 1)", fontBody, brushBody, 80, 245);
                    g.DrawString("Statistical Six Sigma Process Capability: Cpk = 1.67 (Capable)", fontBodyBold, brushPass, 80, 285);
                    g.DrawString("Authorized QA Lead Signature:  [ELECTRONICALLY SIGNED BY SYSTEM AUDIT]", fontBody, brushBody, 80, 340);
                }
            };
            printPreview.Document = printDoc;
            cardPrint.ContentPanel.Controls.Add(printPreview);

            var splitSec3 = new Panel { Dock = DockStyle.Left, Width = 12, BackColor = Color.Transparent };

            // Right Card: ZeroSkeleton & Overlays
            var cardOverlays = new ZCard
            {
                Dock = DockStyle.Fill,
                Title = "Shimmer Skeleton & Non-Intrusive Overlays",
                Subtitle = "60 FPS animated loading states, floating toasts, and modal dialogs"
            };

            var pnlOverlays = new Panel { Dock = DockStyle.Fill, Padding = new Padding(14), AutoScroll = false };

            // Shimmer Skeleton Showcase
            var lblSkelTitle = new Label { Text = "Animated Shimmer Loading Placeholders (ZSkeleton):", Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), ForeColor = ZeroTheme.Colors.TextPrimary, AutoSize = true, Location = new Point(10, 8) };
            var skelCircle = new ZSkeleton { Shape = SkeletonShape.Circle, Size = new Size(48, 48), Location = new Point(10, 32) };
            var skelLine1 = new ZSkeleton { Shape = SkeletonShape.RoundedRectangle, CornerRadius = 4, Size = new Size(200, 16), Location = new Point(68, 36) };
            var skelLine2 = new ZSkeleton { Shape = SkeletonShape.RoundedRectangle, CornerRadius = 4, Size = new Size(130, 12), Location = new Point(68, 58) };
            var skelBlock1 = new ZSkeleton { Shape = SkeletonShape.RoundedRectangle, CornerRadius = 4, Size = new Size(420, 18), Location = new Point(10, 92) };
            var skelBlock2 = new ZSkeleton { Shape = SkeletonShape.RoundedRectangle, CornerRadius = 4, Size = new Size(360, 18), Location = new Point(10, 118) };

            pnlOverlays.Controls.Add(lblSkelTitle);
            pnlOverlays.Controls.Add(skelCircle);
            pnlOverlays.Controls.Add(skelLine1);
            pnlOverlays.Controls.Add(skelLine2);
            pnlOverlays.Controls.Add(skelBlock1);
            pnlOverlays.Controls.Add(skelBlock2);

            // Overlay Action Buttons
            var lblToastTitle = new Label { Text = "Toast Notifications & Modal Dialog (ZToastNotification, ZModalDialog):", Font = new Font("Segoe UI", 8.5f, FontStyle.Bold), ForeColor = ZeroTheme.Colors.TextPrimary, AutoSize = true, Location = new Point(10, 150) };
            pnlOverlays.Controls.Add(lblToastTitle);

            var toastFlow = new FlowLayoutPanel { Location = new Point(10, 174), Width = 520, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, BackColor = Color.Transparent };
            
            var btnToastSuccess = new ZButton { Text = "✔ Success Toast", ButtonStyle = ZeroButtonStyle.Success, Width = 140, Height = 34 };
            btnToastSuccess.Click += (s, e) => ZToastNotification.Success(this, "Production batch #8091 successfully released to shopfloor.");

            var btnToastInfo = new ZButton { Text = "ℹ Info Toast", ButtonStyle = ZeroButtonStyle.Primary, Width = 120, Height = 34 };
            btnToastInfo.Click += (s, e) => ZToastNotification.Info(this, "PLC connection synchronized at 10 ms cycle (Modbus TCP).");

            var btnToastWarning = new ZButton { Text = "⚠ Warning Toast", ButtonStyle = ZeroButtonStyle.Secondary, Width = 140, Height = 34 };
            btnToastWarning.Click += (s, e) => ZToastNotification.Warning(this, "Thermal threshold approaching USL warning limit (82.5°C).");

            var btnToastError = new ZButton { Text = "✕ Error Toast", ButtonStyle = ZeroButtonStyle.Danger, Width = 120, Height = 34 };
            btnToastError.Click += (s, e) => ZToastNotification.Error(this, "Emergency Stop circuit tripped on Conveyor CV-401!");

            var btnToastAlarm = new ZButton { Text = "⚡ Alarm Toast", ButtonStyle = ZeroButtonStyle.Danger, Width = 130, Height = 34 };
            btnToastAlarm.Click += (s, e) => ZToastNotification.Alarm(this, "Critical: Thermal threshold exceeded on Exothermic Reactor RX-401 (94.8°C)!", "SCADA Safety Alarm");

            var btnModalConfirm = new ZButton { Text = "💬 Confirm Modal Dialog", ButtonStyle = ZeroButtonStyle.Primary, Width = 190, Height = 34 };
            btnModalConfirm.Click += (s, e) =>
            {
                ZModalDialog.Confirm(
                    this,
                    "Confirm Batch Release",
                    "Are you sure you want to dispatch Batch WO-2026-904 to Robotic Workcell A? All feeder allocations and safety interlocks have been verified.",
                    () => ZToastNotification.Success(this, "Batch dispatched successfully to manufacturing line!"),
                    () => ZToastNotification.Warning(this, "Dispatch cancelled by operator."),
                    "Release Batch",
                    "Cancel");
            };

            toastFlow.Controls.Add(btnToastSuccess);
            toastFlow.Controls.Add(btnToastInfo);
            toastFlow.Controls.Add(btnToastWarning);
            toastFlow.Controls.Add(btnToastError);
            toastFlow.Controls.Add(btnToastAlarm);
            toastFlow.Controls.Add(btnModalConfirm);
            pnlOverlays.Controls.Add(toastFlow);

            cardOverlays.ContentPanel.Controls.Add(pnlOverlays);

            sec3.Controls.Add(cardOverlays);
            sec3.Controls.Add(splitSec3);
            sec3.Controls.Add(cardPrint);

            // Assemble main container
            mainContainer.Controls.Add(sec3);
            mainContainer.Controls.Add(sec2);
            mainContainer.Controls.Add(sec1);
            mainContainer.Controls.Add(bannerSpacer);
            mainContainer.Controls.Add(banner);

            banner.BringToFront();
            bannerSpacer.BringToFront();
            sec1.BringToFront();
            sec2.BringToFront();
            sec3.BringToFront();

            _tabCommercial.Controls.Add(mainContainer);
        }

        private void InitializeOfficeDocsSuite(TabPageEx parent)
        {
            var colors = ZeroTheme.Colors;
            parent.BackColor = colors.Background;

            var mainContainer = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(12),
                BackColor = Color.Transparent
            };

            var banner = new ZAlertBanner
            {
                Dock = DockStyle.Top,
                Severity = ZeroAlertSeverity.Info,
                Title = "📄 OFFICE & TECHNICAL DOCUMENTS SUITE (VECTOR PDF & SPREADSHEET ENGINE)",
                Message = "Vector CAD schematics, SOP instructions, continuous zoom (25%–400%), full-text search, live spreadsheet sparse matrix, interactive Formula Bar, =SUM/AVERAGE/IF calculations, freeze panes & costing BOM.",
                Height = 62
            };

            var bannerSpacer = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = Color.Transparent };

            var subTabsDocs = new TabControlEx
            {
                Dock = DockStyle.Fill,
                Orientation = TabOrientation.Horizontal,
                TabHeight = 36,
                TabStyle = TabStyle.Pill
            };

            var tabPdf = new TabPageEx("Vector PDF & CAD Schematic Reader", "📑");
            var tabSpreadsheet = new TabPageEx("Vector Spreadsheet & Formula Engine", "📊");

            // Sub-Tab 1: Vector PDF Document & CAD Schematic Reader
            var cardPdf = new ZCard
            {
                Dock = DockStyle.Fill,
                Title = "Vector PDF & CAD Schematic Reader (ZPdfViewer)",
                Subtitle = "Continuous vector scroll, outline bookmarks, full-text search & zoom (25%–400%)",
                StepNumber = 1
            };
            var pdfViewer = new ZPdfViewer
            {
                Dock = DockStyle.Fill,
                ShowBookmarksSidebar = true
            };
            cardPdf.ContentPanel.Controls.Add(pdfViewer);
            tabPdf.Controls.Add(cardPdf);

            // Sub-Tab 2: Vector Spreadsheet & Formula Engine
            var cardSheet = new ZCard
            {
                Dock = DockStyle.Fill,
                Title = "Vector Spreadsheet & Formula Engine (ZSpreadsheet)",
                Subtitle = "Sparse matrix, interactive Formula Bar, live =SUM/AVERAGE/IF calculations, freeze panes & costing BOM",
                StepNumber = 2
            };
            var spreadsheet = new ZSpreadsheet
            {
                Dock = DockStyle.Fill
            };
            cardSheet.ContentPanel.Controls.Add(spreadsheet);
            tabSpreadsheet.Controls.Add(cardSheet);

            subTabsDocs.AddTab(tabPdf);
            subTabsDocs.AddTab(tabSpreadsheet);

            mainContainer.Controls.Add(subTabsDocs);
            mainContainer.Controls.Add(bannerSpacer);
            mainContainer.Controls.Add(banner);

            banner.BringToFront();
            bannerSpacer.BringToFront();
            subTabsDocs.BringToFront();

            parent.Controls.Add(mainContainer);
        }

        private void InitializeAdvancedSuite()
        {
            var mainContainer = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(12),
                BackColor = Color.Transparent
            };

            // 1. Top Banner
            var banner = new ZAlertBanner
            {
                Dock = DockStyle.Top,
                Severity = ZeroAlertSeverity.Info,
                Title = "🚀 ADVANCED ENTERPRISE COMPONENT SUITE",
                Message = "ZeroUI features 6 specialized enterprise components: ZTreeList (Virtualized multi-level BOM tree), ZHeatmap (24h x 7-day density matrix), ZLookUpEdit (Fast search across 5,000 catalog items), ZDateRangePicker (1-click date intervals), ZSpinEdit (High-precision numeric entry), and TabControlEx (Flat zero-flicker tab host)."
            };

            var bannerSpacer = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = Color.Transparent };

            // 2. Top Filter Bar (ZDateRangePicker, Lookup, NumericBox, Button)
            var topBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 48,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 4, 0, 8)
            };

            var dtRange = new ZDateRangePicker
            {
                Location = new Point(0, 4),
                Width = 260,
                Preset = DateRangePreset.Last7Days
            };
            dtRange.DateRangeChanged += (s, e) =>
            {
                ZToastNotification.Info(this, $"Selected date range: {dtRange.StartDate:yyyy-MM-dd} → {dtRange.EndDate:yyyy-MM-dd}");
            };

            var lookupCatalog = new ZLookUpEdit
            {
                Location = new Point(272, 4),
                Width = 320,
                Placeholder = "Search 5,000 catalog components..."
            };

            // Populate 5,000 realistic electronic/industrial items
            var catalogItems = new List<LookUpItem>(5000);
            catalogItems.Add(new LookUpItem("IC-MCU-STM32", "STM32F407VGT6 Cortex-M4 168MHz", "Foxconn Precision • Stock: 12,450 PCS • $8.50", "Active IC"));
            catalogItems.Add(new LookUpItem("IC-RAM-ISSI", "IS42S16400J 64Mb SDRAM 166MHz", "ISSI Micro • Stock: 8,200 PCS • $2.40", "Memory"));
            catalogItems.Add(new LookUpItem("IC-ETH-LAN8720", "LAN8720A 10/100 Ethernet Transceiver", "Microchip • Stock: 5,600 PCS • $1.15", "Interface"));
            catalogItems.Add(new LookUpItem("SEN-KEY-OPTO", "Keyence PR-M51N3 Optical Sensor", "Keyence Japan • Stock: 320 PCS • $68.00", "Sensors"));
            catalogItems.Add(new LookUpItem("PLC-FX5U-32M", "Mitsubishi FX5U-32MR/ES PLC Main", "Mitsubishi Electric • Stock: 45 PCS • $285.00", "PLC"));
            catalogItems.Add(new LookUpItem("DRV-STEP-TMC", "TMC2209 Ultra-Silent Stepper Driver", "Trinamic GmbH • Stock: 2,100 PCS • $4.20", "Motion"));

            string[] catPrefixes = new[] { "RES", "CAP", "IND", "DIO", "MOS", "CONN", "RELAY", "FUSE", "OPTO", "SW" };
            string[] catNames = new[] { "Chip Resistor", "Ceramic Capacitor", "Wirewound Inductor", "Schottky Diode", "N-Channel MOSFET", "Header Connector", "Intermediate Relay", "PTC Resettable Fuse", "Optocoupler Isolator", "Toggle Switch" };

            for (int i = 7; i <= 5000; i++)
            {
                int catIdx = i % catPrefixes.Length;
                string pCode = $"{catPrefixes[catIdx]}-{i:D5}";
                string pName = $"{catNames[catIdx]} SMD #{i}";
                string pSub = $"Standard AEC-Q200 • Stock: {(i * 17) % 5000 + 100:N0} PCS • ${(i % 99 + 1) * 0.05f:F2}";
                catalogItems.Add(new LookUpItem(pCode, $"{pCode} • {pName}", pSub, catPrefixes[catIdx]));
            }
            lookupCatalog.SetItems(catalogItems);

            lookupCatalog.SelectedItemChanged += (s, e) =>
            {
                if (lookupCatalog.SelectedItem != null)
                {
                    ZToastNotification.Success(this, $"Selected Item: [{lookupCatalog.SelectedItem.Key}] {lookupCatalog.SelectedItem.DisplayText}");
                }
            };

            var numBatchSize = new ZSpinEdit
            {
                Location = new Point(604, 4),
                Width = 200,
                Prefix = "Batch Size:",
                Suffix = "PCS",
                Step = 500,
                Value = 5000,
                MinValue = 100,
                MaxValue = 500000
            };
            numBatchSize.ValueChanged += (s, e) =>
            {
                ZToastNotification.Info(this, $"Adjusted planned batch size: {numBatchSize.Value:N0} PCS");
            };

            var btnFilter = new ZButton
            {
                Location = new Point(816, 4),
                Size = new Size(130, 36),
                Text = "⚡ Apply Filter",
                ButtonStyle = ZeroButtonStyle.Primary
            };
            btnFilter.Click += (s, e) =>
            {
                ZToastNotification.Success(this, $"Loaded interval {dtRange.StartDate:dd/MM} - {dtRange.EndDate:dd/MM} for batch size {numBatchSize.Value:N0} PCS!");
            };

            topBar.Controls.Add(btnFilter);
            topBar.Controls.Add(numBatchSize);
            topBar.Controls.Add(lookupCatalog);
            topBar.Controls.Add(dtRange);

            var topBarSpacer = new Panel { Dock = DockStyle.Top, Height = 8, BackColor = Color.Transparent };

            // 3. Body Panel (2 Columns)
            var bodyPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent
            };

            // Left Column: BOM TreeList (Width = 530)
            var leftCol = new Panel
            {
                Dock = DockStyle.Left,
                Width = 530,
                Padding = new Padding(0, 0, 10, 0),
                BackColor = Color.Transparent
            };

            var cardBom = new ZCard
            {
                Dock = DockStyle.Fill,
                Title = "Multi-Level BOM Tree Structure (ZTreeList)",
                Subtitle = "Component hierarchy virtualization, expandable chevrons, tri-state checkboxes"
            };

            var bomTools = new Panel
            {
                Dock = DockStyle.Top,
                Height = 44,
                BackColor = Color.Transparent,
                Padding = new Padding(4, 4, 4, 4)
            };

            var txtBomSearch = new ZSearchControl
            {
                Location = new Point(4, 4),
                Width = 200,
                PlaceholderText = "Filter BOM components..."
            };

            var btnExpandAll = new ZButton
            {
                Location = new Point(210, 4),
                Size = new Size(92, 34),
                Text = "➕ Expand",
                ButtonStyle = ZeroButtonStyle.Secondary
            };

            var btnCollapseAll = new ZButton
            {
                Location = new Point(308, 4),
                Size = new Size(92, 34),
                Text = "➖ Collapse",
                ButtonStyle = ZeroButtonStyle.Secondary
            };

            var btnCheckStats = new ZButton
            {
                Location = new Point(406, 4),
                Size = new Size(98, 34),
                Text = "✔ Stats",
                ButtonStyle = ZeroButtonStyle.Success
            };

            bomTools.Controls.Add(btnCheckStats);
            bomTools.Controls.Add(btnCollapseAll);
            bomTools.Controls.Add(btnExpandAll);
            bomTools.Controls.Add(txtBomSearch);

            var treeBom = new ZTreeList
            {
                Dock = DockStyle.Fill,
                ShowCheckBoxes = true,
                ShowLines = true
            };

            // Setup modern Context Menu for BOM Tree
            var bomMenu = new ZContextMenu();
            bomMenu.AddAction("Copy Component Code", () => ZToastNotification.Info(this, "Component code copied to Clipboard!"), "Ctrl+C", "📋");
            bomMenu.AddAction("Lookup ERP Inventory", () => ZToastNotification.Info(this, "Available stock: 1,420 PCS at SMT Alpha Warehouse"), "F3", "🔍");
            bomMenu.AddAction("Add Child Component", () => ZModalDialog.Prompt(this, "Add Child Component", "Enter component part code:", "RES-0402-10K", val => ZToastNotification.Success(this, $"Added {val} to assembly!")), "Ins", "➕");
            bomMenu.AddSeparator();
            var subCat = bomMenu.AddSubMenu("Assign Category", "🏷️");
            subCat.AddSubAction("Active Components (IC / MCU)", () => ZToastNotification.Info(this, "Assigned IC category"));
            subCat.AddSubAction("Passive Components (R / L / C)", () => ZToastNotification.Info(this, "Assigned R/L/C category"));
            subCat.AddSubAction("Mechanical & Metal Enclosures", () => ZToastNotification.Info(this, "Assigned Mechanical category"));
            bomMenu.AddSeparator();
            bomMenu.AddCheckable("Pin Priority for Quality Inspection", false, chk => ZToastNotification.Info(this, $"Priority inspection {(chk ? "pinned" : "unpinned")}!"), "⭐");
            bomMenu.AddDangerAction("Remove from BOM", () => ZModalDialog.Confirm(this, "Confirm Deletion", "Are you sure you want to remove this item from the production BOM?", () => ZToastNotification.Success(this, "Removed component from BOM!")), "Del", "🗑️");

            treeBom.ContextMenuStrip = bomMenu;

            // Build realistic BOM hierarchy for Industrial Smart Gateway
            var rootBom = new TreeNode("ASM-9000: Industrial IoT Gateway Controller", "⚙️", "Total BOM Cost: $24.80 • 28 Parts")
            {
                Badge = "Main Assy",
                BadgeColor = ZeroTheme.Colors.Info
            };

            var pcbAssy = rootBom.AddChild("PCB-001: Mainboard SMT Assembly (4-Layer FR4)", "🟩", "Process: SMT Pick & Place Line #1");
            pcbAssy.Badge = "SMT Assy";
            pcbAssy.BadgeColor = ZeroTheme.Colors.Success;
            pcbAssy.AddChild("MCU-STM32: STM32F407VGT6 ARM Cortex-M4 168MHz", "📦", "1 PCS • $8.50").Badge = "Core MCU";
            pcbAssy.AddChild("RAM-ISSI: 32MB SDRAM IC 133MHz High-Speed", "📦", "1 PCS • $2.40");
            pcbAssy.AddChild("ETH-PHY: LAN8720A 10/100 Ethernet Controller", "📦", "1 PCS • $1.15");
            pcbAssy.AddChild("FLASH-SPI: W25Q128JV 16MB SPI NOR Flash", "📦", "1 PCS • $0.95");
            pcbAssy.AddChild("PWR-LDO: AMS1117-3.3V Step-down Converter", "⚡", "2 PCS • $0.35");
            pcbAssy.AddChild("XTAL-8M: Crystal Oscillator 8.000MHz ±10ppm", "💎", "1 PCS • $0.20");

            var pwrAssy = rootBom.AddChild("ASM-002: 24V Isolated Power & Surge Sub-Assy", "⚡", "Process: THT Wave Solder Line #2");
            pwrAssy.Badge = "Power Sub";
            pwrAssy.BadgeColor = ZeroTheme.Colors.Warning;
            pwrAssy.AddChild("TRF-24V: Flyback Pulse Transformer 24V/2A Shielded", "🔋", "1 PCS • $3.80");
            pwrAssy.AddChild("MOV-471: Varistor 470V Surge Suppressor", "🛡️", "2 PCS • $0.45");
            pwrAssy.AddChild("CAP-450V: Nichicon High-Voltage Capacitor 100uF/450V", "📦", "2 PCS • $1.20");
            pwrAssy.AddChild("FUSE-T2A: Slow-Blow Fuse 250V 2A Anti-Surge", "🔥", "1 PCS • $0.25");

            var mecAssy = rootBom.AddChild("MEC-003: IP67 Anodized Aluminum Enclosure", "🛡️", "Process: CNC Precision Machining");
            mecAssy.Badge = "Mechanical";
            mecAssy.BadgeColor = ZeroTheme.Colors.Info;
            mecAssy.AddChild("CNC-TOP: Top Aluminum Cover Milled Black Anodized", "🔩", "1 PCS • $6.20");
            mecAssy.AddChild("CNC-BTM: Bottom Aluminum Chassis DIN-Rail Mount", "🔩", "1 PCS • $4.50");
            mecAssy.AddChild("SCR-M3: Stainless 304 M3x8 Anti-Vibration Screws", "🔩", "8 PCS • $0.08");
            mecAssy.AddChild("GSK-SIL: Molded Waterproof Silicone Gasket", "🛞", "1 PCS • $0.90");

            var pkgAssy = rootBom.AddChild("PKG-004: Packaging & Serial Lot Tracking", "📦", "Process: QC Inspection & Packing");
            pkgAssy.Badge = "Packaging";
            pkgAssy.BadgeColor = ZeroTheme.Colors.Success;
            pkgAssy.AddChild("BOX-CTN: 3-Ply Shockproof Corrugated Carton", "📦", "1 PCS • $0.65");
            pkgAssy.AddChild("FOAM-EVA: Anti-Static ESD Protective Foam", "🛡️", "2 PCS • $0.40");
            pkgAssy.AddChild("LBL-QR: Serial Barcode & QR Lot Label", "🏷️", "2 PCS • $0.05");

            treeBom.AddNode(rootBom);

            txtBomSearch.DebouncedTextChanged += (s, text) =>
            {
                treeBom.FilterText = text;
            };

            btnExpandAll.Click += (s, e) => treeBom.ExpandAll();
            btnCollapseAll.Click += (s, e) => treeBom.CollapseAll();

            btnCheckStats.Click += (s, e) =>
            {
                int totalChecked = 0;
                CountCheckedNodes(rootBom, ref totalChecked);
                ZToastNotification.Success(this, $"Selected {totalChecked} BOM items ready for assembly work order dispatch!");
            };

            var propGrid = new ZPropertyGrid
            {
                Dock = DockStyle.Fill
            };
            var defaultInspection = new BomComponentInspection(
                "ASM-9000",
                "Industrial IoT Gateway Controller Main Assy",
                "Main Assembly",
                "Foxconn Precision Co.",
                24.80m,
                3200,
                true,
                4.9m,
                "-40°C to +85°C"
            );
            propGrid.SelectedObject = defaultInspection;

            var tabSuite = new TabControlEx
            {
                Dock = DockStyle.Fill,
                TabStyle = TabStyle.Underline
            };
            TabPageEx? pagePropGrid = null;
            treeBom.NodeSelected += (s, node) =>
            {
                string code = node.Text.Contains(":") ? node.Text.Split(':')[0].Trim() : node.Text;
                string desc = node.Text.Contains(":") ? node.Text.Substring(node.Text.IndexOf(':') + 1).Trim() : node.Text;
                string cat = !string.IsNullOrEmpty(node.Badge) ? node.Badge : "Sub-Assembly";
                decimal cost = node.SubText.Contains("$") ? 8.50m : 2.40m;
                int qty = node.SubText.Contains("PCS") ? 12450 : 2500;

                propGrid.SelectedObject = new BomComponentInspection(
                    code,
                    desc,
                    cat,
                    "Foxconn Precision Co.",
                    cost,
                    qty,
                    true,
                    4.8m,
                    "-40°C to +85°C"
                );
                if (pagePropGrid != null)
                {
                    tabSuite.SelectedTab = pagePropGrid;
                }
                ZToastNotification.Info(this, $"Inspecting component properties: {code}");
            };

            cardBom.ContentPanel.Controls.Add(treeBom);
            cardBom.ContentPanel.Controls.Add(bomTools);
            bomTools.BringToFront();
            leftCol.Controls.Add(cardBom);

            // Right Column (Heatmap on Top + ZeroTabControl on Bottom)
            var rightCol = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent
            };

            // Card Heatmap
            var cardHeatmap = new ZCard
            {
                Dock = DockStyle.Top,
                Height = 310,
                Title = "SMT Production ZHeatmap (24 Hours x 7 Days)",
                Subtitle = "Hourly output capacity distribution with rich tooltips and palette switching",
                ActionText = "🎨 Change Palette"
            };

            var heatmap = new ZHeatmap
            {
                Dock = DockStyle.Fill,
                ShowValues = true,
                ShowLegend = true,
                PaletteMode = HeatmapPaletteMode.Industrial
            };

            cardHeatmap.ActionClicked += (s, e) =>
            {
                var nextMode = heatmap.PaletteMode switch
                {
                    HeatmapPaletteMode.Industrial => HeatmapPaletteMode.Viridis,
                    HeatmapPaletteMode.Viridis => HeatmapPaletteMode.CoolWarm,
                    HeatmapPaletteMode.CoolWarm => HeatmapPaletteMode.Emerald,
                    _ => HeatmapPaletteMode.Industrial
                };
                heatmap.PaletteMode = nextMode;
                ZToastNotification.Info(this, $"ZHeatmap color palette changed to: {nextMode}");
            };

            heatmap.CellClicked += (s, e) =>
            {
                ZToastNotification.Success(this, $"[OUTPUT] {e.RowLabel} at {e.ColumnLabel}: {e.Value:0} PCS/hr");
            };

            cardHeatmap.ContentPanel.Controls.Add(heatmap);

            var heatmapSpacer = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = Color.Transparent };

            // Card ZeroTabControl
            var cardTabs = new ZCard
            {
                Dock = DockStyle.Fill,
                Title = "Modern Zero-Flicker Tab Host (TabControlEx)",
                Subtitle = "Supports Underline / Pill / Card styles, Notification Badges, and Dark Mode"
            };

            var tabTools = new Panel
            {
                Dock = DockStyle.Top,
                Height = 38,
                BackColor = Color.Transparent,
                Padding = new Padding(4, 2, 4, 4)
            };

            var segStyle = new ZSegmented
            {
                Location = new Point(4, 2),
                Size = new Size(260, 32),
                Items = new[] { "Underline", "Pill", "Card" },
                SelectedIndex = 0
            };

            segStyle.SelectedIndexChanged += (s, e) =>
            {
                tabSuite.TabStyle = (TabStyle)segStyle.SelectedIndex;
            };

            tabTools.Controls.Add(segStyle);

            // Page 1: SMT Oven Reflow Profile
            var pageOven = tabSuite.AddTab("SMT Oven Profile", "🔥");
            pageOven.Padding = new Padding(12);

            var pnlOven = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = Color.Transparent
            };

            var numZ1 = CreateParamBox("Zone 1 (Preheat):", 160.0m, "°C", 0.5m, 100m, 200m);
            var numZ2 = CreateParamBox("Zone 2 (Soak):", 195.0m, "°C", 0.5m, 150m, 230m);
            var numZ3 = CreateParamBox("Zone 3 (Peak Reflow):", 248.5m, "°C", 0.5m, 200m, 280m);
            var numSpeed = CreateParamBox("Conveyor Speed:", 1.15m, "m/min", 0.05m, 0.5m, 3.0m, 2);
            var numN2 = CreateParamBox("N2 Purity Level:", 99.98m, "%", 0.01m, 95m, 100m, 2);

            pnlOven.Controls.Add(numZ1);
            pnlOven.Controls.Add(numZ2);
            pnlOven.Controls.Add(numZ3);
            pnlOven.Controls.Add(numSpeed);
            pnlOven.Controls.Add(numN2);
            pageOven.Controls.Add(pnlOven);

            // Page 2: Work Order Specifications
            var pageOrder = tabSuite.AddTab("Work Order Specs", "📋");
            pageOrder.Padding = new Padding(12);

            var descOrder = new ZDescriptions
            {
                Dock = DockStyle.Fill,
                Columns = 2,
                RowHeight = 32
            };
            descOrder.Add("Work Order ID", "WO-2026-GATEWAY-88");
            descOrder.Add("Target Product", "B1030 IoT Smart Gateway Rev 2.0");
            descOrder.Add("Assembly Line", "Line SMT Alpha #01");
            descOrder.Add("Target FPY", "99.45% Yield Rate", Color.FromArgb(16, 185, 129));
            descOrder.Add("Lead Engineer", "Phong Tuan Vo (Principal Engineer)");
            descOrder.Add("Soldering Spec", "IPC-A-610 Class 3 Industrial");
            pageOrder.Controls.Add(descOrder);

            // Page 3: Line Alarms
            var pageAlerts = tabSuite.AddTab("Line Alarms", "🔔", 3);
            pageAlerts.Padding = new Padding(12);

            var alertBox = new ZAlertBanner
            {
                Dock = DockStyle.Top,
                Severity = ZeroAlertSeverity.Warning,
                Title = "SMT FEEDER BOA472 REEL DEPLETION ALERT",
                Message = "10uF ceramic capacitor reel at slot #18 is nearly empty (< 150 PCS remaining). Technician must reload feeder within 12 minutes to prevent line stoppage!"
            };
            pageAlerts.Controls.Add(alertBox);

            // Page 4: ZeroImage & ZeroModal Dialogs
            var pageImageModal = tabSuite.AddTab("Images & Modals", "🖼️");
            pageImageModal.Padding = new Padding(10);

            var pnlImgModal = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = Color.Transparent
            };

            // Avatar Section
            var pnlAvatars = new Panel { Size = new Size(520, 68), BackColor = Color.Transparent };
            var lblAvatars = new Label
            {
                Text = "ZPictureEdit (Avatars & Status):",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = ZeroTheme.Colors.TextSecondary,
                Location = new Point(4, 2),
                AutoSize = true
            };

            var av1 = new ZPictureEdit
            {
                Location = new Point(4, 20),
                Size = new Size(42, 42),
                IsCircle = true,
                FallbackText = "Phong Vo",
                Status = AvatarStatus.Online
            };

            var av2 = new ZPictureEdit
            {
                Location = new Point(56, 20),
                Size = new Size(42, 42),
                IsCircle = true,
                FallbackText = "Alex Nguyen",
                Status = AvatarStatus.Busy
            };

            var av3 = new ZPictureEdit
            {
                Location = new Point(108, 20),
                Size = new Size(42, 42),
                IsCircle = true,
                FallbackText = "Sarah Tran",
                Status = AvatarStatus.Away
            };

            // PCB Inspection Image with Lightbox Preview
            var pcbBmp = new Bitmap(240, 150);
            using (var gPcb = Graphics.FromImage(pcbBmp))
            {
                gPcb.Clear(Color.FromArgb(15, 60, 40));
                using var penTrace = new Pen(Color.FromArgb(30, 180, 100), 2f);
                gPcb.DrawLine(penTrace, 20, 20, 100, 20);
                gPcb.DrawLine(penTrace, 100, 20, 140, 60);
                gPcb.DrawLine(penTrace, 140, 60, 220, 60);
                gPcb.DrawLine(penTrace, 30, 80, 110, 80);
                gPcb.DrawLine(penTrace, 110, 80, 150, 120);
                using var brushChip = new SolidBrush(Color.FromArgb(30, 30, 30));
                gPcb.FillRectangle(brushChip, new Rectangle(90, 40, 60, 60));
                using var brushGold = new SolidBrush(Color.FromArgb(234, 179, 8));
                for (int p = 0; p < 5; p++)
                {
                    gPcb.FillRectangle(brushGold, 82, 45 + (p * 10), 6, 4);
                    gPcb.FillRectangle(brushGold, 152, 45 + (p * 10), 6, 4);
                }
            }

            var imgPcb = new ZPictureEdit
            {
                Location = new Point(165, 14),
                Size = new Size(84, 50),
                BorderRadius = 6,
                Image = pcbBmp,
                ScaleMode = ImageScaleMode.Cover,
                EnableZoomPreview = true
            };

            var lblZoomHint = new Label
            {
                Text = "🔍 Click image to open Lightbox preview",
                Font = new Font("Segoe UI", 7.5f, FontStyle.Italic),
                ForeColor = ZeroTheme.Colors.TextSecondary,
                Location = new Point(255, 30),
                AutoSize = true
            };

            pnlAvatars.Controls.Add(lblZoomHint);
            pnlAvatars.Controls.Add(imgPcb);
            pnlAvatars.Controls.Add(av3);
            pnlAvatars.Controls.Add(av2);
            pnlAvatars.Controls.Add(av1);
            pnlAvatars.Controls.Add(lblAvatars);
            pnlImgModal.Controls.Add(pnlAvatars);

            // Modal Dialog Buttons Section
            var pnlModalBtns = new Panel { Size = new Size(520, 80), BackColor = Color.Transparent };
            var lblModals = new Label
            {
                Text = "ZModalDialog (Alert & Confirmation Popups):",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = ZeroTheme.Colors.TextSecondary,
                Location = new Point(4, 4),
                AutoSize = true
            };

            var btnSuccess = new ZButton
            {
                Location = new Point(4, 26),
                Size = new Size(95, 34),
                Text = "✔ Success",
                ButtonStyle = ZeroButtonStyle.Success,
                Font = new Font("Segoe UI", 8f, FontStyle.Bold)
            };
            btnSuccess.Click += (s, e) =>
            {
                ZModalDialog.Success(this, "Inspection Completed", "Recorded 2,500 IoT Gateway units passing QA inspection standards!");
            };

            var btnWarning = new ZButton
            {
                Location = new Point(105, 26),
                Size = new Size(95, 34),
                Text = "⚠ Warning",
                ButtonStyle = ZeroButtonStyle.Secondary,
                Font = new Font("Segoe UI", 8f, FontStyle.Bold)
            };
            btnWarning.Click += (s, e) =>
            {
                ZModalDialog.Warning(this, "Threshold Warning", "Reflow zone peak temperature exceeded 248.5 °C. Check convection fans!");
            };

            var btnError = new ZButton
            {
                Location = new Point(206, 26),
                Size = new Size(95, 34),
                Text = "✕ Error",
                ButtonStyle = ZeroButtonStyle.Danger,
                Font = new Font("Segoe UI", 8f, FontStyle.Bold)
            };
            btnError.Click += (s, e) =>
            {
                ZModalDialog.Error(this, "PLC Communication Failure", "No Modbus TCP response from SMT pick-and-place station after 3 retries!");
            };

            var btnConfirm = new ZButton
            {
                Location = new Point(307, 26),
                Size = new Size(95, 34),
                Text = "? Confirm",
                ButtonStyle = ZeroButtonStyle.Primary,
                Font = new Font("Segoe UI", 8f, FontStyle.Bold)
            };
            btnConfirm.Click += (s, e) =>
            {
                ZModalDialog.Confirm(
                    this,
                    "Dispatch Confirmation",
                    "Are you sure you want to allocate serial numbers for 500 carton boxes?",
                    onConfirm: () => ZToastNotification.Success(this, "Successfully generated and assigned 500 barcode labels!"),
                    confirmText: "Confirm",
                    cancelText: "Cancel");
            };

            var btnPrompt = new ZButton
            {
                Location = new Point(408, 26),
                Size = new Size(95, 34),
                Text = "✏ Prompt",
                ButtonStyle = ZeroButtonStyle.Secondary,
                Font = new Font("Segoe UI", 8f, FontStyle.Bold)
            };
            btnPrompt.Click += (s, e) =>
            {
                ZModalDialog.Prompt(
                    this,
                    "Scan Barcode / Enter Serial",
                    "Please scan or input component Serial Number for lookup:",
                    "SN-GW-2026-8801",
                    val => ZToastNotification.Success(this, $"Received Serial Number: {val}"));
            };

            pnlModalBtns.Controls.Add(btnPrompt);
            pnlModalBtns.Controls.Add(btnConfirm);
            pnlModalBtns.Controls.Add(btnError);
            pnlModalBtns.Controls.Add(btnWarning);
            pnlModalBtns.Controls.Add(btnSuccess);
            pnlModalBtns.Controls.Add(lblModals);
            pnlImgModal.Controls.Add(pnlModalBtns);

            pageImageModal.Controls.Add(pnlImgModal);

            // Page 5: Property Inspector (ZeroPropertyGrid)
            pagePropGrid = tabSuite.AddTab("Property Inspector", "🔍");
            pagePropGrid.Padding = new Padding(8);
            pagePropGrid.Controls.Add(propGrid);

            cardTabs.ContentPanel.Controls.Add(tabSuite);
            cardTabs.ContentPanel.Controls.Add(tabTools);

            rightCol.Controls.Add(cardTabs);
            rightCol.Controls.Add(heatmapSpacer);
            rightCol.Controls.Add(cardHeatmap);

            bodyPanel.Controls.Add(rightCol);
            bodyPanel.Controls.Add(leftCol);

            // Assemble main container
            mainContainer.Controls.Add(bodyPanel);
            mainContainer.Controls.Add(topBarSpacer);
            mainContainer.Controls.Add(topBar);
            mainContainer.Controls.Add(bannerSpacer);
            mainContainer.Controls.Add(banner);

            banner.BringToFront();
            bannerSpacer.BringToFront();
            topBar.BringToFront();
            topBarSpacer.BringToFront();
            bodyPanel.BringToFront();

            _tabAdvanced.Controls.Add(mainContainer);
        }

        private void InitializePivotGridShowcase(TabPageEx parent)
        {
            parent.BackColor = ZeroTheme.Colors.Background;
            parent.Padding = new Padding(12);

            var banner = new ZAlertBanner
            {
                Dock = DockStyle.Top,
                Severity = ZeroAlertSeverity.Info,
                Title = "📊 MULTIDIMENSIONAL CROSS-TAB OLAP REPORTING (ZPivotGrid)",
                Message = "ZPivotGrid enables instant multidimensional pivot analysis with dynamic RowArea, ColumnArea, and DataArea aggregations (Sum, Average, Count), hierarchical drill-down, and built-in Field Chooser dialog."
            };

            var topToolbar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 44,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 6, 0, 6)
            };

            var pivotGrid = new ZPivotGrid
            {
                Dock = DockStyle.Fill,
                RowHeaderWidth = 160,
                CellWidth = 115,
                CellHeight = 28
            };

            var btnFieldChooser = new ZButton
            {
                Location = new Point(0, 4),
                Size = new Size(160, 34),
                Text = "📋 Field Chooser",
                ButtonStyle = ZeroButtonStyle.Primary
            };
            btnFieldChooser.Click += (s, e) => pivotGrid.ShowFieldList();

            var btnExport = new ZButton
            {
                Location = new Point(170, 4),
                Size = new Size(140, 34),
                Text = "📊 Export CSV",
                ButtonStyle = ZeroButtonStyle.Secondary
            };
            btnExport.Click += (s, e) => ZToastNotification.Success(this, "Cross-tab pivot dataset exported to CSV successfully.");

            var btnResetPivot = new ZButton
            {
                Location = new Point(320, 4),
                Size = new Size(120, 34),
                Text = "🔄 Reset Layout",
                ButtonStyle = ZeroButtonStyle.Ghost
            };

            topToolbar.Controls.Add(btnResetPivot);
            topToolbar.Controls.Add(btnExport);
            topToolbar.Controls.Add(btnFieldChooser);

            // Setup multi-dimensional manufacturing data
            var records = GenerateManufacturingPivotData();
            pivotGrid.DataSource = records;

            // Configure default pivot fields
            pivotGrid.AddField("Plant", PivotArea.RowArea, "Plant / Facility");
            pivotGrid.AddField("Line", PivotArea.RowArea, "Production Line");
            pivotGrid.AddField("Shift", PivotArea.ColumnArea, "Work Shift");
            pivotGrid.AddField("OutputQty", PivotArea.DataArea, "Total Output (PCS)", PivotSummaryType.Sum);
            pivotGrid.AddField("DefectCount", PivotArea.DataArea, "Defect Units", PivotSummaryType.Sum);
            pivotGrid.AddField("YieldRate", PivotArea.DataArea, "Yield %", PivotSummaryType.Average);

            btnResetPivot.Click += (s, e) =>
            {
                pivotGrid.Fields.Clear();
                pivotGrid.AddField("Plant", PivotArea.RowArea, "Plant / Facility");
                pivotGrid.AddField("Line", PivotArea.RowArea, "Production Line");
                pivotGrid.AddField("Shift", PivotArea.ColumnArea, "Work Shift");
                pivotGrid.AddField("OutputQty", PivotArea.DataArea, "Total Output (PCS)", PivotSummaryType.Sum);
                pivotGrid.AddField("DefectCount", PivotArea.DataArea, "Defect Units", PivotSummaryType.Sum);
                pivotGrid.AddField("YieldRate", PivotArea.DataArea, "Yield %", PivotSummaryType.Average);
                pivotGrid.RefreshData();
                ZToastNotification.Info(this, "Pivot fields reset to default cross-tab layout.");
            };

            var card = new ZCard
            {
                Dock = DockStyle.Fill,
                Title = "Production & Quality Cross-Tab OLAP Matrix",
                Subtitle = "Aggregating 1,200 production batches across facilities, lines, and shifts"
            };
            card.ContentPanel.Controls.Add(pivotGrid);

            var spacer = new Panel { Dock = DockStyle.Top, Height = 8, BackColor = Color.Transparent };

            parent.Controls.Add(card);
            parent.Controls.Add(spacer);
            parent.Controls.Add(topToolbar);
            parent.Controls.Add(banner);
        }

        private static List<ManufacturingPivotRecord> GenerateManufacturingPivotData()
        {
            var list = new List<ManufacturingPivotRecord>(1200);
            string[] plants = { "Plant Alpha (Texas)", "Plant Beta (Munich)", "Plant Gamma (Tokyo)" };
            string[] lines = { "Line 01 (SMT)", "Line 02 (THT)", "Line 03 (AOI)", "Line 04 (Final Box)" };
            string[] shifts = { "Morning (06:00-14:00)", "Evening (14:00-22:00)", "Night (22:00-06:00)" };
            string[] families = { "IoT Gateways", "PLC Modules", "Industrial Sensors", "BESS Controllers" };

            var rnd = new Random(42);
            for (int i = 0; i < 1200; i++)
            {
                int outQty = rnd.Next(250, 1500);
                int defects = rnd.Next(0, 12);
                double yieldVal = Math.Round((1.0 - (double)defects / outQty) * 100, 2);
                list.Add(new ManufacturingPivotRecord
                {
                    Plant = plants[rnd.Next(plants.Length)],
                    Line = lines[rnd.Next(lines.Length)],
                    Shift = shifts[rnd.Next(shifts.Length)],
                    ProductFamily = families[rnd.Next(families.Length)],
                    OutputQty = outQty,
                    DefectCount = defects,
                    YieldRate = yieldVal
                });
            }
            return list;
        }

        public sealed class ManufacturingPivotRecord
        {
            public string Plant { get; set; } = "";
            public string Line { get; set; } = "";
            public string Shift { get; set; } = "";
            public string ProductFamily { get; set; } = "";
            public int OutputQty { get; set; }
            public int DefectCount { get; set; }
            public double YieldRate { get; set; }
        }

        public sealed class BomComponentInspection
        {
            [System.ComponentModel.Category("1. Component Information"), System.ComponentModel.Description("Standard engineering part identifier")]
            public string PartNumber { get; set; }

            [System.ComponentModel.Category("1. Component Information"), System.ComponentModel.Description("Full description of the component")]
            public string Description { get; set; }

            [System.ComponentModel.Category("1. Component Information"), System.ComponentModel.Description("Assembly classification level")]
            public string Category { get; set; }

            [System.ComponentModel.Category("2. Procurement & Supply"), System.ComponentModel.Description("Primary approved manufacturing vendor")]
            public string Supplier { get; set; }

            [System.ComponentModel.Category("2. Procurement & Supply"), System.ComponentModel.Description("Standard component unit price in USD")]
            public decimal UnitCost { get; set; }

            [System.ComponentModel.Category("2. Procurement & Supply"), System.ComponentModel.Description("Current available inventory in stock")]
            public int StockQuantity { get; set; }

            [System.ComponentModel.Category("3. Quality & Compliance"), System.ComponentModel.Description("RoHS-3 and REACH environmental compliance")]
            public bool RoHSCompliant { get; set; }

            [System.ComponentModel.Category("3. Quality & Compliance"), System.ComponentModel.Description("Incoming QA audit quality rating score (0.0 to 5.0)")]
            public decimal QualityRating { get; set; }

            [System.ComponentModel.Category("4. Engineering Specs"), System.ComponentModel.Description("Rated operating ambient temperature range")]
            public string OperatingTemp { get; set; }

            public BomComponentInspection(string partNumber, string description, string category, string supplier, decimal unitCost, int stockQty, bool rohs, decimal qualityRating, string operatingTemp)
            {
                PartNumber = partNumber;
                Description = description;
                Category = category;
                Supplier = supplier;
                UnitCost = unitCost;
                StockQuantity = stockQty;
                RoHSCompliant = rohs;
                QualityRating = qualityRating;
                OperatingTemp = operatingTemp;
            }
        }

        private Panel CreateParamBox(string label, decimal initialVal, string unit, decimal step, decimal min, decimal max, int decimals = 1)
        {
            var pnl = new Panel
            {
                Size = new Size(230, 68),
                Margin = new Padding(6)
            };

            var lbl = new Label
            {
                Text = label,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = ZeroTheme.Colors.TextSecondary,
                Location = new Point(0, 2),
                AutoSize = true
            };

            var num = new ZSpinEdit
            {
                Location = new Point(0, 24),
                Width = 220,
                Suffix = unit,
                Step = step,
                MinValue = min,
                MaxValue = max,
                DecimalPlaces = decimals,
                Value = initialVal
            };

            pnl.Controls.Add(lbl);
            pnl.Controls.Add(num);
            return pnl;
        }

        private void CountCheckedNodes(ZeroUI.WinForms.Data.ZTreeNode node, ref int count)
        {
            if (node.CheckState == CheckState.Checked) count++;
            foreach (var child in node.Children)
            {
                CountCheckedNodes(child, ref count);
            }
        }

        private void OpenGlobalSettingsDialog()
        {
            var pnl = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Padding = new Padding(8) };

            int curY = 4;

            // 0. Visual Skin Palette Gallery (Enterprise Skin Manager)
            var lblSkins = new Label
            {
                Text = "Visual Skin Palette (9 Curated Enterprise Palettes):",
                Font = new Font(ZeroUIConfig.DefaultFont.FontFamily, 9.5f, FontStyle.Bold),
                ForeColor = ZeroTheme.Colors.TextPrimary,
                Location = new Point(8, curY),
                Size = new Size(500, 22),
                AutoSize = false
            };
            pnl.Controls.Add(lblSkins);
            curY += 26;

            var skinFlow = new FlowLayoutPanel
            {
                Location = new Point(8, curY),
                Size = new Size(504, 76),
                AutoScroll = false,
                BackColor = Color.Transparent,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };

            var curSkin = ZeroSkinManager.CurrentSkin;
            var skinButtons = new List<ZButton>();
            foreach (var sk in ZeroSkinManager.AvailableSkins)
            {
                var target = sk;
                bool isCur = string.Equals(sk.Name, curSkin.Name, StringComparison.OrdinalIgnoreCase);
                var btnSkin = new ZButton
                {
                    Text = sk.DisplayName,
                    Size = new Size(160, 32),
                    ButtonStyle = isCur ? ZeroButtonStyle.Primary : ZeroButtonStyle.Secondary,
                    Margin = new Padding(2, 2, 4, 4)
                };
                skinButtons.Add(btnSkin);
                btnSkin.Click += (s, e) =>
                {
                    ZeroSkinManager.ApplySkin(target);
                    foreach (var b in skinButtons)
                    {
                        b.ButtonStyle = (b.Text == target.DisplayName) ? ZeroButtonStyle.Primary : ZeroButtonStyle.Secondary;
                        b.Invalidate();
                    }
                    lblSkins.ForeColor = ZeroTheme.Colors.TextPrimary;
                    pnl.Invalidate(true);
                };
                skinFlow.Controls.Add(btnSkin);
            }
            pnl.Controls.Add(skinFlow);
            curY += 84;

            // 1. Global Rounded Corners
            var lblCorners = new Label
            {
                Text = "Corner Radius Style (Global):",
                Font = new Font(ZeroUIConfig.DefaultFont.FontFamily, 9.5f, FontStyle.Bold),
                ForeColor = ZeroTheme.Colors.TextPrimary,
                Location = new Point(8, curY),
                Size = new Size(500, 22),
                AutoSize = false
            };
            pnl.Controls.Add(lblCorners);
            curY += 26;

            var segCorners = new ZSegmented
            {
                Location = new Point(8, curY),
                Size = new Size(504, 36),
                Items = new[] { "Rounded (6px)", "Sharp (0px)", "Pill (12px)" },
                SelectedIndex = ZeroUIConfig.CornerStyle switch
                {
                    ZeroCornerStyle.Rounded => 0,
                    ZeroCornerStyle.Sharp => 1,
                    ZeroCornerStyle.Pill => 2,
                    _ => 0
                }
            };
            pnl.Controls.Add(segCorners);
            curY += 46;

            // 2. Global Font
            var lblFont = new Label
            {
                Text = "Default Typography Font (Global):",
                Font = new Font(ZeroUIConfig.DefaultFont.FontFamily, 9.5f, FontStyle.Bold),
                ForeColor = ZeroTheme.Colors.TextPrimary,
                Location = new Point(8, curY),
                Size = new Size(500, 22),
                AutoSize = false
            };
            pnl.Controls.Add(lblFont);
            curY += 26;

            string[] fonts = new[] { "Segoe UI", "Aptos", "Tahoma", "Consolas" };
            var segFont = new ZSegmented
            {
                Location = new Point(8, curY),
                Size = new Size(504, 36),
                Items = fonts,
                SelectedIndex = ZeroUIConfig.DefaultFont.FontFamily.Name switch
                {
                    "Aptos" => 1,
                    "Tahoma" => 2,
                    "Consolas" => 3,
                    _ => 0
                }
            };
            pnl.Controls.Add(segFont);
            curY += 46;

            // 3. Live Preview Card
            var pnlPreview = new ZCard
            {
                Location = new Point(8, curY),
                Size = new Size(504, 136),
                Title = "Live Component Preview",
                Subtitle = "Dynamically updates across all active controls in real time"
            };
            var previewBtn = new ZButton { Location = new Point(14, 14), Size = new Size(130, 36), Text = "Sample Button", ButtonStyle = ZeroButtonStyle.Primary };
            var previewTag = new ZTagControl { Location = new Point(156, 19), Size = new Size(80, 26), Text = "Active", TagType = TagType.Success };
            var previewSearch = new ZSearchControl { Location = new Point(248, 14), Size = new Size(240, 36), PlaceholderText = "Search preview..." };

            pnlPreview.ContentPanel.Controls.Add(previewBtn);
            pnlPreview.ContentPanel.Controls.Add(previewTag);
            pnlPreview.ContentPanel.Controls.Add(previewSearch);
            pnl.Controls.Add(pnlPreview);

            segCorners.SelectedIndexChanged += (s, e) =>
            {
                switch (segCorners.SelectedIndex)
                {
                    case 0:
                        ZeroUIConfig.CornerStyle = ZeroCornerStyle.Rounded;
                        ZeroUIConfig.DefaultBorderRadius = 6;
                        break;
                    case 1:
                        ZeroUIConfig.CornerStyle = ZeroCornerStyle.Sharp;
                        ZeroUIConfig.DefaultBorderRadius = 0;
                        break;
                    case 2:
                        ZeroUIConfig.CornerStyle = ZeroCornerStyle.Pill;
                        ZeroUIConfig.DefaultBorderRadius = 12;
                        break;
                }
                ZeroUIConfig.NotifyConfigChanged();
                pnlPreview.Invalidate(true);
            };

            segFont.SelectedIndexChanged += (s, e) =>
            {
                string family = segFont.SelectedIndex switch
                {
                    1 => "Aptos",
                    2 => "Tahoma",
                    3 => "Consolas",
                    _ => "Segoe UI"
                };
                ZeroUIConfig.DefaultFont = new Font(family, 9.25f, FontStyle.Regular);
                ZeroUIConfig.NotifyConfigChanged();
                lblCorners.Font = new Font(family, 9.5f, FontStyle.Bold);
                lblFont.Font = new Font(family, 9.5f, FontStyle.Bold);
                pnlPreview.Invalidate(true);
            };

            ZModalDialog.Show(
                this,
                "ZeroUI Global Settings & Customization",
                pnl,
                okText: "Close",
                showCancel: false,
                width: 560,
                height: 560);
        }

    }
}
