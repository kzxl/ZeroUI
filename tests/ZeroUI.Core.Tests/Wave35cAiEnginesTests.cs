using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using ZeroUI.Core.AiMl;
using ZeroUI.Core.Editors;
using ZeroUI.Core.Scada;

namespace ZeroUI.Core.Tests
{
    public class Wave35cAiEnginesTests
    {
        private sealed class FakeAiClient : IZeroAiClient
        {
            private readonly Func<ZeroAiRequest, string> _complete;
            private readonly Func<ZeroAiStructuredRequest, string>? _structured;

            public ZeroAiRequest? LastRequest { get; private set; }

            public FakeAiClient(
                Func<ZeroAiRequest, string> complete,
                Func<ZeroAiStructuredRequest, string>? structured = null)
            {
                _complete = complete;
                _structured = structured;
            }

            public Task<ZeroAiResponse> CompleteAsync(ZeroAiRequest request, CancellationToken cancellationToken = default)
            {
                LastRequest = request;
                return Task.FromResult(new ZeroAiResponse
                {
                    Content = _complete(request),
                    Model = "fake-model",
                    InputTokens = 12,
                    OutputTokens = 8
                });
            }

            public Task<ZeroAiStructuredResponse> CompleteStructuredAsync(ZeroAiStructuredRequest request, CancellationToken cancellationToken = default)
            {
                string payload = _structured != null ? _structured(request) : "{}";
                return Task.FromResult(new ZeroAiStructuredResponse
                {
                    JsonPayload = payload,
                    Model = "fake-structured",
                    IsValidJson = true
                });
            }

            public Task<ZeroAiResponse> StreamAsync(ZeroAiRequest request, Action<ZeroAiStreamChunk> onChunk, CancellationToken cancellationToken = default)
            {
                string text = _complete(request);
                onChunk(new ZeroAiStreamChunk { DeltaText = text, IsFinal = true });
                return Task.FromResult(new ZeroAiResponse { Content = text, Model = "fake-stream" });
            }

            public Task<float[]> GenerateEmbeddingAsync(string text, string? model = null, CancellationToken cancellationToken = default)
            {
                return Task.FromResult(new[] { 0.1f, 0.2f, 0.3f });
            }
        }

        [Fact]
        public async Task AiWritingEngine_DeterministicFallbacks_WorkAcrossActions()
        {
            var proofread = await AiWritingEngine.TransformAsync(
                new AiWritingRequest { Text = "  hello   world.  this is great", Action = AiWritingAction.Proofread },
                client: null);
            Assert.True(proofread.Succeeded);
            Assert.True(proofread.UsedFallback);
            Assert.Equal("Hello world. This is great.", proofread.RevisedText);

            var formal = await AiWritingEngine.TransformAsync(
                new AiWritingRequest { Text = "we can't skip this because it's urgent", Action = AiWritingAction.ToneFormal },
                client: null);
            Assert.Contains("cannot", formal.RevisedText);
            Assert.Contains("it is", formal.RevisedText);

            var ghost = await AiWritingEngine.TransformAsync(
                new AiWritingRequest { Text = "Please review the report to", Action = AiWritingAction.GhostComplete },
                client: null);
            Assert.False(string.IsNullOrWhiteSpace(ghost.GhostSuggestion));
            Assert.StartsWith("Please review the report to", ghost.RevisedText);
        }

        [Fact]
        public async Task AiWritingEngine_GuardrailsRedactPiiAndBlockBudgetOverflow()
        {
            var client = new FakeAiClient(req => req.Prompt);
            var pipeline = ZeroAiGuardrailPipeline.CreateDefault(maxTokens: 120);

            var redacted = await AiWritingEngine.TransformAsync(
                new AiWritingRequest { Text = "Contact admin@example.com for details.", Action = AiWritingAction.Proofread },
                client,
                pipeline);
            Assert.True(redacted.Succeeded);
            Assert.NotNull(client.LastRequest);
            Assert.DoesNotContain("admin@example.com", client.LastRequest!.Prompt);
            Assert.Contains("[REDACTED_EMAIL]", client.LastRequest.Prompt);

            var tightBudget = ZeroAiGuardrailPipeline.CreateDefault(maxTokens: 4);
            var blocked = await AiWritingEngine.TransformAsync(
                new AiWritingRequest { Text = new string('A', 200), Action = AiWritingAction.Summarize },
                client,
                tightBudget);
            Assert.False(blocked.Succeeded);
            Assert.NotNull(blocked.ErrorMessage);
        }

        [Fact]
        public async Task AiPromptTemplateEngine_ExtractsRendersAndExecutes()
        {
            var template = new AiPromptTemplate
            {
                Id = "qa-summary",
                Name = "QA Summary",
                UserTemplate = "Line {{line_id}} reported {{fault}} on {{line_id}} at {{shift}}."
            };

            var vars = AiPromptTemplateEngine.ExtractVariables(template.UserTemplate);
            Assert.Equal(new[] { "line_id", "fault", "shift" }, vars);

            var partial = AiPromptTemplateEngine.Render(template.UserTemplate, new Dictionary<string, string>
            {
                ["line_id"] = "L2",
                ["fault"] = "OverTemp"
            });
            Assert.False(partial.IsComplete);
            Assert.Equal(new[] { "shift" }, partial.MissingVariables);
            Assert.Contains("L2", partial.RenderedPrompt);

            var preview = await AiPromptTemplateEngine.ExecuteAsync(
                template,
                new Dictionary<string, string> { ["line_id"] = "L2", ["fault"] = "OverTemp", ["shift"] = "Night" },
                client: null);
            Assert.Equal("offline-preview", preview.Model);
            Assert.Contains("all variables resolved", preview.Content);

            var structuredTemplate = new AiPromptTemplate
            {
                Id = "json-out",
                Name = "JSON Output",
                UserTemplate = "Classify {{text}}",
                ExpectedJsonSchema = "{\"type\":\"object\"}"
            };
            var client = new FakeAiClient(_ => "plain", _ => "{\"label\":\"ok\"}");
            var exec = await AiPromptTemplateEngine.ExecuteAsync(
                structuredTemplate,
                new Dictionary<string, string> { ["text"] = "valve normal" },
                client);
            Assert.Equal("{\"label\":\"ok\"}", exec.Content);
        }

        [Fact]
        public async Task ScadaCopilotEngine_ClustersFloodsExtractsNodesAndMatchesSopHints()
        {
            var baseTime = new DateTime(2026, 12, 27, 8, 0, 0, DateTimeKind.Utc);
            var alarms = new List<ScadaAlarmRecord>
            {
                new ScadaAlarmRecord("A1", "Line1.Pump101.TempHi", "Pump temperature high", ScadaAlarmSeverity.Critical, activeTimestamp: baseTime),
                new ScadaAlarmRecord("A2", "Line1.Pump101.Vibration", "Vibration spike", ScadaAlarmSeverity.High, activeTimestamp: baseTime.AddMinutes(2)),
                new ScadaAlarmRecord("A3", "Line2.Valve204.Stuck", "Valve failed to open", ScadaAlarmSeverity.Medium, activeTimestamp: baseTime.AddMinutes(1))
            };

            var sopHints = new Dictionary<string, string>
            {
                ["Pump101"] = "Verify coolant flow and bearing temperature per SOP-P101."
            };

            var deterministic = ScadaCopilotEngine.ClusterDeterministic(alarms, sopHints, TimeSpan.FromMinutes(10));
            Assert.Equal(2, deterministic.Clusters.Count);
            Assert.Equal("Line1", deterministic.Clusters[0].Area);
            Assert.Equal("Critical", deterministic.Clusters[0].DominantSeverity);
            Assert.Equal(2, deterministic.Clusters[0].AlarmCount);
            Assert.Contains("Pump101", deterministic.Clusters[0].SuspectNodeIds);
            Assert.Contains("SOP-P101", deterministic.Clusters[0].SuggestedSopHint);
            Assert.Contains("Valve204", deterministic.HighlightNodeIds);

            var client = new FakeAiClient(_ => "Line1 cooling issue is primary root cause.");
            var enriched = await ScadaCopilotEngine.AnalyzeAsync(
                ScadaCopilotEngine.FromAlarmRecords(alarms),
                client,
                sopHints);
            Assert.False(enriched.UsedFallback);
            Assert.Equal("Line1 cooling issue is primary root cause.", enriched.ExecutiveSummary);
        }

        [Fact]
        public async Task AiCommandIntentEngine_RanksMatchesAndFlagsDestructiveCommands()
        {
            var commands = new List<CommandItem>
            {
                new CommandItem { Id = "view.theme.dark", Label = "Switch Dark Theme", Category = "View", Description = "Apply dark appearance" },
                new CommandItem { Id = "grid.export.csv", Label = "Export Grid CSV", Category = "Data", Description = "Save current grid rows to CSV" },
                new CommandItem { Id = "data.purge.all", Label = "Purge All Cache Records", Category = "Admin", Description = "Delete cached local records" }
            };

            var matches = AiCommandIntentEngine.MatchDeterministic("export csv", commands);
            Assert.NotEmpty(matches);
            Assert.Equal("grid.export.csv", matches[0].Command.Id);
            Assert.False(matches[0].RequiresConfirmation);

            var destructive = AiCommandIntentEngine.MatchDeterministic("delete cache", commands);
            Assert.NotEmpty(destructive);
            Assert.Equal("data.purge.all", destructive[0].Command.Id);
            Assert.True(destructive[0].RequiresConfirmation);

            var aiClient = new FakeAiClient(_ => "data.purge.all, view.theme.dark");
            var aiMatches = await AiCommandIntentEngine.MatchAsync("clean everything", commands, aiClient);
            Assert.Equal("data.purge.all", aiMatches[0].Command.Id);
            Assert.True(aiMatches[0].RequiresConfirmation);
        }
    }
}
