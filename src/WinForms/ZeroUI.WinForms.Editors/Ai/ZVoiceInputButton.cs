using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using ZeroUI.Core.Theme;
using ZeroUI.WinForms.Base;
using ZeroUI.WinForms.Rendering;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Editors
{
    /// <summary>
    /// Interaction mode for <see cref="ZVoiceInputButton"/>.
    /// </summary>
    public enum VoiceInputMode
    {
        Toggle,
        PushToTalk
    }

    /// <summary>
    /// Hands-free dictation trigger button with vector microphone glyph and live audio level meter.
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - AI & Agents")]
    [Description("Push-to-talk or toggle voice dictation button with audio level indicator")]
    public class ZVoiceInputButton : ControlBase
    {
        private bool _isListening;
        private float _audioLevel;
        private VoiceInputMode _mode = VoiceInputMode.Toggle;
        private string _labelText = "Voice";
        private string _listeningText = "Listening";
        private string _lastTranscript = string.Empty;
        private bool _isHovered;

        public event EventHandler<bool>? ListeningStateChanged;
        public event EventHandler<string>? TranscriptReceived;

        public ZVoiceInputButton()
        {
            Size = new Size(124, 34);
            MinimumSize = new Size(34, 28);
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        protected override bool DrawKeyboardFocusRing => true;

        [Category("Behavior")]
        [DefaultValue(VoiceInputMode.Toggle)]
        public VoiceInputMode Mode
        {
            get => _mode;
            set { _mode = value; Invalidate(); }
        }

        [Category("Appearance")]
        [DefaultValue("Voice")]
        public string LabelText
        {
            get => _labelText;
            set { _labelText = value ?? string.Empty; Invalidate(); }
        }

        [Category("Appearance")]
        [DefaultValue("Listening")]
        public string ListeningText
        {
            get => _listeningText;
            set { _listeningText = value ?? string.Empty; Invalidate(); }
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool IsListening
        {
            get => _isListening;
            set
            {
                if (_isListening == value) return;
                _isListening = value;
                if (!_isListening) _audioLevel = 0f;
                ListeningStateChanged?.Invoke(this, _isListening);
                Invalidate();
            }
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public float AudioLevel
        {
            get => _audioLevel;
            set
            {
                float clamped = Math.Max(0f, Math.Min(1f, value));
                if (Math.Abs(_audioLevel - clamped) < 0.001f) return;
                _audioLevel = clamped;
                Invalidate();
            }
        }

        [Browsable(false)]
        public string LastTranscript => _lastTranscript;

        public void StartListening() => IsListening = true;

        public void StopListening() => IsListening = false;

        public void ToggleListening() => IsListening = !_isListening;

        /// <summary>
        /// Submits recognized speech text and emits <see cref="TranscriptReceived"/>.
        /// </summary>
        public void SubmitTranscript(string transcript)
        {
            _lastTranscript = transcript ?? string.Empty;
            if (!string.IsNullOrEmpty(_lastTranscript))
            {
                TranscriptReceived?.Invoke(this, _lastTranscript);
            }
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _isHovered = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _isHovered = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || !Enabled) return;
            Focus();
            if (_mode == VoiceInputMode.PushToTalk)
            {
                StartListening();
            }
            else
            {
                ToggleListening();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_mode == VoiceInputMode.PushToTalk && e.Button == MouseButtons.Left && _isListening)
            {
                StopListening();
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if ((e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) && Enabled)
            {
                if (_mode == VoiceInputMode.PushToTalk) StartListening();
                else ToggleListening();
                e.Handled = true;
            }
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            base.OnKeyUp(e);
            if (_mode == VoiceInputMode.PushToTalk && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) && _isListening)
            {
                StopListening();
                e.Handled = true;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var palette = ZeroTheme.Colors;
            var rect = new Rectangle(1, 1, Math.Max(1, Width - 3), Math.Max(1, Height - 3));
            Color backColor = _isListening
                ? palette.Danger
                : (_isHovered ? palette.Hover : palette.SurfaceElevated);
            Color borderColor = _isListening ? palette.Danger : palette.Border;
            Color foreColor = _isListening ? palette.OnDanger : palette.TextPrimary;

            using (var path = PaintHelper.CreateRoundedRectangle(rect, 4))
            using (var bgBrush = new SolidBrush(backColor))
            using (var borderPen = new Pen(borderColor, 1f))
            {
                g.FillPath(bgBrush, path);
                g.DrawPath(borderPen, path);
            }

            // Draw level meter strip when listening
            if (_isListening && _audioLevel > 0.01f)
            {
                int barHeight = 3;
                int barWidth = (int)((rect.Width - 8) * _audioLevel);
                var meterRect = new Rectangle(rect.Left + 4, rect.Bottom - barHeight - 2, Math.Max(2, barWidth), barHeight);
                using var meterBrush = new SolidBrush(palette.OnDanger);
                g.FillRectangle(meterBrush, meterRect);
            }

            // Vector microphone glyph (16x16 centered vertically)
            int iconSize = 14;
            int iconX = rect.Width < 68 ? rect.Left + (rect.Width - iconSize) / 2 : rect.Left + 10;
            int iconY = rect.Top + (rect.Height - iconSize) / 2;
            DrawMicGlyph(g, new RectangleF(iconX, iconY, iconSize, iconSize), foreColor);

            if (rect.Width >= 68)
            {
                string text = _isListening ? _listeningText : _labelText;
                var font = ZeroFontCache.Get("Segoe UI", 9f, FontStyle.Regular);
                var textRect = new Rectangle(iconX + iconSize + 6, rect.Top, rect.Right - (iconX + iconSize + 12), rect.Height);
                TextRenderer.DrawText(
                    g,
                    text,
                    font,
                    textRect,
                    foreColor,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }

        private static void DrawMicGlyph(Graphics g, RectangleF r, Color color)
        {
            using var pen = new Pen(color, 1.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            float cx = r.Left + r.Width / 2f;
            float capW = r.Width * 0.36f;
            float capH = r.Height * 0.48f;
            g.DrawRectangle(pen, cx - capW / 2f, r.Top + 1f, capW, capH);
            g.DrawArc(pen, cx - r.Width * 0.32f, r.Top + r.Height * 0.16f, r.Width * 0.64f, r.Height * 0.56f, 0f, 180f);
            g.DrawLine(pen, cx, r.Top + r.Height * 0.72f, cx, r.Bottom - 1.5f);
            g.DrawLine(pen, cx - r.Width * 0.22f, r.Bottom - 1.5f, cx + r.Width * 0.22f, r.Bottom - 1.5f);
        }
    }
}
