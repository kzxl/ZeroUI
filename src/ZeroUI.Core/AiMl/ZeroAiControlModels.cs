using System;
using System.Collections.Generic;

namespace ZeroUI.Core.AiMl
{
    /// <summary>
    /// Describes a target input field for schema-guided smart paste extraction.
    /// </summary>
    public sealed class SmartPasteFieldSchema
    {
        public string FieldName { get; set; } = string.Empty;
        public string DisplayLabel { get; set; } = string.Empty;
        public string DataType { get; set; } = "string";
        public bool IsRequired { get; set; }
    }

    /// <summary>
    /// Candidate field assignment produced by <c>ZSmartPasteBehavior</c>.
    /// </summary>
    public sealed class SmartPasteProposal
    {
        public string FieldName { get; set; } = string.Empty;
        public string ProposedValue { get; set; } = string.Empty;
        public string? PreviousValue { get; set; }
        public double Confidence { get; set; } = 1.0;
        public bool Accepted { get; set; } = true;
    }

    /// <summary>
    /// Structured output translating a natural-language search query into grid filter criteria.
    /// </summary>
    public sealed class SmartSearchTranslation
    {
        public string OriginalQuery { get; set; } = string.Empty;
        public string NormalizedExpression { get; set; } = string.Empty;
        public Dictionary<string, string> ColumnFilters { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public string? SortColumn { get; set; }
        public bool SortDescending { get; set; }
        public string? Explanation { get; set; }
    }

    /// <summary>
    /// Review status for an AI-proposed change item.
    /// </summary>
    public enum AiDiffStatus
    {
        Pending,
        Accepted,
        Rejected
    }

    /// <summary>
    /// Represents a single before/after edit proposed by an AI assistant.
    /// </summary>
    public sealed class AiDiffItem
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string TargetPath { get; set; } = string.Empty;
        public string? BeforeValue { get; set; }
        public string? AfterValue { get; set; }
        public string? Reason { get; set; }
        public AiDiffStatus Status { get; set; } = AiDiffStatus.Pending;
    }

    /// <summary>
    /// Categorizes an execution step inside an <see cref="AgentRunTrace"/>.
    /// </summary>
    public enum AgentRunStepKind
    {
        Thinking,
        ToolCall,
        ToolResult,
        ApprovalWait,
        Completed,
        Failed
    }

    /// <summary>
    /// Lifecycle status of an agent run.
    /// </summary>
    public enum AgentRunStatus
    {
        Idle,
        Running,
        WaitingApproval,
        Completed,
        Failed,
        Cancelled
    }

    /// <summary>
    /// Single step captured in an agent execution trace.
    /// </summary>
    public sealed class AgentRunStep
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public AgentRunStepKind Kind { get; set; } = AgentRunStepKind.Thinking;
        public string Title { get; set; } = string.Empty;
        public string? Detail { get; set; }
        public string? ToolName { get; set; }
        public double LatencyMs { get; set; }
        public int TokensUsed { get; set; }
        public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;
        public bool RequiresApproval { get; set; }
        public bool? Approved { get; set; }
        public string? DecisionNote { get; set; }
    }

    /// <summary>
    /// Aggregates all execution steps, telemetry totals, and approval state for an AI agent run.
    /// </summary>
    public sealed class AgentRunTrace
    {
        private readonly List<AgentRunStep> _steps = new List<AgentRunStep>();

        public string RunId { get; set; } = Guid.NewGuid().ToString("N");
        public string Title { get; set; } = "Agent Run";
        public string? ModelName { get; set; }
        public AgentRunStatus Status { get; set; } = AgentRunStatus.Idle;
        public DateTime StartedUtc { get; set; } = DateTime.UtcNow;
        public DateTime? FinishedUtc { get; set; }
        public IReadOnlyList<AgentRunStep> Steps => _steps;

        public int TotalTokens
        {
            get
            {
                int total = 0;
                for (int i = 0; i < _steps.Count; i++) total += _steps[i].TokensUsed;
                return total;
            }
        }

        public double TotalLatencyMs
        {
            get
            {
                double total = 0;
                for (int i = 0; i < _steps.Count; i++) total += _steps[i].LatencyMs;
                return total;
            }
        }

        public AgentRunStep? PendingApprovalStep
        {
            get
            {
                for (int i = 0; i < _steps.Count; i++)
                {
                    if (_steps[i].RequiresApproval && !_steps[i].Approved.HasValue)
                    {
                        return _steps[i];
                    }
                }
                return null;
            }
        }

        public AgentRunStep AddStep(AgentRunStep step)
        {
            if (step == null) throw new ArgumentNullException(nameof(step));
            _steps.Add(step);

            if (step.RequiresApproval && !step.Approved.HasValue)
            {
                Status = AgentRunStatus.WaitingApproval;
            }
            else if (step.Kind == AgentRunStepKind.Failed)
            {
                Status = AgentRunStatus.Failed;
                FinishedUtc = DateTime.UtcNow;
            }
            else if (Status == AgentRunStatus.Idle)
            {
                Status = AgentRunStatus.Running;
            }

            return step;
        }

        public bool ApproveStep(string stepId, string? note = null)
        {
            var step = FindStep(stepId);
            if (step == null) return false;
            step.Approved = true;
            step.DecisionNote = note;
            if (PendingApprovalStep == null && Status == AgentRunStatus.WaitingApproval)
            {
                Status = AgentRunStatus.Running;
            }
            return true;
        }

        public bool RejectStep(string stepId, string? note = null)
        {
            var step = FindStep(stepId);
            if (step == null) return false;
            step.Approved = false;
            step.DecisionNote = note;
            Status = AgentRunStatus.Cancelled;
            FinishedUtc = DateTime.UtcNow;
            return true;
        }

        public void MarkCompleted()
        {
            Status = AgentRunStatus.Completed;
            FinishedUtc = DateTime.UtcNow;
        }

        public void MarkFailed(string? reason = null)
        {
            if (!string.IsNullOrWhiteSpace(reason))
            {
                _steps.Add(new AgentRunStep
                {
                    Kind = AgentRunStepKind.Failed,
                    Title = "Run Failed",
                    Detail = reason
                });
            }
            Status = AgentRunStatus.Failed;
            FinishedUtc = DateTime.UtcNow;
        }

        private AgentRunStep? FindStep(string stepId)
        {
            for (int i = 0; i < _steps.Count; i++)
            {
                if (string.Equals(_steps[i].Id, stepId, StringComparison.Ordinal))
                {
                    return _steps[i];
                }
            }
            return null;
        }
    }
}
