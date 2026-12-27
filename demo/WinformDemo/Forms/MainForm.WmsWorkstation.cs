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
        private void InitializeWmsCenter()
        {
            var mainContainer = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = ZeroTheme.Colors.Background,
                Padding = new Padding(16)
            };

            // 0. Alert Banner
            var banner = new ZAlertBanner
            {
                Dock = DockStyle.Top,
                Severity = ZeroAlertSeverity.Success,
                Title = "📦 WMS & Quality Inspection Center — Smart Warehouse & Six Sigma QC",
                Message = "Integrated 2D Smart Warehouse Storage Rack (ZWarehouseRack), 3D Industrial Tank (ZTank3D), SPC X-Bar Chart (ZSpcChart), and Electronic Kanban Dispatching Board (ZKanbanBoard).",
                Height = 62
            };
            var bannerSpacer = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = Color.Transparent };

            // ROW 1: Smart Warehouse Storage Rack (ZWarehouseRack) + Industrial 3D Fluid Tank (ZTank3D)
            var row1 = new Panel { Dock = DockStyle.Top, Height = 310, BackColor = Color.Transparent, Padding = new Padding(0, 0, 0, 10) };

            // Card 1A: Warehouse Rack
            var cardRack = new ZCard
            {
                StepNumber = null,
                Title = "SMT Reel Storage Rack — Row A (Bay 01..05 x Level 01..04)",
                Dock = DockStyle.Left,
                Width = 560
            };

            var rack = new ZWarehouseRack
            {
                Dock = DockStyle.Fill,
                Bays = 5,
                Levels = 4,
                RackTitle = "SMT Reel Rack A (A-01-01 to A-05-04)"
            };
            cardRack.ContentPanel.Controls.Add(rack);

            var rackToolbar = new Panel { Dock = DockStyle.Bottom, Height = 36, BackColor = Color.FromArgb(15, 23, 42), Padding = new Padding(6, 4, 6, 4) };
            var btnAddReel = new ZButton
            {
                Text = "📦 Add SMT Reel to Bin A-02-03",
                ButtonStyle = ZeroButtonStyle.Success,
                Dock = DockStyle.Left,
                Width = 230
            };
            var btnLockQc = new ZButton
            {
                Text = "🔒 Lock Batch (QC Hold)",
                ButtonStyle = ZeroButtonStyle.Danger,
                Dock = DockStyle.Left,
                Width = 160
            };
            rackToolbar.Controls.Add(btnLockQc);
            rackToolbar.Controls.Add(btnAddReel);
            cardRack.ContentPanel.Controls.Add(rackToolbar);

            var split1 = new Panel { Dock = DockStyle.Left, Width = 12, BackColor = Color.Transparent };

            // Card 1B: Industrial 3D Tank
            var cardTank = new ZCard
            {
                StepNumber = null,
                Title = "Solvent Storage Tank TK-01 (10,000L)",
                Dock = DockStyle.Fill
            };

            var tank = new ZTank3D
            {
                Dock = DockStyle.Left,
                Width = 190,
                CapacityLiters = 10000f,
                CurrentLevelLiters = 6850f,
                TankName = "IPA Tank TK-01",
                FluidName = "IPA Solution 99.7%"
            };

            var tankControls = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10, 30, 10, 10) };
            var btnPumpIn = new ZButton
            {
                Text = "🔼 Pump In (+1,000L)",
                ButtonStyle = ZeroButtonStyle.Primary,
                Dock = DockStyle.Top,
                Height = 36
            };
            var tankSpacer1 = new Panel { Dock = DockStyle.Top, Height = 8, BackColor = Color.Transparent };
            var btnDrainOut = new ZButton
            {
                Text = "🔽 Drain Out (-1,000L)",
                ButtonStyle = ZeroButtonStyle.Secondary,
                Dock = DockStyle.Top,
                Height = 36
            };
            tankControls.Controls.Add(btnDrainOut);
            tankControls.Controls.Add(tankSpacer1);
            tankControls.Controls.Add(btnPumpIn);

            cardTank.ContentPanel.Controls.Add(tankControls);
            cardTank.ContentPanel.Controls.Add(tank);
            tank.SendToBack();

            row1.Controls.Add(cardTank);
            row1.Controls.Add(split1);
            row1.Controls.Add(cardRack);

            // ROW 2: Statistical Process Control (ZSpcChart) + Electronic Kanban Board (ZKanbanBoard)
            var row2 = new Panel { Dock = DockStyle.Top, Height = 280, BackColor = Color.Transparent, Padding = new Padding(0, 0, 0, 10) };

            // Card 2A: SPC Chart
            var cardSpc = new ZCard
            {
                StepNumber = null,
                Title = "SPC X-Bar Statistical Process Control (CNC Tolerance)",
                Dock = DockStyle.Left,
                Width = 560
            };

            var spcChart = new ZSpcChart
            {
                Dock = DockStyle.Fill,
                NominalTarget = 12.000f,
                USL = 12.020f,
                LSL = 11.980f,
                Title = "SPC X-Bar: CNC Dowel Pin Diameter (12.000 ± 0.020 mm)"
            };
            cardSpc.ContentPanel.Controls.Add(spcChart);

            var spcToolbar = new Panel { Dock = DockStyle.Bottom, Height = 32, BackColor = Color.FromArgb(15, 23, 42), Padding = new Padding(6, 4, 6, 4) };
            var btnAddSample = new ZButton
            {
                Text = "📏 Measure Sample (Add Subgroup)",
                ButtonStyle = ZeroButtonStyle.Success,
                Dock = DockStyle.Left,
                Width = 200
            };
            var btnSpikeSpc = new ZButton
            {
                Text = "⚠ Simulate 3-Sigma Outlier",
                ButtonStyle = ZeroButtonStyle.Danger,
                Dock = DockStyle.Left,
                Width = 190
            };
            spcToolbar.Controls.Add(btnSpikeSpc);
            spcToolbar.Controls.Add(btnAddSample);
            cardSpc.ContentPanel.Controls.Add(spcToolbar);

            var split2 = new Panel { Dock = DockStyle.Left, Width = 12, BackColor = Color.Transparent };

            // Card 2B: Kanban Board
            var cardKanban = new ZCard
            {
                StepNumber = null,
                Title = "Electronic Kanban Dispatching Board — SMT Line (WIP Limit)",
                Dock = DockStyle.Fill
            };

            var kanban = new ZKanbanBoard
            {
                Dock = DockStyle.Fill
            };
            cardKanban.ContentPanel.Controls.Add(kanban);

            row2.Controls.Add(cardKanban);
            row2.Controls.Add(split2);
            row2.Controls.Add(cardSpc);

            // Wire Events
            rack.BinClicked += (s, e) =>
            {
                var b = e.Bin;
                string info = $"Location {b.BinCode}: {b.Status} | SKU: {(string.IsNullOrEmpty(b.Sku) ? "(Empty)" : b.Sku)} | Qty: {b.CurrentQty:N0} PCS | Lot: {b.LotNumber}";
                if (b.Status == BinOccupancyStatus.Quarantine)
                    ZToastNotification.Error(this, $"[QC HOLD WARNING] {info}");
                else if (b.Status == BinOccupancyStatus.Full)
                    ZToastNotification.Success(this, $"[BIN OCCUPIED] {info}");
                else
                    ZToastNotification.Info(this, $"[BIN DETAILS] {info}");
            };

            btnAddReel.Click += (s, e) =>
            {
                rack.SetBin(3, 2, BinOccupancyStatus.Full, "IC-MCU-STM32", "STM32F407VGT6", "LOT-20260903-NEW", 2000);
                ZToastNotification.Success(this, "Added 2,000 PCS STM32 to bin A-02-03!");
            };

            btnLockQc.Click += (s, e) =>
            {
                rack.SetBin(2, 4, BinOccupancyStatus.Quarantine, "SMD-CAP-0805", "Ceramic Cap 10uF", "LOT-20260815-HOLD", 800);
                ZToastNotification.Error(this, "Quarantined bin A-04-02 for QA reinspection!");
            };

            btnPumpIn.Click += (s, e) =>
            {
                tank.CurrentLevelLiters = Math.Min(tank.CapacityLiters, tank.CurrentLevelLiters + 1000f);
                if (tank.AlarmState == TankAlarmState.HighOverflow)
                    ZToastNotification.Error(this, $"OVERFLOW ALARM: Tank level reached {tank.Percentage:F1}% (>90%)!");
                else
                    ZToastNotification.Success(this, $"Pump In successful: {tank.CurrentLevelLiters:N0} L ({tank.Percentage:F1}%)");
            };

            btnDrainOut.Click += (s, e) =>
            {
                tank.CurrentLevelLiters = Math.Max(0f, tank.CurrentLevelLiters - 1000f);
                if (tank.AlarmState == TankAlarmState.LowLevel)
                    ZToastNotification.Warning(this, $"LOW LEVEL ALARM: Tank level down to {tank.Percentage:F1}% (<15%)!");
                else
                    ZToastNotification.Info(this, $"Drain Out successful: {tank.CurrentLevelLiters:N0} L ({tank.Percentage:F1}%)");
            };

            var rand = new Random();
            btnAddSample.Click += (s, e) =>
            {
                float val = 12.000f + (float)(rand.NextDouble() * 0.010 - 0.005);
                spcChart.AddSample(val);
                ZToastNotification.Success(this, $"Measured new sample: {val:F3} mm (In Control)");
            };

            btnSpikeSpc.Click += (s, e) =>
            {
                float spike = 12.028f;
                spcChart.AddSample(spike, "CNC Tool Drift");
                ZToastNotification.Error(this, $"SPC ALARM: Sample {spike:F3} mm breached Upper Control Limit (UCL: {spcChart.UCL:F3} mm)!");
            };

            kanban.CardClicked += (s, e) =>
            {
                kanban.MoveCardNext(e.Card);
                ZToastNotification.Info(this, $"Kanban: Work Order {e.Card.OrderNo} ({e.Card.ProductName}) dispatched to next stage!");
            };

            // Assemble top-to-bottom layout
            mainContainer.Controls.Add(row2);
            mainContainer.Controls.Add(row1);
            mainContainer.Controls.Add(bannerSpacer);
            mainContainer.Controls.Add(banner);

            banner.BringToFront();
            bannerSpacer.BringToFront();
            row1.BringToFront();
            row2.BringToFront();

            _tabWms.Controls.Add(mainContainer);
        }

        private void InitializeWarehouseWorkstation()
        {
            // 1. Receiving & Barcode Workstation Tab (_tabWhBarcode)
            var panelBarcode = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = ZeroTheme.Colors.Background,
                Padding = new Padding(16)
            };

            var bannerWh = new ZAlertBanner
            {
                Dock = DockStyle.Top,
                Severity = ZeroAlertSeverity.Info,
                Title = "Warehouse & Logistics Workstation — USB Wedge Barcode Scanner & Real-Time Stock",
                Message = "Hardware wedge scanner auto-detection (<35ms timing delta), duplicate scan suppression, instant 1-way stock updates, and batch traceability tree.",
                Height = 62
            };
            var bannerSpacer = new Panel { Dock = DockStyle.Top, Height = 12, BackColor = Color.Transparent };

            // Row 1: Barcode Scan Control + Inventory Card
            var row1 = new Panel { Dock = DockStyle.Top, Height = 200, BackColor = Color.Transparent, Padding = new Padding(0, 0, 0, 12) };

            var scanControl = new ZBarcodeScan
            {
                Dock = DockStyle.Left,
                Width = 440
            };

            var splitWh1 = new Panel { Dock = DockStyle.Left, Width = 16, BackColor = Color.Transparent };

            var inventoryCard = new ZInventoryCard
            {
                Dock = DockStyle.Left,
                Width = 360
            };

            row1.Controls.Add(inventoryCard);
            row1.Controls.Add(splitWh1);
            row1.Controls.Add(scanControl);

            // Row 2: Stock Movement Timeline
            var row2 = new Panel { Dock = DockStyle.Top, Height = 290, BackColor = Color.Transparent };
            var timeline = new ZStockMovementTimeline
            {
                Dock = DockStyle.Fill
            };
            row2.Controls.Add(timeline);

            // Interactive Event Link: Scanning a barcode updates inventory card and adds a trace node
            scanControl.BarcodeScanned += (s, ev) =>
            {
                var result = ev.Result;
                inventoryCard.ProductCode = string.IsNullOrEmpty(result.ProductCode) ? result.RawBarcode : result.ProductCode;
                inventoryCard.AvailableQuantity += result.Quantity;

                var trace = timeline.CollectData();
                trace.Nodes.Add(new StockMovementNode
                {
                    Id = $"N{trace.Nodes.Count + 1}",
                    Type = StockMovementType.Inward,
                    Title = "BARCODE RECEIPT",
                    ReferenceNo = string.IsNullOrEmpty(result.LotNumber) ? "AUTO-RCV" : result.LotNumber,
                    Quantity = result.Quantity,
                    Timestamp = DateTime.Now,
                    DestinationOrSource = result.IsHardwareScanner ? "USB Hardware Scanner" : "Manual Station"
                });
                timeline.Populate(trace);

                ZToastNotification.Success(this, $"Scanned {inventoryCard.ProductCode}: +{result.Quantity:N0} pcs (Lot: {result.LotNumber})");
            };

            panelBarcode.Controls.Add(row2);
            panelBarcode.Controls.Add(row1);
            panelBarcode.Controls.Add(bannerSpacer);
            panelBarcode.Controls.Add(bannerWh);

            bannerWh.BringToFront();
            bannerSpacer.BringToFront();
            row1.BringToFront();
            row2.BringToFront();

            _tabWhBarcode.Controls.Add(panelBarcode);

            // 2. FIFO / FEFO Lot Allocation Tab (_tabWhLot)
            var panelLot = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = ZeroTheme.Colors.Background,
                Padding = new Padding(16)
            };

            var bannerLot = new ZAlertBanner
            {
                Dock = DockStyle.Top,
                Severity = ZeroAlertSeverity.Warning,
                Title = "Automated Lot Allocation Engine — FIFO & FEFO Strategies",
                Message = "Automated lot allocation across manufacturing batches. Auto-lockouts for Quarantine and Expired batches prevent dispatch errors.",
                Height = 62
            };
            var lotSpacer = new Panel { Dock = DockStyle.Top, Height = 12, BackColor = Color.Transparent };

            var lotSelector = new ZLotSelector
            {
                Dock = DockStyle.Top,
                Height = 320,
                RequiredQuantity = 800
            };

            var lotActions = new Panel { Dock = DockStyle.Top, Height = 44, BackColor = Color.Transparent, Padding = new Padding(0, 10, 0, 0) };
            var btnConfirmAlloc = new ZButton
            {
                Text = "✓ Confirm Lot Allocation",
                ButtonStyle = ZeroButtonStyle.Primary,
                Dock = DockStyle.Left,
                Width = 200
            };
            btnConfirmAlloc.Click += (s, e) =>
            {
                var selected = lotSelector.CollectSelectedLots();
                decimal total = 0;
                foreach (var l in selected) total += l.AllocatedQuantity;
                ZToastNotification.Success(this, $"Confirmed allocation of {total:N0} units across {selected.Count} batches!");
            };

            var btnResetAlloc = new ZButton
            {
                Text = "🔄 Reset Allocation",
                ButtonStyle = ZeroButtonStyle.Secondary,
                Dock = DockStyle.Left,
                Width = 150
            };
            btnResetAlloc.Click += (s, e) =>
            {
                lotSelector.AutoAllocate(800, LotAllocationStrategy.FIFO);
                ZToastNotification.Info(this, "Reset lot allocation to default FIFO.");
            };

            var splitLot = new Panel { Dock = DockStyle.Left, Width = 10, BackColor = Color.Transparent };
            lotActions.Controls.Add(btnResetAlloc);
            lotActions.Controls.Add(splitLot);
            lotActions.Controls.Add(btnConfirmAlloc);

            panelLot.Controls.Add(lotActions);
            panelLot.Controls.Add(lotSelector);
            panelLot.Controls.Add(lotSpacer);
            panelLot.Controls.Add(bannerLot);

            bannerLot.BringToFront();
            lotSpacer.BringToFront();
            lotSelector.BringToFront();
            lotActions.BringToFront();

            _tabWhLot.Controls.Add(panelLot);
        }

    }
}
