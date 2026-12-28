using System;
using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using ZeroUI.Core.Data;
using ZeroUI.Core.Editors;
using ZeroUI.Core.Theme;
using ZeroUI.Wpf.Base;
using ZeroUI.Wpf.DataGrid;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Wpf.Editors
{
    /// <summary>
    /// Multi-column lookup dropdown editor hosting an embedded virtual <see cref="ZGrid"/>.
    /// Physically located in ZeroUI.Wpf.Data/LookupEditors to preserve zero dependency from Editors to Data.
    /// </summary>
    public class ZGridLookupEdit : WpfControlBase, IZeroEditor
    {
        private readonly Border _border;
        private readonly TextBlock _display;
        private readonly TextBlock _arrow;
        private readonly Popup _popup;
        private readonly Border _popupBorder;
        private readonly TextBox _searchBox;
        private readonly ZGrid _grid;
        private object? _editValue;
        private string _displayText = string.Empty;
        private string _placeholder = "Select item...";
        private bool _readOnly;
        private bool _hasError;
        private string? _errorText;

        public event EventHandler? EditValueChanged;

        public ZGridLookupEdit()
        {
            Height = 30;
            MinWidth = 180;

            var headerGrid = new Grid();
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });

            _display = new TextBlock
            {
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 4, 0),
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            Grid.SetColumn(_display, 0);
            headerGrid.Children.Add(_display);

            _arrow = new TextBlock { Text = "▾", VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
            Grid.SetColumn(_arrow, 1);
            headerGrid.Children.Add(_arrow);

            _border = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Cursor = Cursors.Hand,
                Child = headerGrid
            };
            _border.MouseLeftButtonDown += (s, e) =>
            {
                if (!_readOnly) IsDropDownOpen = !IsDropDownOpen;
            };
            AddVisualChild(_border);
            AddLogicalChild(_border);

            var popupLayout = new DockPanel { Width = 420, Height = 280 };
            _searchBox = new TextBox
            {
                Margin = new Thickness(6),
                Padding = new Thickness(6, 4, 6, 4)
            };
            _searchBox.TextChanged += (s, e) => ApplyFilter(_searchBox.Text);
            DockPanel.SetDock(_searchBox, Dock.Top);
            popupLayout.Children.Add(_searchBox);

            _grid = new ZGrid { ShowGroupPanel = false };
            _grid.MouseLeftButtonDown += (s, e) => { if (e.ClickCount == 2) CommitFocusedRow(); };
            _grid.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter) { CommitFocusedRow(); e.Handled = true; }
                else if (e.Key == Key.Escape) { IsDropDownOpen = false; e.Handled = true; }
            };
            popupLayout.Children.Add(_grid);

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

        public ZGrid GridView => _grid;

        public IEnumerable? ItemsSource
        {
            get => _grid.ItemsSource;
            set => _grid.ItemsSource = value;
        }

        public string DisplayMember { get; set; } = "Name";
        public string ValueMember { get; set; } = "Id";

        public bool IsDropDownOpen
        {
            get => _popup.IsOpen;
            set
            {
                if (value && _readOnly) return;
                _popup.IsOpen = value;
                if (value) _searchBox.Focus();
            }
        }

        public object? EditValue
        {
            get => _editValue;
            set
            {
                _editValue = value;
                _displayText = value?.ToString() ?? string.Empty;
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

        public void Reset()
        {
            _editValue = null;
            _displayText = string.Empty;
            _searchBox.Text = string.Empty;
            UpdateDisplay();
            IsModified = false;
            HasError = false;
            _errorText = null;
        }

        public void Clear() => Reset();

        private void ApplyFilter(string text)
        {
            _grid.FindQuery = text ?? string.Empty;
        }

        private void CommitFocusedRow()
        {
            if (_grid.DataSource == null || _grid.SelectedRowCount <= 0)
            {
                IsDropDownOpen = false;
                return;
            }
            var selected = _grid.GetSelectedRowIndices();
            if (selected.Count > 0)
            {
                int colIdx = FindColumnIndex(DisplayMember);
                if (colIdx < 0) colIdx = 0;
                int valColIdx = FindColumnIndex(ValueMember);
                if (valColIdx < 0) valColIdx = colIdx;

                _displayText = _grid.GetModelCellDisplayText(selected[0], colIdx);
                _editValue = _grid.GetModelCellDisplayText(selected[0], valColIdx);
                UpdateDisplay();
                IsModified = true;
                EditValueChanged?.Invoke(this, EventArgs.Empty);
            }
            IsDropDownOpen = false;
        }

        private int FindColumnIndex(string fieldName)
        {
            for (int c = 0; c < _grid.Columns.Count; c++)
            {
                if (string.Equals(_grid.Columns[c].FieldName, fieldName, StringComparison.OrdinalIgnoreCase))
                    return c;
            }
            return -1;
        }

        private void UpdateDisplay()
        {
            if (string.IsNullOrEmpty(_displayText))
            {
                _display.Text = _placeholder;
                _display.Foreground = ZeroWpfTheme.TextSecondary;
            }
            else
            {
                _display.Text = _displayText;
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
            _arrow.Foreground = ZeroWpfTheme.TextSecondary;
            _popupBorder.Background = ZeroWpfTheme.BgCard;
            _popupBorder.BorderBrush = ZeroWpfTheme.BorderDefault;
            _searchBox.Background = ZeroWpfTheme.BgInput;
            _searchBox.Foreground = ZeroWpfTheme.TextPrimary;
            UpdateDisplay();
        }
    }
}
