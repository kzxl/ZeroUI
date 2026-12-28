using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using ZeroUI.Core.Data;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Wpf.TreeList
{
    public enum WpfTreeListSummaryType
    {
        None,
        Sum,
        Count,
        Average,
        Min,
        Max
    }

    public partial class ZTreeList
    {
        private bool _showFooter;
        private int _footerHeight = 28;
        private readonly Dictionary<int, (WpfTreeListSummaryType Type, string? Format)> _columnSummaries =
            new Dictionary<int, (WpfTreeListSummaryType, string?)>();
        private readonly Dictionary<int, string> _summaryTexts = new Dictionary<int, string>();

        public bool ShowFooter
        {
            get => _showFooter;
            set
            {
                if (_showFooter != value)
                {
                    _showFooter = value;
                    if (value) RecalculateSummaries();
                    InvalidateVisual();
                }
            }
        }

        public int FooterHeight
        {
            get => _footerHeight;
            set { _footerHeight = Math.Max(20, value); InvalidateVisual(); }
        }

        public void SetColumnSummary(int columnIndex, WpfTreeListSummaryType type, string? format = null)
        {
            if (columnIndex < 0) return;
            if (type == WpfTreeListSummaryType.None)
                _columnSummaries.Remove(columnIndex);
            else
                _columnSummaries[columnIndex] = (type, format);
            RecalculateSummaries();
            InvalidateVisual();
        }

        public string GetColumnSummaryText(int columnIndex) =>
            _summaryTexts.TryGetValue(columnIndex, out string? txt) ? txt : string.Empty;

        public void RecalculateSummaries()
        {
            _summaryTexts.Clear();
            var allNodes = new List<TreeNode>();
            foreach (var r in _model.Roots) CollectAllNodes(r, allNodes);

            foreach (var kvp in _columnSummaries)
            {
                int col = kvp.Key;
                var type = kvp.Value.Type;
                string? fmt = kvp.Value.Format;

                if (type == WpfTreeListSummaryType.Count)
                {
                    _summaryTexts[col] = $"Count: {allNodes.Count}";
                    continue;
                }

                double sum = 0, min = double.MaxValue, max = double.MinValue;
                int count = 0;
                foreach (var n in allNodes)
                {
                    if (double.TryParse(n.GetValue(col), NumberStyles.Float, CultureInfo.InvariantCulture, out double v))
                    {
                        sum += v;
                        if (v < min) min = v;
                        if (v > max) max = v;
                        count++;
                    }
                }

                if (count == 0)
                {
                    _summaryTexts[col] = string.Empty;
                    continue;
                }

                double val = type switch
                {
                    WpfTreeListSummaryType.Sum => sum,
                    WpfTreeListSummaryType.Average => sum / count,
                    WpfTreeListSummaryType.Min => min,
                    WpfTreeListSummaryType.Max => max,
                    _ => 0
                };
                string formatted = string.IsNullOrEmpty(fmt) ? val.ToString("N2", CultureInfo.InvariantCulture) : val.ToString(fmt, CultureInfo.InvariantCulture);
                _summaryTexts[col] = $"{type}: {formatted}";
            }
        }

        public void RecalculateRollups(int columnIndex)
        {
            foreach (var root in _model.Roots)
            {
                RollupNode(root, columnIndex);
            }
            RecalculateSummaries();
            InvalidateVisual();
        }

        private static double RollupNode(TreeNode node, int columnIndex)
        {
            if (!node.HasChildren)
            {
                return double.TryParse(node.GetValue(columnIndex), NumberStyles.Float, CultureInfo.InvariantCulture, out double leafVal) ? leafVal : 0;
            }
            double sum = 0;
            foreach (var child in node.Children)
            {
                sum += RollupNode(child, columnIndex);
            }
            node.SetValue(columnIndex, sum.ToString("0.##", CultureInfo.InvariantCulture));
            return sum;
        }

        private static void CollectAllNodes(TreeNode node, List<TreeNode> output)
        {
            output.Add(node);
            foreach (var child in node.Children) CollectAllNodes(child, output);
        }

        private void RenderFooter(DrawingContext dc, double width, double height, DpiScale dpi)
        {
            if (!_showFooter) return;
            double fy = height - _footerHeight;
            dc.DrawRectangle(ZeroWpfTheme.BgInput, null, new Rect(0, fy, width, _footerHeight));
            dc.DrawLine(ZeroWpfTheme.BorderPen, new Point(0, fy + 0.5), new Point(width, fy + 0.5));

            double curX = -_scrollX;
            for (int c = 0; c < _columns.Count; c++)
            {
                if (!_columns[c].IsVisible) continue;
                int colW = _columns[c].Width;
                if (_summaryTexts.TryGetValue(c, out string? txt) && !string.IsNullOrEmpty(txt))
                {
                    var ft = CreateFormattedText(txt, ZeroWpfTheme.BoldTypeface, 11.5, ZeroWpfTheme.TextPrimary, dpi);
                    dc.DrawText(ft, new Point(curX + 8, fy + (_footerHeight - ft.Height) / 2.0));
                }
                curX += colW;
            }
        }
    }
}
