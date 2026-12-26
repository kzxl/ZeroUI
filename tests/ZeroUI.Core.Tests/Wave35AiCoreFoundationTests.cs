using Xunit;
using ZeroUI.Core.AiMl;

namespace ZeroUI.Core.Tests
{
    public class Wave35AiCoreFoundationTests
    {
        [Fact]
        public void GuardrailPipeline_RedactsPiiAndSecrets()
        {
            var pipeline = ZeroAiGuardrailPipeline.CreateDefault(maxTokens: 2048);
            var ctx = new ZeroAiGuardrailContext
            {
                Content = "Contact ops@example.com or +84 912-345-678 using bearer abc123TOKEN== and api_key=secret999"
            };

            var result = pipeline.Evaluate(ctx);
            Assert.True(result.IsAllowed);
            Assert.Equal(ZeroAiGuardrailDecision.Redacted, result.Decision);
            Assert.True(result.RedactionCount >= 4);
            Assert.DoesNotContain("ops@example.com", result.ProcessedContent);
            Assert.DoesNotContain("secret999", result.ProcessedContent);
            Assert.Contains("[REDACTED_EMAIL]", result.ProcessedContent);
            Assert.Contains("[REDACTED_SECRET]", result.ProcessedContent);
        }

        [Fact]
        public void GuardrailPipeline_BlocksOverBudgetAndHonorsApprovalPolicy()
        {
            var pipeline = ZeroAiGuardrailPipeline.CreateDefault(maxTokens: 10);
            var overBudget = new ZeroAiGuardrailContext { Content = new string('x', 200) };
            Assert.Equal(ZeroAiGuardrailDecision.Block, pipeline.Evaluate(overBudget).Decision);

            var approvalPipeline = ZeroAiGuardrailPipeline.CreateDefault(maxTokens: 100);
            var approvalCtx = new ZeroAiGuardrailContext
            {
                Content = "Update batch status",
                ActionName = "BatchWrite",
                ApprovalPolicy = ZeroAiApprovalPolicy.RequireHumanApproval
            };
            Assert.Equal(ZeroAiGuardrailDecision.RequireApproval, approvalPipeline.Evaluate(approvalCtx).Decision);

            var denyCtx = new ZeroAiGuardrailContext
            {
                Content = "Delete database",
                ActionName = "DropDb",
                ApprovalPolicy = ZeroAiApprovalPolicy.Deny
            };
            Assert.Equal(ZeroAiGuardrailDecision.Block, approvalPipeline.Evaluate(denyCtx).Decision);
        }

        [Fact]
        public void AgentRunTrace_AggregatesTelemetryAndTransitionsApproval()
        {
            var trace = new AgentRunTrace { Title = "Work Order Audit" };
            Assert.Equal(AgentRunStatus.Idle, trace.Status);

            trace.AddStep(new AgentRunStep
            {
                Kind = AgentRunStepKind.Thinking,
                Title = "Analyze delayed orders",
                LatencyMs = 120,
                TokensUsed = 350
            });
            Assert.Equal(AgentRunStatus.Running, trace.Status);

            var approvalStep = trace.AddStep(new AgentRunStep
            {
                Kind = AgentRunStepKind.ToolCall,
                Title = "Update ETA dates",
                ToolName = "erp.orders.updateEta",
                RequiresApproval = true,
                LatencyMs = 45,
                TokensUsed = 150
            });
            Assert.Equal(AgentRunStatus.WaitingApproval, trace.Status);
            Assert.Same(approvalStep, trace.PendingApprovalStep);
            Assert.Equal(500, trace.TotalTokens);
            Assert.Equal(165, trace.TotalLatencyMs);

            Assert.True(trace.ApproveStep(approvalStep.Id, "Confirmed by supervisor"));
            Assert.Equal(AgentRunStatus.Running, trace.Status);
            Assert.Null(trace.PendingApprovalStep);

            trace.MarkCompleted();
            Assert.Equal(AgentRunStatus.Completed, trace.Status);
            Assert.NotNull(trace.FinishedUtc);
        }

        [Fact]
        public void AgentRunTrace_RejectStepCancelsRun()
        {
            var trace = new AgentRunTrace();
            var step = trace.AddStep(new AgentRunStep
            {
                Kind = AgentRunStepKind.ApprovalWait,
                Title = "Approve bulk discount",
                RequiresApproval = true
            });

            Assert.True(trace.RejectStep(step.Id, "Exceeds policy"));
            Assert.Equal(AgentRunStatus.Cancelled, trace.Status);
            Assert.False(step.Approved);
        }

        [Fact]
        public void SmartPasteAndDiffModels_InitializeCleanly()
        {
            var proposal = new SmartPasteProposal
            {
                FieldName = "CustomerEmail",
                ProposedValue = "sales@acme.test",
                Confidence = 0.94
            };
            var diff = new AiDiffItem
            {
                TargetPath = "Order[101].Status",
                BeforeValue = "Pending",
                AfterValue = "Expedited"
            };

            Assert.True(proposal.Accepted);
            Assert.Equal(AiDiffStatus.Pending, diff.Status);
        }
    }
}
