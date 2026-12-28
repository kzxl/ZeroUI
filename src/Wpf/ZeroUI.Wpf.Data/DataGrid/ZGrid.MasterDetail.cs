using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using ZeroUI.Core.Data;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Wpf.DataGrid
{
    public sealed class WpfMasterRowGetChildDataEventArgs : EventArgs
    {
        public int VisualRowIndex { get; }
        public int ModelRowIndex { get; }
        public IReadOnlyList<string>? Columns { get; set; }
        public IReadOnlyList<IReadOnlyList<string>>? Rows { get; set; }
        public string? Title { get; set; }

        public WpfMasterRowGetChildDataEventArgs(int visualRowIndex, int modelRowIndex)
        {
            VisualRowIndex = visualRowIndex;
            ModelRowIndex = modelRowIndex;
        }
    }

    public partial class ZGrid
    {
        private int _masterDetailColumnWidth = 28;
        private int _detailRowHeight = 140;

        public event EventHandler<WpfMasterRowGetChildDataEventArgs>? MasterRowGetChildData;

        /// <summary>
        /// Alias of <see cref="AllowMasterDetail"/> matching WinForms <c>ZGrid.EnableMasterDetail</c>.
        /// </summary>
        public bool EnableMasterDetail
        {
            get => AllowMasterDetail;
            set => AllowMasterDetail = value;
        }

        public int MasterDetailColumnWidth
        {
            get => _masterDetailColumnWidth;
            set
            {
                int clamped = Math.Max(16, value);
                if (_masterDetailColumnWidth != clamped)
                {
                    _masterDetailColumnWidth = clamped;
                    InvalidateVisual();
                }
            }
        }

        public int DetailRowHeight
        {
            get => _detailRowHeight;
            set
            {
                int clamped = Math.Max(40, value);
                if (_detailRowHeight != clamped)
                {
                    _detailRowHeight = clamped;
                    if (_expandedMasterRows.Count > 0) InvalidateVisual();
                }
            }
        }

        public void ExpandMasterRow(int modelRowIndex)
        {
            if (modelRowIndex < 0) return;
            if (_expandedMasterRows.Add(modelRowIndex))
            {
                MasterRowExpanded?.Invoke(this, modelRowIndex);
                InvalidateVisual();
            }
        }

        public void CollapseMasterRow(int modelRowIndex)
        {
            if (_expandedMasterRows.Remove(modelRowIndex))
            {
                MasterRowCollapsed?.Invoke(this, modelRowIndex);
                InvalidateVisual();
            }
        }

        public int CalculateTotalContentHeight()
        {
            if (_viewType != GridViewType.Table)
            {
                _cardLayout.UpdateLayout((int)Math.Max(1, ActualWidth - ScrollBarThickness), VisualRowCount);
                return _cardLayout.TotalHeight;
            }
            return (VisualRowCount * _rowHeight) + (_allowMasterDetail ? _expandedMasterRows.Count * _detailRowHeight : 0);
        }

        private void DrawMasterDetailGlyph(DrawingContext dc, double x, double y, double size, bool isExpanded)
        {
            Rect box = new Rect(x, y, size, size);
            dc.DrawRectangle(ZeroWpfTheme.BgCard, GetPooledPen(ZeroWpfTheme.PrimaryAccent, 1.0), box);
            double midY = y + size / 2.0;
            double midX = x + size / 2.0;
            Pen pen = GetPooledPen(ZeroWpfTheme.TextPrimary, 1.4);
            dc.DrawLine(pen, new Point(x + 3, midY), new Point(x + size - 3, midY));
            if (!isExpanded)
            {
                dc.DrawLine(pen, new Point(midX, y + 3), new Point(midX, y + size - 3));
            }
        }

        private double DrawExpandedDetailRegion(DrawingContext dc, int visualRow, int modelRow, double topY, double width, double dpi)
        {
            var args = new WpfMasterRowGetChildDataEventArgs(visualRow, modelRow);
            MasterRowGetChildData?.Invoke(this, args);

            double indent = GetLeadingGutterWidth() + 12.0;
            double detailW = Math.Max(40, width - indent - ScrollBarThickness - 8);
            Rect container = new Rect(indent, topY + 2, detailW, _detailRowHeight - 4);
            dc.DrawRectangle(ZeroWpfTheme.BgInput, ZeroWpfTheme.BorderPen, container);

            double headerY = container.Top;
            double headerH = 24.0;
            string title = !string.IsNullOrEmpty(args.Title) ? args.Title! : $"Detail (Row {modelRow})";
            if (args.Columns != null && args.Columns.Count > 0)
            {
                dc.DrawRectangle(ZeroWpfTheme.BgCard, null, new Rect(container.Left + 1, headerY + 1, Math.Max(0, container.Width - 2), headerH));
                dc.DrawLine(ZeroWpfTheme.GridLinePen, new Point(container.Left, headerY + headerH), new Point(container.Right, headerY + headerH));
                double colW = container.Width / args.Columns.Count;
                for (int c = 0; c < args.Columns.Count; c++)
                {
                    var ft = CreateFormattedText(args.Columns[c], ZeroWpfTheme.BoldTypeface, 11.0, ZeroWpfTheme.TextPrimary, dpi, Math.Max(0, colW - 8));
                    dc.DrawText(ft, new Point(container.Left + c * colW + 6, headerY + (headerH - ft.Height) / 2.0));
                }

                if (args.Rows != null && args.Rows.Count > 0)
                {
                    double rowH = 22.0;
                    double ry = headerY + headerH;
                    int maxRows = (int)Math.Max(0, (container.Bottom - ry) / rowH);
                    for (int r = 0; r < args.Rows.Count && r < maxRows; r++)
                    {
                        var cells = args.Rows[r];
                        for (int c = 0; c < cells.Count && c < args.Columns.Count; c++)
                        {
                            var ft = CreateFormattedText(cells[c] ?? string.Empty, ZeroWpfTheme.RegularTypeface, 11.0, ZeroWpfTheme.TextSecondary, dpi, Math.Max(0, colW - 8));
                            dc.DrawText(ft, new Point(container.Left + c * colW + 6, ry + (rowH - ft.Height) / 2.0));
                        }
                        dc.DrawLine(ZeroWpfTheme.GridLinePen, new Point(container.Left, ry + rowH), new Point(container.Right, ry + rowH));
                        ry += rowH;
                    }
                }
            }
            else
            {
                var ft = CreateFormattedText(title, ZeroWpfTheme.RegularTypeface, 11.5, ZeroWpfTheme.TextSecondary, dpi, Math.Max(0, container.Width - 16));
                dc.DrawText(ft, new Point(container.Left + 10, container.Top + 10));
            }

            return _detailRowHeight;
        }
    }
}
