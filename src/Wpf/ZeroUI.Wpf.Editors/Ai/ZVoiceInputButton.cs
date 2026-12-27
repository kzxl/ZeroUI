using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using ZeroUI.Wpf.Base;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Wpf.Editors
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
    /// Hands-free dictation trigger button with vector microphone glyph and live audio level meter (WPF).
    /// </summary>
    public class ZVoiceInputButton : WpfControlBase
    {
        private readonly Border _root;
        private readonly Path _micPath;
        private readonly TextBlock _label;
        private readonly Border _levelMeter;

        private bool _isListening;
        private float _audioLevel;
        private VoiceInputMode _mode = VoiceInputMode.Toggle;
        private string _labelText = "Voice";
        private string _listeningText = "Listening";
        private string _lastTranscript = string.Empty;

        public event EventHandler<bool>? ListeningStateChanged;
        public event EventHandler<string>? TranscriptReceived;

        public ZVoiceInputButton()
        {
            MinWidth = 36;
            MinHeight = 28;
            Cursor = Cursors.Hand;
            Focusable = true;

            _micPath = new Path
            {
                Width = 14,
                Height = 14,
                Stretch = Stretch.Uniform,
                Data = Geometry.Parse("M8,1.5 C6.6,1.5 5.5,2.6 5.5,4 L5.5,8 C5.5,9.4 6.6,10.5 8,10.5 C9.4,10.5 10.5,9.4 10.5,8 L10.5,4 C10.5,2.6 9.4,1.5 8,1.5 Z M3.5,8 C3.5,10.5 5.5,12.5 8,12.5 C10.5,12.5 12.5,10.5 12.5,8 M8,12.5 L8,14.5 M5.5,14.5 L10.5,14.5"),
                StrokeThickness = 1.4,
                VerticalAlignment = VerticalAlignment.Center
            };

            _label = new TextBlock
            {
                Text = _labelText,
                FontSize = 12,
                Margin = new Thickness(6, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center
            };

            var row = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            row.Children.Add(_micPath);
            row.Children.Add(_label);

            _levelMeter = new Border
            {
                Height = 3,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Bottom,
                Visibility = Visibility.Collapsed
            };

            var grid = new Grid();
            grid.Children.Add(row);
            grid.Children.Add(_levelMeter);

            _root = new Border
            {
                CornerRadius = new CornerRadius(4),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 4, 10, 4),
                Child = grid
            };

            AddVisualChild(_root);
            AddLogicalChild(_root);

            MouseLeftButtonDown += (s, e) =>
            {
                Focus();
                if (_mode == VoiceInputMode.PushToTalk) StartListening();
                else ToggleListening();
                e.Handled = true;
            };
            MouseLeftButtonUp += (s, e) =>
            {
                if (_mode == VoiceInputMode.PushToTalk && _isListening)
                {
                    StopListening();
                    e.Handled = true;
                }
            };
            KeyDown += (s, e) =>
            {
                if (e.Key == Key.Space || e.Key == Key.Enter)
                {
                    if (_mode == VoiceInputMode.PushToTalk) StartListening();
                    else ToggleListening();
                    e.Handled = true;
                }
            };
            KeyUp += (s, e) =>
            {
                if (_mode == VoiceInputMode.PushToTalk && (e.Key == Key.Space || e.Key == Key.Enter) && _isListening)
                {
                    StopListening();
                    e.Handled = true;
                }
            };

            ApplyTheme();
        }

        public VoiceInputMode Mode
        {
            get => _mode;
            set => _mode = value;
        }

        public string LabelText
        {
            get => _labelText;
            set { _labelText = value ?? string.Empty; ApplyTheme(); }
        }

        public string ListeningText
        {
            get => _listeningText;
            set { _listeningText = value ?? string.Empty; ApplyTheme(); }
        }

        public bool IsListening
        {
            get => _isListening;
            set
            {
                if (_isListening == value) return;
                _isListening = value;
                if (!_isListening) _audioLevel = 0f;
                ListeningStateChanged?.Invoke(this, _isListening);
                ApplyTheme();
            }
        }

        public float AudioLevel
        {
            get => _audioLevel;
            set
            {
                _audioLevel = Math.Max(0f, Math.Min(1f, value));
                UpdateLevelMeter();
            }
        }

        public string LastTranscript => _lastTranscript;

        public void StartListening() => IsListening = true;
        public void StopListening() => IsListening = false;
        public void ToggleListening() => IsListening = !_isListening;

        public void SubmitTranscript(string transcript)
        {
            _lastTranscript = transcript ?? string.Empty;
            if (!string.IsNullOrEmpty(_lastTranscript))
            {
                TranscriptReceived?.Invoke(this, _lastTranscript);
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
            _root.Background = _isListening ? ZeroWpfTheme.DangerAccent : ZeroWpfTheme.BgCard;
            _root.BorderBrush = _isListening ? ZeroWpfTheme.DangerAccent : ZeroWpfTheme.BorderDefault;
            var fg = _isListening ? ZeroWpfTheme.OnDanger : ZeroWpfTheme.TextPrimary;
            _micPath.Stroke = fg;
            _label.Foreground = fg;
            _label.Text = _isListening ? _listeningText : _labelText;
            _levelMeter.Background = ZeroWpfTheme.OnDanger;
            UpdateLevelMeter();
        }

        private void UpdateLevelMeter()
        {
            if (_isListening && _audioLevel > 0.01f)
            {
                _levelMeter.Visibility = Visibility.Visible;
                _levelMeter.Width = Math.Max(4, Math.Max(20, ActualWidth - 20) * _audioLevel);
            }
            else
            {
                _levelMeter.Visibility = Visibility.Collapsed;
            }
        }

        protected override int VisualChildrenCount => 1;
        protected override Visual GetVisualChild(int index) => index == 0 ? _root : throw new ArgumentOutOfRangeException(nameof(index));
        protected override Size MeasureOverride(Size constraint) { _root.Measure(constraint); return _root.DesiredSize; }
        protected override Size ArrangeOverride(Size arrangeBounds) { _root.Arrange(new Rect(arrangeBounds)); UpdateLevelMeter(); return arrangeBounds; }
    }
}
