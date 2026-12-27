using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using ZeroUI.Core.AiMl;
using ZeroUI.Core.Scada;
using ZeroUI.WinForms.Base;
using ZeroUI.WinForms.Rendering;
using ZeroUI.WinForms.Theme;
using ZeroUI.WinForms.Workflow;

namespace ZeroUI.WinForms.Industrial
{
    /// <summary>
    /// Compact SCADA copilot strip that groups alarm floods, displays SOP root-cause hints,
    /// and highlights suspect process nodes on an attached <see cref="ZProcessMap"/>.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - AI & Agents")]
    [Description("Groups industrial alarm floods, displays SOP hints, and highlights suspect ZProcessMap nodes")]
    public class ZScadaCopilotStrip : ControlBase
    {
        private readonly List<Rectangle> _pillBounds = new List<Rectangle>();
        private ScadaCopilotAnalysis? _analysis;
        private int _selectedClusterIndex = -1;
        private ZProcessMap? _boundProcessMap;

        public event EventHandler<ScadaAlarmCluster>? ClusterSelected;
        public event EventHandler<IReadOnlyList<string>>? NodeHighlightRequested;

        public ZScadaCopilotStrip()
        {
            Size = new Size(680, 68);
            MinimumSize = new Size(260, 56);
            TabStop = true;
            Cursor = Cursors.Default;
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public IZeroAiClient? AiClient { get; set; }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public ZeroAiGuardrailPipeline? Guardrails { get; set; }

        [Browsable(false)]
        public ScadaCopilotAnalysis? Analysis => _analysis;

        [Browsable(false)]
        public int SelectedClusterIndex => _selectedClusterIndex;

        public void BindProcessMap(ZProcessMap? processMap)
        {
            _boundProcessMap = processMap;
        }

        public void SetAnalysis(ScadaCopilotAnalysis? analysis)
        {
            _analysis = analysis;
            _selectedClusterIndex = analysis != null && analysis.Clusters.Count > 0 ? 0 : -1;
            Invalidate();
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

            Invalidate();
            return true;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || _analysis == null) return;
            for (int i = 0; i < _pillBounds.Count && i < _analysis.Clusters.Count; i++)
            {
                if (_pillBounds[i].Contains(e.Location))
                {
                    SelectCluster(i);
                    return;
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var p = ZeroTheme.Colors;

            var outer = new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1));
            using (var bg = new SolidBrush(p.SurfaceElevated))
            using (var border = new Pen(p.Border, 1f))
            {
                g.FillRectangle(bg, outer);
                g.DrawRectangle(border, outer);
            }

            _pillBounds.Clear();
            var titleFont = ZeroFontCache.Get("Segoe UI", 8.5f, FontStyle.Bold);
            var bodyFont = ZeroFontCache.Get("Segoe UI", 8.75f, FontStyle.Regular);

            int x = 10;
            int pillY = 8;
            int pillH = 22;

            if (_analysis == null || _analysis.Clusters.Count == 0)
            {
                var emptyRect = new Rectangle(10, 0, Math.Max(10, Width - 20), Height);
                TextRenderer.DrawText(g, "SCADA Copilot: No active alarm clusters.", bodyFont, emptyRect, p.TextMuted, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix);
                return;
            }

            for (int i = 0; i < _analysis.Clusters.Count; i++)
            {
                var cluster = _analysis.Clusters[i];
                string label = $"{cluster.Area} ({cluster.AlarmCount})";
                int w = Math.Max(74, TextRenderer.MeasureText(label, titleFont).Width + 16);
                if (x + w > Width - 10) break;

                var pillRect = new Rectangle(x, pillY, w, pillH);
                _pillBounds.Add(pillRect);

                bool selected = i == _selectedClusterIndex;
                Color accent = string.Equals(cluster.DominantSeverity, "Critical", StringComparison.OrdinalIgnoreCase)
                    ? p.Danger
                    : (string.Equals(cluster.DominantSeverity, "High", StringComparison.OrdinalIgnoreCase) ? p.Warning : p.Primary);

                using (var pillPath = PaintHelper.CreateRoundedRectangle(pillRect, 3))
                using (var pillBg = new SolidBrush(selected ? accent : p.Surface))
                using (var pillPen = new Pen(accent, 1f))
                {
                    g.FillPath(pillBg, pillPath);
                    g.DrawPath(pillPen, pillPath);
                }

                Color pillText = selected
                    ? (accent == p.Danger ? p.OnDanger : (accent == p.Warning ? p.OnWarning : p.OnPrimary))
                    : p.TextPrimary;
                TextRenderer.DrawText(g, label, titleFont, pillRect, pillText, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix);
                x += w + 6;
            }

            string hint = _selectedClusterIndex >= 0 && _selectedClusterIndex < _analysis.Clusters.Count
                ? $"{_analysis.ExecutiveSummary} | SOP: {_analysis.Clusters[_selectedClusterIndex].SuggestedSopHint}"
                : _analysis.ExecutiveSummary;

            var summaryRect = new Rectangle(10, 36, Math.Max(10, Width - 20), Math.Max(16, Height - 40));
            TextRenderer.DrawText(g, hint, bodyFont, summaryRect, p.TextSecondary, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }
}
