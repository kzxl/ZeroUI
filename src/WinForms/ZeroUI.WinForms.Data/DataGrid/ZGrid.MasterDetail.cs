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
        public int CalculateTotalContentHeight()
        {
            int totalRows = VisualRowCount;
            if (_viewType != GridViewType.Table)
            {
                return _cardLayout.TotalHeight;
            }
            int recordH = GetRecordHeight();
            return (totalRows * recordH) + (_enableMasterDetail ? _expandedMasterRows.Count * _detailRowHeight : 0);
        }

        public event EventHandler<MasterRowGetChildDataEventArgs>? MasterRowGetChildData;
        public event EventHandler<MasterRowExpandingEventArgs>? MasterRowExpanding;
        public event EventHandler<MasterRowCollapsedEventArgs>? MasterRowCollapsed;

        [Category("ZeroUI - MasterDetail")]
        [DefaultValue(false)]
        [Description("Enables in-place hierarchical Master-Detail row expansion.")]
        public bool EnableMasterDetail
        {
            get => _enableMasterDetail;
            set
            {
                if (_enableMasterDetail != value)
                {
                    _enableMasterDetail = value;
                    if (!_enableMasterDetail)
                    {
                        ClearDetailControls();
                        _expandedMasterRows.Clear();
                        MarkExpandedRowsChanged();
                    }
                    UpdateScrollBars();
                    Invalidate();
                }
            }
        }

        [Category("ZeroUI - MasterDetail")]
        [DefaultValue(28)]
        [Description("Width of the master row expansion indicator column.")]
        public int MasterDetailColumnWidth
        {
            get => _masterDetailColumnWidth;
            set
            {
                _masterDetailColumnWidth = Math.Max(16, value);
                UpdateScrollBars();
                Invalidate();
            }
        }

        [Category("ZeroUI - MasterDetail")]
        [DefaultValue(140)]
        [Description("Height in pixels of the expanded detail container.")]
        public int DetailRowHeight
        {
            get => _detailRowHeight;
            set
            {
                _detailRowHeight = Math.Max(40, value);
                if (_expandedMasterRows.Count > 0)
                {
                    UpdateScrollBars();
                    Invalidate();
                }
            }
        }

        public bool IsMasterRowExpanded(int visualRow) => _expandedMasterRows.Contains(visualRow);

        // Sorted snapshot of _expandedMasterRows, rebuilt lazily after every mutation so row/offset
        // lookups are O(log E) binary searches instead of O(E) scans per row.
        private int[] _sortedExpandedRows = Array.Empty<int>();
        private bool _sortedExpandedRowsDirty;

        private void MarkExpandedRowsChanged()
        {
            _sortedExpandedRowsDirty = true;
        }

        private int[] GetSortedExpandedRows()
        {
            if (_sortedExpandedRowsDirty || _sortedExpandedRows.Length != _expandedMasterRows.Count)
            {
                int[] sorted = _expandedMasterRows.Count == 0 ? Array.Empty<int>() : new int[_expandedMasterRows.Count];
                _expandedMasterRows.CopyTo(sorted);
                Array.Sort(sorted);
                _sortedExpandedRows = sorted;
                _sortedExpandedRowsDirty = false;
            }
            return _sortedExpandedRows;
        }

        /// <summary>Returns the number of entries in <paramref name="sorted"/> strictly less than <paramref name="value"/>.</summary>
        private static int LowerBound(int[] sorted, int value)
        {
            int lo = 0;
            int hi = sorted.Length;
            while (lo < hi)
            {
                int mid = lo + ((hi - lo) >> 1);
                if (sorted[mid] < value) lo = mid + 1;
                else hi = mid;
            }
            return lo;
        }

        public int GetExpandedCountBefore(int visualRow)
        {
            if (!_enableMasterDetail || _expandedMasterRows.Count == 0) return 0;
            return LowerBound(GetSortedExpandedRows(), visualRow);
        }

        /// <summary>
        /// Finds the visual row whose band (record plus any expanded detail area) contains the content-space
        /// offset <paramref name="contentY"/>. Runs in O(log E) over the expanded rows. Returns -1 when the offset is
        /// negative or lies past the last row.
        /// </summary>
        private int FindVisualRowAtContentY(int contentY, int totalRows)
        {
            if (contentY < 0 || totalRows <= 0) return -1;

            int recordH = Math.Max(1, GetRecordHeight());
            if (!_enableMasterDetail || _expandedMasterRows.Count == 0)
            {
                int plain = contentY / recordH;
                return plain < totalRows ? plain : -1;
            }

            int detailH = _detailRowHeight;
            int[] expanded = GetSortedExpandedRows();

            // Binary search the number k of expanded rows that end entirely above contentY.
            // Expanded row e_k (0-based rank k) ends at (e_k + 1) * recordH + (k + 1) * detailH.
            int lo = 0;
            int hi = expanded.Length;
            while (lo < hi)
            {
                int mid = lo + ((hi - lo) >> 1);
                long bandEnd = ((long)expanded[mid] + 1) * recordH + ((long)mid + 1) * detailH;
                if (bandEnd <= contentY) lo = mid + 1;
                else hi = mid;
            }

            int k = lo;
            long relative = (long)contentY - (long)k * detailH;
            int row = (int)(relative / recordH);

            // When the offset falls inside the detail area of the k-th expanded row, it belongs to that row.
            if (k < expanded.Length && row > expanded[k])
            {
                row = expanded[k];
            }

            return row >= 0 && row < totalRows ? row : -1;
        }

        public int GetRowY(int visualRow)
        {
            int recordH = GetRecordHeight();
            if (!_enableMasterDetail || _expandedMasterRows.Count == 0)
            {
                return visualRow * recordH;
            }
            return (visualRow * recordH) + (GetExpandedCountBefore(visualRow) * _detailRowHeight);
        }

        public int GetVisualRowAtClientY(int clientY)
        {
            int topOffset = EffectiveHeaderHeight + (_showAutoFilterRow ? _autoFilterRowHeight : 0);
            int footerH = ShowFooter ? _footerHeight : 0;
            if (clientY < topOffset || clientY >= ClientSize.Height - footerH) return -1;

            int relY = clientY - topOffset + _scrollY;
            if (relY < 0) return -1;

            int recordH = GetRecordHeight();
            if (!_enableMasterDetail || _expandedMasterRows.Count == 0)
            {
                int r = relY / recordH;
                return (r >= 0 && r < VisualRowCount) ? r : -1;
            }

            return FindVisualRowAtContentY(relY, VisualRowCount);
        }

        private Control? GetOrCreateDetailControl(int visualRow, int modelRow)
        {
            if (!_detailControls.TryGetValue(visualRow, out var ctrl) || ctrl == null || ctrl.IsDisposed)
            {
                object? masterRowData = null;
                if (_dataSource is IZeroItemSource itemSource)
                {
                    masterRowData = itemSource.GetItem(modelRow);
                }

                var args = new MasterRowGetChildDataEventArgs(visualRow, modelRow, masterRowData);
                MasterRowGetChildData?.Invoke(this, args);

                if (args.ChildControl != null)
                {
                    ctrl = args.ChildControl;
                }
                else if (args.ChildDataSource != null)
                {
                    var childGrid = new ZGrid
                    {
                        DataSource = args.ChildDataSource,
                        RowHeight = Math.Max(20, _rowHeight - 2),
                        HeaderHeight = Math.Max(22, _headerHeight - 4),
                        ViewType = GridViewType.Table,
                        Dock = DockStyle.None
                    };
                    // The child grid owns (and disposes) the reduced-size font allocated for it.
                    childGrid.AdoptOwnedFont(new Font(Font.FontFamily, Math.Max(8f, Font.Size - 1f)));
                    if (args.ChildColumns != null && args.ChildColumns.Count > 0)
                    {
                        childGrid.Columns.Clear();
                        foreach (var c in args.ChildColumns) childGrid.Columns.Add(c);
                    }
                    ctrl = childGrid;
                }

                if (ctrl != null)
                {
                    ctrl.Dock = DockStyle.None;
                    _detailControls[visualRow] = ctrl;
                    if (!Controls.Contains(ctrl))
                    {
                        Controls.Add(ctrl);
                    }
                }
            }
            else
            {
                if (ctrl.Dock != DockStyle.None)
                {
                    ctrl.Dock = DockStyle.None;
                }
            }
            return ctrl;
        }

        public void UpdateDetailControlsLayout()
        {
            if (!_enableMasterDetail || !IsHandleCreated || _isUpdatingDetailLayout) return;
            if (IsUpdating)
            {
                _pendingDetailLayout = true;
                return;
            }

            try
            {
                _isUpdatingDetailLayout = true;

                int topOffset = EffectiveHeaderHeight + (_showAutoFilterRow ? _autoFilterRowHeight : 0);
                int footerH = ShowFooter ? _footerHeight : 0;
                int viewTop = topOffset;
                int viewBottom = ClientSize.Height - footerH;
                int totalWidth = ClientSize.Width;

                var visibleExpandedRows = new HashSet<int>();

                foreach (int visualRow in _expandedMasterRows)
                {
                    if (visualRow < 0 || visualRow >= VisualRowCount) continue;

                    int rowTop = topOffset + GetRowY(visualRow) - _scrollY;
                    int detailY = rowTop + GetRecordHeight();
                    int detailH = _detailRowHeight;

                    // Check if detail row intersects with client viewport
                    if (detailY + detailH > viewTop && detailY < viewBottom)
                    {
                        visibleExpandedRows.Add(visualRow);

                        int modelRow = GetModelRowIndex(visualRow);
                        Control? ctrl = GetOrCreateDetailControl(visualRow, modelRow);

                        if (ctrl != null)
                        {
                            int childX = _masterDetailColumnWidth + 12;
                            int childW = Math.Max(50, totalWidth - childX - 16);
                            int childH = Math.Max(20, detailH - 8);

                            if (ctrl.Dock != DockStyle.None)
                            {
                                ctrl.Dock = DockStyle.None;
                            }

                            Rectangle targetBounds = new Rectangle(childX, detailY + 4, childW, childH);
                            if (ctrl.Bounds != targetBounds)
                            {
                                ctrl.SetBounds(targetBounds.X, targetBounds.Y, targetBounds.Width, targetBounds.Height);
                            }

                            if (!ctrl.Visible)
                            {
                                ctrl.Visible = true;
                            }
                        }
                    }
                }

                // Hide detail controls that are collapsed or scrolled out of view
                foreach (var kvp in _detailControls)
                {
                    if (!visibleExpandedRows.Contains(kvp.Key))
                    {
                        if (kvp.Value != null && kvp.Value.Visible)
                        {
                            kvp.Value.Visible = false;
                        }
                    }
                }
            }
            finally
            {
                _isUpdatingDetailLayout = false;
            }
        }

        public void ClearDetailControls()
        {
            foreach (var kvp in _detailControls)
            {
                if (kvp.Value != null && !kvp.Value.IsDisposed)
                {
                    Controls.Remove(kvp.Value);
                    kvp.Value.Dispose();
                }
            }
            _detailControls.Clear();
        }

        public void ExpandMasterRow(int visualRow)
        {
            if (visualRow >= 0 && visualRow < VisualRowCount)
            {
                int modelRow = GetModelRowIndex(visualRow);
                var args = new MasterRowExpandingEventArgs(visualRow, modelRow);
                MasterRowExpanding?.Invoke(this, args);
                if (args.Cancel) return;

                if (_expandedMasterRows.Add(visualRow))
                {
                    MarkExpandedRowsChanged();
                    UpdateScrollBars();
                    UpdateDetailControlsLayout();
                    Invalidate();
                }
            }
        }

        public void CollapseMasterRow(int visualRow)
        {
            if (_expandedMasterRows.Remove(visualRow))
            {
                MarkExpandedRowsChanged();
                int modelRow = GetModelRowIndex(visualRow);
                if (_detailControls.TryGetValue(visualRow, out var ctrl))
                {
                    ctrl.Visible = false;
                }
                MasterRowCollapsed?.Invoke(this, new MasterRowCollapsedEventArgs(visualRow, modelRow));
                UpdateScrollBars();
                UpdateDetailControlsLayout();
                Invalidate();
            }
        }

        public void ToggleMasterRow(int visualRow)
        {
            if (IsMasterRowExpanded(visualRow)) CollapseMasterRow(visualRow);
            else ExpandMasterRow(visualRow);
        }

        /// <summary>
        /// Gets the underlying domain model instance for the specified visual row index.
        /// Returns null when the data source does not expose item instances.
        /// </summary>
        public object? GetRow(int visualRow)
        {
            if (_dataSource is IZeroItemSource itemSource)
            {
                int modelRow = GetModelRowIndex(visualRow);
                return itemSource.GetItem(modelRow);
            }
            return null;
        }

        /// <summary>
        /// Gets the strongly-typed domain model instance for the specified visual row index.
        /// </summary>
        public T? GetRow<T>(int visualRow) where T : class
        {
            return GetRow(visualRow) as T;
        }

        /// <summary>
        /// Gets the underlying domain model instance of the currently selected row.
        /// Returns null when no row is focused or the data source does not expose item instances.
        /// </summary>
        public object? GetFocusedRow()
        {
            if (_selectedVisualRow < 0) return null;
            return GetRow(_selectedVisualRow);
        }

        /// <summary>
        /// Gets the strongly-typed domain model instance of the currently selected row.
        /// </summary>
        public T? GetFocusedRow<T>() where T : class
        {
            return GetFocusedRow() as T;
        }
    }
}
