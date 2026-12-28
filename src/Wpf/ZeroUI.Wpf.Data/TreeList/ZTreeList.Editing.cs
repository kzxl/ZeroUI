using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ZeroUI.Core.Data;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Wpf.TreeList
{
    public sealed class WpfTreeListCellValueChangedEventArgs : EventArgs
    {
        public TreeNode Node { get; }
        public int ColumnIndex { get; }
        public string OldValue { get; }
        public string NewValue { get; }

        public WpfTreeListCellValueChangedEventArgs(TreeNode node, int columnIndex, string oldValue, string newValue)
        {
            Node = node;
            ColumnIndex = columnIndex;
            OldValue = oldValue;
            NewValue = newValue;
        }
    }

    public partial class ZTreeList
    {
        private TextBox? _inlineEditor;
        private bool _allowInPlaceEditing;
        private bool _isEditing;
        private TreeNode? _editingNode;
        private int _editingColumn = -1;

        public event EventHandler<WpfTreeListCellValueChangedEventArgs>? CellValueChanged;

        public bool AllowInPlaceEditing
        {
            get => _allowInPlaceEditing;
            set => _allowInPlaceEditing = value;
        }

        public bool IsEditing => _isEditing;
        public TreeNode? EditingNode => _editingNode;
        public int EditingColumn => _editingColumn;

        private void InitInPlaceEditor()
        {
            _inlineEditor = new TextBox
            {
                Visibility = Visibility.Collapsed,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(4, 1, 4, 1),
                FontSize = 12,
                VerticalContentAlignment = VerticalAlignment.Center
            };
            _inlineEditor.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter) { CloseEditor(true); e.Handled = true; }
                else if (e.Key == Key.Escape) { CloseEditor(false); e.Handled = true; }
            };
            _inlineEditor.LostFocus += (s, e) => CloseEditor(true);
            _visualChildren.Add(_inlineEditor);
        }

        public void ShowEditor(TreeNode node, int columnIndex)
        {
            if (node == null || columnIndex < 0 || columnIndex >= _columns.Count || _inlineEditor == null) return;
            if (_columns[columnIndex].ReadOnly) return;

            _editingNode = node;
            _editingColumn = columnIndex;
            _isEditing = true;
            _inlineEditor.Background = ZeroWpfTheme.BgInput;
            _inlineEditor.Foreground = ZeroWpfTheme.TextPrimary;
            _inlineEditor.BorderBrush = ZeroWpfTheme.PrimaryAccent;
            _inlineEditor.Text = node.GetValue(columnIndex);
            _inlineEditor.Visibility = Visibility.Visible;
            ArrangeInPlaceEditor();
            _inlineEditor.Focus();
            _inlineEditor.SelectAll();
        }

        public void CloseEditor(bool commit = true)
        {
            if (!_isEditing || _inlineEditor == null) return;
            var node = _editingNode;
            int col = _editingColumn;
            string newValue = _inlineEditor.Text ?? string.Empty;

            _isEditing = false;
            _editingNode = null;
            _editingColumn = -1;
            _inlineEditor.Visibility = Visibility.Collapsed;

            if (commit && node != null && col >= 0)
            {
                string oldValue = node.GetValue(col);
                if (!string.Equals(oldValue, newValue, StringComparison.Ordinal))
                {
                    node.SetValue(col, newValue);
                    CellValueChanged?.Invoke(this, new WpfTreeListCellValueChangedEventArgs(node, col, oldValue, newValue));
                    if (_showFooter) RecalculateSummaries();
                }
            }
            InvalidateVisual();
        }

        private void ArrangeInPlaceEditor()
        {
            if (!_isEditing || _editingNode == null || _editingColumn < 0 || _inlineEditor == null) return;
            int rowIdx = _model.IndexOf(_editingNode);
            if (rowIdx < 0) { CloseEditor(false); return; }

            double x = -_scrollX;
            for (int c = 0; c < _editingColumn && c < _columns.Count; c++)
            {
                if (_columns[c].IsVisible) x += _columns[c].Width;
            }
            double y = (_showHeaders ? _headerHeight : 0) + (rowIdx * _rowHeight) - _scrollY;
            double w = _columns[_editingColumn].Width;
            _inlineEditor.Arrange(new Rect(x, y, Math.Max(40, w), _rowHeight));
        }

        private int HitTestTreeColumn(double x)
        {
            double cur = -_scrollX;
            for (int c = 0; c < _columns.Count; c++)
            {
                if (!_columns[c].IsVisible) continue;
                if (x >= cur && x < cur + _columns[c].Width) return c;
                cur += _columns[c].Width;
            }
            return _columns.Count > 0 ? 0 : -1;
        }
    }
}
