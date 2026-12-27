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
        private void SetupCharts()
        {
            // 1. Bar Chart
            var salesSeries = new ChartSeries("Sales", Color.FromRgb(129, 140, 248));
            var targetSeries = new ChartSeries("Target", Color.FromRgb(166, 227, 161));
            string[] months = new[] { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };
            double[] sales = new[] { 45.0, 52.0, 58.0, 64.0, 78.0, 85.0, 92.0, 88.0, 95.0, 104.0, 115.0, 128.0 };

            for (int i = 0; i < months.Length; i++)
            {
                salesSeries.AddPoint(months[i], sales[i]);
            }
            BarChart.Series.Add(salesSeries);

            // 2. Area Spline Chart
            var workloadSeries = new ChartSeries("CPU %", Color.FromRgb(243, 139, 168));
            double[] loads = new double[] { 18, 22, 25, 42, 68, 75, 82, 80, 71, 65, 54, 48, 52, 60, 78, 88, 92, 85, 62, 45, 34, 28, 22, 19 };
            for (int i = 0; i < loads.Length; i++)
            {
                workloadSeries.AddPoint($"{i}:00", loads[i]);
            }
            AreaChart.Series.Add(workloadSeries);

            // 3. Candlestick Chart
            var now = DateTime.Now.Date.AddDays(-30);
            double basePrice = 180.0;
            var rand = new Random(42);
            for (int i = 0; i < 30; i++)
            {
                double open = basePrice + (rand.NextDouble() - 0.48) * 8;
                double close = open + (rand.NextDouble() - 0.48) * 10;
                double high = Math.Max(open, close) + rand.NextDouble() * 5;
                double low = Math.Min(open, close) - rand.NextDouble() * 5;
                basePrice = close;
                CandleChart.CandleData.Add(new CandlePoint(now.AddDays(i), open, high, low, close, 15000));
            }

            // 4. Donut Chart
            var donutSeries = new ChartSeries("Inventory", Color.FromRgb(129, 140, 248));
            donutSeries.AddPoint("SMT Active (42%)", 420);
            donutSeries.AddPoint("Warehouse A (28%)", 280);
            donutSeries.AddPoint("QC Quarantine (12%)", 120);
            donutSeries.AddPoint("WIP Processing (10%)", 100);
            donutSeries.AddPoint("Safety Reserve (8%)", 80);
            DonutChart.Series.Add(donutSeries);

            // 5. Statistical & Relational Charts Suite
            SetupStatisticalCharts();
        }

        private void SetupStatisticalCharts()
        {
            if (DemoHistogramChart != null)
            {
                DemoHistogramChart.Title = "Component Tolerance Distribution (Sturges Bins)";
                DemoHistogramChart.XAxisTitle = "Dimension Offset (μm)";
                DemoHistogramChart.YAxisTitle = "Frequency Count";
                DemoHistogramChart.BinCount = 12;
                DemoHistogramChart.ShowNormalCurve = true;
                DemoHistogramChart.LoadSampleData();
            }

            if (DemoScatterChart != null)
            {
                DemoScatterChart.Title = "Torque vs. Tensile Yield Regression (OLS)";
                DemoScatterChart.XAxisTitle = "RPM (x100)";
                DemoScatterChart.YAxisTitle = "Yield Stress (MPa)";
                DemoScatterChart.ShowRegressionLine = true;
                DemoScatterChart.LoadSampleData();
            }

            if (DemoSunburstChart != null)
            {
                DemoSunburstChart.Title = "Global Corporate Capital & Supply Chain";
                DemoSunburstChart.InnerHoleRatio = 0.25;
                DemoSunburstChart.LoadSampleData();
            }

            if (DemoLollipopChart != null)
            {
                DemoLollipopChart.Title = "Regional Supply Chain Fulfillment Ranking";
                DemoLollipopChart.Orientation = ZeroUI.Core.Analytics.LollipopOrientation.Horizontal;
                DemoLollipopChart.ShowValueLabels = true;
                DemoLollipopChart.LoadSampleData();
            }
        }

        private void BtnReloadStatsDemo_Click(object sender, RoutedEventArgs e)
        {
            SetupStatisticalCharts();
            ZToastNotification.Info(this, "Regenerated sample datasets for Histogram, Scatter, Sunburst, and Lollipop charts.");
        }

    }
}
