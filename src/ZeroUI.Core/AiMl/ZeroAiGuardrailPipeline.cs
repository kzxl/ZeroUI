using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace ZeroUI.Core.AiMl
{
    /// <summary>
    /// Determines whether an AI-initiated action can execute automatically or requires operator sign-off.
    /// </summary>
    public enum ZeroAiApprovalPolicy
    {
        AutoApprove,
        RequireHumanApproval,
        Deny
    }

    /// <summary>
    /// Outcome produced by a single guardrail or the aggregate guardrail pipeline.
    /// </summary>
    public enum ZeroAiGuardrailDecision
    {
        Allow,
        Redacted,
        RequireApproval,
        Block
    }

    /// <summary>
    /// Mutable evaluation context passed sequentially through <see cref="ZeroAiGuardrailPipeline"/>.
    /// </summary>
    public sealed class ZeroAiGuardrailContext
    {
        public string Content { get; set; } = string.Empty;
        public int EstimatedTokens { get; set; }
        public string? ActionName { get; set; }
        public ZeroAiApprovalPolicy ApprovalPolicy { get; set; } = ZeroAiApprovalPolicy.AutoApprove;
        public List<string> Findings { get; } = new List<string>();
    }

    /// <summary>
    /// Final verdict returned after evaluating all guardrails.
    /// </summary>
    public sealed class ZeroAiGuardrailResult
    {
        public ZeroAiGuardrailDecision Decision { get; set; } = ZeroAiGuardrailDecision.Allow;
        public string ProcessedContent { get; set; } = string.Empty;
        public int RedactionCount { get; set; }
        public List<string> Findings { get; } = new List<string>();
        public bool IsAllowed => Decision == ZeroAiGuardrailDecision.Allow || Decision == ZeroAiGuardrailDecision.Redacted;
    }

    /// <summary>
    /// Contract for a single composable safety guardrail evaluated prior to or after AI execution.
    /// </summary>
    public interface IZeroAiGuardrail
    {
        string Name { get; }
        ZeroAiGuardrailDecision Evaluate(ZeroAiGuardrailContext context, out int redactionCount);
    }

    /// <summary>
    /// Redacts common PII and credential patterns (email addresses, phone numbers, bearer tokens, API keys, passwords).
    /// </summary>
    public sealed class ZeroAiPiiRedactionGuardrail : IZeroAiGuardrail
    {
        private static readonly Regex EmailRegex = new Regex(
            @"\b[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}\b",
            RegexOptions.Compiled);

        private static readonly Regex PhoneRegex = new Regex(
            @"(?<!\w)(?:\+?\d[\d\-\s]{7,}\d)(?!\w)",
            RegexOptions.Compiled);

        private static readonly Regex SecretRegex = new Regex(
            @"(?i)\b(bearer\s+[A-Za-z0-9\-._~+/]+=*|api[_-]?key\s*[:=]\s*[^\s,;]+|password\s*[:=]\s*[^\s,;]+|sk-[A-Za-z0-9]{12,})",
            RegexOptions.Compiled);

        public string Name => "PiiRedaction";

        public ZeroAiGuardrailDecision Evaluate(ZeroAiGuardrailContext context, out int redactionCount)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            redactionCount = 0;

            string text = context.Content ?? string.Empty;
            if (text.Length == 0) return ZeroAiGuardrailDecision.Allow;

            int count = 0;
            text = SecretRegex.Replace(text, _ =>
            {
                count++;
                return "[REDACTED_SECRET]";
            });
            text = EmailRegex.Replace(text, _ =>
            {
                count++;
                return "[REDACTED_EMAIL]";
            });
            text = PhoneRegex.Replace(text, _ =>
            {
                count++;
                return "[REDACTED_PHONE]";
            });

            if (count > 0)
            {
                context.Content = text;
                context.Findings.Add($"{Name}: redacted {count} sensitive item(s).");
                redactionCount = count;
                return ZeroAiGuardrailDecision.Redacted;
            }

            return ZeroAiGuardrailDecision.Allow;
        }
    }

    /// <summary>
    /// Enforces a hard upper bound on estimated prompt/completion tokens.
    /// </summary>
    public sealed class ZeroAiTokenBudgetGuardrail : IZeroAiGuardrail
    {
        public int MaxTokens { get; }
        public string Name => "TokenBudget";

        public ZeroAiTokenBudgetGuardrail(int maxTokens)
        {
            if (maxTokens <= 0) throw new ArgumentOutOfRangeException(nameof(maxTokens), "Token budget must be positive.");
            MaxTokens = maxTokens;
        }

        public ZeroAiGuardrailDecision Evaluate(ZeroAiGuardrailContext context, out int redactionCount)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            redactionCount = 0;

            int estimate = context.EstimatedTokens > 0
                ? context.EstimatedTokens
                : EstimateTokens(context.Content);

            if (estimate > MaxTokens)
            {
                context.Findings.Add($"{Name}: estimated {estimate} tokens exceeds budget {MaxTokens}.");
                return ZeroAiGuardrailDecision.Block;
            }

            return ZeroAiGuardrailDecision.Allow;
        }

        public static int EstimateTokens(string? text)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            return Math.Max(1, (text!.Length + 3) / 4);
        }
    }

    /// <summary>
    /// Ordered guardrail evaluator supporting redaction accumulation, budget blocking, and Human-in-the-Loop approval policies.
    /// </summary>
    public sealed class ZeroAiGuardrailPipeline
    {
        private readonly List<IZeroAiGuardrail> _guardrails = new List<IZeroAiGuardrail>();

        public IReadOnlyList<IZeroAiGuardrail> Guardrails => _guardrails;

        public ZeroAiGuardrailPipeline Add(IZeroAiGuardrail guardrail)
        {
            if (guardrail == null) throw new ArgumentNullException(nameof(guardrail));
            _guardrails.Add(guardrail);
            return this;
        }

        public static ZeroAiGuardrailPipeline CreateDefault(int maxTokens = 8192)
        {
            return new ZeroAiGuardrailPipeline()
                .Add(new ZeroAiPiiRedactionGuardrail())
                .Add(new ZeroAiTokenBudgetGuardrail(maxTokens));
        }

        public ZeroAiGuardrailResult Evaluate(ZeroAiGuardrailContext context)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));

            var result = new ZeroAiGuardrailResult
            {
                ProcessedContent = context.Content ?? string.Empty
            };

            if (context.ApprovalPolicy == ZeroAiApprovalPolicy.Deny)
            {
                result.Decision = ZeroAiGuardrailDecision.Block;
                result.Findings.Add($"ApprovalPolicy: action '{context.ActionName ?? "default"}' is denied by policy.");
                return result;
            }

            bool requiresApproval = context.ApprovalPolicy == ZeroAiApprovalPolicy.RequireHumanApproval;
            bool wasRedacted = false;

            for (int i = 0; i < _guardrails.Count; i++)
            {
                var decision = _guardrails[i].Evaluate(context, out int redacted);
                result.RedactionCount += redacted;

                if (decision == ZeroAiGuardrailDecision.Block)
                {
                    result.Decision = ZeroAiGuardrailDecision.Block;
                    result.ProcessedContent = context.Content ?? string.Empty;
                    result.Findings.AddRange(context.Findings);
                    return result;
                }

                if (decision == ZeroAiGuardrailDecision.RequireApproval)
                {
                    requiresApproval = true;
                }
                else if (decision == ZeroAiGuardrailDecision.Redacted)
                {
                    wasRedacted = true;
                }
            }

            result.ProcessedContent = context.Content ?? string.Empty;
            result.Findings.AddRange(context.Findings);
            result.Decision = requiresApproval
                ? ZeroAiGuardrailDecision.RequireApproval
                : (wasRedacted ? ZeroAiGuardrailDecision.Redacted : ZeroAiGuardrailDecision.Allow);
            return result;
        }
    }
}
