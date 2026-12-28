using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Reflection;
using System.Windows.Forms;
using ZeroUI.Core.Data;
using ZeroUI.Core.Theme;
using ZeroUI.WinForms.Base;
using ZeroUI.WinForms.Icons;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Data
{
    /// <summary>
    /// Vertical multi-record grid displaying field captions along the left axis and 1..N records side-by-side.
    /// Supports collapsible category rows, auto-generated rows, inline editing, and dynamic theme sync.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Data")]
    [Description("Vertical multi-record grid with collapsible categories and inline editing")]
    [ToolboxBitmap(typeof(ZeroIcons), "ZeroGrid.bmp")]
    public class ZVGrid : ControlBase
    {
        private readonly List<VGridRowDefinition> _rows = new List<VGridRowDefinition>();
        private readonly List<object> _records = new List<object>();
        private readonly List<(VGridRowDefinition Row, int Y, int Height)> _visibleRowLayout = new List<(VGridRowDefinition, int, int)>();
        private readonly TextBox _editor = new TextBox { Visible = false, BorderStyle = BorderStyle.FixedSingle };
        private object? _itemsSource;
        private bool _autoGenerateRows = true;
        private int _rowHeaderWidth = 160;
        private int _recordWidth = 180;
        private int _selectedRowIndex = -1;
        private int _selectedRecordIndex = -1;
        private int _scrollX;
        private int _scrollY;
        private bool _isEditing;
        private VGridRowDefinition? _editingRow;
        private int _editingRecord = -1;

        public event EventHandler<VGridCellValueChangedEventArgs>? CellValueChanged;

        public ZVGrid()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Size = new Size(560, 360);
            _editor.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter) { CommitEdit(); e.Handled = true; }
                else if (e.KeyCode == Keys.Escape) { CancelEdit(); e.Handled = true; }
            };
            _editor.LostFocus += (s, e) => CommitEdit();
            Controls.Add(_editor);
            ApplyThemeColors();
        }

        [Browsable(false)]
        public List<VGridRowDefinition> Rows => _rows;

        [Browsable(false)]
        public object? ItemsSource
        {
            get => _itemsSource;
            set { _itemsSource = value; ReloadRecords(); }
        }

        [Browsable(false)]
        public object? SelectedObject
        {
            get => _records.Count > 0 ? _records[0] : null;
            set { _itemsSource = value == null ? null : new[] { value }; ReloadRecords(); }
        }

        [DefaultValue(true)]
        public bool AutoGenerateRows
        {
            get => _autoGenerateRows;
            set => _autoGenerateRows = value;
        }

        [DefaultValue(160)]
        public int RowHeaderWidth
        {
            get => _rowHeaderWidth;
            set { _rowHeaderWidth = Math.Max(80, value); Invalidate(); }
        }

        [DefaultValue(180)]
        public int RecordWidth
        {
            get => _recordWidth;
            set { _recordWidth = Math.Max(80, value); Invalidate(); }
        }

        [Browsable(false)]
        public int SelectedRowIndex => _selectedRowIndex;

        [Browsable(false)]
        public int SelectedRecordIndex => _selectedRecordIndex;

        [Browsable(false)]
        public int RecordCount => _records.Count;

        [Browsable(false)]
        public bool IsEditing => _isEditing;

        public void ReloadRecords()
        {
            CancelEdit();
            _records.Clear();
            if (_itemsSource is IEnumerable seq && !(_itemsSource is string))
            {
                foreach (var obj in seq)
                    if (obj != null) _records.Add(obj);
            }
            else if (_itemsSource != null)
            {
                _records.Add(_itemsSource);
            }

            if (_autoGenerateRows && _rows.Count == 0 && _records.Count > 0)
            {
                var props = _records[0].GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance);
                foreach (var p in props)
                {
                    if (!p.CanRead) continue;
                    _rows.Add(new VGridRowDefinition(p.Name, p.Name) { ReadOnly = !p.CanWrite });
                }
            }
            RebuildVisibleLayout();
            Invalidate();
        }

        public void RebuildVisibleLayout()
        {
            _visibleRowLayout.Clear();
            int y = 0;
            void Walk(IEnumerable<VGridRowDefinition> list)
            {
                foreach (var row in list)
                {
                    if (row == null || !row.Visible) continue;
                    int h = Math.Max(20, row.RowHeight);
                    _visibleRowLayout.Add((row, y, h));
                    y += h;
                    if (row.IsCategory && row.IsExpanded && row.Children.Count > 0)
                        Walk(row.Children);
                }
            }
            Walk(_rows);
        }

        public bool StartEdit(int visibleRowIndex, int recordIndex)
        {
            RebuildVisibleLayout();
            if (visibleRowIndex < 0 || visibleRowIndex >= _visibleRowLayout.Count) return false;
            if (recordIndex < 0 || recordIndex >= _records.Count) return false;

            var entry = _visibleRowLayout[visibleRowIndex];
            if (entry.Row.IsCategory || entry.Row.ReadOnly) return false;

            _editingRow = entry.Row;
            _editingRecord = recordIndex;
            _selectedRowIndex = visibleRowIndex;
            _selectedRecordIndex = recordIndex;
            _isEditing = true;

            int x = _rowHeaderWidth + recordIndex * _recordWidth - _scrollX;
            int y = entry.Y - _scrollY;
            _editor.Bounds = new Rectangle(x, y, _recordWidth, entry.Height);
            _editor.Text = GetCellValue(entry.Row, _records[recordIndex])?.ToString() ?? string.Empty;
            _editor.Visible = true;
            _editor.Focus();
            _editor.SelectAll();
            return true;
        }

        public void CommitEdit()
        {
            if (!_isEditing || _editingRow == null || _editingRecord < 0 || _editingRecord >= _records.Count)
                return;

            var row = _editingRow;
            int recIdx = _editingRecord;
            object target = _records[recIdx];
            string text = _editor.Text ?? string.Empty;

            _isEditing = false;
            _editingRow = null;
            _editingRecord = -1;
            _editor.Visible = false;

            object? oldVal = GetCellValue(row, target);
            if (TrySetCellValue(row, target, text, out object? newVal))
            {
                CellValueChanged?.Invoke(this, new VGridCellValueChangedEventArgs(row, recIdx, oldVal, newVal));
            }
            Invalidate();
        }

        public void CancelEdit()
        {
            _isEditing = false;
            _editingRow = null;
            _editingRecord = -1;
            if (_editor != null && !_editor.IsDisposed) _editor.Visible = false;
        }

        private static object? GetCellValue(VGridRowDefinition row, object record)
        {
            if (record == null || string.IsNullOrEmpty(row.FieldName)) return null;
            var prop = record.GetType().GetProperty(row.FieldName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            return prop?.GetValue(record);
        }

        private static bool TrySetCellValue(VGridRowDefinition row, object record, string rawText, out object? newValue)
        {
            newValue = rawText;
            var prop = record.GetType().GetProperty(row.FieldName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            if (prop == null || !prop.CanWrite) return false;
            try
            {
                Type targetType = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;
                newValue = targetType == typeof(string)
                    ? rawText
                    : Convert.ChangeType(rawText, targetType, CultureInfo.InvariantCulture);
                prop.SetValue(record, newValue);
                return true;
            }
            catch
            {
                return false;
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            RebuildVisibleLayout();
            int hitY = e.Y + _scrollY;
            for (int i = 0; i < _visibleRowLayout.Count; i++)
            {
                var entry = _visibleRowLayout[i];
                if (hitY < entry.Y || hitY >= entry.Y + entry.Height) continue;

                if (entry.Row.IsCategory)
                {
                    entry.Row.IsExpanded = !entry.Row.IsExpanded;
                    RebuildVisibleLayout();
                    Invalidate();
                    return;
                }

                _selectedRowIndex = i;
                if (e.X >= _rowHeaderWidth)
                {
                    int recIdx = (e.X - _rowHeaderWidth + _scrollX) / _recordWidth;
                    if (recIdx >= 0 && recIdx < _records.Count)
                    {
                        _selectedRecordIndex = recIdx;
                        if (e.Clicks == 2) StartEdit(i, recIdx);
                    }
                }
                Invalidate();
                return;
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if ((ModifierKeys & Keys.Shift) == Keys.Shift)
            {
                int maxX = Math.Max(0, _records.Count * _recordWidth - Math.Max(0, Width - _rowHeaderWidth));
                _scrollX = Math.Max(0, Math.Min(maxX, _scrollX - e.Delta / 2));
            }
            else
            {
                int totalH = _visibleRowLayout.Count > 0 ? _visibleRowLayout[_visibleRowLayout.Count - 1].Y + _visibleRowLayout[_visibleRowLayout.Count - 1].Height : 0;
                int maxY = Math.Max(0, totalH - Height);
                _scrollY = Math.Max(0, Math.Min(maxY, _scrollY - e.Delta / 4));
            }
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (IsDisposed) return;

            var g = e.Graphics;
            var p = CurrentPalette;
            g.Clear(p.Surface);
            RebuildVisibleLayout();

            using (var borderPen = new Pen(p.Border, 1f))
            using (var hdrBrush = new SolidBrush(p.SurfaceElevated))
            using (var selBrush = new SolidBrush(p.Hover))
            {
                for (int i = 0; i < _visibleRowLayout.Count; i++)
                {
                    var entry = _visibleRowLayout[i];
                    int y = entry.Y - _scrollY;
                    if (y + entry.Height < 0 || y > Height) continue;

                    if (entry.Row.IsCategory)
                    {
                        var catRect = new Rectangle(0, y, Width, entry.Height);
                        g.FillRectangle(hdrBrush, catRect);
                        g.DrawRectangle(borderPen, 0, y, Width - 1, entry.Height);
                        string glyph = entry.Row.IsExpanded ? "▼ " : "► ";
                        TextRenderer.DrawText(g, glyph + entry.Row.Caption, Font, catRect, p.TextPrimary,
                            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
                        continue;
                    }

                    var hdrRect = new Rectangle(0, y, _rowHeaderWidth, entry.Height);
                    g.FillRectangle(hdrBrush, hdrRect);
                    g.DrawRectangle(borderPen, 0, y, _rowHeaderWidth, entry.Height);
                    TextRenderer.DrawText(g, entry.Row.Caption, Font, new Rectangle(8, y, Math.Max(0, _rowHeaderWidth - 12), entry.Height),
                        p.TextSecondary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                    for (int r = 0; r < _records.Count; r++)
                    {
                        int rx = _rowHeaderWidth + r * _recordWidth - _scrollX;
                        if (rx + _recordWidth < _rowHeaderWidth || rx > Width) continue;
                        var cellRect = new Rectangle(rx, y, _recordWidth, entry.Height);
                        if (i == _selectedRowIndex && r == _selectedRecordIndex)
                            g.FillRectangle(selBrush, cellRect);
                        g.DrawRectangle(borderPen, rx, y, _recordWidth, entry.Height);

                        object? val = GetCellValue(entry.Row, _records[r]);
                        string txt = val == null ? string.Empty
                            : (!string.IsNullOrEmpty(entry.Row.FormatString) ? string.Format(CultureInfo.CurrentCulture, entry.Row.FormatString, val) : val.ToString() ?? string.Empty);
                        TextRenderer.DrawText(g, txt, Font, new Rectangle(rx + 6, y, Math.Max(0, _recordWidth - 12), entry.Height),
                            p.TextPrimary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                    }
                }
            }
        }

        protected override void OnThemeChanged(ZeroSkin skin)
        {
            base.OnThemeChanged(skin);
            ApplyThemeColors();
        }

        private void ApplyThemeColors()
        {
            if (IsDisposed || _editor == null) return;
            var p = CurrentPalette;
            BackColor = p.Surface;
            _editor.BackColor = p.Surface;
            _editor.ForeColor = p.TextPrimary;
            Invalidate();
        }
    }
}
