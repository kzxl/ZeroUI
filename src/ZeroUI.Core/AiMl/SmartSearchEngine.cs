using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using ZeroUI.Core.Data;

namespace ZeroUI.Core.AiMl
{
    /// <summary>
    /// Outcome produced by <see cref="SmartSearchEngine.TranslateAsync"/>.
    /// </summary>
    public sealed class SmartSearchResult
    {
        public SmartSearchTranslation Translation { get; set; } = new SmartSearchTranslation();
        public ZeroAiGuardrailResult? GuardrailResult { get; set; }
        public bool IsBlocked { get; set; }
        public bool UsedAiClient { get; set; }
    }

    /// <summary>
    /// Pure-BCL translator turning natural-language or shorthand search queries into structured
    /// <see cref="SmartSearchTranslation"/> column filters compatible with WinForms and WPF <c>ZGrid</c>.
    /// Uses an optional <see cref="IZeroAiClient"/> when supplied and falls back deterministically offline.
    /// </summary>
    public static class SmartSearchEngine
    {
        private static readonly Regex ClauseRegex = new Regex(
            @"(?<col>[A-Za-z0-9_]+)\s*(?<op>>=|<=|>|<|=|:)\s*(?:""(?<qval>[^""]*)""|(?<val>[^\s,;]+))",
            RegexOptions.Compiled);

        private static readonly Regex SortRegex = new Regex(
            @"(?i)\bsort\s*:\s*(?<col>[A-Za-z0-9_]+)(?:\s+(?<dir>asc|desc))?",
            RegexOptions.Compiled);

        private static readonly Regex JsonStringPairRegex = new Regex(
            @"""(?<k>(?:\\.|[^""\\])*)""\s*:\s*""(?<v>(?:\\.|[^""\\])*)""",
            RegexOptions.Compiled);

        private static readonly Regex JsonBoolPairRegex = new Regex(
            @"""(?<k>sortDescending)""\s*:\s*(?<v>true|false)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private static readonly Regex JsonFiltersBlockRegex = new Regex(
            @"""filters""\s*:\s*\{(?<body>[^{}]*)\}",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public static async Task<SmartSearchResult> TranslateAsync(
            string query,
            IReadOnlyList<ZeroColumn> columns,
            IZeroAiClient? client = null,
            ZeroAiGuardrailPipeline? guardrails = null,
            CancellationToken cancellationToken = default)
        {
            if (columns == null) throw new ArgumentNullException(nameof(columns));
            string rawQuery = (query ?? string.Empty).Trim();

            var result = new SmartSearchResult
            {
                Translation = new SmartSearchTranslation { OriginalQuery = rawQuery }
            };

            if (rawQuery.Length == 0)
            {
                return result;
            }

            string effectiveQuery = rawQuery;
            if (guardrails != null)
            {
                var ctx = new ZeroAiGuardrailContext { Content = rawQuery, ActionName = "SmartSearch" };
                var verdict = guardrails.Evaluate(ctx);
                result.GuardrailResult = verdict;
                if (verdict.Decision == ZeroAiGuardrailDecision.Block)
                {
                    result.IsBlocked = true;
                    return result;
                }
                effectiveQuery = verdict.ProcessedContent;
            }

            if (client != null)
            {
                var request = BuildStructuredRequest(effectiveQuery, columns);
                var response = await client.CompleteStructuredAsync(request, cancellationToken).ConfigureAwait(false);
                if (response != null && !string.IsNullOrWhiteSpace(response.JsonPayload))
                {
                    var aiTranslation = ParseStructuredResponse(rawQuery, response.JsonPayload, columns);
                    if (aiTranslation.ColumnFilters.Count > 0 || !string.IsNullOrEmpty(aiTranslation.SortColumn))
                    {
                        result.Translation = aiTranslation;
                        result.UsedAiClient = true;
                        return result;
                    }
                }
            }

            result.Translation = ParseDeterministic(effectiveQuery, columns);
            result.Translation.OriginalQuery = rawQuery;
            return result;
        }

        public static SmartSearchTranslation ParseDeterministic(string query, IReadOnlyList<ZeroColumn> columns)
        {
            var translation = new SmartSearchTranslation
            {
                OriginalQuery = (query ?? string.Empty).Trim()
            };

            if (translation.OriginalQuery.Length == 0 || columns == null || columns.Count == 0)
            {
                return translation;
            }

            string working = translation.OriginalQuery;

            var sortMatch = SortRegex.Match(working);
            if (sortMatch.Success)
            {
                var sortCol = ResolveColumn(columns, sortMatch.Groups["col"].Value);
                if (sortCol != null)
                {
                    translation.SortColumn = GetColumnKey(sortCol);
                    translation.SortDescending = string.Equals(sortMatch.Groups["dir"].Value, "desc", StringComparison.OrdinalIgnoreCase);
                }
                working = working.Remove(sortMatch.Index, sortMatch.Length).Trim();
            }

            var clauses = ClauseRegex.Matches(working);
            for (int i = 0; i < clauses.Count; i++)
            {
                var m = clauses[i];
                var colToken = m.Groups["col"].Value;
                if (string.Equals(colToken, "sort", StringComparison.OrdinalIgnoreCase)) continue;

                var col = ResolveColumn(columns, colToken);
                if (col == null) continue;

                string op = m.Groups["op"].Value;
                string val = (m.Groups["qval"].Success ? m.Groups["qval"].Value : m.Groups["val"].Value).Trim();
                bool isNumericVal = double.TryParse(val, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out _);
                string expr = (op == ":" || (op == "=" && !isNumericVal)) ? val : (op + val);
                translation.ColumnFilters[GetColumnKey(col)] = expr;
            }

            if (translation.ColumnFilters.Count == 0 && string.IsNullOrEmpty(translation.SortColumn) && working.Length > 0)
            {
                var fallbackCol = columns[0];
                translation.ColumnFilters[GetColumnKey(fallbackCol)] = working;
            }

            translation.NormalizedExpression = BuildExpressionSummary(translation);
            translation.Explanation = "Deterministic query translation";
            return translation;
        }

        private static ZeroAiStructuredRequest BuildStructuredRequest(string query, IReadOnlyList<ZeroColumn> columns)
        {
            var sb = new StringBuilder(256);
            sb.Append("Columns: ");
            for (int i = 0; i < columns.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append(GetColumnKey(columns[i]));
                if (!string.IsNullOrWhiteSpace(columns[i].HeaderText) &&
                    !string.Equals(columns[i].HeaderText, columns[i].FieldName, StringComparison.OrdinalIgnoreCase))
                {
                    sb.Append(" (").Append(columns[i].HeaderText).Append(')');
                }
            }
            sb.AppendLine();
            sb.Append("Query: ").Append(query);

            return new ZeroAiStructuredRequest
            {
                SystemPrompt = "Translate the user search query into JSON with keys: filters (object of column -> filter expression like '>100', '<=50', '=Open', or substring), sortColumn, sortDescending (boolean), explanation.",
                Prompt = sb.ToString(),
                OutputJsonSchema = "{\"type\":\"object\",\"properties\":{\"filters\":{\"type\":\"object\"},\"sortColumn\":{\"type\":\"string\"},\"sortDescending\":{\"type\":\"boolean\"},\"explanation\":{\"type\":\"string\"}}}"
            };
        }

        private static SmartSearchTranslation ParseStructuredResponse(string originalQuery, string json, IReadOnlyList<ZeroColumn> columns)
        {
            var translation = new SmartSearchTranslation { OriginalQuery = originalQuery };

            var filtersMatch = JsonFiltersBlockRegex.Match(json);
            if (filtersMatch.Success)
            {
                foreach (Match pair in JsonStringPairRegex.Matches(filtersMatch.Groups["body"].Value))
                {
                    string key = UnescapeJson(pair.Groups["k"].Value);
                    string val = UnescapeJson(pair.Groups["v"].Value);
                    var col = ResolveColumn(columns, key);
                    if (col != null && !string.IsNullOrWhiteSpace(val))
                    {
                        translation.ColumnFilters[GetColumnKey(col)] = val.Trim();
                    }
                }
            }

            foreach (Match pair in JsonStringPairRegex.Matches(json))
            {
                string key = UnescapeJson(pair.Groups["k"].Value);
                string val = UnescapeJson(pair.Groups["v"].Value);
                if (string.Equals(key, "sortColumn", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(val))
                {
                    var col = ResolveColumn(columns, val);
                    if (col != null) translation.SortColumn = GetColumnKey(col);
                }
                else if (string.Equals(key, "explanation", StringComparison.OrdinalIgnoreCase))
                {
                    translation.Explanation = val;
                }
            }

            var boolMatch = JsonBoolPairRegex.Match(json);
            if (boolMatch.Success)
            {
                translation.SortDescending = string.Equals(boolMatch.Groups["v"].Value, "true", StringComparison.OrdinalIgnoreCase);
            }

            translation.NormalizedExpression = BuildExpressionSummary(translation);
            return translation;
        }

        private static ZeroColumn? ResolveColumn(IReadOnlyList<ZeroColumn> columns, string token)
        {
            if (string.IsNullOrWhiteSpace(token)) return null;
            string t = token.Trim();

            for (int i = 0; i < columns.Count; i++)
            {
                var c = columns[i];
                if (string.Equals(c.FieldName, t, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(c.HeaderText, t, StringComparison.OrdinalIgnoreCase))
                {
                    return c;
                }
            }

            string compact = t.Replace(" ", string.Empty);
            for (int i = 0; i < columns.Count; i++)
            {
                var c = columns[i];
                if ((!string.IsNullOrEmpty(c.HeaderText) && string.Equals(c.HeaderText.Replace(" ", string.Empty), compact, StringComparison.OrdinalIgnoreCase)))
                {
                    return c;
                }
            }

            return null;
        }

        private static string GetColumnKey(ZeroColumn column)
            => !string.IsNullOrWhiteSpace(column.FieldName) ? column.FieldName : column.HeaderText;

        private static string BuildExpressionSummary(SmartSearchTranslation translation)
        {
            var sb = new StringBuilder();
            foreach (var kvp in translation.ColumnFilters)
            {
                if (sb.Length > 0) sb.Append(" AND ");
                sb.Append(kvp.Key).Append(' ').Append(kvp.Value);
            }
            if (!string.IsNullOrEmpty(translation.SortColumn))
            {
                if (sb.Length > 0) sb.Append(' ');
                sb.Append("ORDER BY ").Append(translation.SortColumn).Append(translation.SortDescending ? " DESC" : " ASC");
            }
            return sb.ToString();
        }

        private static string UnescapeJson(string s)
            => s.Replace("\\\"", "\"").Replace("\\\\", "\\").Replace("\\n", "\n").Replace("\\r", "\r").Replace("\\t", "\t");
    }
}
