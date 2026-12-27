using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ZeroUI.Core.AiMl;
using ZeroUI.Wpf.Base;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Wpf.Documents
{
    /// <summary>
    /// Reusable prompt template editor with <c>{{variable}}</c> extraction, live rendered preview,
    /// and test execution against an optional <see cref="IZeroAiClient"/> (WPF).
    /// </summary>
    public class ZPromptStudio : WpfControlBase
    {
        private readonly Border _root;
        private readonly Border _varsBorder;
        private readonly TextBlock _varsText;
        private readonly TextBox _templateBox;
        private readonly TextBox _previewBox;
        private readonly TextBox _responseBox;
        private readonly Button _runButton;

        private AiPromptTemplate _template = new AiPromptTemplate { Id = "custom", Name = "Custom Prompt" };
        private readonly Dictionary<string, string> _variables = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private IReadOnlyList<string> _extractedVariables = Array.Empty<string>();
        private ZeroAiResponse? _lastResponse;

        public event EventHandler<ZeroAiResponse>? TemplateExecuted;

        public ZPromptStudio()
        {
            MinWidth = 320;
            MinHeight = 240;

            _varsText = new TextBlock { Text = "Variables: (none)", FontSize = 11.5, FontWeight = FontWeights.SemiBold };
            _varsBorder = new Border { Padding = new Thickness(8, 5, 8, 5), BorderThickness = new Thickness(0, 0, 0, 1), Child = _varsText };

            _templateBox = new TextBox
            {
                AcceptsReturn = true,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                FontFamily = new FontFamily("Consolas"),
                FontSize = 12,
                MinHeight = 90,
                Padding = new Thickness(6),
                BorderThickness = new Thickness(0, 0, 0, 1)
            };
            _templateBox.TextChanged += (s, e) =>
            {
                _template.UserTemplate = _templateBox.Text;
                RefreshPreview();
            };

            _previewBox = new TextBox
            {
                IsReadOnly = true,
                AcceptsReturn = true,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                FontFamily = new FontFamily("Consolas"),
                FontSize = 11.5,
                MinHeight = 70,
                Padding = new Thickness(6),
                BorderThickness = new Thickness(0, 0, 0, 1)
            };

            _responseBox = new TextBox
            {
                IsReadOnly = true,
                AcceptsReturn = true,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                FontSize = 12,
                Padding = new Thickness(6),
                BorderThickness = new Thickness(0)
            };

            _runButton = new Button
            {
                Content = "Run Test",
                MinWidth = 96,
                Padding = new Thickness(12, 4, 12, 4),
                HorizontalAlignment = HorizontalAlignment.Right,
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand
            };
            _runButton.Click += async (s, e) => await RunTestAsync().ConfigureAwait(true);

            var footer = new Border { Padding = new Thickness(8, 5, 8, 5), BorderThickness = new Thickness(0, 1, 0, 0), Child = _runButton };

            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1.1, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(0.9, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1.0, GridUnitType.Star) });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            Grid.SetRow(_varsBorder, 0);
            Grid.SetRow(_templateBox, 1);
            Grid.SetRow(_previewBox, 2);
            Grid.SetRow(_responseBox, 3);
            Grid.SetRow(footer, 4);

            grid.Children.Add(_varsBorder);
            grid.Children.Add(_templateBox);
            grid.Children.Add(_previewBox);
            grid.Children.Add(_responseBox);
            grid.Children.Add(footer);

            _root = new Border { BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Child = grid };
            AddVisualChild(_root);
            AddLogicalChild(_root);

            ApplyTheme();
            RefreshPreview();
        }

        public IZeroAiClient? AiClient { get; set; }
        public ZeroAiGuardrailPipeline? Guardrails { get; set; }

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

        public IReadOnlyDictionary<string, string> VariableValues => _variables;
        public IReadOnlyList<string> ExtractedVariables => _extractedVariables;
        public string RenderedPreview => _previewBox.Text;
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
            _varsText.Text = _extractedVariables.Count == 0
                ? "Variables: (none)"
                : $"Variables: {string.Join(", ", _extractedVariables)}";
            _previewBox.Text = AiPromptTemplateEngine.Render(_template.UserTemplate, _variables).RenderedPrompt;
        }

        public async Task<ZeroAiResponse> RunTestAsync(CancellationToken cancellationToken = default)
        {
            _runButton.IsEnabled = false;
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
                _runButton.IsEnabled = true;
            }
        }

        protected override void OnThemeChanged()
        {
            base.OnThemeChanged();
            ApplyTheme();
        }

        private void ApplyTheme()
        {
            if (_root == null) return;
            _root.Background = ZeroWpfTheme.BgCard;
            _root.BorderBrush = ZeroWpfTheme.BorderDefault;
            _varsBorder.Background = ZeroWpfTheme.BgPrimary;
            _varsBorder.BorderBrush = ZeroWpfTheme.BorderDefault;
            _varsText.Foreground = ZeroWpfTheme.TextPrimary;
            _templateBox.Background = ZeroWpfTheme.BgCard;
            _templateBox.Foreground = ZeroWpfTheme.TextPrimary;
            _templateBox.BorderBrush = ZeroWpfTheme.BorderDefault;
            _previewBox.Background = ZeroWpfTheme.BgPrimary;
            _previewBox.Foreground = ZeroWpfTheme.TextSecondary;
            _previewBox.BorderBrush = ZeroWpfTheme.BorderDefault;
            _responseBox.Background = ZeroWpfTheme.BgCard;
            _responseBox.Foreground = ZeroWpfTheme.TextPrimary;
            _runButton.Background = ZeroWpfTheme.PrimaryAccent;
            _runButton.Foreground = ZeroWpfTheme.OnPrimary;
        }

        protected override int VisualChildrenCount => 1;
        protected override Visual GetVisualChild(int index) => index == 0 ? _root : throw new ArgumentOutOfRangeException(nameof(index));
        protected override Size MeasureOverride(Size constraint) { _root.Measure(constraint); return _root.DesiredSize; }
        protected override Size ArrangeOverride(Size arrangeBounds) { _root.Arrange(new Rect(arrangeBounds)); return arrangeBounds; }
    }
}
