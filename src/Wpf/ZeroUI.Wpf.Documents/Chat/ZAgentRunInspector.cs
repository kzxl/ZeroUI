using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ZeroUI.Core.AiMl;
using ZeroUI.Core.Icons;
using ZeroUI.Wpf.Base;
using ZeroUI.Wpf.Icons;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Wpf.Documents
{
    /// <summary>
    /// WPF inspector for AI agent execution traces with full parity to the WinForms <c>ZAgentRunInspector</c>.
    /// Displays step timeline, latency/token telemetry totals, and inline Human-in-the-Loop Approve/Reject actions.
    /// </summary>
    public class ZAgentRunInspector : WpfControlBase
    {
        private readonly Border _rootBorder;
        private readonly Border _headerBorder;
        private readonly TextBlock _titleText;
        private readonly TextBlock _metaText;
        private readonly Border _statusBadge;
        private readonly TextBlock _statusText;
        private readonly StackPanel _stepsPanel;
        private readonly Border _footerBorder;
        private readonly Button _approveButton;
        private readonly Button _rejectButton;

        private AgentRunTrace? _trace;
        private AgentRunStep? _selectedStep;

        public event EventHandler<AgentRunStep>? StepSelected;
        public event EventHandler<AgentRunStep>? StepApproved;
        public event EventHandler<AgentRunStep>? StepRejected;

        public ZAgentRunInspector()
        {
            MinWidth = 240;
            MinHeight = 140;

            _titleText = new TextBlock { FontSize = 13, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };
            _metaText = new TextBlock { FontSize = 11, Margin = new Thickness(0, 2, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis };
            _statusText = new TextBlock { FontSize = 10.5, FontWeight = FontWeights.SemiBold };
            _statusBadge = new Border { CornerRadius = new CornerRadius(4), Padding = new Thickness(8, 2, 8, 2), VerticalAlignment = VerticalAlignment.Center, Child = _statusText };

            var headerGrid = new Grid();
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var headerTextStack = new StackPanel();
            headerTextStack.Children.Add(_titleText);
            headerTextStack.Children.Add(_metaText);
            headerGrid.Children.Add(headerTextStack);
            Grid.SetColumn(_statusBadge, 1);
            headerGrid.Children.Add(_statusBadge);

            _headerBorder = new Border
            {
                Padding = new Thickness(12, 8, 12, 8),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Child = headerGrid
            };

            _stepsPanel = new StackPanel { Margin = new Thickness(8) };
            var scroller = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = _stepsPanel
            };

            _approveButton = new Button
            {
                Content = "Approve",
                MinWidth = 80,
                Padding = new Thickness(12, 4, 12, 4),
                Margin = new Thickness(0, 0, 8, 0),
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand
            };
            _approveButton.Click += (s, e) => ApprovePendingStep();

            _rejectButton = new Button
            {
                Content = "Reject",
                MinWidth = 80,
                Padding = new Thickness(12, 4, 12, 4),
                BorderThickness = new Thickness(1),
                Cursor = Cursors.Hand
            };
            _rejectButton.Click += (s, e) => RejectPendingStep();

            var footerDock = new DockPanel();
            var buttonsPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            buttonsPanel.Children.Add(_approveButton);
            buttonsPanel.Children.Add(_rejectButton);
            DockPanel.SetDock(buttonsPanel, Dock.Right);
            footerDock.Children.Add(buttonsPanel);

            var waitLabel = new TextBlock
            {
                Text = "Awaiting approval",
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };
            waitLabel.SetResourceReference(TextBlock.ForegroundProperty, "ZeroUI.WarningAccent");
            footerDock.Children.Add(waitLabel);

            _footerBorder = new Border
            {
                Padding = new Thickness(12, 8, 12, 8),
                BorderThickness = new Thickness(0, 1, 0, 0),
                Visibility = Visibility.Collapsed,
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

        public AgentRunTrace? Trace
        {
            get => _trace;
            set
            {
                _trace = value;
                _selectedStep = null;
                RefreshView();
            }
        }

        public AgentRunStep? SelectedStep => _selectedStep;

        public bool ApprovePendingStep(string? note = null)
        {
            var pending = _trace?.PendingApprovalStep;
            if (pending == null || !_trace!.ApproveStep(pending.Id, note)) return false;
            StepApproved?.Invoke(this, pending);
            RefreshView();
            return true;
        }

        public bool RejectPendingStep(string? note = null)
        {
            var pending = _trace?.PendingApprovalStep;
            if (pending == null || !_trace!.RejectStep(pending.Id, note)) return false;
            StepRejected?.Invoke(this, pending);
            RefreshView();
            return true;
        }

        public void RefreshView()
        {
            _stepsPanel.Children.Clear();

            if (_trace == null)
            {
                _titleText.Text = "No Active Agent Run";
                _metaText.Text = "Attach an AgentRunTrace to inspect steps.";
                _statusBadge.Visibility = Visibility.Collapsed;
                _footerBorder.Visibility = Visibility.Collapsed;
                AddEmptyMessage("No execution steps recorded yet.");
                return;
            }

            _titleText.Text = _trace.Title;
            _metaText.Text = $"{_trace.Steps.Count} steps  |  {_trace.TotalTokens:N0} tok  |  {_trace.TotalLatencyMs:N0} ms";
            _statusBadge.Visibility = Visibility.Visible;
            ApplyStatusBadge(_trace.Status);

            _footerBorder.Visibility = _trace.PendingApprovalStep != null ? Visibility.Visible : Visibility.Collapsed;

            if (_trace.Steps.Count == 0)
            {
                AddEmptyMessage("No execution steps recorded yet.");
                return;
            }

            for (int i = 0; i < _trace.Steps.Count; i++)
            {
                _stepsPanel.Children.Add(BuildStepCard(_trace.Steps[i]));
            }
        }

        protected override void OnThemeChanged()
        {
            base.OnThemeChanged();
            ApplyTheme();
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
            _metaText.Foreground = ZeroWpfTheme.TextSecondary;

            _approveButton.Background = ZeroWpfTheme.SuccessAccent;
            _approveButton.Foreground = ZeroWpfTheme.OnSuccess;
            _rejectButton.Background = ZeroWpfTheme.BgCard;
            _rejectButton.Foreground = ZeroWpfTheme.DangerAccent;
            _rejectButton.BorderBrush = ZeroWpfTheme.DangerAccent;
        }

        private void ApplyStatusBadge(AgentRunStatus status)
        {
            (Brush bg, Brush fg, string label) = status switch
            {
                AgentRunStatus.Completed => (ZeroWpfTheme.SuccessAccent, ZeroWpfTheme.OnSuccess, "Completed"),
                AgentRunStatus.WaitingApproval => (ZeroWpfTheme.WarningAccent, ZeroWpfTheme.OnWarning, "Approval"),
                AgentRunStatus.Failed => (ZeroWpfTheme.DangerAccent, ZeroWpfTheme.OnDanger, "Failed"),
                AgentRunStatus.Cancelled => (ZeroWpfTheme.BgDisabled, ZeroWpfTheme.TextMuted, "Cancelled"),
                AgentRunStatus.Running => (ZeroWpfTheme.InfoAccent, ZeroWpfTheme.OnInfo, "Running"),
                _ => (ZeroWpfTheme.BgDisabled, ZeroWpfTheme.TextMuted, "Idle")
            };

            _statusBadge.Background = bg;
            _statusText.Foreground = fg;
            _statusText.Text = label;
        }

        private void AddEmptyMessage(string message)
        {
            var panel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(8, 12, 8, 12) };
            panel.Children.Add(ZeroWpfVectorIcons.CreateIcon(IconKey.Info, 16, ZeroWpfTheme.TextMuted));
            panel.Children.Add(new TextBlock
            {
                Text = message,
                Margin = new Thickness(8, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = ZeroWpfTheme.TextMuted
            });
            _stepsPanel.Children.Add(panel);
        }

        private Border BuildStepCard(AgentRunStep step)
        {
            bool isSelected = ReferenceEquals(step, _selectedStep);
            (IconKey iconKey, Brush iconBrush) = ResolveStepVisual(step);

            var card = new Border
            {
                Margin = new Thickness(0, 0, 0, 6),
                Padding = new Thickness(10, 8, 10, 8),
                CornerRadius = new CornerRadius(4),
                BorderThickness = new Thickness(1),
                Background = isSelected ? ZeroWpfTheme.BgHover : ZeroWpfTheme.BgPrimary,
                BorderBrush = isSelected ? ZeroWpfTheme.PrimaryAccent : ZeroWpfTheme.BorderSubtle,
                Cursor = Cursors.Hand
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var icon = ZeroWpfVectorIcons.CreateIcon(iconKey, 16, iconBrush);
            icon.Margin = new Thickness(0, 2, 10, 0);
            icon.VerticalAlignment = VerticalAlignment.Top;
            grid.Children.Add(icon);

            var content = new StackPanel();
            content.Children.Add(new TextBlock
            {
                Text = step.Title,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = ZeroWpfTheme.TextPrimary,
                TextTrimming = TextTrimming.CharacterEllipsis
            });

            string subLine = !string.IsNullOrEmpty(step.ToolName)
                ? $"Tool: {step.ToolName}"
                : (step.Approved.HasValue ? (step.Approved.Value ? "Approved" : "Rejected") : step.Kind.ToString());
            content.Children.Add(new TextBlock
            {
                Text = subLine,
                FontSize = 10.5,
                Foreground = ZeroWpfTheme.TextSecondary,
                Margin = new Thickness(0, 1, 0, 0)
            });

            if (!string.IsNullOrWhiteSpace(step.Detail))
            {
                content.Children.Add(new TextBlock
                {
                    Text = step.Detail,
                    FontSize = 11,
                    Foreground = ZeroWpfTheme.TextMuted,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 4, 0, 0)
                });
            }

            Grid.SetColumn(content, 1);
            grid.Children.Add(content);

            string rightMeta = step.LatencyMs > 0 || step.TokensUsed > 0
                ? $"{step.LatencyMs:N0} ms · {step.TokensUsed:N0} tok"
                : step.Kind.ToString();
            var metaBlock = new TextBlock
            {
                Text = rightMeta,
                FontSize = 10.5,
                Foreground = ZeroWpfTheme.TextMuted,
                Margin = new Thickness(8, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Top
            };
            Grid.SetColumn(metaBlock, 2);
            grid.Children.Add(metaBlock);

            card.Child = grid;
            card.MouseLeftButtonUp += (s, e) =>
            {
                _selectedStep = step;
                StepSelected?.Invoke(this, step);
                RefreshView();
            };

            return card;
        }

        private static (IconKey icon, Brush brush) ResolveStepVisual(AgentRunStep step)
        {
            if (step.RequiresApproval && !step.Approved.HasValue) return (IconKey.Warning, ZeroWpfTheme.WarningAccent);
            if (step.Approved == false) return (IconKey.Close, ZeroWpfTheme.DangerAccent);

            return step.Kind switch
            {
                AgentRunStepKind.Completed => (IconKey.Success, ZeroWpfTheme.SuccessAccent),
                AgentRunStepKind.Failed => (IconKey.Error, ZeroWpfTheme.DangerAccent),
                AgentRunStepKind.ToolCall => (IconKey.Settings, ZeroWpfTheme.InfoAccent),
                AgentRunStepKind.ToolResult => (IconKey.Document, ZeroWpfTheme.PrimaryAccent),
                AgentRunStepKind.ApprovalWait => (IconKey.Warning, ZeroWpfTheme.WarningAccent),
                _ => (IconKey.Info, ZeroWpfTheme.TextSecondary)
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
