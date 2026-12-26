using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ZeroUI.Core.AiMl
{
    /// <summary>
    /// Describes a tool/function that an AI model may request to invoke.
    /// </summary>
    public sealed class ZeroAiToolDefinition
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string JsonSchema { get; set; } = "{}";
        public bool RequiresHumanApproval { get; set; }
    }

    /// <summary>
    /// Represents a single tool call emitted by an AI model response.
    /// </summary>
    public sealed class ZeroAiToolCall
    {
        public string CallId { get; set; } = Guid.NewGuid().ToString("N");
        public string ToolName { get; set; } = string.Empty;
        public string ArgumentsJson { get; set; } = "{}";
    }

    /// <summary>
    /// Request envelope for text completion or streaming AI inference.
    /// </summary>
    public sealed class ZeroAiRequest
    {
        public string Prompt { get; set; } = string.Empty;
        public string? SystemPrompt { get; set; }
        public string? Model { get; set; }
        public double Temperature { get; set; } = 0.2;
        public int MaxTokens { get; set; } = 1024;
        public List<ZeroAiToolDefinition> Tools { get; set; } = new List<ZeroAiToolDefinition>();
        public Dictionary<string, string> Metadata { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Response payload returned by <see cref="IZeroAiClient"/> text and streaming operations.
    /// </summary>
    public sealed class ZeroAiResponse
    {
        public string Content { get; set; } = string.Empty;
        public string? Model { get; set; }
        public int InputTokens { get; set; }
        public int OutputTokens { get; set; }
        public double LatencyMs { get; set; }
        public List<ZeroAiToolCall> ToolCalls { get; set; } = new List<ZeroAiToolCall>();
        public int TotalTokens => InputTokens + OutputTokens;
    }

    /// <summary>
    /// Request envelope requiring JSON output conforming to <see cref="OutputJsonSchema"/>.
    /// </summary>
    public sealed class ZeroAiStructuredRequest
    {
        public string Prompt { get; set; } = string.Empty;
        public string? SystemPrompt { get; set; }
        public string OutputJsonSchema { get; set; } = "{}";
        public string? Model { get; set; }
        public int MaxTokens { get; set; } = 1024;
    }

    /// <summary>
    /// Structured JSON response returned by <see cref="IZeroAiClient.CompleteStructuredAsync"/>.
    /// </summary>
    public sealed class ZeroAiStructuredResponse
    {
        public string JsonPayload { get; set; } = "{}";
        public string? Model { get; set; }
        public int InputTokens { get; set; }
        public int OutputTokens { get; set; }
        public double LatencyMs { get; set; }
        public bool IsValidJson { get; set; }
    }

    /// <summary>
    /// Incremental token chunk emitted via callback during <see cref="IZeroAiClient.StreamAsync"/>.
    /// Uses a callback instead of <c>IAsyncEnumerable</c> to remain 100% pure-BCL on <c>netstandard2.0</c> and <c>net462</c>.
    /// </summary>
    public sealed class ZeroAiStreamChunk
    {
        public string DeltaText { get; set; } = string.Empty;
        public bool IsFinal { get; set; }
        public string? ReasoningDelta { get; set; }
    }

    /// <summary>
    /// Pure-BCL provider-agnostic AI inference contract consumed by ZeroUI AI controls and behaviors.
    /// Concrete SDK adapters belong in optional adapter assemblies outside <c>ZeroUI.Core</c>.
    /// </summary>
    public interface IZeroAiClient
    {
        Task<ZeroAiResponse> CompleteAsync(ZeroAiRequest request, CancellationToken cancellationToken = default);

        Task<ZeroAiStructuredResponse> CompleteStructuredAsync(ZeroAiStructuredRequest request, CancellationToken cancellationToken = default);

        Task<ZeroAiResponse> StreamAsync(ZeroAiRequest request, Action<ZeroAiStreamChunk> onChunk, CancellationToken cancellationToken = default);

        Task<float[]> GenerateEmbeddingAsync(string text, string? model = null, CancellationToken cancellationToken = default);
    }
}
