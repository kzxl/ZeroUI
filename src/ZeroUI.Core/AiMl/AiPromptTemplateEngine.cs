using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace ZeroUI.Core.AiMl
{
    /// <summary>
    /// Reusable prompt template supporting <c>{{variable}}</c> placeholders and optional JSON output schema metadata.
    /// </summary>
    public sealed class AiPromptTemplate
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string SystemPrompt { get; set; } = string.Empty;
        public string UserTemplate { get; set; } = string.Empty;
        public string? ExpectedJsonSchema { get; set; }
    }

    /// <summary>
    /// Result of rendering a prompt template with caller-supplied variable values.
    /// </summary>
    public sealed class AiPromptRenderResult
    {
        public string RenderedPrompt { get; set; } = string.Empty;
        public IReadOnlyList<string> ResolvedVariables { get; set; } = Array.Empty<string>();
        public IReadOnlyList<string> MissingVariables { get; set; } = Array.Empty<string>();
        public bool IsComplete => MissingVariables.Count == 0;
    }

    /// <summary>
    /// Pure-BCL prompt template variable extractor, renderer, and execution helper.
    /// </summary>
    public static class AiPromptTemplateEngine
    {
        private static readonly Regex PlaceholderRegex = new Regex(
            @"\{\{\s*([A-Za-z0-9_.\-]+)\s*\}\}",
            RegexOptions.Compiled);

        /// <summary>
        /// Extracts unique <c>{{variable}}</c> placeholder names preserving first-seen order.
        /// </summary>
        public static IReadOnlyList<string> ExtractVariables(string? template)
        {
            if (string.IsNullOrEmpty(template))
            {
                return Array.Empty<string>();
            }

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var ordered = new List<string>();
            var matches = PlaceholderRegex.Matches(template!);
            for (int i = 0; i < matches.Count; i++)
            {
                string name = matches[i].Groups[1].Value;
                if (seen.Add(name))
                {
                    ordered.Add(name);
                }
            }

            return ordered;
        }

        /// <summary>
        /// Renders <c>{{variable}}</c> placeholders using the provided dictionary and reports any unresolved variables.
        /// </summary>
        public static AiPromptRenderResult Render(string? template, IReadOnlyDictionary<string, string>? values)
        {
            if (string.IsNullOrEmpty(template))
            {
                return new AiPromptRenderResult();
            }

            var resolvedSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var missingSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var resolved = new List<string>();
            var missing = new List<string>();

            string rendered = PlaceholderRegex.Replace(template!, match =>
            {
                string key = match.Groups[1].Value;
                if (TryGetIgnoreCase(values, key, out string? replacement) && replacement != null)
                {
                    if (resolvedSet.Add(key))
                    {
                        resolved.Add(key);
                    }

                    return replacement;
                }

                if (missingSet.Add(key))
                {
                    missing.Add(key);
                }

                return match.Value;
            });

            return new AiPromptRenderResult
            {
                RenderedPrompt = rendered,
                ResolvedVariables = resolved,
                MissingVariables = missing
            };
        }

        /// <summary>
        /// Renders and executes a prompt template against <see cref="IZeroAiClient"/> (or returns a deterministic preview if null).
        /// </summary>
        public static async Task<ZeroAiResponse> ExecuteAsync(
            AiPromptTemplate template,
            IReadOnlyDictionary<string, string>? values,
            IZeroAiClient? client,
            ZeroAiGuardrailPipeline? guardrails = null,
            CancellationToken cancellationToken = default)
        {
            if (template == null) throw new ArgumentNullException(nameof(template));
            cancellationToken.ThrowIfCancellationRequested();

            var renderResult = Render(template.UserTemplate, values);
            string prompt = renderResult.RenderedPrompt;

            if (guardrails != null)
            {
                var ctx = new ZeroAiGuardrailContext
                {
                    Content = prompt,
                    ActionName = $"PromptTemplate.{template.Id}"
                };
                var verdict = guardrails.Evaluate(ctx);
                if (!verdict.IsAllowed)
                {
                    throw new InvalidOperationException(
                        verdict.Findings.Count > 0 ? verdict.Findings[0] : "Prompt blocked by guardrail policy.");
                }

                prompt = verdict.ProcessedContent;
            }

            if (client == null)
            {
                string missingNote = renderResult.IsComplete
                    ? "all variables resolved"
                    : $"missing: {string.Join(", ", renderResult.MissingVariables)}";
                return new ZeroAiResponse
                {
                    Model = "offline-preview",
                    Content = $"[Preview: {template.Name} ({missingNote})]\n{prompt}",
                    InputTokens = ZeroAiTokenBudgetGuardrail.EstimateTokens(prompt),
                    OutputTokens = 0,
                    LatencyMs = 0
                };
            }

            if (!string.IsNullOrWhiteSpace(template.ExpectedJsonSchema))
            {
                var structured = await client.CompleteStructuredAsync(new ZeroAiStructuredRequest
                {
                    SystemPrompt = template.SystemPrompt,
                    Prompt = prompt,
                    OutputJsonSchema = template.ExpectedJsonSchema!
                }, cancellationToken).ConfigureAwait(false);

                return new ZeroAiResponse
                {
                    Content = structured.JsonPayload,
                    Model = structured.Model,
                    InputTokens = structured.InputTokens,
                    OutputTokens = structured.OutputTokens,
                    LatencyMs = structured.LatencyMs
                };
            }

            return await client.CompleteAsync(new ZeroAiRequest
            {
                SystemPrompt = template.SystemPrompt,
                Prompt = prompt
            }, cancellationToken).ConfigureAwait(false);
        }

        private static bool TryGetIgnoreCase(IReadOnlyDictionary<string, string>? values, string key, out string? result)
        {
            result = null;
            if (values == null) return false;

            if (values.TryGetValue(key, out string? direct))
            {
                result = direct;
                return true;
            }

            foreach (var kv in values)
            {
                if (string.Equals(kv.Key, key, StringComparison.OrdinalIgnoreCase))
                {
                    result = kv.Value;
                    return true;
                }
            }

            return false;
        }
    }
}
