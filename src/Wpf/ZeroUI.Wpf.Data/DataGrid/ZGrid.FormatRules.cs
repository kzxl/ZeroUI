using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using ZeroUI.Core.Data;
using ZeroUI.Core.FormatRules;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Wpf.DataGrid
{
    public partial class ZGrid
    {
        private readonly Dictionary<int, ColumnRuleStats> _ruleStatsCache = new Dictionary<int, ColumnRuleStats>();

        /// <summary>
        /// Alias of <see cref="ConditionalRules"/> matching WinForms <c>ZGrid.FormatRules</c>.
        /// </summary>
        public ObservableCollection<ConditionalFormattingRule> FormatRules => _conditionalRules;

        /// <summary>
        /// Precomputes column summary statistics for TopN, BottomN, AboveAverage, and BelowAverage rules.
        /// </summary>
        public void RefreshFormatRuleStats()
        {
            _ruleStatsCache.Clear();
            if (_conditionalRules.Count == 0 || _dataSource == null || _dataSource.TotalRowCount <= 0)
                return;

            var neededCols = new HashSet<int>();
            var topCounts = new Dictionary<int, int>();
            var bottomCounts = new Dictionary<int, int>();
            for (int i = 0; i < _conditionalRules.Count; i++)
            {
                var r = _conditionalRules[i];
                if (r != null && r.ColumnIndex >= 0 && ConditionalFormattingRule.IsStatisticalOperator(r.Operator))
                {
                    neededCols.Add(r.ColumnIndex);
                    if (r.Operator == ConditionOperator.TopN)
                        topCounts[r.ColumnIndex] = Math.Max(1, r.TopBottomCount);
                    else if (r.Operator == ConditionOperator.BottomN)
                        bottomCounts[r.ColumnIndex] = Math.Max(1, r.TopBottomCount);
                }
            }

            if (neededCols.Count == 0)
                return;

            int rowCount = Math.Min(_dataSource.TotalRowCount, 50000);
            foreach (int col in neededCols)
            {
                var values = new List<double>();
                double sum = 0;
                double min = double.MaxValue;
                double max = double.MinValue;
                var buf = new CellValueBuffer();
                for (int r = 0; r < rowCount; r++)
                {
                    buf.Reset();
                    _dataSource.GetCellValue(r, col, ref buf);
                    if (!buf.Text.IsEmpty && double.TryParse(buf.Text.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double v))
                    {
                        values.Add(v);
                        sum += v;
                        if (v < min) min = v;
                        if (v > max) max = v;
                    }
                }

                if (values.Count == 0)
                    continue;

                values.Sort();
                double avg = sum / values.Count;
                int topN = topCounts.TryGetValue(col, out int tn) ? Math.Min(tn, values.Count) : 1;
                int botN = bottomCounts.TryGetValue(col, out int bn) ? Math.Min(bn, values.Count) : 1;
                _ruleStatsCache[col] = new ColumnRuleStats(min, max, avg, values[values.Count - topN], values[botN - 1], true);
            }
        }

        private void ApplyFormatRulesToBuffer(int columnIndex, ref CellValueBuffer buffer)
        {
            if (_conditionalRules.Count == 0)
                return;

            ColumnRuleStats stats = _ruleStatsCache.TryGetValue(columnIndex, out ColumnRuleStats cached)
                ? cached
                : ColumnRuleStats.Empty;

            if (!FormatRuleEngine.TryApply(_conditionalRules, columnIndex, buffer.Text, stats, out CellStyleToken token))
                return;

            if (token.HasBackground)
            {
                buffer.BackColor = token.BackColorBgr;
                buffer.HasCustomBackground = true;
            }
            if (token.HasTextColor)
                buffer.TextColor = token.TextColorBgr;
            if (token.IsBold)
                buffer.IsBold = true;
            if (token.DataBarPercent >= 0f)
            {
                buffer.DataBarPercent = token.DataBarPercent;
                buffer.DataBarColor = token.DataBarColorBgr;
            }
            if (token.HasIcon)
            {
                buffer.HasIcon = true;
                buffer.IconIndex = token.IconIndex;
                buffer.IconSetStyle = token.IconSetStyle;
            }
        }

        private static double DrawFormatRuleIcon(DrawingContext dc, double x, double y, double height, FormatIconSetStyle style, int iconIndex)
        {
            Brush lowBrush = ZeroWpfTheme.DangerAccent;
            Brush midBrush = ZeroWpfTheme.WarningAccent;
            Brush highBrush = ZeroWpfTheme.SuccessAccent;
            Brush colorBrush = iconIndex <= 0 ? lowBrush : (iconIndex == 1 ? midBrush : highBrush);
            double cy = y + height / 2.0;

            if (style == FormatIconSetStyle.TrafficLights3)
            {
                dc.DrawEllipse(colorBrush, null, new Point(x + 6, cy), 4.5, 4.5);
                return 16.0;
            }
            if (style == FormatIconSetStyle.Arrows3)
            {
                var geo = new StreamGeometry();
                using (var ctx = geo.Open())
                {
                    if (iconIndex >= 2)
                    {
                        ctx.BeginFigure(new Point(x + 6, cy - 4.5), true, true);
                        ctx.LineTo(new Point(x + 11, cy + 3.5), true, false);
                        ctx.LineTo(new Point(x + 1, cy + 3.5), true, false);
                    }
                    else if (iconIndex <= 0)
                    {
                        ctx.BeginFigure(new Point(x + 1, cy - 3.5), true, true);
                        ctx.LineTo(new Point(x + 11, cy - 3.5), true, false);
                        ctx.LineTo(new Point(x + 6, cy + 4.5), true, false);
                    }
                    else
                    {
                        ctx.BeginFigure(new Point(x + 1, cy - 2), true, true);
                        ctx.LineTo(new Point(x + 11, cy - 2), true, false);
                        ctx.LineTo(new Point(x + 11, cy + 2), true, false);
                        ctx.LineTo(new Point(x + 1, cy + 2), true, false);
                    }
                }
                geo.Freeze();
                dc.DrawGeometry(colorBrush, null, geo);
                return 16.0;
            }
            if (style == FormatIconSetStyle.Flags3)
            {
                dc.DrawRectangle(ZeroWpfTheme.PrimaryAccent, null, new Rect(x + 2, cy - 5, 1.5, 10));
                dc.DrawRectangle(colorBrush, null, new Rect(x + 3.5, cy - 5, 7, 5));
                return 16.0;
            }
            if (style == FormatIconSetStyle.RatingStars)
            {
                int filled = Math.Max(0, Math.Min(4, iconIndex));
                for (int s = 0; s < 5; s++)
                {
                    Brush b = s <= filled ? midBrush : ZeroWpfTheme.BorderSubtle;
                    dc.DrawEllipse(b, null, new Point(x + 3 + s * 6, cy), 2.2, 2.2);
                }
                return 34.0;
            }
            return 0.0;
        }
    }
}
