using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using ZeroUI.Core.Common;
using ZeroUI.Core.Data;
using ZeroUI.Core.Rendering;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Wpf.DataGrid
{
    public partial class ZGrid
    {
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            Point pt = e.GetPosition(this);
            _currentMousePos = pt;
            int footerH = ShowFooter ? _footerHeight : 0;
            int topOffset = TotalTopOffset;
            int groupPanelH = ShowGroupPanel ? _groupPanelHeight : 0;

            if (e.LeftButton == MouseButtonState.Pressed && _draggedHeaderCol >= 0 && !_isDraggingHeader && !_isResizingColumn)
            {
                if (Math.Abs(pt.X - _headerDragStart.X) > 6 || Math.Abs(pt.Y - _headerDragStart.Y) > 6)
                {
                    BeginColumnDrag(_draggedHeaderCol, ToScreenDipPoint(pt));
                }
            }

            if (_isDraggingHeader)
            {
                UpdateColumnDrag(ToScreenDipPoint(pt));
                return;
            }

            if (_isDraggingVThumb)
            {
                double clientH = Math.Max(0, ActualHeight - topOffset - footerH);
                int totalRows = VisualRowCount;
                int totalH = totalRows * _rowHeight;
                double maxScroll = totalH - clientH;
                double trackH = clientH;
                double thumbH = Math.Max(20, (clientH / totalH) * trackH);

                double deltaY = pt.Y - _dragThumbStartY;
                double availableTrack = trackH - thumbH;
                if (availableTrack > 0)
                {
                    double scrollDelta = (deltaY / availableTrack) * maxScroll;
                    _scrollY = (int)Math.Max(0, Math.Min(maxScroll, _dragScrollStartY + scrollDelta));
                    if (_isEditing) InvalidateArrange();
                    InvalidateVisual();
                }
                return;
            }

            if (_isSelectingBlock && _selectionMode == ZeroGridSelectionMode.Block)
            {
                int clickedCol = HitTestColumn(pt.X);
                int vRow = (int)((pt.Y - topOffset + _scrollY) / _rowHeight);
                vRow = Math.Max(0, Math.Min(VisualRowCount - 1, vRow));
                clickedCol = Math.Max(0, Math.Min(_columns.Count - 1, clickedCol));
                if (vRow != _selectedBlock.EndRow || clickedCol != _selectedBlock.EndColumn)
                {
                    _selectedBlock = new CellRange(_selectedBlock.StartRow, _selectedBlock.StartColumn, vRow, clickedCol);
                    InvalidateVisual();
                    SelectionChanged?.Invoke(this, EventArgs.Empty);
                }
                return;
            }

            if (_isResizingColumn)
            {
                double delta = pt.X - _resizeStartX;
                int newW = (int)Math.Max(30, _resizeStartWidth + delta);
                if (_resizingColIndex >= 0 && _resizingColIndex < _columns.Count)
                {
                    _columns[_resizingColIndex].Width = newW;
                    if (_isEditing) InvalidateArrange();
                    InvalidateVisual();
                }
                return;
            }

            // Check scrollbar hover
            bool prevVThumbHover = _isVThumbHovered;
            _isVThumbHovered = (pt.X >= ActualWidth - ScrollBarThickness && pt.Y >= topOffset && pt.Y < ActualHeight - footerH);
            if (prevVThumbHover != _isVThumbHovered) InvalidateVisual();

            // Check header column resize handle
            if (pt.Y >= groupPanelH && pt.Y <= topOffset)
            {
                int colIdx = HitTestColumnDivider(pt.X);
                if (colIdx >= 0)
                {
                    Cursor = Cursors.SizeWE;
                    return;
                }
                Cursor = Cursors.Arrow;
                return;
            }

            Cursor = Cursors.Arrow;

            // Row hover
            int visualRow = (int)((pt.Y - topOffset + _scrollY) / _rowHeight);
            if (visualRow >= 0 && visualRow < VisualRowCount && pt.Y < ActualHeight - footerH)
            {
                if (_hoveredVisualRow != visualRow)
                {
                    _hoveredVisualRow = visualRow;
                    InvalidateVisual();
                }
            }
            else if (_hoveredVisualRow != -1)
            {
                _hoveredVisualRow = -1;
                InvalidateVisual();
            }
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoveredVisualRow != -1 || _isVThumbHovered)
            {
                _hoveredVisualRow = -1;
                _isVThumbHovered = false;
                InvalidateVisual();
            }
        }

        protected override void OnMouseDown(MouseButtonEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            Point pt = e.GetPosition(this);
            int footerH = ShowFooter ? _footerHeight : 0;
            int topOffset = TotalTopOffset;
            int groupPanelH = ShowGroupPanel ? _groupPanelHeight : 0;

            if (e.LeftButton == MouseButtonState.Pressed)
            {
                // 1. Group Panel Chip close button click
                if (ShowGroupPanel && pt.Y < groupPanelH)
                {
                    for (int i = 0; i < _groupChipBounds.Count; i++)
                    {
                        var chip = _groupChipBounds[i];
                        if (chip.CloseRect.Contains(pt))
                        {
                            var remaining = new List<int>(_groupColumnIndices);
                            remaining.Remove(chip.ColumnIndex);
                            if (remaining.Count > 0) GroupBy(remaining.ToArray());
                            else ClearGrouping();
                            return;
                        }
                    }
                    return;
                }

                // 2. Filter button click on column headers
                foreach (var kvp in _columnFilterButtonBounds)
                {
                    if (kvp.Value.Contains(pt))
                    {
                        _pendingFilterColumn = kvp.Key;
                        e.Handled = true;
                        return;
                    }
                }

                // 2b. AutoFilterRow cell click
                if (_showAutoFilterRow)
                {
                    int afTop = groupPanelH + EffectiveHeaderHeight;
                    if (pt.Y >= afTop && pt.Y < afTop + _autoFilterRowHeight)
                    {
                        int afCol = HitTestColumn(pt.X);
                        if (afCol >= 0) ActivateAutoFilterCell(afCol);
                        e.Handled = true;
                        return;
                    }
                }

                // 2c. CheckBox Selector Header click (Select All / Clear All)
                if (_showCheckBoxSelectorColumn && pt.Y >= groupPanelH && pt.Y < groupPanelH + EffectiveHeaderHeight)
                {
                    double cbLeft = _allowMasterDetail ? _masterDetailColumnWidth : 0;
                    if (pt.X >= cbLeft && pt.X < cbLeft + CheckBoxSelectorWidth)
                    {
                        if (_selectionMode != ZeroGridSelectionMode.MultiRow)
                            _selectionMode = ZeroGridSelectionMode.MultiRow;
                        if (SelectedRowCount == VisualRowCount && VisualRowCount > 0)
                            ClearRowSelection();
                        else
                            SelectAllRows();
                        e.Handled = true;
                        return;
                    }
                }

                // 2d. Card/Tile view selection
                if (_viewType != GridViewType.Table && pt.Y >= topOffset && pt.Y < ActualHeight - footerH)
                {
                    int cardRow = HitTestCardView(pt, topOffset);
                    if (cardRow >= 0)
                    {
                        _selectedVisualRow = cardRow;
                        _selectedVisualRows.Clear();
                        _selectedVisualRows.Add(cardRow);
                        SelectionChanged?.Invoke(this, EventArgs.Empty);
                        InvalidateVisual();
                    }
                    e.Handled = true;
                    return;
                }

                // 3. Double click cell editing
                if (e.ClickCount == 2 && pt.Y > topOffset && pt.Y < ActualHeight - footerH)
                {
                    int vRow = (int)((pt.Y - topOffset + _scrollY) / _rowHeight);
                    int col = HitTestColumn(pt.X);
                    if (vRow >= 0 && vRow < VisualRowCount && col >= 0)
                    {
                        if (_groupedMap.HasGrouping && vRow < _groupedMap.ActiveCount && _groupedMap[vRow].IsGroup)
                        {
                            _groupedMap.ToggleGroup(vRow);
                            InvalidateVisual();
                            return;
                        }
                        StartEdit(vRow, col);
                        return;
                    }
                }

                // 4. Check ScrollBar thumb click
                if (pt.X >= ActualWidth - ScrollBarThickness && pt.Y >= topOffset && pt.Y < ActualHeight - footerH)
                {
                    _isDraggingVThumb = true;
                    _dragThumbStartY = pt.Y;
                    _dragScrollStartY = _scrollY;
                    CaptureMouse();
                    return;
                }

                // 5. Check Column Header click or resize / drag
                if (pt.Y >= groupPanelH && pt.Y <= topOffset)
                {
                    if (_isEditing) CommitEdit();

                    int dividerCol = HitTestColumnDivider(pt.X);
                    if (dividerCol >= 0)
                    {
                        _isResizingColumn = true;
                        _resizingColIndex = dividerCol;
                        _resizeStartX = pt.X;
                        _resizeStartWidth = _columns[dividerCol].Width;
                        CaptureMouse();
                        return;
                    }

                    int col = HitTestColumn(pt.X);
                    if (col >= 0)
                    {
                        _draggedHeaderCol = col;
                        _headerDragStart = pt;
                        CaptureMouse();
                    }
                    return;
                }

                // 6. Row click selection or Master-Detail toggle
                int visualRow = (int)((pt.Y - topOffset + _scrollY) / _rowHeight);
                int clickedCol = HitTestColumn(pt.X);
                if (visualRow >= 0 && visualRow < VisualRowCount && pt.Y < ActualHeight - footerH)
                {
                    if (_groupedMap.HasGrouping && visualRow < _groupedMap.ActiveCount && _groupedMap[visualRow].IsGroup)
                    {
                        _groupedMap.ToggleGroup(visualRow);
                        InvalidateVisual();
                        return;
                    }

                    int modelRow = GetModelRowIndex(visualRow);
                    if (_allowMasterDetail && pt.X < _masterDetailColumnWidth && modelRow >= 0)
                    {
                        ToggleMasterRow(modelRow);
                        return;
                    }

                    if (_showCheckBoxSelectorColumn)
                    {
                        double cbLeft = _allowMasterDetail ? _masterDetailColumnWidth : 0;
                        if (pt.X >= cbLeft && pt.X < cbLeft + CheckBoxSelectorWidth)
                        {
                            if (_selectionMode != ZeroGridSelectionMode.MultiRow)
                                _selectionMode = ZeroGridSelectionMode.MultiRow;
                            ToggleRowCheckSelection(visualRow);
                            return;
                        }
                    }

                    if (clickedCol >= 0 && clickedCol < _columns.Count && _columns[clickedCol].ColumnType == GridColumnType.Boolean)
                    {
                        ToggleBooleanCell(visualRow, clickedCol);
                        _selectedVisualRow = visualRow;
                        _selectedVisualRows.Clear();
                        _selectedVisualRows.Add(visualRow);
                        InvalidateVisual();
                        SelectionChanged?.Invoke(this, EventArgs.Empty);
                        return;
                    }

                    if (_isEditing)
                    {
                        if (visualRow != _editingVisualRow || clickedCol != _editingColIndex)
                        {
                            CommitEdit();
                        }
                    }

                    if (_selectionMode == ZeroGridSelectionMode.Block)
                    {
                        _selectedBlock = new CellRange(visualRow, clickedCol, visualRow, clickedCol);
                        _isSelectingBlock = true;
                        CaptureMouse();
                        InvalidateVisual();
                        SelectionChanged?.Invoke(this, EventArgs.Empty);
                        return;
                    }

                    if (_selectionMode == ZeroGridSelectionMode.MultiRow)
                    {
                        if (Keyboard.IsKeyDown(Key.LeftCtrl) || Keyboard.IsKeyDown(Key.RightCtrl))
                        {
                            if (_isAllSelected)
                            {
                                if (_deselectedVisualRows.Contains(visualRow))
                                    _deselectedVisualRows.Remove(visualRow);
                                else
                                    _deselectedVisualRows.Add(visualRow);
                            }
                            else
                            {
                                if (_selectedVisualRows.Contains(visualRow))
                                    _selectedVisualRows.Remove(visualRow);
                                else
                                    _selectedVisualRows.Add(visualRow);
                            }
                            _selectedVisualRow = visualRow;
                        }
                        else if ((Keyboard.IsKeyDown(Key.LeftShift) || Keyboard.IsKeyDown(Key.RightShift)) && _selectedVisualRow >= 0)
                        {
                            int start = (_selectedVisualRow >= 0) ? _selectedVisualRow : visualRow;
                            int min = Math.Min(start, visualRow);
                            int max = Math.Max(start, visualRow);
                            long span = (long)max - min + 1;
                            if (span >= VisualRowCount && VisualRowCount > 0)
                            {
                                SelectAllRows();
                            }
                            else
                            {
                                _isAllSelected = false;
                                _deselectedVisualRows.Clear();
                                _selectedVisualRows.Clear();
                                if (span > 100_000)
                                {
                                    _isAllSelected = true;
                                    for (int r = 0; r < min; r++) _deselectedVisualRows.Add(r);
                                    for (int r = max + 1; r < VisualRowCount; r++) _deselectedVisualRows.Add(r);
                                }
                                else
                                {
                                    for (int r = min; r <= max; r++) _selectedVisualRows.Add(r);
                                }
                            }
                        }
                        else
                        {
                            _isAllSelected = false;
                            _deselectedVisualRows.Clear();
                            _selectedVisualRows.Clear();
                            _selectedVisualRows.Add(visualRow);
                            _selectedVisualRow = visualRow;
                        }
                    }
                    else
                    {
                        _isAllSelected = false;
                        _deselectedVisualRows.Clear();
                        _selectedVisualRows.Clear();
                        _selectedVisualRows.Add(visualRow);
                        _selectedVisualRow = visualRow;
                    }

                    InvalidateVisual();
                    SelectionChanged?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        protected override void OnMouseUp(MouseButtonEventArgs e)
        {
            base.OnMouseUp(e);
            if (_pendingFilterColumn >= 0 && e.ChangedButton == MouseButton.Left)
            {
                int pendingCol = _pendingFilterColumn;
                _pendingFilterColumn = -1;
                ShowColumnFilterPopup(pendingCol);
                e.Handled = true;
                return;
            }
            if (_isDraggingHeader && !_isExternalColumnDrag)
            {
                Point pt = e.GetPosition(this);
                ReleaseMouseCapture();
                CompleteColumnDrag(ToScreenDipPoint(pt));
                return;
            }
            if (_draggedHeaderCol >= 0)
            {
                int col = _draggedHeaderCol;
                _draggedHeaderCol = -1;
                ReleaseMouseCapture();
                ColumnHeaderClicked?.Invoke(this, col);
            }
            if (_isDraggingVThumb)
            {
                _isDraggingVThumb = false;
                ReleaseMouseCapture();
                InvalidateVisual();
            }
            if (_isSelectingBlock)
            {
                _isSelectingBlock = false;
                ReleaseMouseCapture();
                InvalidateVisual();
            }
            if (_isResizingColumn)
            {
                _isResizingColumn = false;
                _resizingColIndex = -1;
                ReleaseMouseCapture();
                InvalidateVisual();
            }
        }

        protected override void OnMouseRightButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseRightButtonUp(e);
            Point pt = e.GetPosition(this);
            int topOffset = TotalTopOffset;
            int groupPanelH = ShowGroupPanel ? _groupPanelHeight : 0;

            if (pt.Y >= groupPanelH && pt.Y <= topOffset)
            {
                int col = HitTestColumn(pt.X);
                if (col >= 0)
                {
                    ShowHeaderContextMenu(col, pt);
                    e.Handled = true;
                }
            }
        }

        protected override void OnMouseWheel(MouseWheelEventArgs e)
        {
            base.OnMouseWheel(e);
            int scrollAmount = (e.Delta / 120) * _rowHeight * 3;

            if (_enableAdaptiveHighRefresh)
            {
                Interlocked.Add(ref _pendingScrollDeltaY, scrollAmount);
                _hasPendingScroll = true;
                EnsureClockSubscribed();
                return;
            }

            _scrollY = Math.Max(0, Math.Min(GetMaxScrollY(), _scrollY - scrollAmount));
            if (_isEditing) InvalidateArrange();
            InvalidateVisual();
        }


        private void EnsureClockSubscribed()
        {
            if (!_isClockSubscribed)
            {
                _isClockSubscribed = true;
                _idleScrollFrames = 0;
                ZeroAnimationClock.Subscribe((IAnimationFrameListener)this);
            }
        }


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
            if (!IsLoaded)
            {
                RemoveClockSubscribed();
                return;
            }

            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.BeginInvoke(_flushScrollConflationAction);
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
            _hasPendingScroll = false;
            _idleScrollFrames = 0;

            if (dy != 0)
            {
                int targetY = Math.Max(0, Math.Min(GetMaxScrollY(), _scrollY - dy));
                if (targetY != _scrollY)
                {
                    _scrollY = targetY;
                    if (_isEditing) InvalidateArrange();
                    InvalidateVisual();
                }
            }
        }

        /// <summary>
        /// Invalidates visual rendering for the specified cell when data updates.

        public void InvalidateCell(int visualRow, int columnIndex)
        {
            InvalidateVisual();
        }

        /// <summary>
        /// Invalidates visual rendering for the specified row.

        public void InvalidateRow(int visualRow)
        {
            InvalidateVisual();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if ((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control && e.Key == Key.A)
            {
                if (_selectionMode == ZeroGridSelectionMode.MultiRow)
                {
                    SelectAllRows();
                    e.Handled = true;
                    return;
                }
            }
            if ((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control && e.Key == Key.C)
            {
                CopySelectionToClipboard();
                e.Handled = true;
            }
            else if (e.Key == Key.Space && _showCheckBoxSelectorColumn && _selectedVisualRow >= 0 && _selectedVisualRow < VisualRowCount)
            {
                if (_selectionMode != ZeroGridSelectionMode.MultiRow)
                    _selectionMode = ZeroGridSelectionMode.MultiRow;
                ToggleRowCheckSelection(_selectedVisualRow);
                e.Handled = true;
            }
            else if (e.Key == Key.F2 || (e.Key == Key.Enter && !_isEditing))
            {
                if (_selectedVisualRow >= 0 && _selectedVisualRow < VisualRowCount)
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
            else if (e.Key == Key.Up && _selectedVisualRow > 0)
            {
                if (_isEditing) CommitEdit();
                _selectedVisualRow--;
                _isAllSelected = false;
                _deselectedVisualRows.Clear();
                _selectedVisualRows.Clear();
                _selectedVisualRows.Add(_selectedVisualRow);
                EnsureRowVisible(_selectedVisualRow);
                InvalidateVisual();
                SelectionChanged?.Invoke(this, EventArgs.Empty);
                e.Handled = true;
            }
            else if (e.Key == Key.Down && _selectedVisualRow < VisualRowCount - 1)
            {
                if (_isEditing) CommitEdit();
                _selectedVisualRow++;
                _isAllSelected = false;
                _deselectedVisualRows.Clear();
                _selectedVisualRows.Clear();
                _selectedVisualRows.Add(_selectedVisualRow);
                EnsureRowVisible(_selectedVisualRow);
                InvalidateVisual();
                SelectionChanged?.Invoke(this, EventArgs.Empty);
                e.Handled = true;
            }
        }

        public void EnsureRowVisible(int visualRowIndex)
        {
            if (visualRowIndex < 0 || visualRowIndex >= VisualRowCount) return;
            int rowTop = visualRowIndex * _rowHeight;
            int rowBottom = rowTop + _rowHeight;
            int footerH = ShowFooter ? _footerHeight : 0;
            int viewH = (int)Math.Max(0, ActualHeight - TotalTopOffset - footerH);

            if (rowTop < _scrollY)
            {
                _scrollY = rowTop;
                InvalidateVisual();
            }
            else if (rowBottom > _scrollY + viewH)
            {
                _scrollY = rowBottom - viewH;
                InvalidateVisual();
            }
        }

        private void ToggleRowCheckSelection(int visualRow)
        {
            if (_isAllSelected)
            {
                if (!_deselectedVisualRows.Add(visualRow))
                    _deselectedVisualRows.Remove(visualRow);
            }
            else
            {
                if (!_selectedVisualRows.Add(visualRow))
                    _selectedVisualRows.Remove(visualRow);
            }
            _selectedVisualRow = visualRow;
            SelectionChanged?.Invoke(this, EventArgs.Empty);
            InvalidateVisual();
        }

        private int HitTestColumnDivider(double mouseX)
        {
            int gutterW = GetLeadingGutterWidth();
            int pinnedW = GetPinnedColumnsWidth();
            if (mouseX < gutterW) return -1;
            if (mouseX < gutterW + pinnedW)
            {
                double curX = gutterW;
                for (int i = 0; i < _columns.Count; i++)
                {
                    if (!_columns[i].IsVisible || !_columns[i].IsPinned) continue;
                    curX += _columns[i].Width;
                    if (Math.Abs(mouseX - curX) <= 4) return i;
                }
            }
            else
            {
                double curX = gutterW + pinnedW - _scrollX;
                for (int i = 0; i < _columns.Count; i++)
                {
                    if (!_columns[i].IsVisible || _columns[i].IsPinned) continue;
                    curX += _columns[i].Width;
                    if (Math.Abs(mouseX - curX) <= 4) return i;
                }
            }
            return -1;
        }

        private int HitTestColumn(double mouseX)
        {
            int gutterW = GetLeadingGutterWidth();
            int pinnedW = GetPinnedColumnsWidth();
            if (mouseX < gutterW) return -1;
            if (mouseX < gutterW + pinnedW)
            {
                double curX = gutterW;
                for (int i = 0; i < _columns.Count; i++)
                {
                    if (!_columns[i].IsVisible || !_columns[i].IsPinned) continue;
                    if (mouseX >= curX && mouseX < curX + _columns[i].Width) return i;
                    curX += _columns[i].Width;
                }
            }
            else
            {
                double curX = gutterW + pinnedW - _scrollX;
                for (int i = 0; i < _columns.Count; i++)
                {
                    if (!_columns[i].IsVisible || _columns[i].IsPinned) continue;
                    if (mouseX >= curX && mouseX < curX + _columns[i].Width) return i;
                    curX += _columns[i].Width;
                }
            }
            return -1;
        }

        public void BeginColumnDrag(int columnIndex, Point screenDipPoint)
        {
            if (columnIndex < 0 || columnIndex >= _columns.Count)
                return;

            _isDraggingHeader = true;
            _isExternalColumnDrag = false;
            _draggedHeaderCol = columnIndex;
            _dragSourceColumn = _columns[columnIndex];
            _reorderDropTargetIndex = columnIndex;
            _dragAction = GridColumnDragAction.Reorder;
            UpdateColumnDrag(screenDipPoint);
        }

        public void BeginExternalColumnDrag(ZeroColumn column, Point screenDipPoint)
        {
            if (column == null)
                return;

            _isDraggingHeader = true;
            _isExternalColumnDrag = true;
            _draggedHeaderCol = -1;
            _dragSourceColumn = column;
            _reorderDropTargetIndex = -1;
            _dragAction = GridColumnDragAction.None;
            UpdateColumnDrag(screenDipPoint);
        }

        public void UpdateColumnDrag(Point screenDipPoint)
        {
            if (!_isDraggingHeader || _dragSourceColumn == null)
                return;

            int visibleCount = CountVisibleColumns();
            bool canHide = _allowColumnHiding && !_isExternalColumnDrag && visibleCount > 1;
            bool overChooser = _columnChooser != null && _columnChooser.IsVisible &&
                screenDipPoint.X >= _columnChooser.Left && screenDipPoint.X <= _columnChooser.Left + _columnChooser.ActualWidth &&
                screenDipPoint.Y >= _columnChooser.Top && screenDipPoint.Y <= _columnChooser.Top + _columnChooser.ActualHeight;

            if (overChooser)
            {
                _reorderDropTargetIndex = -1;
                if (canHide)
                {
                    _dragAction = GridColumnDragAction.Hide;
                    _dragStatusText = "Drop into Column Chooser to hide";
                    _columnChooser!.SetDropHighlight(true, _dragSourceColumn.HeaderText);
                    Mouse.OverrideCursor = Cursors.No;
                }
                else
                {
                    _dragAction = GridColumnDragAction.None;
                    _dragStatusText = _isExternalColumnDrag
                        ? "Drag onto grid header to restore"
                        : "Cannot hide last visible column";
                    _columnChooser!.SetDropHighlight(false, null);
                    Mouse.OverrideCursor = null;
                }
            }
            else
            {
                _columnChooser?.SetDropHighlight(false, null);
                Point pt = FromScreenDipPoint(screenDipPoint);
                _currentMousePos = pt;

                int groupPanelH = ShowGroupPanel ? _groupPanelHeight : 0;
                int effHeaderH = EffectiveHeaderHeight;
                double gridW = ActualWidth > 0 ? ActualWidth : RenderSize.Width;
                double gridH = ActualHeight > 0 ? ActualHeight : RenderSize.Height;

                if (!_isExternalColumnDrag && ShowGroupPanel && pt.X >= 0 && pt.X <= gridW && pt.Y >= -16 && pt.Y < groupPanelH)
                {
                    _reorderDropTargetIndex = -1;
                    _dragAction = GridColumnDragAction.Group;
                    _dragStatusText = "Drop to group by column";
                    Mouse.OverrideCursor = Cursors.Hand;
                }
                else
                {
                    double maxDropY = _isExternalColumnDrag ? gridH : (groupPanelH + effHeaderH + 44);
                    bool insideDropBand = pt.X >= 0 && pt.X <= gridW && pt.Y >= groupPanelH - 16 && pt.Y <= maxDropY;
                    if (insideDropBand && (_allowColumnReordering || _isExternalColumnDrag))
                    {
                        _reorderDropTargetIndex = HitTestColumnDropTarget(pt.X, out _dragTargetIsPinnedZone);
                        _dragAction = _isExternalColumnDrag ? GridColumnDragAction.Restore : GridColumnDragAction.Reorder;
                        _dragStatusText = BuildColumnDragStatusText(_dragAction, _reorderDropTargetIndex);
                        Mouse.OverrideCursor = Cursors.SizeWE;
                    }
                    else if (canHide)
                    {
                        _reorderDropTargetIndex = -1;
                        _dragAction = GridColumnDragAction.Hide;
                        _dragStatusText = "Release to hide column";
                        Mouse.OverrideCursor = Cursors.No;
                    }
                    else
                    {
                        _reorderDropTargetIndex = -1;
                        _dragAction = GridColumnDragAction.None;
                        _dragStatusText = _isExternalColumnDrag ? "Release over grid to restore" : "Outside drop target";
                        Mouse.OverrideCursor = null;
                    }
                }
            }

            if (IsLoaded && IsVisible)
            {
                _dragAdorner ??= new ColumnDragAdornerWindow();
                _dragAdorner.UpdateFeedback(_dragSourceColumn.HeaderText, _dragAction, _dragStatusText, screenDipPoint);
            }

            InvalidateVisual();
        }

        public void UpdateExternalColumnDrag(Point screenDipPoint) => UpdateColumnDrag(screenDipPoint);

        public void CompleteColumnDrag(Point screenDipPoint)
        {
            if (!_isDraggingHeader || _dragSourceColumn == null)
                return;

            UpdateColumnDrag(screenDipPoint);

            var action = _dragAction;
            var sourceCol = _dragSourceColumn;
            int sourceIndex = _columns.IndexOf(sourceCol);
            int dropTarget = _reorderDropTargetIndex;
            bool dropPinned = _dragTargetIsPinnedZone;

            if (action == GridColumnDragAction.Group && sourceIndex >= 0)
            {
                if (Array.IndexOf(_groupColumnIndices, sourceIndex) < 0)
                {
                    int[] newCols = new int[_groupColumnIndices.Length + 1];
                    Array.Copy(_groupColumnIndices, newCols, _groupColumnIndices.Length);
                    newCols[_groupColumnIndices.Length] = sourceIndex;
                    GroupBy(newCols);
                }
            }
            else if (action == GridColumnDragAction.Hide && _allowColumnHiding && CountVisibleColumns() > 1)
            {
                sourceCol.IsVisible = false;
                _columnChooser?.RefreshColumns();
            }
            else if ((action == GridColumnDragAction.Reorder || action == GridColumnDragAction.Restore) &&
                     sourceIndex >= 0 && dropTarget >= 0)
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
                _columnChooser?.RefreshColumns();
            }

            ResetColumnDragState();
            InvalidateVisual();
        }

        public void CompleteExternalColumnDrag(Point screenDipPoint) => CompleteColumnDrag(screenDipPoint);

        public void CancelColumnDrag()
        {
            if (!_isDraggingHeader)
                return;
            ResetColumnDragState();
            InvalidateVisual();
        }

        private void ResetColumnDragState()
        {
            _isDraggingHeader = false;
            _isExternalColumnDrag = false;
            _draggedHeaderCol = -1;
            _dragSourceColumn = null;
            _reorderDropTargetIndex = -1;
            _dragTargetIsPinnedZone = false;
            _dragAction = GridColumnDragAction.None;
            _dragStatusText = string.Empty;
            _columnChooser?.SetDropHighlight(false, null);
            _dragAdorner?.Hide();
            Mouse.OverrideCursor = null;
        }

        private int CountVisibleColumns()
        {
            int count = 0;
            for (int i = 0; i < _columns.Count; i++)
                if (_columns[i].IsVisible) count++;
            return count;
        }

        private bool HasPinnedColumns()
        {
            for (int i = 0; i < _columns.Count; i++)
                if (_columns[i].IsVisible && _columns[i].IsPinned) return true;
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

        private Point ToScreenDipPoint(Point localPt)
        {
            var source = PresentationSource.FromVisual(this);
            if (source?.CompositionTarget != null)
            {
                Point screenPx = PointToScreen(localPt);
                return source.CompositionTarget.TransformFromDevice.Transform(screenPx);
            }
            return localPt;
        }

        private Point FromScreenDipPoint(Point screenDipPt)
        {
            var source = PresentationSource.FromVisual(this);
            if (source?.CompositionTarget != null)
            {
                Point screenPx = source.CompositionTarget.TransformToDevice.Transform(screenDipPt);
                return PointFromScreen(screenPx);
            }
            return screenDipPt;
        }

        private int HitTestColumnDropTarget(double mouseX, out bool isPinnedZone)
        {
            int gutterW = GetLeadingGutterWidth();
            int pinnedW = GetPinnedColumnsWidth();
            if (pinnedW > 0 && mouseX < gutterW + pinnedW)
            {
                isPinnedZone = true;
                double curX = gutterW;
                for (int i = 0; i < _columns.Count; i++)
                {
                    if (!_columns[i].IsVisible || !_columns[i].IsPinned) continue;
                    double colW = _columns[i].Width;
                    if (mouseX < curX + colW / 2.0) return i;
                    curX += colW;
                }
                return _columns.Count;
            }

            isPinnedZone = false;
            double unpinnedX = gutterW + pinnedW - _scrollX;
            for (int i = 0; i < _columns.Count; i++)
            {
                if (!_columns[i].IsVisible || _columns[i].IsPinned) continue;
                double colW = _columns[i].Width;
                if (mouseX < unpinnedX + colW / 2.0) return i;
                unpinnedX += colW;
            }
            return _columns.Count;
        }

        private double GetColumnHeaderScreenX(int colIndex, bool pinnedZone = false)
        {
            int gutterW = GetLeadingGutterWidth();
            int pinnedW = GetPinnedColumnsWidth();
            if (colIndex >= _columns.Count)
            {
                if (pinnedZone) return gutterW + pinnedW;
                double unpinnedTotal = 0;
                for (int i = 0; i < _columns.Count; i++)
                    if (_columns[i].IsVisible && !_columns[i].IsPinned) unpinnedTotal += _columns[i].Width;
                return gutterW + pinnedW - _scrollX + unpinnedTotal;
            }
            if (colIndex < 0) return gutterW;

            if (_columns[colIndex].IsPinned)
            {
                double x = gutterW;
                for (int i = 0; i < colIndex; i++)
                {
                    if (_columns[i].IsVisible && _columns[i].IsPinned)
                    {
                        x += _columns[i].Width;
                    }
                }
                return x;
            }
            else
            {
                double x = gutterW + pinnedW - _scrollX;
                for (int i = 0; i < colIndex; i++)
                {
                    if (_columns[i].IsVisible && !_columns[i].IsPinned)
                    {
                        x += _columns[i].Width;
                    }
                }
                return x;
            }
        }
    }
}
