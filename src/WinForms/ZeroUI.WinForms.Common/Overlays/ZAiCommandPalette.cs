using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using ZeroUI.Core.AiMl;
using ZeroUI.Core.Editors;
using ZeroUI.Core.Theme;
using ZeroUI.WinForms.Base;
using ZeroUI.WinForms.Rendering;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Overlays
{
    /// <summary>
    /// Hostable intent-aware command palette backed by <see cref="AiCommandIntentEngine"/>
    /// with explicit confirmation gating for potentially destructive commands.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - AI & Agents")]
    [Description("Natural-language intent command runner with destructive action confirmation gate")]
    public class ZAiCommandPalette : ControlBase
    {
        private readonly TextBox _queryBox;
        private readonly ListBox _resultsList;
        private readonly Panel _confirmBar;
        private readonly Label _confirmLabel;
        private readonly Button _confirmBtn;
        private readonly Button _cancelBtn;

        private readonly List<CommandItem> _commands = new List<CommandItem>();
        private List<AiCommandIntentMatch> _matches = new List<AiCommandIntentMatch>();
        private AiCommandIntentMatch? _pendingConfirmation;

        public event EventHandler<CommandItem>? CommandExecuted;
        public event EventHandler<AiCommandIntentMatch>? ConfirmationRequired;

        public ZAiCommandPalette()
        {
            Size = new Size(460, 320);
            MinimumSize = new Size(280, 180);

            _queryBox = new TextBox
            {
                Dock = DockStyle.Top,
                BorderStyle = BorderStyle.FixedSingle,
                Font = ZeroFontCache.Get("Segoe UI", 10.5f, FontStyle.Regular)
            };
            _queryBox.TextChanged += (s, e) => RefreshDeterministic();
            _queryBox.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    ExecuteSelected(confirmed: false);
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
            };

            _resultsList = new ListBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = 40,
                IntegralHeight = false
            };
            _resultsList.DrawItem += OnDrawResultItem;
            _resultsList.DoubleClick += (s, e) => ExecuteSelected(confirmed: false);

            _confirmLabel = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(8, 0, 4, 0),
                Font = ZeroFontCache.Get("Segoe UI", 8.75f, FontStyle.Bold)
            };

            _confirmBtn = new Button
            {
                Dock = DockStyle.Right,
                Width = 76,
                Text = "Confirm",
                FlatStyle = FlatStyle.Flat
            };
            _confirmBtn.Click += (s, e) =>
            {
                var pending = _pendingConfirmation;
                _pendingConfirmation = null;
                _confirmBar.Visible = false;
                if (pending != null)
                {
                    RunCommand(pending.Command);
                }
            };

            _cancelBtn = new Button
            {
                Dock = DockStyle.Right,
                Width = 68,
                Text = "Cancel",
                FlatStyle = FlatStyle.Flat
            };
            _cancelBtn.Click += (s, e) =>
            {
                _pendingConfirmation = null;
                _confirmBar.Visible = false;
            };

            _confirmBar = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 36,
                Visible = false
            };
            _confirmBar.Controls.Add(_confirmLabel);
            _confirmBar.Controls.Add(_cancelBtn);
            _confirmBar.Controls.Add(_confirmBtn);

            Controls.Add(_resultsList);
            Controls.Add(_confirmBar);
            Controls.Add(_queryBox);

            ApplyThemeColors();
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public IZeroAiClient? AiClient { get; set; }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public ZeroAiGuardrailPipeline? Guardrails { get; set; }

        [Browsable(false)]
        public IReadOnlyList<AiCommandIntentMatch> Matches => _matches;

        [Browsable(false)]
        public bool IsAwaitingConfirmation => _pendingConfirmation != null;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string QueryText
        {
            get => _queryBox.Text;
            set => _queryBox.Text = value ?? string.Empty;
        }

        public void SetCommands(IEnumerable<CommandItem>? commands)
        {
            _commands.Clear();
            if (commands != null)
            {
                _commands.AddRange(commands);
            }
            RefreshDeterministic();
        }

        public async Task<IReadOnlyList<AiCommandIntentMatch>> QueryAsync(string query, CancellationToken cancellationToken = default)
        {
            _queryBox.Text = query ?? string.Empty;
            _pendingConfirmation = null;
            _confirmBar.Visible = false;

            _matches = (await AiCommandIntentEngine.MatchAsync(query, _commands, AiClient, Guardrails, 12, cancellationToken)
                .ConfigureAwait(true)).ToList();
            BindMatches();
            return _matches;
        }

        public bool ExecuteSelected(bool confirmed = false)
        {
            int idx = _resultsList.SelectedIndex;
            if (idx < 0 || idx >= _matches.Count)
            {
                if (_matches.Count == 0) return false;
                idx = 0;
            }

            var match = _matches[idx];
            if (match.RequiresConfirmation && !confirmed)
            {
                _pendingConfirmation = match;
                _confirmLabel.Text = $"Confirm '{match.Command.Label}'?";
                _confirmBar.Visible = true;
                ConfirmationRequired?.Invoke(this, match);
                return false;
            }

            _pendingConfirmation = null;
            _confirmBar.Visible = false;
            RunCommand(match.Command);
            return true;
        }

        public static DialogResult ShowModal(
            IWin32Window? owner,
            IEnumerable<CommandItem> commands,
            IZeroAiClient? aiClient = null,
            string title = "AI Command Palette")
        {
            using var dialog = new Form
            {
                Text = title,
                StartPosition = owner != null ? FormStartPosition.CenterParent : FormStartPosition.CenterScreen,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                ClientSize = new Size(480, 340)
            };

            var palette = new ZAiCommandPalette
            {
                Dock = DockStyle.Fill,
                AiClient = aiClient
            };
            palette.SetCommands(commands);
            palette.CommandExecuted += (s, cmd) => dialog.DialogResult = DialogResult.OK;
            dialog.Controls.Add(palette);
            return owner != null ? dialog.ShowDialog(owner) : dialog.ShowDialog();
        }

        protected override void OnThemeChanged(ZeroSkin skin)
        {
            base.OnThemeChanged(skin);
            ApplyThemeColors();
        }

        private void ApplyThemeColors()
        {
            if (_queryBox == null || _resultsList == null || _confirmBar == null || IsDisposed) return;
            var p = ZeroTheme.Colors;
            BackColor = p.Surface;
            _queryBox.BackColor = p.SurfaceElevated;
            _queryBox.ForeColor = p.TextPrimary;
            _resultsList.BackColor = p.Surface;
            _resultsList.ForeColor = p.TextPrimary;
            _confirmBar.BackColor = p.SurfaceElevated;
            _confirmLabel.ForeColor = p.TextPrimary;
            _confirmBtn.BackColor = p.Danger;
            _confirmBtn.ForeColor = p.OnDanger;
            _cancelBtn.BackColor = p.Surface;
            _cancelBtn.ForeColor = p.TextPrimary;
            _resultsList.Invalidate();
        }

        private void RefreshDeterministic()
        {
            _matches = AiCommandIntentEngine.MatchDeterministic(_queryBox.Text, _commands, 12).ToList();
            BindMatches();
        }

        private void BindMatches()
        {
            _resultsList.Items.Clear();
            for (int i = 0; i < _matches.Count; i++)
            {
                _resultsList.Items.Add(_matches[i]);
            }
            if (_resultsList.Items.Count > 0)
            {
                _resultsList.SelectedIndex = 0;
            }
        }

        private void RunCommand(CommandItem cmd)
        {
            cmd.Execute?.Invoke();
            CommandExecuted?.Invoke(this, cmd);
        }

        private void OnDrawResultItem(object? sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= _matches.Count) return;
            var p = ZeroTheme.Colors;
            var match = _matches[e.Index];
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;

            using (var bg = new SolidBrush(selected ? p.SelectionBackground : p.Surface))
            {
                e.Graphics.FillRectangle(bg, e.Bounds);
            }

            var labelFont = ZeroFontCache.Get("Segoe UI", 9.25f, FontStyle.Bold);
            var subFont = ZeroFontCache.Get("Segoe UI", 8.0f, FontStyle.Regular);
            var labelRect = new Rectangle(e.Bounds.Left + 10, e.Bounds.Top + 4, e.Bounds.Width - 110, 18);
            var badgeRect = new Rectangle(e.Bounds.Right - 96, e.Bounds.Top + 4, 86, 18);
            var descRect = new Rectangle(e.Bounds.Left + 10, e.Bounds.Top + 22, e.Bounds.Width - 20, 14);

            TextRenderer.DrawText(e.Graphics, match.Command.Label, labelFont, labelRect, p.TextPrimary, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            string badge = match.RequiresConfirmation ? $"Confirm {(int)(match.Confidence * 100)}%" : $"{(int)(match.Confidence * 100)}%";
            TextRenderer.DrawText(e.Graphics, badge, subFont, badgeRect, match.RequiresConfirmation ? p.Warning : p.TextMuted, TextFormatFlags.Right | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(e.Graphics, match.Command.Description ?? match.Reason, subFont, descRect, p.TextSecondary, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }
}
