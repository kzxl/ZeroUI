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
using ZeroUI.Core.Scada;
using ZeroUI.Wpf.Base;
using ZeroUI.Wpf.Process;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Wpf.Industrial
{
    /// <summary>
    /// Compact SCADA copilot strip that groups alarm floods, displays SOP root-cause hints,
    /// and highlights suspect process nodes on an attached <see cref="ZProcessMap"/> (WPF).
    /// </summary>
    public class ZScadaCopilotStrip : WpfControlBase
    {
        private readonly Border _root;
        private readonly StackPanel _pillsPanel;
        private readonly TextBlock _summaryText;

        private ScadaCopilotAnalysis? _analysis;
        private int _selectedClusterIndex = -1;
        private ZProcessMap? _boundProcessMap;

        public event EventHandler<ScadaAlarmCluster>? ClusterSelected;
        public event EventHandler<IReadOnlyList<string>>? NodeHighlightRequested;

        public ZScadaCopilotStrip()
        {
            MinWidth = 260;
            MinHeight = 56;

            _pillsPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
            _summaryText = new TextBlock
            {
                Text = "SCADA Copilot: No active alarm clusters.",
                FontSize = 11.5,
                TextTrimming = TextTrimming.CharacterEllipsis
            };

            var stack = new StackPanel();
            stack.Children.Add(_pillsPanel);
            stack.Children.Add(_summaryText);

            _root = new Border
            {
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(10, 7, 10, 7),
                Child = stack
            };

            AddVisualChild(_root);
            AddLogicalChild(_root);
            ApplyTheme();
        }

        public IZeroAiClient? AiClient { get; set; }
        public ZeroAiGuardrailPipeline? Guardrails { get; set; }
        public ScadaCopilotAnalysis? Analysis => _analysis;
        public int SelectedClusterIndex => _selectedClusterIndex;

        public void BindProcessMap(ZProcessMap? processMap) => _boundProcessMap = processMap;

        public void SetAnalysis(ScadaCopilotAnalysis? analysis)
        {
            _analysis = analysis;
            _selectedClusterIndex = analysis != null && analysis.Clusters.Count > 0 ? 0 : -1;
            RenderClusters();
        }

        public async Task<ScadaCopilotAnalysis> AnalyzeAlarmsAsync(
            IEnumerable<ScadaCopilotAlarm> alarms,
            IReadOnlyDictionary<string, string>? sopHints = null,
            CancellationToken cancellationToken = default)
        {
            var result = await ScadaCopilotEngine.AnalyzeAsync(alarms, AiClient, sopHints, Guardrails, cancellationToken)
                .ConfigureAwait(true);
            SetAnalysis(result);
            if (_selectedClusterIndex >= 0)
            {
                SelectCluster(_selectedClusterIndex);
            }
            return result;
        }

        public Task<ScadaCopilotAnalysis> AnalyzeAlarmsAsync(
            IEnumerable<ScadaAlarmRecord> records,
            IReadOnlyDictionary<string, string>? sopHints = null,
            CancellationToken cancellationToken = default)
        {
            return AnalyzeAlarmsAsync(ScadaCopilotEngine.FromAlarmRecords(records), sopHints, cancellationToken);
        }

        public bool SelectCluster(int index)
        {
            if (_analysis == null || index < 0 || index >= _analysis.Clusters.Count) return false;
            _selectedClusterIndex = index;
            var cluster = _analysis.Clusters[index];

            ClusterSelected?.Invoke(this, cluster);
            NodeHighlightRequested?.Invoke(this, cluster.SuspectNodeIds);

            if (_boundProcessMap != null && cluster.SuspectNodeIds.Count > 0)
            {
                var node = _boundProcessMap.Definition.Nodes
                    .FirstOrDefault(n => cluster.SuspectNodeIds.Any(id => string.Equals(id, n.Id, StringComparison.OrdinalIgnoreCase)));
                if (node != null)
                {
                    _boundProcessMap.SelectedNode = node;
                }
            }

            RenderClusters();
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
            _root.Background = ZeroWpfTheme.BgPrimary;
            _root.BorderBrush = ZeroWpfTheme.BorderDefault;
            _summaryText.Foreground = ZeroWpfTheme.TextSecondary;
            RenderClusters();
        }

        private void RenderClusters()
        {
            _pillsPanel.Children.Clear();
            if (_analysis == null || _analysis.Clusters.Count == 0)
            {
                _summaryText.Text = "SCADA Copilot: No active alarm clusters.";
                return;
            }

            for (int i = 0; i < _analysis.Clusters.Count; i++)
            {
                int idx = i;
                var c = _analysis.Clusters[i];
                bool selected = i == _selectedClusterIndex;
                Brush accent = string.Equals(c.DominantSeverity, "Critical", StringComparison.OrdinalIgnoreCase)
                    ? ZeroWpfTheme.DangerAccent
                    : (string.Equals(c.DominantSeverity, "High", StringComparison.OrdinalIgnoreCase) ? ZeroWpfTheme.WarningAccent : ZeroWpfTheme.PrimaryAccent);
                Brush onAccent = string.Equals(c.DominantSeverity, "Critical", StringComparison.OrdinalIgnoreCase)
                    ? ZeroWpfTheme.OnDanger
                    : ZeroWpfTheme.OnPrimary;

                var pill = new Border
                {
                    CornerRadius = new CornerRadius(3),
                    BorderThickness = new Thickness(1),
                    BorderBrush = accent,
                    Background = selected ? accent : ZeroWpfTheme.BgCard,
                    Padding = new Thickness(8, 2, 8, 2),
                    Margin = new Thickness(0, 0, 6, 0),
                    Cursor = Cursors.Hand,
                    Child = new TextBlock
                    {
                        Text = $"{c.Area} ({c.AlarmCount})",
                        FontSize = 11,
                        FontWeight = FontWeights.SemiBold,
                        Foreground = selected ? onAccent : ZeroWpfTheme.TextPrimary
                    }
                };
                pill.MouseLeftButtonUp += (s, e) => SelectCluster(idx);
                _pillsPanel.Children.Add(pill);
            }

            _summaryText.Text = _selectedClusterIndex >= 0 && _selectedClusterIndex < _analysis.Clusters.Count
                ? $"{_analysis.ExecutiveSummary} | SOP: {_analysis.Clusters[_selectedClusterIndex].SuggestedSopHint}"
                : _analysis.ExecutiveSummary;
        }

        protected override int VisualChildrenCount => 1;
        protected override Visual GetVisualChild(int index) => index == 0 ? _root : throw new ArgumentOutOfRangeException(nameof(index));
        protected override Size MeasureOverride(Size constraint) { _root.Measure(constraint); return _root.DesiredSize; }
        protected override Size ArrangeOverride(Size arrangeBounds) { _root.Arrange(new Rect(arrangeBounds)); return arrangeBounds; }
    }
}
