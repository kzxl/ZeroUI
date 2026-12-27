using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using ZeroUI.Core.Media;
using ZeroUI.WinForms.Base;
using ZeroUI.WinForms.Rendering;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.WinForms.Media
{
    /// <summary>
    /// Frame-surface and transport controller for video playback matching WPF <c>ZVideoPlayer</c> API surface (WinForms).
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Media")]
    [Description("Video playback frame surface and transport controls (play, pause, stop, seek, speed, volume)")]
    public class ZVideoPlayer : ControlBase
    {
        private Uri? _source;
        private MediaPlaybackState _playbackState = MediaPlaybackState.Stopped;
        private TimeSpan _position = TimeSpan.Zero;
        private TimeSpan _duration = TimeSpan.Zero;
        private double _volume = 0.8;
        private bool _isMuted;
        private double _speedRatio = 1.0;
        private bool _isLooping;
        private bool _autoPlay;
        private Image? _currentFrame;

        public event EventHandler<MediaPlaybackState>? PlaybackStateChanged;
        public event EventHandler<TimeSpan>? PositionChanged;

        public ZVideoPlayer()
        {
            Size = new Size(480, 300);
            MinimumSize = new Size(160, 110);
        }

        [Category("Media")]
        public Uri? Source { get => _source; set { _source = value; Invalidate(); } }

        [Browsable(false)]
        public MediaPlaybackState PlaybackState
        {
            get => _playbackState;
            set
            {
                if (_playbackState == value) return;
                _playbackState = value;
                PlaybackStateChanged?.Invoke(this, _playbackState);
                Invalidate();
            }
        }

        [Browsable(false)]
        public TimeSpan Position
        {
            get => _position;
            set
            {
                _position = value < TimeSpan.Zero ? TimeSpan.Zero : value;
                PositionChanged?.Invoke(this, _position);
                Invalidate();
            }
        }

        [Browsable(false)]
        public TimeSpan Duration { get => _duration; set { _duration = value < TimeSpan.Zero ? TimeSpan.Zero : value; Invalidate(); } }

        [Category("Media")]
        [DefaultValue(0.8d)]
        public double Volume { get => _volume; set { _volume = Math.Max(0.0, Math.Min(1.0, value)); Invalidate(); } }

        [Category("Media")]
        [DefaultValue(false)]
        public bool IsMuted { get => _isMuted; set { _isMuted = value; Invalidate(); } }

        [Category("Media")]
        [DefaultValue(1.0d)]
        public double SpeedRatio { get => _speedRatio; set { _speedRatio = Math.Max(0.1, Math.Min(8.0, value)); Invalidate(); } }

        [Category("Media")]
        [DefaultValue(false)]
        public bool IsLooping { get => _isLooping; set => _isLooping = value; }

        [Category("Media")]
        [DefaultValue(false)]
        public bool AutoPlay { get => _autoPlay; set => _autoPlay = value; }

        [Browsable(false)]
        public string TimecodeText => $"{_position:mm\\:ss} / {_duration:mm\\:ss}";

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Image? CurrentFrame { get => _currentFrame; set { _currentFrame = value; Invalidate(); } }

        public void Play() => PlaybackState = MediaPlaybackState.Playing;
        public void Pause() => PlaybackState = MediaPlaybackState.Paused;
        public void Stop() { PlaybackState = MediaPlaybackState.Stopped; Position = TimeSpan.Zero; }
        public void Seek(TimeSpan target) => Position = target;

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            var p = ZeroTheme.Colors;

            int barH = 32;
            var frameRect = new Rectangle(0, 0, Width, Math.Max(1, Height - barH));
            var barRect = new Rectangle(0, Math.Max(0, Height - barH), Width, barH);

            using (var frameBg = new SolidBrush(Color.Black))
            using (var barBg = new SolidBrush(p.SurfaceElevated))
            using (var border = new Pen(p.Border, 1f))
            {
                g.FillRectangle(frameBg, frameRect);
                if (_currentFrame != null)
                {
                    g.DrawImage(_currentFrame, frameRect);
                }
                else
                {
                    var labelFont = ZeroFontCache.Get("Segoe UI", 9.5f, FontStyle.Regular);
                    string placeholder = _source != null ? _source.ToString() : "No video source";
                    TextRenderer.DrawText(g, placeholder, labelFont, frameRect, Color.FromArgb(180, 220, 225, 235), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }

                g.FillRectangle(barBg, barRect);
                g.DrawLine(border, 0, barRect.Top, Width, barRect.Top);
                g.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
            }

            var metaFont = ZeroFontCache.Get("Consolas", 8.5f, FontStyle.Regular);
            TextRenderer.DrawText(g, $"{_playbackState}  |  {_speedRatio:0.##}x", metaFont, new Rectangle(10, barRect.Top, 160, barH), p.TextPrimary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, TimecodeText, metaFont, new Rectangle(Math.Max(10, Width - 130), barRect.Top, 120, barH), p.TextSecondary, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }
}
