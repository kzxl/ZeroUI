using System;
using System.Drawing;
using System.Windows.Forms;
using Xunit;
using ZeroUI.Core.Media;
using ZeroUI.WinForms.Media;

namespace ZeroUI.Desktop.Tests
{
    public class Wave4WinFormsMediaGalleryAutomationTests
    {
        private static void SmokePaint(Control control)
        {
            using var bmp = new Bitmap(Math.Max(16, control.Width), Math.Max(16, control.Height));
            control.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
        }

        [Fact]
        public void WinForms_GalleryAutomationAndPlaybackControls_WorkAndPaint()
        {
            using var sample = new Bitmap(24, 24);
            using (var g = Graphics.FromImage(sample)) { g.Clear(Color.Teal); }

            using var cmp = new ZCompareViewer { BeforeSource = sample, AfterSource = sample, SplitPosition = 0.35 };
            Assert.Equal(0.35, cmp.SplitPosition, 3);
            SmokePaint(cmp);
            cmp.Mode = CompareViewMode.SideBySide;
            SmokePaint(cmp);
            cmp.Mode = CompareViewMode.FadeBlend;
            SmokePaint(cmp);

            using var strip = new ZFilmstripScroller();
            strip.AddItem(new FilmstripItemModel { Title = "Frame 1", Thumbnail = sample });
            strip.AddItem(new FilmstripItemModel { Title = "Frame 2", Thumbnail = sample });
            strip.SelectIndex(1);
            Assert.Equal("Frame 2", strip.ActiveItem?.Title);
            SmokePaint(strip);

            using var grid = new ZThumbnailGrid();
            grid.SetItems(new[]
            {
                new ThumbnailGridItemModel { Title = "A.png", Thumbnail = sample },
                new ThumbnailGridItemModel { Title = "B.png", Thumbnail = sample }
            });
            SmokePaint(grid);

            using var queue = new ZBatchTaskQueue();
            queue.AddTask(new BatchTaskItemModel { Name = "Export 01", Status = BatchTaskStatus.Completed, Progress = 100 });
            queue.AddTask(new BatchTaskItemModel { Name = "Export 02", Status = BatchTaskStatus.Running, Progress = 45 });
            SmokePaint(queue);
            queue.ClearCompleted();
            Assert.Single(queue.Tasks);

            using var exif = new ZExifTelemetryCard { CameraModel = "Z-Cam 50", LensModel = "35mm f/1.8", HasGps = true, GpsText = "10.77, 106.70" };
            exif.Details.Add(new ExifTelemetryItem { Key = "ISO", Value = "200" });
            SmokePaint(exif);

            using var history = new ZHistoryTimeline();
            history.AddStep("Load Image");
            history.AddStep("Curves");
            Assert.Equal(1, history.CurrentIndex);
            SmokePaint(history);

            using var tokens = new ZTokenPatternEditor();
            tokens.Tokens.Add(new TokenChipItem { Token = "{Date}", SampleValue = "2026-12-27" });
            tokens.Tokens.Add(new TokenChipItem { Token = "{Seq}", SampleValue = "001" });
            tokens.Pattern = "{Date}_frame_{Seq}.png";
            Assert.Equal("2026-12-27_frame_001.png", tokens.PreviewText);
            SmokePaint(tokens);

            using var wave = new ZAudioWaveform { WaveformData = new[] { 0.2f, 0.8f, 0.5f, 0.9f, 0.3f }, Progress = 0.4, SelectionStart = 0.2, SelectionEnd = 0.6 };
            SmokePaint(wave);

            using var player = new ZVideoPlayer { Source = new Uri("https://example.local/video.mp4"), Duration = TimeSpan.FromSeconds(120) };
            player.Play();
            Assert.Equal(MediaPlaybackState.Playing, player.PlaybackState);
            player.Seek(TimeSpan.FromSeconds(45));
            Assert.Equal("00:45 / 02:00", player.TimecodeText);
            SmokePaint(player);
        }
    }
}
