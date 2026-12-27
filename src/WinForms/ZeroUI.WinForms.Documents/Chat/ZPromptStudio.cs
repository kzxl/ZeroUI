using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using ZeroUI.Core.AiMl;
using ZeroUI.Core.Theme;
using ZeroUI.WinForms.Base;
using ZeroUI.WinForms.Rendering;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Documents
{
    /// <summary>
    /// Reusable prompt template editor with <c>{{variable}}</c> extraction, live rendered preview,
    /// and test execution against an optional <see cref="IZeroAiClient"/>.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - AI & Agents")]
    [Description("Prompt template studio with variable extraction, live preview, and test runner")]
    public class ZPromptStudio : ControlBase
    {
        private readonly TextBox _templateBox;
        private readonly TextBox _previewBox;
        private readonly TextBox _responseBox;
        private readonly Label _varsLabel;
        private readonly Button _runButton;

        private AiPromptTemplate _template = new AiPromptTemplate { Id = "custom", Name = "Custom Prompt" };
        private readonly Dictionary<string, string> _variables = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private IReadOnlyList<string> _extractedVariables = Array.Empty<string>();
        private ZeroAiResponse? _lastResponse;

        public event EventHandler<ZeroAiResponse>? TemplateExecuted;

        public ZPromptStudio()
        {
            Size = new Size(560, 380);
            MinimumSize = new Size(320, 240);

            _varsLabel = new Label
            {
                Dock = DockStyle.Top,
                Height = 26,
                Text = "Variables: (none)",
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(8, 0, 8, 0),
                Font = ZeroFontCache.Get("Segoe UI", 8.5f, FontStyle.Bold)
            };

            _templateBox = new TextBox
            {
                Dock = DockStyle.Top,
                Height = 110,
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                BorderStyle = BorderStyle.FixedSingle,
                Font = ZeroFontCache.Get("Consolas", 9.5f, FontStyle.Regular)
            };
            _templateBox.TextChanged += (s, e) =>
            {
                _template.UserTemplate = _templateBox.Text;
                RefreshPreview();
            };

            _previewBox = new TextBox
            {
                Dock = DockStyle.Top,
                Height = 90,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BorderStyle = BorderStyle.FixedSingle,
                Font = ZeroFontCache.Get("Consolas", 9f, FontStyle.Regular)
            };

            _responseBox = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                BorderStyle = BorderStyle.FixedSingle,
                Font = ZeroFontCache.Get("Segoe UI", 9f, FontStyle.Regular)
            };

            var footer = new Panel { Dock = DockStyle.Bottom, Height = 36, Padding = new Padding(8, 4, 8, 4) };
            _runButton = new Button
            {
                Dock = DockStyle.Right,
                Width = 104,
                Text = "Run Test",
                FlatStyle = FlatStyle.Flat
            };
            _runButton.Click += async (s, e) => await RunTestAsync().ConfigureAwait(true);
            footer.Controls.Add(_runButton);

            Controls.Add(_responseBox);
            Controls.Add(_previewBox);
            Controls.Add(_templateBox);
            Controls.Add(_varsLabel);
            Controls.Add(footer);

            ApplyThemeColors();
            RefreshPreview();
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public IZeroAiClient? AiClient { get; set; }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public ZeroAiGuardrailPipeline? Guardrails { get; set; }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public AiPromptTemplate Template
        {
            get => _template;
            set
            {
                _template = value ?? new AiPromptTemplate();
                _templateBox.Text = _template.UserTemplate ?? string.Empty;
                RefreshPreview();
            }
        }

        [Browsable(false)]
        public IReadOnlyDictionary<string, string> VariableValues => _variables;

        [Browsable(false)]
        public IReadOnlyList<string> ExtractedVariables => _extractedVariables;

        [Browsable(false)]
        public string RenderedPreview => _previewBox.Text;

        [Browsable(false)]
        public ZeroAiResponse? LastResponse => _lastResponse;

        public void SetVariableValue(string name, string value)
        {
            if (string.IsNullOrWhiteSpace(name)) return;
            _variables[name.Trim()] = value ?? string.Empty;
            RefreshPreview();
        }

        public void RefreshPreview()
        {
            _extractedVariables = AiPromptTemplateEngine.ExtractVariables(_template.UserTemplate);
            _varsLabel.Text = _extractedVariables.Count == 0
                ? "Variables: (none)"
                : $"Variables: {string.Join(", ", _extractedVariables)}";

            var render = AiPromptTemplateEngine.Render(_template.UserTemplate, _variables);
            _previewBox.Text = render.RenderedPrompt;
        }

        public async Task<ZeroAiResponse> RunTestAsync(CancellationToken cancellationToken = default)
        {
            _runButton.Enabled = false;
            try
            {
                var response = await AiPromptTemplateEngine.ExecuteAsync(
                    _template,
                    _variables,
                    AiClient,
                    Guardrails,
                    cancellationToken).ConfigureAwait(true);

                _lastResponse = response;
                _responseBox.Text = response.Content ?? string.Empty;
                TemplateExecuted?.Invoke(this, response);
                return response;
            }
            finally
            {
                _runButton.Enabled = true;
            }
        }

        protected override void OnThemeChanged(ZeroSkin skin)
        {
            base.OnThemeChanged(skin);
            ApplyThemeColors();
        }

        private void ApplyThemeColors()
        {
            if (_varsLabel == null || _templateBox == null || _previewBox == null || _responseBox == null || _runButton == null || IsDisposed) return;
            var p = ZeroTheme.Colors;
            BackColor = p.Surface;
            _varsLabel.BackColor = p.SurfaceElevated;
            _varsLabel.ForeColor = p.TextPrimary;
            _templateBox.BackColor = p.Surface;
            _templateBox.ForeColor = p.TextPrimary;
            _previewBox.BackColor = p.SurfaceElevated;
            _previewBox.ForeColor = p.TextSecondary;
            _responseBox.BackColor = p.Surface;
            _responseBox.ForeColor = p.TextPrimary;
            _runButton.BackColor = p.Primary;
            _runButton.ForeColor = p.OnPrimary;
        }
    }
}
