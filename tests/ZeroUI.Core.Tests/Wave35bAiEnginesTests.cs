using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using ZeroUI.Core.AiMl;
using ZeroUI.Core.Data;

namespace ZeroUI.Core.Tests
{
    public class Wave35bAiEnginesTests
    {
        private sealed class FakeAiClient : IZeroAiClient
        {
            private readonly string _structuredJson;

            public FakeAiClient(string structuredJson) => _structuredJson = structuredJson;

            public Task<ZeroAiResponse> CompleteAsync(ZeroAiRequest request, CancellationToken cancellationToken = default)
                => Task.FromResult(new ZeroAiResponse { Content = _structuredJson });

            public Task<ZeroAiStructuredResponse> CompleteStructuredAsync(ZeroAiStructuredRequest request, CancellationToken cancellationToken = default)
                => Task.FromResult(new ZeroAiStructuredResponse { JsonPayload = _structuredJson, IsValidJson = true });

            public Task<ZeroAiResponse> StreamAsync(ZeroAiRequest request, Action<ZeroAiStreamChunk> onChunk, CancellationToken cancellationToken = default)
                => Task.FromResult(new ZeroAiResponse { Content = _structuredJson });

            public Task<float[]> GenerateEmbeddingAsync(string text, string? model = null, CancellationToken cancellationToken = default)
                => Task.FromResult(Array.Empty<float>());
        }

        [Fact]
        public async Task SmartSearchEngine_DeterministicAndAiModes_TranslateCorrectly()
        {
            var cols = new[]
            {
                new ZeroColumn("OrderId", "Order ID", 100),
                new ZeroColumn("Status", "Status", 100),
                new ZeroColumn("Total", "Total Amount", 120)
            };

            var offline = await SmartSearchEngine.TranslateAsync("Total >= 500 Status = Open sort:OrderId desc", cols);
            Assert.False(offline.IsBlocked);
            Assert.False(offline.UsedAiClient);
            Assert.Equal(">=500", offline.Translation.ColumnFilters["Total"]);
            Assert.Equal("=Open", offline.Translation.ColumnFilters["Status"]);
            Assert.Equal("OrderId", offline.Translation.SortColumn);
            Assert.True(offline.Translation.SortDescending);

            var ai = await SmartSearchEngine.TranslateAsync(
                "high value open orders",
                cols,
                new FakeAiClient("{\"filters\":{\"Total\":\">1000\",\"Status\":\"Open\"},\"sortColumn\":\"Total\",\"sortDescending\":true,\"explanation\":\"Filtered high value\"}"));

            Assert.True(ai.UsedAiClient);
            Assert.Equal(">1000", ai.Translation.ColumnFilters["Total"]);
            Assert.Equal("Open", ai.Translation.ColumnFilters["Status"]);
            Assert.Equal("Total", ai.Translation.SortColumn);
            Assert.True(ai.Translation.SortDescending);
        }

        [Fact]
        public async Task SmartSearchEngine_GuardrailBlocksOverBudgetQuery()
        {
            var cols = new[] { new ZeroColumn("Name", "Name", 100) };
            var guardrails = ZeroAiGuardrailPipeline.CreateDefault(maxTokens: 5);
            var blocked = await SmartSearchEngine.TranslateAsync(new string('a', 100), cols, guardrails: guardrails);

            Assert.True(blocked.IsBlocked);
            Assert.Equal(ZeroAiGuardrailDecision.Block, blocked.GuardrailResult?.Decision);
        }

        [Fact]
        public async Task SmartPasteEngine_DeterministicRedactionAiAndDiffConversion()
        {
            var fields = new[]
            {
                new SmartPasteFieldSchema { FieldName = "CustomerName", DisplayLabel = "Customer Name" },
                new SmartPasteFieldSchema { FieldName = "Email", DisplayLabel = "Email Address" },
                new SmartPasteFieldSchema { FieldName = "Quantity", DisplayLabel = "Qty", DataType = "number" }
            };
            var current = new Dictionary<string, string?>
            {
                ["CustomerName"] = "Old Corp",
                ["Quantity"] = "10"
            };

            var guardrails = ZeroAiGuardrailPipeline.CreateDefault(maxTokens: 1024);
            var offline = await SmartPasteEngine.ProposeAsync(
                "Customer Name: Acme Manufacturing\nEmail: buyer@acme.test\nQty = 10",
                fields,
                current,
                guardrails: guardrails);

            Assert.False(offline.IsBlocked);
            Assert.Equal(3, offline.Proposals.Count);
            Assert.Equal("[REDACTED_EMAIL]", offline.Proposals[1].ProposedValue);

            var diffs = SmartPasteEngine.ToDiffItems(offline.Proposals);
            Assert.Equal(2, diffs.Count); // Quantity unchanged (10 -> 10)
            Assert.Equal("CustomerName", diffs[0].TargetPath);
            Assert.Equal("Old Corp", diffs[0].BeforeValue);
            Assert.Equal("Acme Manufacturing", diffs[0].AfterValue);

            var ai = await SmartPasteEngine.ProposeAsync(
                "Unstructured note",
                fields,
                current,
                new FakeAiClient("{\"CustomerName\":\"Beta Labs\",\"Quantity\":\"25\"}"));

            Assert.True(ai.UsedAiClient);
            Assert.Equal(2, ai.Proposals.Count);
            Assert.Equal("25", ai.Proposals[1].ProposedValue);
        }
    }
}
