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
        private void InitializeMesDashboard()
        {
            _tabMes.BackColor = ZeroTheme.Colors.Background;
            _tabMes.Padding = new Padding(16);
            _tabMes.AutoScroll = true;

            var mainContainer = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = Color.Transparent
            };

            // ALERT BANNER: Line Notification
            var alertBanner = new ZAlertBanner
            {
                Dock = DockStyle.Top,
                Height = 44,
                Severity = ZeroAlertSeverity.Warning,
                Title = "SMT Feeder Alert",
                Message = "Reel BOA472 is running low (18 remaining). Buffer refill suggested before 14:00.",
                IsClosable = true
            };
            var alertSpacer = new Panel { Dock = DockStyle.Top, Height = 8, BackColor = Color.Transparent };

            // TOP ACTION TOOLBAR: Scanner & Live Simulator
            var rowToolbar = new Panel { Dock = DockStyle.Top, Height = 44, BackColor = Color.Transparent, Padding = new Padding(0, 0, 0, 8) };
            
            var statusBadge = new ZStatusBadge
            {
                Location = new Point(4, 8),
                Size = new Size(160, 24),
                Status = ZeroStatusType.Running,
                Text = "Line 01: Running"
            };
            rowToolbar.Controls.Add(statusBadge);

            var barcodeBox = new ZBarcodeScannerBox
            {
                Location = new Point(175, 4),
                Width = 280,
                PlaceholderText = "Scan Barcode (e.g. SN-1030-88)..."
            };
            rowToolbar.Controls.Add(barcodeBox);

            var mesDatePicker = new ZDateEdit
            {
                Location = new Point(465, 4),
                Width = 145,
                Value = DateTime.Today
            };
            mesDatePicker.ValueChanged += (s, e) => ZToastNotification.Info(this, $"Filter date set to: {mesDatePicker.Value:yyyy-MM-dd}");
            rowToolbar.Controls.Add(mesDatePicker);

            var btnSimulateScan = new ZButton
            {
                Text = "⚡ Simulate PLC (+5 Assy, +4 QC, +3 Inward)",
                ButtonStyle = ZeroButtonStyle.Primary,
                Size = new Size(360, 34),
                Location = new Point(620, 4),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold)
            };
            rowToolbar.Controls.Add(btnSimulateScan);


            // ROW 1: Board Info + Shell Info + OEE Gauge
            var row1 = new Panel { Dock = DockStyle.Top, Height = 210, BackColor = Color.Transparent, Padding = new Padding(0, 0, 0, 10) };

            // Card 1A: Board Info (Left Fill)
            var cardBoard = new ZCard
            {
                StepNumber = 1,
                BadgeColor = Color.FromArgb(22, 119, 255),
                Title = "PCBA / Board Information",
                Subtitle = "Partlist Specification: 026MC02RP2.0",
                ActionText = "Dispatch Info: By Status",
                Dock = DockStyle.Fill
            };
            cardBoard.ActionClicked += (s, e) => ZToastNotification.Info(this, "Opening dispatch breakdown by status...");

            var gridBoard = new ZGrid
            {
                Dock = DockStyle.Fill,
                Density = GridDensity.Compact,
                HeaderHeight = 26,
                Font = new Font("Segoe UI", 9f)
            };
            gridBoard.Columns.Add(new ZeroColumn("Part Code", 140, CellAlignment.Left));
            gridBoard.Columns.Add(new ZeroColumn("Partlist Qty", 100, CellAlignment.Right));
            gridBoard.Columns.Add(new ZeroColumn("Raw Stock", 120, CellAlignment.Right));
            gridBoard.Columns.Add(new ZeroColumn("WIP Stock", 120, CellAlignment.Right));
            gridBoard.DataSource = new ZeroUI.Demo.Data.MesBoardSource();
            cardBoard.ContentPanel.Controls.Add(gridBoard);

            // Splitter 1
            var splitR1A = new Panel { Dock = DockStyle.Right, Width = 10, BackColor = Color.Transparent };

            // Card 1B: Shell Info
            var cardShell = new ZCard
            {
                StepNumber = 2,
                BadgeColor = Color.FromArgb(124, 58, 237),
                Title = "Enclosure / Shell Info",
                Dock = DockStyle.Right,
                Width = 230
            };
            var descShell = new ZDescriptions { Dock = DockStyle.Fill, Columns = 1, RowHeight = 26 };
            descShell.Add("Material Request", "Production Schedule", Color.FromArgb(107, 114, 128));
            descShell.Add("Ticket ID", "(Not Created)", Color.FromArgb(156, 163, 175));
            descShell.Add("Status", "--", Color.FromArgb(156, 163, 175));
            cardShell.ContentPanel.Controls.Add(descShell);

            // Splitter 2
            var splitR1B = new Panel { Dock = DockStyle.Right, Width = 10, BackColor = Color.Transparent };

            // Card 1C: OEE Gauge Meter
            var cardGauge = new ZCard
            {
                StepNumber = null,
                Title = "Line OEE Index",
                Dock = DockStyle.Right,
                Width = 145
            };
            var gaugeOee = new ZCircularGauge
            {
                Dock = DockStyle.Fill,
                Value = 88.5f,
                Title = "OEE Efficiency",
                GaugeColor = Color.FromArgb(16, 185, 129)
            };
            cardGauge.ContentPanel.Controls.Add(gaugeOee);

            row1.Controls.Add(cardBoard);
            row1.Controls.Add(splitR1A);
            row1.Controls.Add(cardShell);
            row1.Controls.Add(splitR1B);
            row1.Controls.Add(cardGauge);

            // ROW 2: Production Line Workflow (ZeroSteps)
            var row2 = new Panel { Dock = DockStyle.Top, Height = 125, BackColor = Color.Transparent, Padding = new Padding(0, 0, 0, 10) };


            var cardSteps = new ZCard
            {
                StepNumber = 3,
                BadgeColor = Color.FromArgb(22, 119, 255),
                Title = "Production Line Workflow Steps",
                Dock = DockStyle.Fill
            };

            _mesSteps = new ZStepsControl { Dock = DockStyle.Fill };
            _mesSteps.SetSteps(new[]
            {
                new StepsControlItem { Key = "ASSY", Title = "Assembly Line", Quantity = 0, Timestamp = "--", Status = StepsControlStatus.InProgress, Glyph = StepsControlGlyph.Gear },
                new StepsControlItem { Key = "QC", Title = "QC Inspection", Quantity = 0, Timestamp = "--", Status = StepsControlStatus.Completed, Glyph = StepsControlGlyph.Checkmark },
                new StepsControlItem { Key = "WH", Title = "Finished Goods Inward", Quantity = 0, Timestamp = "--", Status = StepsControlStatus.Waiting, Glyph = StepsControlGlyph.Warehouse }
            });

            _mesSteps.StepClicked += (s, e) =>
            {
                ZToastNotification.Info(this, $"Selected Stage: {e.Step.Title} | Current Qty: {e.Step.Quantity:N0}");
            };

            cardSteps.ContentPanel.Controls.Add(_mesSteps);
            row2.Controls.Add(cardSteps);

            // ROW 3: Summary + Product Specs + Timeline Lot Tracking
            var row3 = new Panel { Dock = DockStyle.Top, Height = 180, BackColor = Color.Transparent, Padding = new Padding(0, 0, 0, 10) };

            // Card 3A: Summary
            var cardSummary = new ZCard
            {
                StepNumber = 4,
                BadgeColor = Color.FromArgb(22, 119, 255),
                Title = "Production Summary",
                Dock = DockStyle.Left,
                Width = 340
            };
            var descSummary = new ZDescriptions { Dock = DockStyle.Fill, Columns = 1, RowHeight = 28 };
            descSummary.Add("Target / Actual Inward", "100 / 0", Color.FromArgb(17, 24, 39));
            descSummary.Add("Delayed", "No", Color.FromArgb(22, 163, 74), isHighlighted: true);
            descSummary.Add("Root Cause", "--", Color.FromArgb(107, 114, 128));
            cardSummary.ContentPanel.Controls.Add(descSummary);

            var splitR3A = new Panel { Dock = DockStyle.Left, Width = 10, BackColor = Color.Transparent };

            // Card 3B: Product Specifications
            var cardProduct = new ZCard
            {
                StepNumber = null,
                Title = "Product Specifications",
                Dock = DockStyle.Left,
                Width = 320
            };
            var descProduct = new ZDescriptions { Dock = DockStyle.Fill, Columns = 1, RowHeight = 28 };
            descProduct.Add("Part Number", "1030MAX001", Color.FromArgb(17, 24, 39));
            descProduct.Add("Model Name", "B1030 MAX", Color.FromArgb(17, 24, 39));
            descProduct.Add("BOM / Partlist", "026MC02RP2.0", Color.FromArgb(79, 70, 229));
            cardProduct.ContentPanel.Controls.Add(descProduct);

            var splitR3B = new Panel { Dock = DockStyle.Left, Width = 10, BackColor = Color.Transparent };

            // Card 3C: Vertical Lot Tracking Timeline
            var cardTimeline = new ZCard
            {
                StepNumber = null,
                Title = "Lot Genealogy & Traceability",
                Dock = DockStyle.Fill
            };
            var timeline = new ZTimeline { Dock = DockStyle.Fill, ItemSpacing = 40 };
            timeline.Add("Raw Material Inward", "07:30", "Lot BOA437 & BOA541 OQC Verified", TimelineStatus.Completed);
            timeline.Add("SMT Feeder Load", "08:15", "420 chips picked and placed", TimelineStatus.Completed);
            timeline.Add("Wave Solder & Assy", "09:40", "Assembly Line 01 in progress", TimelineStatus.InProgress);
            cardTimeline.ContentPanel.Controls.Add(timeline);

            row3.Controls.Add(cardTimeline);
            row3.Controls.Add(splitR3B);
            row3.Controls.Add(cardProduct);
            row3.Controls.Add(splitR3A);
            row3.Controls.Add(cardSummary);

            // Simulation Logic
            int simAssy = 0;
            int simQc = 0;
            int simWh = 0;

            ZSevenSegment? segOutput = null;
            ZLinearGauge? gaugePressure = null;

            void ProcessScan(string barcode)
            {
                simAssy += 1;
                if (simAssy >= 2) simQc += 1;
                if (simQc >= 2) simWh += 1;

                string now = DateTime.Now.ToString("HH:mm:ss");
                _mesSteps.UpdateStep("ASSY", simAssy, now, StepsControlStatus.Completed);
                _mesSteps.UpdateStep("QC", simQc, now, StepsControlStatus.InProgress);
                _mesSteps.UpdateStep("WH", simWh, now, simWh > 0 ? StepsControlStatus.InProgress : StepsControlStatus.Waiting);

                descSummary.SetValue("Target / Actual Inward", $"100 / {simWh}", Color.FromArgb(17, 24, 39));
                timeline.Add($"Barcode {barcode}", now, "Station scan verified", TimelineStatus.Completed);
                if (segOutput != null) segOutput.Value = (1420 + simWh).ToString("D6");
                if (gaugePressure != null) gaugePressure.Value = 72.5f + (simWh % 12);
                ZToastNotification.Success(this, $"Scanned: {barcode} | Assembly: {simAssy}, Inward: {simWh}");
            }

            barcodeBox.BarcodeScanned += (s, e) => ProcessScan(e.Barcode);

            btnSimulateScan.Click += (s, e) =>
            {
                simAssy += 5;
                if (simAssy >= 5) simQc += 4;
                if (simQc >= 4) simWh += 3;

                string now = DateTime.Now.ToString("HH:mm:ss");
                _mesSteps.UpdateStep("ASSY", simAssy, now, StepsControlStatus.Completed);
                _mesSteps.UpdateStep("QC", simQc, now, StepsControlStatus.InProgress);
                _mesSteps.UpdateStep("WH", simWh, now, simWh > 0 ? StepsControlStatus.InProgress : StepsControlStatus.Waiting);

                descSummary.SetValue("Target / Actual Inward", $"100 / {simWh}", Color.FromArgb(17, 24, 39));
                timeline.Add("PLC Signal Batch", now, $"Batch sync completed (+{simWh} units)", TimelineStatus.Completed);
                if (segOutput != null) segOutput.Value = (1420 + simWh).ToString("D6");
                if (gaugePressure != null) gaugePressure.Value = 72.5f + (simWh % 12);
                ZToastNotification.Success(this, $"PLC Signal: Assembly: {simAssy}, QC: {simQc}, Inward: {simWh}");
            };


            // ROW 4: SCADA Telemetry & Industrial Andon Control
            var row4 = new Panel { Dock = DockStyle.Top, Height = 175, BackColor = Color.Transparent, Padding = new Padding(0, 0, 0, 10) };

            // Card 4A: Andon Signal Tower Light
            var cardAndon = new ZCard
            {
                StepNumber = null,
                Title = "Andon Tower Light (SCADA Signal)",
                Dock = DockStyle.Left,
                Width = 280
            };

            var andonTower = new ZLedTower
            {
                Location = new Point(14, 6),
                Size = new Size(54, 120),
                RedLight = LedState.Off,
                AmberLight = LedState.Off,
                GreenLight = LedState.On,
                BlueLight = LedState.Off
            };
            cardAndon.ContentPanel.Controls.Add(andonTower);

            var btnAndonRun = new ZButton
            {
                Text = "▶ Running",
                ButtonStyle = ZeroButtonStyle.Success,
                Location = new Point(80, 8),
                Size = new Size(130, 26)
            };
            btnAndonRun.Click += (s, e) =>
            {
                andonTower.SetStatus(running: true, warning: false, alarm: false);
                statusBadge.Status = ZeroStatusType.Running;
                statusBadge.Text = "Line 01: Running";
                ZToastNotification.Success(this, "SCADA: Production line switched to RUNNING (Green light on)");
            };
            cardAndon.ContentPanel.Controls.Add(btnAndonRun);

            var btnAndonWarn = new ZButton
            {
                Text = "⚠ Warning",
                ButtonStyle = ZeroButtonStyle.Secondary,
                Location = new Point(80, 38),
                Size = new Size(130, 26)
            };
            btnAndonWarn.Click += (s, e) =>
            {
                andonTower.SetStatus(running: false, warning: true, alarm: false);
                statusBadge.Status = ZeroStatusType.Idle;
                statusBadge.Text = "Line 01: Low Feeder Alert";
                ZToastNotification.Warning(this, "SCADA: SMT Feeder low stock alert (Amber light on)");
            };
            cardAndon.ContentPanel.Controls.Add(btnAndonWarn);

            var btnAndonAlarm = new ZButton
            {
                Text = "⛔ E-Stop Alarm",
                ButtonStyle = ZeroButtonStyle.Danger,
                Location = new Point(80, 68),
                Size = new Size(130, 26)
            };
            btnAndonAlarm.Click += (s, e) =>
            {
                andonTower.SetStatus(running: false, warning: false, alarm: true);
                statusBadge.Status = ZeroStatusType.Alarm;
                statusBadge.Text = "Line 01: EMERGENCY STOP";
                ZToastNotification.Error(this, "SCADA: Emergency Stop E-STOP triggered! Red light blinking 2Hz!");
            };
            cardAndon.ContentPanel.Controls.Add(btnAndonAlarm);

            var splitR4A = new Panel { Dock = DockStyle.Left, Width = 10, BackColor = Color.Transparent };

            // Card 4B: Industrial 7-Segment Digital Readouts
            var cardLed = new ZCard
            {
                StepNumber = null,
                Title = "7-Segment Industrial LED (Takt & Output)",
                Dock = DockStyle.Left,
                Width = 365
            };

            var lblTakt = new Label { Text = "Target Takt Time (sec):", Location = new Point(10, 4), AutoSize = true, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            var segTakt = new ZSevenSegment
            {
                Location = new Point(10, 20),
                Size = new Size(340, 34),
                DigitCount = 5,
                Value = "00:28",
                ColorPreset = SevenSegmentColorPreset.NeonCyan,
                BlinkColon = true,
                SlantAngle = 7f,
                Unit = "s"
            };

            var lblActual = new Label { Text = "Actual Batch Output (pcs):", Location = new Point(10, 56), AutoSize = true, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            segOutput = new ZSevenSegment
            {
                Location = new Point(10, 72),
                Size = new Size(340, 34),
                DigitCount = 6,
                Value = "001420",
                ColorPreset = SevenSegmentColorPreset.NeonEmerald,
                LeadingZeroMode = LeadingZeroDisplayMode.DimmedGhost,
                SlantAngle = 7f,
                Unit = "pcs"
            };

            // Interactive options toolbar to demo advanced LED options
            var btnCycleColor = new ZButton
            {
                Text = "🎨 LED Color",
                ButtonStyle = ZeroButtonStyle.Secondary,
                Location = new Point(10, 110),
                Size = new Size(95, 24)
            };
            int colorIndex = 0;
            var presets = new[]
            {
                SevenSegmentColorPreset.NeonCyan,
                SevenSegmentColorPreset.NeonEmerald,
                SevenSegmentColorPreset.NeonAmber,
                SevenSegmentColorPreset.NeonRed,
                SevenSegmentColorPreset.CrispWhite,
                SevenSegmentColorPreset.UltraViolet
            };
            btnCycleColor.Click += (s, e) =>
            {
                colorIndex = (colorIndex + 1) % presets.Length;
                segOutput.ColorPreset = presets[colorIndex];
                ZToastNotification.Info(this, $"LED Display: Switched theme {presets[colorIndex]}");
            };

            var btnToggleSlant = new ZButton
            {
                Text = "📐 Slanted 7°",
                ButtonStyle = ZeroButtonStyle.Secondary,
                Location = new Point(110, 110),
                Size = new Size(105, 24)
            };
            btnToggleSlant.Click += (s, e) =>
            {
                if (segOutput.SlantAngle > 0)
                {
                    segTakt.SlantAngle = 0f;
                    segOutput.SlantAngle = 0f;
                    btnToggleSlant.Text = "📐 Vertical 0°";
                    ZToastNotification.Info(this, "LED Display: Switched to 0° vertical mode");
                }
                else
                {
                    segTakt.SlantAngle = 7f;
                    segOutput.SlantAngle = 7f;
                    btnToggleSlant.Text = "📐 Slanted 7°";
                    ZToastNotification.Info(this, "LED Display: Switched to 7° italic mode");
                }
            };

            var btnCycleMsg = new ZButton
            {
                Text = "⚡ SCADA Text",
                ButtonStyle = ZeroButtonStyle.Secondary,
                Location = new Point(220, 110),
                Size = new Size(130, 24)
            };
            int msgIndex = 0;
            var sampleMsgs = new[]
            {
                ("001420", SevenSegmentColorPreset.NeonEmerald, false),
                ("1248.5", SevenSegmentColorPreset.NeonCyan, false),
                ("COOL", SevenSegmentColorPreset.NeonCyan, false),
                ("ALARM", SevenSegmentColorPreset.NeonRed, true),
                ("PASS", SevenSegmentColorPreset.NeonEmerald, false),
                ("P-01", SevenSegmentColorPreset.NeonAmber, false)
            };
            btnCycleMsg.Click += (s, e) =>
            {
                msgIndex = (msgIndex + 1) % sampleMsgs.Length;
                var sample = sampleMsgs[msgIndex];
                segOutput.Value = sample.Item1;
                segOutput.ColorPreset = sample.Item2;
                segOutput.Blink = sample.Item3;
                ZToastNotification.Success(this, $"LED Display: {sample.Item1}");
            };

            cardLed.ContentPanel.Controls.Add(lblTakt);
            cardLed.ContentPanel.Controls.Add(segTakt);
            cardLed.ContentPanel.Controls.Add(lblActual);
            cardLed.ContentPanel.Controls.Add(segOutput);
            cardLed.ContentPanel.Controls.Add(btnCycleColor);
            cardLed.ContentPanel.Controls.Add(btnToggleSlant);
            cardLed.ContentPanel.Controls.Add(btnCycleMsg);

            var splitR4B = new Panel { Dock = DockStyle.Left, Width = 10, BackColor = Color.Transparent };

            // Card 4C: Linear Gauges (Hydraulic Pressure & Oven Temp)
            var cardSensors = new ZCard
            {
                StepNumber = null,
                Title = "Hydraulic Pressure & Temperature (SCADA Telemetry)",
                Dock = DockStyle.Fill
            };

            gaugePressure = new ZLinearGauge
            {
                Location = new Point(12, 4),
                Size = new Size(260, 50),
                Title = "Hydraulic Clamp Pressure",

                Unit = "Bar",
                Minimum = 0,
                Maximum = 120,
                Value = 72.5f,
                WarningThreshold = 85,
                CriticalThreshold = 105
            };

            var gaugeTemp = new ZLinearGauge
            {
                Location = new Point(285, 4),
                Size = new Size(260, 50),
                Title = "SMT Reflow Oven Temp (Zone 3)",
                Unit = "°C",
                Minimum = 50,
                Maximum = 300,
                Value = 245.0f,
                WarningThreshold = 265,
                CriticalThreshold = 285
            };

            cardSensors.ContentPanel.Controls.Add(gaugePressure);
            cardSensors.ContentPanel.Controls.Add(gaugeTemp);

            row4.Controls.Add(cardSensors);
            row4.Controls.Add(splitR4B);
            row4.Controls.Add(cardLed);
            row4.Controls.Add(splitR4A);
            row4.Controls.Add(cardAndon);

            // Assemble top-to-bottom layout
            mainContainer.Controls.Add(row4);
            mainContainer.Controls.Add(row3);
            mainContainer.Controls.Add(row2);
            mainContainer.Controls.Add(row1);
            mainContainer.Controls.Add(rowToolbar);
            mainContainer.Controls.Add(alertSpacer);
            mainContainer.Controls.Add(alertBanner);

            alertBanner.BringToFront();
            alertSpacer.BringToFront();
            rowToolbar.BringToFront();
            row1.BringToFront();
            row2.BringToFront();
            row3.BringToFront();
            row4.BringToFront();

            _tabMes.Controls.Add(mainContainer);
        }

        private void InitializeProcessCards(TabPageEx parentTab)
        {
            var mainContainer = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = ZeroTheme.Colors.Background,
                Padding = new Padding(16)
            };

            var banner = new ZAlertBanner
            {
                Dock = DockStyle.Top,
                Severity = ZeroAlertSeverity.Info,
                Title = "📋 Manufacturing Execution System (MES) & MOP Process Cards",
                Message = "All-in-one Single HWND Step Process Cards: ZGridCard (Partlist & Stock Availability Grid) and ZWorkflowCard (Production Line Workflow Pipeline).",
                Height = 62
            };
            var bannerSpacer = new Panel { Dock = DockStyle.Top, Height = 12, BackColor = Color.Transparent };

            // Card 1: ZeroGridCard (Step 1: Board Information)
            var cardGrid = new ZGridCard
            {
                Dock = DockStyle.Top,
                Height = 250,
                StepNumber = 1,
                Title = "PCBA / Board Information",
                Subtitle = "Partlist Specification: 026MC02RP2.0",
                StatusTag = "5 Items • In Stock",
                FooterText = "Dispatch Breakdown: By Status",
                SummaryText = "Total Raw Stock: 1,386 pcs"
            };

            cardGrid.AddColumn("Part Code", 140, HorizontalAlignment.Left);
            cardGrid.AddColumn("Partlist Qty", 100, HorizontalAlignment.Right);
            cardGrid.AddColumn("Raw Stock", 130, HorizontalAlignment.Right, isAlertZero: true);
            cardGrid.AddColumn("WIP Stock", 120, HorizontalAlignment.Right);

            cardGrid.AddRow("BOA437", 1, 347, 0);
            cardGrid.AddRow("BOA472", 0, 18, 0);
            cardGrid.AddRow("BOA536", 1, 4, 0);
            cardGrid.AddRow("BOA541", 1, 1017, 0);
            cardGrid.AddRow("BOA602", 2, 0, 0); // Out of stock alert row!

            cardGrid.FooterClicked += (s, e) =>
            {
                ZToastNotification.Info(this, "Opening material dispatch details by work order status!");
            };

            var spacerCards = new Panel { Dock = DockStyle.Top, Height = 14, BackColor = Color.Transparent };

            // Card 2: ZeroWorkflowCard (Step 3: Production Line Workflow)
            var cardWorkflow = new ZWorkflowCard
            {
                Dock = DockStyle.Top,
                Height = 160,
                StepNumber = 3,
                Title = "Production Line Workflow Pipeline",
                Subtitle = "SMT Line 01 • Work Order MO-20260901",
                StatusTag = "In Operation (2/3 Completed)",
                StatusTagColor = Color.FromArgb(16, 185, 129),
                FooterText = "Click stage node to inspect details or advance workflow step"
            };

            cardWorkflow.AddStage("assembly", "Assembly Line", 1250, "17:10", StepsControlStatus.Completed, StepsControlGlyph.Gear);
            cardWorkflow.AddStage("qc", "QC Inspection", 1242, "17:15", StepsControlStatus.InProgress, StepsControlGlyph.Checkmark);
            cardWorkflow.AddStage("inward", "Finished Goods Inward", 0, "--", StepsControlStatus.Waiting, StepsControlGlyph.Warehouse);

            cardWorkflow.StageClicked += (s, ev) =>
            {
                ZToastNotification.Success(this, $"Selected Stage: {ev.Stage.Title} (Qty: {ev.Stage.Quantity:N0})");
            };

            mainContainer.Controls.Add(cardWorkflow);
            mainContainer.Controls.Add(spacerCards);
            mainContainer.Controls.Add(cardGrid);
            mainContainer.Controls.Add(bannerSpacer);
            mainContainer.Controls.Add(banner);

            banner.BringToFront();
            bannerSpacer.BringToFront();
            cardGrid.BringToFront();
            spacerCards.BringToFront();
            cardWorkflow.BringToFront();

            parentTab.Controls.Add(mainContainer);
        }

    }
}
