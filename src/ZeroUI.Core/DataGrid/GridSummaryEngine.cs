using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using ZeroUI.Core.Common;
using ZeroUI.Core.Data;

namespace ZeroUI.Core.DataGrid
{
    /// <summary>
    /// Immutable specification for a column summary calculation.
    /// </summary>
    public readonly struct GridSummaryColumnSpec
    {
        public readonly int ColIndex;
        public readonly SummaryType Summary;
        public readonly string? Format;

        public GridSummaryColumnSpec(int colIndex, SummaryType summary, string? format = null)
        {
            ColIndex = colIndex;
            Summary = summary;
            Format = format;
        }
    }

    /// <summary>
    /// Platform-neutral column summary engine shared by WinForms and WPF <c>ZGrid</c>.
    /// Uses span-based invariant parsing and operates on immutable row-map snapshots for thread safety.
    /// </summary>
    public static class GridSummaryEngine
    {
        public static bool TryParseNumericSpan(ReadOnlySpan<char> text, out double value)
        {
            if (GridFilterEngine.TryParseInvariantSpan(text, out value)) return true;
            return text.IndexOf(',') >= 0 && GridFilterEngine.TryParseInvariantNumber(text, stripGroupSeparators: true, out value);
        }

        public static string FormatCount(int count, string? format = null)
        {
            return !string.IsNullOrEmpty(format)
                ? string.Format(CultureInfo.InvariantCulture, format!, count)
                : $"Count: {count:N0}";
        }

        public static string FormatValue(SummaryType summary, double value, string? format = null)
        {
            if (!string.IsNullOrEmpty(format))
            {
                return string.Format(CultureInfo.InvariantCulture, format!, value);
            }

            return summary switch
            {
                SummaryType.Sum => $"Σ {value:N0}",
                SummaryType.Average => $"μ {value:N1}",
                SummaryType.Min => $"Min {value:N0}",
                SummaryType.Max => $"Max {value:N0}",
                _ => value.ToString(CultureInfo.InvariantCulture)
            };
        }

        public static string ComputeSingleColumnSummary(
            IZeroVirtualSource source,
            int colIndex,
            SummaryType summary,
            string? format,
            int[]? rowSnapshot,
            int activeCount,
            int sourceRowCount)
        {
            if (source == null || activeCount <= 0) return "-";
            if (summary == SummaryType.Count) return FormatCount(activeCount, format);

            double sum = 0;
            double min = double.MaxValue;
            double max = double.MinValue;
            int validCount = 0;

            CellValueBuffer buf = new CellValueBuffer();
            for (int i = 0; i < activeCount; i++)
            {
                int mRow = rowSnapshot == null ? i : rowSnapshot[i];
                if ((uint)mRow >= (uint)sourceRowCount) continue;
                buf.Reset();
                source.GetCellValue(mRow, colIndex, ref buf);
                if (TryParseNumericSpan(buf.Text, out double val))
                {
                    sum += val;
                    if (val < min) min = val;
                    if (val > max) max = val;
                    validCount++;
                }
            }

            if (validCount == 0) return "-";

            double result = summary switch
            {
                SummaryType.Sum => sum,
                SummaryType.Average => sum / validCount,
                SummaryType.Min => min,
                SummaryType.Max => max,
                _ => 0
            };

            return FormatValue(summary, result, format);
        }

        public static Dictionary<int, string>? ComputeBatchSummaries(
            IZeroVirtualSource source,
            int[]? rowSnapshot,
            int activeCount,
            int sourceRowCount,
            IReadOnlyList<GridSummaryColumnSpec> columns,
            CancellationToken token)
        {
            if (source == null || columns == null) return null;

            var computed = new Dictionary<int, string>(columns.Count);
            CellValueBuffer buf = new CellValueBuffer();

            for (int c = 0; c < columns.Count; c++)
            {
                if (token.IsCancellationRequested) return null;

                var item = columns[c];
                if (item.Summary == SummaryType.Count)
                {
                    computed[item.ColIndex] = FormatCount(activeCount, item.Format);
                    continue;
                }

                double sum = 0;
                double min = double.MaxValue;
                double max = double.MinValue;
                int validCount = 0;

                for (int i = 0; i < activeCount; i++)
                {
                    if ((i & 0xFFFF) == 0 && token.IsCancellationRequested) return null;
                    int mRow = rowSnapshot == null ? i : rowSnapshot[i];
                    if ((uint)mRow >= (uint)sourceRowCount) continue;
                    buf.Reset();
                    source.GetCellValue(mRow, item.ColIndex, ref buf);
                    if (TryParseNumericSpan(buf.Text, out double val))
                    {
                        sum += val;
                        if (val < min) min = val;
                        if (val > max) max = val;
                        validCount++;
                    }
                }

                if (validCount > 0)
                {
                    double result = item.Summary switch
                    {
                        SummaryType.Sum => sum,
                        SummaryType.Average => sum / validCount,
                        SummaryType.Min => min,
                        SummaryType.Max => max,
                        _ => 0
                    };
                    computed[item.ColIndex] = FormatValue(item.Summary, result, item.Format);
                }
                else
                {
                    computed[item.ColIndex] = "-";
                }
            }

            return token.IsCancellationRequested ? null : computed;
        }
    }
}
