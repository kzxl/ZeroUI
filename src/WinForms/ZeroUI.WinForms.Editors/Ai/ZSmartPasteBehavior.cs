using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using ZeroUI.Core.AiMl;

namespace ZeroUI.WinForms.Editors
{
    /// <summary>
    /// Opt-in schema-guided smart paste behavior for WinForms forms and controls.
    /// Captures previous values so applied pastes can be undone atomically in a single step.
    /// </summary>
    public sealed class ZSmartPasteBehavior
    {
        private sealed class FieldBinding
        {
            public SmartPasteFieldSchema Schema { get; }
            public Func<string?> Getter { get; }
            public Action<string> Setter { get; }

            public FieldBinding(SmartPasteFieldSchema schema, Func<string?> getter, Action<string> setter)
            {
                Schema = schema;
                Getter = getter;
                Setter = setter;
            }
        }

        private readonly Dictionary<string, FieldBinding> _bindings = new Dictionary<string, FieldBinding>(StringComparer.OrdinalIgnoreCase);
        private readonly List<SmartPasteFieldSchema> _schemas = new List<SmartPasteFieldSchema>();
        private List<(string FieldName, string? PreviousValue)>? _lastSnapshot;

        public IZeroAiClient? Client { get; set; }
        public ZeroAiGuardrailPipeline? Guardrails { get; set; }
        public bool CanUndo => _lastSnapshot != null && _lastSnapshot.Count > 0;

        public event EventHandler<IReadOnlyList<SmartPasteProposal>>? ProposalsReady;
        public event EventHandler<int>? PasteApplied;
        public event EventHandler<ZeroAiGuardrailResult>? PasteBlocked;

        public ZSmartPasteBehavior(IZeroAiClient? client = null, ZeroAiGuardrailPipeline? guardrails = null)
        {
            Client = client;
            Guardrails = guardrails;
        }

        public ZSmartPasteBehavior RegisterField(
            string fieldName,
            Func<string?> getter,
            Action<string> setter,
            string? displayLabel = null,
            string dataType = "string",
            bool isRequired = false)
        {
            if (string.IsNullOrWhiteSpace(fieldName)) throw new ArgumentException("Field name is required.", nameof(fieldName));
            if (getter == null) throw new ArgumentNullException(nameof(getter));
            if (setter == null) throw new ArgumentNullException(nameof(setter));

            var schema = new SmartPasteFieldSchema
            {
                FieldName = fieldName,
                DisplayLabel = displayLabel ?? fieldName,
                DataType = dataType,
                IsRequired = isRequired
            };

            if (_bindings.ContainsKey(fieldName))
            {
                _schemas.RemoveAll(s => string.Equals(s.FieldName, fieldName, StringComparison.OrdinalIgnoreCase));
            }
            _bindings[fieldName] = new FieldBinding(schema, getter, setter);
            _schemas.Add(schema);
            return this;
        }

        public ZSmartPasteBehavior RegisterControl(Control control, string? fieldName = null, string? displayLabel = null)
        {
            if (control == null) throw new ArgumentNullException(nameof(control));
            string name = !string.IsNullOrWhiteSpace(fieldName) ? fieldName! : control.Name;
            return RegisterField(name, () => control.Text, value => control.Text = value, displayLabel ?? name);
        }

        public ZSmartPasteBehavior RegisterContainer(Control container)
        {
            if (container == null) throw new ArgumentNullException(nameof(container));
            foreach (Control child in container.Controls)
            {
                if ((child is TextBoxBase || child is ZTextBox) && !string.IsNullOrWhiteSpace(child.Name))
                {
                    RegisterControl(child);
                }
                if (child.HasChildren)
                {
                    RegisterContainer(child);
                }
            }
            return this;
        }

        public async Task<SmartPasteResult> ProposeAsync(string clipboardText, CancellationToken cancellationToken = default)
        {
            var current = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
            foreach (var kvp in _bindings)
            {
                current[kvp.Key] = kvp.Value.Getter();
            }

            var result = await SmartPasteEngine.ProposeAsync(clipboardText, _schemas, current, Client, Guardrails, cancellationToken)
                .ConfigureAwait(true);

            if (result.IsBlocked)
            {
                if (result.GuardrailResult != null)
                {
                    PasteBlocked?.Invoke(this, result.GuardrailResult);
                }
                return result;
            }

            ProposalsReady?.Invoke(this, result.Proposals);
            return result;
        }

        public int ApplyProposals(IReadOnlyList<SmartPasteProposal> proposals)
        {
            if (proposals == null || proposals.Count == 0) return 0;

            var snapshot = new List<(string FieldName, string? PreviousValue)>();
            int applied = 0;

            for (int i = 0; i < proposals.Count; i++)
            {
                var p = proposals[i];
                if (!p.Accepted) continue;
                if (!_bindings.TryGetValue(p.FieldName, out var binding)) continue;

                string? previous = binding.Getter();
                snapshot.Add((p.FieldName, previous));
                binding.Setter(p.ProposedValue ?? string.Empty);
                applied++;
            }

            if (applied > 0)
            {
                _lastSnapshot = snapshot;
                PasteApplied?.Invoke(this, applied);
            }

            return applied;
        }

        public bool UndoLastPaste()
        {
            if (_lastSnapshot == null || _lastSnapshot.Count == 0) return false;

            for (int i = 0; i < _lastSnapshot.Count; i++)
            {
                var (fieldName, previous) = _lastSnapshot[i];
                if (_bindings.TryGetValue(fieldName, out var binding))
                {
                    binding.Setter(previous ?? string.Empty);
                }
            }

            _lastSnapshot = null;
            return true;
        }
    }
}
