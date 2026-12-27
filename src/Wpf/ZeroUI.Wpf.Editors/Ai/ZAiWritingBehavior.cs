using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using ZeroUI.Core.AiMl;

namespace ZeroUI.Wpf.Editors
{
    /// <summary>
    /// Opt-in inline AI writing behavior attaching to WPF <see cref="TextBox"/> or <see cref="TextBoxBase"/> controls.
    /// Zero overhead when detached or when no <see cref="IZeroAiClient"/> is configured.
    /// </summary>
    public sealed class ZAiWritingBehavior
    {
        public static readonly DependencyProperty BehaviorProperty =
            DependencyProperty.RegisterAttached(
                "Behavior",
                typeof(ZAiWritingBehavior),
                typeof(ZAiWritingBehavior),
                new PropertyMetadata(null, OnBehaviorChanged));

        public static void SetBehavior(DependencyObject element, ZAiWritingBehavior? value) =>
            element.SetValue(BehaviorProperty, value);

        public static ZAiWritingBehavior? GetBehavior(DependencyObject element) =>
            (ZAiWritingBehavior?)element.GetValue(BehaviorProperty);

        private static void OnBehaviorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is TextBox textBox)
            {
                (e.OldValue as ZAiWritingBehavior)?.Detach();
                (e.NewValue as ZAiWritingBehavior)?.Attach(textBox);
            }
        }

        private TextBox? _target;
        private readonly Stack<string> _undoStack = new Stack<string>();
        private string? _lastGhostSuggestion;
        private AiWritingResult? _lastResult;

        public IZeroAiClient? AiClient { get; set; }
        public ZeroAiGuardrailPipeline? Guardrails { get; set; }
        public Key AcceptGhostKey { get; set; } = Key.Tab;

        public TextBox? TargetControl => _target;
        public string? LastGhostSuggestion => _lastGhostSuggestion;
        public AiWritingResult? LastResult => _lastResult;
        public bool CanUndo => _undoStack.Count > 0;

        public event EventHandler<AiWritingResult>? TransformApplied;
        public event EventHandler<string>? GhostSuggested;

        public ZAiWritingBehavior()
        {
        }

        public ZAiWritingBehavior(IZeroAiClient? client, ZeroAiGuardrailPipeline? guardrails = null)
        {
            AiClient = client;
            Guardrails = guardrails;
        }

        public void Attach(TextBox target)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            Detach();
            _target = target;
            _target.PreviewKeyDown += OnTargetPreviewKeyDown;
        }

        public void Detach()
        {
            if (_target != null)
            {
                _target.PreviewKeyDown -= OnTargetPreviewKeyDown;
                _target = null;
            }
            _lastGhostSuggestion = null;
        }

        public async Task<AiWritingResult> RunActionAsync(
            AiWritingAction action,
            string? targetLanguage = null,
            string? additionalInstructions = null,
            CancellationToken cancellationToken = default)
        {
            string current = _target?.Text ?? string.Empty;
            var result = await AiWritingEngine.TransformAsync(
                new AiWritingRequest
                {
                    Text = current,
                    Action = action,
                    TargetLanguage = targetLanguage,
                    AdditionalInstructions = additionalInstructions
                },
                AiClient,
                Guardrails,
                cancellationToken).ConfigureAwait(true);

            _lastResult = result;
            if (!result.Succeeded)
            {
                return result;
            }

            if (action == AiWritingAction.GhostComplete)
            {
                _lastGhostSuggestion = result.GhostSuggestion;
                if (!string.IsNullOrEmpty(_lastGhostSuggestion))
                {
                    GhostSuggested?.Invoke(this, _lastGhostSuggestion!);
                }
                return result;
            }

            if (_target != null && !string.Equals(current, result.RevisedText, StringComparison.Ordinal))
            {
                _undoStack.Push(current);
                _target.Text = result.RevisedText;
                _lastGhostSuggestion = null;
            }

            TransformApplied?.Invoke(this, result);
            return result;
        }

        public Task<AiWritingResult> SuggestGhostAsync(CancellationToken cancellationToken = default)
        {
            return RunActionAsync(AiWritingAction.GhostComplete, cancellationToken: cancellationToken);
        }

        public bool AcceptGhostSuggestion()
        {
            if (_target == null || string.IsNullOrEmpty(_lastGhostSuggestion))
            {
                return false;
            }

            string current = _target.Text ?? string.Empty;
            _undoStack.Push(current);
            string suggestion = _lastGhostSuggestion!;
            bool needsSpace = current.Length > 0 && !char.IsWhiteSpace(current[current.Length - 1]) && !char.IsWhiteSpace(suggestion[0]);
            _target.Text = needsSpace ? $"{current} {suggestion}" : current + suggestion;
            _lastGhostSuggestion = null;
            return true;
        }

        public bool UndoLastTransform()
        {
            if (_target == null || _undoStack.Count == 0)
            {
                return false;
            }

            _target.Text = _undoStack.Pop();
            _lastGhostSuggestion = null;
            return true;
        }

        private void OnTargetPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == AcceptGhostKey && !string.IsNullOrEmpty(_lastGhostSuggestion))
            {
                if (AcceptGhostSuggestion())
                {
                    e.Handled = true;
                }
            }
        }
    }
}
