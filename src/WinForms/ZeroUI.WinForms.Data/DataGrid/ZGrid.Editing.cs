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
        private void AutoFilterEditor_TextChanged(object? sender, EventArgs e)
        {
            if (_editingAutoFilterCol >= 0 && _editingAutoFilterCol < _columns.Count)
            {
                string txt = _autoFilterEditor.Text.Trim();
                if (string.IsNullOrEmpty(txt))
                {
                    _columnFilters.Remove(_editingAutoFilterCol);
                }
                else
                {
                    _columnFilters[_editingAutoFilterCol] = txt;
                }
                ApplyColumnFilters();
            }
        }

        private void AutoFilterEditor_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                if (_editingAutoFilterCol >= 0)
                {
                    _columnFilters.Remove(_editingAutoFilterCol);
                    ApplyColumnFilters();
                }
                _autoFilterEditor.Visible = false;
                _editingAutoFilterCol = -1;
                Invalidate();
                Focus();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Enter)
            {
                _autoFilterEditor.Visible = false;
                _editingAutoFilterCol = -1;
                Invalidate();
                Focus();
                e.Handled = true;
            }
        }

        private void StartAutoFilterEdit(int colIndex)
        {
            if (colIndex < 0 || colIndex >= _columns.Count || !_showAutoFilterRow) return;

            var rect = GetAutoFilterCellRectangle(colIndex);
            if (rect.Width <= 0 || rect.Height <= 0) return;

            _editingAutoFilterCol = colIndex;
            _autoFilterEditor.Font = Font;
            _autoFilterEditor.BackColor = ZeroTheme.Colors.Surface;
            _autoFilterEditor.ForeColor = ZeroTheme.Colors.TextPrimary;
            _autoFilterEditor.SetBounds(rect.X + 2, rect.Y + 2, rect.Width - 4, rect.Height - 4);
            _autoFilterEditor.Text = _columnFilters.TryGetValue(colIndex, out var f) ? f : string.Empty;
            _autoFilterEditor.Visible = true;
            _autoFilterEditor.BringToFront();
            _autoFilterEditor.Focus();
            _autoFilterEditor.SelectAll();
        }

        public Rectangle GetAutoFilterCellRectangle(int colIndex)
        {
            if (!_showAutoFilterRow || colIndex < 0 || colIndex >= _columns.Count) return Rectangle.Empty;

            int filterY = EffectiveHeaderHeight;
            int filterH = _autoFilterRowHeight;
            int pinnedW = GetPinnedColumnsWidth();

            int cellX;
            if (_columns[colIndex].IsPinned)
            {
                cellX = _showCheckBoxSelectorColumn ? CheckBoxColWidth : 0;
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

            return new Rectangle(cellX, filterY, _columns[colIndex].Width, filterH);
        }

        private void ToggleBooleanCell(int visualRow, int colIndex)
        {
            if (_dataSource == null || visualRow < 0 || visualRow >= VisualRowCount || colIndex < 0 || colIndex >= _columns.Count) return;
            var col = _columns[colIndex];
            if (col.ReadOnly || !col.IsVisible) return;

            int modelRow = GetModelRowIndex(visualRow);
            if (modelRow < 0) return;
            if (_dataSource is IZeroEditableSource editable && !editable.IsCellEditable(modelRow, colIndex)) return;

            CellValueBuffer buf = new CellValueBuffer();
            GetCellValueResolved(modelRow, colIndex, ref buf);
            bool isTrue = IsTruthy(buf.Text);
            string curVal = buf.Text.ToString();
            string newVal = isTrue ? "false" : "true";

            var validatingArgs = new CellValidatingEventArgs(visualRow, modelRow, colIndex, curVal, newVal);
            CellValidating?.Invoke(this, validatingArgs);
            if (!validatingArgs.Cancel)
            {
                if (colIndex >= 0 && colIndex < _columns.Count && _columns[colIndex].IsUnbound)
                {
                    SetUnboundCellValue(modelRow, colIndex, newVal);
                }
                else if (_dataSource is IZeroEditableSource editableSrc)
                {
                    editableSrc.SetCellValue(modelRow, colIndex, newVal);
                }
                CellValueChanged?.Invoke(this, new CellValueChangedEventArgs(visualRow, modelRow, colIndex, curVal, newVal));
                Invalidate();
            }
            else if (!string.IsNullOrEmpty(validatingArgs.ErrorMessage))
            {
                var form = FindForm();
                if (form != null)
                {
                    ZToastNotification.Warning(form, validatingArgs.ErrorMessage!);
                }
            }
        }

        public void BestFitColumn(int columnIndex)
        {
            if (_dataSource == null || columnIndex < 0 || columnIndex >= _columns.Count) return;

            var col = _columns[columnIndex];
            if (!col.IsVisible) return;

            int maxW = TextRenderer.MeasureText(col.HeaderText, Font).Width + 28;
            int totalRows = _rowIndexMap.ActiveCount;
            int sampleCount = Math.Min(300, totalRows);
            CellValueBuffer buf = new CellValueBuffer();

            for (int r = 0; r < sampleCount; r++)
            {
                int modelRow = _rowIndexMap[r];
                buf.Reset();
                GetCellValueResolved(modelRow, columnIndex, ref buf);
                string txt = buf.Text.ToString();
                if (!string.IsNullOrEmpty(txt))
                {
                    int w = TextRenderer.MeasureText(txt, Font).Width + 18;
                    if (w > maxW) maxW = w;
                }
            }

            col.Width = Math.Max(col.MinWidth, Math.Min(col.MaxWidth, maxW));
            UpdateScrollBars();
            Invalidate();
        }

        public void BestFitColumns()
        {
            if (_dataSource == null || _columns.Count == 0) return;
            for (int i = 0; i < _columns.Count; i++)
            {
                if (_columns[i].IsVisible)
                {
                    BestFitColumn(i);
                }
            }
        }

        public void AutoFitColumnWidth(int columnIndex)
        {
            if (columnIndex < 0 || columnIndex >= _columns.Count) return;
            var col = _columns[columnIndex];
            int maxW = TextRenderer.MeasureText(col.HeaderText, Font).Width + 32;

            if (_dataSource != null)
            {
                int sampleCount = Math.Min(200, _rowIndexMap.ActiveCount);
                CellValueBuffer buf = new CellValueBuffer();
                for (int i = 0; i < sampleCount; i++)
                {
                    int modelRow = _rowIndexMap[i];
                    GetCellValueResolved(modelRow, columnIndex, ref buf);
                    if (buf.Text.Length > 0)
                    {
                        int w = TextRenderer.MeasureText(buf.Text.ToString(), Font).Width + 24;
                        if (w > maxW) maxW = w;
                    }
                }
            }

            col.Width = Math.Max(col.MinWidth, Math.Min(col.MaxWidth, maxW));
            UpdateScrollBars();
            Invalidate();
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


        public void ShowPrintPreview(IWin32Window? owner = null)
        {
            using (var printer = new GridPrintManager(this))
            {
                printer.ShowPrintPreview(owner);
            }
        }

        public void Print(System.Drawing.Printing.PrinterSettings? settings = null)
        {
            using (var printer = new GridPrintManager(this))
            {
                printer.Print(settings);
            }
        }

        /// <summary>
        /// Exports the current visual row set to a simple multipage PDF (column headers + cell text).
        /// </summary>
        public Task<int> ExportToPdfAsync(
            string path,
            string? title = "ZeroUI DataGrid Export",
            IProgress<int>? progress = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(path))
                throw new ArgumentException("File path cannot be empty.", nameof(path));
            if (_dataSource == null)
                throw new InvalidOperationException("DataSource must be set before exporting to PDF.");

            return GridExporter.ExportToPdfAsync(
                _dataSource,
                this,
                path,
                title,
                progress,
                cancellationToken);
        }

        public void StartEdit(int visualRow, int colIndex)
        {
            if (_dataSource == null || visualRow < 0 || visualRow >= VisualRowCount ||
                colIndex < 0 || colIndex >= _columns.Count) return;

            if (_groupedMap.HasGrouping && visualRow < _groupedMap.ActiveCount && _groupedMap[visualRow].IsGroup) return;

            var col = _columns[colIndex];
            if (col.ReadOnly || !col.IsVisible) return;

            int modelRow = GetModelRowIndex(visualRow);
            if (modelRow < 0) return;

            if (_dataSource is IZeroEditableSource editable && !editable.IsCellEditable(modelRow, colIndex))
            {
                return;
            }

            // Boolean columns toggle directly without opening floating controls
            if (col.ColumnType == GridColumnType.Boolean)
            {
                ToggleBooleanCell(visualRow, colIndex);
                return;
            }

            if (_isEditing)
            {
                CommitEdit();
            }

            EnsureRowVisible(visualRow);

            var rect = GetCellRectangle(visualRow, colIndex);
            if (rect.Width <= 0 || rect.Height <= 0) return;

            CellValueBuffer buf = new CellValueBuffer();
            GetCellValueResolved(modelRow, colIndex, ref buf);
            string val = buf.Text.ToString();

            var showingArgs = new CellEditorShowingEventArgs(visualRow, modelRow, colIndex);
            CellEditorShowing?.Invoke(this, showingArgs);
            if (showingArgs.Cancel) return;

            // Resolve dynamic repository item
            IRepositoryItem? resolvedRepository = col.ColumnEdit as IRepositoryItem;
            if (CustomRowCellEdit != null)
            {
                var repArgs = new CustomRowCellEditEventArgs(visualRow, modelRow, col, resolvedRepository);
                CustomRowCellEdit.Invoke(this, repArgs);
                resolvedRepository = repArgs.RepositoryItem;
            }

            Control editor;
            if (showingArgs.CustomEditor != null)
            {
                editor = showingArgs.CustomEditor;
            }
            else if (resolvedRepository is IRepositoryItemWinForms repWf)
            {
                editor = repWf.CreateInPlaceEditor();
                if (editor is TextBox tbRep) tbRep.Text = val;
                else if (editor is ZSpinEdit spRep && decimal.TryParse(val.Replace(",", ""), NumberStyles.Any, CultureInfo.InvariantCulture, out var n)) spRep.Value = n;
                else if (editor is ZDateEdit deRep && DateTime.TryParse(val, out var d)) deRep.Value = d;
                else if (editor is CheckBox cbRep && bool.TryParse(val, out var b)) cbRep.Checked = b;
                else if (editor is ZGridLookupEdit gleRep)
                {
                    gleRep.EditValue = val;
                    gleRep.SelectionChanged += (s, e) => CommitEdit();
                }
                else if (editor is ZLookUpEdit lueRep)
                {
                    lueRep.EditValue = val;
                    lueRep.SelectedItemChanged += (s, e) => CommitEdit();
                }
                else if (editor is ZComboBox cmbRep)
                {
                    cmbRep.Text = val;
                    cmbRep.SelectedIndexChanged += (s, e) => CommitEdit();
                }
                editor.KeyDown += (s, e) =>
                {
                    if (e.KeyCode == Keys.Enter) CommitEdit();
                    else if (e.KeyCode == Keys.Escape) CancelEdit();
                };
                editor.LostFocus += (s, e) => CommitEdit();
                Controls.Add(editor);
            }
            else if (col.ColumnType == GridColumnType.Masked || !string.IsNullOrEmpty(col.Mask))
            {
                _maskedEditor.Mask = col.Mask ?? "";
                _maskedEditor.Text = val;
                editor = _maskedEditor;
            }
            else if (col.ColumnType == GridColumnType.Numeric)
            {
                if (decimal.TryParse(val.Replace(",", ""), NumberStyles.Any, CultureInfo.InvariantCulture, out var numVal))
                {
                    _numericEditor.Value = numVal;
                }
                else
                {
                    _numericEditor.Value = 0;
                }
                editor = _numericEditor;
            }
            else if (col.ColumnType == GridColumnType.DateTime)
            {
                if (DateTime.TryParse(val, out var dtVal))
                {
                    _dateEditor.Value = dtVal;
                }
                else
                {
                    _dateEditor.Value = DateTime.Today;
                }
                editor = _dateEditor;
            }
            else
            {
                _inPlaceEditor.Text = val;
                editor = _inPlaceEditor;
            }

            _activeInPlaceEditor = editor;
            _isEditing = true;
            _editingVisualRow = visualRow;
            _editingColIndex = colIndex;

            editor.Font = Font;
            editor.SetBounds(rect.X + 1, rect.Y + 1, rect.Width - 2, rect.Height - 2);
            editor.Visible = true;
            editor.BringToFront();
            editor.Focus();
            if (editor is TextBox tb) tb.SelectAll();

            CellBeginEdit?.Invoke(this, EventArgs.Empty);
        }

        public void CommitEdit()
        {
            if (!_isEditing || _dataSource == null || _activeInPlaceEditor == null) return;

            int visualRow = _editingVisualRow;
            int colIndex = _editingColIndex;
            string newText = string.Empty;

            if (_activeInPlaceEditor is ZMaskBox mtb)
            {
                newText = mtb.Text;
            }
            else if (_activeInPlaceEditor is CheckBox cb)
            {
                newText = cb.Checked.ToString();
            }
            else if (_activeInPlaceEditor is ZGridLookupEdit gle)
            {
                newText = gle.SelectedValue?.ToString() ?? gle.SelectedText;
            }
            else if (_activeInPlaceEditor is ZLookUpEdit lue)
            {
                newText = lue.SelectedKey ?? lue.SelectedItem?.DisplayText ?? lue.Text;
            }
            else if (_activeInPlaceEditor is ZComboBox cmb)
            {
                newText = cmb.SelectedItem?.ToString() ?? cmb.Text;
            }
            else if (_activeInPlaceEditor is TextBox tb)
            {
                newText = tb.Text;
            }
            else if (_activeInPlaceEditor is ZSpinEdit nb)
            {
                newText = nb.Value.ToString(CultureInfo.InvariantCulture);
            }
            else if (_activeInPlaceEditor is ZDateEdit dp)
            {
                newText = dp.Value.ToString(dp.DateFormat);
            }
            else
            {
                newText = _activeInPlaceEditor.Text;
            }

            if (visualRow >= 0 && visualRow < VisualRowCount && colIndex >= 0 && colIndex < _columns.Count)
            {
                var col = _columns[colIndex];
                if (col.CustomValidator != null)
                {
                    var (isValid, errMsg) = col.CustomValidator(newText);
                    if (!isValid)
                    {
                        var form = FindForm();
                        if (form != null)
                        {
                            ZToastNotification.Warning(form, errMsg ?? "Validation failed");
                        }
                        _activeInPlaceEditor.Focus();
                        return;
                    }
                }

                int modelRow = GetModelRowIndex(visualRow);
                if (modelRow >= 0)
                {
                    CellValueBuffer buf = new CellValueBuffer();
                    GetCellValueResolved(modelRow, colIndex, ref buf);
                    string oldText = buf.Text.ToString();

                    if (oldText != newText)
                    {
                        var validatingArgs = new CellValidatingEventArgs(visualRow, modelRow, colIndex, oldText, newText);
                        CellValidating?.Invoke(this, validatingArgs);
                        if (validatingArgs.Cancel)
                        {
                            if (!string.IsNullOrEmpty(validatingArgs.ErrorMessage))
                            {
                                var form = FindForm();
                                if (form != null)
                                {
                                    ZToastNotification.Warning(form, validatingArgs.ErrorMessage!);
                                }
                            }
                            _activeInPlaceEditor.Focus();
                            return;
                        }

                        if (_dataSource is IZeroEditableSource editable)
                        {
                            editable.SetCellValue(modelRow, colIndex, newText);
                        }
                        CellValueChanged?.Invoke(this, new CellValueChangedEventArgs(visualRow, modelRow, colIndex, oldText, newText));
                        Invalidate();
                    }
                }
            }

            if (_activeInPlaceEditor != null)
            {
                _activeInPlaceEditor.Visible = false;
                if (_activeInPlaceEditor != _inPlaceEditor &&
                    _activeInPlaceEditor != _numericEditor &&
                    _activeInPlaceEditor != _dateEditor &&
                    _activeInPlaceEditor != _maskedEditor)
                {
                    Controls.Remove(_activeInPlaceEditor);
                    _activeInPlaceEditor.Dispose();
                }
                _activeInPlaceEditor = null;
            }

            _isEditing = false;
            _editingVisualRow = -1;
            _editingColIndex = -1;

            CellEndEdit?.Invoke(this, EventArgs.Empty);
        }

        public void CancelEdit()
        {
            if (!_isEditing) return;

            if (_activeInPlaceEditor != null)
            {
                _activeInPlaceEditor.Visible = false;
                if (_activeInPlaceEditor != _inPlaceEditor &&
                    _activeInPlaceEditor != _numericEditor &&
                    _activeInPlaceEditor != _dateEditor &&
                    _activeInPlaceEditor != _maskedEditor)
                {
                    Controls.Remove(_activeInPlaceEditor);
                    _activeInPlaceEditor.Dispose();
                }
                _activeInPlaceEditor = null;
            }
            _isEditing = false;
            _editingVisualRow = -1;
            _editingColIndex = -1;

            CellEndEdit?.Invoke(this, EventArgs.Empty);
            Invalidate();
            Focus();
        }

        private void InPlaceEditor_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                CommitEdit();
                if (_selectedVisualRow < VisualRowCount - 1)
                {
                    SelectedVisualRow++;
                    EnsureRowVisible(_selectedVisualRow);
                }
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Escape)
            {
                CancelEdit();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Tab)
            {
                int nextCol = _editingColIndex + 1;
                int nextRow = _editingVisualRow;
                CommitEdit();
                while (nextCol < _columns.Count && (_columns[nextCol].ReadOnly || !_columns[nextCol].IsVisible))
                {
                    nextCol++;
                }
                if (nextCol < _columns.Count)
                {
                    StartEdit(nextRow, nextCol);
                }
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        private void UpdateInPlaceEditorBounds()
        {
            if (!_isEditing || _editingVisualRow < 0 || _editingColIndex < 0 || _activeInPlaceEditor == null) return;
            var rect = GetCellRectangle(_editingVisualRow, _editingColIndex);
            int topOffset = EffectiveHeaderHeight + (_showAutoFilterRow ? _autoFilterRowHeight : 0);
            int footerH = ShowFooter ? _footerHeight : 0;
            if (rect.Y < topOffset || rect.Bottom > ClientSize.Height - footerH)
            {
                CommitEdit();
            }
            else
            {
                _activeInPlaceEditor.SetBounds(rect.X + 1, rect.Y + 1, rect.Width - 2, rect.Height - 2);
            }
        }
    }
}
