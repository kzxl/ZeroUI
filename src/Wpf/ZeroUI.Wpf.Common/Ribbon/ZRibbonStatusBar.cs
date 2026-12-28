using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ZeroUI.Wpf.Base;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Wpf.Ribbon
{
    /// <summary>
    /// Bottom enterprise status bar paired with WPF <see cref="ZRibbon"/>.
    /// </summary>
    public class ZRibbonStatusBar : WpfControlBase
    {
        private readonly Border _root;
        private readonly StackPanel _leftPanel;
        private readonly StackPanel _rightPanel;
        private readonly List<RibbonStatusItem> _leftItems = new List<RibbonStatusItem>();
        private readonly List<RibbonStatusItem> _rightItems = new List<RibbonStatusItem>();

        public event EventHandler<RibbonStatusItem>? StatusItemClick;

        public ZRibbonStatusBar()
        {
            Height = 26;
            _leftPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _rightPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            var dock = new DockPanel();
            DockPanel.SetDock(_rightPanel, Dock.Right);
            dock.Children.Add(_rightPanel);
            dock.Children.Add(_leftPanel);

            _root = new Border { BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(8, 0, 8, 0), Child = dock };
            AddVisualChild(_root);
            AddLogicalChild(_root);
            OnThemeChanged();
        }

        protected override int VisualChildrenCount => 1;
        protected override Visual GetVisualChild(int index) => _root;

        protected override Size MeasureOverride(Size availableSize)
        {
            _root.Measure(availableSize);
            return _root.DesiredSize;
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            _root.Arrange(new Rect(finalSize));
            return finalSize;
        }

        public List<RibbonStatusItem> LeftItems => _leftItems;
        public List<RibbonStatusItem> RightItems => _rightItems;

        public void SetStatusText(string text)
        {
            var primary = _leftItems.Find(i => i.Id == "status-primary");
            if (primary == null)
            {
                primary = new RibbonStatusItem { Id = "status-primary" };
                _leftItems.Insert(0, primary);
            }
            primary.Text = text ?? string.Empty;
            RebuildItems();
        }

        public void RebuildItems()
        {
            if (_leftPanel == null || _rightPanel == null) return;
            _leftPanel.Children.Clear();
            _rightPanel.Children.Clear();

            foreach (var item in _leftItems) AddItemElement(_leftPanel, item);
            foreach (var item in _rightItems) AddItemElement(_rightPanel, item);
        }

        private void AddItemElement(StackPanel target, RibbonStatusItem item)
        {
            if (item == null || !item.Visible) return;
            string caption = string.IsNullOrEmpty(item.BadgeText) ? item.Text : $"{item.Text} ({item.BadgeText})";
            var tb = new TextBlock
            {
                Text = caption,
                FontSize = 11.5,
                Margin = new Thickness(0, 0, 12, 0),
                Foreground = item.Enabled ? ZeroWpfTheme.TextPrimary : ZeroWpfTheme.TextSecondary,
                VerticalAlignment = VerticalAlignment.Center
            };
            tb.MouseLeftButtonDown += (s, e) =>
            {
                if (!item.Enabled) return;
                item.RaiseClick();
                StatusItemClick?.Invoke(this, item);
            };
            target.Children.Add(tb);
        }

        protected override void OnThemeChanged()
        {
            base.OnThemeChanged();
            if (_root == null) return;
            _root.Background = ZeroWpfTheme.BgInput;
            _root.BorderBrush = ZeroWpfTheme.BorderDefault;
            RebuildItems();
        }
    }
}
