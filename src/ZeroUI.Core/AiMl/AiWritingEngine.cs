using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace ZeroUI.Core.AiMl
{
    /// <summary>
    /// Supported inline AI writing transformations for text and rich-text editors.
    /// </summary>
    public enum AiWritingAction
    {
        Summarize,
        Proofread,
        ToneFormal,
        ToneConcise,
        Translate,
        Expand,
        GhostComplete
    }

    /// <summary>
    /// Input request for <see cref="AiWritingEngine.TransformAsync"/>.
    /// </summary>
    public sealed class AiWritingRequest
    {
        public string Text { get; set; } = string.Empty;
        public AiWritingAction Action { get; set; } = AiWritingAction.Proofread;
        public string? TargetLanguage { get; set; }
        public string? AdditionalInstructions { get; set; }
    }

    /// <summary>
    /// Result emitted by <see cref="AiWritingEngine.TransformAsync"/>.
    /// </summary>
    public sealed class AiWritingResult
    {
        public bool Succeeded { get; set; }
        public string OriginalText { get; set; } = string.Empty;
        public string RevisedText { get; set; } = string.Empty;
        public string? GhostSuggestion { get; set; }
        public bool UsedFallback { get; set; }
        public string? ErrorMessage { get; set; }
        public ZeroAiGuardrailResult? Guardrail { get; set; }
    }

    /// <summary>
    /// Pure-BCL inline writing assistant engine with guardrail checks and deterministic offline fallbacks.
    /// </summary>
    public static class AiWritingEngine
    {
        private static readonly Regex MultiSpaceRegex = new Regex(@"[ \t]{2,}", RegexOptions.Compiled);
        private static readonly Regex FillerPhraseRegex = new Regex(
            @"(?i)\b(actually|basically|just|really|very|literally|in order to|due to the fact that|kind of|sort of)\b\s*",
            RegexOptions.Compiled);

        private static readonly KeyValuePair<string, string>[] FormalReplacements =
        {
            new KeyValuePair<string, string>("don't", "do not"),
            new KeyValuePair<string, string>("can't", "cannot"),
            new KeyValuePair<string, string>("won't", "will not"),
            new KeyValuePair<string, string>("it's", "it is"),
            new KeyValuePair<string, string>("we're", "we are"),
            new KeyValuePair<string, string>("they're", "they are"),
            new KeyValuePair<string, string>("isn't", "is not"),
            new KeyValuePair<string, string>("aren't", "are not"),
            new KeyValuePair<string, string>("didn't", "did not"),
            new KeyValuePair<string, string>("doesn't", "does not"),
            new KeyValuePair<string, string>("i'm", "I am"),
            new KeyValuePair<string, string>("we've", "we have"),
            new KeyValuePair<string, string>("asap", "as soon as possible")
        };

        /// <summary>
        /// Transforms input text using the configured <see cref="IZeroAiClient"/> or a deterministic offline fallback.
        /// </summary>
        public static async Task<AiWritingResult> TransformAsync(
            AiWritingRequest request,
            IZeroAiClient? client,
            ZeroAiGuardrailPipeline? guardrails = null,
            CancellationToken cancellationToken = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            cancellationToken.ThrowIfCancellationRequested();

            string original = request.Text ?? string.Empty;
            string workingText = original;
            ZeroAiGuardrailResult? guardrailResult = null;

            if (guardrails != null)
            {
                var inputCtx = new ZeroAiGuardrailContext
                {
                    Content = workingText,
                    ActionName = $"AiWriting.{request.Action}"
                };
                guardrailResult = guardrails.Evaluate(inputCtx);
                if (!guardrailResult.IsAllowed)
                {
                    return new AiWritingResult
                    {
                        Succeeded = false,
                        OriginalText = original,
                        RevisedText = original,
                        UsedFallback = false,
                        ErrorMessage = guardrailResult.Findings.Count > 0
                            ? guardrailResult.Findings[0]
                            : "Blocked by guardrail policy.",
                        Guardrail = guardrailResult
                    };
                }

                workingText = guardrailResult.ProcessedContent;
            }

            if (client != null)
            {
                try
                {
                    var aiRequest = new ZeroAiRequest
                    {
                        SystemPrompt = BuildSystemPrompt(request.Action, request.TargetLanguage),
                        Prompt = BuildUserPrompt(workingText, request.AdditionalInstructions),
                        Temperature = request.Action == AiWritingAction.Proofread ? 0.1 : 0.35
                    };

                    var response = await client.CompleteAsync(aiRequest, cancellationToken).ConfigureAwait(false);
                    string outputText = response?.Content?.Trim() ?? string.Empty;

                    if (guardrails != null && outputText.Length > 0)
                    {
                        var outputCtx = new ZeroAiGuardrailContext
                        {
                            Content = outputText,
                            ActionName = $"AiWriting.{request.Action}.Output"
                        };
                        var outputGuard = guardrails.Evaluate(outputCtx);
                        if (!outputGuard.IsAllowed)
                        {
                            return new AiWritingResult
                            {
                                Succeeded = false,
                                OriginalText = original,
                                RevisedText = original,
                                UsedFallback = false,
                                ErrorMessage = outputGuard.Findings.Count > 0
                                    ? outputGuard.Findings[0]
                                    : "AI output blocked by guardrail policy.",
                                Guardrail = outputGuard
                            };
                        }

                        outputText = outputGuard.ProcessedContent;
                        guardrailResult = outputGuard;
                    }

                    if (outputText.Length > 0)
                    {
                        bool isGhost = request.Action == AiWritingAction.GhostComplete;
                        return new AiWritingResult
                        {
                            Succeeded = true,
                            OriginalText = original,
                            RevisedText = isGhost ? original + EnsureLeadingSpace(original, outputText) : outputText,
                            GhostSuggestion = isGhost ? outputText : null,
                            UsedFallback = false,
                            Guardrail = guardrailResult
                        };
                    }
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    var fallback = ApplyDeterministicFallback(workingText, request.Action, request.TargetLanguage);
                    fallback.OriginalText = original;
                    fallback.ErrorMessage = ex.Message;
                    fallback.Guardrail = guardrailResult;
                    return fallback;
                }
            }

            var deterministic = ApplyDeterministicFallback(workingText, request.Action, request.TargetLanguage);
            deterministic.OriginalText = original;
            deterministic.Guardrail = guardrailResult;
            return deterministic;
        }

        /// <summary>
        /// Executes a deterministic, allocation-light local writing transform without calling an AI provider.
        /// </summary>
        public static AiWritingResult ApplyDeterministicFallback(string text, AiWritingAction action, string? targetLanguage = null)
        {
            string input = text ?? string.Empty;
            string trimmed = input.Trim();
            if (trimmed.Length == 0)
            {
                return new AiWritingResult
                {
                    Succeeded = true,
                    OriginalText = input,
                    RevisedText = string.Empty,
                    GhostSuggestion = action == AiWritingAction.GhostComplete ? string.Empty : null,
                    UsedFallback = true
                };
            }

            string revised;
            string? ghost = null;

            switch (action)
            {
                case AiWritingAction.Summarize:
                    revised = SummarizeDeterministic(trimmed);
                    break;

                case AiWritingAction.Proofread:
                    revised = ProofreadDeterministic(trimmed);
                    break;

                case AiWritingAction.ToneConcise:
                    revised = ProofreadDeterministic(FillerPhraseRegex.Replace(trimmed, string.Empty));
                    break;

                case AiWritingAction.ToneFormal:
                    revised = ToFormalDeterministic(trimmed);
                    break;

                case AiWritingAction.Translate:
                    string lang = string.IsNullOrWhiteSpace(targetLanguage) ? "en" : targetLanguage!.Trim();
                    revised = $"[{lang}] {trimmed}";
                    break;

                case AiWritingAction.Expand:
                    revised = ExpandDeterministic(trimmed);
                    break;

                case AiWritingAction.GhostComplete:
                    ghost = SuggestGhostDeterministic(trimmed);
                    revised = trimmed + EnsureLeadingSpace(trimmed, ghost);
                    break;

                default:
                    revised = trimmed;
                    break;
            }

            return new AiWritingResult
            {
                Succeeded = true,
                OriginalText = input,
                RevisedText = revised,
                GhostSuggestion = ghost,
                UsedFallback = true
            };
        }

        private static string SummarizeDeterministic(string text)
        {
            int endIdx = text.IndexOfAny(new[] { '.', '!', '?' });
            if (endIdx >= 0 && endIdx < 160)
            {
                return text.Substring(0, endIdx + 1).Trim();
            }

            if (text.Length <= 140)
            {
                return text;
            }

            int cut = text.LastIndexOf(' ', 140);
            if (cut < 40) cut = 140;
            return text.Substring(0, cut).TrimEnd(',', ';', ' ') + "...";
        }

        private static string ProofreadDeterministic(string text)
        {
            string collapsed = MultiSpaceRegex.Replace(text.Trim(), " ");
            if (collapsed.Length == 0) return string.Empty;

            var sb = new StringBuilder(collapsed.Length + 1);
            bool capitalizeNext = true;
            for (int i = 0; i < collapsed.Length; i++)
            {
                char c = collapsed[i];
                if (capitalizeNext && char.IsLetter(c))
                {
                    sb.Append(char.ToUpperInvariant(c));
                    capitalizeNext = false;
                }
                else
                {
                    sb.Append(c);
                }

                if (c == '.' || c == '!' || c == '?')
                {
                    capitalizeNext = true;
                }
            }

            char last = sb[sb.Length - 1];
            if (char.IsLetterOrDigit(last))
            {
                sb.Append('.');
            }

            return sb.ToString();
        }

        private static string ToFormalDeterministic(string text)
        {
            string result = text;
            for (int i = 0; i < FormalReplacements.Length; i++)
            {
                var pair = FormalReplacements[i];
                result = Regex.Replace(
                    result,
                    @"\b" + Regex.Escape(pair.Key) + @"\b",
                    match => PreserveCase(match.Value, pair.Value),
                    RegexOptions.IgnoreCase);
            }

            return ProofreadDeterministic(result);
        }

        private static string ExpandDeterministic(string text)
        {
            string cleaned = ProofreadDeterministic(text);
            var sb = new StringBuilder(cleaned.Length + 96);
            sb.AppendLine(cleaned);
            sb.AppendLine("- Objective: clarify scope and expected outcome.");
            sb.Append("- Next step: confirm owner, target date, and verification criteria.");
            return sb.ToString();
        }

        private static string SuggestGhostDeterministic(string text)
        {
            if (text.EndsWith(".", StringComparison.Ordinal) ||
                text.EndsWith("!", StringComparison.Ordinal) ||
                text.EndsWith("?", StringComparison.Ordinal))
            {
                return "Please confirm the next action item.";
            }

            if (text.EndsWith("to", StringComparison.OrdinalIgnoreCase))
            {
                return "complete verification before release.";
            }

            if (text.EndsWith("for", StringComparison.OrdinalIgnoreCase))
            {
                return "review and approval.";
            }

            return "and confirm the expected outcome.";
        }

        private static string EnsureLeadingSpace(string prefix, string suffix)
        {
            if (string.IsNullOrEmpty(suffix)) return string.Empty;
            if (string.IsNullOrEmpty(prefix)) return suffix;
            if (char.IsWhiteSpace(prefix[prefix.Length - 1]) || char.IsWhiteSpace(suffix[0])) return suffix;
            return " " + suffix;
        }

        private static string PreserveCase(string original, string replacement)
        {
            if (original.Length > 0 && char.IsUpper(original[0]) && replacement.Length > 0)
            {
                return char.ToUpperInvariant(replacement[0]) + replacement.Substring(1);
            }

            return replacement;
        }

        private static string BuildSystemPrompt(AiWritingAction action, string? targetLanguage)
        {
            switch (action)
            {
                case AiWritingAction.Summarize:
                    return "Summarize the provided text concisely in plain prose. Return only the summary.";
                case AiWritingAction.Proofread:
                    return "Correct grammar, spelling, and punctuation without changing meaning. Return only the corrected text.";
                case AiWritingAction.ToneFormal:
                    return "Rewrite the text in a clear, formal professional tone. Return only the rewritten text.";
                case AiWritingAction.ToneConcise:
                    return "Rewrite the text to be direct and concise while preserving all facts. Return only the rewritten text.";
                case AiWritingAction.Translate:
                    return $"Translate the text accurately into {(string.IsNullOrWhiteSpace(targetLanguage) ? "English" : targetLanguage)}. Return only the translation.";
                case AiWritingAction.Expand:
                    return "Expand the brief note into a structured, clear paragraph with actionable bullet points.";
                case AiWritingAction.GhostComplete:
                    return "Continue the user's sentence naturally in 10 words or fewer. Return only the continuation suffix.";
                default:
                    return "Improve the provided text clearly and accurately.";
            }
        }

        private static string BuildUserPrompt(string text, string? additionalInstructions)
        {
            if (string.IsNullOrWhiteSpace(additionalInstructions))
            {
                return text;
            }

            return $"{text}\n\nAdditional instructions: {additionalInstructions!.Trim()}";
        }
    }
}
