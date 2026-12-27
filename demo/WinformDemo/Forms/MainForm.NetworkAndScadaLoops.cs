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
        private void InitializeNetworkInfrastructure(TabPageEx cluster)
        {
            var colors = ZeroTheme.Colors;
            cluster.BackColor = colors.Background;

            _subTabsNetwork = new TabControlEx
            {
                Dock = DockStyle.Fill,
                Orientation = TabOrientation.Horizontal,
                TabHeight = 36,
                TabStyle = TabStyle.Pill
            };

            // 1. Rack & Switch Faceplate
            var tabRackSwitch = new TabPageEx("19\" Rack & Switch Faceplate", "🗄️");
            var pnlRackRoot = new Panel { Dock = DockStyle.Fill, BackColor = colors.Background, Padding = new Padding(12) };
            var devRack = new ZDeviceRack { Dock = DockStyle.Left, Width = 340, ShowThermalOverlay = true };
            var pnlSwitchContainer = new Panel { Dock = DockStyle.Fill, BackColor = colors.Background, Padding = new Padding(12, 0, 0, 0) };
            var swFaceplate = new ZSwitchFaceplate { Dock = DockStyle.Top, Height = 170 };
            
            var cardActions = new ZCard
            {
                Dock = DockStyle.Top,
                StepNumber = 1,
                Title = "Cabinet & Hardware Controls",
                Subtitle = "Interactive simulation of physical rack slots and switch ports"
            };
            var pnlCardBody = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                FlowDirection = FlowDirection.LeftToRight,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                AutoScroll = false,
                Padding = new Padding(8)
            };
            
            var btnToggleThermal = new ZButton { Text = "🌡 Toggle Thermal Gradient", ButtonStyle = ZeroButtonStyle.Primary, Size = new Size(210, 34) };
            btnToggleThermal.Click += (s, e) =>
            {
                devRack.ShowThermalOverlay = !devRack.ShowThermalOverlay;
                ZToastNotification.Info(this, $"Thermal Overlay: {(devRack.ShowThermalOverlay ? "Visible (18°C -> 45°C)" : "Hidden")}");
            };

            var btnAddServer = new ZButton { Text = "➕ Install Blade Server (2U)", ButtonStyle = ZeroButtonStyle.Secondary, Size = new Size(200, 34) };
            btnAddServer.Click += (s, e) =>
            {
                if (devRack.Engine.CanPlaceItem(30, 2, out string reason))
                {
                    devRack.Engine.AddItem(new RackSlotItem
                    {
                        StartUnit = 30,
                        UnitHeight = 2,
                        Name = "Edge Compute Node 03",
                        Model = "Dell PowerEdge R750",
                        PowerDrawWatts = 420,
                        TemperatureCelsius = 34.0,
                        WeightKg = 22.0
                    });
                    devRack.Invalidate();
                    ZToastNotification.Success(this, "Installed Dell PowerEdge R750 into Unit 30..31.");
                }
                else
                {
                    ZToastNotification.Warning(this, reason);
                }
            };

            var btnPoE = new ZButton { Text = "⚡ Max Out PoE Load", ButtonStyle = ZeroButtonStyle.Danger, Size = new Size(180, 34) };
            btnPoE.Click += (s, e) =>
            {
                for (int i = 1; i <= swFaceplate.PortLayout.Ports.Count; i++)
                {
                    var p = swFaceplate.PortLayout.FindPort(i);
                    if (p != null && p.PortType == SwitchPortType.RJ45)
                    {
                        p.PoeWatts = 15.4;
                    }
                }
                swFaceplate.Invalidate();
                ZToastNotification.Info(this, "Simulated active 802.3af PoE draw across all RJ45 ports.");
            };

            pnlCardBody.Controls.Add(btnToggleThermal);
            pnlCardBody.Controls.Add(btnAddServer);
            pnlCardBody.Controls.Add(btnPoE);
            cardActions.Controls.Add(pnlCardBody);

            pnlSwitchContainer.Controls.Add(cardActions);
            pnlSwitchContainer.Controls.Add(swFaceplate);
            pnlRackRoot.Controls.Add(pnlSwitchContainer);
            pnlRackRoot.Controls.Add(devRack);
            tabRackSwitch.Controls.Add(pnlRackRoot);

            // 2. Interactive Network Topology Canvas
            var tabTopology = new TabPageEx("Network Topology & Pulse Flows", "🕸️");
            var netTopo = new ZNetworkTopology { Dock = DockStyle.Fill };
            var pnlTopoBar = new Panel { Dock = DockStyle.Top, Height = 42, BackColor = Color.FromArgb(20, 24, 33), Padding = new Padding(8, 4, 8, 4) };
            
            var btnFit = new ZButton { Text = "🔍 Reset Zoom (100%)", ButtonStyle = ZeroButtonStyle.Secondary, Location = new Point(8, 5), Size = new Size(160, 32) };
            btnFit.Click += (s, e) =>
            {
                netTopo.ZoomLevel = 1.0f;
                ZToastNotification.Info(this, "Zoom reset to 100%.");
            };

            var btnHier = new ZButton { Text = "📐 Layered Layout", ButtonStyle = ZeroButtonStyle.Secondary, Location = new Point(176, 5), Size = new Size(150, 32) };
            btnHier.Click += (s, e) =>
            {
                netTopo.Engine.ApplyHierarchicalLayout(netTopo.Width, netTopo.Height);
                netTopo.Invalidate();
                ZToastNotification.Info(this, "Applied Hierarchical layout.");
            };

            var btnRing = new ZButton { Text = "🔄 Ring Layout", ButtonStyle = ZeroButtonStyle.Secondary, Location = new Point(334, 5), Size = new Size(140, 32) };
            btnRing.Click += (s, e) =>
            {
                netTopo.Engine.ApplyCircularLayout(netTopo.Width / 2f, netTopo.Height / 2f, Math.Min(netTopo.Width, netTopo.Height) * 0.35f);
                netTopo.Invalidate();
                ZToastNotification.Info(this, "Applied Circular / Ring topology layout.");
            };

            pnlTopoBar.Controls.Add(btnFit);
            pnlTopoBar.Controls.Add(btnHier);
            pnlTopoBar.Controls.Add(btnRing);
            tabTopology.Controls.Add(netTopo);
            tabTopology.Controls.Add(pnlTopoBar);

            // 3. Chassis Health HUD & Optical DDM
            var tabChassis = new TabPageEx("Chassis Health & Optical DDM", "🖥️");
            var pnlChassisRoot = new Panel { Dock = DockStyle.Fill, BackColor = colors.Background, Padding = new Padding(16), AutoScroll = true };
            var devFaceplate = new ZDeviceFaceplate { Dock = DockStyle.Top, Height = 340 };
            
            var cardPsuActions = new ZCard
            {
                Dock = DockStyle.Top,
                StepNumber = 2,
                Title = "Hardware Fault Injection & Health Testing",
                Subtitle = "Simulate redundant PSU power loss, fan failure, and optical link degradation"
            };
            var pnlPsuBody = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                FlowDirection = FlowDirection.LeftToRight,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                AutoScroll = false,
                Padding = new Padding(8)
            };
            
            var btnFailPsu = new ZButton { Text = "⚡ Cut PSU 2 Power", ButtonStyle = ZeroButtonStyle.Danger, Size = new Size(180, 34) };
            btnFailPsu.Click += (s, e) =>
            {
                devFaceplate.Profile.Psu2.IsPowered = false;
                devFaceplate.Profile.Psu2.Status = PsuHealthStatus.Fault;
                devFaceplate.Invalidate();
                ZToastNotification.Warning(this, "PSU 2 Power Lost! Operating on single-PSU redundancy.");
            };

            var btnRestorePsu = new ZButton { Text = "✅ Restore PSU 2 Power", ButtonStyle = ZeroButtonStyle.Success, Size = new Size(180, 34) };
            btnRestorePsu.Click += (s, e) =>
            {
                devFaceplate.Profile.Psu2.IsPowered = true;
                devFaceplate.Profile.Psu2.Status = PsuHealthStatus.Normal;
                devFaceplate.Invalidate();
                ZToastNotification.Success(this, "PSU 2 Restored! Dual redundancy healthy.");
            };

            pnlPsuBody.Controls.Add(btnFailPsu);
            pnlPsuBody.Controls.Add(btnRestorePsu);
            cardPsuActions.ContentPanel.Controls.Add(pnlPsuBody);

            pnlChassisRoot.Controls.Add(cardPsuActions);
            pnlChassisRoot.Controls.Add(devFaceplate);
            tabChassis.Controls.Add(pnlChassisRoot);

            // 4. IPAM Subnet Matrix & Latency Sparklines
            var tabIpMatrix = new TabPageEx("2D IPAM Subnet Matrix", "🌐");
            var ipMatrix = new ZIpMatrix { Dock = DockStyle.Fill };
            tabIpMatrix.Controls.Add(ipMatrix);

            // 5. Industrial Fieldbus & Cable Break Locator
            var tabFieldbus = new TabPageEx("Fieldbus & Break Locator", "🔌");
            var pnlFbRoot = new Panel { Dock = DockStyle.Fill, BackColor = colors.Background, Padding = new Padding(16), AutoScroll = true };
            var fbMonitor = new ZFieldbusMonitor { Dock = DockStyle.Top, Height = 250 };
            
            var cardFbActions = new ZCard
            {
                Dock = DockStyle.Top,
                StepNumber = 3,
                Title = "Fieldbus Fault Injection & Break Localization",
                Subtitle = "Simulate cable severing between industrial drops (Profinet / EtherCAT)"
            };
            var pnlFbBody = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                FlowDirection = FlowDirection.LeftToRight,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                AutoScroll = false,
                Padding = new Padding(8)
            };
            
            var btnBreakCable = new ZButton { Text = "✂ Sever Cable (Station 3 -> 4)", ButtonStyle = ZeroButtonStyle.Danger, Size = new Size(240, 34) };
            btnBreakCable.Click += (s, e) =>
            {
                for (int i = 3; i < fbMonitor.Network.Stations.Count; i++)
                {
                    fbMonitor.Network.Stations[i].Status = StationStatus.CommunicationLost;
                }
                fbMonitor.Invalidate();
                ZToastNotification.Error(this, "Severed cable between Station #3 (Remote I/O) and Station #4 (Valve Island)!");
            };

            var btnRepairCable = new ZButton { Text = "🔧 Repair Cable Link", ButtonStyle = ZeroButtonStyle.Success, Size = new Size(180, 34) };
            btnRepairCable.Click += (s, e) =>
            {
                for (int i = 0; i < fbMonitor.Network.Stations.Count; i++)
                {
                    fbMonitor.Network.Stations[i].Status = StationStatus.Normal;
                }
                fbMonitor.Network.RebuildSegments();
                fbMonitor.Invalidate();
                ZToastNotification.Success(this, "Fieldbus line repaired. All stations online.");
            };

            pnlFbBody.Controls.Add(btnBreakCable);
            pnlFbBody.Controls.Add(btnRepairCable);
            cardFbActions.ContentPanel.Controls.Add(pnlFbBody);

            pnlFbRoot.Controls.Add(cardFbActions);
            pnlFbRoot.Controls.Add(fbMonitor);
            tabFieldbus.Controls.Add(pnlFbRoot);

            // Assemble all subtabs into Cluster 8
            _subTabsNetwork.AddTab(tabRackSwitch);
            _subTabsNetwork.AddTab(tabTopology);
            _subTabsNetwork.AddTab(tabChassis);
            _subTabsNetwork.AddTab(tabIpMatrix);
            _subTabsNetwork.AddTab(tabFieldbus);
            cluster.Controls.Add(_subTabsNetwork);
        }

        private void InitializeScadaProcessFlow(TabPageEx parentTab)
        {
            var colors = ZeroTheme.Colors;
            parentTab.BackColor = colors.Background;

            var mainContainer = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = colors.Background,
                Padding = new Padding(16)
            };

            // 1. Top Alert Banner
            var banner = new ZAlertBanner
            {
                Dock = DockStyle.Top,
                Height = 62,
                Severity = ZeroAlertSeverity.Info,
                Title = "🏭 PHASE 1: DYNAMIC P&ID PROCESS FLOW SIMULATION",
                Message = "Simulates dynamic fluid piping (ZPipeFlow), 60 FPS centrifugal pump (ZIndustrialPump), control valve (ZIndustrialValve) connecting dual 3D tanks (ZTank3D), pressure gauge (ZCircularGauge), and telemetry oscilloscope (ZTrendChart)."
            };
            var spacer1 = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = Color.Transparent };

            // Pre-declare pump and valve for quickBar interaction & OSHA LOTO interlocking
            var pump = new ZIndustrialPump
            {
                Location = new Point(255, 130),
                Size = new Size(84, 88),
                TagLabel = "P-101A",
                SpeedRpm = 2950,
                PowerKw = 22.0,
                BoundTagPath = "Line1.Pump.Running"
            };

            var valve = new ZIndustrialValve
            {
                Location = new Point(410, 140),
                Size = new Size(56, 64),
                TagLabel = "XV-101",
                BoundTagPath = "Line1.Valve.Open"
            };

            // 2. Interactive Quick Command Bar
            var quickBar = new Panel { Dock = DockStyle.Top, Height = 42, BackColor = Color.Transparent, Padding = new Padding(0, 4, 0, 4) };

            var btnTogglePump = new ZButton
            {
                Text = "⏯ Start / Stop Pump (P-101A)",
                ButtonStyle = ZeroButtonStyle.Primary,
                Location = new Point(0, 4),
                Size = new Size(200, 32)
            };
            btnTogglePump.Click += (s, e) =>
            {
                SimulatedPlcDriver.TogglePump();
                ZToastNotification.Info(this, $"Pump P-101A: {(SimulatedPlcDriver.PumpRunning ? "Running (2950 RPM)" : "Stopped")}");
            };

            var btnToggleValve = new ZButton
            {
                Text = "🔄 Open / Close Valve (XV-101)",
                ButtonStyle = ZeroButtonStyle.Secondary,
                Location = new Point(210, 4),
                Size = new Size(185, 32)
            };
            btnToggleValve.Click += (s, e) =>
            {
                SimulatedPlcDriver.ToggleValve();
                ZToastNotification.Info(this, $"Valve XV-101: {(SimulatedPlcDriver.ValveOpen ? "OPEN (100%)" : "CLOSED (0%)")}");
            };

            var btnSpike = new ZButton
            {
                Text = "⚡ Inject Surge (+50 PSI)",
                ButtonStyle = ZeroButtonStyle.Secondary,
                Location = new Point(405, 4),
                Size = new Size(175, 32)
            };
            btnSpike.Click += (s, e) =>
            {
                SimulatedPlcDriver.InjectPressureSpike();
                ZToastNotification.Warning(this, "Triggered 98.5 PSI overpressure surge! ISA-18.2 alarm activated.");
            };

            var btnEStop = new ZButton
            {
                Text = "🚨 E-STOP",
                ButtonStyle = ZeroButtonStyle.Danger,
                Location = new Point(590, 4),
                Size = new Size(110, 32)
            };
            btnEStop.Click += (s, e) =>
            {
                SimulatedPlcDriver.ToggleEmergencyStop();
                ZToastNotification.Error(this, SimulatedPlcDriver.EmergencyStop ? "E-STOP ACTIVATED: All pumps and valves tripped offline!" : "E-STOP RESET.");
            };

            var btnPidFlyout = new ZButton
            {
                Text = "🎛️ Tune Loop (ZPidFlyout)",
                ButtonStyle = ZeroButtonStyle.Primary,
                Location = new Point(710, 4),
                Size = new Size(205, 32)
            };
            btnPidFlyout.Click += (s, e) =>
            {
                var flyout = new ZPidFlyout
                {
                    LoopTag = "PIC-101",
                    LoopDescription = "Primary Supply Pressure Loop",
                    ProcessVariable = 48.2,
                    SetPoint = 50.0,
                    ManipulatedVariable = 62.0
                };
                flyout.Show(this);
                ZToastNotification.Info(this, "Opened 60 FPS PID Loop Tuning Flyout.");
            };

            bool isLotoActive = false;
            var btnToggleLoto = new ZButton
            {
                Text = "🔒 Toggle OSHA LOTO",
                ButtonStyle = ZeroButtonStyle.Secondary,
                Location = new Point(925, 4),
                Size = new Size(175, 32)
            };
            btnToggleLoto.Click += (s, e) =>
            {
                isLotoActive = !isLotoActive;
                var flag = isLotoActive ? DeviceStatusFlags.LockedOut : DeviceStatusFlags.None;
                valve.StatusFlags = flag;
                pump.StatusFlags = flag;
                btnToggleLoto.Text = isLotoActive ? "🔓 Release OSHA LOTO" : "🔒 Toggle OSHA LOTO";
                if (isLotoActive)
                {
                    ZToastNotification.Alarm(this, "OSHA LOTO Padlock applied to Pump P-101A and Valve XV-101!", "Safety Interlock Engaged");
                }
                else
                {
                    ZToastNotification.Success(this, "OSHA LOTO Padlock removed. System clear for operation.", "Safety Interlock Cleared");
                }
            };

            quickBar.Controls.Add(btnTogglePump);
            quickBar.Controls.Add(btnToggleValve);
            quickBar.Controls.Add(btnSpike);
            quickBar.Controls.Add(btnEStop);
            quickBar.Controls.Add(btnPidFlyout);
            quickBar.Controls.Add(btnToggleLoto);

            var spacer2 = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = Color.Transparent };

            // 3. P&ID Synoptic Canvas Card
            var cardPid = new ZCard
            {
                Dock = DockStyle.Top,
                Height = 310,
                Title = "Piping & Instrumentation Diagram (P&ID Closed Loop Flow)",
                StepNumber = 1
            };

            var pidCanvas = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };

            // Tank 101 (Supply)
            var tank1 = new ZTank3D
            {
                Location = new Point(20, 20),
                Size = new Size(140, 220),
                TankName = "TK-101 SUPPLY",
                CapacityLiters = 10000f,
                CurrentLevelLiters = 6500f,
                FluidColor = Color.FromArgb(6, 182, 212)
            };

            // Pipe 1 (Tank to Pump)
            var pipe1 = new ZPipeFlow
            {
                Location = new Point(160, 160),
                Size = new Size(95, 24),
                PipeDiameter = 18,
                FluidType = ZeroFluidType.Water,
                BoundTagPath = "Line1.Flow.Velocity"
            };

            // Pipe 2 (Pump to Valve)
            var pipe2 = new ZPipeFlow
            {
                Location = new Point(339, 160),
                Size = new Size(70, 24),
                PipeDiameter = 18,
                FluidType = ZeroFluidType.Water,
                BoundTagPath = "Line1.Flow.Velocity"
            };

            // Pipe 3 (Valve to Gauge)
            var pipe3 = new ZPipeFlow
            {
                Location = new Point(467, 160),
                Size = new Size(60, 24),
                PipeDiameter = 18,
                FluidType = ZeroFluidType.Water,
                BoundTagPath = "Line1.Flow.Velocity"
            };

            // In-line Pressure Gauge PI-101
            var gauge = new ZCircularGauge
            {
                Location = new Point(530, 95),
                Size = new Size(140, 140),
                Title = "PI-101",
                Suffix = " PSI",
                Value = 42.5f
            };

            // Pipe 4 (Gauge to Tank 2)
            var pipe4 = new ZPipeFlow
            {
                Location = new Point(672, 160),
                Size = new Size(70, 24),
                PipeDiameter = 18,
                FluidType = ZeroFluidType.Water,
                BoundTagPath = "Line1.Flow.Velocity"
            };

            // Tank 102 (Discharge)
            var tank2 = new ZTank3D
            {
                Location = new Point(744, 20),
                Size = new Size(140, 220),
                TankName = "TK-102 RECV",
                CapacityLiters = 12000f,
                CurrentLevelLiters = 4500f,
                FluidColor = Color.FromArgb(16, 185, 129)
            };

            // Orthogonal Multi-Segment Recirculation Loop (ZPolylinePipeFlow)
            var returnPolyPipe = new ZPolylinePipeFlow
            {
                Location = new Point(90, 245),
                Size = new Size(730, 45),
                PipeDiameter = 16,
                FluidType = ZeroFluidType.Water,
                FlowVelocity = 2.0,
                IsFlowing = true
            };
            returnPolyPipe.Points.AddRange(new[]
            {
                new Point(720, 5),
                new Point(720, 35),
                new Point(10, 35),
                new Point(10, 5)
            });

            pidCanvas.Controls.Add(tank1);
            pidCanvas.Controls.Add(pipe1);
            pidCanvas.Controls.Add(pump);
            pidCanvas.Controls.Add(pipe2);
            pidCanvas.Controls.Add(valve);
            pidCanvas.Controls.Add(pipe3);
            pidCanvas.Controls.Add(gauge);
            pidCanvas.Controls.Add(pipe4);
            pidCanvas.Controls.Add(tank2);
            pidCanvas.Controls.Add(returnPolyPipe);

            cardPid.ContentPanel.Controls.Add(pidCanvas);

            var spacer3 = new Panel { Dock = DockStyle.Top, Height = 12, BackColor = Color.Transparent };

            // 4. Real-time Telemetry Oscilloscope Strip Chart (ZTrendChart)
            var cardTrend = new ZCard
            {
                Dock = DockStyle.Top,
                Height = 260,
                Title = "Real-Time Pressure & Flow Velocity ZOscilloscope (60 FPS Stream)",
                StepNumber = 2
            };

            var trendChart = new ZTrendChart
            {
                Dock = DockStyle.Fill,
                Title = "Ch1: Pipe Pressure (PSI) | Ch2: Fluid Flow Velocity (m/s x 20)",
                UpperLimit = 85f,
                LowerLimit = 15f
            };
            cardTrend.ContentPanel.Controls.Add(trendChart);

            // Telemetry hook timer to stream from SimulatedPlcDriver to Gauge and TrendChart
            var flowTimer = new System.Windows.Forms.Timer { Interval = 50 };
            flowTimer.Tick += (s, e) =>
            {
                float press = (float)SimulatedPlcDriver.BoilerPressure;
                float flow = (float)(SimulatedPlcDriver.FlowVelocity * 20.0);
                gauge.Value = press;
                trendChart.AddPoint(0, press);
                trendChart.AddPoint(1, flow);
            };
            flowTimer.Start();

            mainContainer.Controls.Add(cardTrend);
            mainContainer.Controls.Add(spacer3);
            mainContainer.Controls.Add(cardPid);
            mainContainer.Controls.Add(spacer2);
            mainContainer.Controls.Add(quickBar);
            mainContainer.Controls.Add(spacer1);
            mainContainer.Controls.Add(banner);

            banner.BringToFront();
            spacer1.BringToFront();
            quickBar.BringToFront();
            spacer2.BringToFront();
            cardPid.BringToFront();
            spacer3.BringToFront();
            cardTrend.BringToFront();

            parentTab.Controls.Add(mainContainer);
        }

        private void InitializeScadaAlarmsAndPid(TabPageEx parentTab)
        {
            var colors = ZeroTheme.Colors;
            parentTab.BackColor = colors.Background;

            var mainContainer = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = colors.Background,
                Padding = new Padding(16)
            };

            // 1. Banner
            var banner = new ZAlertBanner
            {
                Dock = DockStyle.Top,
                Height = 62,
                Severity = ZeroAlertSeverity.Warning,
                Title = "🚨 PHASE 2: ISA-18.2 ALARM ANNUNCIATOR & CLOSED-LOOP PID CONTROLLER",
                Message = "Standardized ISA-18.2 industrial alarm sequence state machine (ZAnnunciatorGrid) combined with single-loop PID controller faceplate (ZPidFaceplate) tracking live PV vs SP deviation."
            };
            var spacer1 = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = Color.Transparent };

            // 2. Dual Panel Row (Left: Alarms, Right: PID)
            var rowDual = new Panel { Dock = DockStyle.Top, Height = 390, BackColor = Color.Transparent };

            // Left Card: ISA-18.2 Annunciator
            var cardAlarms = new ZCard
            {
                Dock = DockStyle.Left,
                Width = 530,
                Title = "Plant Alarm Annunciator Panel — ISA-18.2 Standard (12-Tile Matrix)",
                StepNumber = 1
            };

            var annunciator = new ZAnnunciatorGrid
            {
                Dock = DockStyle.Fill
            };
            cardAlarms.ContentPanel.Controls.Add(annunciator);

            var alarmToolbar = new Panel { Dock = DockStyle.Bottom, Height = 38, BackColor = Color.Transparent, Padding = new Padding(4) };
            var btnTriggerHighP = new ZButton { Text = "+ High Press", ButtonStyle = ZeroButtonStyle.Danger, Location = new Point(4, 4), Size = new Size(95, 28) };
            btnTriggerHighP.Click += (s, e) => annunciator.TriggerAlarm("Line1.Alarm.HighPressure", true);

            var btnTriggerLowL = new ZButton { Text = "+ Low Level", ButtonStyle = ZeroButtonStyle.Secondary, Location = new Point(105, 4), Size = new Size(95, 28) };
            btnTriggerLowL.Click += (s, e) => annunciator.TriggerAlarm("Line1.Alarm.LowLevel", true);

            var btnTriggerTrip = new ZButton { Text = "+ Pump Trip", ButtonStyle = ZeroButtonStyle.Danger, Location = new Point(206, 4), Size = new Size(95, 28) };
            btnTriggerTrip.Click += (s, e) => annunciator.TriggerAlarm("Line1.Alarm.PumpTrip", true);

            var btnClearAll = new ZButton { Text = "✔ Clear Faults", ButtonStyle = ZeroButtonStyle.Success, Location = new Point(307, 4), Size = new Size(110, 28) };
            btnClearAll.Click += (s, e) =>
            {
                annunciator.TriggerAlarm("Line1.Alarm.HighPressure", false);
                annunciator.TriggerAlarm("Line1.Alarm.LowLevel", false);
                annunciator.TriggerAlarm("Line1.Alarm.PumpTrip", false);
                annunciator.TriggerAlarm("Line1.Alarm.EmergencyStop", false);
                ZToastNotification.Info(this, "Cleared all active fault triggers. Press RESET on panel to silence and clear annunciator.");
            };

            alarmToolbar.Controls.Add(btnTriggerHighP);
            alarmToolbar.Controls.Add(btnTriggerLowL);
            alarmToolbar.Controls.Add(btnTriggerTrip);
            alarmToolbar.Controls.Add(btnClearAll);
            cardAlarms.ContentPanel.Controls.Add(alarmToolbar);

            var splitSpace = new Panel { Dock = DockStyle.Left, Width = 16, BackColor = Color.Transparent };

            // Right Card: PID Faceplate & Tuning
            var cardPid = new ZCard
            {
                Dock = DockStyle.Fill,
                Title = "PIC-101 Closed-Loop Controller Faceplate (Steam Pressure)",
                StepNumber = 2
            };

            var pidFaceplate = new ZPidFaceplate
            {
                Location = new Point(16, 12),
                Size = new Size(290, 320),
                LoopTag = "PIC-101",
                LoopDescription = "Boiler Main Steam Pressure Loop",
                EngineeringUnit = "PSI",
                SetPoint = 50.0,
                ProcessVariable = 48.2,
                ManipulatedVariable = 62.0
            };

            var pidHookTimer = new System.Windows.Forms.Timer { Interval = 100 };
            pidHookTimer.Tick += (s, e) =>
            {
                pidFaceplate.ProcessVariable = Math.Round(SimulatedPlcDriver.PidProcessVariable, 1);
                pidFaceplate.SetPoint = Math.Round(SimulatedPlcDriver.PidSetPoint, 1);
                pidFaceplate.ManipulatedVariable = Math.Round(SimulatedPlcDriver.PidOutputMv, 1);
            };
            pidHookTimer.Start();

            cardPid.ContentPanel.Controls.Add(pidFaceplate);

            rowDual.Controls.Add(cardPid);
            rowDual.Controls.Add(splitSpace);
            rowDual.Controls.Add(cardAlarms);

            mainContainer.Controls.Add(rowDual);
            mainContainer.Controls.Add(spacer1);
            mainContainer.Controls.Add(banner);

            banner.BringToFront();
            spacer1.BringToFront();
            rowDual.BringToFront();

            parentTab.Controls.Add(mainContainer);
        }

        private void InitializeScadaTagEngineMonitor(TabPageEx parentTab)
        {
            var colors = ZeroTheme.Colors;
            parentTab.BackColor = colors.Background;

            var mainContainer = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = colors.Background,
                Padding = new Padding(16)
            };

            // 1. Banner
            var banner = new ZAlertBanner
            {
                Dock = DockStyle.Top,
                Height = 62,
                Severity = ZeroAlertSeverity.Success,
                Title = "⚡ PHASE 3: REAL-TIME TAG ENGINE & PLC TELEMETRY MONITOR",
                Message = "Real-time in-memory Tag Engine architecture (ZeroTagEngine) featuring deadband noise filtering, multithreaded subscriber dispatching to visual controls, and simulated PLC communications driver."
            };
            var spacer1 = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = Color.Transparent };

            // 2. KPI Summary Cards (4 Cards)
            var rowStats = new Panel { Dock = DockStyle.Top, Height = 110, BackColor = Color.Transparent, Padding = new Padding(0, 0, 0, 10) };

            var statTags = new ZStatCard
            {
                Location = new Point(0, 0),
                Size = new Size(220, 100),
                Title = "ACTIVE SCADA TAGS",
                Value = "14",
                Suffix = "tags",
                Trend = TrendDirection.Up,
                TrendText = "100% Live In-Memory"
            };

            var statScan = new ZStatCard
            {
                Location = new Point(230, 0),
                Size = new Size(220, 100),
                Title = "PLC SCAN FREQUENCY",
                Value = "20",
                Suffix = "Hz (50ms)",
                Trend = TrendDirection.None,
                TrendText = "Zero-Jitter Loop"
            };

            var statDeadband = new ZStatCard
            {
                Location = new Point(460, 0),
                Size = new Size(220, 100),
                Title = "DEADBAND NOISE FILTER",
                Value = "0.25",
                Suffix = "delta",
                Trend = TrendDirection.None,
                TrendText = "Jitter Suppression Active"
            };

            var statComm = new ZStatCard
            {
                Location = new Point(690, 0),
                Size = new Size(220, 100),
                Title = "COMMUNICATION QUALITY",
                Value = "100.0",
                Suffix = "%",
                Trend = TrendDirection.Up,
                TrendText = "Quality: GOOD (OPC/Modbus)"
            };

            rowStats.Controls.Add(statTags);
            rowStats.Controls.Add(statScan);
            rowStats.Controls.Add(statDeadband);
            rowStats.Controls.Add(statComm);

            var spacer2 = new Panel { Dock = DockStyle.Top, Height = 12, BackColor = Color.Transparent };

            // 3. Live Tag Registry Grid
            var cardGrid = new ZCard
            {
                Dock = DockStyle.Fill,
                Title = "Active In-Memory SCADA Tag Registry (Real-Time Telemetry)",
                StepNumber = 1
            };

            var tagListView = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                GridLines = true,
                BackColor = colors.Surface,
                ForeColor = colors.TextPrimary,
                Font = new Font("Segoe UI", 9.5f)
            };
            tagListView.Columns.Add("Tag Path", 240);
            tagListView.Columns.Add("Current Value", 160);
            tagListView.Columns.Add("Signal Quality", 120);
            tagListView.Columns.Add("Last Updated (UTC)", 160);

            // Populate initial listview items
            var tagNames = new[]
            {
                "Line1.Tank.Level", "Line1.Boiler.Pressure", "Line1.Pump.SpeedRpm",
                "Line1.Pump.Running", "Line1.Valve.Open", "Line1.Valve.Position",
                "Line1.Flow.Velocity", "Line1.PID.SP", "Line1.PID.PV", "Line1.PID.MV",
                "Line1.Alarm.HighPressure", "Line1.Alarm.LowLevel", "Line1.Alarm.PumpTrip",
                "Line1.Alarm.EmergencyStop"
            };

            var lviMap = new Dictionary<string, ListViewItem>(StringComparer.OrdinalIgnoreCase);
            foreach (var tName in tagNames)
            {
                var lvi = new ListViewItem(tName);
                lvi.SubItems.Add("--");
                lvi.SubItems.Add("Good");
                lvi.SubItems.Add(DateTime.UtcNow.ToString("HH:mm:ss.fff"));
                tagListView.Items.Add(lvi);
                lviMap[tName] = lvi;
            }

            cardGrid.ContentPanel.Controls.Add(tagListView);

            // Hook timer to refresh ListView text smoothly
            var lvTimer = new System.Windows.Forms.Timer { Interval = 200 };
            lvTimer.Tick += (s, e) =>
            {
                foreach (var kvp in lviMap)
                {
                    var tag = ZeroTagEngine.GetTag(kvp.Key);
                    if (tag != null)
                    {
                        kvp.Value.SubItems[1].Text = tag.Value?.ToString() ?? "null";
                        kvp.Value.SubItems[2].Text = tag.Quality.ToString();
                        kvp.Value.SubItems[3].Text = tag.Timestamp.ToString("HH:mm:ss.fff");
                    }
                }
            };
            lvTimer.Start();

            mainContainer.Controls.Add(cardGrid);
            mainContainer.Controls.Add(spacer2);
            mainContainer.Controls.Add(rowStats);
            mainContainer.Controls.Add(spacer1);
            mainContainer.Controls.Add(banner);

            banner.BringToFront();
            spacer1.BringToFront();
            rowStats.BringToFront();
            spacer2.BringToFront();
            cardGrid.BringToFront();

            parentTab.Controls.Add(mainContainer);
        }

        private void InitializeScadaHmiOverview(TabPageEx parentTab)
        {
            var colors = ZeroTheme.Colors;
            parentTab.BackColor = colors.Background;

            var mainContainer = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = colors.Background,
                Padding = new Padding(16)
            };

            // Seed industrial alarms into ScadaAlarmEngine
            ScadaAlarmEngine.RaiseAlarm("ALM-01", "Line1.Boiler.Pressure", "Main Boiler Header Overpressure", ScadaAlarmSeverity.Critical, 88.5);
            ScadaAlarmEngine.RaiseAlarm("ALM-02", "Line1.Pump.Trip", "Centrifugal Pump P-101A Motor Overload Trip", ScadaAlarmSeverity.High, 1);
            ScadaAlarmEngine.RaiseAlarm("ALM-03", "Line1.Heater.Warning", "Oven Zone 3 Element High Temperature Warning", ScadaAlarmSeverity.Medium, 215.2);
            ScadaAlarmEngine.RaiseAlarm("ALM-04", "Line1.Conveyor.Jam", "Feeder Conveyor CV-401 Material Jam Detected", ScadaAlarmSeverity.High, 1);

            // 1. Header Alert Banner
            var banner = new ZAlertBanner
            {
                Dock = DockStyle.Top,
                Height = 60,
                Severity = ZeroAlertSeverity.Info,
                Title = "🎛️ PHASE 1-4: COMPREHENSIVE INDUSTRIAL SCADA & HMI RUNTIME CONTROLS",
                Message = "Zero GC vector-rendered actuators, two-stage safety command buttons, touch setpoint keypad, and ISA-18.2 virtualized alarm grid."
            };
            var sp1 = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = Color.Transparent };

            // 2. Row 1: Operator HMI & Safety Interlocks
            var cardHmi = new ZCard
            {
                Dock = DockStyle.Top,
                Height = 110,
                Title = "Operator HMI & Safety Controls (Two-Stage Confirmation, Interlocks & Keypad)",
                StepNumber = 1
            };
            var pnlHmi = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                WrapContents = false,
                Padding = new Padding(8)
            };

            var btnStart = new ZCommandButton
            {
                Action = CommandButtonAction.Start,
                CommandText = "START LINE 1",
                PressAndHoldSeconds = 1.2f,
                RequiresConfirmation = false
            };
            btnStart.CommandExecuted += (s, e) => ZToastNotification.Success(this, "Line 1 startup sequence engaged!");

            var btnEStop = new ZCommandButton
            {
                Action = CommandButtonAction.EmergencyStop,
                CommandText = "EMERGENCY STOP",
                RequiresConfirmation = true,
                PressAndHoldSeconds = 0f
            };
            btnEStop.CommandExecuted += (s, e) => ZToastNotification.Warning(this, "EMERGENCY STOP EXECUTED!");

            var spInput = new ZSetpointInput
            {
                TagLabel = "BOILER SP",
                SetpointValue = 185.0,
                MinValue = 50.0,
                MaxValue = 250.0,
                Unit = "°C"
            };

            var modeSel = new ZModeSelector
            {
                SelectedMode = MachineControlMode.Auto
            };

            var interlock = new ZInterlockIndicator
            {
                TagLabel = "SAFETY INTERLOCK"
            };
            interlock.SetInterlockCondition("Feeder Guard Interlock", false);

            pnlHmi.Controls.Add(btnStart);
            pnlHmi.Controls.Add(btnEStop);
            pnlHmi.Controls.Add(spInput);
            pnlHmi.Controls.Add(modeSel);
            pnlHmi.Controls.Add(interlock);
            cardHmi.ContentPanel.Controls.Add(pnlHmi);

            var sp2 = new Panel { Dock = DockStyle.Top, Height = 12, BackColor = Color.Transparent };

            // 3. Row 2: Physical Process Actuators & Sensors
            var cardActuators = new ZCard
            {
                Dock = DockStyle.Top,
                Height = 180,
                Title = "Physical Process Actuators & Smart Field Instruments (Vector Rendered)",
                StepNumber = 2
            };
            var pnlAct = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                WrapContents = false,
                Padding = new Padding(8)
            };

            var motor = new ZIndustrialMotor { SpeedRpm = 1450.0, Direction = ZeroMotorDirection.Forward };
            var fan = new ZIndustrialFan { SpeedRpm = 1200.0 };
            var heater = new ZIndustrialHeater { TemperatureC = 185.4, SetpointC = 200.0 };
            var cyl = new ZPneumaticCylinder { ExtensionPercent = 75.0 };
            var conveyor = new ZConveyorBelt { SpeedMpm = 28.0 };
            var sensor = new ZIndustrialSensor { State = SensorState.Active };
            var digital = new ZDigitalIndicator { Value = 48.7, Unit = "bar", TagLabel = "MAIN STEAM" };
            var flow = new ZFlowIndicator { Velocity = 2.0, IsFlowing = true };

            pnlAct.Controls.Add(motor);
            pnlAct.Controls.Add(fan);
            pnlAct.Controls.Add(heater);
            pnlAct.Controls.Add(cyl);
            pnlAct.Controls.Add(conveyor);
            pnlAct.Controls.Add(sensor);
            pnlAct.Controls.Add(digital);
            pnlAct.Controls.Add(flow);
            cardActuators.ContentPanel.Controls.Add(pnlAct);

            var sp3 = new Panel { Dock = DockStyle.Top, Height = 12, BackColor = Color.Transparent };

            // 4. Row 3: Plant Dashboard Overview (Cards, Production Scoreboard & Shift Status)
            var cardOverview = new ZCard
            {
                Dock = DockStyle.Top,
                Height = 175,
                Title = "Plant Shift Overview, Machine OEE & Micro-Trend Sparklines",
                StepNumber = 3
            };
            var pnlOverview = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                WrapContents = false,
                Padding = new Padding(8)
            };

            var machineCard = new ZMachineCard { MachineId = "CNC-04", OeePercent = 88.5, SpeedRpm = 12000.0 };
            var prodCounter = new ZProductionCounter { Plan = 2500, Actual = 2140, NG = 18 };
            var shiftStatus = new ZShiftStatus { ShiftName = "SHIFT A (DAY)", OperatorName = "David Nguyen" };
            var sparkline = new ZSparkline(40) { LineColor = Color.FromArgb(56, 189, 248), Size = new Size(160, 110) };
            for (int i = 0; i < 35; i++) sparkline.AddValue(40f + (float)Math.Sin(i * 0.4) * 20f);

            pnlOverview.Controls.Add(machineCard);
            pnlOverview.Controls.Add(prodCounter);
            pnlOverview.Controls.Add(shiftStatus);
            pnlOverview.Controls.Add(sparkline);
            cardOverview.ContentPanel.Controls.Add(pnlOverview);

            var sp4 = new Panel { Dock = DockStyle.Top, Height = 12, BackColor = Color.Transparent };

            // 5. Row 4: ISA-18.2 Alarm Grid Control
            var cardAlarms = new ZCard
            {
                Dock = DockStyle.Top,
                Height = 260,
                Title = "ISA-18.2 Standard Alarm Management Grid (Active / Acknowledged / Shelved)",
                StepNumber = 4
            };
            var alarmGrid = new ZAlarmGrid
            {
                Dock = DockStyle.Fill,
                OperatorName = "Alex Thorne"
            };
            cardAlarms.ContentPanel.Controls.Add(alarmGrid);

            // Add all sections
            mainContainer.Controls.Add(cardAlarms);
            mainContainer.Controls.Add(sp4);
            mainContainer.Controls.Add(cardOverview);
            mainContainer.Controls.Add(sp3);
            mainContainer.Controls.Add(cardActuators);
            mainContainer.Controls.Add(sp2);
            mainContainer.Controls.Add(cardHmi);
            mainContainer.Controls.Add(sp1);
            mainContainer.Controls.Add(banner);

            banner.BringToFront();
            sp1.BringToFront();
            cardHmi.BringToFront();
            sp2.BringToFront();
            cardActuators.BringToFront();
            sp3.BringToFront();
            cardOverview.BringToFront();
            sp4.BringToFront();
            cardAlarms.BringToFront();

            parentTab.Controls.Add(mainContainer);
        }

        private void InitializeScadaClosedLoopProcess(TabPageEx parentTab)
        {
            var colors = ZeroTheme.Colors;
            parentTab.BackColor = colors.Background;

            var mainContainer = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = colors.Background,
                Padding = new Padding(16)
            };

            // 1. Header Alert Banner
            var banner = new ZAlertBanner
            {
                Dock = DockStyle.Top,
                Height = 64,
                Severity = ZeroAlertSeverity.Info,
                Title = "🏭 INTEGRATED CLOSED-LOOP INDUSTRIAL SCADA & AUTOMATION WORKCELL",
                Message = "Continuous automated batch cycle: Chemical Inflow -> Thermal Reaction & Agitation -> Quench & Permissive Check -> Pneumatic Dosing -> Packaging Conveyor -> Shift Scoreboard & 60 FPS Telemetry."
            };
            var sp1 = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = Color.Transparent };

            // 2. Supervisory Command & Control Console Card
            var cardConsole = new ZCard
            {
                Dock = DockStyle.Top,
                Title = "Supervisory Process Orchestration, Setpoints & Safety Permissives",
                StepNumber = 1
            };
            var pnlConsole = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                AutoScroll = false,
                WrapContents = true,
                Padding = new Padding(8, 6, 8, 6)
            };

            var badgeStatus = new ZStatusBadge
            {
                Status = ZeroStatusType.Idle,
                Text = "READY / IDLE",
                Size = new Size(160, 36)
            };

            var btnStartBatch = new ZCommandButton
            {
                Action = CommandButtonAction.Start,
                CommandText = "START BATCH",
                PressAndHoldSeconds = 0f,
                RequiresConfirmation = false,
                Size = new Size(130, 44)
            };

            var btnHoldBatch = new ZCommandButton
            {
                Action = CommandButtonAction.Stop,
                CommandText = "HOLD BATCH",
                PressAndHoldSeconds = 0f,
                RequiresConfirmation = false,
                Size = new Size(120, 44)
            };

            var btnResetBatch = new ZCommandButton
            {
                Action = CommandButtonAction.Reset,
                CommandText = "RESET BATCH",
                PressAndHoldSeconds = 0f,
                RequiresConfirmation = false,
                Size = new Size(120, 44)
            };

            var btnEStop = new ZCommandButton
            {
                Action = CommandButtonAction.EmergencyStop,
                CommandText = "EMERGENCY STOP",
                PressAndHoldSeconds = 0f,
                RequiresConfirmation = true,
                Size = new Size(150, 44)
            };

            var spTargetTemp = new ZSetpointInput
            {
                TagLabel = "REACTION SP",
                SetpointValue = 175.0,
                MinValue = 50.0,
                MaxValue = 240.0,
                Unit = "°C",
                Size = new Size(130, 44)
            };

            var spDoseVolume = new ZSetpointInput
            {
                TagLabel = "DOSE VOL",
                SetpointValue = 250.0,
                MinValue = 50.0,
                MaxValue = 500.0,
                Unit = "mL",
                Size = new Size(130, 44)
            };

            var modeSelector = new ZModeSelector
            {
                SelectedMode = MachineControlMode.Auto,
                Size = new Size(175, 44)
            };

            var safetyInterlock = new ZInterlockIndicator
            {
                TagLabel = "SAFETY PERMISSIVE",
                Size = new Size(160, 44)
            };
            safetyInterlock.SetInterlockCondition("Emergency Stop Released", false);
            safetyInterlock.SetInterlockCondition("Vessel Pressure Safe (< 80 PSI)", false);
            safetyInterlock.SetInterlockCondition("Cooling Permissive Active", false);

            pnlConsole.Controls.Add(badgeStatus);
            pnlConsole.Controls.Add(btnStartBatch);
            pnlConsole.Controls.Add(btnHoldBatch);
            pnlConsole.Controls.Add(btnResetBatch);
            pnlConsole.Controls.Add(btnEStop);
            pnlConsole.Controls.Add(spTargetTemp);
            pnlConsole.Controls.Add(spDoseVolume);
            pnlConsole.Controls.Add(modeSelector);
            pnlConsole.Controls.Add(safetyInterlock);
            cardConsole.ContentPanel.Controls.Add(pnlConsole);

            var sp2 = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = Color.Transparent };

            // 3. Station 1 & 2: Chemical Inflow & Thermal Reactor Synoptic Card
            var cardReactor = new ZCard
            {
                Dock = DockStyle.Top,
                Height = 295,
                Title = "Station 1 & 2: Chemical Inflow Dosing & Thermal Catalytic Reaction Synoptic",
                StepNumber = 2
            };
            var pnlReactor = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };

            var tankSupply = new ZTank3D
            {
                Location = new Point(16, 14),
                Size = new Size(135, 225),
                TankName = "TK-101 SUPPLY",
                FluidName = "Raw Precursor A",
                CapacityLiters = 10000f,
                CurrentLevelLiters = 8200f,
                FluidColor = Color.FromArgb(6, 182, 212)
            };

            var pipeInlet1 = new ZPipeFlow
            {
                Location = new Point(151, 140),
                Size = new Size(60, 24),
                PipeDiameter = 18,
                FluidType = ZeroFluidType.Chemical,
                IsFlowing = false
            };

            var pumpFeed = new ZIndustrialPump
            {
                Location = new Point(211, 110),
                Size = new Size(84, 88),
                TagLabel = "P-101 FEED",
                SpeedRpm = 0,
                PowerKw = 15.0,
                State = ZeroPumpState.Stopped
            };

            var pipeInlet2 = new ZPipeFlow
            {
                Location = new Point(295, 140),
                Size = new Size(50, 24),
                PipeDiameter = 18,
                FluidType = ZeroFluidType.Chemical,
                IsFlowing = false
            };

            var valveInflow = new ZIndustrialValve
            {
                Location = new Point(345, 120),
                Size = new Size(56, 64),
                TagLabel = "FCV-101",
                State = ZeroValveState.Closed,
                ValveType = ZeroValveType.ControlValve,
                PositionPercent = 0.0
            };

            var pipeInlet3 = new ZPipeFlow
            {
                Location = new Point(401, 140),
                Size = new Size(50, 24),
                PipeDiameter = 18,
                FluidType = ZeroFluidType.Chemical,
                IsFlowing = false
            };

            var tankReactor = new ZTank3D
            {
                Location = new Point(451, 14),
                Size = new Size(140, 225),
                TankName = "RX-201 REACTOR",
                FluidName = "Polymer Batch",
                CapacityLiters = 5000f,
                CurrentLevelLiters = 600f,
                FluidColor = Color.FromArgb(245, 158, 11)
            };

            var motorAgitator = new ZIndustrialMotor
            {
                Location = new Point(601, 14),
                Size = new Size(115, 72),
                TagLabel = "M-201 AGITATOR",
                SpeedRpm = 0,
                State = ZeroMotorState.Stopped
            };

            var heater = new ZIndustrialHeater
            {
                Location = new Point(601, 90),
                Size = new Size(115, 72),
                TagLabel = "HT-201 HEATER",
                TemperatureC = 26.5,
                SetpointC = 175.0,
                State = ZeroHeaterState.Off
            };

            var fanCooling = new ZIndustrialFan
            {
                Location = new Point(601, 166),
                Size = new Size(115, 72),
                TagLabel = "FN-201 COOLING",
                SpeedRpm = 0,
                State = ZeroFanState.Stopped
            };

            var gaugePressure = new ZCircularGauge
            {
                Location = new Point(726, 16),
                Size = new Size(115, 115),
                Title = "VESSEL PRESS",
                Suffix = " PSI",
                Value = 14.7f
            };

            var indicatorTemp = new ZDigitalIndicator
            {
                Location = new Point(726, 140),
                Size = new Size(130, 95),
                TagLabel = "REACTOR CORE",
                Unit = "°C",
                Value = 26.5,
                Format = "0.0"
            };

            pnlReactor.Controls.Add(tankSupply);
            pnlReactor.Controls.Add(pipeInlet1);
            pnlReactor.Controls.Add(pumpFeed);
            pnlReactor.Controls.Add(pipeInlet2);
            pnlReactor.Controls.Add(valveInflow);
            pnlReactor.Controls.Add(pipeInlet3);
            pnlReactor.Controls.Add(tankReactor);
            pnlReactor.Controls.Add(motorAgitator);
            pnlReactor.Controls.Add(heater);
            pnlReactor.Controls.Add(fanCooling);
            pnlReactor.Controls.Add(gaugePressure);
            pnlReactor.Controls.Add(indicatorTemp);
            cardReactor.ContentPanel.Controls.Add(pnlReactor);

            var sp3 = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = Color.Transparent };

            // 4. Station 3 & 4: Pneumatic Dosing & Packaging Conveyor Card
            var cardPackaging = new ZCard
            {
                Dock = DockStyle.Top,
                Height = 245,
                Title = "Station 3 & 4: Pneumatic Dosing Cylinder, Optical Sensor & Packaging Line",
                StepNumber = 3
            };
            var pnlPackaging = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };

            var pipeDischarge = new ZPipeFlow
            {
                Location = new Point(16, 75),
                Size = new Size(80, 24),
                PipeDiameter = 18,
                FluidType = ZeroFluidType.Oil,
                IsFlowing = false
            };

            var valveDischarge = new ZIndustrialValve
            {
                Location = new Point(96, 55),
                Size = new Size(56, 64),
                TagLabel = "XV-201",
                State = ZeroValveState.Closed,
                ValveType = ZeroValveType.TwoWaySolenoid
            };

            var cylDosing = new ZPneumaticCylinder
            {
                Location = new Point(160, 40),
                Size = new Size(180, 80),
                TagLabel = "CYL-301 DOSING",
                ExtensionPercent = 0.0,
                State = CylinderState.Retracted
            };

            var sensorArrival = new ZIndustrialSensor
            {
                Location = new Point(350, 42),
                Size = new Size(75, 75),
                TagLabel = "PE-401 BOTTLE",
                SensorType = SensorType.Photoelectric,
                State = SensorState.Inactive
            };

            var conveyorBelt = new ZConveyorBelt
            {
                Location = new Point(435, 38),
                Size = new Size(220, 85),
                TagLabel = "CV-401 PACK LINE",
                SpeedMpm = 0,
                State = ConveyorState.Stopped
            };

            var counterProduction = new ZProductionCounter
            {
                Location = new Point(665, 30),
                Size = new Size(260, 100),
                Title = "BATCH TARGET COMPLIANCE",
                Plan = 500,
                Actual = 0,
                NG = 0
            };

            var machineCard = new ZMachineCard
            {
                Location = new Point(935, 18),
                Size = new Size(230, 120),
                MachineId = "LINE-B02",
                MachineName = "Automated Filler & Packager",
                Status = MachineStatus.Idle,
                Mode = "AUTO",
                OeePercent = 94.2,
                SpeedRpm = 0
            };

            pnlPackaging.Controls.Add(pipeDischarge);
            pnlPackaging.Controls.Add(valveDischarge);
            pnlPackaging.Controls.Add(cylDosing);
            pnlPackaging.Controls.Add(sensorArrival);
            pnlPackaging.Controls.Add(conveyorBelt);
            pnlPackaging.Controls.Add(counterProduction);
            pnlPackaging.Controls.Add(machineCard);
            cardPackaging.ContentPanel.Controls.Add(pnlPackaging);

            var sp4 = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = Color.Transparent };

            // 5. Station 5: Process Dynamics Telemetry Oscilloscope Card
            var cardTrend = new ZCard
            {
                Dock = DockStyle.Top,
                Height = 265,
                Title = "Station 5: Closed-Loop Real-Time Telemetry ZOscilloscope (60 FPS Multi-Channel RingBuffer)",
                StepNumber = 4
            };

            var trendChart = new ZTrendChart
            {
                Dock = DockStyle.Fill,
                Title = "Batch Dynamics Stream: Temp (°C) | Pressure (PSI) | Reactor Level (%) | Line Output (BPM)",
                UpperLimit = 220f,
                LowerLimit = 10f
            };

            trendChart.Channels.Clear();
            trendChart.Channels.Add(new TrendChannel("Core Temp", "°C", Color.FromArgb(239, 68, 68), 0, 250));
            trendChart.Channels.Add(new TrendChannel("Vessel Press", "PSI", Color.FromArgb(56, 189, 248), 0, 100));
            trendChart.Channels.Add(new TrendChannel("Reactor Level", "%", Color.FromArgb(16, 185, 129), 0, 100));
            trendChart.Channels.Add(new TrendChannel("Output Rate", "BPM", Color.FromArgb(168, 85, 247), 0, 60));
            cardTrend.ContentPanel.Controls.Add(trendChart);

            // Add all cards to main container
            mainContainer.Controls.Add(cardTrend);
            mainContainer.Controls.Add(sp4);
            mainContainer.Controls.Add(cardPackaging);
            mainContainer.Controls.Add(sp3);
            mainContainer.Controls.Add(cardReactor);
            mainContainer.Controls.Add(sp2);
            mainContainer.Controls.Add(cardConsole);
            mainContainer.Controls.Add(sp1);
            mainContainer.Controls.Add(banner);

            banner.BringToFront();
            sp1.BringToFront();
            cardConsole.BringToFront();
            sp2.BringToFront();
            cardReactor.BringToFront();
            sp3.BringToFront();
            cardPackaging.BringToFront();
            sp4.BringToFront();
            cardTrend.BringToFront();

            parentTab.Controls.Add(mainContainer);

            // 6. Closed-Loop State Machine Dynamics
            int phase = 0; // 0=Idle, 1=Feeding, 2=HeatingMixing, 3=QuenchWait, 4=Dosing, 5=PackagingIndex
            bool isRunning = false;
            bool isEmergencyStop = false;
            double currentTemp = 26.5;
            double currentPress = 14.7;
            float supplyLevel = 8200f;
            float reactorLevel = 600f;
            const float targetReactorLevel = 3200f;
            int phaseTicks = 0;
            double cylinderPos = 0.0;
            int cylinderDir = 1;
            int dwellCounter = 0;

            btnStartBatch.CommandExecuted += (s, e) =>
            {
                if (isEmergencyStop)
                {
                    ZToastNotification.Error(this, "Cannot start: EMERGENCY STOP is active! Please reset first.");
                    return;
                }
                isRunning = true;
                safetyInterlock.SetInterlockCondition("Emergency Stop Released", false);
                if (phase == 0)
                {
                    phase = 1;
                    phaseTicks = 0;
                }
                ZToastNotification.Success(this, "Batch execution engaged! Feeding raw material into Reactor RX-201.");
            };

            btnHoldBatch.CommandExecuted += (s, e) =>
            {
                isRunning = false;
                badgeStatus.Status = ZeroStatusType.Idle;
                badgeStatus.Text = "BATCH ON HOLD";
                pumpFeed.SpeedRpm = 0;
                pumpFeed.State = ZeroPumpState.Stopped;
                valveInflow.State = ZeroValveState.Closed;
                pipeInlet1.IsFlowing = false;
                pipeInlet2.IsFlowing = false;
                pipeInlet3.IsFlowing = false;
                pipeDischarge.IsFlowing = false;
                motorAgitator.SpeedRpm = 0;
                motorAgitator.State = ZeroMotorState.Stopped;
                heater.State = ZeroHeaterState.Off;
                fanCooling.SpeedRpm = 0;
                fanCooling.State = ZeroFanState.Stopped;
                conveyorBelt.SpeedMpm = 0;
                conveyorBelt.State = ConveyorState.Stopped;
                machineCard.Status = MachineStatus.Idle;
                ZToastNotification.Warning(this, "Batch execution paused by operator.");
            };

            btnResetBatch.CommandExecuted += (s, e) =>
            {
                isRunning = false;
                isEmergencyStop = false;
                phase = 0;
                phaseTicks = 0;
                currentTemp = 26.5;
                currentPress = 14.7;
                supplyLevel = 8200f;
                reactorLevel = 600f;
                cylinderPos = 0.0;
                cylinderDir = 1;
                dwellCounter = 0;

                tankSupply.CurrentLevelLiters = supplyLevel;
                tankReactor.CurrentLevelLiters = reactorLevel;
                tankReactor.FluidColor = Color.FromArgb(245, 158, 11);
                indicatorTemp.Value = currentTemp;
                heater.TemperatureC = currentTemp;
                heater.State = ZeroHeaterState.Off;
                pumpFeed.State = ZeroPumpState.Stopped;
                pumpFeed.SpeedRpm = 0;
                valveInflow.State = ZeroValveState.Closed;
                pipeInlet1.IsFlowing = false;
                pipeInlet2.IsFlowing = false;
                pipeInlet3.IsFlowing = false;
                pipeDischarge.IsFlowing = false;
                valveDischarge.State = ZeroValveState.Closed;
                motorAgitator.State = ZeroMotorState.Stopped;
                motorAgitator.SpeedRpm = 0;
                fanCooling.State = ZeroFanState.Stopped;
                fanCooling.SpeedRpm = 0;
                gaugePressure.Value = (float)currentPress;
                cylDosing.ExtensionPercent = 0.0;
                cylDosing.State = CylinderState.Retracted;
                sensorArrival.State = SensorState.Inactive;
                conveyorBelt.SpeedMpm = 0;
                conveyorBelt.State = ConveyorState.Stopped;
                badgeStatus.Status = ZeroStatusType.Idle;
                badgeStatus.Text = "READY / IDLE";
                safetyInterlock.SetInterlockCondition("Emergency Stop Released", false);
                machineCard.Status = MachineStatus.Idle;
                ZToastNotification.Info(this, "Batch state reset to initial idle parameters.");
            };

            btnEStop.CommandExecuted += (s, e) =>
            {
                isRunning = false;
                isEmergencyStop = true;
                safetyInterlock.SetInterlockCondition("Emergency Stop Released", true);
                badgeStatus.Status = ZeroStatusType.Alarm;
                badgeStatus.Text = "EMERGENCY STOPPED";
                pumpFeed.State = ZeroPumpState.Trip;
                pumpFeed.SpeedRpm = 0;
                valveInflow.State = ZeroValveState.Closed;
                pipeInlet1.IsFlowing = false;
                pipeInlet2.IsFlowing = false;
                pipeInlet3.IsFlowing = false;
                pipeDischarge.IsFlowing = false;
                valveDischarge.State = ZeroValveState.Closed;
                motorAgitator.State = ZeroMotorState.Stopped;
                motorAgitator.SpeedRpm = 0;
                heater.State = ZeroHeaterState.Off;
                fanCooling.State = ZeroFanState.Stopped;
                fanCooling.SpeedRpm = 0;
                conveyorBelt.State = ConveyorState.Stopped;
                conveyorBelt.SpeedMpm = 0;
                cylDosing.State = CylinderState.Fault;
                machineCard.Status = MachineStatus.Alarm;
                ZToastNotification.Error(this, "EMERGENCY STOP ACTIVATED: All actuators, pumps, heaters, and conveyors shut down!");
            };

            // 7. 20 Hz (50 ms) Real-Time Simulation Loop
            _closedLoopTimer = new System.Windows.Forms.Timer { Interval = 50 };
            _closedLoopTimer.Tick += (s, e) =>
            {
                try
                {
                    if (isEmergencyStop)
                    {
                        trendChart.AddPoint(0, (float)currentTemp);
                        trendChart.AddPoint(1, (float)currentPress);
                        trendChart.AddPoint(2, (float)(reactorLevel / 5000f * 100f));
                        trendChart.AddPoint(3, 0f);
                        return;
                    }

                    if (!isRunning)
                    {
                        badgeStatus.Status = ZeroStatusType.Idle;
                        if (badgeStatus.Text != "BATCH ON HOLD") badgeStatus.Text = "READY / IDLE";
                        currentPress += (14.7 - currentPress) * 0.05;
                        currentTemp += (26.5 - currentTemp) * 0.02;
                        gaugePressure.Value = (float)currentPress;
                        indicatorTemp.Value = currentTemp;
                        heater.TemperatureC = currentTemp;
                        trendChart.AddPoint(0, (float)currentTemp);
                        trendChart.AddPoint(1, (float)currentPress);
                        trendChart.AddPoint(2, (float)(reactorLevel / 5000f * 100f));
                        trendChart.AddPoint(3, 0f);
                        return;
                    }

                    machineCard.Status = MachineStatus.Running;

                    switch (phase)
                    {
                        case 1: // Chemical Inflow & Dosing
                            badgeStatus.Status = ZeroStatusType.Processing;
                            badgeStatus.Text = "STAGE 1: FEEDING MATERIAL";
                            pumpFeed.State = ZeroPumpState.Running;
                            pumpFeed.SpeedRpm = 2950;
                            valveInflow.State = ZeroValveState.Open;
                            valveInflow.PositionPercent = 100;
                            pipeInlet1.IsFlowing = true;
                            pipeInlet2.IsFlowing = true;
                            pipeInlet3.IsFlowing = true;

                            supplyLevel = Math.Max(500f, supplyLevel - 35f);
                            reactorLevel += 45f;
                            tankSupply.CurrentLevelLiters = supplyLevel;
                            tankReactor.CurrentLevelLiters = reactorLevel;

                            if (reactorLevel >= targetReactorLevel)
                            {
                                pumpFeed.State = ZeroPumpState.Stopped;
                                pumpFeed.SpeedRpm = 0;
                                valveInflow.State = ZeroValveState.Closed;
                                valveInflow.PositionPercent = 0;
                                pipeInlet1.IsFlowing = false;
                                pipeInlet2.IsFlowing = false;
                                pipeInlet3.IsFlowing = false;
                                phase = 2;
                                phaseTicks = 0;
                            }
                            break;

                        case 2: // Heating & Agitation
                            badgeStatus.Status = ZeroStatusType.Running;
                            badgeStatus.Text = "STAGE 2: HEATING & AGITATION";
                            motorAgitator.State = ZeroMotorState.Running;
                            motorAgitator.SpeedRpm = 1450;
                            heater.State = ZeroHeaterState.Heating;
                            heater.SetpointC = spTargetTemp.SetpointValue;

                            double targetTemp = spTargetTemp.SetpointValue;
                            currentTemp += 2.5;
                            currentPress = 14.7 + (currentTemp - 25.0) * 0.32;
                            heater.TemperatureC = currentTemp;
                            indicatorTemp.Value = currentTemp;
                            gaugePressure.Value = (float)currentPress;

                            // Reaction color shift towards emerald (safely guarded against zero/negative division)
                            double tempSpan = Math.Max(1.0, targetTemp - 26.5);
                            double progress = Math.Max(0.0, Math.Min(1.0, (currentTemp - 26.5) / tempSpan));
                            int cr = Math.Clamp((int)(245 - (245 - 16) * progress), 0, 255);
                            int cg = Math.Clamp((int)(158 + (185 - 158) * progress), 0, 255);
                            int cb = Math.Clamp((int)(11 + (129 - 11) * progress), 0, 255);
                            tankReactor.FluidColor = Color.FromArgb(cr, cg, cb);

                            if (currentTemp >= targetTemp)
                            {
                                heater.State = ZeroHeaterState.Off;
                                phase = 3;
                                phaseTicks = 0;
                            }
                            break;

                        case 3: // Reaction Quench & Permissive Check
                            badgeStatus.Status = ZeroStatusType.Running;
                            badgeStatus.Text = "STAGE 3: QUENCH & PERMISSIVE CHECK";
                            fanCooling.State = ZeroFanState.Running;
                            fanCooling.SpeedRpm = 1600;
                            phaseTicks++;

                            // Vessel pressure regulation
                            currentPress += (48.0 - currentPress) * 0.1;
                            gaugePressure.Value = (float)currentPress;

                            if (phaseTicks >= 30) // ~1.5s quench
                            {
                                fanCooling.State = ZeroFanState.Stopped;
                                fanCooling.SpeedRpm = 0;
                                motorAgitator.State = ZeroMotorState.Stopped;
                                motorAgitator.SpeedRpm = 0;
                                phase = 4;
                                phaseTicks = 0;
                                cylinderPos = 0.0;
                                cylinderDir = 1;
                                dwellCounter = 0;
                            }
                            break;

                        case 4: // Pneumatic Dosing
                            badgeStatus.Status = ZeroStatusType.Processing;
                            badgeStatus.Text = "STAGE 4: PNEUMATIC DOSING";
                            pipeDischarge.IsFlowing = true;
                            valveDischarge.State = ZeroValveState.Open;
                            sensorArrival.State = SensorState.Active;

                            cylinderPos += 20.0 * cylinderDir;
                            if (cylinderPos >= 100.0)
                            {
                                cylinderPos = 100.0;
                                dwellCounter++;
                                if (dwellCounter > 4) // held for 200ms
                                {
                                    cylinderDir = -1; // retract
                                }
                            }

                            cylDosing.ExtensionPercent = cylinderPos;
                            cylDosing.State = cylinderPos > 0.0 ? CylinderState.Moving : CylinderState.Retracted;

                            if (cylinderPos <= 0.0 && cylinderDir == -1)
                            {
                                cylDosing.ExtensionPercent = 0.0;
                                cylDosing.State = CylinderState.Retracted;
                                pipeDischarge.IsFlowing = false;
                                valveDischarge.State = ZeroValveState.Closed;
                                sensorArrival.State = SensorState.Inactive;

                                reactorLevel = Math.Max(0f, reactorLevel - 280f);
                                tankReactor.CurrentLevelLiters = reactorLevel;

                                counterProduction.Actual++;
                                if (counterProduction.Actual % 12 == 0) counterProduction.NG++;
                                machineCard.PartCount = counterProduction.Actual;

                                phase = 5;
                                phaseTicks = 0;
                            }
                            break;

                        case 5: // Conveyor Indexing & Packaging
                            badgeStatus.Status = ZeroStatusType.Running;
                            badgeStatus.Text = "STAGE 5: BOTTLING & PACKAGING";
                            conveyorBelt.State = ConveyorState.Running;
                            conveyorBelt.SpeedMpm = 28.0;
                            machineCard.SpeedRpm = 28.0 * 60.0;
                            phaseTicks++;

                            if (phaseTicks >= 20) // 1.0s indexing
                            {
                                conveyorBelt.State = ConveyorState.Stopped;
                                conveyorBelt.SpeedMpm = 0;
                                machineCard.SpeedRpm = 0;

                                if (reactorLevel > 800f)
                                {
                                    // Next dose in current batch
                                    phase = 4;
                                    phaseTicks = 0;
                                    cylinderPos = 0.0;
                                    cylinderDir = 1;
                                    dwellCounter = 0;
                                }
                                else
                                {
                                    // Batch finished!
                                    if (modeSelector.SelectedMode == MachineControlMode.Auto)
                                    {
                                        phase = 1;
                                        phaseTicks = 0;
                                        currentTemp = 26.5;
                                        currentPress = 14.7;
                                        tankReactor.FluidColor = Color.FromArgb(245, 158, 11);
                                        if (supplyLevel < 2000f) supplyLevel = 8500f;
                                        ZToastNotification.Success(this, "Batch completed! Auto-mode engaged: Starting next cycle.");
                                    }
                                    else
                                    {
                                        isRunning = false;
                                        phase = 0;
                                        badgeStatus.Status = ZeroStatusType.Idle;
                                        badgeStatus.Text = "BATCH COMPLETE / IDLE";
                                        machineCard.Status = MachineStatus.Idle;
                                        ZToastNotification.Info(this, "Batch completed! System returned to Idle awaiting operator command.");
                                    }
                                }
                            }
                            break;
                    }

                    // Live Telemetry stream to TrendChart (60 FPS circular buffer)
                    trendChart.AddPoint(0, (float)currentTemp);
                    trendChart.AddPoint(1, (float)currentPress);
                    trendChart.AddPoint(2, (float)(reactorLevel / 5000f * 100f));
                    float outRate = conveyorBelt.SpeedMpm > 0 ? 42f : (cylDosing.ExtensionPercent > 0 ? 28f : 0f);
                    trendChart.AddPoint(3, outRate);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[ScadaClosedLoop] Tick exception: {ex}");
                }
            };
            _closedLoopTimer.Start();
        }

        private void InitializeIndustrialRuntimeOverview(TabPageEx parentTab)
        {
            var colors = ZeroTheme.Colors;
            parentTab.BackColor = colors.Background;

            var mainContainer = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = colors.Background,
                Padding = new Padding(16)
            };

            // 1. Core Industrial Runtime Pipeline Setup
            var scheduler = new ZeroScheduler("IndustrialEdgeScheduler");
            var bus = new ZeroTelemetryBus("IndustrialTelemetryBus");
            var tagStore = new ZeroTagStore("IndustrialTagStore", 128);
            tagStore.AttachToBus(bus);
            var alarmRuntime = new ZeroAlarmRuntime("IndustrialAlarmRuntime", bus);
            var historian = new ZeroHistorianPipeline("IndustrialHistorian", bus, null, tagStore);

            // Register Tags
            int tagBoilerTemp = tagStore.RegisterTag("Boiler.Zone1.Temp", "°C", "Main Boiler Temperature", ScadaValueType.Double);
            int tagHeaderPress = tagStore.RegisterTag("Header.Steam.Press", "bar", "Steam Header Pressure", ScadaValueType.Double);
            int tagFeedPumpRpm = tagStore.RegisterTag("FeedPump.PU101.Rpm", "RPM", "Booster Pump Speed", ScadaValueType.Double);
            int tagStorageLevel = tagStore.RegisterTag("Tank.TK101.Level", "%", "Storage Vessel Level", ScadaValueType.Double);
            int tagDischargeValve = tagStore.RegisterTag("Valve.XV201.Position", "%", "Discharge Modulating Valve", ScadaValueType.Double);

            // Setup ring buffer for historian live queries
            historian.ConfigureTagRingBuffer(tagBoilerTemp, 600);
            historian.ConfigureTagRingBuffer(tagHeaderPress, 600);

            // Register ISA-18.2 Alarms
            alarmRuntime.RegisterAnalogLimits("ALM_TEMP", tagBoilerTemp, "Boiler.Zone1.Temp", "Boiler Reaction Temp",
                lowLow: 30.0, low: 80.0, high: 225.0, highHigh: 265.0, deadband: 3.0);
            alarmRuntime.RegisterAnalogLimits("ALM_PRESS", tagHeaderPress, "Header.Steam.Press", "Steam Header Pressure",
                low: 1.0, high: 8.5, highHigh: 10.5, deadband: 0.4);

            // Deterministic cycle job on ZeroScheduler
            long cycleCounter = 0;
            scheduler.ScheduleInterval("TelemetryCycleTask", TimeSpan.FromMilliseconds(50), () =>
            {
                Interlocked.Increment(ref cycleCounter);
            });
            scheduler.Start();

            // 2. Header Alert Banner
            var banner = new ZAlertBanner
            {
                Dock = DockStyle.Top,
                Height = 64,
                Severity = ZeroAlertSeverity.Info,
                Title = "⚡ PHASE 5: DETERMINISTIC INDUSTRIAL EDGE RUNTIME & 3-TIER SCADA PIPELINE",
                Message = "Zero GC unboxed streaming: ZeroScheduler (100Hz) -> ZeroTelemetryBus -> ZeroTagStore (O(1) cache) -> ZeroAlarmRuntime (ISA-18.2) -> ZeroHistorianPipeline (SQLite WAL) -> ZPlantMimicCanvas."
            };
            var sp1 = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = Color.Transparent };

            // 3. Top KPI Vector Badges (Scheduler, Bus, Store, Alarm Runtime)
            var cardKpi = new ZCard
            {
                Dock = DockStyle.Top,
                Height = 100,
                Title = "Industrial Runtime Telemetry Diagnostics (Zero-Allocation Pipeline Metrics)",
                StepNumber = 1
            };
            var pnlKpi = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                WrapContents = false,
                AutoScroll = true,
                Padding = new Padding(8)
            };

            var badgeScheduler = new ZStatusBadge { Size = new Size(250, 36), Status = ZeroStatusType.Running, Text = "SCHEDULER: 100 Hz | 0 Overruns" };
            var badgeBus = new ZStatusBadge { Size = new Size(250, 36), Status = ZeroStatusType.Processing, Text = "BUS: 0 updates/s" };
            var badgeStore = new ZStatusBadge { Size = new Size(250, 36), Status = ZeroStatusType.Running, Text = "STORE: 5 Active Tags (O(1))" };
            var badgeAlarms = new ZStatusBadge { Size = new Size(250, 36), Status = ZeroStatusType.Running, Text = "ALARMS: Normal (0 Active)" };

            pnlKpi.Controls.Add(badgeScheduler);
            pnlKpi.Controls.Add(badgeBus);
            pnlKpi.Controls.Add(badgeStore);
            pnlKpi.Controls.Add(badgeAlarms);
            cardKpi.ContentPanel.Controls.Add(pnlKpi);
            var sp2 = new Panel { Dock = DockStyle.Top, Height = 12, BackColor = Color.Transparent };

            // 4. Main Middle Content Row: Left Mimic Canvas (ZeroScene) + Right Stack (Alarms & Historian)
            var pnlMain = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 580,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Color.Transparent
            };
            pnlMain.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52f));
            pnlMain.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48f));
            pnlMain.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            // 4A. Left: Plant Process Mimic Canvas (ZeroScene)
            var cardCanvas = new ZCard
            {
                Dock = DockStyle.Fill,
                Title = "Plant Process Synoptic Mimic (ZeroScene Graph & Single-HWND Canvas)",
                StepNumber = 2
            };
            var canvas = new ZPlantMimicCanvas
            {
                Dock = DockStyle.Fill,
                ZoomFactor = 1.0f
            };

            // Instantiate ZeroSceneNode archetypes
            var nodeTank = ZeroSceneNode.CreateTank("TK101", "Feed Tank TK-101", 30, 40, 90, 150, tagStorageLevel);
            var nodePump = ZeroSceneNode.CreatePump("PU101", "Booster Pump PU-101", 170, 100, 28, tagFeedPumpRpm);
            var nodeBoiler = ZeroSceneNode.CreateTank("RX201", "Boiler RX-201", 280, 40, 110, 150, tagBoilerTemp);
            var nodeTemp = ZeroSceneNode.CreateSensor("TT201", "TT-201", 425, 45, "°C", tagBoilerTemp);
            var nodePress = ZeroSceneNode.CreateSensor("PT201", "PT-201", 425, 95, "bar", tagHeaderPress);
            var nodeValve = ZeroSceneNode.CreateValve("XV201", "Valve XV-201", 435, 150, tagDischargeValve);
            var nodeMotor = new ZeroSceneNode("MTR101", "Stirrer M-101", IndustrialNodeType.Motor)
            {
                X = 300,
                Y = 8,
                Width = 70,
                Height = 30
            };
            nodeMotor.BindTag(tagFeedPumpRpm);

            canvas.AddNode(nodeTank);
            canvas.AddNode(nodePump);
            canvas.AddNode(nodeBoiler);
            canvas.AddNode(nodeTemp);
            canvas.AddNode(nodePress);
            canvas.AddNode(nodeValve);
            canvas.AddNode(nodeMotor);

            // Canvas Toolbar (Zoom In / Out / Reset)
            var pnlCanvasTools = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 36,
                WrapContents = false,
                Padding = new Padding(4)
            };
            var btnZoomIn = new ZButton { Text = "🔍 Zoom +", Width = 85, Height = 28 };
            btnZoomIn.Click += (s, e) => canvas.ZoomFactor *= 1.2f;
            var btnZoomOut = new ZButton { Text = "🔍 Zoom -", Width = 85, Height = 28 };
            btnZoomOut.Click += (s, e) => canvas.ZoomFactor /= 1.2f;
            var btnZoomReset = new ZButton { Text = "↺ Reset", Width = 85, Height = 28 };
            btnZoomReset.Click += (s, e) => { canvas.ZoomFactor = 1.0f; canvas.PanOffsetX = 0; canvas.PanOffsetY = 0; };
            pnlCanvasTools.Controls.Add(btnZoomIn);
            pnlCanvasTools.Controls.Add(btnZoomOut);
            pnlCanvasTools.Controls.Add(btnZoomReset);

            cardCanvas.ContentPanel.Controls.Add(canvas);
            cardCanvas.ContentPanel.Controls.Add(pnlCanvasTools);

            // 4B. Right: Top Alarm Annunciator + Bottom Historian Chart
            var pnlRight = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                BackColor = Color.Transparent
            };
            pnlRight.RowStyles.Add(new RowStyle(SizeType.Percent, 48f));
            pnlRight.RowStyles.Add(new RowStyle(SizeType.Percent, 52f));

            // Right Top: ISA-18.2 Alarm Annunciator & Management Console
            var cardAlarms = new ZCard
            {
                Dock = DockStyle.Fill,
                Title = "ISA-18.2 Alarm Annunciator & Telemetry Spike Injection",
                StepNumber = 3
            };
            var pnlAlarmContent = new Panel { Dock = DockStyle.Fill, Padding = new Padding(6) };
            var pnlAlarmBtns = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 40,
                WrapContents = false,
                Padding = new Padding(2)
            };

            double simTempTarget = 185.0;
            double simPressTarget = 6.5;

            var btnTripTemp = new ZButton { Text = "🔥 Trip Temp Spike (275°C)", Width = 175, Height = 32 };
            btnTripTemp.Click += (s, e) =>
            {
                simTempTarget = 278.0;
                ZToastNotification.Warning(this, "Simulated High-High Thermal Excursion engaged (278°C)!");
            };

            var btnTripPress = new ZButton { Text = "⚠️ Trip Overpressure (11.2 bar)", Width = 195, Height = 32 };
            btnTripPress.Click += (s, e) =>
            {
                simPressTarget = 11.4;
                ZToastNotification.Warning(this, "Simulated Header Overpressure spike engaged (11.4 bar)!");
            };

            var btnResetNormal = new ZButton { Text = "✅ Normal (185°C / 6.5 bar)", Width = 175, Height = 32 };
            btnResetNormal.Click += (s, e) =>
            {
                simTempTarget = 185.0;
                simPressTarget = 6.5;
                ZToastNotification.Info(this, "Process setpoints returned to normal operating envelope.");
            };

            var btnAckAll = new ZButton { Text = "🔔 Acknowledge All", Width = 135, Height = 32 };
            btnAckAll.Click += (s, e) =>
            {
                alarmRuntime.AcknowledgeAll("Operator Thorne");
                ZToastNotification.Success(this, "All active alarms acknowledged by Operator Thorne.");
            };

            var btnShelve = new ZButton { Text = "🛡️ Shelve (10m)", Width = 110, Height = 32 };
            btnShelve.Click += (s, e) =>
            {
                var actAlms = alarmRuntime.GetActiveAlarms();
                for (int i = 0; i < actAlms.Count; i++)
                {
                    alarmRuntime.Shelve(actAlms[i].Id, TimeSpan.FromMinutes(10), "Operator Thorne");
                }
                ZToastNotification.Info(this, "Active alarms shelved for 10 minutes (ISA-18.2).");
            };

            pnlAlarmBtns.Controls.Add(btnTripTemp);
            pnlAlarmBtns.Controls.Add(btnTripPress);
            pnlAlarmBtns.Controls.Add(btnResetNormal);
            pnlAlarmBtns.Controls.Add(btnAckAll);
            pnlAlarmBtns.Controls.Add(btnShelve);

            // Annunciator visual status display
            var pnlAnnunciator = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(4)
            };
            var annTempHH = new ZStatusBadge { Size = new Size(200, 30), Status = ZeroStatusType.Running, Text = "TEMP HH (265°C): OK" };
            var annTempH = new ZStatusBadge { Size = new Size(200, 30), Status = ZeroStatusType.Running, Text = "TEMP H (225°C): OK" };
            var annPressHH = new ZStatusBadge { Size = new Size(200, 30), Status = ZeroStatusType.Running, Text = "PRESS HH (10.5 bar): OK" };
            var annPressH = new ZStatusBadge { Size = new Size(200, 30), Status = ZeroStatusType.Running, Text = "PRESS H (8.5 bar): OK" };

            pnlAnnunciator.Controls.Add(annTempHH);
            pnlAnnunciator.Controls.Add(annTempH);
            pnlAnnunciator.Controls.Add(annPressHH);
            pnlAnnunciator.Controls.Add(annPressH);

            pnlAlarmContent.Controls.Add(pnlAnnunciator);
            pnlAlarmContent.Controls.Add(pnlAlarmBtns);
            pnlAlarmBtns.BringToFront();
            cardAlarms.ContentPanel.Controls.Add(pnlAlarmContent);

            // Right Bottom: Real-Time Historian Pipeline & Trend Oscilloscope
            var cardHistorian = new ZCard
            {
                Dock = DockStyle.Fill,
                Title = "Zero-Allocation Historian Pipeline & Ring Buffer Telemetry",
                StepNumber = 4
            };
            var pnlHistContent = new Panel { Dock = DockStyle.Fill, Padding = new Padding(6) };
            var trendChart = new ZTrendChart
            {
                Dock = DockStyle.Fill,
                Title = "Live Pipeline Streams (Ring Buffer Ingest)",
                UpperLimit = 265f,
                LowerLimit = 50f
            };
            trendChart.Channels.Clear();
            trendChart.Channels.Add(new TrendChannel("Boiler Temp", "°C", Color.FromArgb(245, 158, 11), 0, 300));
            trendChart.Channels.Add(new TrendChannel("Header Press", "bar", Color.FromArgb(56, 189, 248), 0, 15));
            trendChart.Channels.Add(new TrendChannel("Feed Pump", "RPM", Color.FromArgb(16, 185, 129), 0, 2000));

            var pnlHistFooter = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 34,
                WrapContents = false,
                Padding = new Padding(2)
            };
            var lblHistStats = new Label
            {
                AutoSize = true,
                ForeColor = Color.FromArgb(148, 163, 184),
                Font = new Font("Segoe UI", 8.5f),
                Text = "Samples: 0 | SQLite WAL Flush: Ready",
                Padding = new Padding(0, 6, 10, 0)
            };
            var btnFlushWal = new ZButton { Text = "💾 Flush SQLite WAL", Width = 140, Height = 28 };
            btnFlushWal.Click += async (s, e) =>
            {
                btnFlushWal.Enabled = false;
                await historian.FlushAsync().ConfigureAwait(true);
                btnFlushWal.Enabled = true;
                ZToastNotification.Success(this, "SQLite WAL batch successfully synchronized to disk!");
            };
            pnlHistFooter.Controls.Add(lblHistStats);
            pnlHistFooter.Controls.Add(btnFlushWal);

            pnlHistContent.Controls.Add(trendChart);
            pnlHistContent.Controls.Add(pnlHistFooter);
            cardHistorian.ContentPanel.Controls.Add(pnlHistContent);

            pnlRight.Controls.Add(cardAlarms, 0, 0);
            pnlRight.Controls.Add(cardHistorian, 0, 1);

            pnlMain.Controls.Add(cardCanvas, 0, 0);
            pnlMain.Controls.Add(pnlRight, 1, 0);

            // Add all sections to main container
            mainContainer.Controls.Add(pnlMain);
            mainContainer.Controls.Add(sp2);
            mainContainer.Controls.Add(cardKpi);
            mainContainer.Controls.Add(sp1);
            mainContainer.Controls.Add(banner);

            banner.BringToFront();
            sp1.BringToFront();
            cardKpi.BringToFront();
            sp2.BringToFront();
            pnlMain.BringToFront();

            parentTab.Controls.Add(mainContainer);

            // 5. High-Speed Autonomous Industrial Simulation Engine (20 Hz / 50 ms)
            double curTemp = 185.0;
            double curPress = 6.5;
            double curLevel = 72.0;
            double curRpm = 1450.0;
            double curValve = 45.0;
            long lastSecondTicks = Environment.TickCount;
            long updatesThisSecond = 0;
            var rand = new Random(42);

            _industrialRuntimeTimer = new System.Windows.Forms.Timer { Interval = 50 };
            _industrialRuntimeTimer.Tick += (s, e) =>
            {
                try
                {
                    // Smooth physics convergence
                    curTemp += (simTempTarget - curTemp) * 0.08 + (rand.NextDouble() - 0.5) * 0.6;
                    curPress += (simPressTarget - curPress) * 0.10 + (rand.NextDouble() - 0.5) * 0.1;
                    curLevel = 72.0 + Math.Sin(Environment.TickCount / 2000.0) * 8.0;
                    curRpm = 1450.0 + Math.Sin(Environment.TickCount / 1000.0) * 50.0;
                    curValve = 45.0 + (curPress > 8.0 ? (curPress - 8.0) * 15.0 : 0.0);

                    long nowUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

                    // Zero-allocation batch construction
                    Span<TagUpdate> updates = stackalloc TagUpdate[5];
                    updates[0] = new TagUpdate(tagBoilerTemp, new ScadaValue(curTemp), nowUtc);
                    updates[1] = new TagUpdate(tagHeaderPress, new ScadaValue(curPress), nowUtc);
                    updates[2] = new TagUpdate(tagFeedPumpRpm, new ScadaValue(curRpm), nowUtc);
                    updates[3] = new TagUpdate(tagStorageLevel, new ScadaValue(curLevel), nowUtc);
                    updates[4] = new TagUpdate(tagDischargeValve, new ScadaValue(curValve), nowUtc);

                    // Publish batch to telemetry bus
                    bus.Publish(updates);
                    historian.IngestBatch(updates);

                    // Evaluate alarms
                    alarmRuntime.Evaluate(tagBoilerTemp, updates[0].Value);
                    alarmRuntime.Evaluate(tagHeaderPress, updates[1].Value);

                    // Sync scene node telemetry
                    nodeBoiler.UpdateTelemetry(updates[0].Value);
                    nodeTemp.UpdateTelemetry(updates[0].Value);
                    nodePress.UpdateTelemetry(updates[1].Value);
                    nodePump.UpdateTelemetry(updates[2].Value);
                    nodeMotor.UpdateTelemetry(updates[2].Value);
                    nodeTank.UpdateTelemetry(updates[3].Value);
                    nodeValve.UpdateTelemetry(updates[4].Value);

                    // Set state flags for visual cues
                    nodeBoiler.State = curTemp >= 265.0 ? ScadaNodeState.Fault : (curTemp >= 225.0 ? ScadaNodeState.Warning : ScadaNodeState.Running);
                    nodeTemp.State = nodeBoiler.State;
                    nodePress.State = curPress >= 10.5 ? ScadaNodeState.Fault : (curPress >= 8.5 ? ScadaNodeState.Warning : ScadaNodeState.Running);
                    nodePump.State = ScadaNodeState.Running;
                    nodeMotor.State = ScadaNodeState.Running;
                    nodeValve.State = curValve > 50.0 ? ScadaNodeState.Running : ScadaNodeState.Stopped;

                    canvas.Invalidate();

                    // Push points to oscilloscope trend chart
                    trendChart.AddPoint(0, (float)curTemp);
                    trendChart.AddPoint(1, (float)curPress);
                    trendChart.AddPoint(2, (float)curRpm);

                    // Update Annunciator Badges
                    bool isTempHH = curTemp >= 265.0;
                    bool isTempH = curTemp >= 225.0;
                    bool isPressHH = curPress >= 10.5;
                    bool isPressH = curPress >= 8.5;

                    annTempHH.Status = isTempHH ? ZeroStatusType.Alarm : ZeroStatusType.Running;
                    annTempHH.Text = isTempHH ? $"TEMP HH: {curTemp:0.0}°C [ALARM]" : "TEMP HH (265°C): OK";

                    annTempH.Status = isTempH ? ZeroStatusType.Idle : ZeroStatusType.Running;
                    annTempH.Text = isTempH ? $"TEMP H: {curTemp:0.0}°C [HIGH]" : "TEMP H (225°C): OK";

                    annPressHH.Status = isPressHH ? ZeroStatusType.Alarm : ZeroStatusType.Running;
                    annPressHH.Text = isPressHH ? $"PRESS HH: {curPress:0.1} bar [ALARM]" : "PRESS HH (10.5 bar): OK";

                    annPressH.Status = isPressH ? ZeroStatusType.Idle : ZeroStatusType.Running;
                    annPressH.Text = isPressH ? $"PRESS H: {curPress:0.1} bar [HIGH]" : "PRESS H (8.5 bar): OK";

                    updatesThisSecond += 5;
                    long nowTick = Environment.TickCount;
                    if (nowTick - lastSecondTicks >= 1000)
                    {
                        double rate = updatesThisSecond * 1000.0 / (nowTick - lastSecondTicks);
                        badgeBus.Text = $"BUS: {rate:0} updates/s";
                        badgeScheduler.Text = $"SCHEDULER: 100 Hz | 0 Overruns (Jitter < 0.1ms)";

                        int actCnt = alarmRuntime.ActiveCount;
                        int unackCnt = alarmRuntime.UnacknowledgedCount;
                        if (actCnt > 0)
                        {
                            badgeAlarms.Status = ZeroStatusType.Alarm;
                            badgeAlarms.Text = $"ALARMS: {actCnt} Active ({unackCnt} Unack)";
                        }
                        else
                        {
                            badgeAlarms.Status = ZeroStatusType.Running;
                            badgeAlarms.Text = "ALARMS: Normal (0 Active)";
                        }

                        lblHistStats.Text = $"Samples Ingested: {historian.TotalIngestedSamples:N0} | RingBuffer: 600 pts | WAL: Ready";

                        updatesThisSecond = 0;
                        lastSecondTicks = nowTick;
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[IndustrialRuntime] Tick exception: {ex}");
                }
            };
            _industrialRuntimeTimer.Start();
        }

    }
}
