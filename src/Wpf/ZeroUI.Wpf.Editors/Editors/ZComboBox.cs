using System;
using System.Windows;
using System.Windows.Controls;
using ZeroUI.Core.Editors;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Wpf.Editors
{
    /// <summary>
    /// Modern styled ComboBox implementing <see cref="IZeroEditor"/> with dynamic dark/light skin sync.
    /// </summary>
    public class ZComboBox : ComboBox, IZeroEditor
    {
        public static readonly DependencyProperty IsModifiedProperty =
            DependencyProperty.Register(nameof(IsModified), typeof(bool), typeof(ZComboBox), new PropertyMetadata(false));

        public static readonly DependencyProperty ReadOnlyProperty =
            DependencyProperty.Register(nameof(ReadOnly), typeof(bool), typeof(ZComboBox),
                new PropertyMetadata(false, (d, e) =>
                {
                    if (d is ZComboBox cb) cb.IsEnabled = !(bool)e.NewValue;
                }));

        public static readonly DependencyProperty PlaceholderProperty =
            DependencyProperty.Register(nameof(Placeholder), typeof(string), typeof(ZComboBox), new PropertyMetadata(string.Empty));

        public static readonly DependencyProperty ShowClearButtonProperty =
            DependencyProperty.Register(nameof(ShowClearButton), typeof(bool), typeof(ZComboBox), new PropertyMetadata(false));

        public static readonly DependencyProperty HasErrorProperty =
            DependencyProperty.Register(nameof(HasError), typeof(bool), typeof(ZComboBox),
                new PropertyMetadata(false, (d, e) => ((ZComboBox)d).ApplyTheme()));

        public static readonly DependencyProperty ErrorTextProperty =
            DependencyProperty.Register(nameof(ErrorText), typeof(string), typeof(ZComboBox),
                new PropertyMetadata(null, (d, e) => ((ZComboBox)d).HasError = !string.IsNullOrEmpty(e.NewValue as string)));

        public event EventHandler? EditValueChanged;

        public ZComboBox()
        {
            Style = ZeroWpfStyles.ComboBoxStyle;
            ItemContainerStyle = ZeroWpfStyles.ComboBoxItemStyle;
            SelectionChanged += (s, e) =>
            {
                IsModified = true;
                EditValueChanged?.Invoke(this, EventArgs.Empty);
            };
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        public object? EditValue
        {
            get => SelectedValue ?? SelectedItem;
            set
            {
                if (!string.IsNullOrEmpty(SelectedValuePath))
                    SelectedValue = value;
                else
                    SelectedItem = value;
                IsModified = true;
                EditValueChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public bool IsModified
        {
            get => (bool)GetValue(IsModifiedProperty);
            set => SetValue(IsModifiedProperty, value);
        }

        public bool ReadOnly
        {
            get => (bool)GetValue(ReadOnlyProperty);
            set => SetValue(ReadOnlyProperty, value);
        }

        public string Placeholder
        {
            get => (string)GetValue(PlaceholderProperty);
            set => SetValue(PlaceholderProperty, value);
        }

        public bool ShowClearButton
        {
            get => (bool)GetValue(ShowClearButtonProperty);
            set => SetValue(ShowClearButtonProperty, value);
        }

        public bool HasError
        {
            get => (bool)GetValue(HasErrorProperty);
            set => SetValue(HasErrorProperty, value);
        }

        public string? ErrorText
        {
            get => (string?)GetValue(ErrorTextProperty);
            set => SetValue(ErrorTextProperty, value);
        }

        public void Reset()
        {
            SelectedIndex = -1;
            if (IsEditable) Text = string.Empty;
            IsModified = false;
            HasError = false;
            ErrorText = null;
        }

        public void Clear() => Reset();

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            ZeroWpfTheme.ThemeChanged += ApplyTheme;
            ApplyTheme();
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            ZeroWpfTheme.ThemeChanged -= ApplyTheme;
        }

        private void ApplyTheme()
        {
            if (!Dispatcher.CheckAccess()) return;
            BorderBrush = HasError ? ZeroWpfTheme.DangerAccent : ZeroWpfTheme.BorderDefault;
        }
    }
}
