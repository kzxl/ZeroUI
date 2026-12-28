using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ZeroUI.Core.Data;
using ZeroUI.Wpf.Editors;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Wpf.DataGrid
{
    /// <summary>
    /// Runtime Column Chooser tool window for ZeroUI WPF <see cref="ZGrid"/>.
    /// Supports live search filtering, two-way drag-and-drop to/from the grid header,
    /// drop-zone highlighting, and double-click restoration.
    /// </summary>
    public class ColumnChooserWindow : Window
    {
        private readonly ZGrid _grid;
        private readonly TextBox _txtSearch;
        private readonly Border _dropBanner;
        private readonly TextBlock _lblDropBanner;
        private readonly ListBox _hiddenColumnsList;
        private readonly TextBlock _lblEmptyHint;
        private readonly ZButton _btnShowColumn;
        private readonly ZButton _btnShowAll;
        private readonly TextBlock _lblInfo;

        private ZeroColumn? _potentialDragColumn;
        private Point _dragStartPoint;
        private bool _isDraggingOut;
        private bool _dropHighlightActive;

        public ColumnChooserWindow(ZGrid grid)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));

            Title = "Column Chooser";
            WindowStyle = WindowStyle.ToolWindow;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Width = 270;
            Height = 390;
            MinWidth = 220;
            MinHeight = 250;
            Topmost = true;
            ShowInTaskbar = false;

            var rootGrid = new Grid { Margin = new Thickness(10) };
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Info
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Search
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Drop Banner
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // List
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Buttons

            _lblInfo = new TextBlock
            {
                Text = "Drag to grid header or double-click:",
                FontSize = 11.5,
                Margin = new Thickness(0, 0, 0, 6)
            };
            Grid.SetRow(_lblInfo, 0);
            rootGrid.Children.Add(_lblInfo);

            _txtSearch = new TextBox
            {
                Height = 28,
                VerticalContentAlignment = VerticalAlignment.Center,
                Padding = new Thickness(6, 0, 6, 0),
                Margin = new Thickness(0, 0, 0, 6),
                BorderThickness = new Thickness(1)
            };
            _txtSearch.TextChanged += (_, _) => RefreshColumns();
            Grid.SetRow(_txtSearch, 1);
            rootGrid.Children.Add(_txtSearch);

            _lblDropBanner = new TextBlock
            {
                Text = "Drop here to hide column",
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            _dropBanner = new Border
            {
                Height = 30,
                CornerRadius = new CornerRadius(4),
                Margin = new Thickness(0, 0, 0, 6),
                Visibility = Visibility.Collapsed,
                Child = _lblDropBanner
            };
            Grid.SetRow(_dropBanner, 2);
            rootGrid.Children.Add(_dropBanner);

            var listHost = new Grid { Margin = new Thickness(0, 0, 0, 10) };

            _hiddenColumnsList = new ListBox
            {
                DisplayMemberPath = nameof(ZeroColumn.HeaderText),
                BorderThickness = new Thickness(1),
                FontSize = 12.5
            };
            _hiddenColumnsList.MouseDoubleClick += (_, e) =>
            {
                if (e.ChangedButton == MouseButton.Left)
                {
                    ShowSelectedColumn();
                }
            };
            _hiddenColumnsList.PreviewMouseLeftButtonDown += OnListMouseDown;
            _hiddenColumnsList.PreviewMouseMove += OnListMouseMove;
            _hiddenColumnsList.PreviewMouseLeftButtonUp += OnListMouseUp;
            _hiddenColumnsList.PreviewKeyDown += OnListKeyDown;
            _hiddenColumnsList.LostMouseCapture += OnListLostMouseCapture;

            _lblEmptyHint = new TextBlock
            {
                Text = "Drag a column header here\nto hide it from the grid.",
                TextAlignment = TextAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                FontSize = 11.5,
                FontStyle = FontStyles.Italic,
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed
            };

            listHost.Children.Add(_hiddenColumnsList);
            listHost.Children.Add(_lblEmptyHint);
            Grid.SetRow(listHost, 3);
            rootGrid.Children.Add(listHost);

            var bottomGrid = new Grid();
            bottomGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            bottomGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            bottomGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _btnShowColumn = new ZButton
            {
                Content = "Add Column",
                Variant = ButtonVariant.Primary,
                Height = 30,
                Padding = new Thickness(8, 2, 8, 2),
                FontSize = 12
            };
            _btnShowColumn.Click += (_, _) => ShowSelectedColumn();
            Grid.SetColumn(_btnShowColumn, 0);
            bottomGrid.Children.Add(_btnShowColumn);

            _btnShowAll = new ZButton
            {
                Content = "Show All",
                Variant = ButtonVariant.Secondary,
                Height = 30,
                Padding = new Thickness(8, 2, 8, 2),
                FontSize = 12
            };
            _btnShowAll.Click += (_, _) => ShowAllColumns();
            Grid.SetColumn(_btnShowAll, 2);
            bottomGrid.Children.Add(_btnShowAll);

            Grid.SetRow(bottomGrid, 4);
            rootGrid.Children.Add(bottomGrid);

            Content = rootGrid;

            ApplyThemeStyles();
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;

            RefreshColumns();
        }

        public string SearchText
        {
            get => _txtSearch.Text;
            set
            {
                _txtSearch.Text = value ?? string.Empty;
                RefreshColumns();
            }
        }

        public int HiddenColumnCount => _hiddenColumnsList.Items.Count;

        public bool IsDropHighlightActive => _dropHighlightActive;

        public void SetDropHighlight(bool active, string? columnTitle)
        {
            _dropHighlightActive = active;
            _dropBanner.Visibility = active ? Visibility.Visible : Visibility.Collapsed;
            _dropBanner.Background = ZeroWpfTheme.DangerAccent;
            if (active)
            {
                string title = string.IsNullOrWhiteSpace(columnTitle) ? "column" : columnTitle!;
                _lblDropBanner.Text = $"Drop here to hide '{title}'";
            }
            _hiddenColumnsList.BorderBrush = active ? ZeroWpfTheme.DangerAccent : ZeroWpfTheme.BorderDefault;
        }

        public void RefreshColumns()
        {
            string query = (_txtSearch.Text ?? string.Empty).Trim();
            _hiddenColumnsList.Items.Clear();

            for (int i = 0; i < _grid.Columns.Count; i++)
            {
                var col = _grid.Columns[i];
                if (col.IsVisible)
                    continue;

                if (query.Length > 0)
                {
                    string header = col.HeaderText ?? string.Empty;
                    string field = col.FieldName ?? string.Empty;
                    if (header.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0 &&
                        field.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        continue;
                    }
                }

                _hiddenColumnsList.Items.Add(col);
            }

            bool hasItems = _hiddenColumnsList.Items.Count > 0;
            _btnShowColumn.IsEnabled = hasItems;
            _btnShowAll.IsEnabled = hasItems;
            _lblEmptyHint.Visibility = hasItems ? Visibility.Collapsed : Visibility.Visible;
            if (!hasItems)
            {
                _lblEmptyHint.Text = query.Length > 0
                    ? "No hidden columns match filter."
                    : "Drag a column header here\nto hide it from the grid.";
            }
        }

        private void OnListMouseDown(object sender, MouseButtonEventArgs e)
        {
            var pt = e.GetPosition(_hiddenColumnsList);
            var hit = _hiddenColumnsList.InputHitTest(pt) as DependencyObject;
            var item = FindAncestor<ListBoxItem>(hit);
            if (item?.DataContext is ZeroColumn col)
            {
                _hiddenColumnsList.SelectedItem = col;
                _potentialDragColumn = col;
                _dragStartPoint = pt;
            }
            else
            {
                _potentialDragColumn = null;
            }
        }

        private void OnListMouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton != MouseButtonState.Pressed || _potentialDragColumn == null)
                return;

            var pt = e.GetPosition(_hiddenColumnsList);
            if (!_isDraggingOut &&
                (Math.Abs(pt.X - _dragStartPoint.X) > 6 || Math.Abs(pt.Y - _dragStartPoint.Y) > 6))
            {
                _isDraggingOut = true;
                _hiddenColumnsList.CaptureMouse();
                _grid.BeginExternalColumnDrag(_potentialDragColumn, GetScreenDipPoint(e));
            }

            if (_isDraggingOut)
            {
                _grid.UpdateExternalColumnDrag(GetScreenDipPoint(e));
            }
        }

        private void OnListMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (_isDraggingOut)
            {
                _isDraggingOut = false;
                _potentialDragColumn = null;
                var screenDip = GetScreenDipPoint(e);
                _hiddenColumnsList.ReleaseMouseCapture();
                _grid.CompleteExternalColumnDrag(screenDip);
                RefreshColumns();
                e.Handled = true;
            }
            else
            {
                _potentialDragColumn = null;
            }
        }

        private void OnListKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && _isDraggingOut)
            {
                CancelDragOut();
                e.Handled = true;
            }
            else if (e.Key == Key.Enter || e.Key == Key.Space)
            {
                ShowSelectedColumn();
                e.Handled = true;
            }
        }

        private void OnListLostMouseCapture(object sender, MouseEventArgs e)
        {
            if (_isDraggingOut)
            {
                CancelDragOut();
            }
        }

        private void CancelDragOut()
        {
            _isDraggingOut = false;
            _potentialDragColumn = null;
            if (_hiddenColumnsList.IsMouseCaptured)
            {
                _hiddenColumnsList.ReleaseMouseCapture();
            }
            _grid.CancelColumnDrag();
        }

        private Point GetScreenDipPoint(MouseEventArgs e)
        {
            var local = e.GetPosition(this);
            var screenPx = PointToScreen(local);
            var source = PresentationSource.FromVisual(this);
            if (source?.CompositionTarget != null)
            {
                return source.CompositionTarget.TransformFromDevice.Transform(screenPx);
            }
            return screenPx;
        }

        private static T? FindAncestor<T>(DependencyObject? current) where T : DependencyObject
        {
            while (current != null)
            {
                if (current is T match) return match;
                current = VisualTreeHelper.GetParent(current);
            }
            return null;
        }

        private void ApplyThemeStyles()
        {
            Background = ZeroWpfTheme.BgCard;
            Foreground = ZeroWpfTheme.TextPrimary;
            _lblInfo.Foreground = ZeroWpfTheme.TextSecondary;
            _txtSearch.Background = ZeroWpfTheme.BgInput;
            _txtSearch.Foreground = ZeroWpfTheme.TextPrimary;
            _txtSearch.BorderBrush = ZeroWpfTheme.BorderDefault;
            _hiddenColumnsList.Background = ZeroWpfTheme.BgInput;
            _hiddenColumnsList.Foreground = ZeroWpfTheme.TextPrimary;
            _hiddenColumnsList.BorderBrush = _dropHighlightActive ? ZeroWpfTheme.DangerAccent : ZeroWpfTheme.BorderDefault;
            _lblEmptyHint.Foreground = ZeroWpfTheme.TextMuted;
            _dropBanner.Background = ZeroWpfTheme.DangerAccent;
        }

        private void ShowSelectedColumn()
        {
            if (_hiddenColumnsList.SelectedItem is ZeroColumn col)
            {
                col.IsVisible = true;
                _grid.InvalidateVisual();
                RefreshColumns();
            }
        }

        private void ShowAllColumns()
        {
            for (int i = 0; i < _grid.Columns.Count; i++)
            {
                _grid.Columns[i].IsVisible = true;
            }
            _grid.InvalidateVisual();
            RefreshColumns();
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            if (_isDraggingOut) CancelDragOut();
            e.Cancel = true;
            Hide();
            base.OnClosing(e);
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            ZeroWpfTheme.ThemeChanged += ApplyThemeStyles;
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            ZeroWpfTheme.ThemeChanged -= ApplyThemeStyles;
        }
    }
}
