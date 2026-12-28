using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using ZeroUI.Core.Editors;
using ZeroUI.Core.Theme;
using ZeroUI.Wpf.Base;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Wpf.Editors
{
    public sealed class ZImageComboBoxItem
    {
        public object? Value { get; set; }
        public string Text { get; set; } = string.Empty;
        public ImageSource? Image { get; set; }
        public string? Glyph { get; set; }

        public ZImageComboBoxItem() { }

        public ZImageComboBoxItem(object? value, string text, ImageSource? image = null, string? glyph = null)
        {
            Value = value;
            Text = text;
            Image = image;
            Glyph = glyph;
        }

        public override string ToString() => Text;
    }

    /// <summary>
    /// Image/glyph + text combo box editor implementing <see cref="IZeroEditor"/>.
    /// </summary>
    public class ZImageComboBoxEdit : WpfControlBase, IZeroEditor
    {
        private readonly Border _border;
        private readonly Image _displayImage;
        private readonly TextBlock _displayText;
        private readonly TextBlock _arrow;
        private readonly Popup _popup;
        private readonly Border _popupBorder;
        private readonly StackPanel _listPanel;
        private readonly List<ZImageComboBoxItem> _items = new List<ZImageComboBoxItem>();
        private int _selectedIndex = -1;
        private bool _readOnly;
        private string _placeholder = string.Empty;
        private bool _hasError;
        private string? _errorText;

        public event EventHandler? EditValueChanged;
        public event EventHandler? SelectedIndexChanged;

        public ZImageComboBoxEdit()
        {
            Height = 30;
            MinWidth = 120;

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });

            _displayImage = new Image { Width = 16, Height = 16, Margin = new Thickness(8, 0, 0, 0), Visibility = Visibility.Collapsed };
            Grid.SetColumn(_displayImage, 0);
            grid.Children.Add(_displayImage);

            _displayText = new TextBlock { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 4, 0), TextTrimming = TextTrimming.CharacterEllipsis };
            Grid.SetColumn(_displayText, 1);
            grid.Children.Add(_displayText);

            _arrow = new TextBlock { Text = "▾", VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
            Grid.SetColumn(_arrow, 2);
            grid.Children.Add(_arrow);

            _border = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Cursor = Cursors.Hand,
                Child = grid
            };
            _border.MouseLeftButtonDown += (s, e) =>
            {
                if (!_readOnly)
                {
                    RefreshItems();
                    _popup.IsOpen = !_popup.IsOpen;
                }
            };
            AddVisualChild(_border);
            AddLogicalChild(_border);

            _listPanel = new StackPanel();
            _popupBorder = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Child = new ScrollViewer { MaxHeight = 240, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = _listPanel }
            };
            _popup = new Popup
            {
                PlacementTarget = this,
                Placement = PlacementMode.Bottom,
                StaysOpen = false,
                AllowsTransparency = true,
                Child = _popupBorder
            };

            ApplyThemeColors();
            UpdateDisplay();
        }

        protected override int VisualChildrenCount => 1;
        protected override Visual GetVisualChild(int index) => _border;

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

        public IList<ZImageComboBoxItem> Items => _items;

        public int SelectedIndex
        {
            get => _selectedIndex;
            set
            {
                int clamped = value >= -1 && value < _items.Count ? value : -1;
                if (_selectedIndex != clamped)
                {
                    _selectedIndex = clamped;
                    UpdateDisplay();
                    IsModified = true;
                    SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
                    EditValueChanged?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        public object? EditValue
        {
            get => _selectedIndex >= 0 && _selectedIndex < _items.Count ? _items[_selectedIndex].Value : null;
            set => SelectedIndex = _items.FindIndex(i => Equals(i.Value, value));
        }

        public string Placeholder
        {
            get => _placeholder;
            set { _placeholder = value ?? string.Empty; UpdateDisplay(); }
        }

        public bool IsModified { get; set; }

        public bool ReadOnly
        {
            get => _readOnly;
            set => _readOnly = value;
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

        public void Reset() { SelectedIndex = -1; IsModified = false; HasError = false; _errorText = null; }
        public void Clear() => Reset();

        public void RefreshItems()
        {
            _popupBorder.MinWidth = Math.Max(120, ActualWidth);
            _listPanel.Children.Clear();
            for (int i = 0; i < _items.Count; i++)
            {
                int idx = i;
                var item = _items[i];
                var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(6, 4, 6, 4) };
                if (item.Image != null)
                {
                    row.Children.Add(new Image { Source = item.Image, Width = 16, Height = 16, Margin = new Thickness(0, 0, 6, 0) });
                }
                else if (!string.IsNullOrEmpty(item.Glyph))
                {
                    row.Children.Add(new TextBlock { Text = item.Glyph, Foreground = ZeroWpfTheme.PrimaryAccent, Margin = new Thickness(0, 0, 6, 0) });
                }
                row.Children.Add(new TextBlock { Text = item.Text, Foreground = ZeroWpfTheme.TextPrimary, VerticalAlignment = VerticalAlignment.Center });

                var itemBorder = new Border
                {
                    Background = idx == _selectedIndex ? ZeroWpfTheme.SelectionBackground : Brushes.Transparent,
                    Child = row,
                    Cursor = Cursors.Hand
                };
                itemBorder.MouseLeftButtonDown += (s, e) =>
                {
                    SelectedIndex = idx;
                    _popup.IsOpen = false;
                };
                _listPanel.Children.Add(itemBorder);
            }
        }

        private void UpdateDisplay()
        {
            if (_selectedIndex >= 0 && _selectedIndex < _items.Count)
            {
                var item = _items[_selectedIndex];
                _displayImage.Source = item.Image;
                _displayImage.Visibility = item.Image != null ? Visibility.Visible : Visibility.Collapsed;
                _displayText.Text = string.IsNullOrEmpty(item.Glyph) ? item.Text : $"{item.Glyph}  {item.Text}";
                _displayText.Foreground = ZeroWpfTheme.TextPrimary;
            }
            else
            {
                _displayImage.Source = null;
                _displayImage.Visibility = Visibility.Collapsed;
                _displayText.Text = _placeholder;
                _displayText.Foreground = ZeroWpfTheme.TextSecondary;
            }
        }

        protected override void OnThemeChanged()
        {
            base.OnThemeChanged();
            ApplyThemeColors();
        }

        private void ApplyThemeColors()
        {
            if (_border == null || _popupBorder == null) return;
            _border.Background = ZeroWpfTheme.BgInput;
            _border.BorderBrush = _hasError ? ZeroWpfTheme.DangerAccent : ZeroWpfTheme.BorderDefault;
            _arrow.Foreground = ZeroWpfTheme.TextSecondary;
            _popupBorder.Background = ZeroWpfTheme.BgCard;
            _popupBorder.BorderBrush = ZeroWpfTheme.BorderDefault;
            UpdateDisplay();
        }
    }
}
