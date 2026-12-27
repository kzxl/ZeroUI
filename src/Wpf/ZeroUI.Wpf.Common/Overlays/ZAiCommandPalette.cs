using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ZeroUI.Core.AiMl;
using ZeroUI.Core.Editors;
using ZeroUI.Wpf.Base;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Wpf.Overlays
{
    /// <summary>
    /// Hostable intent-aware command palette backed by <see cref="AiCommandIntentEngine"/>
    /// with explicit confirmation gating for potentially destructive commands (WPF).
    /// </summary>
    public class ZAiCommandPalette : WpfControlBase
    {
        private readonly Border _root;
        private readonly TextBox _queryBox;
        private readonly ListBox _resultsList;
        private readonly Border _confirmBar;
        private readonly TextBlock _confirmText;
        private readonly Button _confirmBtn;
        private readonly Button _cancelBtn;

        private readonly List<CommandItem> _commands = new List<CommandItem>();
        private List<AiCommandIntentMatch> _matches = new List<AiCommandIntentMatch>();
        private AiCommandIntentMatch? _pendingConfirmation;

        public event EventHandler<CommandItem>? CommandExecuted;
        public event EventHandler<AiCommandIntentMatch>? ConfirmationRequired;

        public ZAiCommandPalette()
        {
            MinWidth = 280;
            MinHeight = 180;

            _queryBox = new TextBox { Padding = new Thickness(8, 6, 8, 6), FontSize = 13, BorderThickness = new Thickness(0, 0, 0, 1) };
            _queryBox.TextChanged += (s, e) => RefreshDeterministic();
            _queryBox.PreviewKeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter)
                {
                    ExecuteSelected(confirmed: false);
                    e.Handled = true;
                }
            };

            _resultsList = new ListBox { BorderThickness = new Thickness(0) };
            _resultsList.MouseDoubleClick += (s, e) => ExecuteSelected(confirmed: false);

            _confirmText = new TextBlock { VerticalAlignment = VerticalAlignment.Center, FontSize = 11.5, FontWeight = FontWeights.SemiBold };
            _confirmBtn = new Button { Content = "Confirm", Padding = new Thickness(10, 3, 10, 3), Margin = new Thickness(6, 0, 0, 0), BorderThickness = new Thickness(0), Cursor = Cursors.Hand };
            _cancelBtn = new Button { Content = "Cancel", Padding = new Thickness(10, 3, 10, 3), Margin = new Thickness(6, 0, 0, 0), BorderThickness = new Thickness(1), Cursor = Cursors.Hand };

            _confirmBtn.Click += (s, e) =>
            {
                var pending = _pendingConfirmation;
                _pendingConfirmation = null;
                _confirmBar.Visibility = Visibility.Collapsed;
                if (pending != null) RunCommand(pending.Command);
            };
            _cancelBtn.Click += (s, e) =>
            {
                _pendingConfirmation = null;
                _confirmBar.Visibility = Visibility.Collapsed;
            };

            var confirmDock = new DockPanel();
            var btnStack = new StackPanel { Orientation = Orientation.Horizontal };
            btnStack.Children.Add(_confirmBtn);
            btnStack.Children.Add(_cancelBtn);
            DockPanel.SetDock(btnStack, Dock.Right);
            confirmDock.Children.Add(btnStack);
            confirmDock.Children.Add(_confirmText);

            _confirmBar = new Border
            {
                Padding = new Thickness(8, 6, 8, 6),
                BorderThickness = new Thickness(0, 1, 0, 0),
                Visibility = Visibility.Collapsed,
                Child = confirmDock
            };

            var dock = new DockPanel();
            DockPanel.SetDock(_queryBox, Dock.Top);
            DockPanel.SetDock(_confirmBar, Dock.Bottom);
            dock.Children.Add(_queryBox);
            dock.Children.Add(_confirmBar);
            dock.Children.Add(_resultsList);

            _root = new Border { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Child = dock };
            AddVisualChild(_root);
            AddLogicalChild(_root);

            ApplyTheme();
        }

        public IZeroAiClient? AiClient { get; set; }
        public ZeroAiGuardrailPipeline? Guardrails { get; set; }
        public IReadOnlyList<AiCommandIntentMatch> Matches => _matches;
        public bool IsAwaitingConfirmation => _pendingConfirmation != null;

        public string QueryText
        {
            get => _queryBox.Text;
            set => _queryBox.Text = value ?? string.Empty;
        }

        public void SetCommands(IEnumerable<CommandItem>? commands)
        {
            _commands.Clear();
            if (commands != null) _commands.AddRange(commands);
            RefreshDeterministic();
        }

        public async Task<IReadOnlyList<AiCommandIntentMatch>> QueryAsync(string query, CancellationToken cancellationToken = default)
        {
            _queryBox.Text = query ?? string.Empty;
            _pendingConfirmation = null;
            _confirmBar.Visibility = Visibility.Collapsed;
            _matches = (await AiCommandIntentEngine.MatchAsync(query, _commands, AiClient, Guardrails, 12, cancellationToken)
                .ConfigureAwait(true)).ToList();
            BindMatches();
            return _matches;
        }

        public bool ExecuteSelected(bool confirmed = false)
        {
            int idx = _resultsList.SelectedIndex;
            if (idx < 0 || idx >= _matches.Count)
            {
                if (_matches.Count == 0) return false;
                idx = 0;
            }

            var match = _matches[idx];
            if (match.RequiresConfirmation && !confirmed)
            {
                _pendingConfirmation = match;
                _confirmText.Text = $"Confirm '{match.Command.Label}'?";
                _confirmBar.Visibility = Visibility.Visible;
                ConfirmationRequired?.Invoke(this, match);
                return false;
            }

            _pendingConfirmation = null;
            _confirmBar.Visibility = Visibility.Collapsed;
            RunCommand(match.Command);
            return true;
        }

        protected override void OnThemeChanged()
        {
            base.OnThemeChanged();
            ApplyTheme();
        }

        private void ApplyTheme()
        {
            if (_root == null) return;
            _root.Background = ZeroWpfTheme.BgCard;
            _root.BorderBrush = ZeroWpfTheme.BorderDefault;
            _queryBox.Background = ZeroWpfTheme.BgPrimary;
            _queryBox.Foreground = ZeroWpfTheme.TextPrimary;
            _queryBox.BorderBrush = ZeroWpfTheme.BorderDefault;
            _resultsList.Background = ZeroWpfTheme.BgCard;
            _resultsList.Foreground = ZeroWpfTheme.TextPrimary;
            _confirmBar.Background = ZeroWpfTheme.BgPrimary;
            _confirmBar.BorderBrush = ZeroWpfTheme.WarningAccent;
            _confirmText.Foreground = ZeroWpfTheme.TextPrimary;
            _confirmBtn.Background = ZeroWpfTheme.DangerAccent;
            _confirmBtn.Foreground = ZeroWpfTheme.OnDanger;
            _cancelBtn.Background = ZeroWpfTheme.BgCard;
            _cancelBtn.BorderBrush = ZeroWpfTheme.BorderDefault;
            _cancelBtn.Foreground = ZeroWpfTheme.TextPrimary;
        }

        private void RefreshDeterministic()
        {
            _matches = AiCommandIntentEngine.MatchDeterministic(_queryBox.Text, _commands, 12).ToList();
            BindMatches();
        }

        private void BindMatches()
        {
            _resultsList.Items.Clear();
            for (int i = 0; i < _matches.Count; i++)
            {
                var m = _matches[i];
                var row = new DockPanel { Margin = new Thickness(4, 3, 4, 3) };
                var badge = new TextBlock
                {
                    Text = m.RequiresConfirmation ? $"Confirm {(int)(m.Confidence * 100)}%" : $"{(int)(m.Confidence * 100)}%",
                    FontSize = 10.5,
                    Foreground = m.RequiresConfirmation ? ZeroWpfTheme.WarningAccent : ZeroWpfTheme.TextMuted
                };
                DockPanel.SetDock(badge, Dock.Right);
                row.Children.Add(badge);
                row.Children.Add(new TextBlock { Text = m.Command.Label, FontSize = 12, Foreground = ZeroWpfTheme.TextPrimary });
                _resultsList.Items.Add(row);
            }

            if (_resultsList.Items.Count > 0) _resultsList.SelectedIndex = 0;
        }

        private void RunCommand(CommandItem cmd)
        {
            cmd.Execute?.Invoke();
            CommandExecuted?.Invoke(this, cmd);
        }

        protected override int VisualChildrenCount => 1;
        protected override Visual GetVisualChild(int index) => index == 0 ? _root : throw new ArgumentOutOfRangeException(nameof(index));
        protected override Size MeasureOverride(Size constraint) { _root.Measure(constraint); return _root.DesiredSize; }
        protected override Size ArrangeOverride(Size arrangeBounds) { _root.Arrange(new Rect(arrangeBounds)); return arrangeBounds; }
    }
}
