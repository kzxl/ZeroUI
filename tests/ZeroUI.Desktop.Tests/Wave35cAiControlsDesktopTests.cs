using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Xunit;
using ZeroOcr.Core.Models;
using ZeroUI.Core.AiMl;
using ZeroUI.Core.Editors;
using ZeroUI.Core.Theme;
using WfAiCommandPalette = ZeroUI.WinForms.Overlays.ZAiCommandPalette;
using WfAiOcrCapturePanel = ZeroUI.WinForms.Media.ZAiOcrCapturePanel;
using WfAiWritingBehavior = ZeroUI.WinForms.Editors.ZAiWritingBehavior;
using WfProcessMap = ZeroUI.WinForms.Workflow.ZProcessMap;
using WfPromptStudio = ZeroUI.WinForms.Documents.ZPromptStudio;
using WfScadaCopilotStrip = ZeroUI.WinForms.Industrial.ZScadaCopilotStrip;
using WfVoiceInputButton = ZeroUI.WinForms.Editors.ZVoiceInputButton;
using WpfAiCommandPalette = ZeroUI.Wpf.Overlays.ZAiCommandPalette;
using WpfAiOcrCapturePanel = ZeroUI.Wpf.Media.ZAiOcrCapturePanel;
using WpfAiWritingBehavior = ZeroUI.Wpf.Editors.ZAiWritingBehavior;
using WpfProcessMap = ZeroUI.Wpf.Process.ZProcessMap;
using WpfPromptStudio = ZeroUI.Wpf.Documents.ZPromptStudio;
using WpfScadaCopilotStrip = ZeroUI.Wpf.Industrial.ZScadaCopilotStrip;
using WpfVoiceInputButton = ZeroUI.Wpf.Editors.ZVoiceInputButton;

namespace ZeroUI.Desktop.Tests
{
    public class Wave35cAiControlsDesktopTests
    {
        private sealed class EchoAiClient : IZeroAiClient
        {
            private readonly string _reply;
            public EchoAiClient(string reply) => _reply = reply;

            public Task<ZeroAiResponse> CompleteAsync(ZeroAiRequest request, CancellationToken cancellationToken = default)
                => Task.FromResult(new ZeroAiResponse { Content = _reply, Model = "test-model" });

            public Task<ZeroAiStructuredResponse> CompleteStructuredAsync(ZeroAiStructuredRequest request, CancellationToken cancellationToken = default)
                => Task.FromResult(new ZeroAiStructuredResponse { JsonPayload = _reply, Model = "test-model", IsValidJson = true });

            public Task<ZeroAiResponse> StreamAsync(ZeroAiRequest request, Action<ZeroAiStreamChunk> onChunk, CancellationToken cancellationToken = default)
                => Task.FromResult(new ZeroAiResponse { Content = _reply, Model = "test-model" });

            public Task<float[]> GenerateEmbeddingAsync(string text, string? model = null, CancellationToken cancellationToken = default)
                => Task.FromResult(Array.Empty<float>());
        }

        private static OcrResult BuildSampleOcrResult()
        {
            var words = new List<OcrWord>
            {
                new OcrWord("Invoice:", new OcrRect(10, 10, 60, 18), 0.99f),
                new OcrWord("INV-2026-09", new OcrRect(75, 10, 90, 18), 0.97f)
            };
            var lines = new List<OcrLine>
            {
                new OcrLine("Invoice: INV-2026-09", words, new OcrRect(10, 10, 155, 18))
            };
            return OcrResult.Create(lines, TimeSpan.FromMilliseconds(12), "en");
        }

        [Fact]
        public void WinForms_AiWritingAndVoice_WorkAndUndoCleanly()
        {
            using var tb = new TextBox { Text = "  hello  world" };
            using var behavior = new WfAiWritingBehavior();
            behavior.Attach(tb);

            var transform = behavior.RunActionAsync(AiWritingAction.Proofread).GetAwaiter().GetResult();
            Assert.True(transform.Succeeded);
            Assert.Equal("Hello world.", tb.Text);
            Assert.True(behavior.CanUndo);
            Assert.True(behavior.UndoLastTransform());
            Assert.Equal("  hello  world", tb.Text);

            var ghost = behavior.SuggestGhostAsync().GetAwaiter().GetResult();
            Assert.False(string.IsNullOrEmpty(ghost.GhostSuggestion));
            Assert.True(behavior.AcceptGhostSuggestion());
            Assert.Contains(ghost.GhostSuggestion!, tb.Text);

            using var voice = new WfVoiceInputButton();
            voice.ApplySkin(ZeroSkinDefaults.ObsidianDark);
            string? received = null;
            voice.TranscriptReceived += (s, t) => received = t;
            voice.ToggleListening();
            Assert.True(voice.IsListening);
            voice.AudioLevel = 0.65f;
            voice.SubmitTranscript("open pump status");
            Assert.Equal("open pump status", received);
            voice.StopListening();
            Assert.False(voice.IsListening);

            using var bmp = new Bitmap(140, 40);
            voice.DrawToBitmap(bmp, new Rectangle(0, 0, 140, 40));
        }

        [Fact]
        public void Wpf_AiWritingAndVoice_WorkAndUndoCleanly()
        {
            Exception? error = null;
            var thread = new Thread(() =>
            {
                try
                {
                    var tb = new System.Windows.Controls.TextBox { Text = "we can't delay" };
                    var behavior = new WpfAiWritingBehavior();
                    behavior.Attach(tb);
                    behavior.RunActionAsync(AiWritingAction.ToneFormal).GetAwaiter().GetResult();
                    Assert.Contains("cannot", tb.Text);
                    Assert.True(behavior.UndoLastTransform());
                    Assert.Equal("we can't delay", tb.Text);

                    var voice = new WpfVoiceInputButton();
                    voice.ApplySkin(ZeroSkinDefaults.ObsidianDark);
                    voice.StartListening();
                    Assert.True(voice.IsListening);
                    string? transcript = null;
                    voice.TranscriptReceived += (s, t) => transcript = t;
                    voice.SubmitTranscript("check reactor");
                    Assert.Equal("check reactor", transcript);
                }
                catch (Exception ex) { error = ex; }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            if (error != null) throw new Exception("WPF STA test failed", error);
        }

        [Fact]
        public void WinForms_OcrCopilotPaletteAndPromptStudio_WorkEndToEnd()
        {
            // OCR Capture Panel
            using var ocrPanel = new WfAiOcrCapturePanel();
            ocrPanel.LoadOcrResult(null, BuildSampleOcrResult());
            var fields = ocrPanel.ExtractFieldsAsync(new[] { "Invoice" }).GetAwaiter().GetResult();
            Assert.Single(fields);
            Assert.Equal("INV-2026-09", fields[0].Value);
            Assert.True(ocrPanel.SelectField(0));
            Assert.NotNull(ocrPanel.Viewer.SelectedRoi);

            // SCADA Copilot Strip + ProcessMap highlight
            using var map = new WfProcessMap();
            var node = map.AddNode("Pump101", "Pump 101", "Primary", 10, 10);
            using var strip = new WfScadaCopilotStrip();
            strip.BindProcessMap(map);
            IReadOnlyList<string>? highlighted = null;
            strip.NodeHighlightRequested += (s, ids) => highlighted = ids;
            strip.AnalyzeAlarmsAsync(new[]
            {
                new ScadaCopilotAlarm { Id = "A1", Area = "Line1", TagName = "Line1.Pump101.TempHi", Severity = "Critical" }
            }).GetAwaiter().GetResult();
            Assert.NotNull(highlighted);
            Assert.Contains("Pump101", highlighted!);
            Assert.Equal(node, map.SelectedNode);

            // AI Command Palette confirmation gate
            bool executed = false;
            using var palette = new WfAiCommandPalette();
            palette.SetCommands(new[]
            {
                new CommandItem { Id = "purge.cache", Label = "Purge Cache", Description = "Delete cached data", Execute = () => executed = true }
            });
            palette.QueryText = "purge cache";
            Assert.False(palette.ExecuteSelected(confirmed: false));
            Assert.True(palette.IsAwaitingConfirmation);
            Assert.False(executed);
            Assert.True(palette.ExecuteSelected(confirmed: true));
            Assert.True(executed);

            // Prompt Studio
            using var studio = new WfPromptStudio { AiClient = new EchoAiClient("Summary OK") };
            studio.Template = new AiPromptTemplate { Id = "t1", Name = "Shift Note", UserTemplate = "Shift {{shift}}: {{status}}" };
            studio.SetVariableValue("shift", "Day");
            studio.SetVariableValue("status", "Nominal");
            Assert.Equal(new[] { "shift", "status" }, studio.ExtractedVariables);
            Assert.Equal("Shift Day: Nominal", studio.RenderedPreview);
            var resp = studio.RunTestAsync().GetAwaiter().GetResult();
            Assert.Equal("Summary OK", resp.Content);
        }

        [Fact]
        public void Wpf_OcrCopilotPaletteAndPromptStudio_WorkEndToEnd()
        {
            Exception? error = null;
            var thread = new Thread(() =>
            {
                try
                {
                    var ocrPanel = new WpfAiOcrCapturePanel();
                    ocrPanel.LoadOcrResult(null, BuildSampleOcrResult());
                    var fields = ocrPanel.ExtractFieldsAsync(new[] { "Invoice" }).GetAwaiter().GetResult();
                    Assert.Single(fields);
                    Assert.Equal("INV-2026-09", fields[0].Value);
                    Assert.True(ocrPanel.SelectField(0));
                    Assert.NotNull(ocrPanel.Viewer.SelectedRoi);

                    var map = new WpfProcessMap();
                    var node = map.AddNode("Pump101", "Pump 101", "Primary", 10, 10);
                    var strip = new WpfScadaCopilotStrip();
                    strip.BindProcessMap(map);
                    strip.AnalyzeAlarmsAsync(new[]
                    {
                        new ScadaCopilotAlarm { Id = "A1", Area = "Line1", TagName = "Line1.Pump101.TempHi", Severity = "Critical" }
                    }).GetAwaiter().GetResult();
                    Assert.Equal(node, map.SelectedNode);

                    bool executed = false;
                    var palette = new WpfAiCommandPalette();
                    palette.SetCommands(new[]
                    {
                        new CommandItem { Id = "reset.all", Label = "Reset All", Description = "Reset workspace", Execute = () => executed = true }
                    });
                    palette.QueryText = "reset";
                    Assert.False(palette.ExecuteSelected(confirmed: false));
                    Assert.True(palette.IsAwaitingConfirmation);
                    Assert.True(palette.ExecuteSelected(confirmed: true));
                    Assert.True(executed);

                    var studio = new WpfPromptStudio { AiClient = new EchoAiClient("WPF OK") };
                    studio.Template = new AiPromptTemplate { Id = "t2", Name = "Report", UserTemplate = "Line {{line}}" };
                    studio.SetVariableValue("line", "L4");
                    Assert.Equal("Line L4", studio.RenderedPreview);
                    var resp = studio.RunTestAsync().GetAwaiter().GetResult();
                    Assert.Equal("WPF OK", resp.Content);
                }
                catch (Exception ex) { error = ex; }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            if (error != null) throw new Exception("WPF STA test failed", error);
        }
    }
}
