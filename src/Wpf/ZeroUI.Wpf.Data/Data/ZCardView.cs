using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Wpf.Data
{
    /// <summary>
    /// Responsive multi-column card view with search filtering, selection, keyboard navigation, and theme sync.
    /// </summary>
    public class ZCardView : Control
    {
        private readonly Border _root;
        private readonly ScrollViewer _scroller;
        private readonly StackPanel _rowsPanel;
        private readonly List<object> _items = new List<object>();
        private readonly List<object> _filtered = new List<object>();
        private object? _itemsSource;
        private int _columnCount = 3;
        private int _cardSpacing = 10;
        private int _cardHeight = 92;
        private int _selectedIndex = -1;
        private string _titleMember = string.Empty;
        private string _subtitleMember = string.Empty;
        private string _searchText = string.Empty;

        public event EventHandler? CardClicked;
        public event EventHandler? SelectedIndexChanged;

        public ZCardView()
        {
            _rowsPanel = new StackPanel();
            _scroller = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = _rowsPanel
            };
            _root = new Border { Child = _scroller };
            AddVisualChild(_root);
            AddLogicalChild(_root);

            Focusable = true;
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
            OnThemeChanged();
        }

        protected override int VisualChildrenCount => 1;
        protected override System.Windows.Media.Visual GetVisualChild(int index) => _root;

        protected override Size MeasureOverride(Size availableSize)
        {
            _root.Measure(availableSize);
            return _root.DesiredSize;
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            _root.Arrange(new Rect(finalSize));
            return finalSize;
        }

        public object? ItemsSource
        {
            get => _itemsSource;
            set { _itemsSource = value; ReloadItems(); }
        }

        public Action? CardTemplate { get; set; }

        public int ColumnCount
        {
            get => _columnCount;
            set { _columnCount = Math.Max(1, value); RebuildCards(); }
        }

        public int CardSpacing
        {
            get => _cardSpacing;
            set { _cardSpacing = Math.Max(0, value); RebuildCards(); }
        }

        public int CardHeight
        {
            get => _cardHeight;
            set { _cardHeight = Math.Max(48, value); RebuildCards(); }
        }

        public string TitleMember
        {
            get => _titleMember;
            set { _titleMember = value ?? string.Empty; ApplyFilter(); }
        }

        public string SubtitleMember
        {
            get => _subtitleMember;
            set { _subtitleMember = value ?? string.Empty; RebuildCards(); }
        }

        public string SearchText
        {
            get => _searchText;
            set { _searchText = value ?? string.Empty; ApplyFilter(); }
        }

        public int SelectedIndex
        {
            get => _selectedIndex;
            set
            {
                int clamped = value >= -1 && value < _filtered.Count ? value : -1;
                if (_selectedIndex != clamped)
                {
                    _selectedIndex = clamped;
                    SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
                    RebuildCards();
                }
            }
        }

        public object? SelectedItem => _selectedIndex >= 0 && _selectedIndex < _filtered.Count ? _filtered[_selectedIndex] : null;
        public int VisibleCardCount => _filtered.Count;

        protected virtual void OnCardClicked(EventArgs e) => CardClicked?.Invoke(this, e);

        public void ReloadItems()
        {
            _items.Clear();
            if (_itemsSource is IEnumerable seq)
            {
                foreach (var obj in seq)
                {
                    if (obj != null) _items.Add(obj);
                }
            }
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            _filtered.Clear();
            string q = _searchText.Trim();
            foreach (var item in _items)
            {
                if (string.IsNullOrEmpty(q))
                {
                    _filtered.Add(item);
                    continue;
                }
                string title = GetMemberText(item, _titleMember, item.ToString() ?? string.Empty);
                string sub = GetMemberText(item, _subtitleMember, string.Empty);
                if (title.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    sub.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    _filtered.Add(item);
                }
            }
            if (_selectedIndex >= _filtered.Count) _selectedIndex = _filtered.Count - 1;
            RebuildCards();
        }

        private static string GetMemberText(object item, string member, string fallback)
        {
            if (string.IsNullOrEmpty(member)) return fallback;
            PropertyInfo? prop = item.GetType().GetProperty(member, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
            return prop?.GetValue(item)?.ToString() ?? fallback;
        }

        private void RebuildCards()
        {
            _rowsPanel.Children.Clear();
            if (_filtered.Count == 0)
            {
                _rowsPanel.Children.Add(new TextBlock
                {
                    Text = "No cards to display",
                    Foreground = ZeroWpfTheme.TextSecondary,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(24)
                });
                return;
            }

            int cols = Math.Max(1, _columnCount);
            double half = _cardSpacing / 2.0;
            for (int rowStart = 0; rowStart < _filtered.Count; rowStart += cols)
            {
                var rowGrid = new System.Windows.Controls.Primitives.UniformGrid { Columns = cols, Margin = new Thickness(half, 0, half, 0) };
                for (int c = 0; c < cols; c++)
                {
                    int idx = rowStart + c;
                    if (idx >= _filtered.Count)
                    {
                        rowGrid.Children.Add(new FrameworkElement());
                        continue;
                    }

                    object item = _filtered[idx];
                    bool selected = idx == _selectedIndex;
                    var stack = new StackPanel();
                    stack.Children.Add(new TextBlock
                    {
                        Text = GetMemberText(item, _titleMember, item.ToString() ?? string.Empty),
                        FontWeight = FontWeights.SemiBold,
                        FontSize = 13,
                        Foreground = ZeroWpfTheme.TextPrimary,
                        TextTrimming = TextTrimming.CharacterEllipsis
                    });
                    string sub = GetMemberText(item, _subtitleMember, string.Empty);
                    if (!string.IsNullOrEmpty(sub))
                    {
                        stack.Children.Add(new TextBlock
                        {
                            Text = sub,
                            FontSize = 12,
                            Foreground = ZeroWpfTheme.TextSecondary,
                            Margin = new Thickness(0, 6, 0, 0),
                            TextWrapping = TextWrapping.Wrap,
                            TextTrimming = TextTrimming.CharacterEllipsis
                        });
                    }

                    var card = new Border
                    {
                        Height = _cardHeight,
                        Margin = new Thickness(half),
                        Padding = new Thickness(12),
                        CornerRadius = new CornerRadius(6),
                        Background = selected ? ZeroWpfTheme.SelectionBackground : ZeroWpfTheme.BgCard,
                        BorderBrush = selected ? ZeroWpfTheme.PrimaryAccent : ZeroWpfTheme.BorderDefault,
                        BorderThickness = new Thickness(selected ? 1.5 : 1),
                        Cursor = Cursors.Hand,
                        Child = stack
                    };
                    int captured = idx;
                    card.MouseLeftButtonDown += (s, e) =>
                    {
                        Focus();
                        SelectedIndex = captured;
                        OnCardClicked(EventArgs.Empty);
                    };
                    rowGrid.Children.Add(card);
                }
                _rowsPanel.Children.Add(rowGrid);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (_filtered.Count == 0) return;
            int cols = Math.Max(1, _columnCount);
            if (e.Key == Key.Right && _selectedIndex < _filtered.Count - 1) SelectedIndex++;
            else if (e.Key == Key.Left && _selectedIndex > 0) SelectedIndex--;
            else if (e.Key == Key.Down && _selectedIndex + cols < _filtered.Count) SelectedIndex += cols;
            else if (e.Key == Key.Up && _selectedIndex - cols >= 0) SelectedIndex -= cols;
            else if (e.Key == Key.Enter && _selectedIndex >= 0) OnCardClicked(EventArgs.Empty);
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            ZeroWpfTheme.ThemeChanged += OnThemeChanged;
            OnThemeChanged();
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            ZeroWpfTheme.ThemeChanged -= OnThemeChanged;
        }

        private void OnThemeChanged()
        {
            if (!Dispatcher.CheckAccess()) return;
            _root.Background = ZeroWpfTheme.BgPrimary;
            RebuildCards();
        }
    }
}
