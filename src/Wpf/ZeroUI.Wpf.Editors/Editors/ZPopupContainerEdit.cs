using System;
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
    /// <summary>
    /// Dropdown editor that hosts an arbitrary <see cref="UIElement"/> popup control for custom pickers.
    /// </summary>
    public class ZPopupContainerEdit : WpfControlBase, IZeroEditor
    {
        private readonly Border _border;
        private readonly TextBlock _display;
        private readonly Button _button;
        private readonly Popup _popup;
        private readonly Border _popupBorder;
        private UIElement? _popupControl;
        private object? _editValue;
        private string _placeholder = string.Empty;
        private bool _readOnly;
        private bool _hasError;
        private string? _errorText;

        public event EventHandler? EditValueChanged;
        public event EventHandler? PopupOpening;
        public event EventHandler? PopupClosed;

        public ZPopupContainerEdit()
        {
            Height = 30;
            MinWidth = 140;

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(28) });

            _display = new TextBlock
            {
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 4, 0),
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            Grid.SetColumn(_display, 0);
            grid.Children.Add(_display);

            _button = new Button { Content = "▾", BorderThickness = new Thickness(0), Cursor = Cursors.Hand };
            _button.Click += (s, e) => TogglePopup();
            Grid.SetColumn(_button, 1);
            grid.Children.Add(_button);

            _border = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Child = grid
            };
            AddVisualChild(_border);
            AddLogicalChild(_border);

            _popupBorder = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(4)
            };
            _popup = new Popup
            {
                PlacementTarget = this,
                Placement = PlacementMode.Bottom,
                StaysOpen = false,
                AllowsTransparency = true,
                Child = _popupBorder
            };
            _popup.Closed += (s, e) => PopupClosed?.Invoke(this, EventArgs.Empty);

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

        public UIElement? PopupControl
        {
            get => _popupControl;
            set
            {
                _popupControl = value;
                _popupBorder.Child = value;
            }
        }

        public bool IsDroppedDown => _popup.IsOpen;

        public object? EditValue
        {
            get => _editValue;
            set
            {
                _editValue = value;
                UpdateDisplay();
                IsModified = true;
                EditValueChanged?.Invoke(this, EventArgs.Empty);
            }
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
            set { _readOnly = value; _button.IsEnabled = !value; }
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

        public void Reset() { EditValue = null; IsModified = false; HasError = false; _errorText = null; }
        public void Clear() => Reset();

        public void ShowPopup()
        {
            if (_readOnly || _popupControl == null || _popup.IsOpen) return;
            _popupBorder.MinWidth = Math.Max(220, ActualWidth);
            PopupOpening?.Invoke(this, EventArgs.Empty);
            _popup.IsOpen = true;
        }

        public void ClosePopup()
        {
            if (_popup.IsOpen) _popup.IsOpen = false;
        }

        private void TogglePopup()
        {
            if (_popup.IsOpen) ClosePopup();
            else ShowPopup();
        }

        private void UpdateDisplay()
        {
            string str = _editValue?.ToString() ?? string.Empty;
            if (string.IsNullOrEmpty(str))
            {
                _display.Text = _placeholder;
                _display.Foreground = ZeroWpfTheme.TextSecondary;
            }
            else
            {
                _display.Text = str;
                _display.Foreground = ZeroWpfTheme.TextPrimary;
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
            _button.Background = ZeroWpfTheme.BgCard;
            _button.Foreground = ZeroWpfTheme.TextPrimary;
            _popupBorder.Background = ZeroWpfTheme.BgCard;
            _popupBorder.BorderBrush = ZeroWpfTheme.BorderDefault;
            UpdateDisplay();
        }
    }
}
