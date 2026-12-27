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
        #region Detail Drawer Handlers

        private void BtnDetailDrawer_Click(object sender, RoutedEventArgs e)
        {
            UpdateWpfDrawerSelection();
            MainDetailDrawer.Toggle();
        }

        private void BtnDrawerDispatch_Click(object sender, RoutedEventArgs e)
        {
            ZToastNotification.Success(this, $"Express dispatch requested for {DrawerItemCode.Text} ({DrawerQuantity.Text})!");
        }

        private void BtnDrawerPrintLabel_Click(object sender, RoutedEventArgs e)
        {
            ZToastNotification.Info(this, $"Print job queued for lot {DrawerLotNumber.Text} on Zebra Thermal Printer.");
        }

        private void BtnDrawerAuditLog_Click(object sender, RoutedEventArgs e)
        {
            ZToastNotification.Info(this, $"Audit trail verified: All quality check gates passed for {DrawerItemCode.Text}.");
        }

        private void UpdateWpfDrawerSelection()
        {
            if (VirtualGrid == null || VirtualGrid.DataSource == null) return;
            int modelRow = VirtualGrid.SelectedIndex;
            if (modelRow < 0 || modelRow >= VirtualGrid.DataSource.TotalRowCount) return;

            CellValueBuffer buf = new CellValueBuffer();
            // Columns:
            // 0: Active, 1: Category, 2: Id, 3: Material Code, 4: Description, 5: Quantity, 6: Unit Price, 7: Total Amount, 8: Yield, 9: Lot, 10: Status
            VirtualGrid.DataSource.GetCellValue(modelRow, 3, ref buf);
            string itemCode = buf.Text.ToString();

            VirtualGrid.DataSource.GetCellValue(modelRow, 4, ref buf);
            string itemName = buf.Text.ToString();

            VirtualGrid.DataSource.GetCellValue(modelRow, 1, ref buf);
            string category = buf.Text.ToString();

            VirtualGrid.DataSource.GetCellValue(modelRow, 5, ref buf);
            string qty = buf.Text.ToString();

            VirtualGrid.DataSource.GetCellValue(modelRow, 6, ref buf);
            string price = buf.Text.ToString();

            VirtualGrid.DataSource.GetCellValue(modelRow, 7, ref buf);
            string total = buf.Text.ToString();

            VirtualGrid.DataSource.GetCellValue(modelRow, 8, ref buf);
            string yieldRate = buf.Text.ToString();

            VirtualGrid.DataSource.GetCellValue(modelRow, 9, ref buf);
            string lot = buf.Text.ToString();

            VirtualGrid.DataSource.GetCellValue(modelRow, 10, ref buf);
            string status = buf.Text.ToString();

            MainDetailDrawer.Title = string.IsNullOrEmpty(itemCode) ? "Material Specification" : itemCode;
            MainDetailDrawer.Subtitle = string.IsNullOrEmpty(itemName) ? "Entity Telemetry & Parameters" : itemName;

            DrawerItemCode.Text = itemCode;
            DrawerItemName.Text = itemName;
            DrawerCategory.Text = category;
            DrawerQuantity.Text = $"{qty} Units";
            DrawerUnitPrice.Text = $"${price}";
            DrawerTotalAmount.Text = $"${total}";
            DrawerLotNumber.Text = lot;
            DrawerYieldRate.Text = yieldRate;
            DrawerStatus.Text = status;

            bool isPassed = status.IndexOf("Pass", StringComparison.OrdinalIgnoreCase) >= 0;
            DrawerStatus.Foreground = isPassed ? new SolidColorBrush(Color.FromRgb(16, 185, 129)) : new SolidColorBrush(Color.FromRgb(245, 158, 11));
        }

        #endregion

        #region Issue #2 Audit & Modern UI Handlers

        private void OnOpenFlyoutClicked(object sender, RoutedEventArgs e)
        {
            if (AuditDemoFlyout != null)
            {
                AuditDemoFlyout.Show(DemoFlyoutTargetBtn);
            }
        }

        private void OnApplyFlyoutFilterClicked(object sender, RoutedEventArgs e)
        {
            if (AuditDemoFlyout != null)
            {
                AuditDemoFlyout.Hide();
            }
        }

        private void OnLaunchZeroWindowClicked(object sender, RoutedEventArgs e)
        {
            var win = new ZWindow
            {
                Title = "ZWindow ⚡ Frameless Chrome Demo",
                Width = 640,
                Height = 420,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this
            };

            var titleBar = new ZTitleBar
            {
                Title = "ZWindow ⚡ Frameless Demo"
            };

            var rootGrid = new Grid();
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            Grid.SetRow(titleBar, 0);
            rootGrid.Children.Add(titleBar);

            var contentPanel = new StackPanel { Margin = new Thickness(24) };
            contentPanel.Children.Add(new TextBlock
            {
                Text = "Modern Frameless ZWindow Architecture",
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 8)
            });
            contentPanel.Children.Add(new TextBlock
            {
                Text = "Integrated WindowChrome, custom dark title bar, draggable client frame, double-click maximize, and ZeroUI dynamic skin synchronization.",
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 16)
            });

            var closeBtn = new Button
            {
                Content = "Close Demo Window",
                Height = 32,
                Padding = new Thickness(16, 0, 16, 0),
                HorizontalAlignment = HorizontalAlignment.Left
            };
            closeBtn.Click += (s, args) => win.Close();
            contentPanel.Children.Add(closeBtn);

            Grid.SetRow(contentPanel, 1);
            rootGrid.Children.Add(contentPanel);

            win.Content = rootGrid;
            win.ShowDialog();
        }

        #region SCADA Safety & Instruments Demo Handlers

        private void SetupSafetyDemo()
        {
            if (WpfEStop != null)
            {
                WpfEStop.Tripped += (s, e) =>
                {
                    if (TxtWpfEStopStatus != null)
                    {
                        TxtWpfEStopStatus.Text = "Status: TRIPPED (Interlock Open)";
                        TxtWpfEStopStatus.Foreground = new SolidColorBrush(Color.FromRgb(239, 68, 68));
                    }
                    ScadaAlarmEngine.RaiseAlarm("ESTOP_WPF", "Safety.Line1.EStop", "CRITICAL: E-Stop Latched on Line 1", ScadaAlarmSeverity.Critical);
                };
                WpfEStop.ResetCompleted += (s, e) =>
                {
                    if (TxtWpfEStopStatus != null)
                    {
                        TxtWpfEStopStatus.Text = "Status: READY (Contacts 1 & 2 Closed)";
                        TxtWpfEStopStatus.Foreground = new SolidColorBrush(Color.FromRgb(34, 197, 94));
                    }
                    ScadaAlarmEngine.Acknowledge("ESTOP_WPF", "WPF Operator");
                    ScadaAlarmEngine.ClearAlarm("ESTOP_WPF");
                };
            }
        }

        private void BtnWpfTripEStop_Click(object sender, RoutedEventArgs e)
        {
            WpfEStop.Trip();
            if (TxtWpfEStopStatus != null)
            {
                TxtWpfEStopStatus.Text = "Status: TRIPPED (Interlock Open)";
                TxtWpfEStopStatus.Foreground = new SolidColorBrush(Color.FromRgb(239, 68, 68));
            }
            ScadaAlarmEngine.RaiseAlarm("ESTOP_WPF", "Safety.Line1.EStop", "CRITICAL: E-Stop Latched on Line 1", ScadaAlarmSeverity.Critical);
        }

        private void BtnWpfResetEStop_Click(object sender, RoutedEventArgs e)
        {
            WpfEStop.Reset();
            if (TxtWpfEStopStatus != null)
            {
                TxtWpfEStopStatus.Text = "Status: READY (Contacts 1 & 2 Closed)";
                TxtWpfEStopStatus.Foreground = new SolidColorBrush(Color.FromRgb(34, 197, 94));
            }
            ScadaAlarmEngine.Acknowledge("ESTOP_WPF", "WPF Operator");
            ScadaAlarmEngine.ClearAlarm("ESTOP_WPF");
        }

        private void BtnWpfBreakBeam_Click(object sender, RoutedEventArgs e)
        {
            WpfLightCurtain.SimulateObstacle(7, 3);
            if (TxtWpfCurtainStatus != null)
            {
                TxtWpfCurtainStatus.Text = "Safety Field: INTRUSION (OSSD Trip)";
                TxtWpfCurtainStatus.Foreground = new SolidColorBrush(Color.FromRgb(239, 68, 68));
            }
            ScadaAlarmEngine.RaiseAlarm("CURTAIN_WPF", "Safety.Curtain.Trip", "HIGH: Optical Curtain Intrusion Detected at Station 4", ScadaAlarmSeverity.High);
        }

        private void BtnWpfClearBeam_Click(object sender, RoutedEventArgs e)
        {
            WpfLightCurtain.ClearObstacle();
            if (TxtWpfCurtainStatus != null)
            {
                TxtWpfCurtainStatus.Text = "Safety Field: CLEAR (OSSD Active)";
                TxtWpfCurtainStatus.Foreground = new SolidColorBrush(Color.FromRgb(34, 197, 94));
            }
            ScadaAlarmEngine.ClearAlarm("CURTAIN_WPF");
        }

        private void BtnWpfSpikeMeter_Click(object sender, RoutedEventArgs e)
        {
            WpfMeterVertical.Value = 92.4;
            ScadaAlarmEngine.RaiseAlarm("PRESS_WPF", "Header.Line1.Pressure", "WARNING: Header pressure exceeds 85 bar threshold", ScadaAlarmSeverity.High);
        }

        private void BtnWpfResetMeter_Click(object sender, RoutedEventArgs e)
        {
            WpfMeterVertical.Value = 68.5;
            ScadaAlarmEngine.ClearAlarm("PRESS_WPF");
        }

        private void BtnWpfCycleLed_Click(object sender, RoutedEventArgs e)
        {
            WpfLedRun.State = (MultiStateLedState)(((int)WpfLedRun.State + 1) % 7);
            WpfLedIdle.State = (MultiStateLedState)(((int)WpfLedIdle.State + 1) % 7);
        }

        #region Design-Time & RAD Demo Handlers
        private ZeroUI.Wpf.Design.Adorners.DesignOverlayAdorner? _gridAdorner;
        private bool _isAdornerVisible = false;

        private void SetupDesignToolsDemo()
        {
            try
            {
                ZeroUI.Wpf.Design.Metadata.ZeroWpfMetadataProvider.Register();
                PopulateDesignMockData();
                TxtDesignCodeSnippet.Text = @"<!-- ZeroUI WPF Design-Time Telemetry Grid -->
<datagrid:ZGrid x:Name=""TelemetryGrid""
                          ShowAutoFilterRow=""True""
                          ShowGroupPanel=""True""
                          d:DataContext=""{d:DesignInstance Type=mock:DesignTelemetryRecord, IsDesignTimeCreatable=True}"">
    <datagrid:ZGrid.Columns>
        <datagrid:ZeroColumn FieldName=""Id"" HeaderText=""ID"" Width=""60"" Alignment=""Right"" />
        <datagrid:ZeroColumn FieldName=""TagName"" HeaderText=""Tag Name"" Width=""140"" Alignment=""Left"" />
        <datagrid:ZeroColumn FieldName=""Value"" HeaderText=""Process Value"" Width=""120"" Alignment=""Right"" FormatString=""N2"" />
        <datagrid:ZeroColumn FieldName=""Unit"" HeaderText=""Eng Unit"" Width=""80"" Alignment=""Center"" />
        <datagrid:ZeroColumn FieldName=""Status"" HeaderText=""Health Status"" Width=""100"" Alignment=""Center"" />
        <datagrid:ZeroColumn FieldName=""Timestamp"" HeaderText=""Last Sample"" Width=""160"" Alignment=""Left"" />
    </datagrid:ZGrid.Columns>
</datagrid:ZGrid>";
            }
            catch { }
        }

        private void PopulateDesignMockData()
        {
            var virtualSource = ZeroUI.Wpf.Design.Mock.DesignDataFactory.CreateSampleVirtualSource(15);
            DesignSampleGrid.Columns.Clear();
            DesignSampleGrid.Columns.Add(new ZeroColumn("Id", 60, CellAlignment.Right));
            DesignSampleGrid.Columns.Add(new ZeroColumn("TagName", 130, CellAlignment.Left));
            DesignSampleGrid.Columns.Add(new ZeroColumn("Value", 100, CellAlignment.Right));
            DesignSampleGrid.Columns.Add(new ZeroColumn("Unit", 70, CellAlignment.Center));
            DesignSampleGrid.Columns.Add(new ZeroColumn("Status", 90, CellAlignment.Center));
            DesignSampleGrid.Columns.Add(new ZeroColumn("Timestamp", 150, CellAlignment.Left));
            DesignSampleGrid.DataSource = virtualSource;
        }

        private void BtnRegenerateDesignData_Click(object sender, RoutedEventArgs e)
        {
            PopulateDesignMockData();
        }

        private void BtnToggleDesignAdorner_Click(object sender, RoutedEventArgs e)
        {
            var layer = System.Windows.Documents.AdornerLayer.GetAdornerLayer(DesignSampleGrid);
            if (layer == null) return;

            if (_isAdornerVisible && _gridAdorner != null)
            {
                layer.Remove(_gridAdorner);
                _isAdornerVisible = false;
            }
            else
            {
                _gridAdorner = new ZeroUI.Wpf.Design.Adorners.DesignOverlayAdorner(DesignSampleGrid, "ZGrid (d:DataContext Active)");
                layer.Add(_gridAdorner);
                _isAdornerVisible = true;
            }
        }

        private void BtnCopyDesignSnippet_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Clipboard.SetText(TxtDesignCodeSnippet.Text);
                MessageBox.Show("XAML Snippet copied to clipboard!", "ZeroUI RAD Assistant", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch { }
        }
        #endregion

        #endregion
        #endregion
    }
}
