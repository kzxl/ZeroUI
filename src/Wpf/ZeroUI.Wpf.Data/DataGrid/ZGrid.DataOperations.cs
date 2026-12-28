using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ZeroData.Core;
using ZeroUI.Core.Common;
using ZeroUI.Core.Data;
using ZeroUI.Core.DataGrid;
using ZeroUI.Core.Virtualization;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Wpf.DataGrid
{
    public partial class ZGrid
    {
        /// <summary>
        /// Row count at or below which column summaries are computed synchronously on the UI thread.
        /// </summary>
        private const int SyncSummaryRowThreshold = 50_000;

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
                _dataSource.GetCellValue(modelRow, colIdx, ref buf);
                return buf.Text.ToString();
            });

            if (_groupSummaries.Count > 0)
            {
                RecalculateGroupSummaries();
            }

            _scrollY = 0;
            _selectedVisualRow = -1;
            _selectedVisualRows.Clear();
            InvalidateVisual();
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
                    _dataSource.GetCellValue(modelRow, colIdx, ref buf);
                    var s = buf.Text.ToString();
                    if (double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out double val)) return val;
                    if (double.TryParse(s, NumberStyles.Any, CultureInfo.CurrentCulture, out double val2)) return val2;
                    return 0;
                });
            }
            InvalidateVisual();
        }

        public bool IsColumnFiltered(int columnIndex)
            => _columnDistinctFilters.ContainsKey(columnIndex) || _columnTextFilters.ContainsKey(columnIndex);

        public IReadOnlyDictionary<int, string> ColumnFilters => _columnTextFilters;

        public void SetColumnFilter(int columnIndex, string? filterText)
        {
            if (columnIndex < 0 || columnIndex >= _columns.Count) return;
            if (string.IsNullOrWhiteSpace(filterText))
            {
                _columnTextFilters.Remove(columnIndex);
            }
            else
            {
                _columnTextFilters[columnIndex] = filterText!.Trim();
            }
            ReapplyAllFilters();
        }

        public void ClearColumnFilter(int columnIndex)
        {
            if (_columnTextFilters.Remove(columnIndex))
            {
                ReapplyAllFilters();
            }
        }

        public void ClearAllColumnFilters()
        {
            if (_columnTextFilters.Count > 0)
            {
                _columnTextFilters.Clear();
                ReapplyAllFilters();
            }
        }


        public List<string> GetDistinctColumnValues(int columnIndex)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (_dataSource != null)
            {
                int total = _dataSource.TotalRowCount;
                CellValueBuffer buf = new CellValueBuffer();
                int limit = Math.Min(total, 500);
                int step = (total > limit && limit > 0) ? Math.Max(1, total / limit) : 1;
                for (int r = 0; r < total && set.Count < 500; r += step)
                {
                    _dataSource.GetCellValue(r, columnIndex, ref buf);
                    set.Add(buf.Text.ToString());
                }
            }
            var list = new List<string>(set);
            list.Sort(StringComparer.OrdinalIgnoreCase);
            return list;
        }

        public void ApplyDistinctColumnFilter(int columnIndex, HashSet<string>? selectedValues)
        {
            if (selectedValues == null || selectedValues.Count == 0)
            {
                _columnDistinctFilters.Remove(columnIndex);
            }
            else
            {
                _columnDistinctFilters[columnIndex] = selectedValues;
            }

            ReapplyAllFilters();
        }

        public void ClearAllFilters()
        {
            _columnDistinctFilters.Clear();
            _columnTextFilters.Clear();
            ReapplyAllFilters();
        }

        public void ReapplyAllFilters()
        {
            if (_dataSource == null) return;
            int total = _dataSource.TotalRowCount;

            if (_columnDistinctFilters.Count == 0 && _columnTextFilters.Count == 0)
            {
                _rowIndexMap.ResetIdentity(total);
            }
            else
            {
                var parsedTextFilters = _columnTextFilters.Count > 0
                    ? new List<KeyValuePair<int, ParsedGridFilter>>(_columnTextFilters.Count)
                    : null;
                if (parsedTextFilters != null)
                {
                    foreach (var kvp in _columnTextFilters)
                    {
                        parsedTextFilters.Add(new KeyValuePair<int, ParsedGridFilter>(kvp.Key, ParsedGridFilter.Parse(kvp.Value)));
                    }
                }

                _rowIndexMap.Filter(modelRow =>
                {
                    CellValueBuffer buf = new CellValueBuffer();
                    foreach (var kvp in _columnDistinctFilters)
                    {
                        buf.Reset();
                        _dataSource.GetCellValue(modelRow, kvp.Key, ref buf);
                        if (!kvp.Value.Contains(buf.Text.ToString())) return false;
                    }
                    if (parsedTextFilters != null)
                    {
                        for (int i = 0; i < parsedTextFilters.Count; i++)
                        {
                            buf.Reset();
                            _dataSource.GetCellValue(modelRow, parsedTextFilters[i].Key, ref buf);
                            if (!GridFilterEngine.Matches(buf.Text, parsedTextFilters[i].Value)) return false;
                        }
                    }
                    return true;
                }, total);
            }

            ClearRowSelection();
            InvalidateSummaries();

            if (_groupedMap.HasGrouping && _groupColumnIndices.Length > 0)
            {
                GroupBy(_groupColumnIndices);
            }
            else
            {
                _scrollY = 0;
                InvalidateVisual();
            }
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

            if (_groupedMap.HasGrouping && _groupColumnIndices.Length > 0)
            {
                GroupBy(_groupColumnIndices);
            }
            else
            {
                _scrollY = 0;
                InvalidateVisual();
            }
        }

        public void ShowColumnFilterPopup(int columnIndex)
        {
            if (columnIndex < 0 || columnIndex >= _columns.Count) return;
            var col = _columns[columnIndex];
            var distinctValues = GetDistinctColumnValues(columnIndex);
            _columnDistinctFilters.TryGetValue(columnIndex, out var currentSelection);

            var popup = new ColumnFilterPopup(this, columnIndex, col.HeaderText, distinctValues, currentSelection, (colIdx, selected) =>
            {
                ApplyDistinctColumnFilter(colIdx, selected);
            });
            if (_columnFilterButtonBounds.TryGetValue(columnIndex, out var buttonRect))
            {
                popup.PlacementRectangle = buttonRect;
            }
            popup.IsOpen = true;
        }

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
                _rowIndexMap.ActiveCount = 0;
            }
            _scrollY = 0;
            ClearRowSelection();
            InvalidateSummaries();
            InvalidateVisual();
        }

        public void ExpandAllGroups()
        {
            if (_groupedMap.HasGrouping)
            {
                _groupedMap.ExpandAll();
                InvalidateVisual();
            }
        }

        public void CollapseAllGroups()
        {
            if (_groupedMap.HasGrouping)
            {
                _groupedMap.CollapseAll();
                InvalidateVisual();
            }
        }

        public bool ToggleGroup(int visualRowIndex)
        {
            if (_groupedMap.HasGrouping && _groupedMap.ToggleGroup(visualRowIndex))
            {
                InvalidateVisual();
                return true;
            }
            return false;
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
                foreach (var c in src.GenerateColumns())
                {
                    _columns.Add(c);
                }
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
                foreach (var c in src.GenerateColumns())
                {
                    _columns.Add(c);
                }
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
                foreach (var c in src.GenerateColumns())
                {
                    _columns.Add(c);
                }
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
                foreach (var c in src.GenerateColumns())
                {
                    _columns.Add(c);
                }
                DataSource = src;
            }
            else
            {
                DataSource = new DataFrameSource(dataFrame, _columns);
            }
        }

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
                            if (genCols != null)
                            {
                                foreach (var c in genCols) _columns.Add(c);
                            }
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

        public void SortByColumn(int colIndex, Comparison<int> comparison)
        {
            _ = SortByColumnAsync(colIndex, comparison);
        }

        public async Task SortByColumnAsync(int colIndex)
        {
            if (_dataSource is IZeroSortableSource sortable)
            {
                await SortByColumnAsync(colIndex, (a, b) => sortable.CompareRows(a, b, colIndex));
            }
            else if (_dataSource != null)
            {
                await SortByColumnAsync(colIndex, (a, b) =>
                {
                    CellValueBuffer bufA = new CellValueBuffer();
                    CellValueBuffer bufB = new CellValueBuffer();
                    _dataSource.GetCellValue(a, colIndex, ref bufA);
                    _dataSource.GetCellValue(b, colIndex, ref bufB);
                    return bufA.Text.CompareTo(bufB.Text, StringComparison.Ordinal);
                });
            }
        }

        public async Task SortByColumnAsync(int colIndex, Comparison<int> comparison)
        {
            if (_dataSource == null || colIndex < 0 || colIndex >= _columns.Count) return;
            if (_isSorting) return;

            var col = _columns[colIndex];
            SortDirection newDirection = (col.SortOrder == SortDirection.Ascending) ? SortDirection.Descending : SortDirection.Ascending;
            col.SortOrder = newDirection;

            // Reset other columns
            for (int i = 0; i < _columns.Count; i++)
            {
                if (i != colIndex) _columns[i].SortOrder = SortDirection.None;
            }

            int count = _rowIndexMap.ActiveCount;
            if (count <= 1)
            {
                InvalidateVisual();
                return;
            }

            // Re-entrancy guard: set before any event is raised so handlers that request another sort
            // (directly or through a refresh) are rejected instead of recursing.
            _isSorting = true;
            _sortingColumnIndex = colIndex;

            var cts = ReplaceCancellationSource(ref _sortCts);
            var token = cts.Token;

            // Snapshot the current visual order on the UI thread; the worker sorts its private copy only.
            int[]? working = SnapshotRowIndexMap(count);

            var sw = System.Diagnostics.Stopwatch.StartNew();
            bool completed = false;

            try
            {
                SortingStarted?.Invoke(this, EventArgs.Empty);
                InvalidateVisual();

                var ds = _dataSource;
                await Task.Run(() =>
                {
                    if (working == null)
                    {
                        working = new int[count];
                        for (int i = 0; i < count; i++) working[i] = i;
                    }

                    if (ds is IZeroSortableSource sortable)
                    {
                        var comparer = new SortableSourceComparer(sortable, colIndex, newDirection);
                        Array.Sort(working, 0, count, comparer);
                    }
                    else
                    {
                        var comparer = new FastComparisonComparer(newDirection == SortDirection.Descending ? (a, b) => comparison(b, a) : comparison);
                        Array.Sort(working, 0, count, comparer);
                    }
                }, token);

                sw.Stop();

                if (!token.IsCancellationRequested)
                {
                    _rowIndexMap.SetUnderlyingBuffer(working!, count);

                    _scrollY = 0;
                    ClearRowSelection();
                    InvalidateSummaries();
                    completed = true;
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Sort error: {ex}");
            }
            finally
            {
                _isSorting = false;
                _sortingColumnIndex = -1;
                ReleaseCancellationSource(ref _sortCts, cts);
                InvalidateVisual();
            }

            // Raised after the guard is released so a bound-source refresh queued during the sort can re-run.
            if (completed) SortingCompleted?.Invoke(this, sw.Elapsed);
        }

        public void CopySelectionToClipboard()
        {
            if (_dataSource == null) return;

            if (_selectionMode == ZeroGridSelectionMode.Block && !_selectedBlock.IsEmpty)
            {
                int topR = _selectedBlock.TopRow;
                int botR = _selectedBlock.BottomRow;
                int leftC = _selectedBlock.LeftColumn;
                int rightC = _selectedBlock.RightColumn;

                CellValueBuffer blockBuf = new CellValueBuffer();
                var blockSb = new System.Text.StringBuilder();

                bool first = true;
                for (int c = leftC; c <= rightC && c < _columns.Count; c++)
                {
                    if (!_columns[c].IsVisible) continue;
                    if (!first) blockSb.Append('\t');
                    blockSb.Append(_columns[c].HeaderText);
                    first = false;
                }
                blockSb.AppendLine();

                for (int r = topR; r <= botR && r < VisualRowCount; r++)
                {
                    int modelRow = GetModelRowIndex(r);
                    if (modelRow < 0) continue;

                    first = true;
                    for (int c = leftC; c <= rightC && c < _columns.Count; c++)
                    {
                        if (!_columns[c].IsVisible) continue;
                        if (!first) blockSb.Append('\t');
                        blockBuf.Reset();
                        _dataSource.GetCellValue(modelRow, c, ref blockBuf);
                        blockSb.Append(blockBuf.Text.ToString());
                        first = false;
                    }
                    blockSb.AppendLine();
                }

                try { Clipboard.SetText(blockSb.ToString()); } catch { }
                return;
            }

            var rowsToCopy = new List<int>();
            if (_isAllSelected)
            {
                int maxCopy = Math.Min(VisualRowCount, 50_000);
                for (int r = 0; r < maxCopy; r++)
                {
                    if (!_deselectedVisualRows.Contains(r))
                    {
                        rowsToCopy.Add(r);
                    }
                }
            }
            else if (_selectedVisualRows.Count > 0)
            {
                rowsToCopy.AddRange(_selectedVisualRows);
                rowsToCopy.Sort();
            }
            else if (_selectedVisualRow >= 0 && _selectedVisualRow < VisualRowCount)
            {
                rowsToCopy.Add(_selectedVisualRow);
            }

            if (rowsToCopy.Count == 0) return;

            CellValueBuffer buf = new CellValueBuffer();
            var sb = new System.Text.StringBuilder();

            // Header row
            bool firstCol = true;
            for (int c = 0; c < _columns.Count; c++)
            {
                if (!_columns[c].IsVisible) continue;
                if (!firstCol) sb.Append('\t');
                sb.Append(_columns[c].HeaderText);
                firstCol = false;
            }
            sb.AppendLine();

            // Data rows
            foreach (int vRow in rowsToCopy)
            {
                if (vRow < 0 || vRow >= VisualRowCount) continue;
                int modelRow = GetModelRowIndex(vRow);
                if (modelRow < 0) continue;

                firstCol = true;
                for (int c = 0; c < _columns.Count; c++)
                {
                    if (!_columns[c].IsVisible) continue;
                    if (!firstCol) sb.Append('\t');
                    buf.Reset();
                    _dataSource.GetCellValue(modelRow, c, ref buf);
                    sb.Append(buf.Text.ToString());
                    firstCol = false;
                }
                sb.AppendLine();
            }

            try { Clipboard.SetText(sb.ToString()); } catch { }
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
            if (count <= SyncSummaryRowThreshold)
            {
                if (_summariesDirty)
                {
                    // Start a new summary generation: drop every stale per-column text, then mark the cache
                    // clean so subsequent frames hit the O(1) path instead of recomputing on every render.
                    _cachedSummaryTexts.Clear();
                    _summariesDirty = false;
                }

                string syncText = CalculateColumnSummarySync(colIndex, col, count);
                _cachedSummaryTexts[colIndex] = syncText;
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
                _dataSource.GetCellValue(mRow, colIndex, ref buf);
                if (GridSummaryEngine.TryParseNumericSpan(buf.Text, out double val))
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

            return GridSummaryEngine.FormatValue(col.Summary, result, col.SummaryFormat);
        }

        private void TriggerBackgroundSummaryCalculation()
        {
            if (_dataSource == null) return;

            // A run cancelled by InvalidateSummaries never reaches its completion callback, so the in-flight
            // flag alone is not authoritative: only skip when the current run is still live.
            var running = _summaryCts;
            if (_isCalculatingSummaries && running != null && !running.IsCancellationRequested) return;

            _isCalculatingSummaries = true;
            var cts = ReplaceCancellationSource(ref _summaryCts);
            var token = cts.Token;

            var source = _dataSource;
            int activeCount = _rowIndexMap.ActiveCount;

            // Snapshot the visual-to-model map on the UI thread; the worker never touches _rowIndexMap,
            // which may be re-sorted or re-filtered concurrently.
            int[]? rowSnapshot = SnapshotRowIndexMap(activeCount);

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
                ReleaseCancellationSource(ref _summaryCts, cts);
                return;
            }

            int sourceRowCount = source.TotalRowCount;

            Task.Run(() =>
            {
                Dictionary<int, string>? computed = null;
                try
                {
                    computed = ComputeBackgroundSummaries(source, rowSnapshot, activeCount, sourceRowCount, colsToCalculate, token);
                }
                catch (OperationCanceledException) { }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Summary calculation error: {ex}");
                }

                PostBackgroundSummaryResult(cts, token, computed);
            }, token);
        }

        /// <summary>
        /// Worker-thread summary computation. Operates only on immutable snapshots (row map copy, column list,
        /// captured source and row count) and returns <c>null</c> when cancelled.
        /// </summary>
        private static Dictionary<int, string>? ComputeBackgroundSummaries(
            IZeroVirtualSource source,
            int[]? rowSnapshot,
            int activeCount,
            int sourceRowCount,
            List<(int ColIndex, SummaryType Summary, string? Format)> colsToCalculate,
            CancellationToken token)
        {
            var computed = new Dictionary<int, string>();
            CellValueBuffer buf = new CellValueBuffer();

            foreach (var item in colsToCalculate)
            {
                if (token.IsCancellationRequested) return null;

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
                    if (GridSummaryEngine.TryParseNumericSpan(buf.Text, out double val))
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

                    computed[item.ColIndex] = GridSummaryEngine.FormatValue(item.Summary, result, item.Format);
                }
                else
                {
                    computed[item.ColIndex] = "-";
                }
            }

            return token.IsCancellationRequested ? null : computed;
        }

        /// <summary>
        /// Marshals a background summary result back to the UI thread. Superseded runs only dispose their own
        /// token source; the current run publishes its texts (unless cancelled), clears the in-flight flag and
        /// releases its token source so a later invalidation can start a fresh run.
        /// </summary>
        private void PostBackgroundSummaryResult(CancellationTokenSource cts, CancellationToken token, Dictionary<int, string>? computed)
        {
            try
            {
                if (Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished)
                {
                    cts.Dispose();
                    return;
                }

                Dispatcher.BeginInvoke((Action)(() =>
                {
                    if (!ReferenceEquals(_summaryCts, cts))
                    {
                        cts.Dispose();
                        return;
                    }

                    bool published = false;
                    if (!token.IsCancellationRequested && computed != null)
                    {
                        foreach (var kvp in computed)
                        {
                            _cachedSummaryTexts[kvp.Key] = kvp.Value;
                        }
                        _summariesDirty = false;
                        published = true;
                    }

                    _isCalculatingSummaries = false;
                    ReleaseCancellationSource(ref _summaryCts, cts);
                    if (published || _summariesDirty) InvalidateVisual();
                }));
            }
            catch
            {
                // Dispatcher unavailable (shutdown race); nothing to publish.
            }
        }

        /// <summary>
        /// Cancels the previous token source held in <paramref name="field"/> and installs a fresh one.
        /// The previous source is not disposed here: the operation that created it owns it and disposes it
        /// once its work has observed the cancellation, which avoids disposing a source still in use.
        /// </summary>
        private static CancellationTokenSource ReplaceCancellationSource(ref CancellationTokenSource? field)
        {
            var previous = field;
            var next = new CancellationTokenSource();
            field = next;
            if (previous != null)
            {
                try { previous.Cancel(); }
                catch (ObjectDisposedException) { }
            }
            return next;
        }

        /// <summary>
        /// Disposes an owned token source and clears <paramref name="field"/> when it still references it, so no
        /// disposed source is ever left behind for a later <see cref="CancellationTokenSource.Cancel()"/> call.
        /// </summary>
        private static void ReleaseCancellationSource(ref CancellationTokenSource? field, CancellationTokenSource owned)
        {
            if (ReferenceEquals(field, owned)) field = null;
            owned.Dispose();
        }

        /// <summary>
        /// Copies the active visual-to-model row map into a private array, or returns <c>null</c> when the map is
        /// an identity projection. Must be called on the UI thread.
        /// </summary>
        private int[]? SnapshotRowIndexMap(int activeCount)
        {
            if (_rowIndexMap.IsIdentity || activeCount <= 0) return null;

            var snapshot = new int[activeCount];
            for (int i = 0; i < activeCount; i++)
            {
                snapshot[i] = _rowIndexMap[i];
            }
            return snapshot;
        }

        public void ShowColumnChooser()
        {
            if (_columnChooser == null)
            {
                _columnChooser = new ColumnChooserWindow(this);
            }

            Point screenPt = PointToScreen(new Point(Math.Max(0, ActualWidth - 280), 40));
            _columnChooser.Left = Math.Max(0, screenPt.X);
            _columnChooser.Top = Math.Max(0, screenPt.Y);
            _columnChooser.RefreshColumns();
            _columnChooser.Show();
            _columnChooser.Activate();
        }

        public void HideColumnChooser()
        {
            _columnChooser?.Hide();
        }

        public void AutoFitColumnWidth(int columnIndex)
        {
            if (columnIndex < 0 || columnIndex >= _columns.Count) return;
            var col = _columns[columnIndex];
            double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
            var headerFt = CreateFormattedText(col.HeaderText, ZeroWpfTheme.BoldTypeface, 12, Brushes.White, dpi);
            double maxW = headerFt.Width + 36;

            if (_dataSource != null)
            {
                int sampleCount = Math.Min(200, _rowIndexMap.ActiveCount);
                CellValueBuffer buf = new CellValueBuffer();
                for (int i = 0; i < sampleCount; i++)
                {
                    int modelRow = _rowIndexMap[i];
                    _dataSource.GetCellValue(modelRow, columnIndex, ref buf);
                    if (buf.Text.Length > 0)
                    {
                        var cellFt = CreateFormattedText(buf.Text.ToString(), ZeroWpfTheme.RegularTypeface, 12, Brushes.White, dpi);
                        double w = cellFt.Width + 24;
                        if (w > maxW) maxW = w;
                    }
                }
            }

            col.Width = (int)Math.Max(col.MinWidth, Math.Min(col.MaxWidth, Math.Ceiling(maxW)));
            InvalidateVisual();
        }

        public void AutoFitAllColumns()
        {
            for (int i = 0; i < _columns.Count; i++)
            {
                if (_columns[i].IsVisible)
                {
                    AutoFitColumnWidth(i);
                }
            }
        }

        public async Task SortColumnAsync(int colIndex, SortDirection direction)
        {
            if (_dataSource == null || colIndex < 0 || colIndex >= _columns.Count) return;
            var col = _columns[colIndex];
            if (direction == SortDirection.None)
            {
                // Clearing the sort supersedes any in-flight sort: cancel it so its result is discarded.
                if (_isSorting)
                {
                    try { _sortCts?.Cancel(); }
                    catch (ObjectDisposedException) { }
                }
                col.SortOrder = SortDirection.None;
                _rowIndexMap.ResetIdentity(_dataSource.TotalRowCount);
                InvalidateVisual();
                return;
            }

            // Re-entrancy guard: never start a second sort while one is running (prevents recursive loops
            // from SortingStarted handlers or bound-source refreshes issued mid-sort).
            if (_isSorting) return;

            System.Collections.Generic.IComparer<int> comp;
            if (_dataSource is IZeroSortableSource sortable)
            {
                comp = new SortableSourceComparer(sortable, colIndex, direction);
            }
            else
            {
                comp = new FastComparisonComparer((a, b) =>
                {
                    CellValueBuffer bufA = new CellValueBuffer();
                    CellValueBuffer bufB = new CellValueBuffer();
                    _dataSource.GetCellValue(a, colIndex, ref bufA);
                    _dataSource.GetCellValue(b, colIndex, ref bufB);
                    int cmp = bufA.Text.CompareTo(bufB.Text, StringComparison.Ordinal);
                    return direction == SortDirection.Ascending ? cmp : -cmp;
                });
            }

            col.SortOrder = direction;
            for (int i = 0; i < _columns.Count; i++)
            {
                if (i != colIndex) _columns[i].SortOrder = SortDirection.None;
            }

            int count = _rowIndexMap.ActiveCount;
            if (count <= 1)
            {
                InvalidateVisual();
                return;
            }

            _isSorting = true;
            _sortingColumnIndex = colIndex;

            var cts = ReplaceCancellationSource(ref _sortCts);
            var token = cts.Token;

            // Private snapshot of the current visual order; the worker never touches _rowIndexMap.
            int[] working = new int[count];
            for (int i = 0; i < count; i++) working[i] = _rowIndexMap[i];

            var sw = System.Diagnostics.Stopwatch.StartNew();
            bool completed = false;
            try
            {
                SortingStarted?.Invoke(this, EventArgs.Empty);
                InvalidateVisual();

                await Task.Run(() =>
                {
                    Array.Sort(working, comp);
                }, token);

                // The map may have been rebuilt (filter/refresh) while sorting; only apply a matching snapshot.
                if (!token.IsCancellationRequested && _rowIndexMap.ActiveCount == count)
                {
                    for (int i = 0; i < count; i++)
                    {
                        _rowIndexMap[i] = working[i];
                    }
                    _scrollY = 0;
                    sw.Stop();
                    completed = true;
                }
            }
            catch (OperationCanceledException) { }
            finally
            {
                _isSorting = false;
                _sortingColumnIndex = -1;
                ReleaseCancellationSource(ref _sortCts, cts);
                InvalidateVisual();
            }

            // Raised after the guard is released so a bound-source refresh queued during the sort can re-run.
            if (completed) SortingCompleted?.Invoke(this, sw.Elapsed);
        }

        protected virtual void ShowHeaderContextMenu(int columnIndex, Point location)
        {
            if (columnIndex < 0 || columnIndex >= _columns.Count) return;
            var col = _columns[columnIndex];

            var menu = new ContextMenu
            {
                Style = ZeroWpfStyles.ContextMenuStyle
            };

            // 1. Sort Ascending
            var itemAsc = new MenuItem
            {
                Header = "▲  Sort Ascending",
                IsChecked = col.SortOrder == SortDirection.Ascending,
                Style = ZeroWpfStyles.MenuItemStyle
            };
            itemAsc.Click += (s, e) => _ = SortColumnAsync(columnIndex, SortDirection.Ascending);
            menu.Items.Add(itemAsc);

            // 2. Sort Descending
            var itemDesc = new MenuItem
            {
                Header = "▼  Sort Descending",
                IsChecked = col.SortOrder == SortDirection.Descending,
                Style = ZeroWpfStyles.MenuItemStyle
            };
            itemDesc.Click += (s, e) => _ = SortColumnAsync(columnIndex, SortDirection.Descending);
            menu.Items.Add(itemDesc);

            // 3. Clear Sorting
            var itemClear = new MenuItem
            {
                Header = "✕  Clear Sorting",
                IsEnabled = col.SortOrder != SortDirection.None,
                Style = ZeroWpfStyles.MenuItemStyle
            };
            itemClear.Click += (s, e) => _ = SortColumnAsync(columnIndex, SortDirection.None);
            menu.Items.Add(itemClear);

            menu.Items.Add(new Separator { Style = ZeroWpfStyles.SeparatorStyle });

            // 4. Best Fit
            var itemFit = new MenuItem
            {
                Header = "↔  Best Fit Column",
                Style = ZeroWpfStyles.MenuItemStyle
            };
            itemFit.Click += (s, e) => AutoFitColumnWidth(columnIndex);
            menu.Items.Add(itemFit);

            var itemFitAll = new MenuItem
            {
                Header = "⇹  Best Fit All Columns",
                Style = ZeroWpfStyles.MenuItemStyle
            };
            itemFitAll.Click += (s, e) => AutoFitAllColumns();
            menu.Items.Add(itemFitAll);

            // 5. Alignment Submenu
            var itemAlign = new MenuItem
            {
                Header = "⬌  Alignment",
                Style = ZeroWpfStyles.MenuItemStyle
            };
            var alignLeft = new MenuItem
            {
                Header = "⬅  Left",
                IsChecked = col.Alignment == CellAlignment.Left,
                Style = ZeroWpfStyles.MenuItemStyle
            };
            alignLeft.Click += (s, e) => { col.Alignment = CellAlignment.Left; InvalidateVisual(); };
            var alignCenter = new MenuItem
            {
                Header = "⬌  Center",
                IsChecked = col.Alignment == CellAlignment.Center,
                Style = ZeroWpfStyles.MenuItemStyle
            };
            alignCenter.Click += (s, e) => { col.Alignment = CellAlignment.Center; InvalidateVisual(); };
            var alignRight = new MenuItem
            {
                Header = "➡  Right",
                IsChecked = col.Alignment == CellAlignment.Right,
                Style = ZeroWpfStyles.MenuItemStyle
            };
            alignRight.Click += (s, e) => { col.Alignment = CellAlignment.Right; InvalidateVisual(); };
            itemAlign.Items.Add(alignLeft);
            itemAlign.Items.Add(alignCenter);
            itemAlign.Items.Add(alignRight);
            menu.Items.Add(itemAlign);

            menu.Items.Add(new Separator { Style = ZeroWpfStyles.SeparatorStyle });

            // 6. Hide Column
            var itemHide = new MenuItem
            {
                Header = $"👁  Hide '{col.HeaderText}'",
                Style = ZeroWpfStyles.MenuItemStyle
            };
            itemHide.Click += (s, e) =>
            {
                col.IsVisible = false;
                InvalidateVisual();
                _columnChooser?.RefreshColumns();
            };
            menu.Items.Add(itemHide);

            // 7. Show All Columns (if any is hidden)
            bool hasHidden = false;
            for (int i = 0; i < _columns.Count; i++)
            {
                if (!_columns[i].IsVisible) { hasHidden = true; break; }
            }
            if (hasHidden)
            {
                var itemShowAll = new MenuItem
                {
                    Header = "📋  Show All Columns",
                    Style = ZeroWpfStyles.MenuItemStyle
                };
                itemShowAll.Click += (s, e) =>
                {
                    for (int i = 0; i < _columns.Count; i++) _columns[i].IsVisible = true;
                    InvalidateVisual();
                    _columnChooser?.RefreshColumns();
                };
                menu.Items.Add(itemShowAll);
            }

            menu.Items.Add(new Separator { Style = ZeroWpfStyles.SeparatorStyle });

            // 8. Filter
            var itemFilter = new MenuItem
            {
                Header = "🔍  Filter...",
                Style = ZeroWpfStyles.MenuItemStyle
            };
            itemFilter.Click += (s, e) => ShowColumnFilterPopup(columnIndex);
            menu.Items.Add(itemFilter);

            // 9. Column Chooser
            var itemChooser = new MenuItem
            {
                Header = "⚙️  Column Chooser...",
                Style = ZeroWpfStyles.MenuItemStyle
            };
            itemChooser.Click += (s, e) => ShowColumnChooser();
            menu.Items.Add(itemChooser);

            menu.PlacementTarget = this;
            menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Relative;
            menu.HorizontalOffset = location.X;
            menu.VerticalOffset = location.Y;
            menu.IsOpen = true;
        }

        /// <summary>
        /// Auto-sizes a single visible column to fit its header caption and up to the first 200 rows.
        /// </summary>
        public void BestFitColumn(int columnIndex)
        {
            if (columnIndex < 0 || columnIndex >= _columns.Count) return;
            var col = _columns[columnIndex];
            double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
            if (dpi <= 0) dpi = 1.0;

            var hdrFt = CreateFormattedText(col.HeaderText ?? string.Empty, ZeroWpfTheme.BoldTypeface, 12.0, ZeroWpfTheme.TextPrimary, dpi);
            double maxWidth = hdrFt.Width + (col.AllowFiltering ? 38.0 : 22.0);

            if (_dataSource != null && VisualRowCount > 0)
            {
                int sampleCount = Math.Min(VisualRowCount, 200);
                var buf = new CellValueBuffer();
                for (int r = 0; r < sampleCount; r++)
                {
                    int modelRow = GetModelRowIndex(r);
                    if (modelRow < 0) continue;
                    buf.Reset();
                    if (col.IsUnbound)
                        GetCellValueResolved(modelRow, columnIndex, ref buf);
                    else
                        _dataSource.GetCellValue(modelRow, columnIndex, ref buf);
                    if (buf.Text.IsEmpty) continue;
                    var cellFt = CreateFormattedText(buf.Text.ToString(), ZeroWpfTheme.RegularTypeface, 12.0, ZeroWpfTheme.TextPrimary, dpi);
                    double needed = cellFt.Width + 20.0;
                    if (needed > maxWidth) maxWidth = needed;
                }
            }

            col.Width = (int)Math.Max(48, Math.Min(480, Math.Ceiling(maxWidth)));
            InvalidateVisual();
        }

        /// <summary>
        /// Auto-sizes all visible columns to fit their headers and sampled cell values.
        /// </summary>
        public void BestFitColumns()
        {
            for (int c = 0; c < _columns.Count; c++)
            {
                if (_columns[c].IsVisible)
                    BestFitColumn(c);
            }
        }

        private sealed class FastComparisonComparer : System.Collections.Generic.IComparer<int>
        {
            private readonly Comparison<int> _comparison;
            public FastComparisonComparer(Comparison<int> comparison) => _comparison = comparison;
            public int Compare(int x, int y) => _comparison(x, y);
        }

        private sealed class SortableSourceComparer : System.Collections.Generic.IComparer<int>
        {
            private readonly IZeroSortableSource _source;
            private readonly int _columnIndex;
            private readonly SortDirection _direction;

            public SortableSourceComparer(IZeroSortableSource source, int columnIndex, SortDirection direction)
            {
                _source = source;
                _columnIndex = columnIndex;
                _direction = direction;
            }

            public int Compare(int x, int y)
            {
                int cmp = _source.CompareRows(x, y, _columnIndex);
                return _direction == SortDirection.Ascending ? cmp : -cmp;
            }
        }
    }
}
