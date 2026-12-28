using System;
using System.Collections.Generic;
using System.Threading;
using Xunit;
using ZeroUI.Core.Data;
using ZeroUI.Core.Pivot;
using WfPivot = ZeroUI.WinForms.PivotGrid;
using WpfPivot = ZeroUI.Wpf.PivotGrid;

namespace ZeroUI.Desktop.Tests
{
    public class PivotGridWave8Tests
    {
        private sealed class OrderLine
        {
            public string Plant { get; set; } = string.Empty;
            public string Month { get; set; } = string.Empty;
            public double Output { get; set; }
        }

        [Fact]
        public void WinForms_And_Wpf_ZPivotGrid_DrillDown_FormatRules_Csv_Work()
        {
            var data = new List<OrderLine>
            {
                new OrderLine { Plant = "P1", Month = "Jan", Output = 120 },
                new OrderLine { Plant = "P2", Month = "Jan", Output = 80 }
            };

            Exception? error = null;
            var t = new Thread(() =>
            {
                try
                {
                    using var wf = new WfPivot.ZPivotGrid { EnableDrillDown = true };
                    wf.AddField("Plant", PivotArea.RowArea);
                    wf.AddField("Month", PivotArea.ColumnArea);
                    wf.AddField("Output", PivotArea.DataArea, "Output", PivotSummaryType.Sum);
                    wf.FormatRules.Add(new ConditionalFormattingRule(0, ConditionOperator.GreaterThan, 100, 0xFF00AA00));
                    wf.DataSource = data;
                    Assert.Single(wf.GetDrillDownRecords(0, 0));
                    Assert.Contains("P1", wf.ExportToCsv());

                    var wpf = new WpfPivot.ZPivotGrid { EnableDrillDown = true };
                    wpf.AddField("Plant", PivotArea.RowArea);
                    wpf.AddField("Month", PivotArea.ColumnArea);
                    wpf.AddField("Output", PivotArea.DataArea, "Output", PivotSummaryType.Sum);
                    wpf.FormatRules.Add(new ConditionalFormattingRule(0, ConditionOperator.GreaterThan, 100, 0xFF00AA00));
                    wpf.DataSource = data;
                    Assert.Single(wpf.GetDrillDownRecords(0, 0));
                    Assert.Contains("P2", wpf.ExportToCsv());
                }
                catch (Exception ex) { error = ex; }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();
            if (error != null) throw new Exception("PivotGrid Wave 8 test failed", error);
        }
    }
}
