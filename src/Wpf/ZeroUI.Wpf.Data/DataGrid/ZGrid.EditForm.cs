using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using ZeroUI.Core.Data;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Wpf.DataGrid
{
    public sealed class EditFormCommittedEventArgs : EventArgs
    {
        public EditFormCommittedEventArgs(int modelRowIndex, IReadOnlyDictionary<int, string> values)
        {
            ModelRowIndex = modelRowIndex;
            Values = values;
        }

        public int ModelRowIndex { get; }
        public IReadOnlyDictionary<int, string> Values { get; }
    }

    public partial class ZGrid
    {
        public event EventHandler<EditFormCommittedEventArgs>? EditFormCommitted;

        /// <summary>
        /// Builds a themed modal edit window for all visible editable columns of <paramref name="modelRow"/>.
        /// </summary>
        public Window? CreateEditForm(int modelRow)
        {
            if (_dataSource == null || modelRow < 0 || modelRow >= _dataSource.TotalRowCount)
            {
                return null;
            }

            var window = new Window
            {
                Title = $"Edit Row #{modelRow + 1}",
                Width = 440,
                SizeToContent = SizeToContent.Height,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                ResizeMode = ResizeMode.NoResize,
                Background = ZeroWpfTheme.BgCard,
                Foreground = ZeroWpfTheme.TextPrimary
            };

            var stack = new StackPanel { Margin = new Thickness(16) };
            var editors = new Dictionary<int, TextBox>();
            CellValueBuffer buf = new CellValueBuffer();

            for (int c = 0; c < _columns.Count; c++)
            {
                var col = _columns[c];
                if (!col.IsVisible || col.ReadOnly) continue;

                buf.Reset();
                GetCellValueResolved(modelRow, c, ref buf);

                stack.Children.Add(new TextBlock
                {
                    Text = string.IsNullOrWhiteSpace(col.HeaderText) ? col.FieldName : col.HeaderText,
                    FontSize = 11.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = ZeroWpfTheme.TextSecondary,
                    Margin = new Thickness(0, 6, 0, 2)
                });

                var tb = new TextBox
                {
                    Text = buf.Text.ToString(),
                    Padding = new Thickness(6, 4, 6, 4),
                    Background = ZeroWpfTheme.BgInput,
                    Foreground = ZeroWpfTheme.TextPrimary,
                    BorderBrush = ZeroWpfTheme.BorderDefault
                };
                editors[c] = tb;
                stack.Children.Add(tb);
            }

            var buttons = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 14, 0, 0)
            };

            var saveBtn = new Button
            {
                Content = "Save",
                Width = 84,
                Padding = new Thickness(10, 4, 10, 4),
                Margin = new Thickness(0, 0, 8, 0),
                Background = ZeroWpfTheme.PrimaryAccent,
                Foreground = ZeroWpfTheme.OnPrimary,
                BorderThickness = new Thickness(0)
            };
            saveBtn.Click += (s, e) =>
            {
                var values = new Dictionary<int, string>(editors.Count);
                foreach (var kv in editors) values[kv.Key] = kv.Value.Text;
                CommitEditFormValues(modelRow, values);
                window.DialogResult = true;
                window.Close();
            };

            var cancelBtn = new Button
            {
                Content = "Cancel",
                Width = 84,
                Padding = new Thickness(10, 4, 10, 4),
                Background = ZeroWpfTheme.BgPrimary,
                Foreground = ZeroWpfTheme.TextPrimary,
                BorderBrush = ZeroWpfTheme.BorderDefault
            };
            cancelBtn.Click += (s, e) =>
            {
                window.DialogResult = false;
                window.Close();
            };

            buttons.Children.Add(saveBtn);
            buttons.Children.Add(cancelBtn);
            stack.Children.Add(buttons);
            window.Content = stack;
            return window;
        }

        public bool ShowEditForm(int modelRow)
        {
            var form = CreateEditForm(modelRow);
            if (form == null) return false;
            var owner = Window.GetWindow(this);
            if (owner != null) form.Owner = owner;
            return form.ShowDialog() == true;
        }

        public void CommitEditFormValues(int modelRow, IReadOnlyDictionary<int, string> values)
        {
            if (values == null || modelRow < 0) return;

            if (_dataSource is IZeroEditableSource editable)
            {
                foreach (var kv in values)
                {
                    if (kv.Key >= 0 && kv.Key < _columns.Count && !_columns[kv.Key].ReadOnly)
                    {
                        if (_columns[kv.Key].IsUnbound)
                        {
                            SetUnboundValue(modelRow, kv.Key, kv.Value);
                        }
                        else
                        {
                            editable.SetCellValue(modelRow, kv.Key, kv.Value);
                        }
                    }
                }
            }
            else
            {
                foreach (var kv in values)
                {
                    if (kv.Key >= 0 && kv.Key < _columns.Count && _columns[kv.Key].IsUnbound)
                    {
                        SetUnboundValue(modelRow, kv.Key, kv.Value);
                    }
                }
            }

            EditFormCommitted?.Invoke(this, new EditFormCommittedEventArgs(modelRow, values));
            RequestInvalidateVisual();
        }
    }
}
