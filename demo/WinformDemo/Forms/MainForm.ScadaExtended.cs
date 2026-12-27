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
        private void InitializeScadaHub()
        {
            var mainContainer = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = ZeroTheme.Colors.Background,
                Padding = new Padding(16)
            };

            // 0. Alert / Status Banner
            var banner = new ZAlertBanner
            {
                Dock = DockStyle.Top,
                Severity = ZeroAlertSeverity.Info,
                Title = "🔬 SCADA & Smart Factory Hub — Real-Time Control & Telemetry Station",
                Message = "Integrated 60 FPS oscilloscope (ZTrendChart), Lean cycle pacing (ZTaktTimer), AOI defect matrix (ZDefectMatrix), PLC I/O monitor (ZPlcIoMonitor), and SLA touch Andon pad (ZAndonCallPad).",
                Height = 62
            };
            var bannerSpacer = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = Color.Transparent };

            // ROW 1: Real-time Oscilloscope (ZTrendChart) + Lean Takt Countdown Ring (ZTaktTimer)
            var row1 = new Panel { Dock = DockStyle.Top, Height = 220, BackColor = Color.Transparent, Padding = new Padding(0, 0, 0, 10) };

            // Card 1A: Trend Chart
            var cardTrend = new ZCard
            {
                StepNumber = null,
                Title = "Real-Time Sensor ZOscilloscope (60 FPS Zero-Alloc)",
                Dock = DockStyle.Left,
                Width = 560
            };

            var trendChart = new ZTrendChart
            {
                Dock = DockStyle.Fill,
                Title = "Ch1: Hydraulic Pressure (Bar) | Ch2: Oven Temperature (°C)",
                UpperLimit = 85f,
                LowerLimit = 15f
            };
            cardTrend.ContentPanel.Controls.Add(trendChart);

            var trendToolbar = new Panel { Dock = DockStyle.Bottom, Height = 32, BackColor = Color.FromArgb(15, 23, 42), Padding = new Padding(6, 4, 6, 4) };
            var btnSpike = new ZButton
            {
                Text = "⚡ Inject Pressure Spike",
                ButtonStyle = ZeroButtonStyle.Danger,
                Dock = DockStyle.Left,
                Width = 200
            };
            var btnPauseTrend = new ZButton
            {
                Text = "⏸ Pause/Resume Stream",
                ButtonStyle = ZeroButtonStyle.Secondary,
                Dock = DockStyle.Left,
                Width = 140
            };
            trendToolbar.Controls.Add(btnPauseTrend);
            trendToolbar.Controls.Add(btnSpike);
            cardTrend.ContentPanel.Controls.Add(trendToolbar);

            var split1 = new Panel { Dock = DockStyle.Left, Width = 12, BackColor = Color.Transparent };

            // Card 1B: Takt Timer
            var cardTakt = new ZCard
            {
                StepNumber = null,
                Title = "Lean Takt Cycle Pacing (Assembly Line)",
                Dock = DockStyle.Fill
            };

            var taktTimer = new ZTaktTimer
            {
                Dock = DockStyle.Left,
                Width = 180,
                TargetTaktSeconds = 25f,
                AverageCycleTime = 23.8f,
                CompletedUnits = 186
            };
            cardTakt.ContentPanel.Controls.Add(taktTimer);

            var taktControls = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10, 20, 10, 10) };
            var btnCompleteUnit = new ZButton
            {
                Text = "✅ Complete Unit (+1 Output)",
                ButtonStyle = ZeroButtonStyle.Success,
                Dock = DockStyle.Top,
                Height = 36
            };
            var taktSpacer1 = new Panel { Dock = DockStyle.Top, Height = 8, BackColor = Color.Transparent };
            var btnResetTakt = new ZButton
            {
                Text = "🔄 Reset Takt Cycle",
                ButtonStyle = ZeroButtonStyle.Secondary,
                Dock = DockStyle.Top,
                Height = 34
            };
            taktControls.Controls.Add(btnResetTakt);
            taktControls.Controls.Add(taktSpacer1);
            taktControls.Controls.Add(btnCompleteUnit);
            cardTakt.ContentPanel.Controls.Add(taktControls);

            row1.Controls.Add(cardTakt);
            row1.Controls.Add(split1);
            row1.Controls.Add(cardTrend);

            // ROW 2: AOI Defect Matrix (ZDefectMatrix) + PLC I/O Registers (ZPlcIoMonitor)
            var row2 = new Panel { Dock = DockStyle.Top, Height = 220, BackColor = Color.Transparent, Padding = new Padding(0, 0, 0, 10) };

            // Card 2A: Defect Matrix
            var cardDefect = new ZCard
            {
                StepNumber = null,
                Title = "AOI Optical Inspection Matrix (Array 3x6)",
                Dock = DockStyle.Left,
                Width = 520
            };

            var defectMatrix = new ZDefectMatrix
            {
                Dock = DockStyle.Fill,
                Title = "SMT Carrier Panel #SN-94812 — AOI Station 03 Camera"
            };
            cardDefect.ContentPanel.Controls.Add(defectMatrix);

            var defectToolbar = new Panel { Dock = DockStyle.Bottom, Height = 32, BackColor = Color.FromArgb(15, 23, 42), Padding = new Padding(6, 4, 6, 4) };
            var btnSimDefect = new ZButton
            {
                Text = "🔍 Simulate SMT Defect",
                ButtonStyle = ZeroButtonStyle.Danger,
                Dock = DockStyle.Left,
                Width = 200
            };
            var btnClearPass = new ZButton
            {
                Text = "✅ All Pass",
                ButtonStyle = ZeroButtonStyle.Success,
                Dock = DockStyle.Left,
                Width = 140
            };
            defectToolbar.Controls.Add(btnClearPass);
            defectToolbar.Controls.Add(btnSimDefect);
            cardDefect.ContentPanel.Controls.Add(defectToolbar);

            var split2 = new Panel { Dock = DockStyle.Left, Width = 12, BackColor = Color.Transparent };

            // Card 2B: PLC I/O Monitor
            var cardPlc = new ZCard
            {
                StepNumber = null,
                Title = "PLC I/O Bit Monitor (Click DO to Force)",
                Dock = DockStyle.Fill
            };

            var plcMonitor = new ZPlcIoMonitor
            {
                Dock = DockStyle.Fill,
                DigitalInputs = 0x00A5,
                DigitalOutputs = 0x000F,
                AllowSimulationClick = true
            };
            cardPlc.ContentPanel.Controls.Add(plcMonitor);

            row2.Controls.Add(cardPlc);
            row2.Controls.Add(split2);
            row2.Controls.Add(cardDefect);

            // ROW 3: Shopfloor Andon Call Pad + Station Event Journal
            var row3 = new Panel { Dock = DockStyle.Top, Height = 200, BackColor = Color.Transparent, Padding = new Padding(0, 0, 0, 10) };

            // Card 3A: Andon Call Pad
            var cardAndon = new ZCard
            {
                StepNumber = null,
                Title = "Shopfloor SLA Andon Touch Pad",
                Dock = DockStyle.Left,
                Width = 480
            };

            var andonPad = new ZAndonCallPad
            {
                Dock = DockStyle.Fill
            };
            cardAndon.ContentPanel.Controls.Add(andonPad);

            var split3 = new Panel { Dock = DockStyle.Left, Width = 12, BackColor = Color.Transparent };

            // Card 3B: Station Event Journal
            var cardLog = new ZCard
            {
                StepNumber = null,
                Title = "SCADA Station Audit Journal (Real-Time)",
                Dock = DockStyle.Fill
            };

            var scadaLog = new ZListView
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9f)
            };
            cardLog.ContentPanel.Controls.Add(scadaLog);

            row3.Controls.Add(cardLog);
            row3.Controls.Add(split3);
            row3.Controls.Add(cardAndon);

            // Seed initial log entries
            scadaLog.AddLog(DateTime.Now.AddMinutes(-12), LogSeverity.Info, "SCADA station started: Connected to Siemens S7-1500 (IP 192.168.1.10) successfully.");
            scadaLog.AddLog(DateTime.Now.AddMinutes(-8), LogSeverity.Success, "AOI Inspection: Loaded SMT 3x6 panel template (IPC-A-610G standard library).");
            scadaLog.AddLog(DateTime.Now.AddMinutes(-5), LogSeverity.Info, "Lean Takt: Pacing cycle configured to standard 25.0s.");

            // Wire events
            taktTimer.TaktCompleted += (s, e) =>
            {
                scadaLog.AddLog(DateTime.Now, LogSeverity.Success, $"Takt Timer: Unit completed. Shift total output: {taktTimer.CompletedUnits} PCS.");
            };

            taktTimer.TaktOverdue += (s, e) =>
            {
                scadaLog.AddLog(DateTime.Now, LogSeverity.Warning, "Takt Timer: TAKT OVERDUE WARNING (>25s)!");
                ZToastNotification.Warning(this, "⚠ Warning: Assembly line exceeding target Takt Time!");
            };

            btnCompleteUnit.Click += (s, e) =>
            {
                taktTimer.CompleteUnit();
                ZToastNotification.Success(this, $"Confirmed completion of Unit #{taktTimer.CompletedUnits}!");
            };

            btnResetTakt.Click += (s, e) =>
            {
                taktTimer.Reset();
                scadaLog.AddLog(DateTime.Now, LogSeverity.Info, "Takt Timer: Cycle reset to 0.0s.");
            };

            defectMatrix.SlotClicked += (s, e) =>
            {
                var slot = e.Slot;
                string msg = $"[AOI Drill-Down] Position: {slot.Code} | Status: {slot.Status} | Detail: {slot.DefectDetail}";
                var sev = slot.Status == DefectStatus.Fail ? LogSeverity.Error : (slot.Status == DefectStatus.Warning ? LogSeverity.Warning : LogSeverity.Success);
                scadaLog.AddLog(DateTime.Now, sev, msg);
                if (slot.Status == DefectStatus.Fail)
                    ZToastNotification.Error(this, $"Defect detected at {slot.Code}: {slot.DefectDetail}");
                else
                    ZToastNotification.Info(this, $"Detail {slot.Code}: {slot.DefectDetail}");
            };

            btnSimDefect.Click += (s, e) =>
            {
                defectMatrix.SetSlotStatus(2, 1, DefectStatus.Fail, "Tombstone Capacitor C18");
                scadaLog.AddLog(DateTime.Now, LogSeverity.Error, "AOI Inspection: Visual defect detected at position U14 (Tombstone C18)!");
                ZToastNotification.Error(this, "AOI: Tombstone component defect detected at U14!");
            };

            btnClearPass.Click += (s, e) =>
            {
                for (int r = 0; r < defectMatrix.Rows; r++)
                    for (int c = 0; c < defectMatrix.Columns; c++)
                        defectMatrix.SetSlotStatus(r, c, DefectStatus.Pass, "OK");
                scadaLog.AddLog(DateTime.Now, LogSeverity.Success, "AOI Inspection: All panel positions passed 100%.");
                ZToastNotification.Success(this, "AOI Panel: 100% Passed!");
            };

            plcMonitor.OutputCoilChanged += (s, e) =>
            {
                string state = e.NewState ? "HIGH (1)" : "LOW (0)";
                scadaLog.AddLog(DateTime.Now, LogSeverity.Info, $"PLC Coil: Force output DO_{e.BitIndex:D2} to {state}.");
                ZToastNotification.Info(this, $"PLC DO_{e.BitIndex:D2} = {(e.NewState ? 1 : 0)}");
            };

            andonPad.CallTriggered += (s, e) =>
            {
                if (e.IsActive)
                {
                    scadaLog.AddLog(DateTime.Now, LogSeverity.Warning, $"ANDON CALL: Urgent request [{e.CallType}] dispatched at station!");
                    ZToastNotification.Warning(this, $"🚨 ANDON: Call signal dispatched for [{e.CallType}]!");
                }
                else
                {
                    scadaLog.AddLog(DateTime.Now, LogSeverity.Success, $"ANDON CALL: Request [{e.CallType}] cleared and acknowledged.");
                    ZToastNotification.Success(this, $"Andon: Cleared request [{e.CallType}].");
                }
            };

            bool isStreaming = true;
            btnPauseTrend.Click += (s, e) =>
            {
                isStreaming = !isStreaming;
                btnPauseTrend.Text = isStreaming ? "⏸ Pause Stream" : "▶ Resume Stream";
            };

            btnSpike.Click += (s, e) =>
            {
                trendChart.AddPoint(0, 94.2f);
                scadaLog.AddLog(DateTime.Now, LogSeverity.Error, "SCADA Sensor: Pressure exceeded USL safety threshold (94.2 Bar > 85.0 Bar)!");
                ZToastNotification.Error(this, "⚠ Hydraulic clamp overpressure: 94.2 Bar!");
            };


            // Live Simulation Timer for Telemetry and PLC
            float simTime = 0f;
            var rand = new Random();

            _scadaSimTimer = new System.Windows.Forms.Timer { Interval = 80 };
            _scadaSimTimer.Tick += (s, e) =>
            {
                if (!isStreaming) return;
                simTime += 0.1f;

                // Simulated pressure: 60 + 14 * sin(t) + jitter
                float p = 60f + (14f * (float)Math.Sin(simTime)) + (float)(rand.NextDouble() * 3.0 - 1.5);
                // Simulated temp: 220 + 8 * cos(t*0.4) + jitter
                float t = 220f + (8f * (float)Math.Cos(simTime * 0.4f)) + (float)(rand.NextDouble() * 2.0 - 1.0);

                trendChart.AddPoint(0, p);
                trendChart.AddPoint(1, t);

                // Pulse DI bit 0 (Photocell) every ~2.5 seconds
                if ((int)(simTime * 10) % 25 == 0)
                {
                    bool cur = (plcMonitor.DigitalInputs & 0x0001) != 0;
                    plcMonitor.SetInputBit(0, !cur);
                }
            };
            _scadaSimTimer.Start();

            // Assemble top-to-bottom layout
            mainContainer.Controls.Add(row3);
            mainContainer.Controls.Add(row2);
            mainContainer.Controls.Add(row1);
            mainContainer.Controls.Add(bannerSpacer);
            mainContainer.Controls.Add(banner);

            banner.BringToFront();
            bannerSpacer.BringToFront();
            row1.BringToFront();
            row2.BringToFront();
            row3.BringToFront();

            _tabScada.Controls.Add(mainContainer);
        }

    }
}
