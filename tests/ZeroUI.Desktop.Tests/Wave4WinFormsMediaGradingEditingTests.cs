using System;
using System.Drawing;
using System.Windows.Forms;
using Xunit;
using ZeroUI.Core.Media;
using ZeroUI.WinForms.Media;

namespace ZeroUI.Desktop.Tests
{
    public class Wave4WinFormsMediaGradingEditingTests
    {
        private static void SmokePaint(Control control)
        {
            using var bmp = new Bitmap(Math.Max(16, control.Width), Math.Max(16, control.Height));
            control.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
        }

        [Fact]
        public void SharedCurveMath_MatchesWpfFacade()
        {
            var pts = new[] { (0f, 0f), (0.25f, 0.4f), (0.75f, 0.65f), (1f, 1f) };
            var coreLut = ZeroUI.Core.Media.CurveMath.BuildLut(pts);
            var wpfLut = ZeroUI.Wpf.Media.CurveMath.BuildLut(pts);
            Assert.Equal(coreLut.Length, wpfLut.Length);
            Assert.Equal(coreLut[128], wpfLut[128], 5);
        }

        [Fact]
        public void WinForms_GradingEditingAndInspectionControls_WorkAndPaint()
        {
            using var wheel = new ZColorWheel();
            wheel.SetHueSaturation(120f, 0.8f);
            Assert.Equal(120f, wheel.Hue, 1);
            SmokePaint(wheel);

            using var curve = new ZCurveEditor();
            Assert.True(curve.IsIdentity);
            curve.CurveData = "0,0;0.5,0.7;1,1";
            Assert.False(curve.IsIdentity);
            Assert.Equal(256, curve.Lut.Length);
            SmokePaint(curve);

            using var sampleBmp = new Bitmap(32, 32);
            using (var g = Graphics.FromImage(sampleBmp))
            {
                g.Clear(Color.CornflowerBlue);
            }

            using var palette = new ZDominantPalette();
            palette.ExtractFromBitmap(sampleBmp, 4);
            Assert.NotEmpty(palette.Swatches);
            SmokePaint(palette);

            using var hist = new ZHistogramScope();
            hist.ComputeFromBitmap(sampleBmp);
            Assert.NotNull(hist.LumaChannel);
            SmokePaint(hist);

            using var crop = new ZCropBox();
            crop.CropRect = new RectangleF(0.2f, 0.2f, 0.6f, 0.6f);
            Assert.Equal(0.6f, crop.CropRect.Width, 3);
            SmokePaint(crop);

            using var mask = new ZMaskGizmoOverlay();
            mask.GizmoType = MaskGizmoType.Linear;
            mask.Feather = 0.7;
            SmokePaint(mask);

            using var mini = new ZMiniMapNavigator { ImageSource = sampleBmp };
            mini.ViewportRect = new RectangleF(0.1f, 0.1f, 0.5f, 0.5f);
            SmokePaint(mini);

            using var wm = new ZWatermarkOverlay { WatermarkText = "INTERNAL", Placement = WatermarkPlacement.DiagonalTiled };
            SmokePaint(wm);

            using var ann = new ZAnnotationCanvas();
            ann.AddAnnotation(new VisualAnnotationItem { StartPoint = new PointF(10, 10), EndPoint = new PointF(60, 60), Label = "Scratch" });
            Assert.Single(ann.Annotations);
            Assert.True(ann.Undo());
            Assert.Empty(ann.Annotations);
            Assert.True(ann.Redo());
            Assert.Single(ann.Annotations);
            SmokePaint(ann);

            using var ruler = new ZMeasurementRuler { CalibrationFactor = 0.5, Unit = MeasurementUnit.Millimeter };
            ruler.SetEndpoints(new PointF(0, 0), new PointF(100, 0));
            Assert.Equal(50.0, ruler.MeasuredValue, 2);
            Assert.Contains("mm", ruler.FormattedResult);
            SmokePaint(ruler);
        }
    }
}
