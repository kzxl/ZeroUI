using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ZeroUI.Core.Scada;

namespace ZeroUI.Core.AiMl
{
    /// <summary>
    /// Normalized alarm record consumed by <see cref="ScadaCopilotEngine"/>.
    /// </summary>
    public sealed class ScadaCopilotAlarm
    {
        public string Id { get; set; } = string.Empty;
        public string Area { get; set; } = string.Empty;
        public string TagName { get; set; } = string.Empty;
        public string? NodeId { get; set; }
        public string Severity { get; set; } = "Medium";
        public string Message { get; set; } = string.Empty;
        public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;
        public bool IsActive { get; set; } = true;
    }

    /// <summary>
    /// A flood-clustered alarm group with suspect process-map node IDs and SOP guidance.
    /// </summary>
    public sealed class ScadaAlarmCluster
    {
        public string ClusterId { get; set; } = string.Empty;
        public string Area { get; set; } = string.Empty;
        public string DominantSeverity { get; set; } = "Medium";
        public int AlarmCount { get; set; }
        public IReadOnlyList<string> TagNames { get; set; } = Array.Empty<string>();
        public IReadOnlyList<string> SuspectNodeIds { get; set; } = Array.Empty<string>();
        public string Summary { get; set; } = string.Empty;
        public string SuggestedSopHint { get; set; } = string.Empty;
    }

    /// <summary>
    /// Aggregate root-cause copilot analysis for active industrial alarms.
    /// </summary>
    public sealed class ScadaCopilotAnalysis
    {
        public IReadOnlyList<ScadaAlarmCluster> Clusters { get; set; } = Array.Empty<ScadaAlarmCluster>();
        public string ExecutiveSummary { get; set; } = string.Empty;
        public IReadOnlyList<string> HighlightNodeIds { get; set; } = Array.Empty<string>();
        public bool UsedFallback { get; set; }
    }

    /// <summary>
    /// Pure-BCL industrial alarm flood clustering, suspect node extraction, and SOP hint engine.
    /// </summary>
    public static class ScadaCopilotEngine
    {
        private static readonly TimeSpan DefaultFloodWindow = TimeSpan.FromMinutes(10);

        /// <summary>
        /// Converts ISA-18.2 <see cref="ScadaAlarmRecord"/> entries into normalized <see cref="ScadaCopilotAlarm"/> inputs.
        /// </summary>
        public static IReadOnlyList<ScadaCopilotAlarm> FromAlarmRecords(IEnumerable<ScadaAlarmRecord>? records)
        {
            if (records == null) return Array.Empty<ScadaCopilotAlarm>();

            var list = new List<ScadaCopilotAlarm>();
            foreach (var r in records)
            {
                if (r == null) continue;
                string tagPath = r.TagPath ?? string.Empty;
                list.Add(new ScadaCopilotAlarm
                {
                    Id = r.Id,
                    Area = ExtractAreaPrefix(tagPath),
                    TagName = tagPath,
                    NodeId = ExtractNodeId(tagPath),
                    Severity = r.Severity.ToString(),
                    Message = r.Description ?? string.Empty,
                    TimestampUtc = r.ActiveTimestamp,
                    IsActive = r.IsActive
                });
            }

            return list;
        }

        /// <summary>
        /// Deterministically clusters active alarms by area and flood time window, ranked by severity and count.
        /// </summary>
        public static ScadaCopilotAnalysis ClusterDeterministic(
            IEnumerable<ScadaAlarmRecord>? records,
            IReadOnlyDictionary<string, string>? sopHints = null,
            TimeSpan? floodWindow = null)
        {
            return ClusterDeterministic(FromAlarmRecords(records), sopHints, floodWindow);
        }

        /// <summary>
        /// Deterministically clusters active alarms by area and flood time window, ranked by severity and count.
        /// </summary>
        public static ScadaCopilotAnalysis ClusterDeterministic(
            IEnumerable<ScadaCopilotAlarm>? alarms,
            IReadOnlyDictionary<string, string>? sopHints = null,
            TimeSpan? floodWindow = null)
        {
            if (alarms == null)
            {
                return new ScadaCopilotAnalysis
                {
                    ExecutiveSummary = "No active alarms.",
                    UsedFallback = true
                };
            }

            var active = alarms
                .Where(a => a != null && a.IsActive)
                .OrderBy(a => a.Area ?? string.Empty, StringComparer.OrdinalIgnoreCase)
                .ThenBy(a => a.TimestampUtc)
                .ToList();

            if (active.Count == 0)
            {
                return new ScadaCopilotAnalysis
                {
                    ExecutiveSummary = "No active alarms.",
                    UsedFallback = true
                };
            }

            TimeSpan window = floodWindow.HasValue && floodWindow.Value > TimeSpan.Zero
                ? floodWindow.Value
                : DefaultFloodWindow;

            var clusters = new List<ScadaAlarmCluster>();
            var areaGroups = active.GroupBy(
                a => string.IsNullOrWhiteSpace(a.Area) ? ExtractAreaPrefix(a.TagName) : a.Area.Trim(),
                StringComparer.OrdinalIgnoreCase);

            int clusterSeq = 1;
            foreach (var areaGroup in areaGroups)
            {
                var ordered = areaGroup.OrderBy(a => a.TimestampUtc).ToList();
                var bucket = new List<ScadaCopilotAlarm>();
                DateTime windowStart = ordered[0].TimestampUtc;

                for (int i = 0; i < ordered.Count; i++)
                {
                    var item = ordered[i];
                    if (bucket.Count > 0 && item.TimestampUtc - windowStart > window)
                    {
                        clusters.Add(BuildCluster(clusterSeq++, areaGroup.Key, bucket, sopHints));
                        bucket.Clear();
                        windowStart = item.TimestampUtc;
                    }

                    bucket.Add(item);
                }

                if (bucket.Count > 0)
                {
                    clusters.Add(BuildCluster(clusterSeq++, areaGroup.Key, bucket, sopHints));
                }
            }

            clusters = clusters
                .OrderByDescending(c => SeverityRank(c.DominantSeverity))
                .ThenByDescending(c => c.AlarmCount)
                .ThenBy(c => c.Area, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var highlightNodes = new List<string>();
            var seenNodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < clusters.Count; i++)
            {
                for (int j = 0; j < clusters[i].SuspectNodeIds.Count; j++)
                {
                    string nodeId = clusters[i].SuspectNodeIds[j];
                    if (seenNodes.Add(nodeId))
                    {
                        highlightNodes.Add(nodeId);
                    }
                }
            }

            string execSummary = clusters.Count == 1
                ? $"1 alarm cluster ({active.Count} active) in {clusters[0].Area} [{clusters[0].DominantSeverity}]."
                : $"{clusters.Count} alarm clusters ({active.Count} active); top focus: {clusters[0].Area} [{clusters[0].DominantSeverity}, {clusters[0].AlarmCount} alarms].";

            return new ScadaCopilotAnalysis
            {
                Clusters = clusters,
                ExecutiveSummary = execSummary,
                HighlightNodeIds = highlightNodes,
                UsedFallback = true
            };
        }

        /// <summary>
        /// Clusters alarms deterministically and optionally enriches the executive summary using <see cref="IZeroAiClient"/>.
        /// </summary>
        public static async Task<ScadaCopilotAnalysis> AnalyzeAsync(
            IEnumerable<ScadaCopilotAlarm>? alarms,
            IZeroAiClient? client,
            IReadOnlyDictionary<string, string>? sopHints = null,
            ZeroAiGuardrailPipeline? guardrails = null,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var analysis = ClusterDeterministic(alarms, sopHints);

            if (client == null || analysis.Clusters.Count == 0)
            {
                return analysis;
            }

            var promptBuilder = new StringBuilder();
            promptBuilder.AppendLine("Summarize the probable root cause and first operator check in 2 concise sentences:");
            for (int i = 0; i < analysis.Clusters.Count && i < 6; i++)
            {
                var c = analysis.Clusters[i];
                promptBuilder.AppendLine($"- Area={c.Area}; Severity={c.DominantSeverity}; Count={c.AlarmCount}; Tags={string.Join(",", c.TagNames)}; Hint={c.SuggestedSopHint}");
            }

            string prompt = promptBuilder.ToString();
            if (guardrails != null)
            {
                var ctx = new ZeroAiGuardrailContext { Content = prompt, ActionName = "ScadaCopilot.Analyze" };
                var verdict = guardrails.Evaluate(ctx);
                if (!verdict.IsAllowed)
                {
                    return analysis;
                }

                prompt = verdict.ProcessedContent;
            }

            try
            {
                var response = await client.CompleteAsync(new ZeroAiRequest
                {
                    SystemPrompt = "You are an industrial SCADA alarm triage assistant. Be concise, factual, and safety-focused.",
                    Prompt = prompt,
                    Temperature = 0.1
                }, cancellationToken).ConfigureAwait(false);

                string content = response?.Content?.Trim() ?? string.Empty;
                if (content.Length > 0)
                {
                    analysis.ExecutiveSummary = content;
                    analysis.UsedFallback = false;
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch
            {
                // Preserve deterministic fallback analysis when provider fails.
            }

            return analysis;
        }

        private static ScadaAlarmCluster BuildCluster(
            int sequence,
            string area,
            List<ScadaCopilotAlarm> alarms,
            IReadOnlyDictionary<string, string>? sopHints)
        {
            string dominant = "Diagnostic";
            int bestRank = -1;
            var tagSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var tags = new List<string>();
            var nodeSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var nodes = new List<string>();

            for (int i = 0; i < alarms.Count; i++)
            {
                var a = alarms[i];
                int rank = SeverityRank(a.Severity);
                if (rank > bestRank)
                {
                    bestRank = rank;
                    dominant = string.IsNullOrWhiteSpace(a.Severity) ? "Medium" : a.Severity;
                }

                if (!string.IsNullOrWhiteSpace(a.TagName) && tagSet.Add(a.TagName))
                {
                    tags.Add(a.TagName);
                }

                string nodeId = !string.IsNullOrWhiteSpace(a.NodeId)
                    ? a.NodeId!.Trim()
                    : ExtractNodeId(a.TagName);
                if (!string.IsNullOrWhiteSpace(nodeId) && nodeSet.Add(nodeId))
                {
                    nodes.Add(nodeId);
                }
            }

            string hint = ResolveSopHint(area, tags, sopHints);
            string summary = $"{area}: {alarms.Count} {dominant.ToLowerInvariant()} alarm(s) across {tags.Count} tag(s).";

            return new ScadaAlarmCluster
            {
                ClusterId = $"CL-{sequence:000}",
                Area = area,
                DominantSeverity = dominant,
                AlarmCount = alarms.Count,
                TagNames = tags,
                SuspectNodeIds = nodes,
                Summary = summary,
                SuggestedSopHint = hint
            };
        }

        private static string ResolveSopHint(
            string area,
            List<string> tags,
            IReadOnlyDictionary<string, string>? sopHints)
        {
            if (sopHints != null)
            {
                foreach (var kv in sopHints)
                {
                    if (string.IsNullOrWhiteSpace(kv.Key)) continue;
                    if (area.IndexOf(kv.Key, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return kv.Value;
                    }

                    for (int i = 0; i < tags.Count; i++)
                    {
                        if (tags[i].IndexOf(kv.Key, StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            return kv.Value;
                        }
                    }
                }
            }

            return $"Inspect upstream device status and interlocks in area '{area}'.";
        }

        private static string ExtractAreaPrefix(string? tagPath)
        {
            if (string.IsNullOrWhiteSpace(tagPath)) return "General";
            int sep = tagPath!.IndexOfAny(new[] { '.', '/', ':', '-' });
            return sep > 0 ? tagPath.Substring(0, sep).Trim() : tagPath.Trim();
        }

        private static string ExtractNodeId(string? tagPath)
        {
            if (string.IsNullOrWhiteSpace(tagPath)) return string.Empty;
            string[] parts = tagPath!.Split(new[] { '.', '/' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2)
            {
                return parts[parts.Length - 2].Trim();
            }

            return parts.Length == 1 ? parts[0].Trim() : string.Empty;
        }

        private static int SeverityRank(string? severity)
        {
            if (string.IsNullOrWhiteSpace(severity)) return 1;
            switch (severity!.Trim().ToUpperInvariant())
            {
                case "CRITICAL":
                case "EMERGENCY":
                case "FATAL":
                    return 4;
                case "HIGH":
                case "ERROR":
                    return 3;
                case "MEDIUM":
                case "WARNING":
                case "WARN":
                    return 2;
                case "LOW":
                case "INFO":
                    return 1;
                default:
                    return 0;
            }
        }
    }
}
