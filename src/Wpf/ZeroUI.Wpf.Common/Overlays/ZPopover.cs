using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Wpf.Overlays
{
    public enum PopoverPlacement
    {
        Bottom,
        Top,
        Left,
        Right
    }

    /// <summary>
    /// Anchored floating popover overlay with header title, directional placement,
    /// click-outside dismissal, and dynamic theme synchronization.
    /// </summary>
    public class ZPopover : Control
    {
        private readonly Popup _popup;
        private readonly Border _chrome;
        private readonly TextBlock _titleBlock;
        private readonly ContentPresenter _contentHost;
        private string _title = string.Empty;
        private object? _popoverContent;
        private PopoverPlacement _placement = PopoverPlacement.Bottom;
        private bool _closeOnClickOutside = true;
        private bool _showArrow = true;

        public event EventHandler? Opened;
        public event EventHandler? Closed;

        public ZPopover()
        {
            _titleBlock = new TextBlock
            {
                FontWeight = FontWeights.SemiBold,
                FontSize = 13,
                Margin = new Thickness(0, 0, 0, 6),
                Visibility = Visibility.Collapsed
            };
            _contentHost = new ContentPresenter();

            var panel = new StackPanel { Margin = new Thickness(12) };
            panel.Children.Add(_titleBlock);
            panel.Children.Add(_contentHost);

            _chrome = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                MinWidth = 200,
                Child = panel
            };

            _popup = new Popup
            {
                AllowsTransparency = true,
                StaysOpen = false,
                PopupAnimation = PopupAnimation.Fade,
                Child = _chrome
            };
            _popup.Opened += (s, e) => Opened?.Invoke(this, EventArgs.Empty);
            _popup.Closed += (s, e) => Closed?.Invoke(this, EventArgs.Empty);

            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
            OnThemeChanged();
        }

        public string Title
        {
            get => _title;
            set
            {
                _title = value ?? string.Empty;
                _titleBlock.Text = _title;
                _titleBlock.Visibility = string.IsNullOrEmpty(_title) ? Visibility.Collapsed : Visibility.Visible;
            }
        }

        public object? PopoverContent
        {
            get => _popoverContent;
            set
            {
                _popoverContent = value;
                _contentHost.Content = value;
            }
        }

        public PopoverPlacement Placement
        {
            get => _placement;
            set => _placement = value;
        }

        public bool ShowArrow
        {
            get => _showArrow;
            set => _showArrow = value;
        }

        public bool CloseOnClickOutside
        {
            get => _closeOnClickOutside;
            set
            {
                _closeOnClickOutside = value;
                _popup.StaysOpen = !value;
            }
        }

        public bool IsOpen => _popup.IsOpen;

        /// <summary>
        /// Non-breaking static helper displaying content anchored to a FrameworkElement or using a PopoverPlacement.
        /// </summary>
        public static void Show(object content, object placement)
        {
            if (content == null) return;
            var pop = new ZPopover { PopoverContent = content };
            if (placement is UIElement anchor)
            {
                pop.ShowFor(anchor);
            }
            else if (placement is PopoverPlacement pp)
            {
                pop.Placement = pp;
            }
        }

        public void ShowFor(UIElement anchor)
        {
            if (anchor == null) return;
            _popup.PlacementTarget = anchor;
            _popup.Placement = _placement switch
            {
                PopoverPlacement.Top => PlacementMode.Top,
                PopoverPlacement.Left => PlacementMode.Left,
                PopoverPlacement.Right => PlacementMode.Right,
                _ => PlacementMode.Bottom
            };
            OnThemeChanged();
            _popup.IsOpen = true;
        }

        public void HidePopover()
        {
            if (_popup.IsOpen) _popup.IsOpen = false;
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
            _chrome.Background = ZeroWpfTheme.BgCard;
            _chrome.BorderBrush = ZeroWpfTheme.BorderDefault;
            _titleBlock.Foreground = ZeroWpfTheme.TextPrimary;
        }
    }
}
