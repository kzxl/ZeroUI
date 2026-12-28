using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ZeroUI.Core.Data;
using ZeroUI.Wpf.Base;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Wpf.Data
{
    /// <summary>
    /// Vertical multi-record grid mirroring WinForms <c>ZVGrid</c>.
    /// Direct DrawingContext rendering with collapsible categories, auto-generated rows, and inline editing.
    /// </summary>
    public class ZVGrid : WpfControlBase
    {
        private readonly VisualCollection _visualChildren;
        private readonly TextBox _editor;
        private readonly List<VGridRowDefinition> _rows = new List<VGridRowDefinition>();
        private readonly List<object> _records = new List<object>();
        private readonly List<(VGridRowDefinition Row, double Y, double Height)> _visibleRowLayout = new List<(VGridRowDefinition, double, double)>();
        private object? _itemsSource;
        private bool _autoGenerateRows = true;
        private int _rowHeaderWidth = 160;
        private int _recordWidth = 180;
        private int _selectedRowIndex = -1;
        private int _selectedRecordIndex = -1;
        private double _scrollX;
        private double _scrollY;
        private bool _isEditing;
        private VGridRowDefinition? _editingRow;
        private int _editingRecord = -1;

        public event EventHandler<VGridCellValueChangedEventArgs>? CellValueChanged;

        public ZVGrid()
        {
            ClipToBounds = true;
            Focusable = true;
            _visualChildren = new VisualCollection(this);
            _editor = new TextBox
            {
                Visibility = Visibility.Collapsed,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(4, 1, 4, 1),
                VerticalContentAlignment = VerticalAlignment.Center
            };
            _editor.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter) { CommitEdit(); e.Handled = true; }
                else if (e.Key == Key.Escape) { CancelEdit(); e.Handled = true; }
            };
            _editor.LostFocus += (s, e) => CommitEdit();
            _visualChildren.Add(_editor);
            OnThemeChanged();
        }

        protected override int VisualChildrenCount => _visualChildren.Count;
        protected override Visual GetVisualChild(int index) => _visualChildren[index];

        protected override Size ArrangeOverride(Size finalSize)
        {
            if (_isEditing && _editingRow != null && _editingRecord >= 0)
            {
                var found = _visibleRowLayout.Find(x => ReferenceEquals(x.Row, _editingRow));
                if (found.Row != null)
                    _editor.Arrange(new Rect(_rowHeaderWidth + _editingRecord * _recordWidth - _scrollX, found.Y - _scrollY, _recordWidth, found.Height));
            }
            return base.ArrangeOverride(finalSize);
        }

        public List<VGridRowDefinition> Rows => _rows;

        public object? ItemsSource
        {
            get => _itemsSource;
            set { _itemsSource = value; ReloadRecords(); }
        }

        public object? SelectedObject
        {
            get => _records.Count > 0 ? _records[0] : null;
            set { _itemsSource = value == null ? null : new[] { value }; ReloadRecords(); }
        }

        public bool AutoGenerateRows
        {
            get => _autoGenerateRows;
            set => _autoGenerateRows = value;
        }

        public int RowHeaderWidth
        {
            get => _rowHeaderWidth;
            set { _rowHeaderWidth = Math.Max(80, value); InvalidateVisual(); }
        }

        public int RecordWidth
        {
            get => _recordWidth;
            set { _recordWidth = Math.Max(80, value); InvalidateVisual(); }
        }

        public int SelectedRowIndex => _selectedRowIndex;
        public int SelectedRecordIndex => _selectedRecordIndex;
        public int RecordCount => _records.Count;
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
                foreach (var p in _records[0].GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (!p.CanRead) continue;
                    _rows.Add(new VGridRowDefinition(p.Name, p.Name) { ReadOnly = !p.CanWrite });
                }
            }
            RebuildVisibleLayout();
            InvalidateVisual();
        }

        public void RebuildVisibleLayout()
        {
            _visibleRowLayout.Clear();
            double y = 0;
            void Walk(IEnumerable<VGridRowDefinition> list)
            {
                foreach (var row in list)
                {
                    if (row == null || !row.Visible) continue;
                    double h = Math.Max(20, row.RowHeight);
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
            _editor.Background = ZeroWpfTheme.BgInput;
            _editor.Foreground = ZeroWpfTheme.TextPrimary;
            _editor.BorderBrush = ZeroWpfTheme.PrimaryAccent;
            _editor.Text = GetCellValue(entry.Row, _records[recordIndex])?.ToString() ?? string.Empty;
            _editor.Visibility = Visibility.Visible;
            _editor.Arrange(new Rect(_rowHeaderWidth + recordIndex * _recordWidth - _scrollX, entry.Y - _scrollY, _recordWidth, entry.Height));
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
            _editor.Visibility = Visibility.Collapsed;

            object? oldVal = GetCellValue(row, target);
            if (TrySetCellValue(row, target, text, out object? newVal))
                CellValueChanged?.Invoke(this, new VGridCellValueChangedEventArgs(row, recIdx, oldVal, newVal));
            InvalidateVisual();
        }

        public void CancelEdit()
        {
            _isEditing = false;
            _editingRow = null;
            _editingRecord = -1;
            if (_editor != null) _editor.Visibility = Visibility.Collapsed;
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
                newValue = targetType == typeof(string) ? rawText : Convert.ChangeType(rawText, targetType, CultureInfo.InvariantCulture);
                prop.SetValue(record, newValue);
                return true;
            }
            catch
            {
                return false;
            }
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);
            Focus();
            Point pt = e.GetPosition(this);
            RebuildVisibleLayout();
            double hitY = pt.Y + _scrollY;
            for (int i = 0; i < _visibleRowLayout.Count; i++)
            {
                var entry = _visibleRowLayout[i];
                if (hitY < entry.Y || hitY >= entry.Y + entry.Height) continue;
                if (entry.Row.IsCategory)
                {
                    entry.Row.IsExpanded = !entry.Row.IsExpanded;
                    RebuildVisibleLayout();
                    InvalidateVisual();
                    return;
                }
                _selectedRowIndex = i;
                if (pt.X >= _rowHeaderWidth)
                {
                    int recIdx = (int)((pt.X - _rowHeaderWidth + _scrollX) / _recordWidth);
                    if (recIdx >= 0 && recIdx < _records.Count)
                    {
                        _selectedRecordIndex = recIdx;
                        if (e.ClickCount == 2) StartEdit(i, recIdx);
                    }
                }
                InvalidateVisual();
                return;
            }
        }

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            dc.DrawRectangle(ZeroWpfTheme.BgCard, null, new Rect(0, 0, ActualWidth, ActualHeight));
            RebuildVisibleLayout();

#if NETFRAMEWORK
            double dpi = 1.0;
#else
            double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
#endif
            for (int i = 0; i < _visibleRowLayout.Count; i++)
            {
                var entry = _visibleRowLayout[i];
                double y = entry.Y - _scrollY;
                if (y + entry.Height < 0 || y > ActualHeight) continue;

                if (entry.Row.IsCategory)
                {
                    dc.DrawRectangle(ZeroWpfTheme.BgInput, ZeroWpfTheme.BorderPen, new Rect(0, y, ActualWidth, entry.Height));
                    string label = (entry.Row.IsExpanded ? "▼ " : "► ") + entry.Row.Caption;
                    var ft = CreateText(label, ZeroWpfTheme.BoldTypeface, ZeroWpfTheme.TextPrimary, dpi);
                    dc.DrawText(ft, new Point(8, y + (entry.Height - ft.Height) / 2.0));
                    continue;
                }

                dc.DrawRectangle(ZeroWpfTheme.BgInput, ZeroWpfTheme.GridLinePen, new Rect(0, y, _rowHeaderWidth, entry.Height));
                var hft = CreateText(entry.Row.Caption, ZeroWpfTheme.RegularTypeface, ZeroWpfTheme.TextSecondary, dpi);
                hft.MaxTextWidth = Math.Max(1, _rowHeaderWidth - 12);
                hft.Trimming = TextTrimming.CharacterEllipsis;
                dc.DrawText(hft, new Point(8, y + (entry.Height - hft.Height) / 2.0));

                for (int r = 0; r < _records.Count; r++)
                {
                    double rx = _rowHeaderWidth + r * _recordWidth - _scrollX;
                    if (rx + _recordWidth < _rowHeaderWidth || rx > ActualWidth) continue;
                    Brush bg = (i == _selectedRowIndex && r == _selectedRecordIndex) ? ZeroWpfTheme.SelectionBackground : ZeroWpfTheme.BgCard;
                    dc.DrawRectangle(bg, ZeroWpfTheme.GridLinePen, new Rect(rx, y, _recordWidth, entry.Height));

                    object? val = GetCellValue(entry.Row, _records[r]);
                    string txt = val == null ? string.Empty
                        : (!string.IsNullOrEmpty(entry.Row.FormatString) ? string.Format(CultureInfo.CurrentCulture, entry.Row.FormatString, val) : val.ToString() ?? string.Empty);
                    var vft = CreateText(txt, ZeroWpfTheme.RegularTypeface, ZeroWpfTheme.TextPrimary, dpi);
                    vft.MaxTextWidth = Math.Max(1, _recordWidth - 12);
                    vft.Trimming = TextTrimming.CharacterEllipsis;
                    dc.DrawText(vft, new Point(rx + 6, y + (entry.Height - vft.Height) / 2.0));
                }
            }
        }

#if NETFRAMEWORK
        private static FormattedText CreateText(string text, Typeface tf, Brush brush, double dpi)
            => new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, tf, 12.0, brush);
#else
        private static FormattedText CreateText(string text, Typeface tf, Brush brush, double dpi)
            => new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, tf, 12.0, brush, dpi);
#endif

        protected override void OnThemeChanged()
        {
            base.OnThemeChanged();
            InvalidateVisual();
        }
    }
}
