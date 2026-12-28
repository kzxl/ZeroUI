using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using ZeroUI.Core.Data;
using ZeroUI.Core.Editors;
using ZeroUI.Core.Theme;
using ZeroUI.Wpf.Base;
using ZeroUI.Wpf.Theme;
using ZeroUI.Wpf.TreeList;

namespace ZeroUI.Wpf.Editors
{
    /// <summary>
    /// Hierarchical lookup dropdown editor hosting an embedded <see cref="ZTreeList"/>.
    /// Physically located in ZeroUI.Wpf.Data/LookupEditors to preserve zero dependency from Editors to Data.
    /// </summary>
    public class ZTreeListLookUpEdit : WpfControlBase, IZeroEditor
    {
        private readonly Border _border;
        private readonly TextBlock _display;
        private readonly TextBlock _arrow;
        private readonly Popup _popup;
        private readonly Border _popupBorder;
        private readonly ZTreeList _treeList;
        private object? _editValue;
        private string _displayText = string.Empty;
        private string _placeholder = "Select node...";
        private bool _readOnly;
        private bool _hasError;
        private string? _errorText;

        public event EventHandler? EditValueChanged;

        public ZTreeListLookUpEdit()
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

            _treeList = new ZTreeList { Width = 360, Height = 260 };
            _treeList.NodeSelected += (s, node) =>
            {
                if (node == null) return;
                _editValue = node.Tag ?? (object?)node.GetValue(0) ?? node;
                _displayText = node.GetValue(0)?.ToString() ?? node.ToString() ?? string.Empty;
                UpdateDisplay();
                IsModified = true;
                EditValueChanged?.Invoke(this, EventArgs.Empty);
                IsDropDownOpen = false;
            };

            _popupBorder = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(4),
                Child = _treeList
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

        public ZTreeList TreeList => _treeList;

        public TreeModel Model
        {
            get => _treeList.Model;
            set => _treeList.Model = value;
        }

        public bool IsDropDownOpen
        {
            get => _popup.IsOpen;
            set
            {
                if (value && _readOnly) return;
                _popup.IsOpen = value;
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
            UpdateDisplay();
            IsModified = false;
            HasError = false;
            _errorText = null;
        }

        public void Clear() => Reset();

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
            UpdateDisplay();
        }
    }
}
