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
    public sealed class ExifTelemetryItem
    {
        public string Key { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
    }

    public sealed class GpsMapRequestedEventArgs : EventArgs
    {
        public GpsMapRequestedEventArgs(double latitude, double longitude)
        {
            Latitude = latitude;
            Longitude = longitude;
        }

        public double Latitude { get; }
        public double Longitude { get; }
    }

    /// <summary>
    /// Structured EXIF/camera telemetry metadata card (WinForms).
    /// </summary>
    [ToolboxItem(true)]
    [Category("ZeroUI - Media")]
    [Description("Displays camera metadata, exposure parameters, and optional GPS coordinates")]
    public class ZExifTelemetryCard : ControlBase
    {
        private readonly List<ExifTelemetryItem> _details = new List<ExifTelemetryItem>();
        private string _cameraModel = string.Empty;
        private string _lensModel = string.Empty;
        private string _captureDateTime = string.Empty;
        private bool _hasGps;
        private double? _gpsLatitude;
        private double? _gpsLongitude;
        private string _gpsText = string.Empty;

        public event EventHandler<GpsMapRequestedEventArgs>? GpsMapRequested;
        public event EventHandler? EditValueChanged;

        public ZExifTelemetryCard()
        {
            Size = new Size(280, 170);
            MinimumSize = new Size(160, 100);
        }

        [Category("Data")]
        public string CameraModel { get => _cameraModel; set { _cameraModel = value ?? string.Empty; Notify(); } }

        [Category("Data")]
        public string LensModel { get => _lensModel; set { _lensModel = value ?? string.Empty; Notify(); } }

        [Category("Data")]
        public string CaptureDateTime { get => _captureDateTime; set { _captureDateTime = value ?? string.Empty; Notify(); } }

        [Category("Data")]
        public bool HasGps { get => _hasGps; set { _hasGps = value; Invalidate(); } }

        [Category("Data")]
        public double? GpsLatitude { get => _gpsLatitude; set { _gpsLatitude = value; Invalidate(); } }

        [Category("Data")]
        public double? GpsLongitude { get => _gpsLongitude; set { _gpsLongitude = value; Invalidate(); } }

        [Category("Data")]
        public string GpsText { get => _gpsText; set { _gpsText = value ?? string.Empty; Invalidate(); } }

        [Browsable(false)]
        public IList<ExifTelemetryItem> Details => _details;

        public void RequestGpsMap()
        {
            if (_gpsLatitude.HasValue && _gpsLongitude.HasValue)
            {
                GpsMapRequested?.Invoke(this, new GpsMapRequestedEventArgs(_gpsLatitude.Value, _gpsLongitude.Value));
            }
        }

        private void Notify()
        {
            EditValueChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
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

            var titleFont = ZeroFontCache.Get("Segoe UI", 9f, FontStyle.Bold);
            var bodyFont = ZeroFontCache.Get("Segoe UI", 8.25f, FontStyle.Regular);
            int y = 8;
            TextRenderer.DrawText(g, string.IsNullOrEmpty(_cameraModel) ? "Camera Telemetry" : _cameraModel, titleFont, new Rectangle(10, y, Width - 20, 18), p.TextPrimary, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            y += 22;

            if (!string.IsNullOrEmpty(_lensModel))
            {
                TextRenderer.DrawText(g, _lensModel, bodyFont, new Rectangle(10, y, Width - 20, 16), p.TextSecondary, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                y += 18;
            }
            if (!string.IsNullOrEmpty(_captureDateTime))
            {
                TextRenderer.DrawText(g, _captureDateTime, bodyFont, new Rectangle(10, y, Width - 20, 16), p.TextMuted, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                y += 18;
            }
            if (_hasGps && !string.IsNullOrEmpty(_gpsText))
            {
                TextRenderer.DrawText(g, $"GPS: {_gpsText}", bodyFont, new Rectangle(10, y, Width - 20, 16), p.Info, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                y += 18;
            }

            for (int i = 0; i < _details.Count && y + 16 <= Height - 6; i++)
            {
                var d = _details[i];
                TextRenderer.DrawText(g, d.Key, bodyFont, new Rectangle(10, y, (Width - 24) / 2, 16), p.TextSecondary, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, d.Value, bodyFont, new Rectangle(Width / 2, y, (Width - 20) / 2, 16), p.TextPrimary, TextFormatFlags.Right | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                y += 17;
            }
        }
    }
}
