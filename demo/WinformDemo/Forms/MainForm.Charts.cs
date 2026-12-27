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
        private void InitializeChartsDashboard()
        {
            var mainContainer = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = ZeroTheme.Colors.Background,
                Padding = new Padding(16)
            };

            // 0. Banner
            var banner = new ZAlertBanner
            {
                Dock = DockStyle.Top,
                Severity = ZeroAlertSeverity.Info,
                Title = "📊 Business Analytics & Enterprise Charting Subsystem",
                Message = "Comprehensive ZeroUI Chart Suite (ZChart, ZBarChart, ZLineChart, ZPieChart). Subpixel anti-aliasing, zero GC allocations, interactive tooltips, crosshair inspection, and toggleable legends.",
                Height = 62
            };
            var bannerSpacer = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = Color.Transparent };

            // ROW 1: Grouped Column Chart (Revenue vs Target) + Smooth Spline Area Chart (Output & Energy)
            var row1 = new Panel { Dock = DockStyle.Top, Height = 320, BackColor = Color.Transparent, Padding = new Padding(0, 0, 0, 10) };

            // Card 1A: Grouped Column Chart
            var cardBar = new ZCard
            {
                StepNumber = null,
                Title = "Monthly Financial Performance (Revenue vs. Target)",
                Dock = DockStyle.Left,
                Width = 630
            };

            var barChart = new ZBarChart
            {
                Dock = DockStyle.Fill,
                ValuePrefix = "$",
                ValueSuffix = "k",
                LegendPosition = ChartLegendPosition.Top
            };

            string[] months = new[] { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };
            double[] actualRev = new[] { 420.0, 530.0, 610.0, 580.0, 720.0, 890.0, 840.0, 960.0, 1020.0, 1150.0, 1280.0, 1420.0 };
            double[] targetRev = new[] { 400.0, 500.0, 550.0, 600.0, 700.0, 800.0, 850.0, 900.0, 1000.0, 1100.0, 1200.0, 1300.0 };

            barChart.SetData("Actual Revenue", months, actualRev, Color.FromArgb(79, 70, 229));
            barChart.SetData("Target Revenue", months, targetRev, Color.FromArgb(16, 185, 129));
            cardBar.ContentPanel.Controls.Add(barChart);

            var split1 = new Panel { Dock = DockStyle.Left, Width = 12, BackColor = Color.Transparent };

            // Card 1B: Spline Area Chart
            var cardSpline = new ZCard
            {
                StepNumber = null,
                Title = "Factory Production Output & Energy Trend",
                Dock = DockStyle.Fill
            };

            var lineChart = new ZLineChart
            {
                Dock = DockStyle.Fill,
                IsCurved = true,
                IsArea = true,
                ValueSuffix = " pcs",
                LegendPosition = ChartLegendPosition.Top
            };

            string[] weeks = new[] { "W01", "W02", "W03", "W04", "W05", "W06", "W07", "W08", "W09", "W10", "W11", "W12" };
            double[] outputUnits = new[] { 1240.0, 1450.0, 1380.0, 1620.0, 1590.0, 1780.0, 1850.0, 1920.0, 2100.0, 2050.0, 2240.0, 2380.0 };
            double[] energyKw = new[] { 850.0, 920.0, 890.0, 1040.0, 990.0, 1120.0, 1180.0, 1210.0, 1340.0, 1290.0, 1410.0, 1490.0 };

            lineChart.AddTrendSeries("SMT Line Output", outputUnits, weeks, Color.FromArgb(6, 182, 212));
            lineChart.AddTrendSeries("Energy Usage (kWh)", energyKw, weeks, Color.FromArgb(245, 158, 11));
            cardSpline.ContentPanel.Controls.Add(lineChart);

            row1.Controls.Add(cardSpline);
            row1.Controls.Add(split1);
            row1.Controls.Add(cardBar);

            // ROW 2: Donut Chart (Cost Breakdown) + Live Interactive Analytics
            var row2 = new Panel { Dock = DockStyle.Top, Height = 320, BackColor = Color.Transparent, Padding = new Padding(0, 0, 0, 10) };

            // Card 2A: Donut Chart
            var cardDonut = new ZCard
            {
                StepNumber = null,
                Title = "Annual Operating Cost Breakdown (Donut)",
                Dock = DockStyle.Left,
                Width = 520
            };

            var pieChart = new ZPieChart
            {
                Dock = DockStyle.Fill,
                IsDonut = true,
                CenterTitle = "Total Budget",
                CenterValue = "$1.245M",
                ValuePrefix = "$",
                LegendPosition = ChartLegendPosition.None
            };

            pieChart.AddSlice("Direct Raw Materials", 540000, Color.FromArgb(79, 70, 229));
            pieChart.AddSlice("SMT Assembly & Tooling", 320000, Color.FromArgb(16, 185, 129));
            pieChart.AddSlice("R&D Firmware Engineering", 180000, Color.FromArgb(6, 182, 212));
            pieChart.AddSlice("Logistics & Warehouse", 120000, Color.FromArgb(245, 158, 11));
            pieChart.AddSlice("AOI / Quality Inspection", 85000, Color.FromArgb(244, 63, 94));
            cardDonut.ContentPanel.Controls.Add(pieChart);

            var split2 = new Panel { Dock = DockStyle.Left, Width = 12, BackColor = Color.Transparent };

            // Card 2B: Interactive Stream & Style Controller
            var cardInteractive = new ZCard
            {
                StepNumber = null,
                Title = "Interactive Analytics & Real-Time Dynamic Stream",
                Dock = DockStyle.Fill
            };

            var dynamicChart = new ZChart
            {
                Dock = DockStyle.Fill,
                ChartType = ChartType.Spline,
                ValueSuffix = "%",
                LegendPosition = ChartLegendPosition.Top,
                CrosshairMode = CrosshairMode.Both,
                EnableSpcBelts = true,
                SpcBeltStyle = SpcBeltStyle.TrafficLight
            };

            var dynSeries = dynamicChart.AddSeries("OEE Equipment Efficiency", Color.FromArgb(139, 92, 246));
            string[] shifts = new[] { "06:00", "08:00", "10:00", "12:00", "14:00", "16:00", "18:00", "20:00", "22:00" };
            double[] oeeVals = new[] { 88.2, 91.5, 89.0, 94.2, 92.8, 95.1, 93.4, 96.0, 94.7 };
            dynSeries.AddPoints(oeeVals, shifts);

            var rangeControl = new ZRangeControl
            {
                Dock = DockStyle.Bottom,
                Height = 54,
                Client = dynamicChart.AsRangeClient(),
                ShowBackgroundGraph = true,
                BackgroundGraphType = RangeGraphType.Area
            };

            var ctrlToolbar = new Panel { Dock = DockStyle.Bottom, Height = 36, BackColor = Color.FromArgb(15, 23, 42), Padding = new Padding(6, 4, 6, 4) };
            var btnRand = new ZButton
            {
                Text = "🎲 Randomize Series",
                ButtonStyle = ZeroButtonStyle.Primary,
                Dock = DockStyle.Left,
                Width = 150
            };
            var btnToggleType = new ZButton
            {
                Text = "📊 Switch to Column",
                ButtonStyle = ZeroButtonStyle.Secondary,
                Dock = DockStyle.Left,
                Width = 150
            };
            var btnAddPoint = new ZButton
            {
                Text = "⚡ Add Sample",
                ButtonStyle = ZeroButtonStyle.Success,
                Dock = DockStyle.Left,
                Width = 130
            };
            var btnToggleSpc = new ZButton
            {
                Text = "🎯 SPC Belts",
                ButtonStyle = ZeroButtonStyle.Secondary,
                Dock = DockStyle.Left,
                Width = 120
            };
            btnToggleSpc.Click += (s, e) =>
            {
                dynamicChart.EnableSpcBelts = !dynamicChart.EnableSpcBelts;
                ZToastNotification.Info(this, $"SPC Warning Belts: {(dynamicChart.EnableSpcBelts ? "Enabled (UCL, CL, LCL)" : "Disabled")}");
            };

            var btnToggleCrosshair = new ZButton
            {
                Text = "➕ Crosshair HUD",
                ButtonStyle = ZeroButtonStyle.Secondary,
                Dock = DockStyle.Left,
                Width = 130
            };
            btnToggleCrosshair.Click += (s, e) =>
            {
                dynamicChart.CrosshairMode = dynamicChart.CrosshairMode switch
                {
                    CrosshairMode.Both => CrosshairMode.VerticalOnly,
                    CrosshairMode.VerticalOnly => CrosshairMode.HorizontalOnly,
                    CrosshairMode.HorizontalOnly => CrosshairMode.None,
                    _ => CrosshairMode.Both
                };
                ZToastNotification.Info(this, $"Crosshair HUD Mode: {dynamicChart.CrosshairMode}");
            };

            var rnd = new Random();
            btnRand.Click += (s, e) =>
            {
                dynSeries.Clear();
                for (int i = 0; i < shifts.Length; i++)
                {
                    dynSeries.AddPoint(shifts[i], 80.0 + (rnd.NextDouble() * 18.0));
                }
                dynamicChart.Invalidate();
                ZToastNotification.Success(this, "Regenerated random analytics data!");
            };

            bool isBar = false;
            btnToggleType.Click += (s, e) =>
            {
                isBar = !isBar;
                dynamicChart.ChartType = isBar ? ChartType.Column : ChartType.Spline;
                btnToggleType.Text = isBar ? "📈 Switch to Spline" : "📊 Switch to Column";
                dynamicChart.Invalidate();
            };

            btnAddPoint.Click += (s, e) =>
            {
                string nextTime = $"{DateTime.Now:HH:mm:ss}";
                double val = 85.0 + (rnd.NextDouble() * 14.0);
                dynSeries.AddPoint(nextTime, val);
                if (dynSeries.Points.Count > 12) dynSeries.Points.RemoveAt(0);
                dynamicChart.Invalidate();
                ZToastNotification.Info(this, $"Pushed telemetry point: {val:F1}% at {nextTime}");
            };

            ctrlToolbar.Controls.Add(btnToggleCrosshair);
            ctrlToolbar.Controls.Add(btnToggleSpc);
            ctrlToolbar.Controls.Add(btnAddPoint);
            ctrlToolbar.Controls.Add(btnToggleType);
            ctrlToolbar.Controls.Add(btnRand);

            cardInteractive.ContentPanel.Controls.Add(dynamicChart);
            cardInteractive.ContentPanel.Controls.Add(rangeControl);
            cardInteractive.ContentPanel.Controls.Add(ctrlToolbar);
            ctrlToolbar.SendToBack();
            rangeControl.BringToFront();
            dynamicChart.BringToFront();

            row2.Controls.Add(cardInteractive);
            row2.Controls.Add(split2);
            row2.Controls.Add(cardDonut);

            mainContainer.Controls.Add(row2);
            mainContainer.Controls.Add(row1);
            mainContainer.Controls.Add(bannerSpacer);
            mainContainer.Controls.Add(banner);

            banner.BringToFront();
            bannerSpacer.BringToFront();
            row1.BringToFront();
            row2.BringToFront();

            // -------------------------------------------------------------
            // SUB-TAB 2: Radar Diagnostics & Candlestick Price Analytics
            // -------------------------------------------------------------
            var panelRadar = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = ZeroTheme.Colors.Background,
                Padding = new Padding(16)
            };

            var bannerRadar = new ZAlertBanner
            {
                Dock = DockStyle.Top,
                Severity = ZeroAlertSeverity.Info,
                Title = "🎯 Multi-Axis Radar Diagnostics & Financial OHLC Candlestick Engine",
                Message = "High-precision vector Radar/Spider evaluation across multiple OEE axes and real-time Financial Candlestick chart with synchronized volume and moving averages.",
                Height = 62
            };
            var bannerSpacerRadar = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = Color.Transparent };

            var rowRadar = new Panel { Dock = DockStyle.Top, Height = 360, BackColor = Color.Transparent, Padding = new Padding(0, 0, 0, 10) };

            // Card: Radar Chart
            var cardRadar = new ZCard
            {
                Title = "Multi-Axis Machine OEE & Performance Benchmark (Spider)",
                Dock = DockStyle.Left,
                Width = 540
            };
            var radarChart = new ZRadarChart
            {
                Dock = DockStyle.Fill,
                MaxValue = 100.0,
                WebRings = 5
            };
            radarChart.SetAxes("Availability", "Performance", "Quality Rate", "MTBF Stability", "5S Hygiene", "Tooling Life");
            radarChart.AddSeries("Line A - SMT Surface", Color.FromArgb(79, 70, 229), 92.0, 88.5, 96.2, 85.0, 94.0, 78.0);
            radarChart.AddSeries("Target Benchmark", Color.FromArgb(16, 185, 129), 95.0, 90.0, 98.0, 90.0, 95.0, 85.0);
            radarChart.AddSeries("Line B - Wave Soldering", Color.FromArgb(245, 158, 11), 84.0, 79.0, 91.0, 76.0, 88.0, 82.0);
            cardRadar.ContentPanel.Controls.Add(radarChart);

            var splitRadar = new Panel { Dock = DockStyle.Left, Width = 12, BackColor = Color.Transparent };

            // Card: Candlestick Chart
            var cardCandle = new ZCard
            {
                Title = "Industrial Copper (Cu-99.9%) Daily Price ($/lb) & Trading Volume",
                Dock = DockStyle.Fill
            };
            var candleChart = new ZCandlestickChart
            {
                Dock = DockStyle.Fill,
                Title = "COMEX Copper Futures (Daily OHLC + Volume)",
                ValuePrefix = "$",
                ShowMovingAverage = true,
                ShowVolume = true,
                MaPeriod = 5
            };

            var candleRnd = new Random(42);
            DateTime baseDate = DateTime.Today.AddDays(-32);
            double curPrice = 4.35;
            for (int i = 0; i < 24; i++)
            {
                var dt = baseDate.AddDays(i);
                if (dt.DayOfWeek == DayOfWeek.Saturday || dt.DayOfWeek == DayOfWeek.Sunday) continue;
                double open = curPrice;
                double change = (candleRnd.NextDouble() - 0.48) * 0.12;
                double close = Math.Round(open + change, 3);
                double high = Math.Round(Math.Max(open, close) + candleRnd.NextDouble() * 0.06, 3);
                double low = Math.Round(Math.Min(open, close) - candleRnd.NextDouble() * 0.06, 3);
                double vol = candleRnd.Next(15000, 48000);
                candleChart.AddCandle(dt, open, high, low, close, vol);
                curPrice = close;
            }
            cardCandle.ContentPanel.Controls.Add(candleChart);

            rowRadar.Controls.Add(cardCandle);
            rowRadar.Controls.Add(splitRadar);
            rowRadar.Controls.Add(cardRadar);

            panelRadar.Controls.Add(rowRadar);
            panelRadar.Controls.Add(bannerSpacerRadar);
            panelRadar.Controls.Add(bannerRadar);

            bannerRadar.BringToFront();
            bannerSpacerRadar.BringToFront();
            rowRadar.BringToFront();

            // -------------------------------------------------------------
            // SUB-TAB 3: Funnel & Waterfall Bridges
            // -------------------------------------------------------------
            var panelBridges = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = ZeroTheme.Colors.Background,
                Padding = new Padding(16)
            };

            var bannerBridges = new ZAlertBanner
            {
                Dock = DockStyle.Top,
                Severity = ZeroAlertSeverity.Warning,
                Title = "📉 Conversion Pipeline Funnel & Reconciliation Waterfall Bridges",
                Message = "Tapered trapezoid Funnel showing stage drop-off and conversion rates, coupled with floating-bar Waterfall chart tracking cumulative inventory & financial reconciliation.",
                Height = 62
            };
            var bannerSpacerBridges = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = Color.Transparent };

            var rowBridges = new Panel { Dock = DockStyle.Top, Height = 360, BackColor = Color.Transparent, Padding = new Padding(0, 0, 0, 10) };

            // Card: Funnel Chart
            var cardFunnel = new ZCard
            {
                Title = "Production Yield & Stage Drop-off Conversion (Funnel)",
                Dock = DockStyle.Left,
                Width = 540
            };
            var funnelChart = new ZFunnelChart
            {
                Dock = DockStyle.Fill,
                ValueSuffix = " pcs",
                ShowConversionRates = true,
                ShowPercentages = true,
                NeckWidth = 90
            };
            funnelChart.AddStage("Raw Inward Wafers", 100000, Color.FromArgb(79, 70, 229), "Lot acceptance & IQC passed");
            funnelChart.AddStage("SMT Chip Placement", 97400, Color.FromArgb(16, 185, 129), "High-speed surface mount");
            funnelChart.AddStage("Reflow Soldering", 95200, Color.FromArgb(6, 182, 212), "10-zone nitrogen profile");
            funnelChart.AddStage("AOI Optical Inspection", 92800, Color.FromArgb(245, 158, 11), "Automated optical inspection");
            funnelChart.AddStage("Final Packaged Goods", 91600, Color.FromArgb(244, 63, 94), "OQC passed finished yield");
            cardFunnel.ContentPanel.Controls.Add(funnelChart);

            var splitBridges = new Panel { Dock = DockStyle.Left, Width = 12, BackColor = Color.Transparent };

            // Card: Waterfall Chart
            var cardWaterfall = new ZCard
            {
                Title = "Inventory Balance Variance & Stock Flow Reconciliation (Waterfall)",
                Dock = DockStyle.Fill
            };
            var waterfallChart = new ZWaterfallChart
            {
                Dock = DockStyle.Fill,
                ValuePrefix = "",
                ValueSuffix = " pcs",
                ShowConnectors = true
            };
            waterfallChart.AddItem("Opening", 5000, WaterfallItemType.Start);
            waterfallChart.AddItem("Receipts", 2400, WaterfallItemType.Increment);
            waterfallChart.AddItem("SMT Scrap", -320, WaterfallItemType.Decrement);
            waterfallChart.AddItem("Production", -1850, WaterfallItemType.Decrement);
            waterfallChart.AddItem("Returns", 150, WaterfallItemType.Increment);
            waterfallChart.AddItem("Dispatched", -1600, WaterfallItemType.Decrement);
            waterfallChart.AddItem("Audit Adj", 40, WaterfallItemType.Increment);
            waterfallChart.AddItem("Closing", 3820, WaterfallItemType.Total);
            cardWaterfall.ContentPanel.Controls.Add(waterfallChart);

            rowBridges.Controls.Add(cardWaterfall);
            rowBridges.Controls.Add(splitBridges);
            rowBridges.Controls.Add(cardFunnel);

            panelBridges.Controls.Add(rowBridges);
            panelBridges.Controls.Add(bannerSpacerBridges);
            panelBridges.Controls.Add(bannerBridges);

            bannerBridges.BringToFront();
            bannerSpacerBridges.BringToFront();
            // -------------------------------------------------------------
            // SUB-TAB 2: Industrial Multi-Pen Trend & Telemetry Studio
            // -------------------------------------------------------------
            var panelTrendStudio = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = ZeroTheme.Colors.Background,
                Padding = new Padding(16)
            };

            var bannerTrend = new ZAlertBanner
            {
                Dock = DockStyle.Top,
                Severity = ZeroAlertSeverity.Info,
                Title = "⚡ Industrial Multi-Pen Trend & Telemetry Analytics Studio",
                Message = "Multi-Y axes synchronized waveform engine with LTTB decimation (1M+ points at 60 FPS), interactive Dual-Cursor delta analysis (ΔT, ΔY), time presets (1m..24h), and live channel statistics.",
                Height = 62
            };
            var bannerSpacerTrend = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = Color.Transparent };

            var trendContainer = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(15, 23, 42)
            };

            var studio = new ZTrendStudio { Dock = DockStyle.Fill };

            // Add 4 realistic industrial telemetry pens
            var penTemp = studio.AddPen("Reactor Temp", "°C", Color.FromArgb(239, 68, 68), TrendYAxisPosition.Left1);
            penTemp.AutoScale = false;
            penTemp.ManualMin = 0;
            penTemp.ManualMax = 250;
            penTemp.HighAlarmLimit = 220;

            var penPress = studio.AddPen("Vessel Pressure", "Bar", Color.FromArgb(6, 182, 212), TrendYAxisPosition.Left2);
            penPress.AutoScale = false;
            penPress.ManualMin = 0;
            penPress.ManualMax = 16;
            penPress.HighAlarmLimit = 12.5;

            var penRpm = studio.AddPen("Turbine Speed", "RPM", Color.FromArgb(168, 85, 247), TrendYAxisPosition.Right1);
            penRpm.AutoScale = false;
            penRpm.ManualMin = 0;
            penRpm.ManualMax = 1800;

            var penFlow = studio.AddPen("Coolant Flow", "L/min", Color.FromArgb(245, 158, 11), TrendYAxisPosition.Right2);
            penFlow.AutoScale = false;
            penFlow.ManualMin = 0;
            penFlow.ManualMax = 80;
            penFlow.LowAlarmLimit = 15;

            // Pre-fill 5 minutes of historical telemetry (300 seconds)
            DateTime now = DateTime.Now;
            var simRnd = new Random(101);
            double curTemp = 185.0;
            double curPress = 6.2;
            double curRpm = 1450.0;
            double curFlow = 42.0;

            var ptsTemp = new List<TrendDataPoint>(300);
            var ptsPress = new List<TrendDataPoint>(300);
            var ptsRpm = new List<TrendDataPoint>(300);
            var ptsFlow = new List<TrendDataPoint>(300);

            for (int i = 300; i >= 0; i--)
            {
                DateTime t = now.AddSeconds(-i);
                curTemp += (simRnd.NextDouble() - 0.49) * 1.5;
                curPress += (simRnd.NextDouble() - 0.50) * 0.15;
                curRpm += (simRnd.NextDouble() - 0.50) * 12.0;
                curFlow += (simRnd.NextDouble() - 0.50) * 0.8;

                curTemp = Math.Max(150, Math.Min(230, curTemp));
                curPress = Math.Max(2, Math.Min(14, curPress));
                curRpm = Math.Max(1200, Math.Min(1700, curRpm));
                curFlow = Math.Max(20, Math.Min(70, curFlow));

                ptsTemp.Add(new TrendDataPoint(t, curTemp));
                ptsPress.Add(new TrendDataPoint(t, curPress));
                ptsRpm.Add(new TrendDataPoint(t, curRpm));
                ptsFlow.Add(new TrendDataPoint(t, curFlow));
            }

            penTemp.AddPoints(ptsTemp);
            penPress.AddPoints(ptsPress);
            penRpm.AddPoints(ptsRpm);
            penFlow.AddPoints(ptsFlow);

            // Add sample event annotations
            studio.AddAnnotation(now.AddSeconds(-240), "Batch #B84 Started", "Polymer reaction phase initiated", Color.FromArgb(16, 185, 129), "🚀");
            studio.AddAnnotation(now.AddSeconds(-120), "Catalyst Feed Injected", "Secondary feed valve opened", Color.FromArgb(59, 130, 246), "🧪");

            // Interactive Simulation Bar
            var simBar = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 40,
                BackColor = Color.FromArgb(30, 41, 59),
                Padding = new Padding(8, 5, 8, 5)
            };

            var btnSpike = new ZButton
            {
                Text = "🔥 Inject Thermal Spike (+35°C)",
                ButtonStyle = ZeroButtonStyle.Danger,
                Dock = DockStyle.Left,
                Width = 220
            };
            btnSpike.Click += (s, e) =>
            {
                curTemp += 35.0;
                studio.AddAnnotation(DateTime.Now, "Thermal Spike", "Emergency cooling engaged", Color.FromArgb(239, 68, 68), "🔥");
                ZToastNotification.Warning(this, "Thermal Excursion: Reactor Core Temp spiked to " + curTemp.ToString("F1") + "°C!");
            };

            var btnOscillate = new ZButton
            {
                Text = "🌊 Pressure Oscillation (Test ΔT)",
                ButtonStyle = ZeroButtonStyle.Primary,
                Dock = DockStyle.Left,
                Width = 230
            };
            double oscPhase = 0;
            bool isOscillating = false;
            btnOscillate.Click += (s, e) =>
            {
                isOscillating = !isOscillating;
                btnOscillate.Text = isOscillating ? "⏹ Stop Oscillation" : "🌊 Pressure Oscillation (Test ΔT)";
                ZToastNotification.Info(this, isOscillating ? "Pressure 0.5Hz resonance oscillation started!" : "Pressure returned to baseline.");
            };

            var btnAddNote = new ZButton
            {
                Text = "🏷️ Add Event Flag",
                ButtonStyle = ZeroButtonStyle.Secondary,
                Dock = DockStyle.Left,
                Width = 140
            };
            btnAddNote.Click += (s, e) =>
            {
                studio.AddAnnotation(DateTime.Now, "Operator Marker", "Checkpoint verified", Color.FromArgb(139, 92, 246), "📌");
                ZToastNotification.Success(this, "Event annotation pinned to timeline.");
            };

            simBar.Controls.Add(btnAddNote);
            var simSpacer2 = new Panel { Dock = DockStyle.Left, Width = 8, BackColor = Color.Transparent };
            simBar.Controls.Add(simSpacer2);
            simBar.Controls.Add(btnOscillate);
            var simSpacer1 = new Panel { Dock = DockStyle.Left, Width = 8, BackColor = Color.Transparent };
            simBar.Controls.Add(simSpacer1);
            simBar.Controls.Add(btnSpike);

            trendContainer.Controls.Add(studio);
            trendContainer.Controls.Add(simBar);

            panelTrendStudio.Controls.Add(trendContainer);
            panelTrendStudio.Controls.Add(bannerSpacerTrend);
            panelTrendStudio.Controls.Add(bannerTrend);

            bannerTrend.BringToFront();
            bannerSpacerTrend.BringToFront();
            trendContainer.BringToFront();

            // Background Telemetry Simulation Timer (5 Hz)
            var simTimer = new System.Windows.Forms.Timer { Interval = 200 };
            simTimer.Tick += (s, e) =>
            {
                if (!studio.IsLiveFollow) return;

                DateTime t = DateTime.Now;

                // Drift back toward baseline if spiked
                if (curTemp > 188.0) curTemp -= 0.6;
                else curTemp += (simRnd.NextDouble() - 0.49) * 0.8;

                if (isOscillating)
                {
                    oscPhase += 0.4;
                    curPress = 8.0 + Math.Sin(oscPhase) * 3.5;
                }
                else
                {
                    curPress += (simRnd.NextDouble() - 0.50) * 0.12;
                    curPress = Math.Max(3.0, Math.Min(12.0, curPress));
                }

                curRpm += (simRnd.NextDouble() - 0.50) * 15.0;
                curRpm = Math.Max(1300, Math.Min(1650, curRpm));

                curFlow += (simRnd.NextDouble() - 0.50) * 0.6;
                curFlow = Math.Max(25, Math.Min(65, curFlow));

                penTemp.AddPoint(t, curTemp);
                penPress.AddPoint(t, curPress);
                penRpm.AddPoint(t, curRpm);
                penFlow.AddPoint(t, curFlow);

                studio.UpdateLiveStream();
            };
            simTimer.Start();
            panelTrendStudio.Disposed += (s, e) =>
            {
                simTimer.Stop();
                simTimer.Dispose();
            };

            // -------------------------------------------------------------
            // SUB-TAB 5: Flow, Hierarchy & Quality Analytics (Sankey, Treemap, Bullet, Pareto)
            // -------------------------------------------------------------
            var panelFlowQuality = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = ZeroTheme.Colors.Background,
                Padding = new Padding(16)
            };

            var bannerFlow = new ZAlertBanner
            {
                Dock = DockStyle.Top,
                Severity = ZeroAlertSeverity.Info,
                Title = "📊 Advanced Flow, Squarified Hierarchy, Benchmarks & Quality Charts",
                Message = "Multi-column Sankey process flows, Squarified Treemap asset allocation, Stephen Few linear Bullet KPI benchmarks, and Pareto 80/20 root cause defect analysis.",
                Height = 62
            };
            var bannerSpacerFlow = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = Color.Transparent };

            var tableFlow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 2,
                BackColor = Color.Transparent
            };
            tableFlow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            tableFlow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            tableFlow.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
            tableFlow.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));

            // Card 1: Sankey Chart
            var cardSankey = new ZCard
            {
                Title = "Energy & Process Flow Distribution (Sankey)",
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 6, 6)
            };
            var sankeyChart = new ZSankeyChart
            {
                Dock = DockStyle.Fill,
                Title = "Energy Generation & Consumption Grid Flow",
                ValueSuffix = " GWh"
            };
            sankeyChart.AddNode("Solar Array", Color.FromArgb(245, 158, 11), 0);
            sankeyChart.AddNode("Wind Turbines", Color.FromArgb(14, 165, 233), 0);
            sankeyChart.AddNode("Hydro Plant", Color.FromArgb(59, 130, 246), 0);
            sankeyChart.AddNode("BESS Storage", Color.FromArgb(16, 185, 129), 1);
            sankeyChart.AddNode("High-Voltage Grid", Color.FromArgb(168, 85, 247), 1);
            sankeyChart.AddNode("Heavy Industry", Color.FromArgb(239, 68, 68), 2);
            sankeyChart.AddNode("Commercial Facilities", Color.FromArgb(249, 115, 22), 2);
            sankeyChart.AddNode("Residential Dist", Color.FromArgb(16, 185, 129), 2);

            sankeyChart.AddLink("Solar Array", "BESS Storage", 45);
            sankeyChart.AddLink("Solar Array", "High-Voltage Grid", 75);
            sankeyChart.AddLink("Wind Turbines", "BESS Storage", 60);
            sankeyChart.AddLink("Wind Turbines", "High-Voltage Grid", 50);
            sankeyChart.AddLink("Hydro Plant", "High-Voltage Grid", 80);
            sankeyChart.AddLink("BESS Storage", "Heavy Industry", 65);
            sankeyChart.AddLink("BESS Storage", "Commercial Facilities", 40);
            sankeyChart.AddLink("High-Voltage Grid", "Heavy Industry", 70);
            sankeyChart.AddLink("High-Voltage Grid", "Commercial Facilities", 55);
            sankeyChart.AddLink("High-Voltage Grid", "Residential Dist", 80);
            cardSankey.ContentPanel.Controls.Add(sankeyChart);

            // Card 2: Treemap Chart
            var cardTreemap = new ZCard
            {
                Title = "Asset Allocation & Proportional Breakdown (Squarified Treemap)",
                Dock = DockStyle.Fill,
                Margin = new Padding(6, 0, 0, 6)
            };
            var treemapChart = new ZTreemapChart
            {
                Dock = DockStyle.Fill,
                Title = "Corporate Capital & Asset Allocation",
                ValuePrefix = "$"
            };
            treemapChart.AddItem("US Large Cap", 4200, Color.FromArgb(59, 130, 246), "Equities");
            treemapChart.AddItem("Tech Growth", 2500, Color.FromArgb(99, 102, 241), "Equities");
            treemapChart.AddItem("Emerging Mkts", 1800, Color.FromArgb(14, 165, 233), "Equities");
            treemapChart.AddItem("Treasury Bonds 10Y", 1900, Color.FromArgb(16, 185, 129), "Fixed Income");
            treemapChart.AddItem("Corp Bonds A+", 1400, Color.FromArgb(5, 150, 105), "Fixed Income");
            treemapChart.AddItem("Physical Gold", 950, Color.FromArgb(245, 158, 11), "Commodities");
            treemapChart.AddItem("Crude Oil Reserves", 650, Color.FromArgb(217, 119, 6), "Commodities");
            treemapChart.AddItem("Cash & Equivalents", 800, Color.FromArgb(100, 116, 139), "Liquidity");
            cardTreemap.ContentPanel.Controls.Add(treemapChart);

            // Card 3: Bullet Chart
            var cardBullet = new ZCard
            {
                Title = "Executive KPI Performance Benchmarks (Stephen Few Bullet Graph)",
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 6, 6, 0)
            };
            var bulletChart = new ZBulletChart
            {
                Dock = DockStyle.Fill,
                Title = "Executive Operations & Financial Performance",
                LeftLabelWidth = 170
            };
            var bRevenue = new BulletItem("Revenue", "USD (thousands)", 285, 260, 320, 0);
            bRevenue.Ranges.Add(new BulletRange("Poor", 160));
            bRevenue.Ranges.Add(new BulletRange("Satisfactory", 240));
            bRevenue.Ranges.Add(new BulletRange("Good", 320));
            bulletChart.Items.Add(bRevenue);

            var bMargin = new BulletItem("Operating Margin", "% of gross revenue", 24.5, 22.0, 30, 0);
            bMargin.Ranges.Add(new BulletRange("Poor", 15));
            bMargin.Ranges.Add(new BulletRange("Satisfactory", 20));
            bMargin.Ranges.Add(new BulletRange("Good", 30));
            bulletChart.Items.Add(bMargin);

            var bOtif = new BulletItem("On-Time In-Full", "Supply chain fulfillment %", 95.8, 94.0, 100, 0);
            bOtif.Ranges.Add(new BulletRange("Poor", 80));
            bOtif.Ranges.Add(new BulletRange("Satisfactory", 92));
            bOtif.Ranges.Add(new BulletRange("Good", 100));
            bulletChart.Items.Add(bOtif);

            var bCsat = new BulletItem("CSAT Score", "Quarterly customer rating %", 91.2, 88.0, 100, 0);
            bCsat.Ranges.Add(new BulletRange("Poor", 70));
            bCsat.Ranges.Add(new BulletRange("Satisfactory", 85));
            bCsat.Ranges.Add(new BulletRange("Good", 100));
            bulletChart.Items.Add(bCsat);
            cardBullet.ContentPanel.Controls.Add(bulletChart);

            // Card 4: Pareto Chart
            var cardPareto = new ZCard
            {
                Title = "Defect Quality Distribution & 80/20 Vital Few (Pareto)",
                Dock = DockStyle.Fill,
                Margin = new Padding(6, 6, 0, 0)
            };
            var paretoChart = new ZParetoChart
            {
                Dock = DockStyle.Fill,
                Title = "SMT Assembly Line Defect Pareto Analysis",
                CutoffPercentage = 80.0
            };
            paretoChart.Items.Add(new ParetoItem("Surface Scratch", 142));
            paretoChart.Items.Add(new ParetoItem("Dimension Variance", 89));
            paretoChart.Items.Add(new ParetoItem("Packaging Crushed", 56));
            paretoChart.Items.Add(new ParetoItem("Missing Label", 34));
            paretoChart.Items.Add(new ParetoItem("Burr & Flashing", 21));
            paretoChart.Items.Add(new ParetoItem("Solder Bridge", 14));
            paretoChart.Items.Add(new ParetoItem("Color Mismatch", 8));
            paretoChart.Items.Add(new ParetoItem("Contamination", 5));
            cardPareto.ContentPanel.Controls.Add(paretoChart);

            tableFlow.Controls.Add(cardSankey, 0, 0);
            tableFlow.Controls.Add(cardTreemap, 1, 0);
            tableFlow.Controls.Add(cardBullet, 0, 1);
            tableFlow.Controls.Add(cardPareto, 1, 1);

            panelFlowQuality.Controls.Add(tableFlow);
            panelFlowQuality.Controls.Add(bannerSpacerFlow);
            panelFlowQuality.Controls.Add(bannerFlow);

            bannerFlow.BringToFront();
            bannerSpacerFlow.BringToFront();
            tableFlow.BringToFront();

            // -------------------------------------------------------------
            // SUB-TAB 6: Statistical, Relational & Partition Analytics (Histogram, Scatter, Sunburst, Lollipop)
            // -------------------------------------------------------------
            var panelStatistical = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = ZeroTheme.Colors.Background,
                Padding = new Padding(16)
            };

            var bannerStat = new ZAlertBanner
            {
                Dock = DockStyle.Top,
                Severity = ZeroAlertSeverity.Info,
                Title = "🔬 Advanced Statistical, Relational & Hierarchical Partition Analytics",
                Message = "Continuous Sturges & Gaussian distribution histograms, Bivariate OLS linear regression scatter & bubble plots, Multi-tier radial sunburst partitions, and Stephen Few lollipop benchmarks.",
                Height = 62
            };
            var bannerSpacerStat = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = Color.Transparent };

            var tableStat = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 2,
                BackColor = Color.Transparent
            };
            tableStat.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            tableStat.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
            tableStat.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
            tableStat.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));

            // Card 1: Histogram Chart
            var cardHistogram = new ZCard
            {
                Title = "Continuous Distribution & Gaussian Fit (Histogram)",
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 6, 6)
            };
            var histogramChart = new ZHistogramChart
            {
                Dock = DockStyle.Fill,
                Title = "Assembly Tolerance & Variance Distribution (N=300)",
                XAxisTitle = "Dimension Offset (μm)",
                YAxisTitle = "Frequency Count",
                BarColor = Color.FromArgb(59, 130, 246),
                CurveColor = Color.FromArgb(239, 68, 68),
                BinCount = 12,
                ShowNormalCurve = true
            };
            histogramChart.LoadSampleData();
            cardHistogram.ContentPanel.Controls.Add(histogramChart);

            // Card 2: Scatter & Bubble Chart
            var cardScatter = new ZCard
            {
                Title = "Bivariate Correlation & Bubble Regression (Scatter)",
                Dock = DockStyle.Fill,
                Margin = new Padding(6, 0, 0, 6)
            };
            var scatterChart = new ZScatterChart
            {
                Dock = DockStyle.Fill,
                Title = "Torque vs. Yield Tensile Strength Analysis",
                XAxisTitle = "Motor Speed (RPM x100)",
                YAxisTitle = "Stress Tolerance (MPa)",
                ShowRegressionLine = true
            };
            scatterChart.LoadSampleData();
            cardScatter.ContentPanel.Controls.Add(scatterChart);

            // Card 3: Sunburst Chart
            var cardSunburst = new ZCard
            {
                Title = "Hierarchical Multi-Tier Radial Partition (Sunburst)",
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 6, 6, 0)
            };
            var sunburstChart = new ZSunburstChart
            {
                Dock = DockStyle.Fill,
                Title = "Global Supply Chain & Cost Allocation",
                InnerHoleRatio = 0.25
            };
            sunburstChart.LoadSampleData();
            cardSunburst.ContentPanel.Controls.Add(sunburstChart);

            // Card 4: Lollipop Chart
            var cardLollipop = new ZCard
            {
                Title = "High-Density Category Benchmark Comparison (Lollipop)",
                Dock = DockStyle.Fill,
                Margin = new Padding(6, 6, 0, 0)
            };
            var lollipopChart = new ZLollipopChart
            {
                Dock = DockStyle.Fill,
                Title = "Regional Fulfilment Efficiency Ranking",
                Orientation = LollipopOrientation.Horizontal,
                DotColor = Color.FromArgb(16, 185, 129),
                StemColor = Color.FromArgb(148, 163, 184),
                DotRadius = 7f,
                ShowValueLabels = true
            };
            lollipopChart.LoadSampleData();
            cardLollipop.ContentPanel.Controls.Add(lollipopChart);

            tableStat.Controls.Add(cardHistogram, 0, 0);
            tableStat.Controls.Add(cardScatter, 1, 0);
            tableStat.Controls.Add(cardSunburst, 0, 1);
            tableStat.Controls.Add(cardLollipop, 1, 1);

            panelStatistical.Controls.Add(tableStat);
            panelStatistical.Controls.Add(bannerSpacerStat);
            panelStatistical.Controls.Add(bannerStat);

            bannerStat.BringToFront();
            bannerSpacerStat.BringToFront();
            tableStat.BringToFront();

            // Assemble Modular Sub-tabs
            var subTabsCharts = new TabControlEx
            {
                Dock = DockStyle.Fill,
                Orientation = TabOrientation.Horizontal,
                TabHeight = 36,
                TabStyle = TabStyle.Pill
            };

            var tabExecOverview = new TabPageEx("Executive Overview", "📈");
            tabExecOverview.Controls.Add(mainContainer);

            var tabTrendStudio = new TabPageEx("Industrial Trend Studio", "⚡");
            tabTrendStudio.Controls.Add(panelTrendStudio);

            var tabRadarDiagnostics = new TabPageEx("Radar & Candlestick Analytics", "🎯");
            tabRadarDiagnostics.Controls.Add(panelRadar);

            var tabBridgesSub = new TabPageEx("Funnel & Waterfall Bridges", "📉");
            tabBridgesSub.Controls.Add(panelBridges);

            var tabFlowQuality = new TabPageEx("Flow, Hierarchy & Quality", "📊");
            tabFlowQuality.Controls.Add(panelFlowQuality);

            var tabStatisticalRelational = new TabPageEx("Statistical & Relational Analytics", "🔬");
            tabStatisticalRelational.Controls.Add(panelStatistical);

            subTabsCharts.AddTab(tabExecOverview);
            subTabsCharts.AddTab(tabTrendStudio);
            subTabsCharts.AddTab(tabRadarDiagnostics);
            subTabsCharts.AddTab(tabBridgesSub);
            subTabsCharts.AddTab(tabFlowQuality);
            subTabsCharts.AddTab(tabStatisticalRelational);

            _tabCharts.Controls.Add(subTabsCharts);
        }

    }
}
