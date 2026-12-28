using System;
using System.Collections.Generic;
using ZeroUI.Core.Data;
using ZeroUI.Core.FormatRules;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.DataGrid
{
    public partial class ZGrid
    {
        private readonly Dictionary<int, ColumnRuleStats> _ruleStatsCache = new Dictionary<int, ColumnRuleStats>();

        /// <summary>
        /// Alias for <see cref="ConditionalRules"/> — conditional format rules evaluated for visible cells.
        /// </summary>
        public List<ConditionalFormattingRule> FormatRules => ConditionalRules;

        /// <summary>
        /// Precomputes column summary statistics for TopN, BottomN, AboveAverage, and BelowAverage rules.
        /// Call after loading or modifying data if statistical format rules are configured.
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
                    if (!buf.Text.IsEmpty && double.TryParse(buf.Text.ToString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double v))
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
                double topThresh = values[values.Count - topN];
                double botThresh = values[botN - 1];
                _ruleStatsCache[col] = new ColumnRuleStats(min, max, avg, topThresh, botThresh, true);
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

        private void DrawFormatRuleIcon(int x, int y, int size, FormatIconSetStyle style, int iconIndex)
        {
            var palette = ZeroTheme.Palette;
            uint lowColor = ToBgr(palette.Danger);
            uint midColor = ToBgr(palette.Warning);
            uint highColor = ToBgr(palette.Success);
            uint starColor = ToBgr(palette.Warning);
            uint accentColor = ToBgr(palette.Primary);

            uint color = iconIndex <= 0 ? lowColor : (iconIndex == 1 ? midColor : highColor);
            if (style == FormatIconSetStyle.TrafficLights3)
            {
                // Octagonal pixel-crisp traffic indicator
                _dibSection.FillRectangle(x + 2, y, size - 4, size, color);
                _dibSection.FillRectangle(x, y + 2, size, size - 4, color);
                _dibSection.FillRectangle(x + 1, y + 1, size - 2, size - 2, color);
            }
            else if (style == FormatIconSetStyle.Arrows3)
            {
                int mid = size / 2;
                if (iconIndex >= 2)
                {
                    for (int row = 0; row < 5; row++)
                        _dibSection.FillRectangle(x + mid - row, y + 2 + row, row * 2 + 1, 1, highColor);
                    _dibSection.FillRectangle(x + mid - 1, y + 7, 3, Math.Max(2, size - 8), highColor);
                }
                else if (iconIndex <= 0)
                {
                    _dibSection.FillRectangle(x + mid - 1, y + 1, 3, Math.Max(2, size - 8), lowColor);
                    for (int row = 0; row < 5; row++)
                        _dibSection.FillRectangle(x + mid - (4 - row), y + size - 7 + row, (4 - row) * 2 + 1, 1, lowColor);
                }
                else
                {
                    _dibSection.FillRectangle(x + 1, y + mid - 1, size - 2, 3, midColor);
                }
            }
            else if (style == FormatIconSetStyle.Flags3)
            {
                _dibSection.FillRectangle(x + 2, y + 1, 2, size - 2, accentColor);
                _dibSection.FillRectangle(x + 4, y + 1, Math.Max(4, size - 5), Math.Max(4, size / 2), color);
            }
            else if (style == FormatIconSetStyle.RatingStars)
            {
                int filled = Math.Max(0, Math.Min(4, iconIndex));
                int sq = 3;
                for (int s = 0; s <= filled; s++)
                    _dibSection.FillRectangle(x + s * (sq + 1), y + (size - sq) / 2, sq, sq, starColor);
            }
        }
    }
}
