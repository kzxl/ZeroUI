using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace ZeroUI.Core.AiMl
{
    /// <summary>
    /// Outcome produced by <see cref="SmartPasteEngine.ProposeAsync"/>.
    /// </summary>
    public sealed class SmartPasteResult
    {
        public List<SmartPasteProposal> Proposals { get; } = new List<SmartPasteProposal>();
        public ZeroAiGuardrailResult? GuardrailResult { get; set; }
        public bool IsBlocked { get; set; }
        public bool UsedAiClient { get; set; }
    }

    /// <summary>
    /// Pure-BCL schema-guided clipboard extractor producing <see cref="SmartPasteProposal"/> items
    /// and reviewable <see cref="AiDiffItem"/> entries. Supports optional <see cref="IZeroAiClient"/>
    /// inference with deterministic offline <c>Key: Value</c> / <c>Key = Value</c> / TSV fallback.
    /// </summary>
    public static class SmartPasteEngine
    {
        private static readonly Regex JsonPairRegex = new Regex(
            @"""(?<k>(?:\\.|[^""\\])*)""\s*:\s*""(?<v>(?:\\.|[^""\\])*)""",
            RegexOptions.Compiled);

        public static async Task<SmartPasteResult> ProposeAsync(
            string clipboardText,
            IReadOnlyList<SmartPasteFieldSchema> fields,
            IReadOnlyDictionary<string, string?>? currentValues = null,
            IZeroAiClient? client = null,
            ZeroAiGuardrailPipeline? guardrails = null,
            CancellationToken cancellationToken = default)
        {
            if (fields == null) throw new ArgumentNullException(nameof(fields));

            var result = new SmartPasteResult();
            string text = (clipboardText ?? string.Empty).Trim();
            if (text.Length == 0 || fields.Count == 0)
            {
                return result;
            }

            if (guardrails != null)
            {
                var ctx = new ZeroAiGuardrailContext { Content = text, ActionName = "SmartPaste" };
                var verdict = guardrails.Evaluate(ctx);
                result.GuardrailResult = verdict;
                if (verdict.Decision == ZeroAiGuardrailDecision.Block)
                {
                    result.IsBlocked = true;
                    return result;
                }
                text = verdict.ProcessedContent;
            }

            if (client != null)
            {
                var request = BuildStructuredRequest(text, fields);
                var response = await client.CompleteStructuredAsync(request, cancellationToken).ConfigureAwait(false);
                if (response != null && !string.IsNullOrWhiteSpace(response.JsonPayload))
                {
                    var aiProposals = ParseStructuredJson(response.JsonPayload, fields, currentValues);
                    if (aiProposals.Count > 0)
                    {
                        result.Proposals.AddRange(aiProposals);
                        result.UsedAiClient = true;
                        return result;
                    }
                }
            }

            result.Proposals.AddRange(ParseDeterministic(text, fields, currentValues));
            return result;
        }

        public static List<SmartPasteProposal> ParseDeterministic(
            string text,
            IReadOnlyList<SmartPasteFieldSchema> fields,
            IReadOnlyDictionary<string, string?>? currentValues = null)
        {
            var proposals = new List<SmartPasteProposal>();
            if (string.IsNullOrWhiteSpace(text) || fields == null || fields.Count == 0) return proposals;

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var lines = text.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.RemoveEmptyEntries);

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                int sep = FindSeparatorIndex(line);
                if (sep <= 0) continue;

                string rawKey = line.Substring(0, sep).Trim();
                string rawVal = line.Substring(sep + 1).Trim();
                if (rawKey.Length == 0 || rawVal.Length == 0) continue;

                var field = ResolveField(fields, rawKey);
                if (field == null || !seen.Add(field.FieldName)) continue;

                string? previous = null;
                currentValues?.TryGetValue(field.FieldName, out previous);

                proposals.Add(new SmartPasteProposal
                {
                    FieldName = field.FieldName,
                    ProposedValue = rawVal,
                    PreviousValue = previous,
                    Confidence = 0.85,
                    Accepted = true
                });
            }

            return proposals;
        }

        public static List<AiDiffItem> ToDiffItems(IReadOnlyList<SmartPasteProposal> proposals)
        {
            var diffs = new List<AiDiffItem>();
            if (proposals == null) return diffs;

            for (int i = 0; i < proposals.Count; i++)
            {
                var p = proposals[i];
                if (string.Equals(p.PreviousValue ?? string.Empty, p.ProposedValue ?? string.Empty, StringComparison.Ordinal))
                {
                    continue;
                }

                diffs.Add(new AiDiffItem
                {
                    Id = p.FieldName,
                    TargetPath = p.FieldName,
                    BeforeValue = p.PreviousValue,
                    AfterValue = p.ProposedValue,
                    Reason = $"Smart paste ({p.Confidence:P0} confidence)",
                    Status = AiDiffStatus.Pending
                });
            }

            return diffs;
        }

        private static ZeroAiStructuredRequest BuildStructuredRequest(string text, IReadOnlyList<SmartPasteFieldSchema> fields)
        {
            var sb = new StringBuilder(256);
            sb.Append("Fields: ");
            for (int i = 0; i < fields.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append(fields[i].FieldName);
                if (!string.IsNullOrWhiteSpace(fields[i].DisplayLabel))
                {
                    sb.Append(" (").Append(fields[i].DisplayLabel).Append(')');
                }
                sb.Append(':').Append(fields[i].DataType);
            }
            sb.AppendLine();
            sb.Append("Text:").AppendLine().Append(text);

            return new ZeroAiStructuredRequest
            {
                SystemPrompt = "Extract matching field values from the pasted text and return a flat JSON object mapping field names to string values.",
                Prompt = sb.ToString(),
                OutputJsonSchema = "{\"type\":\"object\"}"
            };
        }

        private static List<SmartPasteProposal> ParseStructuredJson(
            string json,
            IReadOnlyList<SmartPasteFieldSchema> fields,
            IReadOnlyDictionary<string, string?>? currentValues)
        {
            var proposals = new List<SmartPasteProposal>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (Match m in JsonPairRegex.Matches(json))
            {
                string key = UnescapeJson(m.Groups["k"].Value);
                string val = UnescapeJson(m.Groups["v"].Value).Trim();
                if (val.Length == 0) continue;

                var field = ResolveField(fields, key);
                if (field == null || !seen.Add(field.FieldName)) continue;

                string? previous = null;
                currentValues?.TryGetValue(field.FieldName, out previous);

                proposals.Add(new SmartPasteProposal
                {
                    FieldName = field.FieldName,
                    ProposedValue = val,
                    PreviousValue = previous,
                    Confidence = 0.92,
                    Accepted = true
                });
            }

            return proposals;
        }

        private static int FindSeparatorIndex(string line)
        {
            int tab = line.IndexOf('\t');
            int colon = line.IndexOf(':');
            int eq = line.IndexOf('=');

            int best = -1;
            if (tab > 0) best = tab;
            if (colon > 0 && (best < 0 || colon < best)) best = colon;
            if (eq > 0 && (best < 0 || eq < best)) best = eq;
            return best;
        }

        private static SmartPasteFieldSchema? ResolveField(IReadOnlyList<SmartPasteFieldSchema> fields, string token)
        {
            string normalized = token.Trim().Replace(" ", string.Empty).Replace("_", string.Empty).Replace("-", string.Empty);

            for (int i = 0; i < fields.Count; i++)
            {
                var f = fields[i];
                if (string.Equals(f.FieldName, token, StringComparison.OrdinalIgnoreCase) ||
                    (!string.IsNullOrEmpty(f.DisplayLabel) && string.Equals(f.DisplayLabel, token, StringComparison.OrdinalIgnoreCase)))
                {
                    return f;
                }
            }

            for (int i = 0; i < fields.Count; i++)
            {
                var f = fields[i];
                string fn = (f.FieldName ?? string.Empty).Replace(" ", string.Empty).Replace("_", string.Empty).Replace("-", string.Empty);
                string dl = (f.DisplayLabel ?? string.Empty).Replace(" ", string.Empty).Replace("_", string.Empty).Replace("-", string.Empty);
                if (string.Equals(fn, normalized, StringComparison.OrdinalIgnoreCase) ||
                    (dl.Length > 0 && string.Equals(dl, normalized, StringComparison.OrdinalIgnoreCase)))
                {
                    return f;
                }
            }

            return null;
        }

        private static string UnescapeJson(string s)
            => s.Replace("\\\"", "\"").Replace("\\\\", "\\").Replace("\\n", "\n").Replace("\\r", "\r").Replace("\\t", "\t");
    }
}
