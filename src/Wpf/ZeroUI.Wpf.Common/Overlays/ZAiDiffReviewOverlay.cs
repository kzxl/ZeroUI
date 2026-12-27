using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ZeroUI.Core.AiMl;
using ZeroUI.Core.Icons;
using ZeroUI.Wpf.Base;
using ZeroUI.Wpf.Icons;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Wpf.Overlays
{
    /// <summary>
    /// WPF overlay for reviewing AI-proposed before/after edits with full parity to WinForms <c>ZAiDiffReviewOverlay</c>.
    /// </summary>
    public class ZAiDiffReviewOverlay : WpfControlBase
    {
        private readonly Border _rootBorder;
        private readonly Border _headerBorder;
        private readonly TextBlock _titleText;
        private readonly TextBlock _summaryText;
        private readonly StackPanel _rowsPanel;
        private readonly Border _footerBorder;
        private readonly Button _acceptAllBtn;
        private readonly Button _rejectAllBtn;
        private readonly Button _applyBtn;
        private readonly Button _dismissBtn;

        private readonly List<AiDiffItem> _items = new List<AiDiffItem>();
        private string _title = "AI Diff Review";

        public event EventHandler<AiDiffItem>? ItemStatusChanged;
        public event EventHandler<IReadOnlyList<AiDiffItem>>? ApplyRequested;
        public event EventHandler? DismissRequested;

        public ZAiDiffReviewOverlay()
        {
            MinWidth = 320;
            MinHeight = 160;

            _titleText = new TextBlock { FontSize = 13, FontWeight = FontWeights.SemiBold, Text = _title };
            _summaryText = new TextBlock { FontSize = 11, Margin = new Thickness(0, 2, 0, 0) };

            var headerStack = new StackPanel();
            headerStack.Children.Add(_titleText);
            headerStack.Children.Add(_summaryText);

            _headerBorder = new Border
            {
                Padding = new Thickness(12, 8, 12, 8),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Child = headerStack
            };

            _rowsPanel = new StackPanel { Margin = new Thickness(8) };
            var scroller = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = _rowsPanel };

            _acceptAllBtn = CreateFooterButton("Accept All", (_, __) => AcceptAll());
            _rejectAllBtn = CreateFooterButton("Reject All", (_, __) => RejectAll());
            _applyBtn = CreateFooterButton("Apply", (_, __) => Apply());
            _dismissBtn = CreateFooterButton("Dismiss", (_, __) => Dismiss());

            var footerDock = new DockPanel();
            var left = new StackPanel { Orientation = Orientation.Horizontal };
            left.Children.Add(_acceptAllBtn);
            left.Children.Add(_rejectAllBtn);
            DockPanel.SetDock(left, Dock.Left);
            footerDock.Children.Add(left);

            var right = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            right.Children.Add(_applyBtn);
            right.Children.Add(_dismissBtn);
            footerDock.Children.Add(right);

            _footerBorder = new Border
            {
                Padding = new Thickness(10, 8, 10, 8),
                BorderThickness = new Thickness(0, 1, 0, 0),
                Child = footerDock
            };

            var rootDock = new DockPanel();
            DockPanel.SetDock(_headerBorder, Dock.Top);
            DockPanel.SetDock(_footerBorder, Dock.Bottom);
            rootDock.Children.Add(_headerBorder);
            rootDock.Children.Add(_footerBorder);
            rootDock.Children.Add(scroller);

            _rootBorder = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Child = rootDock
            };

            AddVisualChild(_rootBorder);
            AddLogicalChild(_rootBorder);

            ApplyTheme();
            RefreshView();
        }

        public string Title
        {
            get => _title;
            set { _title = value ?? string.Empty; _titleText.Text = _title; }
        }

        public IList<AiDiffItem> Items => _items;

        public void SetItems(IEnumerable<AiDiffItem>? items)
        {
            _items.Clear();
            if (items != null) _items.AddRange(items);
            RefreshView();
        }

        public void AcceptAll() => SetAllStatus(AiDiffStatus.Accepted);
        public void RejectAll() => SetAllStatus(AiDiffStatus.Rejected);

        public bool SetItemStatus(string itemId, AiDiffStatus status)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                if (string.Equals(_items[i].Id, itemId, StringComparison.Ordinal))
                {
                    _items[i].Status = status;
                    ItemStatusChanged?.Invoke(this, _items[i]);
                    RefreshView();
                    return true;
                }
            }
            return false;
        }

        public void Apply()
        {
            var accepted = new List<AiDiffItem>();
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].Status == AiDiffStatus.Accepted) accepted.Add(_items[i]);
            }
            ApplyRequested?.Invoke(this, accepted);
        }

        public void Dismiss() => DismissRequested?.Invoke(this, EventArgs.Empty);

        public void RefreshView()
        {
            _rowsPanel.Children.Clear();
            int accepted = 0, rejected = 0;
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].Status == AiDiffStatus.Accepted) accepted++;
                else if (_items[i].Status == AiDiffStatus.Rejected) rejected++;
            }
            int pending = _items.Count - accepted - rejected;
            _summaryText.Text = $"{accepted} accepted  |  {pending} pending  |  {rejected} rejected";

            if (_items.Count == 0)
            {
                var empty = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(8, 12, 8, 12) };
                empty.Children.Add(ZeroWpfVectorIcons.CreateIcon(IconKey.Info, 16, ZeroWpfTheme.TextMuted));
                empty.Children.Add(new TextBlock
                {
                    Text = "No proposed changes to review.",
                    Margin = new Thickness(8, 0, 0, 0),
                    Foreground = ZeroWpfTheme.TextMuted,
                    VerticalAlignment = VerticalAlignment.Center
                });
                _rowsPanel.Children.Add(empty);
                return;
            }

            for (int i = 0; i < _items.Count; i++)
            {
                _rowsPanel.Children.Add(BuildDiffRow(_items[i]));
            }
        }

        protected override void OnThemeChanged()
        {
            base.OnThemeChanged();
            ApplyTheme();
            RefreshView();
        }

        private void SetAllStatus(AiDiffStatus status)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                _items[i].Status = status;
                ItemStatusChanged?.Invoke(this, _items[i]);
            }
            RefreshView();
        }

        private void ApplyTheme()
        {
            _rootBorder.Background = ZeroWpfTheme.BgCard;
            _rootBorder.BorderBrush = ZeroWpfTheme.BorderDefault;
            _headerBorder.Background = ZeroWpfTheme.SurfaceElevated;
            _headerBorder.BorderBrush = ZeroWpfTheme.Divider;
            _footerBorder.Background = ZeroWpfTheme.SurfaceElevated;
            _footerBorder.BorderBrush = ZeroWpfTheme.Divider;
            _titleText.Foreground = ZeroWpfTheme.TextPrimary;
            _summaryText.Foreground = ZeroWpfTheme.TextSecondary;

            _acceptAllBtn.Background = ZeroWpfTheme.BgCard;
            _acceptAllBtn.Foreground = ZeroWpfTheme.TextPrimary;
            _acceptAllBtn.BorderBrush = ZeroWpfTheme.BorderDefault;

            _rejectAllBtn.Background = ZeroWpfTheme.BgCard;
            _rejectAllBtn.Foreground = ZeroWpfTheme.TextPrimary;
            _rejectAllBtn.BorderBrush = ZeroWpfTheme.BorderDefault;

            _applyBtn.Background = ZeroWpfTheme.PrimaryAccent;
            _applyBtn.Foreground = ZeroWpfTheme.OnPrimary;
            _applyBtn.BorderBrush = ZeroWpfTheme.PrimaryAccent;

            _dismissBtn.Background = ZeroWpfTheme.BgCard;
            _dismissBtn.Foreground = ZeroWpfTheme.TextSecondary;
            _dismissBtn.BorderBrush = ZeroWpfTheme.BorderDefault;
        }

        private Border BuildDiffRow(AiDiffItem item)
        {
            Brush borderBrush = item.Status switch
            {
                AiDiffStatus.Accepted => ZeroWpfTheme.SuccessAccent,
                AiDiffStatus.Rejected => ZeroWpfTheme.DangerAccent,
                _ => ZeroWpfTheme.BorderSubtle
            };

            var row = new Border
            {
                Margin = new Thickness(0, 0, 0, 6),
                Padding = new Thickness(10, 8, 10, 8),
                CornerRadius = new CornerRadius(4),
                BorderThickness = new Thickness(1),
                Background = ZeroWpfTheme.BgPrimary,
                BorderBrush = borderBrush
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var stack = new StackPanel();
            stack.Children.Add(new TextBlock
            {
                Text = item.TargetPath,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = ZeroWpfTheme.TextPrimary,
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            stack.Children.Add(new TextBlock
            {
                Text = $"{item.BeforeValue ?? "(empty)"}  ->  {item.AfterValue ?? "(empty)"}",
                FontSize = 11,
                Foreground = ZeroWpfTheme.TextSecondary,
                Margin = new Thickness(0, 2, 0, 0),
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            grid.Children.Add(stack);

            var btns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
            var acc = CreateMiniButton("Accept", item.Status == AiDiffStatus.Accepted, ZeroWpfTheme.SuccessAccent, ZeroWpfTheme.OnSuccess);
            acc.Click += (_, __) => SetItemStatus(item.Id, AiDiffStatus.Accepted);
            var rej = CreateMiniButton("Reject", item.Status == AiDiffStatus.Rejected, ZeroWpfTheme.DangerAccent, ZeroWpfTheme.OnDanger);
            rej.Click += (_, __) => SetItemStatus(item.Id, AiDiffStatus.Rejected);
            btns.Children.Add(acc);
            btns.Children.Add(rej);
            Grid.SetColumn(btns, 1);
            grid.Children.Add(btns);

            row.Child = grid;
            return row;
        }

        private static Button CreateFooterButton(string text, RoutedEventHandler onClick)
        {
            var btn = new Button
            {
                Content = text,
                Padding = new Thickness(10, 4, 10, 4),
                Margin = new Thickness(0, 0, 6, 0),
                BorderThickness = new Thickness(1),
                Cursor = Cursors.Hand
            };
            btn.Click += onClick;
            return btn;
        }

        private static Button CreateMiniButton(string text, bool active, Brush accent, Brush onAccent)
        {
            return new Button
            {
                Content = text,
                Padding = new Thickness(8, 2, 8, 2),
                Margin = new Thickness(4, 0, 0, 0),
                BorderThickness = new Thickness(1),
                BorderBrush = accent,
                Background = active ? accent : ZeroWpfTheme.BgCard,
                Foreground = active ? onAccent : accent,
                Cursor = Cursors.Hand
            };
        }

        protected override int VisualChildrenCount => 1;

        protected override Visual GetVisualChild(int index)
        {
            if (index != 0) throw new ArgumentOutOfRangeException(nameof(index));
            return _rootBorder;
        }

        protected override Size MeasureOverride(Size constraint)
        {
            _rootBorder.Measure(constraint);
            return _rootBorder.DesiredSize;
        }

        protected override Size ArrangeOverride(Size arrangeBounds)
        {
            _rootBorder.Arrange(new Rect(arrangeBounds));
            return arrangeBounds;
        }
    }
}
