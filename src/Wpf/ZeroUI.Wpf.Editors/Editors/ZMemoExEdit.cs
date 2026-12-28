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
    /// Single-line summary display with dropdown multi-line memo editor popup.
    /// </summary>
    public class ZMemoExEdit : WpfControlBase, IZeroEditor
    {
        private readonly Border _border;
        private readonly TextBlock _display;
        private readonly Button _button;
        private readonly Popup _popup;
        private readonly Border _popupBorder;
        private readonly TextBox _memoBox;
        private readonly Button _okButton;
        private string _value = string.Empty;
        private string _placeholder = string.Empty;
        private bool _readOnly;
        private bool _hasError;
        private string? _errorText;

        public event EventHandler? EditValueChanged;

        public ZMemoExEdit()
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

            _button = new Button { Content = "…", BorderThickness = new Thickness(0), Cursor = Cursors.Hand };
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

            var popupLayout = new DockPanel { Width = 340, Height = 200, Margin = new Thickness(8) };
            var footer = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 8, 0, 0) };
            var cancelBtn = new Button { Content = "Cancel", Width = 72, Height = 28, Margin = new Thickness(0, 0, 6, 0) };
            cancelBtn.Click += (s, e) => _popup.IsOpen = false;
            _okButton = new Button { Content = "OK", Width = 72, Height = 28 };
            _okButton.Click += (s, e) =>
            {
                if (!_readOnly) EditValue = _memoBox.Text;
                _popup.IsOpen = false;
            };
            footer.Children.Add(cancelBtn);
            footer.Children.Add(_okButton);
            DockPanel.SetDock(footer, Dock.Bottom);
            popupLayout.Children.Add(footer);

            _memoBox = new TextBox
            {
                AcceptsReturn = true,
                TextWrapping = TextWrapping.Wrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto
            };
            popupLayout.Children.Add(_memoBox);

            _popupBorder = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Child = popupLayout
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

        public object? EditValue
        {
            get => _value;
            set
            {
                _value = value?.ToString() ?? string.Empty;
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
            set { _readOnly = value; _memoBox.IsReadOnly = value; _okButton.Visibility = value ? Visibility.Collapsed : Visibility.Visible; }
        }

        public bool IsDroppedDown => _popup.IsOpen;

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

        public void Reset() { EditValue = string.Empty; IsModified = false; HasError = false; _errorText = null; }
        public void Clear() => Reset();

        public void ShowPopup()
        {
            _memoBox.Text = _value;
            _memoBox.IsReadOnly = _readOnly;
            _popup.IsOpen = true;
            _memoBox.Focus();
        }

        public void ClosePopup() => _popup.IsOpen = false;

        private void TogglePopup()
        {
            if (_popup.IsOpen) ClosePopup();
            else ShowPopup();
        }

        private void UpdateDisplay()
        {
            if (string.IsNullOrEmpty(_value))
            {
                _display.Text = _placeholder;
                _display.Foreground = ZeroWpfTheme.TextSecondary;
            }
            else
            {
                _display.Text = _value.Replace("\r\n", " ").Replace('\n', ' ');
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
            _memoBox.Background = ZeroWpfTheme.BgInput;
            _memoBox.Foreground = ZeroWpfTheme.TextPrimary;
            _okButton.Background = ZeroWpfTheme.PrimaryAccent;
            _okButton.Foreground = ZeroWpfTheme.SelectionForeground;
            UpdateDisplay();
        }
    }
}
