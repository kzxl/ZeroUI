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
        public int GetTotalColumnsWidth()
        {
            int total = _showCheckBoxSelectorColumn ? CheckBoxColWidth : 0;
            for (int i = 0; i < _columns.Count; i++)
            {
                if (_columns[i].IsVisible)
                {
                    total += _columns[i].Width;
                }
            }
            return total;
        }

        public int GetPinnedColumnsWidth()
        {
            int total = 0;
            if (_enableMasterDetail) total += _masterDetailColumnWidth;
            if (_showCheckBoxSelectorColumn) total += CheckBoxColWidth;
            for (int i = 0; i < _columns.Count; i++)
            {
                if (_columns[i].IsVisible && _columns[i].IsPinned)
                {
                    total += _columns[i].Width;
                }
            }
            return total;
        }

        private void DrawMasterDetailGlyph(int x, int y, int size, bool isExpanded)
        {
            uint borderColor = _pinnedBorderColor;
            uint bgColor = _rowBgColor;
            _dibSection.FillRectangle(x, y, size, size, borderColor);
            _dibSection.FillRectangle(x + 1, y + 1, size - 2, size - 2, bgColor);

            uint iconColor = ToBgr(ZeroTheme.Colors.TextPrimary);
            // Horizontal bar
            _dibSection.FillRectangle(x + 3, y + (size / 2) - 1, size - 6, 2, iconColor);
            if (!isExpanded)
            {
                // Vertical bar for "+"
                _dibSection.FillRectangle(x + (size / 2) - 1, y + 3, 2, size - 6, iconColor);
            }
        }

        private void DrawCheckBoxGlyph(int x, int y, int size, CheckState state)
        {
            uint borderColor = state != CheckState.Unchecked ? _pinnedBorderColor : _secondaryTextColor;
            uint bgColor = state != CheckState.Unchecked ? _pinnedBorderColor : _rowBgColor;

            _dibSection.FillRectangle(x, y, size, size, borderColor);
            _dibSection.FillRectangle(x + 1, y + 1, size - 2, size - 2, bgColor);

            if (state == CheckState.Checked)
            {
                uint white = _rowBgColor;
                _dibSection.FillRectangle(x + 3, y + 7, 2, 3, white);
                _dibSection.FillRectangle(x + 4, y + 8, 2, 3, white);
                _dibSection.FillRectangle(x + 5, y + 9, 2, 3, white);
                _dibSection.FillRectangle(x + 6, y + 10, 2, 3, white);
                _dibSection.FillRectangle(x + 7, y + 9, 2, 3, white);
                _dibSection.FillRectangle(x + 8, y + 8, 2, 3, white);
                _dibSection.FillRectangle(x + 9, y + 7, 2, 3, white);
                _dibSection.FillRectangle(x + 10, y + 6, 2, 3, white);
                _dibSection.FillRectangle(x + 11, y + 5, 2, 3, white);
            }
            else if (state == CheckState.Indeterminate)
            {
                uint white = _rowBgColor;
                _dibSection.FillRectangle(x + 3, y + (size / 2) - 1, size - 6, 2, white);
            }
        }

        private int GetColumnHeaderScreenX(int colIndex, bool pinnedZone = false)
        {
            int pinnedW = GetPinnedColumnsWidth();
            int leadingW = (_enableMasterDetail ? _masterDetailColumnWidth : 0) + (_showCheckBoxSelectorColumn ? CheckBoxColWidth : 0);

            if (colIndex >= _columns.Count)
            {
                return pinnedZone ? pinnedW : (pinnedW - _scrollX + GetUnpinnedColumnsWidth());
            }
            if (colIndex < 0) return leadingW;

            if (_columns[colIndex].IsPinned)
            {
                int x = leadingW;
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
                int x = pinnedW - _scrollX;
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

        private int HitTestColumnDropTarget(int clientX, out bool isPinnedZone)
        {
            int pinnedW = GetPinnedColumnsWidth();
            int leadingW = (_enableMasterDetail ? _masterDetailColumnWidth : 0) + (_showCheckBoxSelectorColumn ? CheckBoxColWidth : 0);
            int lastPinnedIndex = -1;

            if (pinnedW > leadingW && clientX < pinnedW)
            {
                isPinnedZone = true;
                int currentX = leadingW;
                for (int i = 0; i < _columns.Count; i++)
                {
                    if (!_columns[i].IsVisible || !_columns[i].IsPinned) continue;
                    lastPinnedIndex = i;
                    int colW = _columns[i].Width;
                    if (clientX < currentX + colW / 2) return i;
                    currentX += colW;
                }
                return lastPinnedIndex >= 0 ? _columns.Count : 0;
            }

            isPinnedZone = false;
            int unpinnedX = pinnedW - _scrollX;
            for (int i = 0; i < _columns.Count; i++)
            {
                if (!_columns[i].IsVisible || _columns[i].IsPinned) continue;
                int colW = _columns[i].Width;
                if (clientX < unpinnedX + colW / 2) return i;
                unpinnedX += colW;
            }

            return _columns.Count;
        }

        public int GetUnpinnedColumnsWidth()
        {
            int total = 0;
            for (int i = 0; i < _columns.Count; i++)
            {
                if (_columns[i].IsVisible && !_columns[i].IsPinned)
                {
                    total += _columns[i].Width;
                }
            }
            return total;
        }

        public bool[] GetColumnPinnedFlags()
        {
            bool[] flags = new bool[_columns.Count];
            for (int i = 0; i < _columns.Count; i++)
            {
                flags[i] = _columns[i].IsVisible && _columns[i].IsPinned;
            }
            return flags;
        }

        /// <summary>
        /// Returns the per-column visible widths (0 for hidden columns) in a reusable buffer.
        /// The buffer is refilled from the live column collection on every call, so widths are never stale after a
        /// column is added, removed, resized or hidden; it is reallocated only when the column count changes.
        /// Callers must consume the result before the next call.
        /// </summary>
        private int[] GetVisibleColumnWidths()
        {
            int count = _columns.Count;
            int[] widths = _visibleColWidths;
            if (widths.Length != count)
            {
                widths = count == 0 ? Array.Empty<int>() : new int[count];
                _visibleColWidths = widths;
            }

            for (int i = 0; i < count; i++)
            {
                ZeroColumn column = _columns[i];
                widths[i] = column.IsVisible ? column.Width : 0;
            }
            return widths;
        }



        protected override void OnPaint(PaintEventArgs e)
        {
            int width = ClientSize.Width;
            int height = ClientSize.Height;
            if (width <= 0 || height <= 0) return;

            IntPtr hdc = e.Graphics.GetHdc();
            try
            {
                EnsureFonts();
                int textHeight = ActiveFontHeight;

                _dibSection.EnsureSize(width, height, hdc);
                _dibSection.Clear(_rowBgColor);

                int totalCols = _columns.Count;
                int totalRows = VisualRowCount;
                int[] colWidths = GetVisibleColumnWidths();
                int pinnedW = GetPinnedColumnsWidth();
                int topOffset = EffectiveHeaderHeight + (_showAutoFilterRow ? _autoFilterRowHeight : 0);
                int footerH = ShowFooter ? _footerHeight : 0;
                int clientDataHeight = Math.Max(0, height - topOffset - footerH - GetNewItemRowBandHeight());

                // CardView / TileView Mode Dispatch
                if (_viewType != GridViewType.Table)
                {
                    RenderCardView(width, height, textHeight);
                    _dibSection.BitBltTo(hdc, 0, 0, width, height);
                }
                else
                {

                // 1. Render Cells
                if (_dataSource != null && totalRows > 0 && totalCols > 0)
                {
                    _dibSection.SelectFont(_hFont);

                    int recordH = GetRecordHeight();
                    int startRow = 0;
                    if (!_enableMasterDetail || _expandedMasterRows.Count == 0)
                    {
                        startRow = Math.Max(0, _scrollY / recordH);
                    }
                    else
                    {
                        int found = FindVisualRowAtContentY(_scrollY, totalRows);
                        startRow = found >= 0 ? found : (_scrollY > 0 ? totalRows - 1 : 0);
                    }
                    int visibleRowCount = (clientDataHeight / Math.Max(1, recordH)) + 4;
                    int endRow = Math.Min(totalRows - 1, startRow + visibleRowCount);

                    CellValueBuffer cellBuffer = new CellValueBuffer();
                    bool hasCustomDrawCell = CustomDrawCell != null;
                    bool hasAnyMerge = false;
                    for (int mc = 0; mc < totalCols; mc++)
                    {
                        if (_columns[mc].AllowCellMerge) { hasAnyMerge = true; break; }
                    }
                    if (hasAnyMerge)
                    {
                        _mergeCache.BeginFrame(totalCols);
                    }
                    int firstRowY = GetRowY(startRow) - _scrollY;
                    int currentY = topOffset + firstRowY;

                    for (int r = startRow; r <= endRow && r < totalRows; r++)
                    {
                        if (currentY >= topOffset + clientDataHeight) break;

                        if (_groupedMap.HasGrouping)
                        {
                            var rowEntry = _groupedMap[r];
                            if (rowEntry.IsGroup)
                            {
                                var groupInfo = _groupedMap.GetGroupInfo(rowEntry.GroupId);
                                int indent = rowEntry.Level * 18;
                                string expandIcon = rowEntry.IsExpanded ? "[-] " : "[+] ";
                                string colHdr = (groupInfo != null && groupInfo.ColumnIndex >= 0 && groupInfo.ColumnIndex < _columns.Count)
                                    ? _columns[groupInfo.ColumnIndex].HeaderText
                                    : "Group";
                                string groupText = $"{expandIcon}{colHdr}: {(groupInfo?.GroupKey ?? string.Empty)} ({groupInfo?.TotalDataRowCount ?? 0} items)";
                                if (groupInfo != null && !string.IsNullOrEmpty(groupInfo.FormattedSummaryText))
                                {
                                    groupText += $"  •  {groupInfo.FormattedSummaryText}";
                                }

                                uint groupBg = _headerBgColor;
                                if (RaiseRowStyle(r, -1, false, true) is ZGridStyleEventArgs groupStyle && groupStyle.BackColor is Color groupBack)
                                {
                                    groupBg = ToBgr(groupBack);
                                }

                                if (!RaiseCustomDraw(CustomDrawGroupRow, ZGridDrawRegion.GroupRow, r, -1, groupInfo?.ColumnIndex ?? -1, new Rectangle(0, currentY, width, _rowHeight), false, groupText, textHeight))
                                {
                                    _dibSection.FillRectangle(0, currentY, width, _rowHeight, groupBg);
                                    RECT groupRect = new RECT(8 + indent, currentY, width - 8, currentY + _rowHeight);
                                    _dibSection.SelectFont(_hHeaderFont);
                                    _dibSection.DrawText(groupText.AsSpan(), ref groupRect, _pinnedBorderColor, CellAlignment.Left, textHeight);
                                    _dibSection.SelectFont(_hFont);
                                }
                                _dibSection.FillRectangle(0, currentY + _rowHeight - 1, width, 1, _gridLineColor);
                                currentY += _rowHeight;
                                continue;
                            }
                        }

                        int modelRow = GetModelRowIndex(r);
                        if (modelRow < 0)
                        {
                            currentY += recordH;
                            continue;
                        }

                        bool isSelected = IsVisualRowSelected(r);

                        uint rowBg = isSelected ? _selectedBgColor : ((_showAlternatingRowColors && r % 2 == 1) ? _altRowBgColor : _rowBgColor);
                        uint rowTextBgr = _cellTextColor;

                        if (RaiseRowStyle(r, modelRow, isSelected, false) is ZGridStyleEventArgs style)
                        {
                            if (style.BackColor is Color rowBack) rowBg = ToBgr(rowBack);
                            if (style.TextColor is Color rowFore) rowTextBgr = ToBgr(rowFore);
                        }

                        // Row background (full logical record height in AdvBanded mode)
                        _dibSection.FillRectangle(0, currentY, width, recordH, rowBg);

                        // (A) Draw Unpinned Cells (shifted by -_scrollX)
                        int unpinnedX = pinnedW - _scrollX;
                        for (int c = 0; c < totalCols; c++)
                        {
                            if (!_columns[c].IsVisible || _columns[c].IsPinned) continue;
                            int colW = colWidths[c];
                            if (colW <= 0) continue;

                            if (unpinnedX + colW > pinnedW && unpinnedX < width)
                            {
                                cellBuffer.Reset();
                                cellBuffer.TextColor = rowTextBgr;
                                cellBuffer.BackColor = rowBg;
                                cellBuffer.Alignment = _columns[c].Alignment;

                                GetCellValueResolved(modelRow, c, ref cellBuffer);
                                ApplyFormatRulesToBuffer(c, ref cellBuffer);

                                GetBandCellVerticalBounds(_columns[c], out int bandYOff, out int bandCellH);
                                int cellTop = currentY + bandYOff;

                                RECT cellRect = new RECT(Math.Max(pinnedW, unpinnedX), cellTop, Math.Min(width, unpinnedX + colW), cellTop + bandCellH);

                                ApplyCellStyle(r, modelRow, c, isSelected, ref cellBuffer);

                                // A handled cell owns its whole interior, so the default content pass is skipped
                                // while the grid keeps painting the surrounding gridlines.
                                bool skipContent = hasCustomDrawCell
                                    && RaiseCustomDraw(CustomDrawCell, ZGridDrawRegion.Cell, r, modelRow, c, ToClientRect(cellRect), isSelected, cellBuffer.Text.ToString(), textHeight);

                                if (cellBuffer.HasCustomBackground && !skipContent)
                                {
                                    _dibSection.FillRectangle(cellRect.Left, cellRect.Top, cellRect.Right - cellRect.Left, bandCellH, cellBuffer.BackColor);
                                }

                                bool isBlockSelected = !skipContent && (_selectionMode == ZeroGridSelectionMode.Block && _selectedBlock.Contains(r, c));
                                if (isBlockSelected)
                                {
                                    _dibSection.FillRectangle(cellRect.Left, cellRect.Top, cellRect.Right - cellRect.Left, bandCellH, _selectedBgColor);
                                    if (r == _selectedBlock.TopRow)
                                        _dibSection.FillRectangle(cellRect.Left, cellRect.Top, cellRect.Right - cellRect.Left, 2, _pinnedBorderColor);
                                    if (r == _selectedBlock.BottomRow)
                                        _dibSection.FillRectangle(cellRect.Left, cellRect.Top + bandCellH - 2, cellRect.Right - cellRect.Left, 2, _pinnedBorderColor);
                                    if (c == _selectedBlock.LeftColumn)
                                        _dibSection.FillRectangle(cellRect.Left, cellRect.Top, 2, bandCellH, _pinnedBorderColor);
                                    if (c == _selectedBlock.RightColumn)
                                        _dibSection.FillRectangle(cellRect.Right - 2, cellRect.Top, 2, bandCellH, _pinnedBorderColor);
                                }

                                bool isMergedWithPrevious = skipContent;
                                if (!skipContent && _columns[c].AllowCellMerge && r > 0
                                    && _mergeCache.TryGet(this, r - 1, c, out ReadOnlySpan<char> prevText))
                                {
                                    if (cellBuffer.Text.SequenceEqual(prevText)) isMergedWithPrevious = true;
                                }

                                if (!isMergedWithPrevious)
                                {
                                    if (_columns[c].ColumnType == GridColumnType.Boolean)
                                    {
                                        bool isChecked = IsTruthy(cellBuffer.Text);
                                        int cbSize = 15;
                                        int cbX = unpinnedX + (colW - cbSize) / 2;
                                        int cbY = cellTop + (bandCellH - cbSize) / 2;
                                        DrawCheckBoxGlyph(cbX, cbY, cbSize, isChecked ? CheckState.Checked : CheckState.Unchecked);
                                    }
                                    else if (cellBuffer.DataBarPercent >= 0.0f)
                                    {
                                        float clamped = Math.Max(0.0f, Math.Min(1.0f, cellBuffer.DataBarPercent));
                                        int barH = Math.Max(6, bandCellH - 8);
                                        int barMaxW = Math.Max(0, colW - 16);
                                        int barFillW = (int)(barMaxW * clamped);
                                        int barX = unpinnedX + 8;
                                        int barY = cellTop + (bandCellH - barH) / 2;
                                        _dibSection.FillRectangle(barX, barY, barMaxW, barH, _altRowBgColor);
                                        if (barFillW > 0)
                                        {
                                            uint barColor = cellBuffer.DataBarColor != 0 ? cellBuffer.DataBarColor : _pinnedBorderColor;
                                            _dibSection.FillRectangle(barX, barY, barFillW, barH, barColor);
                                        }
                                        if (cellBuffer.HasIcon)
                                        {
                                            int iconSz = 10;
                                            DrawFormatRuleIcon(unpinnedX + 4, cellTop + (bandCellH - iconSz) / 2, iconSz, cellBuffer.IconSetStyle, cellBuffer.IconIndex);
                                        }
                                        if (!cellBuffer.Text.IsEmpty)
                                        {
                                            int iconPad = cellBuffer.HasIcon ? (cellBuffer.IconSetStyle == FormatIconSetStyle.RatingStars ? 22 : 16) : 0;
                                            RECT textRect = new RECT(unpinnedX + 4 + iconPad, cellTop, unpinnedX + colW - 4, cellTop + bandCellH);
                                            _dibSection.DrawText(cellBuffer.Text, ref textRect, cellBuffer.TextColor, cellBuffer.Alignment, textHeight);
                                        }
                                    }
                                    else
                                    {
                                        int iconPad = 0;
                                        if (cellBuffer.HasIcon)
                                        {
                                            int iconSz = 10;
                                            DrawFormatRuleIcon(unpinnedX + 4, cellTop + (bandCellH - iconSz) / 2, iconSz, cellBuffer.IconSetStyle, cellBuffer.IconIndex);
                                            iconPad = cellBuffer.IconSetStyle == FormatIconSetStyle.RatingStars ? 22 : 16;
                                        }
                                        RECT textRect = new RECT(unpinnedX + 4 + iconPad, cellTop, unpinnedX + colW - 4, cellTop + bandCellH);
                                        _dibSection.DrawText(cellBuffer.Text, ref textRect, cellBuffer.TextColor, cellBuffer.Alignment, textHeight);
                                    }
                                }

                                // Vertical Gridline spans full logical record
                                if (_showGridLines)
                                {
                                    _dibSection.FillRectangle(unpinnedX + colW - 1, currentY, 1, recordH, _gridLineColor);
                                }
                            }

                            unpinnedX += colW;
                        }

                        // (B) Draw Pinned Cells on top (fixed at 0..pinnedW)
                        int pinnedX = 0;
                        if (_enableMasterDetail)
                        {
                            bool isExp = _expandedMasterRows.Contains(r);
                            _dibSection.FillRectangle(0, currentY, _masterDetailColumnWidth, recordH, rowBg);
                            int gSize = 14;
                            int gx = (_masterDetailColumnWidth - gSize) / 2;
                            int gy = currentY + (recordH - gSize) / 2;
                            DrawMasterDetailGlyph(gx, gy, gSize, isExp);
                            if (_showGridLines)
                            {
                                _dibSection.FillRectangle(_masterDetailColumnWidth - 1, currentY, 1, recordH, _gridLineColor);
                            }
                            pinnedX += _masterDetailColumnWidth;
                        }

                        if (_showCheckBoxSelectorColumn)
                        {
                            int cbSize = 16;
                            int cbX = pinnedX + (CheckBoxColWidth - cbSize) / 2;
                            int cbY = currentY + (recordH - cbSize) / 2;
                            DrawCheckBoxGlyph(cbX, cbY, cbSize, isSelected ? CheckState.Checked : CheckState.Unchecked);
                            if (_showGridLines)
                            {
                                _dibSection.FillRectangle(pinnedX + CheckBoxColWidth - 1, currentY, 1, recordH, _gridLineColor);
                            }
                            pinnedX += CheckBoxColWidth;
                        }

                        for (int c = 0; c < totalCols; c++)
                        {
                            if (!_columns[c].IsVisible || !_columns[c].IsPinned) continue;
                            int colW = colWidths[c];
                            if (colW <= 0) continue;

                            cellBuffer.Reset();
                            cellBuffer.TextColor = rowTextBgr;
                            cellBuffer.BackColor = rowBg;
                            cellBuffer.Alignment = _columns[c].Alignment;

                            GetCellValueResolved(modelRow, c, ref cellBuffer);
                            ApplyFormatRulesToBuffer(c, ref cellBuffer);

                            GetBandCellVerticalBounds(_columns[c], out int pinBandYOff, out int pinBandH);
                            int pinCellTop = currentY + pinBandYOff;
                            RECT cellRect = new RECT(pinnedX, pinCellTop, pinnedX + colW, pinCellTop + pinBandH);

                            ApplyCellStyle(r, modelRow, c, isSelected, ref cellBuffer);

                            bool skipPinnedContent = hasCustomDrawCell
                                && RaiseCustomDraw(CustomDrawCell, ZGridDrawRegion.Cell, r, modelRow, c, ToClientRect(cellRect), isSelected, cellBuffer.Text.ToString(), textHeight);

                            if (cellBuffer.HasCustomBackground && !skipPinnedContent)
                            {
                                _dibSection.FillRectangle(cellRect.Left, cellRect.Top, colW, pinBandH, cellBuffer.BackColor);
                            }

                            bool isBlockSelected = !skipPinnedContent && (_selectionMode == ZeroGridSelectionMode.Block && _selectedBlock.Contains(r, c));
                            if (isBlockSelected)
                            {
                                _dibSection.FillRectangle(cellRect.Left, cellRect.Top, colW, pinBandH, _selectedBgColor);
                                if (r == _selectedBlock.TopRow)
                                    _dibSection.FillRectangle(cellRect.Left, cellRect.Top, colW, 2, _pinnedBorderColor);
                                if (r == _selectedBlock.BottomRow)
                                    _dibSection.FillRectangle(cellRect.Left, cellRect.Top + pinBandH - 2, colW, 2, _pinnedBorderColor);
                                if (c == _selectedBlock.LeftColumn)
                                    _dibSection.FillRectangle(cellRect.Left, cellRect.Top, 2, pinBandH, _pinnedBorderColor);
                                if (c == _selectedBlock.RightColumn)
                                    _dibSection.FillRectangle(cellRect.Right - 2, cellRect.Top, 2, pinBandH, _pinnedBorderColor);
                            }

                            bool isMergedWithPrevious = skipPinnedContent;
                            if (!skipPinnedContent && _columns[c].AllowCellMerge && r > 0
                                && _mergeCache.TryGet(this, r - 1, c, out ReadOnlySpan<char> prevPinnedText))
                            {
                                if (cellBuffer.Text.SequenceEqual(prevPinnedText)) isMergedWithPrevious = true;
                            }

                            if (!isMergedWithPrevious)
                            {
                                if (_columns[c].ColumnType == GridColumnType.Boolean)
                                {
                                    bool isChecked = IsTruthy(cellBuffer.Text);
                                    int cbSize = 15;
                                    int cbX = pinnedX + (colW - cbSize) / 2;
                                    int cbY = pinCellTop + (pinBandH - cbSize) / 2;
                                    DrawCheckBoxGlyph(cbX, cbY, cbSize, isChecked ? CheckState.Checked : CheckState.Unchecked);
                                }
                                else if (cellBuffer.DataBarPercent >= 0.0f)
                                {
                                    float clamped = Math.Max(0.0f, Math.Min(1.0f, cellBuffer.DataBarPercent));
                                    int barH = Math.Max(6, pinBandH - 8);
                                    int barMaxW = Math.Max(0, colW - 16);
                                    int barFillW = (int)(barMaxW * clamped);
                                    int barX = pinnedX + 8;
                                    int barY = pinCellTop + (pinBandH - barH) / 2;
                                    _dibSection.FillRectangle(barX, barY, barMaxW, barH, _altRowBgColor);
                                    if (barFillW > 0)
                                    {
                                        uint barColor = cellBuffer.DataBarColor != 0 ? cellBuffer.DataBarColor : _pinnedBorderColor;
                                        _dibSection.FillRectangle(barX, barY, barFillW, barH, barColor);
                                    }
                                    if (cellBuffer.HasIcon)
                                    {
                                        int iconSz = 10;
                                        DrawFormatRuleIcon(pinnedX + 4, pinCellTop + (pinBandH - iconSz) / 2, iconSz, cellBuffer.IconSetStyle, cellBuffer.IconIndex);
                                    }
                                    if (!cellBuffer.Text.IsEmpty)
                                    {
                                        int iconPad = cellBuffer.HasIcon ? (cellBuffer.IconSetStyle == FormatIconSetStyle.RatingStars ? 22 : 16) : 0;
                                        RECT textRect = new RECT(pinnedX + 4 + iconPad, pinCellTop, pinnedX + colW - 4, pinCellTop + pinBandH);
                                        _dibSection.DrawText(cellBuffer.Text, ref textRect, cellBuffer.TextColor, cellBuffer.Alignment, textHeight);
                                    }
                                }
                                else
                                {
                                    int iconPad = 0;
                                    if (cellBuffer.HasIcon)
                                    {
                                        int iconSz = 10;
                                        DrawFormatRuleIcon(pinnedX + 4, pinCellTop + (pinBandH - iconSz) / 2, iconSz, cellBuffer.IconSetStyle, cellBuffer.IconIndex);
                                        iconPad = cellBuffer.IconSetStyle == FormatIconSetStyle.RatingStars ? 22 : 16;
                                    }
                                    RECT textRect = new RECT(pinnedX + 4 + iconPad, pinCellTop, pinnedX + colW - 4, pinCellTop + pinBandH);
                                    _dibSection.DrawText(cellBuffer.Text, ref textRect, cellBuffer.TextColor, cellBuffer.Alignment, textHeight);
                                }
                            }

                            // Vertical Gridline
                            if (_showGridLines)
                            {
                                _dibSection.FillRectangle(cellRect.Right - 1, currentY, 1, recordH, _gridLineColor);
                            }

                            pinnedX += colW;
                        }

                        // Horizontal Gridline (draw per cell if merging is used to avoid cutting through merged cells)
                        if (!hasAnyMerge)
                        {
                            if (_showGridLines)
                            {
                                _dibSection.FillRectangle(0, currentY + recordH - 1, width, 1, _gridLineColor);
                            }
                        }
                        else
                        {
                            int hUnpinnedX = pinnedW - _scrollX;
                            for (int c = 0; c < totalCols; c++)
                            {
                                if (!_columns[c].IsVisible || _columns[c].IsPinned) continue;
                                int colW = colWidths[c];
                                if (colW > 0 && hUnpinnedX + colW > pinnedW && hUnpinnedX < width)
                                {
                                    bool mergesNext = _columns[c].AllowCellMerge && r + 1 < totalRows
                                        && _mergeCache.RowsMatch(this, r, r + 1, c);
                                    if (!mergesNext)
                                    {
                                        int segLeft = Math.Max(pinnedW, hUnpinnedX);
                                        int segRight = Math.Min(width, hUnpinnedX + colW);
                                        if (segRight > segLeft)
                                        {
                                            _dibSection.FillRectangle(segLeft, currentY + recordH - 1, segRight - segLeft, 1, _gridLineColor);
                                        }
                                    }
                                }
                                hUnpinnedX += colW;
                            }

                            int hPinnedX = 0;
                            if (_enableMasterDetail)
                            {
                                _dibSection.FillRectangle(0, currentY + recordH - 1, _masterDetailColumnWidth, 1, _gridLineColor);
                                hPinnedX += _masterDetailColumnWidth;
                            }
                            if (_showCheckBoxSelectorColumn)
                            {
                                _dibSection.FillRectangle(hPinnedX, currentY + recordH - 1, CheckBoxColWidth, 1, _gridLineColor);
                                hPinnedX += CheckBoxColWidth;
                            }

                            for (int c = 0; c < totalCols; c++)
                            {
                                if (!_columns[c].IsVisible || !_columns[c].IsPinned) continue;
                                int colW = colWidths[c];
                                if (colW > 0)
                                {
                                    bool mergesNext = _columns[c].AllowCellMerge && r + 1 < totalRows
                                        && _mergeCache.RowsMatch(this, r, r + 1, c);
                                    if (!mergesNext)
                                    {
                                        _dibSection.FillRectangle(hPinnedX, currentY + recordH - 1, colW, 1, _gridLineColor);
                                    }
                                    hPinnedX += colW;
                                }
                            }
                        }

                        if (_enableMasterDetail && _expandedMasterRows.Contains(r))
                        {
                            int detailY = currentY + recordH;
                            int detailH = _detailRowHeight;
                            _dibSection.FillRectangle(0, detailY, width, detailH, ToBgr(ZeroTheme.Colors.HeaderBackground));
                            _dibSection.FillRectangle(0, detailY, _masterDetailColumnWidth, detailH, _headerBgColor);
                            _dibSection.FillRectangle(_masterDetailColumnWidth - 1, detailY, 1, detailH, _pinnedBorderColor);
                            _dibSection.FillRectangle(0, detailY + detailH - 1, width, 1, _gridLineColor);

                            currentY += recordH + detailH;
                        }
                        else
                        {
                            currentY += recordH;
                        }
                    }

                    if (CustomDrawEmptySpace != null)
                    {
                        int emptyTop = Math.Min(currentY, height - footerH);
                        int emptyH = height - footerH - emptyTop;
                        if (emptyH > 0)
                        {
                            RaiseCustomDraw(CustomDrawEmptySpace, ZGridDrawRegion.EmptySpace, -1, -1, -1, new Rectangle(0, emptyTop, width, emptyH), false, null, textHeight);
                        }
                    }

                    // Pinned columns vertical accent border
                    if (pinnedW > 0)
                    {
                        _dibSection.FillRectangle(pinnedW - 2, 0, 2, height - footerH, _pinnedBorderColor);
                    }
                }
                else
                {
                    // Empty State
                    int emptyCenterY = (topOffset + height - footerH) / 2 - 20;
                    Rectangle emptyBounds = new Rectangle(0, topOffset, width, Math.Max(0, height - footerH - topOffset));

                    if (!RaiseCustomDraw(CustomDrawEmptySpace, ZGridDrawRegion.EmptySpace, -1, -1, -1, emptyBounds, false, null, textHeight))
                    {
                        _dibSection.SelectFont(_hHeaderFont);
                        RECT emptyTitleRect = new RECT(20, emptyCenterY, width - 20, emptyCenterY + 24);
                        _dibSection.DrawText("No matching data found".AsSpan(), ref emptyTitleRect, _headerTextColor, CellAlignment.Center, textHeight);

                        _dibSection.SelectFont(_hFont);
                        RECT emptySubRect = new RECT(20, emptyCenterY + 26, width - 20, emptyCenterY + 50);
                        _dibSection.DrawText("Try adjusting your search keywords or clearing active filters".AsSpan(), ref emptySubRect, _secondaryTextColor, CellAlignment.Center, textHeight);
                    }
                }

                // 2. Render Header Row (Always pinned on top)
                _dibSection.SelectFont(_hHeaderFont);
                int effHeaderH = EffectiveHeaderHeight;
                int bandDepth = (_bands.Count > 0) ? GetMaxBandDepth() : 0;
                int bandH = bandDepth * _headerHeight;
                _dibSection.FillRectangle(0, 0, width, effHeaderH, _headerBgColor);

                if (_bands.Count > 0)
                {
                    var bandEntries = GridBand.ComputeLayout(_bands, pinnedW - _scrollX, 0, _headerHeight, bandDepth);
                    for (int b = 0; b < bandEntries.Count; b++)
                    {
                        var entry = bandEntries[b];
                        if (entry.X + entry.Width > 0 && entry.X < width)
                        {
                            RECT bRect = new RECT(entry.X, entry.Y, entry.X + entry.Width, entry.Y + entry.Height);
                            _dibSection.FillRectangle(entry.X, entry.Y, entry.Width, entry.Height, _headerBgColor);
                            _dibSection.DrawText(entry.Band.Title.AsSpan(), ref bRect, _headerTextColor, CellAlignment.Center, textHeight);
                            _dibSection.FillRectangle(entry.X + entry.Width - 1, entry.Y, 1, entry.Height, _headerSeparatorColor);
                            _dibSection.FillRectangle(entry.X, entry.Y + entry.Height - 1, entry.Width, 1, _headerSeparatorColor);
                        }
                    }
                }

                // (A) Draw Unpinned Headers
                int unpinnedHdrX = pinnedW - _scrollX;
                for (int c = 0; c < totalCols; c++)
                {
                    if (!_columns[c].IsVisible || _columns[c].IsPinned) continue;
                    int colW = colWidths[c];
                    if (colW <= 0) continue;

                    if (unpinnedHdrX + colW > pinnedW && unpinnedHdrX < width)
                    {
                        RECT colRect = new RECT(unpinnedHdrX, bandH, unpinnedHdrX + colW, bandH + _headerHeight);
                        string text = _columns[c].HeaderText;

                        if (_isSorting && _sortingColumnIndex == c) text += " ⏳";
                        else if (_columns[c].SortOrder == SortDirection.Ascending) text += " ▲";
                        else if (_columns[c].SortOrder == SortDirection.Descending) text += " ▼";

                        if (!RaiseCustomDraw(CustomDrawColumnHeader, ZGridDrawRegion.ColumnHeader, -1, -1, c, ToClientRect(colRect), false, text, textHeight))
                        {
                            if (_isDraggingColumn && !_isExternalColumnDrag && c == _potentialDragColIndex)
                            {
                                _dibSection.FillRectangle(unpinnedHdrX, bandH, colW, _headerHeight, _selectedBgColor);
                                _dibSection.FillRectangle(unpinnedHdrX, bandH, colW, 2, _pinnedBorderColor);
                            }
                            _dibSection.DrawText(text.AsSpan(), ref colRect, _headerTextColor, _columns[c].Alignment, textHeight);
                        }
                        _dibSection.FillRectangle(unpinnedHdrX + colW - 1, bandH + 4, 1, _headerHeight - 8, _headerSeparatorColor);
                    }
                    unpinnedHdrX += colW;
                }

                // (B) Draw Pinned Headers
                int pinnedHdrX = 0;
                if (_enableMasterDetail)
                {
                    _dibSection.FillRectangle(0, bandH, _masterDetailColumnWidth, _headerHeight, _headerBgColor);
                    _dibSection.FillRectangle(_masterDetailColumnWidth - 1, bandH + 4, 1, _headerHeight - 8, _headerSeparatorColor);
                    pinnedHdrX += _masterDetailColumnWidth;
                }

                if (_showCheckBoxSelectorColumn)
                {
                    int cbSize = 16;
                    int cbX = pinnedHdrX + (CheckBoxColWidth - cbSize) / 2;
                    int cbY = bandH + (_headerHeight - cbSize) / 2;
                    CheckState allState = CheckState.Unchecked;
                    if (totalRows > 0)
                    {
                        int selCount = SelectedRowCount;
                        if (selCount == totalRows) allState = CheckState.Checked;
                        else if (selCount > 0) allState = CheckState.Indeterminate;
                    }
                    DrawCheckBoxGlyph(cbX, cbY, cbSize, allState);
                    _dibSection.FillRectangle(pinnedHdrX + CheckBoxColWidth - 1, bandH + 4, 1, _headerHeight - 8, _headerSeparatorColor);
                    pinnedHdrX += CheckBoxColWidth;
                }

                for (int c = 0; c < totalCols; c++)
                {
                    if (!_columns[c].IsVisible || !_columns[c].IsPinned) continue;
                    int colW = colWidths[c];
                    if (colW <= 0) continue;

                    RECT colRect = new RECT(pinnedHdrX, bandH, pinnedHdrX + colW, bandH + _headerHeight);
                    string text = _columns[c].HeaderText;

                    if (_isSorting && _sortingColumnIndex == c) text += " ⏳";
                    else if (_columns[c].SortOrder == SortDirection.Ascending) text += " ▲";
                    else if (_columns[c].SortOrder == SortDirection.Descending) text += " ▼";

                    if (!RaiseCustomDraw(CustomDrawColumnHeader, ZGridDrawRegion.ColumnHeader, -1, -1, c, ToClientRect(colRect), false, text, textHeight))
                    {
                        if (_isDraggingColumn && !_isExternalColumnDrag && c == _potentialDragColIndex)
                        {
                            _dibSection.FillRectangle(pinnedHdrX, bandH, colW, _headerHeight, _selectedBgColor);
                            _dibSection.FillRectangle(pinnedHdrX, bandH, colW, 2, _pinnedBorderColor);
                        }
                        _dibSection.DrawText(text.AsSpan(), ref colRect, _headerTextColor, _columns[c].Alignment, textHeight);
                    }
                    _dibSection.FillRectangle(pinnedHdrX + colW - 1, bandH + 4, 1, _headerHeight - 8, _headerSeparatorColor);

                    pinnedHdrX += colW;
                }

                _dibSection.FillRectangle(0, effHeaderH - 1, width, 1, _headerSeparatorColor);
                if (pinnedW > 0)
                {
                    _dibSection.FillRectangle(pinnedW - 2, 0, 2, effHeaderH, _pinnedBorderColor);
                }

                // 2.5. Render Auto Filter Row (if enabled)
                if (_showAutoFilterRow)
                {
                    int filterY = effHeaderH;
                    int filterH = _autoFilterRowHeight;
                    uint filterBg = _rowBgColor;
                    _dibSection.FillRectangle(0, filterY, width, filterH, filterBg);
                    _dibSection.SelectFont(_hFont);

                    // (A) Unpinned Filter Cells
                    int unpinnedFilterX = pinnedW - _scrollX;
                    for (int c = 0; c < totalCols; c++)
                    {
                        if (!_columns[c].IsVisible || _columns[c].IsPinned) continue;
                        int colW = colWidths[c];
                        if (colW <= 0) continue;

                        if (unpinnedFilterX + colW > pinnedW && unpinnedFilterX < width)
                        {
                            RECT textRect = new RECT(unpinnedFilterX + 6, filterY, unpinnedFilterX + colW - 6, filterY + filterH);
                            if (_columnFilters.TryGetValue(c, out var fText) && !string.IsNullOrEmpty(fText))
                            {
                                _dibSection.DrawText(fText.AsSpan(), ref textRect, _cellTextColor, CellAlignment.Left, textHeight);
                            }
                            else
                            {
                                _dibSection.DrawText("🔍 Filter...".AsSpan(), ref textRect, _secondaryTextColor, CellAlignment.Left, textHeight);
                            }
                            _dibSection.FillRectangle(unpinnedFilterX + colW - 1, filterY, 1, filterH, _gridLineColor);
                        }
                        unpinnedFilterX += colW;
                    }

                    // (B) Pinned Filter Cells
                    int pinnedFilterX = 0;
                    if (_enableMasterDetail)
                    {
                        _dibSection.FillRectangle(_masterDetailColumnWidth - 1, filterY, 1, filterH, _gridLineColor);
                        pinnedFilterX += _masterDetailColumnWidth;
                    }
                    if (_showCheckBoxSelectorColumn)
                    {
                        _dibSection.FillRectangle(pinnedFilterX + CheckBoxColWidth - 1, filterY, 1, filterH, _gridLineColor);
                        pinnedFilterX += CheckBoxColWidth;
                    }

                    for (int c = 0; c < totalCols; c++)
                    {
                        if (!_columns[c].IsVisible || !_columns[c].IsPinned) continue;
                        int colW = colWidths[c];
                        if (colW <= 0) continue;

                        RECT textRect = new RECT(pinnedFilterX + 6, filterY, pinnedFilterX + colW - 6, filterY + filterH);
                        if (_columnFilters.TryGetValue(c, out var fText) && !string.IsNullOrEmpty(fText))
                        {
                            _dibSection.DrawText(fText.AsSpan(), ref textRect, _cellTextColor, CellAlignment.Left, textHeight);
                        }
                        else
                        {
                            _dibSection.DrawText("🔍 Filter...".AsSpan(), ref textRect, _secondaryTextColor, CellAlignment.Left, textHeight);
                        }
                        _dibSection.FillRectangle(pinnedFilterX + colW - 1, filterY, 1, filterH, _gridLineColor);
                        pinnedFilterX += colW;
                    }

                    // Filter Row Bottom Border
                    _dibSection.FillRectangle(0, filterY + filterH - 1, width, 1, _gridLineColor);
                    if (pinnedW > 0)
                    {
                        _dibSection.FillRectangle(pinnedW - 2, filterY, 2, filterH, _pinnedBorderColor);
                    }
                }

                // Drag-and-Drop Column Reordering / Restore Insertion Guide Indicator
                if (_isDraggingColumn &&
                    (_dragAction == GridColumnDragAction.Reorder || _dragAction == GridColumnDragAction.Restore) &&
                    _dragTargetColIndex >= 0)
                {
                    int indicatorX = GetColumnHeaderScreenX(_dragTargetColIndex, _dragTargetIsPinnedZone);
                    indicatorX = Math.Max(1, Math.Min(width - 2, indicatorX));
                    int guideTop = bandH;
                    int guideH = _headerHeight;
                    _dibSection.FillRectangle(indicatorX - 1, guideTop, 3, guideH, _pinnedBorderColor);
                    _dibSection.FillRectangle(indicatorX - 5, guideTop, 11, 2, _pinnedBorderColor);
                    _dibSection.FillRectangle(indicatorX - 3, guideTop + 2, 7, 2, _pinnedBorderColor);
                    _dibSection.FillRectangle(indicatorX - 3, guideTop + guideH - 4, 7, 2, _pinnedBorderColor);
                    _dibSection.FillRectangle(indicatorX - 5, guideTop + guideH - 2, 11, 2, _pinnedBorderColor);
                }

                // 3. Render Footer Summary Bar (if enabled)
                if (ShowFooter && footerH > 0)
                {
                    int footerY = height - footerH;
                    _dibSection.FillRectangle(0, footerY, width, footerH, _footerBgColor);
                    _dibSection.FillRectangle(0, footerY, width, 1, _headerSeparatorColor);
                    _dibSection.SelectFont(_hHeaderFont);

                    // (A) Unpinned Footer summaries
                    int unpinnedFootX = pinnedW - _scrollX;
                    for (int c = 0; c < totalCols; c++)
                    {
                        if (!_columns[c].IsVisible || _columns[c].IsPinned) continue;
                        int colW = colWidths[c];
                        if (colW <= 0) continue;

                        if (unpinnedFootX + colW > pinnedW && unpinnedFootX < width)
                        {
                            string summaryText = GetColumnSummaryText(c);
                            RECT fRect = new RECT(unpinnedFootX + 6, footerY, unpinnedFootX + colW - 6, footerY + footerH);
                            if (!RaiseCustomDraw(CustomDrawFooterCell, ZGridDrawRegion.FooterCell, -1, -1, c, new Rectangle(unpinnedFootX, footerY, colW, footerH), false, summaryText, textHeight)
                                && !string.IsNullOrEmpty(summaryText))
                            {
                                _dibSection.DrawText(summaryText.AsSpan(), ref fRect, _footerTextColor,_columns[c].Alignment, textHeight);
                            }
                            _dibSection.FillRectangle(unpinnedFootX + colW - 1, footerY + 3, 1, footerH - 6, _headerSeparatorColor);
                        }
                        unpinnedFootX += colW;
                    }

                    // (B) Pinned Footer summaries
                    int pinnedFootX = _showCheckBoxSelectorColumn ? CheckBoxColWidth : 0;
                    if (_showCheckBoxSelectorColumn)
                    {
                        _dibSection.FillRectangle(CheckBoxColWidth - 1, footerY + 3, 1, footerH - 6, _headerSeparatorColor);
                    }

                    for (int c = 0; c < totalCols; c++)
                    {
                        if (!_columns[c].IsVisible || !_columns[c].IsPinned) continue;
                        int colW = colWidths[c];
                        if (colW <= 0) continue;

                        string summaryText = GetColumnSummaryText(c);
                        RECT fRect = new RECT(pinnedFootX + 6, footerY, pinnedFootX + colW - 6, footerY + footerH);
                        if (!RaiseCustomDraw(CustomDrawFooterCell, ZGridDrawRegion.FooterCell, -1, -1, c, new Rectangle(pinnedFootX, footerY, colW, footerH), false, summaryText, textHeight)
                            && !string.IsNullOrEmpty(summaryText))
                        {
                            _dibSection.DrawText(summaryText.AsSpan(), ref fRect, _footerTextColor,_columns[c].Alignment, textHeight);
                        }
                        _dibSection.FillRectangle(pinnedFootX + colW - 1, footerY + 3, 1, footerH - 6, _headerSeparatorColor);
                        pinnedFootX += colW;
                    }

                    if (pinnedW > 0)
                    {
                        _dibSection.FillRectangle(pinnedW - 2, footerY, 2, footerH, _pinnedBorderColor);
                    }
                }

                // Paint optional NewItemRow band and RowPreview overlay before presenting
                PaintNewItemRowIfEnabled(width, height, topOffset, footerH, textHeight);
                PaintRowPreviewIfEnabled(width, height, topOffset, footerH, textHeight);

                // 4. BitBlt to Screen in <0.5ms
                _dibSection.BitBltTo(hdc, 0, 0, width, height);
                }
            }
            finally
            {
                e.Graphics.ReleaseHdc(hdc);
            }

            if (Focused && ShowFocusCues && Enabled)
            {
                PaintHelper.DrawFocusRing(e.Graphics, ClientRectangle, ZeroTheme.Palette.FocusRing, 0);
            }
        }

        private void RenderCardView(int width, int height, int textHeight)
        {
            int totalRows = VisualRowCount;
            if (_dataSource == null || totalRows <= 0 || _columns.Count <= 0) return;

            _cardLayout.UpdateLayout(width, totalRows);
            _cardLayout.GetVisibleRange(_scrollY, height, totalRows, out int startCard, out int endCard);

            uint cardBg = _cardBgColor;
            uint cardBorder = _cardBorderColor;
            uint cardSelectedBg = _selectedBgColor;
            uint cardSelectedBorder = _pinnedBorderColor;
            uint titleColor = _cellTextColor;
            uint selectedTitleColor = _selectedTextColor;
            uint labelColor = _secondaryTextColor;

            CellValueBuffer cellBuffer = new CellValueBuffer();

            for (int i = startCard; i <= endCard && i < totalRows; i++)
            {
                _cardLayout.GetCardBounds(i, _scrollY, out int cx, out int cy, out int cw, out int ch);
                if (cy + ch < 0 || cy > height) continue;

                int modelRow = GetModelRowIndex(i);
                if (modelRow < 0) continue;

                bool isSelected = IsVisualRowSelected(i);

                uint bg = isSelected ? cardSelectedBg : cardBg;
                uint border = isSelected ? cardSelectedBorder : cardBorder;

                if (RaiseRowStyle(i, modelRow, isSelected, false) is ZGridStyleEventArgs cardStyle && cardStyle.BackColor is Color cardBack)
                {
                    bg = ToBgr(cardBack);
                }

                if (RaiseCustomDraw(CustomDrawCard, ZGridDrawRegion.Card, i, modelRow, -1, new Rectangle(cx, cy, cw, ch), isSelected, null, textHeight))
                {
                    continue;
                }

                // Card background & 1px border
                _dibSection.FillRectangle(cx, cy, cw, ch, bg);
                _dibSection.FillRectangle(cx, cy, cw, 1, border);
                _dibSection.FillRectangle(cx, cy + ch - 1, cw, 1, border);
                _dibSection.FillRectangle(cx, cy, 1, ch, border);
                _dibSection.FillRectangle(cx + cw - 1, cy, 1, ch, border);

                int fieldY = cy + 8;
                int maxFieldY = cy + ch - 8;

                // 1. Title / Key Field (First visible column)
                _dibSection.SelectFont(_hHeaderFont);
                int firstVisibleCol = -1;
                for (int c = 0; c < _columns.Count; c++)
                {
                    if (_columns[c].IsVisible)
                    {
                        firstVisibleCol = c;
                        break;
                    }
                }

                if (firstVisibleCol >= 0)
                {
                    cellBuffer.Reset();
                    GetCellValueResolved(modelRow, firstVisibleCol, ref cellBuffer);
                    RECT titleRect = new RECT(cx + 10, fieldY, cx + cw - 10, fieldY + textHeight + 2);
                    _dibSection.DrawText(cellBuffer.Text, ref titleRect, isSelected ? selectedTitleColor : titleColor, CellAlignment.Left, textHeight);
                    fieldY += textHeight + 6;

                    // Divider below title
                    _dibSection.FillRectangle(cx + 8, fieldY, cw - 16, 1, border);
                    fieldY += 6;
                }

                // 2. Field slots
                _dibSection.SelectFont(_hFont);
                int fieldCount = 0;
                for (int c = 0; c < _columns.Count; c++)
                {
                    if (!_columns[c].IsVisible || c == firstVisibleCol) continue;
                    if (fieldY + textHeight > maxFieldY) break;

                    cellBuffer.Reset();
                    GetCellValueResolved(modelRow, c, ref cellBuffer);

                    if (_viewType == GridViewType.TileView && fieldCount >= 2) break;

                    // Label (left)
                    string label = _columns[c].HeaderText + ":";
                    RECT labelRect = new RECT(cx + 10, fieldY, cx + (cw / 2) - 4, fieldY + textHeight);
                    _dibSection.DrawText(label.AsSpan(), ref labelRect, labelColor, CellAlignment.Left, textHeight);

                    // Value (right)
                    RECT valRect = new RECT(cx + (cw / 2), fieldY, cx + cw - 10, fieldY + textHeight);
                    _dibSection.DrawText(cellBuffer.Text, ref valRect, isSelected ? selectedTitleColor : titleColor, CellAlignment.Right, textHeight);

                    fieldY += textHeight + 4;
                    fieldCount++;
                }
            }
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // Do nothing: zero flicker
        }



        [Browsable(false)]
        public IReadOnlyList<ZeroColumn> VisibleColumns
        {
            get
            {
                var list = new List<ZeroColumn>();
                for (int i = 0; i < _columns.Count; i++)
                {
                    if (_columns[i].IsVisible) list.Add(_columns[i]);
                }
                return list;
            }
        }

        public string GetCellDisplayText(int visualRow, int colIndex)
        {
            if (_dataSource == null || visualRow < 0 || visualRow >= VisualRowCount || colIndex < 0 || colIndex >= _columns.Count)
                return string.Empty;

            int modelRow = GetModelRowIndex(visualRow);
            if (modelRow < 0) return string.Empty;

            CellValueBuffer buf = new CellValueBuffer();
            GetCellValueResolved(modelRow, colIndex, ref buf);
            return buf.Text.ToString();
        }

        public int GetColumnX(int colIndex)
        {
            if (colIndex < 0 || colIndex >= _columns.Count) return 0;
            int pinnedW = GetPinnedColumnsWidth();
            int cellX;
            if (_columns[colIndex].IsPinned)
            {
                cellX = (_enableMasterDetail ? _masterDetailColumnWidth : 0) + (_showCheckBoxSelectorColumn ? CheckBoxColWidth : 0);
                for (int c = 0; c < colIndex; c++)
                {
                    if (_columns[c].IsVisible && _columns[c].IsPinned) cellX += _columns[c].Width;
                }
            }
            else
            {
                cellX = pinnedW - _scrollX;
                for (int c = 0; c < colIndex; c++)
                {
                    if (_columns[c].IsVisible && !_columns[c].IsPinned) cellX += _columns[c].Width;
                }
            }
            return cellX;
        }

        public Rectangle GetCellRectangle(int visualRow, int colIndex)
        {
            return GetBandAwareCellRectangle(visualRow, colIndex);
        }


        /// <summary>
        /// Per-frame cache of raw cell text for merge-enabled columns. Holds a three-row ring (previous, current,
        /// next) so each merge comparison reuses already-resolved neighbors instead of re-reading them from the
        /// data source several times per cell and frame.
        /// </summary>
        private sealed class CellMergeRowCache
        {
            private const int Slots = 3;
            private char[][] _text = Array.Empty<char[]>();
            private int[] _length = Array.Empty<int>();
            private int[] _row = Array.Empty<int>();
            private int _columns;

            /// <summary>Invalidates all cached rows; must be called at the start of every frame.</summary>
            public void BeginFrame(int columnCount)
            {
                int needed = Math.Max(0, columnCount) * Slots;
                if (_text.Length < needed)
                {
                    var text = new char[needed][];
                    Array.Copy(_text, text, _text.Length);
                    _text = text;
                    Array.Resize(ref _length, needed);
                    Array.Resize(ref _row, needed);
                }
                _columns = columnCount;
                for (int i = 0; i < needed; i++)
                {
                    _row[i] = int.MinValue;
                }
            }

            /// <summary>
            /// Gets the raw text of a data cell; returns false for group/invalid rows.
            /// The span is valid until the same slot is reused for another row.
            /// </summary>
            public bool TryGet(ZGrid grid, int visualRow, int column, out ReadOnlySpan<char> text)
            {
                text = ReadOnlySpan<char>.Empty;
                if (visualRow < 0 || column < 0 || column >= _columns) return false;

                int index = (visualRow % Slots) * _columns + column;
                if (_row[index] != visualRow)
                {
                    _row[index] = visualRow;
                    int modelRow = grid.GetModelRowIndex(visualRow);
                    if (modelRow < 0)
                    {
                        _length[index] = -1;
                    }
                    else
                    {
                        CellValueBuffer buffer = new CellValueBuffer();
                        grid.GetCellValueResolved(modelRow, column, ref buffer);
                        ReadOnlySpan<char> source = buffer.Text;
                        char[]? store = _text[index];
                        if (store == null || store.Length < source.Length)
                        {
                            store = new char[Math.Max(16, source.Length)];
                            _text[index] = store;
                        }
                        source.CopyTo(store);
                        _length[index] = source.Length;
                    }
                }

                int length = _length[index];
                if (length < 0) return false;
                text = new ReadOnlySpan<char>(_text[index], 0, length);
                return true;
            }

            /// <summary>Returns true when both rows are data rows whose cell texts are equal.</summary>
            public bool RowsMatch(ZGrid grid, int rowA, int rowB, int column)
            {
                return TryGet(grid, rowA, column, out ReadOnlySpan<char> a)
                    && TryGet(grid, rowB, column, out ReadOnlySpan<char> b)
                    && a.SequenceEqual(b);
            }
        }
    }
}
