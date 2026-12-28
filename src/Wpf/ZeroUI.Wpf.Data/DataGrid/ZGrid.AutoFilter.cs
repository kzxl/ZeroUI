using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Wpf.DataGrid
{
    public partial class ZGrid
    {
        private bool _showAutoFilterRow = false;
        private int _autoFilterRowHeight = 28;
        private TextBox? _autoFilterEditor;
        private int _editingAutoFilterCol = -1;
        private bool _isAutoFilterEditing = false;

        public bool ShowAutoFilterRow
        {
            get => _showAutoFilterRow;
            set
            {
                if (_showAutoFilterRow != value)
                {
                    _showAutoFilterRow = value;
                    if (!value) HideAutoFilterEditor();
                    InvalidateVisual();
                }
            }
        }

        public int AutoFilterRowHeight
        {
            get => _autoFilterRowHeight;
            set
            {
                int clamped = Math.Max(20, value);
                if (_autoFilterRowHeight != clamped)
                {
                    _autoFilterRowHeight = clamped;
                    if (_showAutoFilterRow) InvalidateVisual();
                }
            }
        }

        public bool IsAutoFilterEditing => _isAutoFilterEditing;

        private void EnsureAutoFilterEditor()
        {
            if (_autoFilterEditor != null) return;
            _autoFilterEditor = new TextBox
            {
                Visibility = Visibility.Collapsed,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(4, 2, 4, 2),
                FontSize = 11.5,
                VerticalContentAlignment = VerticalAlignment.Center
            };
            _autoFilterEditor.TextChanged += (s, e) =>
            {
                if (!_isAutoFilterEditing || _editingAutoFilterCol < 0 || _editingAutoFilterCol >= _columns.Count) return;
                SetColumnFilter(_editingAutoFilterCol, _autoFilterEditor.Text);
                RefreshFilterPanelSummary();
            };
            _autoFilterEditor.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter || e.Key == Key.Escape)
                {
                    HideAutoFilterEditor();
                    Focus();
                    e.Handled = true;
                }
            };
            _autoFilterEditor.LostFocus += (s, e) => HideAutoFilterEditor();
            _visualChildren.Add(_autoFilterEditor);
        }

        public Rect GetAutoFilterCellRectangle(int colIndex)
        {
            if (!_showAutoFilterRow || colIndex < 0 || colIndex >= _columns.Count) return Rect.Empty;
            int y = (ShowGroupPanel ? _groupPanelHeight : 0) + EffectiveHeaderHeight;
            double x = GetColumnHeaderScreenX(colIndex);
            return new Rect(x, y, _columns[colIndex].Width, _autoFilterRowHeight);
        }

        public void ActivateAutoFilterCell(int colIndex)
        {
            if (!_showAutoFilterRow || colIndex < 0 || colIndex >= _columns.Count) return;
            if (!_columns[colIndex].IsVisible || !_columns[colIndex].AllowFiltering) return;

            EnsureAutoFilterEditor();
            if (_autoFilterEditor == null) return;

            _editingAutoFilterCol = colIndex;
            _isAutoFilterEditing = true;
            _autoFilterEditor.Background = ZeroWpfTheme.BgInput;
            _autoFilterEditor.Foreground = ZeroWpfTheme.TextPrimary;
            _autoFilterEditor.BorderBrush = ZeroWpfTheme.PrimaryAccent;
            _autoFilterEditor.CaretBrush = ZeroWpfTheme.PrimaryAccent;

            string current = _columnTextFilters.TryGetValue(colIndex, out string? txt) ? txt : string.Empty;
            _autoFilterEditor.Text = current;
            _autoFilterEditor.Visibility = Visibility.Visible;
            var rect = GetAutoFilterCellRectangle(colIndex);
            _autoFilterEditor.Arrange(rect);
            _autoFilterEditor.Focus();
            _autoFilterEditor.SelectAll();
            InvalidateVisual();
        }

        public void HideAutoFilterEditor()
        {
            _isAutoFilterEditing = false;
            _editingAutoFilterCol = -1;
            if (_autoFilterEditor != null)
            {
                _autoFilterEditor.Visibility = Visibility.Collapsed;
            }
            InvalidateVisual();
        }

        private void RenderAutoFilterRow(DrawingContext dc, double width, int[] colWidths, int pinnedW, int gutterW, double dpi)
        {
            if (!_showAutoFilterRow) return;

            int y = (ShowGroupPanel ? _groupPanelHeight : 0) + EffectiveHeaderHeight;
            dc.DrawRectangle(ZeroWpfTheme.BgInput, null, new Rect(0, y, width, _autoFilterRowHeight));
            dc.DrawLine(ZeroWpfTheme.BorderPen, new Point(0, y + _autoFilterRowHeight - 0.5), new Point(width, y + _autoFilterRowHeight - 0.5));

            // Unpinned filter cells
            double unpinnedX = gutterW + pinnedW - _scrollX;
            for (int c = 0; c < _columns.Count; c++)
            {
                if (!_columns[c].IsVisible || _columns[c].IsPinned) continue;
                int colW = colWidths[c];
                if (colW <= 0) continue;
                if (unpinnedX + colW > gutterW + pinnedW && unpinnedX < width - ScrollBarThickness)
                {
                    DrawAutoFilterCell(dc, c, unpinnedX, y, colW, dpi);
                }
                unpinnedX += colW;
            }

            // Pinned filter cells
            double pinnedX = gutterW;
            for (int c = 0; c < _columns.Count; c++)
            {
                if (!_columns[c].IsVisible || !_columns[c].IsPinned) continue;
                int colW = colWidths[c];
                if (colW <= 0) continue;
                DrawAutoFilterCell(dc, c, pinnedX, y, colW, dpi);
                pinnedX += colW;
            }
        }

        private void DrawAutoFilterCell(DrawingContext dc, int colIndex, double x, double y, double colW, double dpi)
        {
            Rect cellRect = new Rect(x + 2, y + 3, Math.Max(0, colW - 4), Math.Max(0, _autoFilterRowHeight - 6));
            dc.DrawRectangle(ZeroWpfTheme.BgCard, ZeroWpfTheme.GridLinePen, cellRect);

            string filterText = _columnTextFilters.TryGetValue(colIndex, out string? txt) ? txt : string.Empty;
            bool hasFilter = !string.IsNullOrEmpty(filterText);
            string display = hasFilter ? filterText : "Filter...";
            Brush brush = hasFilter ? ZeroWpfTheme.TextPrimary : ZeroWpfTheme.TextMuted;
            var ft = CreateFormattedText(display, ZeroWpfTheme.RegularTypeface, 11.0, brush, dpi, Math.Max(0, cellRect.Width - 10));
            dc.DrawText(ft, new Point(cellRect.X + 5, cellRect.Y + (cellRect.Height - ft.Height) / 2.0));
        }
    }
}
