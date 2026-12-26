using System;
using System.Drawing;
using System.Threading;
using Xunit;
using ZeroUI.Core.AiMl;
using ZeroUI.Core.Theme;
using ZeroUI.WinForms.Theme;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Desktop.Tests
{
    public class Wave35AiControlsDesktopTests
    {
        private static AgentRunTrace CreateSampleTrace()
        {
            var trace = new AgentRunTrace { Title = "MES Shift Summary" };
            trace.AddStep(new AgentRunStep
            {
                Kind = AgentRunStepKind.Thinking,
                Title = "Gather shift alarms",
                Detail = "Loaded 14 warning events from Line 3.",
                LatencyMs = 85,
                TokensUsed = 220
            });
            trace.AddStep(new AgentRunStep
            {
                Kind = AgentRunStepKind.ToolCall,
                Title = "Draft maintenance ticket",
                ToolName = "cmms.ticket.create",
                Detail = "Priority: High — Conveyor sensor drift",
                RequiresApproval = true,
                LatencyMs = 40,
                TokensUsed = 180
            });
            return trace;
        }

        [Fact]
        public void WinForms_ZAgentRunInspector_BindsApprovesAndSwitchesThemes()
        {
            Exception? failure = null;
            var thread = new Thread(() =>
            {
                try
                {
                    using var inspector = new ZeroUI.WinForms.Documents.ZAgentRunInspector
                    {
                        Size = new Size(440, 320)
                    };
                    var trace = CreateSampleTrace();
                    AgentRunStep? approved = null;
                    inspector.StepApproved += (_, step) => approved = step;

                    inspector.Trace = trace;
                    Assert.Equal(AgentRunStatus.WaitingApproval, trace.Status);

                    ZeroSkinManager.ApplySkin(ZeroSkinDefaults.ObsidianDark);
                    using (var bmpDark = new Bitmap(440, 320))
                    {
                        inspector.DrawToBitmap(bmpDark, new Rectangle(0, 0, 440, 320));
                    }

                    ZeroSkinManager.ApplySkin(ZeroSkinDefaults.CleanLight);
                    using (var bmpLight = new Bitmap(440, 320))
                    {
                        inspector.DrawToBitmap(bmpLight, new Rectangle(0, 0, 440, 320));
                    }

                    Assert.True(inspector.ApprovePendingStep("OK"));
                    Assert.NotNull(approved);
                    Assert.Equal(AgentRunStatus.Running, trace.Status);
                    Assert.False(inspector.ApprovePendingStep());
                }
                catch (Exception ex)
                {
                    failure = ex;
                }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            Assert.Null(failure);
        }

        [Fact]
        public void Wpf_ZAgentRunInspector_BindsRejectsAndSwitchesThemes()
        {
            Exception? failure = null;
            var thread = new Thread(() =>
            {
                try
                {
                    ZeroWpfTheme.ApplyPalette(ZeroSkinDefaults.ObsidianDark.Tokens, isDark: true);
                    var inspector = new ZeroUI.Wpf.Documents.ZAgentRunInspector
                    {
                        Width = 440,
                        Height = 320
                    };

                    var trace = CreateSampleTrace();
                    AgentRunStep? rejected = null;
                    inspector.StepRejected += (_, step) => rejected = step;

                    inspector.Trace = trace;
                    inspector.Measure(new System.Windows.Size(440, 320));
                    inspector.Arrange(new System.Windows.Rect(0, 0, 440, 320));

                    ZeroWpfTheme.ApplyPalette(ZeroSkinDefaults.CleanLight.Tokens, isDark: false);
                    inspector.RefreshView();

                    Assert.True(inspector.RejectPendingStep("Hold"));
                    Assert.NotNull(rejected);
                    Assert.Equal(AgentRunStatus.Cancelled, trace.Status);
                    Assert.False(inspector.RejectPendingStep());
                }
                catch (Exception ex)
                {
                    failure = ex;
                }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            Assert.Null(failure);
        }
    }
}
