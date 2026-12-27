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
        #region Cluster 14: Enterprise Commercial Suite Setup & Handlers

        private void SetupEnterpriseCommercialSuite()
        {
            // 1. Setup ZeroGridLookup
            var sampleMaterials = new List<DemoProduct>
            {
                new DemoProduct { Id = 101, Code = "RES-10K-0402", Name = "SMD Thick Film Resistor 10k", Category = "Passive Components", Price = 0.005, Quantity = 250000, InStock = true },
                new DemoProduct { Id = 102, Code = "CAP-100N-0603", Name = "Ceramic Capacitor 100nF 50V", Category = "Passive Components", Price = 0.012, Quantity = 180000, InStock = true },
                new DemoProduct { Id = 103, Code = "MCU-STM32F4", Name = "ARM Cortex-M4 168MHz MCU", Category = "Semiconductors", Price = 4.25, Quantity = 4500, InStock = true },
                new DemoProduct { Id = 104, Code = "CONN-RJ45-1G", Name = "Ethernet MagJack 1000Base-T", Category = "Connectors", Price = 1.85, Quantity = 12000, InStock = true },
                new DemoProduct { Id = 105, Code = "REG-LM2596-5", Name = "DC-DC Step Down Converter 5V", Category = "Power Electronics", Price = 0.95, Quantity = 8200, InStock = true },
                new DemoProduct { Id = 106, Code = "DIO-SS34-SMA", Name = "Schottky Barrier Diode 40V 3A", Category = "Discrete Semis", Price = 0.08, Quantity = 95000, InStock = true },
                new DemoProduct { Id = 107, Code = "RLY-12V-10A", Name = "Miniature Power Relay 12VDC", Category = "Electromechanical", Price = 1.20, Quantity = 3500, InStock = false }
            };
            DemoGridLookup.DisplayMember = "Name";
            DemoGridLookup.ValueMember = "Code";
            DemoGridLookup.SetDataSource(sampleMaterials);
            DemoGridLookup.ProcessNewValue += (s, e) =>
            {
                ZToastNotification.Success(this, $"Quick Add requested for new material: {e.DisplayText}");
                e.Handled = true;
            };

            // 1b. Setup High-Capacity SearchLookUpEdit
            DemoSearchLookup.DisplayMember = "Name";
            DemoSearchLookup.ValueMember = "Code";
            DemoSearchLookup.SetDataSource(sampleMaterials);
            DemoSearchLookup.SelectionChanged += (s, e) =>
            {
                if (DemoSearchLookup.EditValue is DemoProduct prod)
                {
                    ZToastNotification.Info(this, $"ZSearchLookUpEdit selected: {prod.Name} ({prod.Code})");
                }
            };

            // 2. Setup ZeroCheckedComboBox
            DemoCheckedCombo.Items.Add(new CheckedComboItem("ZoneA", "Zone A: SMT Cleanroom (Class 10k)", true));
            DemoCheckedCombo.Items.Add(new CheckedComboItem("ZoneB", "Zone B: Automated PCB Assembly", true));
            DemoCheckedCombo.Items.Add(new CheckedComboItem("ZoneC", "Zone C: CNC Precision Machining", false));
            DemoCheckedCombo.Items.Add(new CheckedComboItem("ZoneD", "Zone D: Automated Storage & Retrieval", true));
            DemoCheckedCombo.Items.Add(new CheckedComboItem("ZoneE", "Zone E: Chemical Batching & Solvent Dispensing", false));
            DemoCheckedCombo.Items.Add(new CheckedComboItem("ZoneF", "Zone F: Packaging & Palletizing Hub", true));

            // 3. Setup ZeroTokenEdit
            DemoTokenEdit.Tokens.Add("Solder-Bridge");
            DemoTokenEdit.Tokens.Add("Cold-Joint");
            DemoTokenEdit.Tokens.Add("Tombstone");
            DemoTokenEdit.Tokens.Add("AOI-Flagged");

            // 4. Setup ZeroColorPicker
            DemoColorPicker.SelectedColor = Color.FromRgb(129, 140, 248);

            // 5. Setup ZeroFilterControl
            DemoFilterControl.AvailableFields.AddRange(new[] { "Status", "Category", "Quantity", "UnitPrice", "WarehouseZone", "LotNumber" });
            DemoFilterControl.RebuildTreeUI();
            TxtGeneratedSql.Text = DemoFilterControl.RootGroup.ToSqlWhere();
            DemoFilterControl.FilterChanged += (s, e) =>
            {
                TxtGeneratedSql.Text = DemoFilterControl.RootGroup.ToSqlWhere();
            };

            // 6. Setup ZeroWizard
            var p1 = new ZWizardPage
            {
                Title = "1. Work Order Parameters",
                Subtitle = "Specify manufacturing lot code, scheduled unit quota, and line assignment.",
                Icon = "📋"
            };
            var p1Stack = new StackPanel { Margin = new Thickness(16) };
            p1Stack.Children.Add(new TextBlock { Text = "Target Production Work Order: WO-2026-904", FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = ZeroWpfTheme.TextPrimary, Margin = new Thickness(0, 0, 0, 8) });
            p1Stack.Children.Add(new TextBlock { Text = "Line: SMT Robotic Cell A  |  Operator: OP-492  |  Target: 2,500 Units", FontSize = 12, Foreground = ZeroWpfTheme.TextSecondary });
            p1.Content = p1Stack;

            var p2 = new ZWizardPage
            {
                Title = "2. Material Feeder Verification",
                Subtitle = "Verify electronic reel lot barcodes and feeder reel alignment.",
                Icon = "🔍"
            };
            var p2Stack = new StackPanel { Margin = new Thickness(16) };
            p2Stack.Children.Add(new TextBlock { Text = "Feeder 01: RES-10K-0402 (Reel #88192) - OK", FontSize = 12, Foreground = ZeroWpfTheme.SuccessAccent, Margin = new Thickness(0, 0, 0, 4) });
            p2Stack.Children.Add(new TextBlock { Text = "Feeder 02: CAP-100N-0603 (Reel #91024) - OK", FontSize = 12, Foreground = ZeroWpfTheme.SuccessAccent, Margin = new Thickness(0, 0, 0, 4) });
            p2Stack.Children.Add(new TextBlock { Text = "Feeder 03: MCU-STM32F4 (Tray #12) - OK", FontSize = 12, Foreground = ZeroWpfTheme.SuccessAccent });
            p2.Content = p2Stack;

            var p3 = new ZWizardPage
            {
                Title = "3. Quality & Safety Sign-Off",
                Subtitle = "Inspect optical safety interlocks and electronic authorization signature.",
                Icon = "✔"
            };
            var p3Stack = new StackPanel { Margin = new Thickness(16) };
            p3Stack.Children.Add(new TextBlock { Text = "All safety curtains and guard interlocks verified active.", FontSize = 12, Foreground = ZeroWpfTheme.TextSecondary, Margin = new Thickness(0, 0, 0, 6) });
            p3Stack.Children.Add(new TextBlock { Text = "Click 'Finish' to arm robotic cell and begin high-speed execution.", FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = ZeroWpfTheme.PrimaryAccent });
            p3.Content = p3Stack;

            DemoInlineWizard.Pages.Add(p1);
            DemoInlineWizard.Pages.Add(p2);
            DemoInlineWizard.Pages.Add(p3);
            DemoInlineWizard.Finished += (s, e) =>
            {
                ZToastNotification.Success(this, "Production Order WO-2026-904 successfully launched!");
            };

            // 7. Setup BoxPlotChart
            DemoBoxPlot.ChartTitle = "SPC Tolerance Distribution (Six Sigma)";
            DemoBoxPlot.UpperSpecLimit = 12.08;
            DemoBoxPlot.LowerSpecLimit = 11.92;
            DemoBoxPlot.AddPoint(new BoxPlotDataPoint("Batch A", 11.94, 11.98, 12.01, 12.03, 12.06, Color.FromRgb(129, 140, 248)));
            DemoBoxPlot.AddPoint(new BoxPlotDataPoint("Batch B", 11.95, 11.99, 12.00, 12.02, 12.05, Color.FromRgb(56, 189, 248)));
            DemoBoxPlot.AddPoint(new BoxPlotDataPoint("Batch C", 11.91, 11.97, 12.02, 12.04, 12.09, Color.FromRgb(248, 113, 113)) { Outliers = { 12.11 } });
            DemoBoxPlot.AddPoint(new BoxPlotDataPoint("Batch D", 11.96, 11.99, 12.01, 12.03, 12.06, Color.FromRgb(52, 211, 153)));
            DemoBoxPlot.AddPoint(new BoxPlotDataPoint("Batch E", 11.93, 11.98, 12.00, 12.02, 12.07, Color.FromRgb(251, 191, 36)));

            // 8. Setup ZeroPrintPreview
            var docCanvas = new Canvas { Width = 794, Height = 1123, Background = Brushes.White };
            
            var headerBorder = new Border
            {
                Width = 714,
                Height = 80,
                Margin = new Thickness(40, 40, 0, 0),
                BorderThickness = new Thickness(0, 0, 0, 2),
                BorderBrush = new SolidColorBrush(Color.FromRgb(30, 41, 59))
            };
            var titleStack = new StackPanel();
            titleStack.Children.Add(new TextBlock { Text = "CERTIFICATE OF CONFORMANCE & ANALYSIS", FontSize = 18, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(15, 23, 42)), FontFamily = new FontFamily("Segoe UI") });
            titleStack.Children.Add(new TextBlock { Text = "Standard Industrial Quality Control Report  |  ISO 9001:2015 Compliant", FontSize = 11, Foreground = new SolidColorBrush(Color.FromRgb(100, 116, 139)), Margin = new Thickness(0, 4, 0, 0) });
            headerBorder.Child = titleStack;
            docCanvas.Children.Add(headerBorder);

            var contentBox = new Border
            {
                Width = 714,
                Height = 850,
                Margin = new Thickness(40, 140, 0, 0),
                Background = new SolidColorBrush(Color.FromRgb(248, 250, 252)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(226, 232, 240)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(24)
            };
            var bodyStack = new StackPanel();
            bodyStack.Children.Add(new TextBlock { Text = "Batch Lot Number: LOT-2026-0904-MESX", FontWeight = FontWeights.Bold, FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(15, 23, 42)), Margin = new Thickness(0, 0, 0, 8) });
            bodyStack.Children.Add(new TextBlock { Text = "Inspection Station: AOI Workcell #04 (Robotic Cell A)", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(71, 85, 105)), Margin = new Thickness(0, 0, 0, 4) });
            bodyStack.Children.Add(new TextBlock { Text = "Total Units Inspected: 5,000 units  |  Defect Rate: 0.02% (Pass: 4,999, NG: 1)", FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(71, 85, 105)), Margin = new Thickness(0, 0, 0, 16) });
            bodyStack.Children.Add(new TextBlock { Text = "Statistical Six Sigma Process Capability: Cpk = 1.67 (Capable)", FontSize = 13, FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Color.FromRgb(22, 101, 52)), Margin = new Thickness(0, 0, 0, 24) });
            bodyStack.Children.Add(new TextBlock { Text = "Authorized QA Lead Signature:  [ELECTRONICALLY SIGNED BY SYSTEM AUDIT]", FontSize = 12, FontStyle = FontStyles.Italic, Foreground = new SolidColorBrush(Color.FromRgb(100, 116, 139)) });
            contentBox.Child = bodyStack;
            docCanvas.Children.Add(contentBox);

            DemoPrintPreview.SetPages(new[] { docCanvas });

            // 9. Setup PivotGridControl (Multidimensional Cross-Tab OLAP)
            var samplePivotData = new List<DemoProduct>
            {
                new DemoProduct { Category = "Semiconductors", Code = "MCU-STM32F4", Name = "North Plant", Quantity = 4500, Price = 4.25 },
                new DemoProduct { Category = "Semiconductors", Code = "MCU-STM32F4", Name = "South Plant", Quantity = 3200, Price = 4.25 },
                new DemoProduct { Category = "Passive Components", Code = "RES-10K-0402", Name = "North Plant", Quantity = 150000, Price = 0.005 },
                new DemoProduct { Category = "Passive Components", Code = "RES-10K-0402", Name = "South Plant", Quantity = 100000, Price = 0.005 },
                new DemoProduct { Category = "Passive Components", Code = "CAP-100N-0603", Name = "North Plant", Quantity = 90000, Price = 0.012 },
                new DemoProduct { Category = "Passive Components", Code = "CAP-100N-0603", Name = "South Plant", Quantity = 90000, Price = 0.012 },
                new DemoProduct { Category = "Connectors", Code = "CONN-RJ45-1G", Name = "North Plant", Quantity = 6000, Price = 1.85 },
                new DemoProduct { Category = "Connectors", Code = "CONN-RJ45-1G", Name = "South Plant", Quantity = 6000, Price = 1.85 },
                new DemoProduct { Category = "Power Electronics", Code = "REG-LM2596-5", Name = "North Plant", Quantity = 4100, Price = 0.95 },
                new DemoProduct { Category = "Power Electronics", Code = "REG-LM2596-5", Name = "South Plant", Quantity = 4100, Price = 0.95 }
            };
            EnterprisePivotGrid.AddField("Category", PivotArea.RowArea, "Category");
            EnterprisePivotGrid.AddField("Name", PivotArea.ColumnArea, "Factory Facility");
            EnterprisePivotGrid.AddField("Quantity", PivotArea.DataArea, "Total Qty", PivotSummaryType.Sum);
            EnterprisePivotGrid.AddField("Total", PivotArea.DataArea, "Total Value ($)", PivotSummaryType.Sum);
            EnterprisePivotGrid.DataSource = samplePivotData;

            // 10. Setup RangeControl (Visual Timeline & Range Selector)
            DemoRangeControl.DataType = RangeDataType.DateTime;
            DemoRangeControl.Interval = RangeInterval.Day;
            DemoRangeControl.TotalStartDate = new DateTime(2026, 1, 1);
            DemoRangeControl.TotalEndDate = new DateTime(2026, 12, 31);
            DemoRangeControl.SelectedStartDate = new DateTime(2026, 2, 15);
            DemoRangeControl.SelectedEndDate = new DateTime(2026, 8, 30);

            // Populate sample time-series data points (weekly production volumes)
            var rangePoints = new List<RangeDataPoint>();
            var rnd = new Random(42);
            for (var d = new DateTime(2026, 1, 1); d <= new DateTime(2026, 12, 31); d = d.AddDays(7))
            {
                double val = 40 + rnd.Next(10, 80) + Math.Sin(d.DayOfYear / 40.0) * 25;
                rangePoints.Add(new RangeDataPoint(d, Math.Max(5, val)));
            }
            DemoRangeControl.SetDataPoints(rangePoints);
            DemoRangeControl.RangeSelectionChanged += (s, e) => UpdateRangeReadout();
            UpdateRangeReadout();
        }

        private void UpdateRangeReadout()
        {
            if (TxtRangeReadout == null || DemoRangeControl == null) return;
            var start = DemoRangeControl.SelectedStartDate;
            var end = DemoRangeControl.SelectedEndDate;
            int days = (int)(end - start).TotalDays;
            TxtRangeReadout.Text = $"{start:yyyy-MM-dd} to {end:yyyy-MM-dd} (Span: {days} days)";
        }

        private void RangeOption_Changed(object sender, RoutedEventArgs e)
        {
            if (DemoRangeControl == null) return;
            DemoRangeControl.ShowRangeThumbs = ChkRangeThumbs?.IsChecked == true;
            DemoRangeControl.ShowBackgroundGraph = ChkRangeGraph?.IsChecked == true;
            DemoRangeControl.ShowRuler = ChkRangeRuler?.IsChecked == true;
            DemoRangeControl.EnableZoom = ChkRangeZoom?.IsChecked == true;
            DemoRangeControl.EnablePan = ChkRangePan?.IsChecked == true;
            DemoRangeControl.SnapToInterval = ChkRangeSnap?.IsChecked == true;
        }

        private void GraphType_Changed(object sender, RoutedEventArgs e)
        {
            if (DemoRangeControl == null) return;
            if (RadGraphHist?.IsChecked == true)
            {
                DemoRangeControl.BackgroundGraphType = RangeGraphType.Histogram;
            }
            else if (RadGraphLine?.IsChecked == true)
            {
                DemoRangeControl.BackgroundGraphType = RangeGraphType.Line;
            }
            else
            {
                DemoRangeControl.BackgroundGraphType = RangeGraphType.Area;
            }
        }

        private void BtnResetRangeView_Click(object sender, RoutedEventArgs e)
        {
            if (DemoRangeControl == null) return;
            DemoRangeControl.TotalStartDate = new DateTime(2026, 1, 1);
            DemoRangeControl.TotalEndDate = new DateTime(2026, 12, 31);
            DemoRangeControl.SelectedStartDate = new DateTime(2026, 1, 1);
            DemoRangeControl.SelectedEndDate = new DateTime(2026, 12, 31);
            UpdateRangeReadout();
            ZToastNotification.Info(this, "ZRangeControl reset to full 2026 timeline.");
        }

        private void BtnApplyFilter_Click(object sender, RoutedEventArgs e)
        {
            string sql = DemoFilterControl.RootGroup.ToSqlWhere();
            TxtGeneratedSql.Text = sql;
            ZToastNotification.Info(this, "Filter Criteria Compiled: " + sql);
        }

        private void BtnResetFilter_Click(object sender, RoutedEventArgs e)
        {
            DemoFilterControl.RootGroup.Children.Clear();
            DemoFilterControl.RootGroup.AddCondition("Status", FilterComparisonOperator.Equals, "Active");
            DemoFilterControl.RebuildTreeUI();
            TxtGeneratedSql.Text = DemoFilterControl.RootGroup.ToSqlWhere();
            ZToastNotification.Info(this, "Filter criteria reset to default.");
        }

        private void BtnToastSuccess_Click(object sender, RoutedEventArgs e)
        {
            ZToastNotification.Success(this, "Production batch #8091 successfully released to shopfloor.");
        }

        private void BtnToastInfo_Click(object sender, RoutedEventArgs e)
        {
            ZToastNotification.Info(this, "PLC connection synchronized at 10 ms cycle (Modbus TCP).");
        }

        private void BtnToastWarning_Click(object sender, RoutedEventArgs e)
        {
            ZToastNotification.Warning(this, "Thermal threshold approaching USL warning limit (82.5°C).");
        }

        private void BtnToastError_Click(object sender, RoutedEventArgs e)
        {
            ZToastNotification.Error(this, "Emergency Stop circuit tripped on Conveyor CV-401!");
        }

        private void BtnToastAlarm_Click(object sender, RoutedEventArgs e)
        {
            ZToastNotification.Alarm(this, "Critical: High-temperature limit exceeded on Exothermic Reactor RX-401 (94.8°C)!", 4000);
        }

        private void ComboDeliveryMode_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ComboDeliveryMode.SelectedItem is ZeroNotificationDeliveryMode mode)
            {
                ToastStackManager.DeliveryMode = mode;
                if (IsLoaded)
                {
                    ZToastNotification.Info(this, $"Notification delivery mode switched to: {mode}");
                }
            }
        }

        private void ChkRouteAlarmsToSystem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is CheckBox chk)
            {
                ToastStackManager.RouteAlarmsToSystem = chk.IsChecked == true;
            }
        }

        private void BtnToastSystem_Click(object sender, RoutedEventArgs e)
        {
            WindowsNotificationBridge.ShowNotification(
                "ZeroUI SCADA Event",
                "PLC Alert: Reactor RX-401 pressure threshold exceeded (4.8 Bar). Click to inspect.",
                ToastType.Alarm,
                onClick: () =>
                {
                    ZToastNotification.Info(this, "Operator activated window via Windows Action Center notification.");
                });
        }

        private void BtnToggleD3D_Click(object sender, RoutedEventArgs e)
        {
            DemoD3DCanvas.IsRenderingActive = !DemoD3DCanvas.IsRenderingActive;
            BtnToggleD3D.Content = DemoD3DCanvas.IsRenderingActive ? "⏸️ Pause GPU" : "▶️ Resume GPU";
            ZToastNotification.Info(this, DemoD3DCanvas.IsRenderingActive ? "DirectX 11 GPU rendering active (60-144 FPS)." : "DirectX 11 GPU rendering paused.");
        }

        private void BtnTriggerD3DFrame_Click(object sender, RoutedEventArgs e)
        {
            DemoD3DCanvas.RenderCurrentFrame();
            ZToastNotification.Success(this, "Direct3D 11 GPU frame rendered & composited via D3DImage.");
        }

        private void BtnD3DStream1M_Click(object sender, RoutedEventArgs e)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            const int count = 1_000_000;
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                data[i] = (float)(Math.Sin(t * 120.0) * Math.Cos(t * 3.0) + 0.15 * Math.Sin(t * 5000.0));
            }
            // Add narrow spikes to prove MinMax decimation preserves critical peaks
            data[count / 4] = 2.8f;
            data[count / 2] = -2.8f;
            data[count * 3 / 4] = 2.5f;

            DemoD3DCanvas.EnableWaveformDemo = false;
            DemoD3DCanvas.DecimationMode = ZeroGraphics.Waveform.Pipeline.WaveformDecimationMode.MinMax;
            DemoD3DCanvas.TraceColor = System.Windows.Media.Color.FromRgb(0x00, 0xFF, 0x88); // Neon emerald
            DemoD3DCanvas.AutoScale = true;
            DemoD3DCanvas.SetData(data);
            sw.Stop();

            ZToastNotification.Success(this, $"Streamed 1,000,000 points to GPU with MinMax Decimation in {sw.ElapsedMilliseconds} ms.");
        }

        private void BtnD3DStream100kLttb_Click(object sender, RoutedEventArgs e)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            const int count = 100_000;
            float[] data = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                data[i] = (float)(Math.Sin(t * 40.0) + 0.5 * Math.Sin(t * 120.0) + 0.25 * Math.Sin(t * 300.0));
            }

            DemoD3DCanvas.EnableWaveformDemo = false;
            DemoD3DCanvas.DecimationMode = ZeroGraphics.Waveform.Pipeline.WaveformDecimationMode.Lttb;
            DemoD3DCanvas.TraceColor = System.Windows.Media.Color.FromRgb(0xFF, 0xB7, 0x03); // Amber/gold
            DemoD3DCanvas.AutoScale = true;
            DemoD3DCanvas.SetData(data);
            sw.Stop();

            ZToastNotification.Success(this, $"Streamed 100,000 points to GPU with LTTB Decimation in {sw.ElapsedMilliseconds} ms.");
        }

        private void BtnD3DOscilloscope_Click(object sender, RoutedEventArgs e)
        {
            DemoD3DCanvas.SetData((float[]?)null);
            DemoD3DCanvas.EnableWaveformDemo = true;
            DemoD3DCanvas.TraceColor = System.Windows.Media.Color.FromRgb(0x00, 0xE5, 0xFF); // Neon cyan
            ZToastNotification.Info(this, "Switched to interactive animated multi-frequency oscilloscope demo.");
        }

        #region Automatic Render Optimizer Handlers

        private void CmbOptimizerMode_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (PrimaryCard == null) return;
            UpdateOptimizerState();
        }

        private void SliderElevation_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (TxtValElevation != null) TxtValElevation.Text = $"{SliderElevation.Value:F0} px";
            UpdateOptimizerState();
        }

        private void SliderBlur_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (TxtValBlur != null) TxtValBlur.Text = $"{SliderBlur.Value:F0} px";
            UpdateOptimizerState();
        }

        private void SliderGlow_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (TxtValGlow != null) TxtValGlow.Text = $"{SliderGlow.Value:F1}";
            UpdateOptimizerState();
        }

        private void CmbBatchCount_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (PanelOptimizerCards == null) return;
            UpdateOptimizerState();
        }

        private void BtnPresetFlat_Click(object sender, RoutedEventArgs e)
        {
            SliderElevation.Value = 0;
            SliderBlur.Value = 0;
            SliderGlow.Value = 0;
            CmbBatchCount.SelectedIndex = 0;
            CmbOptimizerMode.SelectedIndex = 0;
            ZToastNotification.Info(this, "Preset applied: Flat UI (Labels + Buttons). Routed to pure CPU DirectWrite!");
        }

        private void BtnPresetElevated_Click(object sender, RoutedEventArgs e)
        {
            SliderElevation.Value = 12;
            SliderBlur.Value = 20;
            SliderGlow.Value = 0;
            CmbBatchCount.SelectedIndex = 0;
            CmbOptimizerMode.SelectedIndex = 0;
            ZToastNotification.Success(this, "Preset applied: Elevated Glass Card. Routed to Hybrid (GPU SDF Shadow + CPU subpixel text)!");
        }

        private void BtnPresetNeon_Click(object sender, RoutedEventArgs e)
        {
            SliderElevation.Value = 10;
            SliderBlur.Value = 16;
            SliderGlow.Value = 1.0;
            CmbBatchCount.SelectedIndex = 0;
            CmbOptimizerMode.SelectedIndex = 0;
            ZToastNotification.Success(this, "Preset applied: Cyberpunk Neon Bloom. Routed to Live GPU NeonGlowSdf shader!");
        }

        private void BtnPresetBatch_Click(object sender, RoutedEventArgs e)
        {
            SliderElevation.Value = 8;
            SliderBlur.Value = 14;
            SliderGlow.Value = 0;
            CmbBatchCount.SelectedIndex = 3; // 32 Cards
            CmbOptimizerMode.SelectedIndex = 0;
            ZToastNotification.Success(this, "Preset applied: 32x Batched Cards. Routed to 9-Slice Atlas (95% draw calls saved)!");
        }

        private void BtnFlushAtlas_Click(object sender, RoutedEventArgs e)
        {
            ZeroUI.Core.Rendering.Optimizer.ZeroShadowAtlas.Clear();
            UpdateAtlasTelemetry();
            ZToastNotification.Info(this, "9-Slice Shadow Atlas cache cleared.");
        }

        private void UpdateOptimizerState()
        {
            if (PrimaryCard == null || SecondaryCard == null) return;

            int batchCount = 1;
            if (CmbBatchCount != null)
            {
                switch (CmbBatchCount.SelectedIndex)
                {
                    case 1: batchCount = 4; break;
                    case 2: batchCount = 12; break;
                    case 3: batchCount = 32; break;
                    default: batchCount = 1; break;
                }
            }

            var mode = ZeroUI.Wpf.Rendering.Optimizer.OptimizerRoutingMode.Auto;
            if (CmbOptimizerMode != null)
            {
                switch (CmbOptimizerMode.SelectedIndex)
                {
                    case 1: mode = ZeroUI.Wpf.Rendering.Optimizer.OptimizerRoutingMode.ForceCpu; break;
                    case 2: mode = ZeroUI.Wpf.Rendering.Optimizer.OptimizerRoutingMode.ForceGpuShader; break;
                    case 3: mode = ZeroUI.Wpf.Rendering.Optimizer.OptimizerRoutingMode.ForceGpuAtlas; break;
                    default: mode = ZeroUI.Wpf.Rendering.Optimizer.OptimizerRoutingMode.Auto; break;
                }
            }

            double elev = SliderElevation?.Value ?? 8.0;
            double blur = SliderBlur?.Value ?? 14.0;
            double glow = SliderGlow?.Value ?? 0.0;

            PrimaryCard.Elevation = elev;
            PrimaryCard.BlurRadius = blur;
            PrimaryCard.GlowIntensity = glow;
            PrimaryCard.OptimizationMode = mode;
            PrimaryCard.BatchCount = batchCount;

            SecondaryCard.Elevation = elev;
            SecondaryCard.BlurRadius = blur;
            SecondaryCard.GlowIntensity = glow;
            SecondaryCard.OptimizationMode = mode;
            SecondaryCard.BatchCount = batchCount;

            // Generate additional sample cards when batchCount > 1
            SyncBatchCards(batchCount, elev, blur, glow, mode);

            // Trigger visual update
            PrimaryCard.InvalidateVisual();
            SecondaryCard.InvalidateVisual();

            // Telemetry
            UpdateAtlasTelemetry();
            UpdateDecisionDisplay();
        }

        private void SyncBatchCards(int count, double elev, double blur, double glow, ZeroUI.Wpf.Rendering.Optimizer.OptimizerRoutingMode mode)
        {
            if (PanelOptimizerCards == null) return;

            // Keep the 3 permanent showcase cards
            while (PanelOptimizerCards.Children.Count > 3)
            {
                PanelOptimizerCards.Children.RemoveAt(PanelOptimizerCards.Children.Count - 1);
            }

            int extra = Math.Min(count - 1, 30);
            for (int i = 0; i < extra; i++)
            {
                var card = new ZeroUI.Wpf.Rendering.Optimizer.ZOptimizedCard
                {
                    Width = 260,
                    Height = 140,
                    Margin = new Thickness(0, 0, 16, 16),
                    Elevation = elev,
                    BlurRadius = blur,
                    GlowIntensity = glow,
                    OptimizationMode = mode,
                    BatchCount = count,
                    Padding = new Thickness(14)
                };

                var sp = new StackPanel();
                sp.Children.Add(new TextBlock { Text = $"📦 Batched Card #{i + 3}", FontWeight = FontWeights.Bold, FontSize = 12.5, Foreground = ZeroWpfTheme.TextPrimary });
                sp.Children.Add(new TextBlock { Text = "9-Slice Atlas Cache Instance", FontSize = 11, Foreground = ZeroWpfTheme.TextSecondary, Margin = new Thickness(0, 4, 0, 8) });
                sp.Children.Add(new TextBlock { Text = "Zero VRAM Re-allocation", FontSize = 10, Foreground = ZeroWpfTheme.SuccessAccent, FontWeight = FontWeights.SemiBold });

                card.Child = sp;
                PanelOptimizerCards.Children.Add(card);
            }
        }

        private void UpdateDecisionDisplay()
        {
            if (PrimaryCard == null) return;

            var pipeline = PrimaryCard.AssignedPipeline;
            TxtTelemetryPipeline.Text = $"PIPELINE: {pipeline.ToString().ToUpperInvariant()}";
            TxtTelemetryShader.Text = $"Shader: {PrimaryCard.ActiveShader}";
            TxtTelemetrySpeedup.Text = $"Speedup: {PrimaryCard.EstimatedSpeedupFactor:F1}x";
            TxtTelemetryReason.Text = PrimaryCard.DecisionReason;

            switch (pipeline)
            {
                case ZeroUI.Core.Rendering.Optimizer.RenderPipelineTarget.Cpu:
                    BadgePipeline.Background = new SolidColorBrush(Color.FromRgb(100, 116, 139)); // Slate
                    break;
                case ZeroUI.Core.Rendering.Optimizer.RenderPipelineTarget.GpuAtlas:
                    BadgePipeline.Background = new SolidColorBrush(Color.FromRgb(16, 185, 129)); // Emerald
                    break;
                case ZeroUI.Core.Rendering.Optimizer.RenderPipelineTarget.GpuShader:
                    BadgePipeline.Background = new SolidColorBrush(Color.FromRgb(245, 158, 11)); // Amber
                    break;
                default: // Hybrid
                    BadgePipeline.Background = new SolidColorBrush(Color.FromRgb(2, 132, 199)); // Sky blue
                    break;
            }

            var monitor = ZeroUI.Wpf.Rendering.Optimizer.ZeroWpfRenderMonitor.Instance;
            TxtFidelityBadge.Text = $"TIER: {monitor.CurrentFidelity.ToString().ToUpperInvariant()} ({(monitor.CurrentFidelity == ZeroUI.Core.Rendering.Optimizer.RenderFidelityTier.Ultra ? "144 FPS" : "60 FPS")})";
            TxtMonitorFps.Text = $"FPS: {monitor.CurrentFps:F1} | {monitor.RollingAverageFrameTimeMs:F1}ms";

            if (TxtGpuAdapterBadge != null)
            {
                var tier = ZeroUI.Core.Rendering.Optimizer.ZeroGpuCapabilities.CurrentTier;
                string tierName = tier switch
                {
                    ZeroUI.Core.Rendering.Optimizer.HardwareGpuTier.Tier2_Discrete => "Discrete",
                    ZeroUI.Core.Rendering.Optimizer.HardwareGpuTier.Tier1_Integrated => "Integrated",
                    _ => "Software"
                };
                TxtGpuAdapterBadge.Text = $"GPU: {ZeroUI.Core.Rendering.Optimizer.ZeroGpuCapabilities.AdapterName} ({tierName} | {ZeroUI.Core.Rendering.Optimizer.ZeroGpuCapabilities.DedicatedVramMb:F0}MB)";
            }
        }

        private void UpdateAtlasTelemetry()
        {
            if (TxtAtlasPatches == null) return;
            TxtAtlasPatches.Text = $"{ZeroUI.Core.Rendering.Optimizer.ZeroShadowAtlas.CachedPatchCount} Patches";
            TxtAtlasHitRate.Text = $"{ZeroUI.Core.Rendering.Optimizer.ZeroShadowAtlas.HitRatePercentage:F1}%";
            long hits = ZeroUI.Core.Rendering.Optimizer.ZeroShadowAtlas.CacheHits;
            TxtAtlasSavedCalls.Text = hits > 0 ? $"{hits} Calls Saved" : "95% Reduction";
        }

        private void BtnToggleHUD_Click(object sender, RoutedEventArgs e)
        {
            if (MasterHUD == null) return;
            MasterHUD.Visibility = MasterHUD.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
            BtnToggleHUD.Content = MasterHUD.Visibility == Visibility.Visible ? "⚡ HUD [ON]" : "⚡ HUD";
        }

        #endregion

        private void BtnShowModalConfirm_Click(object sender, RoutedEventArgs e)
        {
            bool confirmed = ZModalDialog.Confirm(this,
                "Confirm Batch Release",
                "Are you sure you want to dispatch Batch WO-2026-904 to Robotic Workcell A? All feeder allocations and safety interlocks have been verified.",
                "Release Batch",
                "Cancel");

            if (confirmed)
            {
                ZToastNotification.Success(this, "Batch dispatched successfully to manufacturing line!");
            }
            else
            {
                ZToastNotification.Warning(this, "Dispatch cancelled by operator.");
            }
        }

        private bool _isLotoActive = false;

        private void BtnToggleLoto_Click(object sender, RoutedEventArgs e)
        {
            _isLotoActive = !_isLotoActive;
            var flag = _isLotoActive ? DeviceStatusFlags.LockedOut : DeviceStatusFlags.None;
            if (PlantCanvas.Scene != null)
            {
                foreach (var node in PlantCanvas.Scene.RootNodes)
                {
                    if (node is ZeroSceneNode zNode && (zNode.Id == "P-101A" || zNode.Id == "XV-101"))
                    {
                        zNode.StatusFlags = flag;
                    }
                }
                PlantCanvas.InvalidateVisual();
            }
            BtnToggleLoto.Content = _isLotoActive ? "🔓 Release OSHA LOTO" : "🔒 Toggle OSHA LOTO";
            if (_isLotoActive)
            {
                ZToastNotification.Alarm(this, "OSHA LOTO Padlock applied to Pump P-101A and Valve XV-101!", 4000);
            }
            else
            {
                ZToastNotification.Success(this, "OSHA LOTO Padlock removed. System clear for operation.");
            }
        }

        private void BtnTunePid_Click(object sender, RoutedEventArgs e)
        {
            var screenPoint = PointToScreen(new Point(Math.Max(50, ActualWidth - 420), 100));
            ZPidFlyout.ShowFlyout(this, screenPoint, "PIC-101", "Boiler Steam Header Pressure");
            ZToastNotification.Info(this, "PID Faceplate activated. Live 60 FPS loop tuning active.");
        }

        private void BtnToggleCrosshair_Click(object sender, RoutedEventArgs e)
        {
            AreaChart.CrosshairMode = AreaChart.CrosshairMode == CrosshairMode.Both ? CrosshairMode.None : CrosshairMode.Both;
            AreaChart.InvalidateVisual();
            BarChart.CrosshairMode = AreaChart.CrosshairMode;
            BarChart.InvalidateVisual();
            ZToastNotification.Info(this, $"Crosshair HUD mode: {AreaChart.CrosshairMode}");
        }

        private void BtnToggleSpcBelts_Click(object sender, RoutedEventArgs e)
        {
            AreaChart.EnableSpcBelts = !AreaChart.EnableSpcBelts;
            AreaChart.InvalidateVisual();
            BarChart.EnableSpcBelts = AreaChart.EnableSpcBelts;
            BarChart.InvalidateVisual();
            ZToastNotification.Info(this, AreaChart.EnableSpcBelts ? "SPC 3σ Limit Belts (UCL, CL, LCL) enabled." : "SPC 3σ Limit Belts hidden.");
        }

        #endregion

    }
}
