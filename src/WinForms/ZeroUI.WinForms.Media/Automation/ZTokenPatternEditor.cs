using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using ZeroUI.WinForms.Base;
using ZeroUI.WinForms.Rendering;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Media
{
    public sealed class TokenChipItem
    {
        public string Token { get; set; } = string.Empty;
        public string SampleValue { get; set; } = string.Empty;
    }

    /// <summary>
    /// Filename/export token pattern composer with clickable token chips and live rendered preview (WinForms).
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Media")]
    [Description("Composes export filename patterns with token chips and live preview")]
    public class ZTokenPatternEditor : ControlBase
    {
        private readonly Label _label;
        private readonly TextBox _patternBox;
        private readonly Label _previewLabel;
        private readonly List<TokenChipItem> _tokens = new List<TokenChipItem>();
        private bool _showLabel = true;
        private bool _showPreview = true;
        private bool _readOnly;

        public event EventHandler<string>? PatternChanged;
        public event EventHandler? EditValueChanged;

        public ZTokenPatternEditor()
        {
            Size = new Size(360, 96);
            MinimumSize = new Size(180, 64);

            _label = new Label
            {
                Dock = DockStyle.Top,
                Height = 20,
                Text = "Filename Pattern",
                Font = ZeroFontCache.Get("Segoe UI", 8.5f, FontStyle.Bold)
            };

            _patternBox = new TextBox
            {
                Dock = DockStyle.Top,
                BorderStyle = BorderStyle.FixedSingle,
                Font = ZeroFontCache.Get("Consolas", 9.5f, FontStyle.Regular)
            };
            _patternBox.TextChanged += (s, e) =>
            {
                UpdatePreview();
                PatternChanged?.Invoke(this, _patternBox.Text);
                EditValueChanged?.Invoke(this, EventArgs.Empty);
            };

            _previewLabel = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = ZeroFontCache.Get("Segoe UI", 8.25f, FontStyle.Regular)
            };

            Controls.Add(_previewLabel);
            Controls.Add(_patternBox);
            Controls.Add(_label);

            ApplyThemeColors();
            UpdatePreview();
        }

        [Category("Appearance")]
        [DefaultValue("Filename Pattern")]
        public string LabelText { get => _label.Text; set => _label.Text = value ?? string.Empty; }

        [Category("Data")]
        public string Pattern { get => _patternBox.Text; set => _patternBox.Text = value ?? string.Empty; }

        [Category("Appearance")]
        [DefaultValue(true)]
        public bool ShowLabel { get => _showLabel; set { _showLabel = value; _label.Visible = value; } }

        [Category("Appearance")]
        [DefaultValue(true)]
        public bool ShowPreview { get => _showPreview; set { _showPreview = value; _previewLabel.Visible = value; } }

        [Category("Behavior")]
        [DefaultValue(false)]
        public bool ReadOnly { get => _readOnly; set { _readOnly = value; _patternBox.ReadOnly = value; } }

        [Browsable(false)]
        public IList<TokenChipItem> Tokens => _tokens;

        [Browsable(false)]
        public string PreviewText => _previewLabel.Text;

        public void InsertToken(string token)
        {
            if (_readOnly || string.IsNullOrEmpty(token)) return;
            _patternBox.Text += token;
        }

        public void UpdatePreview()
        {
            if (_previewLabel == null || _patternBox == null) return;
            string preview = _patternBox.Text ?? string.Empty;
            for (int i = 0; i < _tokens.Count; i++)
            {
                if (!string.IsNullOrEmpty(_tokens[i].Token))
                {
                    preview = preview.Replace(_tokens[i].Token, _tokens[i].SampleValue ?? string.Empty);
                }
            }
            _previewLabel.Text = preview;
        }

        protected override void OnThemeChanged(ZeroUI.Core.Theme.ZeroSkin skin)
        {
            base.OnThemeChanged(skin);
            ApplyThemeColors();
        }

        private void ApplyThemeColors()
        {
            if (_label == null || _patternBox == null || _previewLabel == null || IsDisposed) return;
            var p = ZeroTheme.Colors;
            BackColor = p.Surface;
            _label.ForeColor = p.TextSecondary;
            _patternBox.BackColor = p.SurfaceElevated;
            _patternBox.ForeColor = p.TextPrimary;
            _previewLabel.ForeColor = p.TextMuted;
        }
    }
}
