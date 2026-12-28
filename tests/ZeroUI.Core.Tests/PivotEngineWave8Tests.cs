using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using ZeroUI.Core.Pivot;

namespace ZeroUI.Core.Tests
{
    public class PivotEngineWave8Tests
    {
        private sealed class SaleRow
        {
            public string Region { get; set; } = string.Empty;
            public string Quarter { get; set; } = string.Empty;
            public double Amount { get; set; }
        }

        private static List<SaleRow> SampleData() => new List<SaleRow>
        {
            new SaleRow { Region = "North", Quarter = "Q1", Amount = 100 },
            new SaleRow { Region = "North", Quarter = "Q2", Amount = 150 },
            new SaleRow { Region = "South", Quarter = "Q1", Amount = 50 },
            new SaleRow { Region = "East", Quarter = "Q1", Amount = 200 },
            new SaleRow { Region = "West", Quarter = "Q2", Amount = 20 }
        };

        [Fact]
        public void TopN_WithOthers_RanksDescendingAndGroupsRemainder()
        {
            var engine = new PivotEngine { DataSource = SampleData(), EnableDrillDown = true };
            var rowField = engine.AddField("Region", PivotArea.RowArea);
            rowField.TopValueCount = 2;
            rowField.TopValueShowOthers = true;
            engine.AddField("Quarter", PivotArea.ColumnArea);
            engine.AddField("Amount", PivotArea.DataArea, "Amount", PivotSummaryType.Sum);

            var model = engine.Calculate();
            Assert.Equal(3, model.RowCount);
            Assert.Equal("North", model.RowKeys[0].ToString());
            Assert.Equal("East", model.RowKeys[1].ToString());
            Assert.Equal("Others", model.RowKeys[2].ToString());

            var dd = model.GetDrillDownRecords(0, 0);
            Assert.Single(dd);
            Assert.Contains("North", model.ExportToCsv());
        }

        [Fact]
        public void RunningTotal_PercentOfTotals_AndCustomSummary_CalculateCorrectly()
        {
            var engine = new PivotEngine { DataSource = SampleData() };
            engine.AddField("Region", PivotArea.RowArea);
            engine.AddField("Quarter", PivotArea.ColumnArea);
            var running = engine.AddField("Amount", PivotArea.DataArea, "Running", PivotSummaryType.RunningTotal);
            var pctRow = engine.AddField("Amount", PivotArea.DataArea, "PctRow", PivotSummaryType.PercentOfRowTotal);
            var custom = engine.AddField("Amount", PivotArea.DataArea, "Custom", PivotSummaryType.Custom);
            custom.CustomSummaryEvaluator = vals => vals.Count * 10;

            var model = engine.Calculate();
            // North row index (East=0, North=1, South=2, West=3)
            Assert.Equal(100.0, (double)model.GetCellValue(1, 0, 0)!, 3);
            Assert.Equal(250.0, (double)model.GetCellValue(1, 1, 0)!, 3);
            Assert.Equal(40.0, (double)model.GetCellValue(1, 0, 1)!, 3);
            Assert.Equal(10, model.GetCellValue(1, 0, 2));
            Assert.NotNull(running);
            Assert.NotNull(pctRow);
        }
    }
}
