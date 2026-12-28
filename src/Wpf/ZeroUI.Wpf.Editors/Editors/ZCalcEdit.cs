using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using ZeroUI.Core.Editors;
using ZeroUI.Core.Theme;
using ZeroUI.Wpf.Base;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Wpf.Editors
{
    /// <summary>
    /// Numeric editor with dropdown calculator pad and inline math expression evaluation via <see cref="MathExpressionParser"/>.
    /// </summary>
    public class ZCalcEdit : WpfControlBase, IZeroEditor
    {
        private readonly Border _border;
        private readonly TextBox _input;
        private readonly Button _calcButton;
        private readonly Popup _popup;
        private readonly Border _popupBorder;
        private readonly TextBlock _expressionPreview;
        private decimal _value;
        private string _format = "N2";
        private bool _hasError;
        private string? _errorText;
        private bool _suppressText;

        public event EventHandler? EditValueChanged;
        public event EventHandler? ValueChanged;

        public ZCalcEdit()
        {
            Height = 30;
            MinWidth = 120;

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(28) });

            _input = new TextBox
            {
                BorderThickness = new Thickness(0),
                Background = System.Windows.Media.Brushes.Transparent,
                VerticalContentAlignment = VerticalAlignment.Center,
                Padding = new Thickness(8, 0, 4, 0),
                TextAlignment = TextAlignment.Right
            };
            _input.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter)
                {
                    EvaluateAndCommit(_input.Text);
                    e.Handled = true;
                }
                else if (e.Key == Key.F4 || (e.Key == Key.Down && (Keyboard.Modifiers & ModifierKeys.Alt) == ModifierKeys.Alt))
                {
                    IsDropDownOpen = !IsDropDownOpen;
                    e.Handled = true;
                }
                else if (e.Key == Key.Escape && IsDropDownOpen)
                {
                    IsDropDownOpen = false;
                    e.Handled = true;
                }
            };
            _input.LostFocus += (s, e) =>
            {
                if (!_suppressText && !IsDropDownOpen) EvaluateAndCommit(_input.Text);
            };
            Grid.SetColumn(_input, 0);
            grid.Children.Add(_input);

            _calcButton = new Button
            {
                Content = "≡",
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand
            };
            _calcButton.Click += (s, e) =>
            {
                if (!ReadOnly) IsDropDownOpen = !IsDropDownOpen;
            };
            Grid.SetColumn(_calcButton, 1);
            grid.Children.Add(_calcButton);

            _border = new Border
            {
                CornerRadius = new CornerRadius(4),
                BorderThickness = new Thickness(1),
                Child = grid
            };
            AddVisualChild(_border);
            AddLogicalChild(_border);

            // Popup Calculator Pad
            var popupRoot = new StackPanel { Margin = new Thickness(8), Width = 216 };
            _expressionPreview = new TextBlock
            {
                FontSize = 12,
                TextAlignment = TextAlignment.Right,
                Margin = new Thickness(0, 0, 0, 6),
                Text = "0"
            };
            popupRoot.Children.Add(_expressionPreview);

            var pad = new UniformGrid { Columns = 4, Rows = 5 };
            string[] keys = { "7", "8", "9", "/", "4", "5", "6", "*", "1", "2", "3", "-", "0", ".", "C", "+", "(", ")", "⌫", "=" };
            foreach (string k in keys)
            {
                string keyLabel = k;
                var btn = new Button
                {
                    Content = keyLabel,
                    Margin = new Thickness(2),
                    Height = 30,
                    Cursor = Cursors.Hand
                };
                btn.Click += (s, e) => HandleCalcKey(keyLabel);
                pad.Children.Add(btn);
            }
            popupRoot.Children.Add(pad);

            _popupBorder = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Child = popupRoot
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

        public decimal Value
        {
            get => _value;
            set
            {
                if (_value != value)
                {
                    _value = value;
                    UpdateDisplay();
                    IsModified = true;
                    ValueChanged?.Invoke(this, EventArgs.Empty);
                    EditValueChanged?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        public string DisplayFormat
        {
            get => _format;
            set { _format = string.IsNullOrEmpty(value) ? "N2" : value; UpdateDisplay(); }
        }

        public object? EditValue
        {
            get => _value;
            set
            {
                if (value == null) Value = 0m;
                else if (value is decimal d) Value = d;
                else if (MathExpressionParser.TryEvaluate(value.ToString(), out decimal parsed)) Value = parsed;
            }
        }

        public bool IsModified { get; set; }

        public bool ReadOnly
        {
            get => _input.IsReadOnly;
            set { _input.IsReadOnly = value; _calcButton.IsEnabled = !value; }
        }

        public bool IsDropDownOpen
        {
            get => _popup.IsOpen;
            set
            {
                if (value) _expressionPreview.Text = _value.ToString(CultureInfo.InvariantCulture);
                _popup.IsOpen = value;
            }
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

        public void Reset() { Value = 0m; IsModified = false; HasError = false; _errorText = null; }
        public void Clear() => Reset();

        public bool EvaluateExpression(string expression) => EvaluateAndCommit(expression);

        private bool EvaluateAndCommit(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                Value = 0m;
                return true;
            }
            if (MathExpressionParser.TryEvaluate(text, out decimal result))
            {
                Value = result;
                HasError = false;
                return true;
            }
            HasError = true;
            _errorText = "Invalid numeric expression.";
            return false;
        }

        private void HandleCalcKey(string key)
        {
            string expr = _expressionPreview.Text ?? "0";
            if (key == "C") _expressionPreview.Text = "0";
            else if (key == "⌫") _expressionPreview.Text = expr.Length > 1 ? expr.Substring(0, expr.Length - 1) : "0";
            else if (key == "=")
            {
                if (EvaluateAndCommit(expr)) IsDropDownOpen = false;
            }
            else
            {
                _expressionPreview.Text = expr == "0" && char.IsDigit(key[0]) ? key : expr + key;
            }
        }

        private void UpdateDisplay()
        {
            _suppressText = true;
            try { _input.Text = _value.ToString(_format, CultureInfo.CurrentCulture); }
            finally { _suppressText = false; }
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
            _input.Foreground = ZeroWpfTheme.TextPrimary;
            _input.CaretBrush = ZeroWpfTheme.PrimaryAccent;
            _calcButton.Background = ZeroWpfTheme.BgCard;
            _calcButton.Foreground = ZeroWpfTheme.TextPrimary;
            _popupBorder.Background = ZeroWpfTheme.BgCard;
            _popupBorder.BorderBrush = ZeroWpfTheme.BorderDefault;
            _expressionPreview.Foreground = ZeroWpfTheme.TextPrimary;
        }
    }
}
