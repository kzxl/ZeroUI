using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ZeroUI.Core.Editors;

namespace ZeroUI.Core.AiMl
{
    /// <summary>
    /// Scored command intent match returned by <see cref="AiCommandIntentEngine"/>.
    /// </summary>
    public sealed class AiCommandIntentMatch
    {
        public CommandItem Command { get; set; } = new CommandItem();
        public double Confidence { get; set; }
        public string Reason { get; set; } = string.Empty;
        public bool RequiresConfirmation { get; set; }
    }

    /// <summary>
    /// Pure-BCL natural-language command intent matcher with safety confirmation detection for mutating commands.
    /// </summary>
    public static class AiCommandIntentEngine
    {
        private static readonly string[] DestructiveVerbs =
        {
            "delete", "remove", "reset", "clear", "purge", "stop", "shutdown", "drop", "overwrite", "terminate", "kill", "wipe"
        };

        /// <summary>
        /// Deterministically determines whether executing a command should require explicit user confirmation.
        /// </summary>
        public static bool IsPotentiallyDestructive(CommandItem? command)
        {
            if (command == null) return false;
            string combined = $"{command.Id} {command.Label} {command.Description}";
            for (int i = 0; i < DestructiveVerbs.Length; i++)
            {
                if (ContainsWholeWordIgnoreCase(combined, DestructiveVerbs[i]))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Matches a natural-language query against enabled commands using tokenized scoring.
        /// </summary>
        public static IReadOnlyList<AiCommandIntentMatch> MatchDeterministic(
            string? naturalQuery,
            IReadOnlyList<CommandItem>? commands,
            int maxResults = 8)
        {
            if (commands == null || commands.Count == 0 || maxResults <= 0)
            {
                return Array.Empty<AiCommandIntentMatch>();
            }

            string query = (naturalQuery ?? string.Empty).Trim();
            if (query.Length == 0)
            {
                var defaults = new List<AiCommandIntentMatch>();
                for (int i = 0; i < commands.Count && defaults.Count < maxResults; i++)
                {
                    var cmd = commands[i];
                    if (cmd == null || !cmd.IsEnabled) continue;
                    defaults.Add(new AiCommandIntentMatch
                    {
                        Command = cmd,
                        Confidence = 0.5,
                        Reason = "Available command",
                        RequiresConfirmation = IsPotentiallyDestructive(cmd)
                    });
                }

                return defaults;
            }

            string lowerQuery = query.ToLowerInvariant();
            string[] tokens = Tokenize(lowerQuery);
            var scored = new List<AiCommandIntentMatch>();

            for (int i = 0; i < commands.Count; i++)
            {
                var cmd = commands[i];
                if (cmd == null || !cmd.IsEnabled) continue;

                double score = ScoreCommand(cmd, lowerQuery, tokens, out string reason);
                if (score <= 0) continue;

                scored.Add(new AiCommandIntentMatch
                {
                    Command = cmd,
                    Confidence = Math.Min(1.0, Math.Round(score, 3)),
                    Reason = reason,
                    RequiresConfirmation = IsPotentiallyDestructive(cmd)
                });
            }

            return scored
                .OrderByDescending(m => m.Confidence)
                .ThenBy(m => m.Command.Label, StringComparer.OrdinalIgnoreCase)
                .Take(maxResults)
                .ToList();
        }

        /// <summary>
        /// Matches natural-language intent using optional <see cref="IZeroAiClient"/> ranking merged with deterministic safety checks.
        /// </summary>
        public static async Task<IReadOnlyList<AiCommandIntentMatch>> MatchAsync(
            string? naturalQuery,
            IReadOnlyList<CommandItem>? commands,
            IZeroAiClient? client,
            ZeroAiGuardrailPipeline? guardrails = null,
            int maxResults = 8,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var baseline = MatchDeterministic(naturalQuery, commands, maxResults).ToList();

            if (client == null || commands == null || commands.Count == 0 || string.IsNullOrWhiteSpace(naturalQuery))
            {
                return baseline;
            }

            string prompt = BuildRankingPrompt(naturalQuery!, commands);
            if (guardrails != null)
            {
                var ctx = new ZeroAiGuardrailContext { Content = prompt, ActionName = "AiCommandPalette.Match" };
                var verdict = guardrails.Evaluate(ctx);
                if (!verdict.IsAllowed)
                {
                    return baseline;
                }

                prompt = verdict.ProcessedContent;
            }

            try
            {
                var response = await client.CompleteAsync(new ZeroAiRequest
                {
                    SystemPrompt = "Return matching command IDs in priority order, separated by commas or newlines. Return only IDs.",
                    Prompt = prompt,
                    Temperature = 0.0
                }, cancellationToken).ConfigureAwait(false);

                string content = response?.Content ?? string.Empty;
                if (string.IsNullOrWhiteSpace(content))
                {
                    return baseline;
                }

                var byId = new Dictionary<string, CommandItem>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < commands.Count; i++)
                {
                    var c = commands[i];
                    if (c != null && c.IsEnabled && !string.IsNullOrWhiteSpace(c.Id))
                    {
                        byId[c.Id] = c;
                    }
                }

                var merged = new List<AiCommandIntentMatch>();
                var addedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                string[] ids = content.Split(new[] { ',', ';', '\r', '\n', ' ' }, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < ids.Length && merged.Count < maxResults; i++)
                {
                    string cleanId = ids[i].Trim().Trim('"', '\'', '`', '-');
                    if (byId.TryGetValue(cleanId, out CommandItem? cmd) && addedIds.Add(cmd.Id))
                    {
                        merged.Add(new AiCommandIntentMatch
                        {
                            Command = cmd,
                            Confidence = Math.Max(0.6, Math.Round(0.96 - (merged.Count * 0.05), 3)),
                            Reason = "AI intent match",
                            RequiresConfirmation = IsPotentiallyDestructive(cmd)
                        });
                    }
                }

                for (int i = 0; i < baseline.Count && merged.Count < maxResults; i++)
                {
                    var b = baseline[i];
                    if (string.IsNullOrWhiteSpace(b.Command.Id) || addedIds.Add(b.Command.Id))
                    {
                        merged.Add(b);
                    }
                }

                return merged;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch
            {
                return baseline;
            }
        }

        private static double ScoreCommand(CommandItem cmd, string lowerQuery, string[] tokens, out string reason)
        {
            string label = (cmd.Label ?? string.Empty).ToLowerInvariant();
            string id = (cmd.Id ?? string.Empty).ToLowerInvariant();
            string category = (cmd.Category ?? string.Empty).ToLowerInvariant();
            string desc = (cmd.Description ?? string.Empty).ToLowerInvariant();
            string shortcut = (cmd.ShortcutText ?? string.Empty).ToLowerInvariant();

            if (label == lowerQuery || id == lowerQuery)
            {
                reason = "Exact command match";
                return 1.0;
            }

            double score = 0;
            int matchedTokens = 0;

            if (label.StartsWith(lowerQuery, StringComparison.Ordinal))
            {
                score += 0.72;
                reason = "Label prefix match";
            }
            else if (label.IndexOf(lowerQuery, StringComparison.Ordinal) >= 0)
            {
                score += 0.58;
                reason = "Label match";
            }
            else if (desc.IndexOf(lowerQuery, StringComparison.Ordinal) >= 0 ||
                     category.IndexOf(lowerQuery, StringComparison.Ordinal) >= 0)
            {
                score += 0.42;
                reason = "Description/category match";
            }
            else
            {
                reason = "Keyword intent match";
            }

            for (int i = 0; i < tokens.Length; i++)
            {
                string t = tokens[i];
                bool hit = false;
                if (label.IndexOf(t, StringComparison.Ordinal) >= 0)
                {
                    score += 0.24;
                    hit = true;
                }
                else if (id.IndexOf(t, StringComparison.Ordinal) >= 0)
                {
                    score += 0.20;
                    hit = true;
                }
                else if (desc.IndexOf(t, StringComparison.Ordinal) >= 0 ||
                         category.IndexOf(t, StringComparison.Ordinal) >= 0 ||
                         shortcut.IndexOf(t, StringComparison.Ordinal) >= 0)
                {
                    score += 0.14;
                    hit = true;
                }
                else if (cmd.SearchTokens != null)
                {
                    for (int k = 0; k < cmd.SearchTokens.Length; k++)
                    {
                        string st = cmd.SearchTokens[k];
                        if (!string.IsNullOrEmpty(st) && st.IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            score += 0.20;
                            hit = true;
                            break;
                        }
                    }
                }

                if (hit) matchedTokens++;
            }

            if (tokens.Length > 0 && matchedTokens == tokens.Length)
            {
                score += 0.22;
            }

            return score;
        }

        private static string[] Tokenize(string lowerQuery)
        {
            return lowerQuery.Split(
                new[] { ' ', '\t', ',', '.', ';', ':', '/', '\\', '-', '_' },
                StringSplitOptions.RemoveEmptyEntries);
        }

        private static bool ContainsWholeWordIgnoreCase(string haystack, string word)
        {
            int idx = haystack.IndexOf(word, StringComparison.OrdinalIgnoreCase);
            while (idx >= 0)
            {
                bool leftOk = idx == 0 || !char.IsLetterOrDigit(haystack[idx - 1]);
                int end = idx + word.Length;
                bool rightOk = end >= haystack.Length || !char.IsLetterOrDigit(haystack[end]);
                if (leftOk && rightOk) return true;
                idx = haystack.IndexOf(word, idx + 1, StringComparison.OrdinalIgnoreCase);
            }

            return false;
        }

        private static string BuildRankingPrompt(string query, IReadOnlyList<CommandItem> commands)
        {
            var lines = new List<string>(Math.Min(commands.Count, 40) + 2)
            {
                $"User intent: {query}",
                "Commands:"
            };

            for (int i = 0; i < commands.Count && i < 40; i++)
            {
                var c = commands[i];
                if (c == null || !c.IsEnabled) continue;
                lines.Add($"- {c.Id}: {c.Label} ({c.Category ?? "General"}) - {c.Description ?? string.Empty}");
            }

            return string.Join("\n", lines);
        }
    }
}
