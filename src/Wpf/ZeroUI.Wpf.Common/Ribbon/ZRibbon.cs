using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using ZeroUI.Wpf.Base;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Wpf.Ribbon
{
    /// <summary>
    /// Enterprise Ribbon control for WPF with Quick Access Toolbar, Backstage View,
    /// page/group merging, minimize toggle, and full theme synchronization.
    /// </summary>
    public class ZRibbon : WpfControlBase
    {
        private readonly Border _root;
        private readonly StackPanel _tabStrip;
        private readonly StackPanel _groupsStrip;
        private readonly Border _bodyBorder;
        private readonly TextBlock _userInfoBlock;
        private readonly Popup _backstagePopup;
        private readonly Border _backstageChrome;
        private readonly ContentPresenter _backstageHost;

        private readonly List<RibbonPage> _pages = new List<RibbonPage>();
        private readonly List<RibbonItem> _quickAccessItems = new List<RibbonItem>();
        private readonly List<RibbonPage> _mergedPages = new List<RibbonPage>();
        private ZRibbon? _mergedChildRibbon;

        private int _selectedPageIndex;
        private bool _isMinimized;
        private bool _showQuickAccessToolbar;
        private bool _showApplicationButton;
        private string _applicationButtonText = "File";
        private string? _userInfo;
        private UIElement? _backstageContent;
        private bool _isBackstageOpen;

        public event EventHandler<RibbonItemClickEventArgs>? ItemClick;
        public event EventHandler? SelectedPageChanged;
        public event EventHandler? MinimizedChanged;
        public event EventHandler? BackstageOpened;
        public event EventHandler? BackstageClosed;

        public ZRibbon()
        {
            var stack = new StackPanel();
            var headerDock = new DockPanel { Height = 30 };

            _userInfoBlock = new TextBlock
            {
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 12, 0),
                FontSize = 11.5
            };
            DockPanel.SetDock(_userInfoBlock, Dock.Right);
            headerDock.Children.Add(_userInfoBlock);

            _tabStrip = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Stretch };
            headerDock.Children.Add(_tabStrip);

            _groupsStrip = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(8, 6, 8, 6) };
            _bodyBorder = new Border
            {
                Height = 84,
                BorderThickness = new Thickness(0, 1, 0, 0),
                Child = new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = _groupsStrip }
            };

            stack.Children.Add(headerDock);
            stack.Children.Add(_bodyBorder);

            _root = new Border { BorderThickness = new Thickness(0, 0, 0, 1), Child = stack };
            AddVisualChild(_root);
            AddLogicalChild(_root);

            _backstageHost = new ContentPresenter();
            var bsDock = new DockPanel { MinWidth = 420, MinHeight = 280 };
            var backBtn = new Button { Content = "← Back", Width = 84, Height = 32, Margin = new Thickness(8), HorizontalAlignment = HorizontalAlignment.Left };
            backBtn.Click += (s, e) => CloseBackstage();
            DockPanel.SetDock(backBtn, Dock.Top);
            bsDock.Children.Add(backBtn);
            bsDock.Children.Add(_backstageHost);

            _backstageChrome = new Border { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Child = bsDock };
            _backstagePopup = new Popup
            {
                PlacementTarget = this,
                Placement = PlacementMode.Bottom,
                StaysOpen = false,
                AllowsTransparency = true,
                Child = _backstageChrome
            };
            _backstagePopup.Closed += (s, e) =>
            {
                if (_isBackstageOpen)
                {
                    _isBackstageOpen = false;
                    BackstageClosed?.Invoke(this, EventArgs.Empty);
                }
            };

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

        public List<RibbonPage> Pages => _pages;
        public List<RibbonItem> QuickAccessItems => _quickAccessItems;

        public string? UserInfo
        {
            get => _userInfo;
            set { _userInfo = value; _userInfoBlock.Text = value ?? string.Empty; }
        }

        public int SelectedPageIndex
        {
            get => _selectedPageIndex;
            set
            {
                int clamped = _pages.Count == 0 ? 0 : Math.Max(0, Math.Min(_pages.Count - 1, value));
                if (_selectedPageIndex != clamped)
                {
                    _selectedPageIndex = clamped;
                    SelectedPageChanged?.Invoke(this, EventArgs.Empty);
                    RebuildRibbonVisuals();
                }
            }
        }

        public RibbonPage? SelectedPage => _selectedPageIndex >= 0 && _selectedPageIndex < _pages.Count ? _pages[_selectedPageIndex] : null;

        public bool IsMinimized
        {
            get => _isMinimized;
            set
            {
                if (_isMinimized != value)
                {
                    _isMinimized = value;
                    _bodyBorder.Visibility = value ? Visibility.Collapsed : Visibility.Visible;
                    MinimizedChanged?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        public bool ShowQuickAccessToolbar
        {
            get => _showQuickAccessToolbar;
            set { _showQuickAccessToolbar = value; RebuildRibbonVisuals(); }
        }

        public bool ShowApplicationButton
        {
            get => _showApplicationButton;
            set { _showApplicationButton = value; RebuildRibbonVisuals(); }
        }

        public string ApplicationButtonText
        {
            get => _applicationButtonText;
            set { _applicationButtonText = string.IsNullOrEmpty(value) ? "File" : value; RebuildRibbonVisuals(); }
        }

        public UIElement? BackstageContent
        {
            get => _backstageContent;
            set { _backstageContent = value; _backstageHost.Content = value; }
        }

        public bool IsBackstageOpen => _isBackstageOpen;
        public bool IsMerged => _mergedChildRibbon != null;
        public ZRibbon? MergedChildRibbon => _mergedChildRibbon;

        public RibbonPage AddPage(string text)
        {
            var page = new RibbonPage(text);
            _pages.Add(page);
            RebuildRibbonVisuals();
            return page;
        }

        public RibbonItem AddQuickAccessItem(RibbonItem item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            _quickAccessItems.Add(item);
            RebuildRibbonVisuals();
            return item;
        }

        public RibbonItem? FindItem(string idOrText)
        {
            foreach (var p in _pages)
                foreach (var g in p.Groups)
                    foreach (var it in g.Items)
                        if (string.Equals(it.Id, idOrText, StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(it.Text, idOrText, StringComparison.OrdinalIgnoreCase))
                            return it;
            return null;
        }

        public void OpenBackstage()
        {
            if (_isBackstageOpen) return;
            _isBackstageOpen = true;
            _backstagePopup.IsOpen = true;
            BackstageOpened?.Invoke(this, EventArgs.Empty);
        }

        public void CloseBackstage()
        {
            if (!_isBackstageOpen) return;
            _isBackstageOpen = false;
            _backstagePopup.IsOpen = false;
            BackstageClosed?.Invoke(this, EventArgs.Empty);
        }

        public void MergeRibbon(ZRibbon childRibbon)
        {
            if (childRibbon == null || ReferenceEquals(childRibbon, this)) return;
            UnmergeRibbon();
            _mergedChildRibbon = childRibbon;
            foreach (var page in childRibbon.Pages)
            {
                if (page == null) continue;
                _mergedPages.Add(page);
                if (!_pages.Contains(page)) _pages.Add(page);
            }
            RebuildRibbonVisuals();
        }

        public void UnmergeRibbon()
        {
            if (_mergedChildRibbon == null) return;
            foreach (var page in _mergedPages) _pages.Remove(page);
            _mergedPages.Clear();
            _mergedChildRibbon = null;
            if (_selectedPageIndex >= _pages.Count) _selectedPageIndex = Math.Max(0, _pages.Count - 1);
            RebuildRibbonVisuals();
        }

        private void RebuildRibbonVisuals()
        {
            if (_tabStrip == null || _groupsStrip == null) return;
            _tabStrip.Children.Clear();
            _groupsStrip.Children.Clear();

            if (_showApplicationButton)
            {
                var appBtn = new Button
                {
                    Content = _applicationButtonText,
                    Padding = new Thickness(12, 2, 12, 2),
                    Margin = new Thickness(4, 2, 6, 2),
                    Background = ZeroWpfTheme.PrimaryAccent,
                    Foreground = ZeroWpfTheme.SelectionForeground,
                    BorderThickness = new Thickness(0),
                    Cursor = Cursors.Hand
                };
                appBtn.Click += (s, e) => { if (_isBackstageOpen) CloseBackstage(); else OpenBackstage(); };
                _tabStrip.Children.Add(appBtn);
            }

            if (_showQuickAccessToolbar)
            {
                foreach (var qi in _quickAccessItems)
                {
                    if (!qi.Visible) continue;
                    var captured = qi;
                    var qBtn = new Button
                    {
                        Content = qi.Text,
                        Padding = new Thickness(6, 2, 6, 2),
                        Margin = new Thickness(2, 4, 2, 4),
                        Background = ZeroWpfTheme.BgCard,
                        Foreground = ZeroWpfTheme.TextPrimary,
                        BorderBrush = ZeroWpfTheme.BorderDefault,
                        BorderThickness = new Thickness(1),
                        IsEnabled = qi.Enabled
                    };
                    qBtn.Click += (s, e) =>
                    {
                        captured.RaiseClick();
                        ItemClick?.Invoke(this, new RibbonItemClickEventArgs(captured, new RibbonGroup("Quick Access"), SelectedPage ?? new RibbonPage("Quick Access")));
                    };
                    _tabStrip.Children.Add(qBtn);
                }
            }

            for (int i = 0; i < _pages.Count; i++)
            {
                var page = _pages[i];
                if (!page.Visible) continue;
                int idx = i;
                bool selected = i == _selectedPageIndex;
                var tab = new Border
                {
                    Padding = new Thickness(12, 4, 12, 4),
                    Margin = new Thickness(2, 2, 2, 0),
                    Background = selected ? ZeroWpfTheme.BgCard : Brushes.Transparent,
                    BorderBrush = selected ? ZeroWpfTheme.PrimaryAccent : Brushes.Transparent,
                    BorderThickness = new Thickness(0, 0, 0, selected ? 2 : 0),
                    Cursor = Cursors.Hand,
                    Child = new TextBlock
                    {
                        Text = page.Text,
                        Foreground = selected ? ZeroWpfTheme.TextPrimary : ZeroWpfTheme.TextSecondary,
                        FontWeight = selected ? FontWeights.SemiBold : FontWeights.Normal,
                        VerticalAlignment = VerticalAlignment.Center
                    }
                };
                tab.MouseLeftButtonDown += (s, e) => SelectedPageIndex = idx;
                _tabStrip.Children.Add(tab);
            }

            var active = SelectedPage;
            if (active != null)
            {
                foreach (var group in active.Groups)
                {
                    if (!group.Visible) continue;
                    var itemPanel = new StackPanel { Orientation = Orientation.Horizontal };
                    foreach (var item in group.Items)
                    {
                        if (!item.Visible) continue;
                        var capturedItem = item;
                        var capturedGroup = group;
                        var btn = new Button
                        {
                            Content = string.IsNullOrEmpty(item.BadgeText) ? item.Text : $"{item.Text} ({item.BadgeText})",
                            Padding = new Thickness(10, 6, 10, 6),
                            Margin = new Thickness(2),
                            Background = ZeroWpfTheme.BgInput,
                            Foreground = ZeroWpfTheme.TextPrimary,
                            BorderBrush = ZeroWpfTheme.BorderSubtle,
                            BorderThickness = new Thickness(1),
                            IsEnabled = item.Enabled,
                            ToolTip = item.ToolTipText
                        };
                        btn.Click += (s, e) =>
                        {
                            capturedItem.RaiseClick();
                            ItemClick?.Invoke(this, new RibbonItemClickEventArgs(capturedItem, capturedGroup, active));
                        };
                        itemPanel.Children.Add(btn);
                    }

                    var grpStack = new StackPanel();
                    grpStack.Children.Add(itemPanel);
                    grpStack.Children.Add(new TextBlock
                    {
                        Text = group.Text,
                        FontSize = 10.5,
                        Foreground = ZeroWpfTheme.TextSecondary,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Margin = new Thickness(0, 2, 0, 0)
                    });

                    var grpBorder = new Border
                    {
                        BorderBrush = ZeroWpfTheme.BorderSubtle,
                        BorderThickness = new Thickness(0, 0, 1, 0),
                        Padding = new Thickness(6, 0, 8, 0),
                        Child = grpStack
                    };
                    _groupsStrip.Children.Add(grpBorder);
                }
            }
        }

        protected override void OnThemeChanged()
        {
            base.OnThemeChanged();
            if (_root == null || _bodyBorder == null || _backstageChrome == null) return;
            _root.Background = ZeroWpfTheme.BgInput;
            _root.BorderBrush = ZeroWpfTheme.BorderDefault;
            _bodyBorder.Background = ZeroWpfTheme.BgCard;
            _bodyBorder.BorderBrush = ZeroWpfTheme.BorderDefault;
            _userInfoBlock.Foreground = ZeroWpfTheme.TextSecondary;
            _backstageChrome.Background = ZeroWpfTheme.BgCard;
            _backstageChrome.BorderBrush = ZeroWpfTheme.BorderDefault;
            RebuildRibbonVisuals();
        }
    }
}
