using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using ZeroUI.Core.AiMl;

namespace ZeroUI.WinForms.Editors
{
    /// <summary>
    /// Opt-in inline AI writing behavior attaching to WinForms <see cref="TextBoxBase"/> or <see cref="ZTextBox"/> controls.
    /// Zero overhead when detached or when no <see cref="IZeroAiClient"/> is configured.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - AI & Agents")]
    [Description("Inline writing transformations, ghost-text suggestions, and single-step undo for text editors")]
    public class ZAiWritingBehavior : Component
    {
        private Control? _target;
        private readonly Stack<string> _undoStack = new Stack<string>();
        private string? _lastGhostSuggestion;
        private AiWritingResult? _lastResult;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public IZeroAiClient? AiClient { get; set; }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public ZeroAiGuardrailPipeline? Guardrails { get; set; }

        [Category("Behavior")]
        [DefaultValue(Keys.Tab)]
        public Keys AcceptGhostKey { get; set; } = Keys.Tab;

        [Browsable(false)]
        public Control? TargetControl => _target;

        [Browsable(false)]
        public string? LastGhostSuggestion => _lastGhostSuggestion;

        [Browsable(false)]
        public AiWritingResult? LastResult => _lastResult;

        [Browsable(false)]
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

        /// <summary>
        /// Attaches this behavior to a <see cref="TextBoxBase"/> or <see cref="ZTextBox"/> control.
        /// </summary>
        public void Attach(Control target)
        {
            if (target == null) throw new ArgumentNullException(nameof(target));
            Detach();
            _target = target;
            _target.KeyDown += OnTargetKeyDown;
        }

        /// <summary>
        /// Detaches this behavior and releases keyboard hooks.
        /// </summary>
        public void Detach()
        {
            if (_target != null)
            {
                _target.KeyDown -= OnTargetKeyDown;
                _target = null;
            }
            _lastGhostSuggestion = null;
        }

        /// <summary>
        /// Runs the requested writing action against the attached control's text and applies the result on success.
        /// </summary>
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

        /// <summary>
        /// Requests a ghost-text continuation suggestion without modifying the attached editor text.
        /// </summary>
        public Task<AiWritingResult> SuggestGhostAsync(CancellationToken cancellationToken = default)
        {
            return RunActionAsync(AiWritingAction.GhostComplete, cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Appends the pending ghost-text suggestion into the attached control and records an undo snapshot.
        /// </summary>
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

        /// <summary>
        /// Reverts the most recent writing transform or accepted ghost suggestion.
        /// </summary>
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

        private void OnTargetKeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == AcceptGhostKey && !string.IsNullOrEmpty(_lastGhostSuggestion))
            {
                if (AcceptGhostSuggestion())
                {
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Detach();
                _undoStack.Clear();
            }
            base.Dispose(disposing);
        }
    }
}
