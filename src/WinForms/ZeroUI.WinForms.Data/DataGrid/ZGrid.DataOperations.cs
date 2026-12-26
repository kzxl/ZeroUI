using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using ZeroData.Core;
using ZeroUI.Core.Common;
using ZeroUI.Core.Data;
using ZeroUI.Core.DataGrid;
using ZeroUI.Core.Input;
using ZeroUI.Core.Layout;
using ZeroUI.Core.Rendering;
using ZeroUI.Core.Virtualization;
using ZeroUI.WinForms.DataGrid.Repositories;
using ZeroUI.WinForms.Editors;
using ZeroUI.WinForms.Icons;
using ZeroUI.WinForms.Native;
using ZeroUI.WinForms.Overlays;
using ZeroUI.WinForms.Rendering;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.DataGrid
{
    public partial class ZGrid
    {

        private void SetVirtualSourceInternal(IZeroVirtualSource? value)
        {
            if (!ReferenceEquals(_dataSource, value))
                UnwireAsyncVirtualSource();

            _dataSource = value;
            if (_dataSource != null)
            {
                _rowIndexMap.ResetIdentity(_dataSource.TotalRowCount);
                if (_groupColumnIndices.Length > 0)
                {
                    GroupBy(_groupColumnIndices);
                }
                else
                {
                    _groupedMap.ResetIdentity(_dataSource.TotalRowCount);
                }
            }
            else
            {
                _rowIndexMap.ResetIdentity(0);
                _groupedMap.ResetIdentity(0);
            }
            if (_enableMasterDetail)
            {
                _expandedMasterRows.Clear();
                MarkExpandedRowsChanged();
                ClearDetailControls();
            }
            _scrollY = 0;
            _selectedVisualRow = -1;
            ClearRowSelection();
            InvalidateSummaries();
            UpdateScrollBars();
            UpdateDetailControlsLayout();
            DeferOrInvalidateAll();
            DataSourceChanged?.Invoke(this, EventArgs.Empty);
        }

        [Browsable(false)]
        public int VisualRowCount => _groupedMap.HasGrouping ? _groupedMap.ActiveCount : _rowIndexMap.ActiveCount;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetModelRowIndex(int visualRowIndex)
        {
            if (_groupedMap.HasGrouping)
            {
                if (visualRowIndex >= 0 && visualRowIndex < _groupedMap.ActiveCount)
                {
                    var entry = _groupedMap[visualRowIndex];
                    return entry.IsData ? entry.ModelRowIndex : -1;
                }
                return -1;
            }
            if (visualRowIndex >= 0 && visualRowIndex < _rowIndexMap.ActiveCount)
            {
                return _rowIndexMap[visualRowIndex];
            }
            return -1;
        }

        [Browsable(false)]
        public bool HasGrouping => _groupedMap.HasGrouping;

        [Browsable(false)]
        public IReadOnlyList<GroupRowInfo> RootGroups => _groupedMap.RootGroups;

        [Browsable(false)]
        public GroupedRowIndexMap GroupedMap => _groupedMap;

        public void GroupBy(params int[] columnIndices)
        {
            if (_dataSource == null || columnIndices == null || columnIndices.Length == 0)
            {
                ClearGrouping();
                return;
            }

            _groupColumnIndices = (int[])columnIndices.Clone();
            int totalRows = _dataSource.TotalRowCount;

            _groupedMap.BuildGroups(totalRows, columnIndices, (modelRow, colIdx) =>
            {
                CellValueBuffer buf = new CellValueBuffer();
                GetCellValueResolved(modelRow, colIdx, ref buf);
                return buf.Text.ToString();
            });

            if (_groupSummaries.Count > 0)
            {
                RecalculateGroupSummaries();
            }

            _scrollY = 0;
            _selectedVisualRow = -1;
            _selectedVisualRows.Clear();
            UpdateScrollBars();
            Invalidate();
        }

        public void RecalculateGroupSummaries()
        {
            if (_dataSource == null || !_groupedMap.HasGrouping) return;

            if (_groupSummaries.Count == 0)
            {
                _groupedMap.CalculateSummaries(_groupSummaries, (r, c) => 0);
            }
            else
            {
                _groupedMap.CalculateSummaries(_groupSummaries, (modelRow, colIdx) =>
                {
                    CellValueBuffer buf = new CellValueBuffer();
                    GetCellValueResolved(modelRow, colIdx, ref buf);
                    var s = buf.Text.ToString();
                    if (double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out double val)) return val;
                    if (double.TryParse(s, NumberStyles.Any, CultureInfo.CurrentCulture, out double val2)) return val2;
                    return 0;
                });
            }
            Invalidate();
        }

        private bool _showGroupPanel = false;
        private int _groupPanelHeight = 34;
        private readonly List<GroupSummaryItem> _groupSummaries = new List<GroupSummaryItem>();
        private readonly List<ConditionalFormattingRule> _conditionalRules = new List<ConditionalFormattingRule>();

        public bool ShowGroupPanel
        {
            get => _showGroupPanel;
            set
            {
                if (_showGroupPanel != value)
                {
                    _showGroupPanel = value;
                    Invalidate();
                }
            }
        }

        public int GroupPanelHeight
        {
            get => _groupPanelHeight;
            set
            {
                if (_groupPanelHeight != value)
                {
                    _groupPanelHeight = value;
                    Invalidate();
                }
            }
        }

        public int TotalTopOffset => (_showGroupPanel ? _groupPanelHeight : 0) + EffectiveHeaderHeight + (_showAutoFilterRow ? _autoFilterRowHeight : 0);
        public List<GroupSummaryItem> GroupSummaries => _groupSummaries;
        public List<ConditionalFormattingRule> ConditionalRules => _conditionalRules;

        public void ClearGrouping()
        {
            _groupColumnIndices = Array.Empty<int>();
            if (_dataSource != null)
            {
                _groupedMap.ResetIdentity(_dataSource.TotalRowCount);
                _rowIndexMap.ResetIdentity(_dataSource.TotalRowCount);
            }
            else
            {
                _groupedMap.ResetIdentity(0);
                _rowIndexMap.ResetIdentity(0);
            }
            _scrollY = 0;
            _selectedVisualRow = -1;
            ClearRowSelection();
            InvalidateSummaries();
            UpdateScrollBars();
            Invalidate();
        }

        public void ExpandAllGroups()
        {
            if (_groupedMap.HasGrouping)
            {
                _groupedMap.ExpandAll();
                UpdateScrollBars();
                Invalidate();
            }
        }

        public void CollapseAllGroups()
        {
            if (_groupedMap.HasGrouping)
            {
                _groupedMap.CollapseAll();
                UpdateScrollBars();
                Invalidate();
            }
        }

        public bool ToggleGroup(int visualRowIndex)
        {
            if (_groupedMap.HasGrouping && _groupedMap.ToggleGroup(visualRowIndex))
            {
                UpdateScrollBars();
                Invalidate();
                return true;
            }
            return false;
        }

        [Browsable(false)]
        public List<GridBand> Bands => _bands;

        [Browsable(false)]
        public int EffectiveHeaderHeight
        {
            get
            {
                if (_bands.Count == 0) return _headerHeight;
                int maxDepth = 0;
                for (int i = 0; i < _bands.Count; i++)
                {
                    int d = _bands[i].GetMaxDepth();
                    if (d > maxDepth) maxDepth = d;
                }
                return (maxDepth + 1) * _headerHeight;
            }
        }

        private int GetMaxBandDepth()
        {
            int maxDepth = 0;
            for (int i = 0; i < _bands.Count; i++)
            {
                int d = _bands[i].GetMaxDepth();
                if (d > maxDepth) maxDepth = d;
            }
            return maxDepth;
        }

        [Category("Appearance")]
        [DefaultValue(28)]
        [Description("Header height in pixels.")]
        public int HeaderHeight
        {
            get => _headerHeight;
            set
            {
                _baseHeaderHeight = (int)Math.Round(value / _currentDpiScale);
                _headerHeight = Math.Max(20, value);
                Invalidate();
            }
        }

        private GridDensity _density = GridDensity.Middle;

        [Category("Appearance")]
        [DefaultValue(GridDensity.Middle)]
        public GridDensity Density
        {
            get => _density;
            set
            {
                _density = value;
                _baseRowHeight = (int)value;
                _rowHeight = Math.Max(16, (int)Math.Round(_baseRowHeight * _currentDpiScale));
                UpdateScrollBars();
                Invalidate();
            }
        }

        [Category("Appearance")]
        [DefaultValue(26)]
        [Description("Row height in pixels.")]
        public int RowHeight
        {
            get => _rowHeight;
            set
            {
                _baseRowHeight = (int)Math.Round(value / _currentDpiScale);
                _rowHeight = Math.Max(16, value);
                UpdateScrollBars();
                Invalidate();
            }
        }

public int ScrollY
        {
            get => _scrollY;
            set
            {
                int topOffset = EffectiveHeaderHeight + (_showAutoFilterRow ? _autoFilterRowHeight : 0);
                int footerH = ShowFooter ? _footerHeight : 0;
                int totalH = ((_dataSource?.TotalRowCount ?? 0) * GetRecordHeight()) + (_enableMasterDetail ? _expandedMasterRows.Count * _detailRowHeight : 0);
                int maxScroll = Math.Max(0, totalH - (ClientSize.Height - topOffset - footerH));
                int clamped = Math.Max(0, Math.Min(maxScroll, value));
                if (_scrollY != clamped)
                {
                    _scrollY = clamped;
                    UpdateScrollBars();
                    if (_isEditing) UpdateInPlaceEditorBounds();
                    Invalidate();
                }
            }
        }

        public void ScrollToRow(int visualRowIndex)
        {
            if (visualRowIndex < 0) visualRowIndex = 0;
            ScrollY = GetRowY(visualRowIndex);
        }

        public int SelectedVisualRow
        {
            get => _selectedVisualRow;
            set
            {
                if (_selectedVisualRow != value)
                {
                    _selectedVisualRow = value;
                    _isAllSelected = false;
                    _deselectedVisualRows.Clear();
                    _selectedVisualRows.Clear();
                    if (value >= 0) _selectedVisualRows.Add(value);
                    Invalidate();
                    SelectionChanged?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        [Category("Behavior")]
        [DefaultValue(ZeroGridSelectionMode.SingleRow)]
        public ZeroGridSelectionMode SelectionMode
        {
            get => _selectionMode;
            set
            {
                if (_selectionMode != value)
                {
                    _selectionMode = value;
                    _selectedBlock = CellRange.Empty;
                    Invalidate();
                }
            }
        }

        [Browsable(false)]
        public CellRange SelectedBlock => _selectedBlock;

        [Browsable(false)]
        public IReadOnlyCollection<int> SelectedVisualRows
        {
            get
            {
                if (!_isAllSelected) return _selectedVisualRows;
                if (_deselectedVisualRows.Count == 0 && VisualRowCount > 50_000)
                {
                    return _selectedVisualRows;
                }
                var set = new HashSet<int>();
                int total = VisualRowCount;
                for (int i = 0; i < total; i++)
                {
                    if (!_deselectedVisualRows.Contains(i)) set.Add(i);
                }
                return set;
            }
        }

        [Category("Behavior")]
        [DefaultValue(false)]
        [Description("Enables a dedicated pinned checkbox column for fast multi-row selection.")]
        public bool ShowCheckBoxSelectorColumn
        {
            get => _showCheckBoxSelectorColumn;
            set
            {
                if (_showCheckBoxSelectorColumn != value)
                {
                    _showCheckBoxSelectorColumn = value;
                    UpdateScrollBars();
                    Invalidate();
                }
            }
        }

        [Category("Behavior")]
        [DefaultValue(true)]
        [Description("Allows users to reorder columns by dragging column headers.")]
        public bool AllowColumnReordering
        {
            get => _allowColumnReordering;
            set => _allowColumnReordering = value;
        }

        [Category("Behavior")]
        [DefaultValue(false)]
        [Description("Shows an interactive filter row beneath column headers for rapid multi-column filtering.")]
        public bool ShowAutoFilterRow
        {
            get => _showAutoFilterRow;
            set
            {
                if (_showAutoFilterRow != value)
                {
                    _showAutoFilterRow = value;
                    if (!value && _autoFilterEditor != null)
                    {
                        _autoFilterEditor.Visible = false;
                        _editingAutoFilterCol = -1;
                    }
                    UpdateScrollBars();
                    Invalidate();
                }
            }
        }

        [Category("Appearance")]
        [DefaultValue(true)]
        [Description("Enables alternating background colors on odd rows.")]
        public bool ShowAlternatingRowColors
        {
            get => _showAlternatingRowColors;
            set
            {
                if (_showAlternatingRowColors != value)
                {
                    _showAlternatingRowColors = value;
                    Invalidate();
                }
            }
        }

        [Category("Appearance")]
        [DefaultValue(true)]
        [Description("Shows horizontal and vertical grid lines between cells.")]
        public bool ShowGridLines
        {
            get => _showGridLines;
            set
            {
                if (_showGridLines != value)
                {
                    _showGridLines = value;
                    Invalidate();
                }
            }
        }

        [Category("Behavior")]
        [DefaultValue(true)]
        [Description("Allows in-place editing of grid cells.")]
        public bool AllowCellEditing
        {
            get => _allowCellEditing;
            set
            {
                if (_allowCellEditing != value)
                {
                    _allowCellEditing = value;
                    if (!value && _isEditing)
                    {
                        CommitEdit();
                    }
                }
            }
        }

        [Category("Behavior")]
        [DefaultValue(true)]
        [Description("Highlights text matching the find search filter.")]
        public bool FindHighlightMatches
        {
            get => _findHighlightMatches;
            set
            {
                if (_findHighlightMatches != value)
                {
                    _findHighlightMatches = value;
                    Invalidate();
                }
            }
        }

        [Category("Appearance")]
        [DefaultValue(26)]
        public int AutoFilterRowHeight
        {
            get => _autoFilterRowHeight;
            set
            {
                _autoFilterRowHeight = Math.Max(20, value);
                UpdateScrollBars();
                Invalidate();
            }
        }

        [Browsable(false)]
        public IReadOnlyDictionary<int, string> ColumnFilters => _columnFilters;

        public void SetColumnFilter(int columnIndex, string? filterText)
        {
            if (columnIndex < 0 || columnIndex >= _columns.Count) return;
            if (string.IsNullOrWhiteSpace(filterText))
            {
                _columnFilters.Remove(columnIndex);
            }
            else
            {
                _columnFilters[columnIndex] = filterText!.Trim();
            }
            ApplyColumnFilters();
        }

        public void ClearColumnFilter(int columnIndex)
        {
            if (_columnFilters.Remove(columnIndex))
            {
                ApplyColumnFilters();
            }
        }

        public void ClearAllColumnFilters()
        {
            if (_columnFilters.Count > 0)
            {
                _columnFilters.Clear();
                ApplyColumnFilters();
            }
        }

        public void ApplyColumnFilters()
        {
            if (_dataSource == null) return;

            int total = _dataSource.TotalRowCount;
            var active = new List<KeyValuePair<int, ParsedGridFilter>>();
            foreach (var kvp in _columnFilters)
            {
                if (!string.IsNullOrWhiteSpace(kvp.Value))
                {
                    // Criteria are parsed once per filter pass instead of once per cell.
                    active.Add(new KeyValuePair<int, ParsedGridFilter>(kvp.Key, ParsedGridFilter.Parse(kvp.Value)));
                }
            }

            if (active.Count == 0)
            {
                _rowIndexMap.ResetIdentity(total);
            }
            else
            {
                _rowIndexMap.EnsureCapacity(total);
                int count = 0;
                CellValueBuffer buf = new CellValueBuffer();
                for (int mRow = 0; mRow < total; mRow++)
                {
                    bool match = true;
                    for (int i = 0; i < active.Count; i++)
                    {
                        int c = active[i].Key;
                        buf.Reset();
                        GetCellValueResolved(mRow, c, ref buf);
                        if (!GridFilterEngine.Matches(buf.Text, active[i].Value))
                        {
                            match = false;
                            break;
                        }
                    }

                    if (match)
                    {
                        _rowIndexMap[count++] = mRow;
                    }
                }
                _rowIndexMap.ActiveCount = count;
            }

            if (_selectedVisualRow >= _rowIndexMap.ActiveCount)
            {
                _selectedVisualRow = _rowIndexMap.ActiveCount - 1;
            }
            ClearRowSelection();
            InvalidateSummaries();

            UpdateScrollBars();
            Invalidate();
            NotifyFilterPanelChanged();
        }

        private static bool MatchesFilter(ReadOnlySpan<char> cellText, in ParsedGridFilter filter)
            => GridFilterEngine.Matches(cellText, filter);



        public string SaveLayoutToJson() => GridLayoutSerializer.SerializeToJson(_columns);

        public void RestoreLayoutFromJson(string json)
        {
            if (GridLayoutSerializer.ApplyFromJson(json, _columns))
            {
                UpdateScrollBars();
                Invalidate();
            }
        }

        public void SaveLayoutToJson(Stream stream)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));
            string json = SaveLayoutToJson();
            byte[] bytes = System.Text.Encoding.UTF8.GetBytes(json);
            stream.Write(bytes, 0, bytes.Length);
        }

        public void SaveLayoutToJson(string filePath)
        {
            using (var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write))
            {
                SaveLayoutToJson(fs);
            }
        }

        public void RestoreLayoutFromJson(Stream stream)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));
            using (var reader = new StreamReader(stream, System.Text.Encoding.UTF8, true, 1024, leaveOpen: true))
            {
                string json = reader.ReadToEnd();
                RestoreLayoutFromJson(json);
            }
        }

        public void SaveLayoutToXml(Stream stream) => GridLayoutSerializer.SerializeToXml(stream, _columns);

        public void SaveLayoutToXml(string filePath)
        {
            using (var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write))
            {
                SaveLayoutToXml(fs);
            }
        }

        public void RestoreLayoutFromXml(Stream stream)
        {
            if (GridLayoutSerializer.ApplyFromXml(stream, _columns))
            {
                UpdateScrollBars();
                Invalidate();
            }
        }

        public void RestoreLayoutFromXml(string filePath)
        {
            if (!File.Exists(filePath)) return;
            using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read))
            {
                RestoreLayoutFromXml(fs);
            }
        }

        public void SetDataSource<T>(IList<T> items, bool autoGenerateColumns = true)
        {
            if (items == null)
            {
                DataSource = null;
                return;
            }

            if (autoGenerateColumns && _columns.Count == 0)
            {
                var src = new ListSource<T>(items);
                _columns.AddRange(src.GenerateColumns());
                DataSource = src;
            }
            else
            {
                DataSource = new ListSource<T>(items, _columns);
            }
        }

        public void SetDataSource(DataTable? table, bool autoGenerateColumns = true)
        {
            if (table == null)
            {
                DataSource = null;
                return;
            }

            if (autoGenerateColumns && _columns.Count == 0)
            {
                var src = new DataTableSource(table);
                _columns.AddRange(src.GenerateColumns());
                DataSource = src;
            }
            else
            {
                DataSource = new DataTableSource(table, _columns);
            }
        }

        public void SetDataSource(DataView? view, bool autoGenerateColumns = true)
        {
            if (view == null)
            {
                DataSource = null;
                return;
            }

            if (autoGenerateColumns && _columns.Count == 0)
            {
                var src = new DataTableSource(view);
                _columns.AddRange(src.GenerateColumns());
                DataSource = src;
            }
            else
            {
                DataSource = new DataTableSource(view, _columns);
            }
        }

        public void SetDataSource(DataFrame? dataFrame, bool autoGenerateColumns = true)
        {
            if (dataFrame == null)
            {
                DataSource = null;
                return;
            }

            if (autoGenerateColumns && _columns.Count == 0)
            {
                var src = new DataFrameSource(dataFrame);
                _columns.AddRange(src.GenerateColumns());
                DataSource = src;
            }
            else
            {
                DataSource = new DataFrameSource(dataFrame, _columns);
            }
        }

        /// <summary>
        /// Universal polymorphic binding supporting DataFrame, DataTable, DataView, IList, and IZeroVirtualSource.
        /// </summary>
        public void SetDataSource(object? source, bool autoGenerateColumns = true)
        {
            if (source == null)
            {
                DataSource = null;
                return;
            }

            if (source is IZeroVirtualSource virtualSource)
            {
                DataSource = virtualSource;
                return;
            }

            if (source is DataFrame df)
            {
                SetDataSource(df, autoGenerateColumns);
                return;
            }

            if (source is DataTable dt)
            {
                SetDataSource(dt, autoGenerateColumns);
                return;
            }

            if (source is DataView dv)
            {
                SetDataSource(dv, autoGenerateColumns);
                return;
            }

            // Generic IList fallback
            var type = source.GetType();
            foreach (var iface in type.GetInterfaces())
            {
                if (iface.IsGenericType && iface.GetGenericTypeDefinition() == typeof(IList<>))
                {
                    var itemType = iface.GetGenericArguments()[0];
                    var listSourceType = typeof(ListSource<>).MakeGenericType(itemType);
                    if (autoGenerateColumns && _columns.Count == 0)
                    {
                        var listSource = Activator.CreateInstance(listSourceType, source);
                        var genMethod = listSourceType.GetMethod("GenerateColumns");
                        if (genMethod != null)
                        {
                            var genCols = genMethod.Invoke(listSource, null) as IEnumerable<ZeroColumn>;
                            if (genCols != null) _columns.AddRange(genCols);
                        }
                        DataSource = (IZeroVirtualSource)listSource!;
                    }
                    else
                    {
                        var listSource = Activator.CreateInstance(listSourceType, source, _columns);
                        DataSource = (IZeroVirtualSource)listSource!;
                    }
                    return;
                }
            }

            throw new ArgumentException($"Unsupported data source type: {source.GetType().FullName}. Expected DataFrame, DataTable, DataView, IList<T>, or IZeroVirtualSource.", nameof(source));
        }

        public bool HasAnySummaryColumns()
        {
            for (int i = 0; i < _columns.Count; i++)
            {
                if (_columns[i].IsVisible && _columns[i].Summary != SummaryType.None) return true;
            }
            return false;
        }

        public int SelectedDataRowIndex
        {
            get
            {
                if (_selectedVisualRow >= 0 && _selectedVisualRow < _rowIndexMap.ActiveCount)
                {
                    return _rowIndexMap[_selectedVisualRow];
                }
                return -1;
            }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.Style |= NativeMethods.WS_VSCROLL | NativeMethods.WS_HSCROLL;
                return cp;
            }
        }

        public void SortByColumn(int columnIndex, Comparison<int> comparison)
        {
            if (_dataSource == null || columnIndex < 0 || columnIndex >= _columns.Count) return;

            var col = _columns[columnIndex];
            col.SortOrder = col.SortOrder == SortDirection.Ascending ? SortDirection.Descending : SortDirection.Ascending;

            // Reset other columns
            for (int i = 0; i < _columns.Count; i++)
            {
                if (i != columnIndex) _columns[i].SortOrder = SortDirection.None;
            }

            if (col.SortOrder == SortDirection.Descending)
            {
                _rowIndexMap.Sort((a, b) => comparison(b, a));
            }
            else
            {
                _rowIndexMap.Sort(comparison);
            }

            Invalidate();
        }



        [Browsable(false)]
        public int RowCount => VisualRowCount;

        public void ApplyFilter(Func<int, bool>? predicate)
        {
            if (_dataSource == null) return;
            if (predicate == null)
            {
                _rowIndexMap.ResetIdentity(_dataSource.TotalRowCount);
            }
            else
            {
                _rowIndexMap.Filter(predicate, _dataSource.TotalRowCount);
            }
            ClearRowSelection();
            InvalidateSummaries();
            _scrollY = 0;
            _selectedVisualRow = -1;
            UpdateScrollBars();
            Invalidate();
        }

        /// <summary>
        /// Applies an Apache Arrow-compliant SelectionMask directly to the visual row index map.
        /// Accelerates 1,000,000+ row filtering using SIMD 64-bit word skipping and TrailingZeroCount bit extraction. Zero GC allocation.
        /// </summary>
        public void ApplySelectionMask(SelectionMask mask)
        {
            if (_dataSource == null) return;
            if (mask == null)
            {
                _rowIndexMap.ResetIdentity(_dataSource.TotalRowCount);
            }
            else
            {
                _rowIndexMap.ApplySelectionMask(mask);
            }
            ClearRowSelection();
            InvalidateSummaries();
            _scrollY = 0;
            _selectedVisualRow = -1;
            UpdateScrollBars();
            Invalidate();
        }

        protected virtual void OnHeaderClicked(int columnIndex)
        {
            if (columnIndex < 0 || columnIndex >= _columns.Count || _dataSource == null || _isSorting) return;

            var col = _columns[columnIndex];
            SortDirection newDirection = col.SortOrder switch
            {
                SortDirection.None => SortDirection.Ascending,
                SortDirection.Ascending => SortDirection.Descending,
                SortDirection.Descending => SortDirection.None,
                _ => SortDirection.Ascending
            };

            _ = SortColumnAsync(columnIndex, newDirection);
        }

        public async Task SortColumnAsync(int columnIndex, SortDirection newDirection)
        {
            if (columnIndex < 0 || columnIndex >= _columns.Count || _dataSource == null || _isSorting) return;

            var col = _columns[columnIndex];

            // Reset other columns
            for (int i = 0; i < _columns.Count; i++)
            {
                if (i != columnIndex) _columns[i].SortOrder = SortDirection.None;
            }
            col.SortOrder = newDirection;

            if (newDirection == SortDirection.None)
            {
                _rowIndexMap.ResetIdentity(_dataSource.TotalRowCount);
                _scrollY = 0;
                ClearRowSelection();
                InvalidateSummaries();
                UpdateScrollBars();
                Invalidate();
                return;
            }

            int count = _rowIndexMap.ActiveCount;
            if (count <= 0) return;

            _isSorting = true;
            _sortingColumnIndex = columnIndex;
            Cursor = Cursors.WaitCursor;
            SortingStarted?.Invoke(this, EventArgs.Empty);
            Invalidate();

            var source = _dataSource;
            var previousSortCts = _sortCts;
            if (previousSortCts != null)
            {
                try { previousSortCts.Cancel(); } catch (ObjectDisposedException) { }
                previousSortCts.Dispose();
            }
            var sortCts = new System.Threading.CancellationTokenSource();
            _sortCts = sortCts;
            var token = sortCts.Token;

            bool isIdentity = _rowIndexMap.IsIdentity;
            int[]? working = null;
            if (!isIdentity)
            {
                working = new int[count];
                _rowIndexMap.AsSpan().CopyTo(working);
            }

            var sw = System.Diagnostics.Stopwatch.StartNew();

            try
            {
                await System.Threading.Tasks.Task.Run(() =>
                {
                    if (working == null)
                    {
                        working = new int[count];
                        for (int i = 0; i < count; i++) working[i] = i;
                    }

                    if (source is IZeroSortableSource sortable)
                    {
                        var comparer = new FastSortableComparer(sortable, columnIndex, newDirection);
                        Array.Sort(working, 0, count, comparer);
                    }
                    else
                    {
                        var comparer = new GridColumnComparer(source, columnIndex, newDirection);
                        Array.Sort(working, 0, count, comparer);
                    }
                }, token);

                sw.Stop();

                if (!token.IsCancellationRequested && !IsDisposed)
                {
                    _rowIndexMap.SetUnderlyingBuffer(working!, count);

                    _scrollY = 0;
                    ClearRowSelection();
                    InvalidateSummaries();
                    UpdateScrollBars();
                    SortingCompleted?.Invoke(this, sw.Elapsed);
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Sorting error: {ex}");
            }
            finally
            {
                if (ReferenceEquals(_sortCts, sortCts))
                {
                    _sortCts = null;
                    sortCts.Dispose();
                }
                _isSorting = false;
                _sortingColumnIndex = -1;
                Cursor = Cursors.Default;
                Invalidate();
            }
        }



private sealed class FastSortableComparer : System.Collections.Generic.IComparer<int>
        {
            private readonly IZeroSortableSource _source;
            private readonly int _columnIndex;
            private readonly SortDirection _direction;

            public FastSortableComparer(IZeroSortableSource source, int columnIndex, SortDirection direction)
            {
                _source = source;
                _columnIndex = columnIndex;
                _direction = direction;
            }

            public int Compare(int rowA, int rowB)
            {
                int cmp = _source.CompareRows(rowA, rowB, _columnIndex);
                return _direction == SortDirection.Ascending ? cmp : -cmp;
            }
        }

        private sealed class GridColumnComparer : System.Collections.Generic.IComparer<int>
        {
            private readonly IZeroVirtualSource _source;
            private readonly int _columnIndex;
            private readonly SortDirection _direction;

            public GridColumnComparer(IZeroVirtualSource source, int columnIndex, SortDirection direction)
            {
                _source = source;
                _columnIndex = columnIndex;
                _direction = direction;
            }

            public int Compare(int rowA, int rowB)
            {
                CellValueBuffer bufA = new CellValueBuffer();
                CellValueBuffer bufB = new CellValueBuffer();
                _source.GetCellValue(rowA, _columnIndex, ref bufA);
                _source.GetCellValue(rowB, _columnIndex, ref bufB);

                int cmp = bufA.Text.CompareTo(bufB.Text, StringComparison.OrdinalIgnoreCase);
                return _direction == SortDirection.Ascending ? cmp : -cmp;
            }
        }



        private ColumnFilterPopup? _activeFilterPopup;
        private readonly Dictionary<int, HashSet<string>> _columnValueFilters = new Dictionary<int, HashSet<string>>();

        public void ShowColumnFilterPopup(int columnIndex)
        {
            if (columnIndex < 0 || columnIndex >= _columns.Count || _dataSource == null) return;
            var col = _columns[columnIndex];

            var distinctValues = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int rowCount = Math.Min(VisualRowCount, 10000);
            CellValueBuffer buf = new CellValueBuffer();
            for (int r = 0; r < rowCount; r++)
            {
                int modelRow = GetModelRowIndex(r);
                if (modelRow >= 0)
                {
                    buf.Reset();
                    GetCellValueResolved(modelRow, columnIndex, ref buf);
                    string val = buf.Text.ToString();
                    distinctValues.Add(string.IsNullOrEmpty(val) ? "(Blanks)" : val);
                    if (distinctValues.Count >= 1000) break;
                }
            }

            _columnValueFilters.TryGetValue(columnIndex, out var currentSelected);

            Point pt = PointToScreen(new Point(Math.Max(0, GetColumnX(columnIndex)), EffectiveHeaderHeight));
            _activeFilterPopup?.Dispose();
            _activeFilterPopup = new ColumnFilterPopup(
                columnIndex,
                col.HeaderText,
                distinctValues,
                currentSelected,
                (cIdx, selected) =>
                {
                    if (selected == null)
                    {
                        _columnValueFilters.Remove(cIdx);
                    }
                    else
                    {
                        _columnValueFilters[cIdx] = selected;
                    }
                    ApplyAllColumnFilters();
                });

            _activeFilterPopup.Show(this, pt);
        }

        private void ApplyAllColumnFilters()
        {
            if (_columnValueFilters.Count == 0)
            {
                ApplyFilter(null);
                NotifyFilterPanelChanged();
                return;
            }

            ApplyFilter(modelRow =>
            {
                if (_dataSource == null) return true;
                CellValueBuffer buf = new CellValueBuffer();
                foreach (var kvp in _columnValueFilters)
                {
                    buf.Reset();
                    GetCellValueResolved(modelRow, kvp.Key, ref buf);
                    string val = buf.Text.ToString();
                    if (string.IsNullOrEmpty(val)) val = "(Blanks)";
                    if (!kvp.Value.Contains(val))
                    {
                        return false;
                    }
                }
                return true;
            });
            NotifyFilterPanelChanged();
        }

        private ColumnChooserDialog? _columnChooser;

        public void ShowColumnChooser()
        {
            if (_columnChooser == null || _columnChooser.IsDisposed)
            {
                _columnChooser = new ColumnChooserDialog(this);
            }
            Point screenPt = PointToScreen(new Point(Math.Max(0, Width - 260), 40));
            _columnChooser.Location = screenPt;
            _columnChooser.RefreshColumns();
            _columnChooser.Show();
            _columnChooser.BringToFront();
        }

        public void HideColumnChooser()
        {
            _columnChooser?.Hide();
        }



        public void InvalidateSummaries()
        {
            _summariesDirty = true;
            CancelAndDisposeSummaryCts();
            _isCalculatingSummaries = false;
            _cachedSummaryTexts.Clear();
            if (ShowFooter && IsHandleCreated)
            {
                int footerH = _footerHeight;
                if (footerH > 0 && ClientSize.Height > footerH)
                {
                    var rect = new Rectangle(0, ClientSize.Height - footerH, ClientSize.Width, footerH);
                    DeferOrInvalidate(rect);
                }
            }
        }

        public string GetColumnSummaryText(int colIndex)
        {
            if (colIndex < 0 || colIndex >= _columns.Count || _dataSource == null) return string.Empty;
            var col = _columns[colIndex];
            if (col.Summary == SummaryType.None) return string.Empty;

            int count = _rowIndexMap.ActiveCount;
            if (col.Summary == SummaryType.Count)
            {
                string countText = !string.IsNullOrEmpty(col.SummaryFormat)
                    ? string.Format(CultureInfo.InvariantCulture, col.SummaryFormat, count)
                    : $"Count: {count:N0}";
                _cachedSummaryTexts[colIndex] = countText;
                return countText;
            }

            if (count == 0) return "-";

            // If clean and cached, return immediately O(1) with 0 allocations
            if (!_summariesDirty && _cachedSummaryTexts.TryGetValue(colIndex, out var cachedVal))
            {
                return cachedVal;
            }

            // For small datasets (<= 50,000 rows), calculate synchronously on-demand
            if (count <= 50_000)
            {
                string syncText = CalculateColumnSummarySync(colIndex, col, count);
                _cachedSummaryTexts[colIndex] = syncText;

                // The cache is now authoritative for this column; columns without a cached entry are still
                // computed on demand because the clean-path lookup requires a cache hit.
                _summariesDirty = false;
                return syncText;
            }

            // For large datasets (> 50,000 rows), trigger background calculation and avoid blocking UI thread
            TriggerBackgroundSummaryCalculation();

            if (_cachedSummaryTexts.TryGetValue(colIndex, out var previousVal))
            {
                return previousVal;
            }

            return "Calculating...";
        }

        private string CalculateColumnSummarySync(int colIndex, ZeroColumn col, int count)
        {
            if (_dataSource == null || count == 0) return "-";

            double sum = 0;
            double min = double.MaxValue;
            double max = double.MinValue;
            int validCount = 0;
            bool isIdentity = _rowIndexMap.IsIdentity;

            CellValueBuffer buf = new CellValueBuffer();
            for (int i = 0; i < count; i++)
            {
                int mRow = isIdentity ? i : _rowIndexMap[i];
                buf.Reset();
                GetCellValueResolved(mRow, colIndex, ref buf);
                if (TryParseSummaryValue(buf.Text, out double val))
                {
                    sum += val;
                    if (val < min) min = val;
                    if (val > max) max = val;
                    validCount++;
                }
            }

            if (validCount == 0) return "-";

            double result = col.Summary switch
            {
                SummaryType.Sum => sum,
                SummaryType.Average => sum / validCount,
                SummaryType.Min => min,
                SummaryType.Max => max,
                _ => 0
            };

            if (!string.IsNullOrEmpty(col.SummaryFormat))
            {
                return GridSummaryEngine.FormatValue(col.Summary, result, col.SummaryFormat);
            }

            return GridSummaryEngine.FormatValue(col.Summary, result);
        }

        private static bool TryParseSummaryValue(ReadOnlySpan<char> text, out double value)
            => GridSummaryEngine.TryParseNumericSpan(text, out value);

        private void CancelAndDisposeSummaryCts()
        {
            var cts = _summaryCts;
            _summaryCts = null;
            if (cts == null) return;
            try { cts.Cancel(); } catch (ObjectDisposedException) { }
            cts.Dispose();
        }

        private void TriggerBackgroundSummaryCalculation()
        {
            if (_isCalculatingSummaries || _dataSource == null) return;
            _isCalculatingSummaries = true;
            CancelAndDisposeSummaryCts();
            _summaryCts = new System.Threading.CancellationTokenSource();
            var token = _summaryCts.Token;

            var source = _dataSource;
            int activeCount = _rowIndexMap.ActiveCount;
            bool isIdentity = _rowIndexMap.IsIdentity;

            var colsToCalculate = new List<(int ColIndex, SummaryType Summary, string? Format)>();
            for (int c = 0; c < _columns.Count; c++)
            {
                if (_columns[c].IsVisible && _columns[c].Summary != SummaryType.None && _columns[c].Summary != SummaryType.Count)
                {
                    colsToCalculate.Add((c, _columns[c].Summary, _columns[c].SummaryFormat));
                }
            }

            if (colsToCalculate.Count == 0)
            {
                _summariesDirty = false;
                _isCalculatingSummaries = false;
                CancelAndDisposeSummaryCts();
                return;
            }

            System.Threading.Tasks.Task.Run(() =>
            {
                var computed = new Dictionary<int, string>();
                CellValueBuffer buf = new CellValueBuffer();

                foreach (var item in colsToCalculate)
                {
                    if (token.IsCancellationRequested) return;

                    double sum = 0;
                    double min = double.MaxValue;
                    double max = double.MinValue;
                    int validCount = 0;

                    for (int i = 0; i < activeCount; i++)
                    {
                        if ((i & 0xFFFF) == 0 && token.IsCancellationRequested) return;
                        int mRow = isIdentity ? i : _rowIndexMap[i];
                        buf.Reset();
                        source.GetCellValue(mRow, item.ColIndex, ref buf);
                        if (TryParseSummaryValue(buf.Text, out double val))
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

                        string formatted = GridSummaryEngine.FormatValue(item.Summary, result, item.Format);

                        computed[item.ColIndex] = formatted;
                    }
                    else
                    {
                        computed[item.ColIndex] = "-";
                    }
                }

                if (!token.IsCancellationRequested && !IsDisposed && IsHandleCreated)
                {
                    try
                    {
                        BeginInvoke((Action)(() =>
                        {
                            if (token.IsCancellationRequested || IsDisposed) return;
                            foreach (var kvp in computed)
                            {
                                _cachedSummaryTexts[kvp.Key] = kvp.Value;
                            }
                            _summariesDirty = false;
                            _isCalculatingSummaries = false;

                            // The calculation finished: release its token source if it is still the active one.
                            var completedCts = _summaryCts;
                            if (completedCts != null && completedCts.Token == token)
                            {
                                _summaryCts = null;
                                completedCts.Dispose();
                            }

                            if (ShowFooter && IsHandleCreated)
                            {
                                int footerH = _footerHeight;
                                if (footerH > 0 && ClientSize.Height > footerH)
                                {
                                    Invalidate(new Rectangle(0, ClientSize.Height - footerH, ClientSize.Width, footerH));
                                }
                            }
                        }));
                    }
                    catch { }
                }
            }, token);
        }

    }
}
