using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ZeroUI.Core.Editors;
using ZeroUI.Core.Theme;
using ZeroUI.Wpf.Base;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Wpf.Editors
{
    /// <summary>
    /// Editable combo editor remembering most-recently-used values.
    /// </summary>
    public class ZMruEdit : WpfControlBase, IZeroEditor
    {
        private readonly ComboBox _inner;
        private readonly List<string> _history = new List<string>();
        private int _maxHistory = 12;
        private bool _hasError;
        private string? _errorText;

        public event EventHandler? EditValueChanged;

        public ZMruEdit()
        {
            Height = 30;
            MinWidth = 120;

            _inner = new ComboBox
            {
                IsEditable = true,
                Style = ZeroWpfStyles.ComboBoxStyle,
                ItemContainerStyle = ZeroWpfStyles.ComboBoxItemStyle
            };
            _inner.AddHandler(TextBox.TextChangedEvent, new TextChangedEventHandler((s, e) =>
            {
                IsModified = true;
                EditValueChanged?.Invoke(this, EventArgs.Empty);
            }));
            _inner.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter) RememberCurrent();
            };
            _inner.LostFocus += (s, e) => RememberCurrent();

            AddVisualChild(_inner);
            AddLogicalChild(_inner);
            ApplyThemeColors();
        }

        protected override int VisualChildrenCount => 1;
        protected override System.Windows.Media.Visual GetVisualChild(int index) => _inner;

        protected override Size MeasureOverride(Size availableSize)
        {
            _inner.Measure(availableSize);
            return _inner.DesiredSize;
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            _inner.Arrange(new Rect(finalSize));
            return finalSize;
        }

        public int MaxHistory
        {
            get => _maxHistory;
            set => _maxHistory = Math.Max(1, value);
        }

        public IReadOnlyList<string> History => _history;

        public object? EditValue
        {
            get => _inner.Text;
            set
            {
                _inner.Text = value?.ToString() ?? string.Empty;
                IsModified = true;
                EditValueChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public bool IsModified { get; set; }

        public bool ReadOnly
        {
            get => !_inner.IsEnabled;
            set => _inner.IsEnabled = !value;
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

        public void RememberCurrent()
        {
            string text = _inner.Text?.Trim() ?? string.Empty;
            if (text.Length == 0) return;
            _history.RemoveAll(h => string.Equals(h, text, StringComparison.OrdinalIgnoreCase));
            _history.Insert(0, text);
            while (_history.Count > _maxHistory)
                _history.RemoveAt(_history.Count - 1);
            _inner.Items.Clear();
            foreach (var h in _history)
                _inner.Items.Add(h);
        }

        public void ClearHistory()
        {
            _history.Clear();
            _inner.Items.Clear();
        }

        public void Reset()
        {
            _inner.Text = string.Empty;
            IsModified = false;
            HasError = false;
            _errorText = null;
        }

        public void Clear() => Reset();

        protected override void OnThemeChanged()
        {
            base.OnThemeChanged();
            ApplyThemeColors();
        }

        private void ApplyThemeColors()
        {
            if (_inner == null) return;
            _inner.BorderBrush = _hasError ? ZeroWpfTheme.DangerAccent : ZeroWpfTheme.BorderDefault;
        }
    }
}
