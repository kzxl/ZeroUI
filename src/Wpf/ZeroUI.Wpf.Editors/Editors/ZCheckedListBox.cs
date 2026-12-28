using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using ZeroUI.Core.Editors;
using ZeroUI.Core.Theme;
using ZeroUI.Wpf.Base;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Wpf.Editors
{
    public sealed class WpfItemCheckEventArgs : EventArgs
    {
        public int Index { get; }
        public object Item { get; }
        public bool IsChecked { get; }

        public WpfItemCheckEventArgs(int index, object item, bool isChecked)
        {
            Index = index;
            Item = item;
            IsChecked = isChecked;
        }
    }

    /// <summary>
    /// Multi-select checked list box editor implementing <see cref="IZeroEditor"/>.
    /// </summary>
    public class ZCheckedListBox : WpfControlBase, IZeroEditor
    {
        private readonly Border _border;
        private readonly StackPanel _itemsPanel;
        private readonly ObservableCollection<object> _items = new ObservableCollection<object>();
        private readonly HashSet<object> _checked = new HashSet<object>();
        private bool _readOnly;
        private bool _hasError;
        private string? _errorText;

        public event EventHandler? EditValueChanged;
        public event EventHandler<WpfItemCheckEventArgs>? ItemCheck;

        public ZCheckedListBox()
        {
            Height = 140;
            MinWidth = 140;

            _itemsPanel = new StackPanel();
            var scroller = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = _itemsPanel
            };
            _border = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(4),
                Child = scroller
            };

            AddVisualChild(_border);
            AddLogicalChild(_border);

            _items.CollectionChanged += OnItemsChanged;
            ApplyThemeColors();
        }

        protected override int VisualChildrenCount => 1;
        protected override System.Windows.Media.Visual GetVisualChild(int index) => _border;

        protected override Size MeasureOverride(Size availableSize)
        {
            _border.Measure(availableSize);
            return _border.DesiredSize;
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            _border.Arrange(new Rect(finalSize));
            return finalSize;
        }

        public ObservableCollection<object> Items => _items;

        public IReadOnlyList<object> CheckedItems
        {
            get
            {
                var list = new List<object>();
                foreach (var item in _items)
                    if (_checked.Contains(item)) list.Add(item);
                return list;
            }
        }

        public object? EditValue
        {
            get => CheckedItems;
            set
            {
                _checked.Clear();
                if (value is IEnumerable<object> seq)
                {
                    foreach (var obj in seq)
                        if (_items.Contains(obj)) _checked.Add(obj);
                }
                RebuildCheckBoxes();
                IsModified = true;
                EditValueChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public bool IsModified { get; set; }

        public bool ReadOnly
        {
            get => _readOnly;
            set { _readOnly = value; RebuildCheckBoxes(); }
        }

        public bool HasError
        {
            get => _hasError;
            set { _hasError = value; ApplyThemeColors(); }
        }

        public string? ErrorText
        {
            get => _errorText;
            set { _errorText = value; HasError = !string.IsNullOrEmpty(value); }
        }

        public void CheckAll()
        {
            _checked.Clear();
            foreach (var item in _items) _checked.Add(item);
            RebuildCheckBoxes();
            IsModified = true;
            EditValueChanged?.Invoke(this, EventArgs.Empty);
        }

        public void UncheckAll()
        {
            _checked.Clear();
            RebuildCheckBoxes();
            IsModified = true;
            EditValueChanged?.Invoke(this, EventArgs.Empty);
        }

        public void Reset()
        {
            _checked.Clear();
            RebuildCheckBoxes();
            IsModified = false;
            HasError = false;
            _errorText = null;
        }

        public void Clear()
        {
            _checked.Clear();
            _items.Clear();
            IsModified = false;
        }

        private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            RebuildCheckBoxes();
        }

        private void RebuildCheckBoxes()
        {
            _itemsPanel.Children.Clear();
            for (int i = 0; i < _items.Count; i++)
            {
                int idx = i;
                object item = _items[i];
                var cb = new CheckBox
                {
                    Content = item?.ToString() ?? string.Empty,
                    IsChecked = _checked.Contains(item),
                    IsEnabled = !_readOnly,
                    Margin = new Thickness(4, 2, 4, 2),
                    Foreground = ZeroWpfTheme.TextPrimary
                };
                cb.Checked += (s, e) =>
                {
                    _checked.Add(item);
                    IsModified = true;
                    ItemCheck?.Invoke(this, new WpfItemCheckEventArgs(idx, item, true));
                    EditValueChanged?.Invoke(this, EventArgs.Empty);
                };
                cb.Unchecked += (s, e) =>
                {
                    _checked.Remove(item);
                    IsModified = true;
                    ItemCheck?.Invoke(this, new WpfItemCheckEventArgs(idx, item, false));
                    EditValueChanged?.Invoke(this, EventArgs.Empty);
                };
                _itemsPanel.Children.Add(cb);
            }
        }

        protected override void OnThemeChanged()
        {
            base.OnThemeChanged();
            ApplyThemeColors();
            RebuildCheckBoxes();
        }

        private void ApplyThemeColors()
        {
            if (_border == null) return;
            _border.Background = ZeroWpfTheme.BgInput;
            _border.BorderBrush = _hasError ? ZeroWpfTheme.DangerAccent : ZeroWpfTheme.BorderDefault;
        }
    }
}
