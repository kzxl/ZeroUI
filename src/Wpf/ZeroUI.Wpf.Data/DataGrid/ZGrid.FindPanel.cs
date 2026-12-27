using System;
using ZeroUI.Core.Data;

namespace ZeroUI.Wpf.DataGrid
{
    public partial class ZGrid
    {
        private bool _findPanelVisible;
        private string _findQuery = string.Empty;
        private int _findMatchVisualRow = -1;
        private int _findMatchColumn = -1;
        private int _findMatchCount;

        public bool IsFindPanelVisible => _findPanelVisible;

        public string FindQuery
        {
            get => _findQuery;
            set
            {
                string next = value ?? string.Empty;
                if (string.Equals(_findQuery, next, StringComparison.Ordinal)) return;
                _findQuery = next;
                _findMatchVisualRow = -1;
                _findMatchColumn = -1;
                _findMatchCount = CountFindMatches(_findQuery);
                RequestInvalidateVisual();
            }
        }

        public int FindMatchCount => _findMatchCount;
        public int CurrentFindMatchRow => _findMatchVisualRow;
        public int CurrentFindMatchColumn => _findMatchColumn;

        public void ShowFindPanel()
        {
            _findPanelVisible = true;
            _findMatchCount = CountFindMatches(_findQuery);
            RequestInvalidateVisual();
        }

        public void HideFindPanel()
        {
            _findPanelVisible = false;
            RequestInvalidateVisual();
        }

        public bool FindNext() => FindMatch(forward: true);

        public bool FindPrevious() => FindMatch(forward: false);

        private int CountFindMatches(string query)
        {
            if (string.IsNullOrEmpty(query) || _dataSource == null || _columns.Count == 0) return 0;
            int rows = VisualRowCount;
            int cols = _columns.Count;
            int count = 0;
            CellValueBuffer buf = new CellValueBuffer();

            for (int r = 0; r < rows; r++)
            {
                int modelRow = GetModelRowIndex(r);
                if (modelRow < 0) continue;
                for (int c = 0; c < cols; c++)
                {
                    if (!_columns[c].IsVisible) continue;
                    buf.Reset();
                    GetCellValueResolved(modelRow, c, ref buf);
                    if (buf.Text.ToString().IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        private bool FindMatch(bool forward)
        {
            if (string.IsNullOrEmpty(_findQuery) || _dataSource == null || _columns.Count == 0) return false;
            int rows = VisualRowCount;
            int cols = _columns.Count;
            if (rows <= 0 || cols <= 0) return false;

            int totalCells = rows * cols;
            int startLinear = _findMatchVisualRow >= 0 && _findMatchColumn >= 0
                ? (_findMatchVisualRow * cols + _findMatchColumn)
                : (forward ? -1 : 0);

            int step = forward ? 1 : -1;
            CellValueBuffer buf = new CellValueBuffer();

            for (int offset = 1; offset <= totalCells; offset++)
            {
                int linear = (startLinear + offset * step) % totalCells;
                if (linear < 0) linear += totalCells;

                int r = linear / cols;
                int c = linear % cols;
                if (!_columns[c].IsVisible) continue;

                int modelRow = GetModelRowIndex(r);
                if (modelRow < 0) continue;

                buf.Reset();
                GetCellValueResolved(modelRow, c, ref buf);
                if (buf.Text.ToString().IndexOf(_findQuery, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    _findMatchVisualRow = r;
                    _findMatchColumn = c;
                    _selectedVisualRow = r;
                    _selectedVisualRows.Clear();
                    _selectedVisualRows.Add(r);
                    _findMatchCount = CountFindMatches(_findQuery);
                    EnsureRowVisible(r);
                    SelectionChanged?.Invoke(this, EventArgs.Empty);
                    RequestInvalidateVisual();
                    return true;
                }
            }

            _findMatchCount = 0;
            return false;
        }
    }
}
