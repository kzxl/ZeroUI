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

        public void SelectAllRows()
        {
            _isAllSelected = true;
            _selectedVisualRows.Clear();
            _deselectedVisualRows.Clear();
            if (VisualRowCount > 0) _selectedVisualRow = 0;
            SelectionChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }

        public void ClearRowSelection()
        {
            _isAllSelected = false;
            _selectedVisualRows.Clear();
            _deselectedVisualRows.Clear();
            _selectedVisualRow = -1;
            SelectionChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }

        public bool IsVisualRowSelected(int visualRowIndex)
        {
            if (_selectionMode != ZeroGridSelectionMode.MultiRow)
            {
                return visualRowIndex == _selectedVisualRow;
            }
            if (_isAllSelected)
            {
                return !_deselectedVisualRows.Contains(visualRowIndex);
            }
            return _selectedVisualRows.Contains(visualRowIndex);
        }

        public int SelectedRowCount => _isAllSelected
            ? Math.Max(0, VisualRowCount - _deselectedVisualRows.Count)
            : _selectedVisualRows.Count;


        public void UpdateScrollBars()
        {
            NotifyRowCountIfChanged();
            if (!IsHandleCreated) return;
            if (IsUpdating)
            {
                _pendingScrollBarUpdate = true;
                return;
            }

            int clientW = ClientSize.Width;
            int totalRows = VisualRowCount;

            if (_viewType != GridViewType.Table)
            {
                _cardLayout.UpdateLayout(clientW, totalRows);
                int cardClientH = ClientSize.Height;
                SCROLLINFO siCardV = new SCROLLINFO
                {
                    cbSize = (uint)Marshal.SizeOf(typeof(SCROLLINFO)),
                    fMask = NativeMethods.SIF_RANGE | NativeMethods.SIF_PAGE | NativeMethods.SIF_POS,
                    nMin = 0,
                    nMax = Math.Max(0, _cardLayout.TotalHeight),
                    nPage = (uint)Math.Max(0, cardClientH),
                    nPos = _scrollY
                };
                NativeMethods.SetScrollInfo(Handle, NativeMethods.SB_VERT, ref siCardV, true);

                SCROLLINFO siCardH = new SCROLLINFO
                {
                    cbSize = (uint)Marshal.SizeOf(typeof(SCROLLINFO)),
                    fMask = NativeMethods.SIF_RANGE | NativeMethods.SIF_PAGE | NativeMethods.SIF_POS,
                    nMin = 0,
                    nMax = 0,
                    nPage = (uint)clientW,
                    nPos = 0
                };
                NativeMethods.SetScrollInfo(Handle, NativeMethods.SB_HORZ, ref siCardH, true);
                return;
            }

            int topOffset = EffectiveHeaderHeight + (_showAutoFilterRow ? _autoFilterRowHeight : 0);
            int footerH = ShowFooter ? _footerHeight : 0;
            int clientH = ClientSize.Height - topOffset - footerH - GetNewItemRowBandHeight();
            int totalH = CalculateTotalContentHeight();
            int pinnedW = GetPinnedColumnsWidth();
            int unpinnedW = GetUnpinnedColumnsWidth();
            int scrollableW = Math.Max(0, clientW - pinnedW);

            // Vertical Scroll
            SCROLLINFO siV = new SCROLLINFO
            {
                cbSize = (uint)Marshal.SizeOf(typeof(SCROLLINFO)),
                fMask = NativeMethods.SIF_RANGE | NativeMethods.SIF_PAGE | NativeMethods.SIF_POS,
                nMin = 0,
                nMax = Math.Max(0, totalH),
                nPage = (uint)Math.Max(0, clientH),
                nPos = _scrollY
            };
            NativeMethods.SetScrollInfo(Handle, NativeMethods.SB_VERT, ref siV, true);

            // Horizontal Scroll
            SCROLLINFO siH = new SCROLLINFO
            {
                cbSize = (uint)Marshal.SizeOf(typeof(SCROLLINFO)),
                fMask = NativeMethods.SIF_RANGE | NativeMethods.SIF_PAGE | NativeMethods.SIF_POS,
                nMin = 0,
                nMax = Math.Max(0, unpinnedW),
                nPage = (uint)Math.Max(0, scrollableW),
                nPos = _scrollX
            };
            NativeMethods.SetScrollInfo(Handle, NativeMethods.SB_HORZ, ref siH, true);
        }

        protected override void WndProc(ref Message m)
        {
            switch (m.Msg)
            {
                case NativeMethods.WM_ERASEBKGND:
                    m.Result = (IntPtr)1; // Prevent background erasing
                    return;

                case NativeMethods.WM_VSCROLL:
                    HandleVScroll(m.WParam);
                    return;

                case NativeMethods.WM_HSCROLL:
                    HandleHScroll(m.WParam);
                    return;

                case NativeMethods.WM_MOUSEWHEEL:
                    HandleMouseWheel(m.WParam);
                    return;

                case NativeMethods.WM_SIZE:
                    base.WndProc(ref m);
                    UpdateScrollBars();
                    UpdateDetailControlsLayout();
                    Invalidate();
                    return;

                case NativeMethods.WM_SETCURSOR:
                    if (_isResizingColumn)
                    {
                        Cursor.Current = Cursors.VSplit;
                        m.Result = (IntPtr)1;
                        return;
                    }
                    break;
            }

            base.WndProc(ref m);
        }

        private void HandleVScroll(IntPtr wParam)
        {
            int action = unchecked((short)(long)wParam);
            int footerH = ShowFooter ? _footerHeight : 0;
            int totalH = CalculateTotalContentHeight();
            int effHeaderH = EffectiveHeaderHeight;
            int maxScroll = Math.Max(0, totalH - (ClientSize.Height - effHeaderH - footerH));

            switch (action)
            {
                case NativeMethods.SB_LINEUP:
                    _scrollY = Math.Max(0, _scrollY - _rowHeight);
                    break;
                case NativeMethods.SB_LINEDOWN:
                    _scrollY = Math.Min(maxScroll, _scrollY + _rowHeight);
                    break;
                case NativeMethods.SB_PAGEUP:
                    _scrollY = Math.Max(0, _scrollY - (ClientSize.Height - effHeaderH - footerH));
                    break;
                case NativeMethods.SB_PAGEDOWN:
                    _scrollY = Math.Min(maxScroll, _scrollY + (ClientSize.Height - effHeaderH - footerH));
                    break;
                case NativeMethods.SB_THUMBTRACK:
                case NativeMethods.SB_THUMBPOSITION:
                    SCROLLINFO si = new SCROLLINFO
                    {
                        cbSize = (uint)Marshal.SizeOf(typeof(SCROLLINFO)),
                        fMask = NativeMethods.SIF_TRACKPOS
                    };
                    if (NativeMethods.GetScrollInfo(Handle, NativeMethods.SB_VERT, ref si))
                    {
                        _scrollY = Math.Max(0, Math.Min(maxScroll, si.nTrackPos));
                    }
                    break;
            }

            UpdateScrollBars();
            if (_isEditing) UpdateInPlaceEditorBounds();
            UpdateDetailControlsLayout();
            Invalidate();
        }

        private void HandleHScroll(IntPtr wParam)
        {
            int action = unchecked((short)(long)wParam);
            int unpinnedW = GetUnpinnedColumnsWidth();
            int pinnedW = GetPinnedColumnsWidth();
            int scrollableW = Math.Max(0, ClientSize.Width - pinnedW);
            int maxScroll = Math.Max(0, unpinnedW - scrollableW);

            switch (action)
            {
                case NativeMethods.SB_LINEUP:
                    _scrollX = Math.Max(0, _scrollX - 20);
                    break;
                case NativeMethods.SB_LINEDOWN:
                    _scrollX = Math.Min(maxScroll, _scrollX + 20);
                    break;
                case NativeMethods.SB_PAGEUP:
                    _scrollX = Math.Max(0, _scrollX - scrollableW);
                    break;
                case NativeMethods.SB_PAGEDOWN:
                    _scrollX = Math.Min(maxScroll, _scrollX + scrollableW);
                    break;
                case NativeMethods.SB_THUMBTRACK:
                case NativeMethods.SB_THUMBPOSITION:
                    SCROLLINFO si = new SCROLLINFO
                    {
                        cbSize = (uint)Marshal.SizeOf(typeof(SCROLLINFO)),
                        fMask = NativeMethods.SIF_TRACKPOS
                    };
                    if (NativeMethods.GetScrollInfo(Handle, NativeMethods.SB_HORZ, ref si))
                    {
                        _scrollX = Math.Max(0, Math.Min(maxScroll, si.nTrackPos));
                    }
                    break;
            }

            UpdateScrollBars();
            if (_isEditing) UpdateInPlaceEditorBounds();
            UpdateDetailControlsLayout();
            Invalidate();
        }

        private void HandleMouseWheel(IntPtr wParam)
        {
            int delta = unchecked((short)((long)wParam >> 16));
            int scrollDelta = (delta / 120) * (_rowHeight * 3);

            if (_enableAdaptiveHighRefresh)
            {
                Interlocked.Add(ref _pendingScrollDeltaY, scrollDelta);
                _hasPendingScroll = true;
                EnsureClockSubscribed();
                return;
            }

            int footerH = ShowFooter ? _footerHeight : 0;
            int totalH = CalculateTotalContentHeight();
            int effHeaderH = EffectiveHeaderHeight;
            int maxScroll = (_viewType != GridViewType.Table)
                ? Math.Max(0, _cardLayout.TotalHeight - ClientSize.Height)
                : Math.Max(0, totalH - (ClientSize.Height - effHeaderH - footerH));

            _scrollY = Math.Max(0, Math.Min(maxScroll, _scrollY - scrollDelta));
            UpdateScrollBars();
            if (_isEditing) UpdateInPlaceEditorBounds();
            UpdateDetailControlsLayout();
            Invalidate();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void EnsureClockSubscribed()
        {
            if (!_isClockSubscribed)
            {
                _isClockSubscribed = true;
                _idleScrollFrames = 0;
                ZeroAnimationClock.Subscribe((IAnimationFrameListener)this);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void RemoveClockSubscribed()
        {
            if (_isClockSubscribed)
            {
                _isClockSubscribed = false;
                ZeroAnimationClock.Unsubscribe((IAnimationFrameListener)this);
            }
        }

        void IAnimationFrameListener.OnAnimationFrame(double deltaSeconds, long frameCount)
        {
            if (IsDisposed || !IsHandleCreated)
            {
                RemoveClockSubscribed();
                return;
            }

            if (InvokeRequired)
            {
                BeginInvoke(_flushScrollConflationAction);
                return;
            }

            FlushScrollConflation();
        }

        private void FlushScrollConflation()
        {
            if (!_hasPendingScroll)
            {
                _idleScrollFrames++;
                if (_idleScrollFrames > 2)
                {
                    RemoveClockSubscribed();
                }
                return;
            }

            int dy = Interlocked.Exchange(ref _pendingScrollDeltaY, 0);
            int dx = Interlocked.Exchange(ref _pendingScrollDeltaX, 0);
            _hasPendingScroll = false;
            _idleScrollFrames = 0;

            bool scrolled = false;

            if (dy != 0)
            {
                int footerH = ShowFooter ? _footerHeight : 0;
                int totalH = CalculateTotalContentHeight();
                int effHeaderH = EffectiveHeaderHeight;
                int maxScrollY = (_viewType != GridViewType.Table)
                    ? Math.Max(0, _cardLayout.TotalHeight - ClientSize.Height)
                    : Math.Max(0, totalH - (ClientSize.Height - effHeaderH - footerH));

                int targetY = Math.Max(0, Math.Min(maxScrollY, _scrollY - dy));
                if (targetY != _scrollY)
                {
                    _scrollY = targetY;
                    scrolled = true;
                }
            }

            if (dx != 0)
            {
                int unpinnedW = GetUnpinnedColumnsWidth();
                int pinnedW = GetPinnedColumnsWidth();
                int scrollableW = Math.Max(0, ClientSize.Width - pinnedW);
                int maxScrollX = Math.Max(0, unpinnedW - scrollableW);

                int targetX = Math.Max(0, Math.Min(maxScrollX, _scrollX - dx));
                if (targetX != _scrollX)
                {
                    _scrollX = targetX;
                    scrolled = true;
                }
            }

            if (scrolled)
            {
                UpdateScrollBars();
                if (_isEditing) UpdateInPlaceEditorBounds();
                UpdateDetailControlsLayout();
                Invalidate();
            }
        }

        /// <summary>
        /// Invalidates only the specified cell's bounding rectangle instead of the entire grid.
        /// Dramatically reduces rendering overhead during real-time cell telemetry updates.
        /// </summary>
        public void InvalidateCell(int visualRow, int columnIndex)
        {
            if (visualRow < 0 || visualRow >= VisualRowCount || columnIndex < 0 || columnIndex >= _columns.Count) return;
            if (!_columns[columnIndex].IsVisible) return;

            int topOffset = EffectiveHeaderHeight + (_showAutoFilterRow ? _autoFilterRowHeight : 0);
            int rowY = topOffset + GetRowY(visualRow) - _scrollY;
            int footerH = ShowFooter ? _footerHeight : 0;
            int clientDataHeight = Math.Max(0, ClientSize.Height - topOffset - footerH);

            int recordH = GetRecordHeight();
            if (rowY + recordH <= topOffset || rowY >= topOffset + clientDataHeight) return;

            Rectangle cellRect = GetBandAwareCellRectangle(visualRow, columnIndex);
            if (cellRect.Width <= 0 || cellRect.Height <= 0) return;

            int pinnedW = GetPinnedColumnsWidth();
            if (!_columns[columnIndex].IsPinned)
            {
                int left = Math.Max(pinnedW, cellRect.Left);
                int right = Math.Min(ClientSize.Width, cellRect.Right);
                if (right <= left) return;
                cellRect = new Rectangle(left, cellRect.Top, right - left, cellRect.Height);
            }

            DeferOrInvalidate(cellRect);
        }

        /// <summary>
        /// Invalidates only the specified visual row's bounding rectangle.
        /// </summary>
        public void InvalidateRow(int visualRow)
        {
            if (visualRow < 0 || visualRow >= VisualRowCount) return;

            int topOffset = EffectiveHeaderHeight + (_showAutoFilterRow ? _autoFilterRowHeight : 0);
            int rowY = topOffset + GetRowY(visualRow) - _scrollY;
            int totalRowH = GetRecordHeight() + (IsMasterRowExpanded(visualRow) ? _detailRowHeight : 0);
            int footerH = ShowFooter ? _footerHeight : 0;
            int clientDataHeight = Math.Max(0, ClientSize.Height - topOffset - footerH);

            if (rowY + totalRowH <= topOffset || rowY >= topOffset + clientDataHeight) return;

            Rectangle rowRect = new Rectangle(0, rowY, ClientSize.Width, totalRowH);
            DeferOrInvalidate(rowRect);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();

            if (TryActivateNewItemRowAt(e.Location))
                return;

            if (_viewType != GridViewType.Table)
            {
                int hitCard = _cardLayout.HitTest(e.X, e.Y, _scrollY, VisualRowCount);
                if (hitCard >= 0)
                {
                    SelectedVisualRow = hitCard;
                }
                return;
            }

            int effHeaderH = EffectiveHeaderHeight;
            int footerH = ShowFooter ? _footerHeight : 0;
            int pinnedOffset = (_enableMasterDetail ? _masterDetailColumnWidth : 0) + (_showCheckBoxSelectorColumn ? CheckBoxColWidth : 0);
            int autoFilterH = _showAutoFilterRow ? _autoFilterRowHeight : 0;

            if (e.Button == MouseButtons.Left)
            {
                if (_enableMasterDetail && e.X < _masterDetailColumnWidth)
                {
                    int clickedRow = GetVisualRowAtClientY(e.Y);
                    if (clickedRow >= 0 && clickedRow < VisualRowCount)
                    {
                        int rowTop = effHeaderH + autoFilterH + GetRowY(clickedRow) - _scrollY;
                        if (e.Y >= rowTop && e.Y < rowTop + _rowHeight)
                        {
                            if (_isEditing) CommitEdit();
                            ToggleMasterRow(clickedRow);
                            return;
                        }
                    }
                }
                var hit = SpatialHitTester.HitTest(
                    e.X,
                    e.Y,
                    effHeaderH,
                    _rowHeight,
                    _scrollX,
                    _scrollY,
                    GetVisibleColumnWidths(),
                    GetColumnPinnedFlags(),
                    _columns.Count,
                    VisualRowCount,
                    footerH,
                    ClientSize.Height,
                    pinnedOffset,
                    autoFilterH);

                if (hit.Region == HitRegion.AutoFilterRow && hit.ColumnIndex >= 0 && hit.ColumnIndex < _columns.Count)
                {
                    if (_isEditing) CommitEdit();
                    StartAutoFilterEdit(hit.ColumnIndex);
                    return;
                }

                if (hit.Region == HitRegion.RowIndicator)
                {
                    if (_isEditing) CommitEdit();
                    if (hit.RowIndex == -1)
                    {
                        // Header checkbox clicked: toggle all
                        int totalRows = VisualRowCount;
                        int selCount = SelectedRowCount;
                        if (selCount == totalRows && totalRows > 0)
                        {
                            ClearRowSelection();
                        }
                        else
                        {
                            SelectAllRows();
                        }
                    }
                    else
                    {
                        // Row checkbox clicked: toggle row
                        int r = hit.RowIndex;
                        if (_isAllSelected)
                        {
                            if (_deselectedVisualRows.Contains(r))
                                _deselectedVisualRows.Remove(r);
                            else
                                _deselectedVisualRows.Add(r);
                        }
                        else
                        {
                            if (_selectedVisualRows.Contains(r))
                                _selectedVisualRows.Remove(r);
                            else
                                _selectedVisualRows.Add(r);
                        }
                        _selectedVisualRow = r;
                        SelectionChanged?.Invoke(this, EventArgs.Empty);
                        Invalidate();
                    }
                    return;
                }

                if (hit.Region == HitRegion.ColumnResizeGrip)
                {
                    _isResizingColumn = true;
                    _resizingColIndex = hit.ResizeColumnIndex;
                    _resizeStartX = e.X;
                    _resizeStartWidth = _columns[_resizingColIndex].Width;
                    Capture = true;
                    Cursor = Cursors.VSplit;
                }
                else if (hit.Region == HitRegion.Header)
                {
                    if (_isEditing) CommitEdit();
                    if (_allowColumnReordering)
                    {
                        _potentialDragColIndex = hit.ColumnIndex;
                        _dragStartPoint = e.Location;
                    }
                    else
                    {
                        OnHeaderClicked(hit.ColumnIndex);
                    }
                }
                else if (hit.Region == HitRegion.Cell)
                {
                    if (_groupedMap.HasGrouping && hit.RowIndex < _groupedMap.ActiveCount && _groupedMap[hit.RowIndex].IsGroup)
                    {
                        _groupedMap.ToggleGroup(hit.RowIndex);
                        UpdateScrollBars();
                        Invalidate();
                        return;
                    }

                    if (_isEditing && (_editingVisualRow != hit.RowIndex || _editingColIndex != hit.ColumnIndex))
                    {
                        CommitEdit();
                    }

                    if (_columns[hit.ColumnIndex].ColumnType == GridColumnType.Boolean && !_columns[hit.ColumnIndex].ReadOnly)
                    {
                        ToggleBooleanCell(hit.RowIndex, hit.ColumnIndex);
                    }

                    if (_selectionMode == ZeroGridSelectionMode.Block)
                    {
                        _isSelectingBlock = true;
                        _selectedBlock = new CellRange(hit.RowIndex, hit.RowIndex, hit.ColumnIndex, hit.ColumnIndex);
                        _selectedVisualRow = hit.RowIndex;
                        _isAllSelected = false;
                        _deselectedVisualRows.Clear();
                        _selectedVisualRows.Clear();
                        _selectedVisualRows.Add(hit.RowIndex);
                        Capture = true;
                        SelectionChanged?.Invoke(this, EventArgs.Empty);
                        Invalidate();
                        return;
                    }

                    if (_selectionMode == ZeroGridSelectionMode.MultiRow)
                    {
                        if ((ModifierKeys & Keys.Control) != 0)
                        {
                            if (_isAllSelected)
                            {
                                if (_deselectedVisualRows.Contains(hit.RowIndex))
                                    _deselectedVisualRows.Remove(hit.RowIndex);
                                else
                                    _deselectedVisualRows.Add(hit.RowIndex);
                            }
                            else
                            {
                                if (_selectedVisualRows.Contains(hit.RowIndex))
                                    _selectedVisualRows.Remove(hit.RowIndex);
                                else
                                    _selectedVisualRows.Add(hit.RowIndex);
                            }
                            _selectedVisualRow = hit.RowIndex;
                        }
                        else if ((ModifierKeys & Keys.Shift) != 0 && _selectedVisualRow >= 0)
                        {
                            _isAllSelected = false;
                            _deselectedVisualRows.Clear();
                            _selectedVisualRows.Clear();
                            int minR = Math.Min(_selectedVisualRow, hit.RowIndex);
                            int maxR = Math.Max(_selectedVisualRow, hit.RowIndex);
                            for (int r = minR; r <= maxR; r++) _selectedVisualRows.Add(r);
                        }
                        else
                        {
                            _isAllSelected = false;
                            _deselectedVisualRows.Clear();
                            _selectedVisualRows.Clear();
                            _selectedVisualRows.Add(hit.RowIndex);
                            _selectedVisualRow = hit.RowIndex;
                        }
                    }
                    else
                    {
                        _isAllSelected = false;
                        _deselectedVisualRows.Clear();
                        _selectedVisualRows.Clear();
                        _selectedVisualRows.Add(hit.RowIndex);
                        SelectedVisualRow = hit.RowIndex;
                    }
                    SelectionChanged?.Invoke(this, EventArgs.Empty);
                    Invalidate();
                }
            }
            else if (e.Button == MouseButtons.Right)
            {
                var hit = SpatialHitTester.HitTest(
                    e.X,
                    e.Y,
                    effHeaderH,
                    _rowHeight,
                    _scrollX,
                    _scrollY,
                    GetVisibleColumnWidths(),
                    GetColumnPinnedFlags(),
                    _columns.Count,
                    _rowIndexMap.ActiveCount,
                    footerH,
                    ClientSize.Height,
                    pinnedOffset,
                    autoFilterH);

                if (hit.Region == HitRegion.Header)
                {
                    ShowHeaderContextMenu(hit.ColumnIndex, e.Location);
                }
            }
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (e.Button == MouseButtons.Left)
            {
                int effHeaderH = EffectiveHeaderHeight;
                int footerH = ShowFooter ? _footerHeight : 0;
                int pinnedOffset = (_enableMasterDetail ? _masterDetailColumnWidth : 0) + (_showCheckBoxSelectorColumn ? CheckBoxColWidth : 0);
                int autoFilterH = _showAutoFilterRow ? _autoFilterRowHeight : 0;
                var hit = SpatialHitTester.HitTest(
                    e.X,
                    e.Y,
                    effHeaderH,
                    _rowHeight,
                    _scrollX,
                    _scrollY,
                    GetVisibleColumnWidths(),
                    GetColumnPinnedFlags(),
                    _columns.Count,
                    _rowIndexMap.ActiveCount,
                    footerH,
                    ClientSize.Height,
                    pinnedOffset,
                    autoFilterH);

                if (hit.Region == HitRegion.ColumnResizeGrip && hit.ResizeColumnIndex >= 0 && hit.ResizeColumnIndex < _columns.Count)
                {
                    BestFitColumn(hit.ResizeColumnIndex);
                    return;
                }

                if (hit.Region == HitRegion.Cell)
                {
                    if (_allowCellEditing)
                    {
                        StartEdit(hit.RowIndex, hit.ColumnIndex);
                    }
                }
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            int effHeaderH = EffectiveHeaderHeight;
            int footerH = ShowFooter ? _footerHeight : 0;
            int pinnedOffset = (_enableMasterDetail ? _masterDetailColumnWidth : 0) + (_showCheckBoxSelectorColumn ? CheckBoxColWidth : 0);
            int autoFilterH = _showAutoFilterRow ? _autoFilterRowHeight : 0;

            if (_isSelectingBlock && e.Button == MouseButtons.Left)
            {
                var blockHit = SpatialHitTester.HitTest(
                    e.X,
                    e.Y,
                    effHeaderH,
                    _rowHeight,
                    _scrollX,
                    _scrollY,
                    GetVisibleColumnWidths(),
                    GetColumnPinnedFlags(),
                    _columns.Count,
                    VisualRowCount,
                    footerH,
                    ClientSize.Height,
                    pinnedOffset,
                    autoFilterH);

                if (blockHit.Region == HitRegion.Cell && blockHit.RowIndex >= 0 && blockHit.ColumnIndex >= 0)
                {
                    int anchorRow = _selectedVisualRow >= 0 ? _selectedVisualRow : blockHit.RowIndex;
                    int anchorCol = _selectedBlock.IsEmpty ? blockHit.ColumnIndex : _selectedBlock.LeftColumn;
                    int top = Math.Min(anchorRow, blockHit.RowIndex);
                    int bottom = Math.Max(anchorRow, blockHit.RowIndex);
                    int left = Math.Min(anchorCol, blockHit.ColumnIndex);
                    int right = Math.Max(anchorCol, blockHit.ColumnIndex);
                    var newRange = new CellRange(top, bottom, left, right);
                    if (!_selectedBlock.Equals(newRange))
                    {
                        _selectedBlock = newRange;
                        Invalidate();
                    }
                }
                return;
            }

            if (_allowColumnReordering && e.Button == MouseButtons.Left && _potentialDragColIndex >= 0 && !_isResizingColumn)
            {
                if (!_isDraggingColumn && (Math.Abs(e.X - _dragStartPoint.X) > 6 || Math.Abs(e.Y - _dragStartPoint.Y) > 6))
                {
                    BeginColumnDrag(_potentialDragColIndex, PointToScreen(e.Location));
                    Capture = true;
                }

                if (_isDraggingColumn)
                {
                    UpdateColumnDrag(PointToScreen(e.Location));
                    return;
                }
            }

            if (_isResizingColumn && _resizingColIndex >= 0 && _resizingColIndex < _columns.Count)
            {
                int delta = e.X - _resizeStartX;
                int newWidth = Math.Max(_columns[_resizingColIndex].MinWidth, _resizeStartWidth + delta);
                _columns[_resizingColIndex].Width = newWidth;
                UpdateScrollBars();
                if (_isEditing) UpdateInPlaceEditorBounds();
                Invalidate();
                return;
            }

            var hit = SpatialHitTester.HitTest(
                e.X,
                e.Y,
                effHeaderH,
                _rowHeight,
                _scrollX,
                _scrollY,
                GetVisibleColumnWidths(),
                GetColumnPinnedFlags(),
                _columns.Count,
                _rowIndexMap.ActiveCount,
                footerH,
                ClientSize.Height,
                pinnedOffset,
                autoFilterH);

            if (hit.Region == HitRegion.ColumnResizeGrip)
            {
                Cursor = Cursors.VSplit;
            }
            else if (hit.Region == HitRegion.RowIndicator)
            {
                Cursor = Cursors.Hand;
            }
            else
            {
                Cursor = Cursors.Default;
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);

            if (_isSelectingBlock)
            {
                _isSelectingBlock = false;
                Capture = false;
            }

            if (_isResizingColumn)
            {
                _isResizingColumn = false;
                _resizingColIndex = -1;
                Capture = false;
                Cursor = Cursors.Default;
            }

            if (_isDraggingColumn && !_isExternalColumnDrag)
            {
                CompleteColumnDrag(PointToScreen(e.Location));
                Capture = false;
            }
            else if (_potentialDragColIndex >= 0)
            {
                OnHeaderClicked(_potentialDragColIndex);
                _potentialDragColIndex = -1;
            }
        }

        public void BeginColumnDrag(int columnIndex, Point screenPoint)
        {
            if (columnIndex < 0 || columnIndex >= _columns.Count)
                return;

            _isDraggingColumn = true;
            _isExternalColumnDrag = false;
            _potentialDragColIndex = columnIndex;
            _dragSourceColumn = _columns[columnIndex];
            _dragTargetColIndex = columnIndex;
            _dragAction = GridColumnDragAction.Reorder;
            UpdateColumnDrag(screenPoint);
        }

        public void BeginExternalColumnDrag(ZeroColumn column, Point screenPoint)
        {
            if (column == null)
                return;

            _isDraggingColumn = true;
            _isExternalColumnDrag = true;
            _potentialDragColIndex = -1;
            _dragSourceColumn = column;
            _dragTargetColIndex = -1;
            _dragAction = GridColumnDragAction.None;
            UpdateColumnDrag(screenPoint);
        }

        public void UpdateColumnDrag(Point screenPoint)
        {
            if (!_isDraggingColumn || _dragSourceColumn == null)
                return;

            int visibleCount = CountVisibleColumns();
            bool canHide = _allowColumnHiding && !_isExternalColumnDrag && visibleCount > 1;
            bool overChooser = _columnChooser != null && _columnChooser.Visible && _columnChooser.Bounds.Contains(screenPoint);

            if (overChooser)
            {
                _dragTargetColIndex = -1;
                if (canHide)
                {
                    _dragAction = GridColumnDragAction.Hide;
                    _dragStatusText = "Drop into Column Chooser to hide";
                    _columnChooser!.SetDropHighlight(true, _dragSourceColumn.HeaderText);
                    Cursor = Cursors.No;
                }
                else
                {
                    _dragAction = GridColumnDragAction.None;
                    _dragStatusText = _isExternalColumnDrag
                        ? "Drag onto grid header to restore"
                        : "Cannot hide last visible column";
                    _columnChooser!.SetDropHighlight(false, null);
                    Cursor = Cursors.Default;
                }
            }
            else
            {
                _columnChooser?.SetDropHighlight(false, null);
                Point clientPt = PointToClient(screenPoint);
                int effHeaderH = EffectiveHeaderHeight;
                int maxHeaderDropY = _isExternalColumnDrag ? ClientSize.Height : (effHeaderH + 44);
                bool insideDropBand = clientPt.X >= 0 && clientPt.X <= ClientSize.Width &&
                                      clientPt.Y >= -24 && clientPt.Y <= maxHeaderDropY;

                if (insideDropBand && (_allowColumnReordering || _isExternalColumnDrag))
                {
                    _dragTargetColIndex = HitTestColumnDropTarget(clientPt.X, out _dragTargetIsPinnedZone);
                    _dragAction = _isExternalColumnDrag ? GridColumnDragAction.Restore : GridColumnDragAction.Reorder;
                    _dragStatusText = BuildColumnDragStatusText(_dragAction, _dragTargetColIndex);
                    Cursor = Cursors.SizeWE;
                }
                else if (canHide)
                {
                    _dragTargetColIndex = -1;
                    _dragAction = GridColumnDragAction.Hide;
                    _dragStatusText = "Release to hide column";
                    Cursor = Cursors.No;
                }
                else
                {
                    _dragTargetColIndex = -1;
                    _dragAction = GridColumnDragAction.None;
                    _dragStatusText = _isExternalColumnDrag ? "Release over grid to restore" : "Outside drop target";
                    Cursor = Cursors.Default;
                }
            }

            if (IsHandleCreated && Visible)
            {
                _dragAdorner ??= new ColumnDragAdornerForm();
                _dragAdorner.UpdateFeedback(_dragSourceColumn.HeaderText, _dragAction, _dragStatusText, screenPoint);
            }

            Invalidate();
        }

        public void UpdateExternalColumnDrag(Point screenPoint) => UpdateColumnDrag(screenPoint);

        public void CompleteColumnDrag(Point screenPoint)
        {
            if (!_isDraggingColumn || _dragSourceColumn == null)
                return;

            UpdateColumnDrag(screenPoint);

            var action = _dragAction;
            var sourceCol = _dragSourceColumn;
            int dropTarget = _dragTargetColIndex;
            bool dropPinned = _dragTargetIsPinnedZone;

            if (action == GridColumnDragAction.Hide && _allowColumnHiding && CountVisibleColumns() > 1)
            {
                sourceCol.IsVisible = false;
                UpdateScrollBars();
                Invalidate();
                _columnChooser?.RefreshColumns();
            }
            else if ((action == GridColumnDragAction.Reorder || action == GridColumnDragAction.Restore) && dropTarget >= 0)
            {
                int sourceIndex = _columns.IndexOf(sourceCol);
                if (sourceIndex >= 0)
                {
                    sourceCol.IsVisible = true;
                    if (HasPinnedColumns())
                    {
                        sourceCol.IsPinned = dropPinned;
                    }
                    int adjusted = GridColumnReorderMath.ComputeAdjustedInsertIndex(sourceIndex, dropTarget, _columns.Count);
                    if (adjusted != sourceIndex)
                    {
                        _columns.RemoveAt(sourceIndex);
                        _columns.Insert(Math.Max(0, Math.Min(_columns.Count, adjusted)), sourceCol);
                    }
                    UpdateScrollBars();
                    Invalidate();
                    _columnChooser?.RefreshColumns();
                }
            }

            ResetColumnDragState();
        }

        public void CompleteExternalColumnDrag(Point screenPoint) => CompleteColumnDrag(screenPoint);

        public void CancelColumnDrag()
        {
            if (!_isDraggingColumn)
                return;
            ResetColumnDragState();
            Invalidate();
        }

        private void ResetColumnDragState()
        {
            _isDraggingColumn = false;
            _isExternalColumnDrag = false;
            _potentialDragColIndex = -1;
            _dragTargetColIndex = -1;
            _dragTargetIsPinnedZone = false;
            _dragSourceColumn = null;
            _dragAction = GridColumnDragAction.None;
            _dragStatusText = string.Empty;
            _columnChooser?.SetDropHighlight(false, null);
            _dragAdorner?.Hide();
            Cursor = Cursors.Default;
        }

        private int CountVisibleColumns()
        {
            int count = 0;
            for (int i = 0; i < _columns.Count; i++)
            {
                if (_columns[i].IsVisible) count++;
            }
            return count;
        }

        private bool HasPinnedColumns()
        {
            for (int i = 0; i < _columns.Count; i++)
            {
                if (_columns[i].IsVisible && _columns[i].IsPinned) return true;
            }
            return false;
        }

        private string BuildColumnDragStatusText(GridColumnDragAction action, int insertBeforeIndex)
        {
            string verb = action == GridColumnDragAction.Restore ? "Insert" : "Move";
            for (int i = insertBeforeIndex; i < _columns.Count; i++)
            {
                if (_columns[i].IsVisible && !ReferenceEquals(_columns[i], _dragSourceColumn))
                {
                    return $"{verb} before '{_columns[i].HeaderText}'";
                }
            }
            return $"{verb} to end";
        }


        protected virtual void ShowHeaderContextMenu(int columnIndex, Point location)
        {
            if (columnIndex < 0 || columnIndex >= _columns.Count || _dataSource == null) return;
            var col = _columns[columnIndex];

            var menu = new ContextMenuStrip
            {
                Renderer = new ZeroMenuRenderer(),
                ShowImageMargin = false,
                Font = new Font("Segoe UI", 9.5f)
            };

            // 1. Sort Ascending
            var itemAsc = new ToolStripMenuItem("▲  Sort Ascending", null, (s, e) =>
            {
                _ = SortColumnAsync(columnIndex, SortDirection.Ascending);
            })
            {
                Checked = col.SortOrder == SortDirection.Ascending
            };

            // 2. Sort Descending
            var itemDesc = new ToolStripMenuItem("▼  Sort Descending", null, (s, e) =>
            {
                _ = SortColumnAsync(columnIndex, SortDirection.Descending);
            })
            {
                Checked = col.SortOrder == SortDirection.Descending
            };

            // 3. Clear Sort
            var itemClear = new ToolStripMenuItem("✕  Clear Sorting", null, (s, e) =>
            {
                _ = SortColumnAsync(columnIndex, SortDirection.None);
            })
            {
                Enabled = col.SortOrder != SortDirection.None
            };

            menu.Items.Add(itemAsc);
            menu.Items.Add(itemDesc);
            menu.Items.Add(itemClear);
            menu.Items.Add(new ToolStripSeparator());

            // 4. Auto-fit Width
            var itemFit = new ToolStripMenuItem("↔  Best Fit Column", null, (s, e) =>
            {
                AutoFitColumnWidth(columnIndex);
            });
            var itemFitAll = new ToolStripMenuItem("⇹  Best Fit All Columns", null, (s, e) =>
            {
                AutoFitAllColumns();
            });
            menu.Items.Add(itemFit);
            menu.Items.Add(itemFitAll);

            // 5. Alignment Submenu
            var itemAlign = new ToolStripMenuItem("⬌  Alignment");
            var alignLeft = new ToolStripMenuItem("⬅  Left", null, (s, e) => { col.Alignment = CellAlignment.Left; Invalidate(); })
            {
                Checked = col.Alignment == CellAlignment.Left
            };
            var alignCenter = new ToolStripMenuItem("⬌  Center", null, (s, e) => { col.Alignment = CellAlignment.Center; Invalidate(); })
            {
                Checked = col.Alignment == CellAlignment.Center
            };
            var alignRight = new ToolStripMenuItem("➡  Right", null, (s, e) => { col.Alignment = CellAlignment.Right; Invalidate(); })
            {
                Checked = col.Alignment == CellAlignment.Right
            };
            itemAlign.DropDownItems.Add(alignLeft);
            itemAlign.DropDownItems.Add(alignCenter);
            itemAlign.DropDownItems.Add(alignRight);
            menu.Items.Add(itemAlign);

            menu.Items.Add(new ToolStripSeparator());

            // 6. Hide Column
            var itemHide = new ToolStripMenuItem($"Hide '{col.HeaderText}'", null, (s, e) =>
            {
                if (CountVisibleColumns() <= 1) return;
                col.IsVisible = false;
                UpdateScrollBars();
                Invalidate();
                _columnChooser?.RefreshColumns();
            })
            {
                Enabled = _allowColumnHiding && CountVisibleColumns() > 1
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
                var itemShowAll = new ToolStripMenuItem("Show All Columns", null, (s, e) =>
                {
                    for (int i = 0; i < _columns.Count; i++) _columns[i].IsVisible = true;
                    UpdateScrollBars();
                    Invalidate();
                    _columnChooser?.RefreshColumns();
                });
                menu.Items.Add(itemShowAll);
            }

            menu.Items.Add(new ToolStripSeparator());
            var itemFilter = new ToolStripMenuItem("🔍  Filter...", null, (s, e) =>
            {
                ShowColumnFilterPopup(columnIndex);
            });
            var itemChooser = new ToolStripMenuItem("⚙️  Column Chooser...", null, (s, e) =>
            {
                ShowColumnChooser();
            });
            var itemPrint = new ToolStripMenuItem("🖨️  Print Preview...", null, (s, e) =>
            {
                ShowPrintPreview();
            });
            menu.Items.Add(itemFilter);
            menu.Items.Add(itemChooser);
            menu.Items.Add(itemPrint);

            menu.Show(this, location);
        }

protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (TryActivateNewItemRowKey(e))
            {
                e.Handled = true;
                return;
            }
            if (e.Control && e.KeyCode == Keys.C)
            {
                CopySelectionToClipboard();
                e.Handled = true;
            }
            else if (e.Control && e.KeyCode == Keys.V)
            {
                PasteFromClipboard();
                e.Handled = true;
            }
            else if (e.Control && e.KeyCode == Keys.A)
            {
                SelectAllRows();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Space && _showCheckBoxSelectorColumn && _selectedVisualRow >= 0 && _selectedVisualRow < VisualRowCount)
            {
                if (_isAllSelected)
                {
                    if (_deselectedVisualRows.Contains(_selectedVisualRow))
                        _deselectedVisualRows.Remove(_selectedVisualRow);
                    else
                        _deselectedVisualRows.Add(_selectedVisualRow);
                }
                else
                {
                    if (_selectedVisualRows.Contains(_selectedVisualRow))
                        _selectedVisualRows.Remove(_selectedVisualRow);
                    else
                        _selectedVisualRows.Add(_selectedVisualRow);
                }
                SelectionChanged?.Invoke(this, EventArgs.Empty);
                Invalidate();
                e.Handled = true;
            }
            else if (_allowCellEditing && (e.KeyCode == Keys.F2 || (e.KeyCode == Keys.Enter && !_isEditing)))
            {
                if (_selectedVisualRow >= 0 && _selectedVisualRow < _rowIndexMap.ActiveCount)
                {
                    for (int c = 0; c < _columns.Count; c++)
                    {
                        if (_columns[c].IsVisible && !_columns[c].ReadOnly)
                        {
                            StartEdit(_selectedVisualRow, c);
                            e.Handled = true;
                            return;
                        }
                    }
                }
            }
            else if (e.KeyCode == Keys.Up && _selectedVisualRow > 0)
            {
                if (_isEditing) CommitEdit();
                SelectedVisualRow--;
                EnsureRowVisible(_selectedVisualRow);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Down && _selectedVisualRow < _rowIndexMap.ActiveCount - 1)
            {
                if (_isEditing) CommitEdit();
                SelectedVisualRow++;
                EnsureRowVisible(_selectedVisualRow);
                e.Handled = true;
            }
        }

        public void EnsureRowVisible(int visualRowIndex)
        {
            if (visualRowIndex < 0 || visualRowIndex >= _rowIndexMap.ActiveCount) return;
            int recordH = GetRecordHeight();
            int rowTop = GetRowY(visualRowIndex);
            int rowBottom = rowTop + recordH;
            int topOffset = EffectiveHeaderHeight + (_showAutoFilterRow ? _autoFilterRowHeight : 0);
            int footerH = ShowFooter ? _footerHeight : 0;
            int viewH = ClientSize.Height - topOffset - footerH;

            if (rowTop < _scrollY)
            {
                ScrollY = rowTop;
            }
            else if (rowBottom > _scrollY + viewH)
            {
                ScrollY = rowBottom - viewH;
            }
        }

        public void CopySelectionToClipboard()
        {
            if (_dataSource == null) return;

            if (_selectionMode == ZeroGridSelectionMode.Block && !_selectedBlock.IsEmpty)
            {
                CellValueBuffer bbuf = new CellValueBuffer();
                var bsb = new System.Text.StringBuilder();

                // Header for selected columns
                bool bFirstCol = true;
                for (int c = _selectedBlock.LeftColumn; c <= _selectedBlock.RightColumn; c++)
                {
                    if (c < 0 || c >= _columns.Count || !_columns[c].IsVisible) continue;
                    if (!bFirstCol) bsb.Append('\t');
                    bsb.Append(_columns[c].HeaderText);
                    bFirstCol = false;
                }
                bsb.AppendLine();

                // Cells
                for (int r = _selectedBlock.TopRow; r <= _selectedBlock.BottomRow; r++)
                {
                    if (r < 0 || r >= VisualRowCount) continue;
                    int modelRow = GetModelRowIndex(r);
                    if (modelRow < 0) continue;

                    bFirstCol = true;
                    for (int c = _selectedBlock.LeftColumn; c <= _selectedBlock.RightColumn; c++)
                    {
                        if (c < 0 || c >= _columns.Count || !_columns[c].IsVisible) continue;
                        if (!bFirstCol) bsb.Append('\t');
                        bbuf.Reset();
                        GetCellValueResolved(modelRow, c, ref bbuf);
                        bsb.Append(bbuf.Text.ToString());
                        bFirstCol = false;
                    }
                    bsb.AppendLine();
                }

                try { Clipboard.SetText(bsb.ToString()); } catch { }
                return;
            }

            var rowsToCopy = new List<int>();
            if (_isAllSelected)
            {
                int maxCopy = Math.Min(10_000, VisualRowCount);
                for (int r = 0; r < maxCopy; r++)
                {
                    if (!_deselectedVisualRows.Contains(r)) rowsToCopy.Add(r);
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
                    GetCellValueResolved(modelRow, c, ref buf);
                    sb.Append(buf.Text.ToString());
                    firstCol = false;
                }
                sb.AppendLine();
            }

            try { Clipboard.SetText(sb.ToString()); } catch { }
        }

        public void PasteFromClipboard()
        {
            if (_dataSource == null || _columns.Count == 0) return;
            string text = string.Empty;
            try
            {
                text = Clipboard.GetText();
            }
            catch { return; }

            if (string.IsNullOrEmpty(text)) return;

            int startRow = _selectedVisualRow >= 0 ? _selectedVisualRow : 0;
            int startCol = 0;
            if (_selectedBlock.LeftColumn >= 0)
            {
                startRow = _selectedBlock.TopRow;
                startCol = _selectedBlock.LeftColumn;
            }

            var rows = new List<List<string>>();
            ClipboardHelper.ParseTsv(text.AsSpan(), (rIdx, cIdx, cellSpan) =>
            {
                while (rows.Count <= rIdx) rows.Add(new List<string>());
                while (rows[rIdx].Count <= cIdx) rows[rIdx].Add(string.Empty);
                rows[rIdx][cIdx] = cellSpan.ToString();
            });

            if (rows.Count == 0) return;

            var editableSource = _dataSource as IZeroEditableSource;
            if (editableSource == null) return;

            for (int r = 0; r < rows.Count; r++)
            {
                int targetVisualRow = startRow + r;
                if (targetVisualRow >= VisualRowCount) break;
                int modelRow = GetModelRowIndex(targetVisualRow);
                if (modelRow < 0) continue;

                var rowCells = rows[r];
                for (int c = 0; c < rowCells.Count; c++)
                {
                    int targetCol = startCol + c;
                    if (targetCol >= _columns.Count) break;
                    if (_columns[targetCol].ReadOnly || !_columns[targetCol].IsVisible) continue;

                    string cellVal = rowCells[c];
                    try
                    {
                        if (editableSource.IsCellEditable(modelRow, targetCol))
                        {
                            editableSource.SetCellValue(modelRow, targetCol, cellVal);
                        }
                    }
                    catch
                    {
                        // Ignore cell conversion errors
                    }
                }
            }

            Invalidate();
        }
    }
}
