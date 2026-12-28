using System;
using System.Windows;
using System.Windows.Controls;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Wpf.Data
{
    /// <summary>
    /// Split master-detail container with draggable themed divider and horizontal/vertical orientation.
    /// </summary>
    public class ZMasterDetail : Control
    {
        private readonly Grid _grid;
        private readonly ContentPresenter _masterHost;
        private readonly ContentPresenter _detailHost;
        private readonly GridSplitter _splitter;
        private System.Windows.Controls.Control? _masterControl;
        private System.Windows.Controls.Control? _detailControl;
        private System.Windows.Controls.Orientation _orientation = System.Windows.Controls.Orientation.Horizontal;
        private int _splitterPosition = 260;
        private int _splitterWidth = 6;
        private int _minMasterSize = 100;
        private int _minDetailSize = 100;

        public event EventHandler? MasterSelectionChanged;

        public ZMasterDetail()
        {
            _grid = new Grid();
            _masterHost = new ContentPresenter();
            _detailHost = new ContentPresenter();
            _splitter = new GridSplitter { HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch };

            AddVisualChild(_grid);
            AddLogicalChild(_grid);
            RebuildLayout();

            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
            OnThemeChanged();
        }

        protected override int VisualChildrenCount => 1;
        protected override System.Windows.Media.Visual GetVisualChild(int index) => _grid;

        protected override Size MeasureOverride(Size availableSize)
        {
            _grid.Measure(availableSize);
            return _grid.DesiredSize;
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            _grid.Arrange(new Rect(finalSize));
            return finalSize;
        }

        public System.Windows.Controls.Control? MasterControl
        {
            get => _masterControl;
            set { _masterControl = value; _masterHost.Content = value; }
        }

        public System.Windows.Controls.Control? DetailControl
        {
            get => _detailControl;
            set { _detailControl = value; _detailHost.Content = value; }
        }

        public System.Windows.Controls.Orientation Orientation
        {
            get => _orientation;
            set { _orientation = value; RebuildLayout(); }
        }

        public int SplitterPosition
        {
            get => _splitterPosition;
            set { _splitterPosition = Math.Max(_minMasterSize, value); RebuildLayout(); }
        }

        public int SplitterWidth
        {
            get => _splitterWidth;
            set { _splitterWidth = Math.Max(3, Math.Min(16, value)); RebuildLayout(); }
        }

        public int MinMasterSize
        {
            get => _minMasterSize;
            set { _minMasterSize = Math.Max(40, value); RebuildLayout(); }
        }

        public int MinDetailSize
        {
            get => _minDetailSize;
            set { _minDetailSize = Math.Max(40, value); RebuildLayout(); }
        }

        protected virtual void OnMasterSelectionChanged(EventArgs e) => MasterSelectionChanged?.Invoke(this, e);
        public void RaiseMasterSelectionChanged() => OnMasterSelectionChanged(EventArgs.Empty);

        private void RebuildLayout()
        {
            _grid.Children.Clear();
            _grid.RowDefinitions.Clear();
            _grid.ColumnDefinitions.Clear();

            if (_orientation == System.Windows.Controls.Orientation.Horizontal)
            {
                _grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(_splitterPosition), MinWidth = _minMasterSize });
                _grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(_splitterWidth) });
                _grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = _minDetailSize });

                Grid.SetColumn(_masterHost, 0);
                Grid.SetRow(_masterHost, 0);
                Grid.SetColumn(_splitter, 1);
                Grid.SetRow(_splitter, 0);
                Grid.SetColumn(_detailHost, 2);
                Grid.SetRow(_detailHost, 0);
                _splitter.ResizeDirection = GridResizeDirection.Columns;
            }
            else
            {
                _grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(_splitterPosition), MinHeight = _minMasterSize });
                _grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(_splitterWidth) });
                _grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star), MinHeight = _minDetailSize });

                Grid.SetRow(_masterHost, 0);
                Grid.SetColumn(_masterHost, 0);
                Grid.SetRow(_splitter, 1);
                Grid.SetColumn(_splitter, 0);
                Grid.SetRow(_detailHost, 2);
                Grid.SetColumn(_detailHost, 0);
                _splitter.ResizeDirection = GridResizeDirection.Rows;
            }

            _grid.Children.Add(_masterHost);
            _grid.Children.Add(_splitter);
            _grid.Children.Add(_detailHost);
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            ZeroWpfTheme.ThemeChanged += OnThemeChanged;
            OnThemeChanged();
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            ZeroWpfTheme.ThemeChanged -= OnThemeChanged;
        }

        private void OnThemeChanged()
        {
            if (!Dispatcher.CheckAccess()) return;
            _grid.Background = ZeroWpfTheme.BgPrimary;
            _splitter.Background = ZeroWpfTheme.BorderDefault;
        }
    }
}
