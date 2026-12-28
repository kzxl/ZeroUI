using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using ZeroUI.Core.Data;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Wpf.DataGrid
{
    /// <summary>
    /// Transparent, click-through floating preview badge displayed beside the cursor
    /// while dragging a WPF <see cref="ZGrid"/> column header or restoring from Column Chooser.
    /// </summary>
    internal sealed class ColumnDragAdornerWindow : Window
    {
        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_NOACTIVATE = 0x08000000;

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hwnd, int index);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);

        private readonly Border _card;
        private readonly Border _accentBar;
        private readonly TextBlock _badgeText;
        private readonly TextBlock _titleText;
        private readonly TextBlock _detailText;

        public ColumnDragAdornerWindow()
        {
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            SizeToContent = SizeToContent.WidthAndHeight;
            ShowInTaskbar = false;
            ShowActivated = false;
            Topmost = true;
            IsHitTestVisible = false;
            ResizeMode = ResizeMode.NoResize;

            _accentBar = new Border
            {
                Width = 4,
                Background = ZeroWpfTheme.PrimaryAccent,
                CornerRadius = new CornerRadius(3, 0, 0, 3)
            };

            _badgeText = new TextBlock
            {
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0)
            };

            _titleText = new TextBlock
            {
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                Foreground = ZeroWpfTheme.TextPrimary,
                TextTrimming = TextTrimming.CharacterEllipsis,
                MaxWidth = 240
            };

            _detailText = new TextBlock
            {
                FontSize = 10.5,
                Foreground = ZeroWpfTheme.TextSecondary,
                Margin = new Thickness(0, 1, 0, 0),
                TextTrimming = TextTrimming.CharacterEllipsis,
                MaxWidth = 270
            };

            var topRow = new StackPanel { Orientation = Orientation.Horizontal };
            topRow.Children.Add(_badgeText);
            topRow.Children.Add(_titleText);

            var textStack = new StackPanel { Margin = new Thickness(8, 5, 10, 5) };
            textStack.Children.Add(topRow);
            textStack.Children.Add(_detailText);

            var layout = new StackPanel { Orientation = Orientation.Horizontal };
            layout.Children.Add(_accentBar);
            layout.Children.Add(textStack);

            _card = new Border
            {
                Background = ZeroWpfTheme.BgCard,
                BorderBrush = ZeroWpfTheme.PrimaryAccent,
                BorderThickness = new Thickness(1.5),
                CornerRadius = new CornerRadius(4),
                Opacity = 0.95,
                Child = layout
            };

            Content = _card;
            SourceInitialized += (_, _) =>
            {
                var hwnd = new WindowInteropHelper(this).Handle;
                if (hwnd != IntPtr.Zero)
                {
                    int exStyle = GetWindowLong(hwnd, GWL_EXSTYLE);
                    SetWindowLong(hwnd, GWL_EXSTYLE, exStyle | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE);
                }
            };
        }

        public void UpdateFeedback(string columnTitle, GridColumnDragAction action, string statusDetail, Point screenDipPoint)
        {
            Brush accent = action switch
            {
                GridColumnDragAction.Hide => ZeroWpfTheme.DangerAccent,
                GridColumnDragAction.None => ZeroWpfTheme.TextMuted,
                _ => ZeroWpfTheme.PrimaryAccent
            };

            _card.Background = ZeroWpfTheme.BgCard;
            _card.BorderBrush = accent;
            _accentBar.Background = accent;
            _badgeText.Foreground = accent;
            _badgeText.Text = action switch
            {
                GridColumnDragAction.Hide => "X",
                GridColumnDragAction.Restore => "+",
                GridColumnDragAction.Group => "G",
                GridColumnDragAction.Reorder => "<>",
                _ => "-"
            };

            _titleText.Foreground = ZeroWpfTheme.TextPrimary;
            _titleText.Text = string.IsNullOrWhiteSpace(columnTitle) ? "Column" : columnTitle;
            _detailText.Foreground = action == GridColumnDragAction.Hide ? ZeroWpfTheme.DangerAccent : ZeroWpfTheme.TextSecondary;
            _detailText.Text = statusDetail ?? string.Empty;
            _detailText.Visibility = string.IsNullOrEmpty(statusDetail) ? Visibility.Collapsed : Visibility.Visible;

            Left = screenDipPoint.X + 14;
            Top = screenDipPoint.Y + 14;

            if (!IsVisible)
            {
                Show();
            }
        }
    }
}
