using System;
using System.Windows;
using System.Windows.Media;
using ZeroUI.Core.Data;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Wpf.DataGrid
{
    public partial class ZGrid
    {
        private GridViewType _viewType = GridViewType.Table;
        private readonly GridCardLayoutManager _cardLayout = new GridCardLayoutManager();

        public GridViewType ViewType
        {
            get => _viewType;
            set
            {
                if (_viewType != value)
                {
                    _viewType = value;
                    if (_viewType == GridViewType.TileView)
                    {
                        _cardLayout.CardWidth = Math.Min(_cardLayout.CardWidth, 180);
                        _cardLayout.CardHeight = Math.Min(_cardLayout.CardHeight, 96);
                    }
                    else if (_viewType == GridViewType.CardView)
                    {
                        if (_cardLayout.CardWidth < 200) _cardLayout.CardWidth = 240;
                        if (_cardLayout.CardHeight < 100) _cardLayout.CardHeight = 120;
                    }
                    _scrollY = 0;
                    InvalidateVisual();
                }
            }
        }

        /// <summary>Alias of <see cref="ViewType"/> for ergonomic parity.</summary>
        public GridViewType ViewMode
        {
            get => ViewType;
            set => ViewType = value;
        }

        public int CardWidth
        {
            get => _cardLayout.CardWidth;
            set
            {
                _cardLayout.CardWidth = Math.Max(80, value);
                InvalidateVisual();
            }
        }

        public int CardHeight
        {
            get => _cardLayout.CardHeight;
            set
            {
                _cardLayout.CardHeight = Math.Max(40, value);
                InvalidateVisual();
            }
        }

        public int CardSpacing
        {
            get => _cardLayout.SpacingX;
            set
            {
                int clamped = Math.Max(0, value);
                _cardLayout.SpacingX = clamped;
                _cardLayout.SpacingY = clamped;
                InvalidateVisual();
            }
        }

        private void RenderCardView(DrawingContext dc, double width, double height, int topOffset, int footerH, double dpi)
        {
            int totalRows = VisualRowCount;
            if (_dataSource == null || totalRows <= 0 || _columns.Count == 0)
            {
                var empty = CreateFormattedText("No records to display", ZeroWpfTheme.BoldTypeface, 14.0, ZeroWpfTheme.TextSecondary, dpi);
                dc.DrawText(empty, new Point((width - empty.Width) / 2.0, (topOffset + height - footerH - empty.Height) / 2.0));
                return;
            }

            int viewportW = (int)Math.Max(1, width - ScrollBarThickness);
            int viewportH = (int)Math.Max(1, height - topOffset - footerH);
            _cardLayout.UpdateLayout(viewportW, totalRows);
            _cardLayout.GetVisibleRange(_scrollY, viewportH, totalRows, out int startIdx, out int endIdx);

            bool isTile = _viewType == GridViewType.TileView;
            int maxFields = isTile ? 2 : Math.Min(4, _columns.Count);
            CellValueBuffer buf = new CellValueBuffer();

            dc.PushClip(new RectangleGeometry(new Rect(0, topOffset, viewportW, viewportH)));
            try
            {
                for (int r = startIdx; r <= endIdx && r < totalRows; r++)
                {
                    int modelRow = GetModelRowIndex(r);
                    if (modelRow < 0) continue;

                    _cardLayout.GetCardBounds(r, _scrollY, out int cx, out int cy, out int cw, out int ch);
                    Rect cardRect = new Rect(cx, topOffset + cy, cw, ch);
                    bool isSelected = IsVisualRowSelected(r);
                    bool isHovered = r == _hoveredVisualRow && !isSelected;

                    Brush bg = isSelected ? ZeroWpfTheme.SelectionBackground : (isHovered ? ZeroWpfTheme.BgHover : ZeroWpfTheme.BgCard);
                    Pen border = isSelected ? GetPooledPen(ZeroWpfTheme.PrimaryAccent, 1.5) : ZeroWpfTheme.BorderPen;
                    dc.DrawRoundedRectangle(bg, border, cardRect, 6, 6);

                    double fieldY = cardRect.Top + (isTile ? 8 : 10);
                    int shown = 0;
                    for (int c = 0; c < _columns.Count && shown < maxFields; c++)
                    {
                        if (!_columns[c].IsVisible) continue;
                        buf.Reset();
                        if (_columns[c].IsUnbound)
                            GetCellValueResolved(modelRow, c, ref buf);
                        else
                            _dataSource.GetCellValue(modelRow, c, ref buf);

                        string val = buf.Text.ToString();
                        if (shown == 0)
                        {
                            var titleFt = CreateFormattedText(val, ZeroWpfTheme.BoldTypeface, isTile ? 12.0 : 12.5,
                                isSelected ? ZeroWpfTheme.SelectionForeground : ZeroWpfTheme.TextPrimary, dpi, Math.Max(0, cw - 16));
                            dc.DrawText(titleFt, new Point(cardRect.Left + 8, fieldY));
                            fieldY += titleFt.Height + 6;
                        }
                        else
                        {
                            string line = isTile ? val : $"{_columns[c].HeaderText}: {val}";
                            var fieldFt = CreateFormattedText(line, ZeroWpfTheme.RegularTypeface, 11.0,
                                isSelected ? ZeroWpfTheme.SelectionForeground : ZeroWpfTheme.TextSecondary, dpi, Math.Max(0, cw - 16));
                            dc.DrawText(fieldFt, new Point(cardRect.Left + 8, fieldY));
                            fieldY += fieldFt.Height + 4;
                        }
                        shown++;
                    }
                }
            }
            finally
            {
                dc.Pop();
            }
        }

        private int HitTestCardView(Point pt, int topOffset)
        {
            if (_viewType == GridViewType.Table) return -1;
            int viewportW = (int)Math.Max(1, ActualWidth - ScrollBarThickness);
            _cardLayout.UpdateLayout(viewportW, VisualRowCount);
            return _cardLayout.HitTest((int)pt.X, (int)(pt.Y - topOffset), _scrollY, VisualRowCount);
        }
    }
}
