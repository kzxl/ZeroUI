using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using ZeroUI.WinForms.Base;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Media
{
    /// <summary>
    /// Symmetrical peak/RMS audio waveform renderer with playhead scrub and selection range (WinForms).
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Media")]
    [Description("Displays normalized audio waveform peaks with interactive seek playhead")]
    public class ZAudioWaveform : ControlBase
    {
        private IReadOnlyList<float>? _waveformData;
        private double _progress;
        private double _selectionStart;
        private double _selectionEnd;
        private double _barWidth = 3.0;
        private double _barGap = 2.0;
        private bool _isSymmetrical = true;

        public event EventHandler<double>? SeekRequested;

        public ZAudioWaveform()
        {
            Size = new Size(360, 80);
            MinimumSize = new Size(80, 32);
            Cursor = Cursors.Hand;
        }

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public IReadOnlyList<float>? WaveformData { get => _waveformData; set { _waveformData = value; Invalidate(); } }

        [Category("Playback")]
        [DefaultValue(0.0d)]
        public double Progress { get => _progress; set { _progress = Math.Max(0.0, Math.Min(1.0, value)); Invalidate(); } }

        [Category("Playback")]
        [DefaultValue(0.0d)]
        public double SelectionStart { get => _selectionStart; set { _selectionStart = Math.Max(0.0, Math.Min(1.0, value)); Invalidate(); } }

        [Category("Playback")]
        [DefaultValue(0.0d)]
        public double SelectionEnd { get => _selectionEnd; set { _selectionEnd = Math.Max(0.0, Math.Min(1.0, value)); Invalidate(); } }

        [Category("Appearance")]
        [DefaultValue(3.0d)]
        public double BarWidth { get => _barWidth; set { _barWidth = Math.Max(1.0, value); Invalidate(); } }

        [Category("Appearance")]
        [DefaultValue(2.0d)]
        public double BarGap { get => _barGap; set { _barGap = Math.Max(0.0, value); Invalidate(); } }

        [Category("Appearance")]
        [DefaultValue(true)]
        public bool IsSymmetrical { get => _isSymmetrical; set { _isSymmetrical = value; Invalidate(); } }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || Width <= 0) return;
            double pos = Math.Max(0.0, Math.Min(1.0, e.X / (double)Width));
            Progress = pos;
            SeekRequested?.Invoke(this, pos);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            var p = ZeroTheme.Colors;

            using (var bg = new SolidBrush(p.Surface))
            using (var border = new Pen(p.Border, 1f))
            {
                g.FillRectangle(bg, 0, 0, Width - 1, Height - 1);
                g.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
            }

            if (_selectionEnd > _selectionStart)
            {
                int sx = (int)(_selectionStart * Width);
                int sw = Math.Max(1, (int)((_selectionEnd - _selectionStart) * Width));
                using var selBrush = new SolidBrush(Color.FromArgb(45, p.Primary));
                g.FillRectangle(selBrush, sx, 0, sw, Height);
            }

            if (_waveformData != null && _waveformData.Count > 0)
            {
                float step = (float)(_barWidth + _barGap);
                int barCount = Math.Max(1, (int)(Width / step));
                float midY = Height * 0.5f;
                using var activeBrush = new SolidBrush(p.Primary);
                using var idleBrush = new SolidBrush(p.TextMuted);

                for (int i = 0; i < barCount; i++)
                {
                    int srcIdx = Math.Min(_waveformData.Count - 1, (int)((i / (double)barCount) * _waveformData.Count));
                    float amp = Math.Max(0.04f, Math.Min(1f, Math.Abs(_waveformData[srcIdx])));
                    float x = i * step;
                    bool played = (i / (double)barCount) <= _progress;
                    var brush = played ? activeBrush : idleBrush;

                    if (_isSymmetrical)
                    {
                        float bh = amp * (Height - 8f);
                        g.FillRectangle(brush, x, midY - bh * 0.5f, (float)_barWidth, bh);
                    }
                    else
                    {
                        float bh = amp * (Height - 8f);
                        g.FillRectangle(brush, x, Height - 4f - bh, (float)_barWidth, bh);
                    }
                }
            }

            int px = (int)Math.Round(_progress * Width);
            using var headPen = new Pen(p.Danger, 1.5f);
            g.DrawLine(headPen, px, 0, px, Height);
        }
    }
}
