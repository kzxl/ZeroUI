using System;
using System.Linq;
using System.Reflection;
using Xunit;
using ZeroUI.Core.Industrial;
using WpfSevenSegment = ZeroUI.Wpf.Industrial.ZSevenSegment;
using WinFormsSevenSegment = ZeroUI.WinForms.Industrial.ZSevenSegment;

namespace ZeroUI.Desktop.Tests
{
    public class SevenSegmentParityTests
    {
        [Fact]
        public void BothPlatforms_ExposeHarmonizedStandardProperties()
        {
            var expectedProperties = new[]
            {
                "Value",
                "SegmentColor",
                "DimColor",
                "ColorPreset",
                "DigitCount",
                "SlantAngle",
                "LeadingZeroMode",
                "FrameStyle",
                "ShowGhostSegments",
                "ShowGlow",
                "BlinkColon",
                "Blink",
                "BlinkInterval",
                "Unit",
                "UnitColor"
            };

            var wfProps = typeof(WinFormsSevenSegment).GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Select(p => p.Name).ToHashSet();
            var wpfProps = typeof(WpfSevenSegment).GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Select(p => p.Name).ToHashSet();

            foreach (var prop in expectedProperties)
            {
                Assert.True(wfProps.Contains(prop), $"WinForms ZSevenSegment must expose property '{prop}'.");
                Assert.True(wpfProps.Contains(prop), $"WPF ZSevenSegment must expose property '{prop}'.");
            }
        }

        [Fact]
        public void DefaultPropertyValues_MatchBetweenWinFormsAndWpf()
        {
            StaTestRunner.Run(() =>
            {
                using var wf = new WinFormsSevenSegment();
                var wpf = new WpfSevenSegment();

                Assert.Equal(wf.Value, wpf.Value);
                Assert.Equal(wf.DigitCount, wpf.DigitCount);
                Assert.Equal((double)wf.SlantAngle, wpf.SlantAngle);
                Assert.Equal(wf.BlinkInterval, wpf.BlinkInterval);
                Assert.Equal((int)wf.LeadingZeroMode, (int)wpf.LeadingZeroMode);
                Assert.Equal((int)wf.FrameStyle, (int)wpf.FrameStyle);
                Assert.Equal(wf.ShowGhostSegments, wpf.ShowGhostSegments);
                Assert.Equal(wf.ShowGlow, wpf.ShowGlow);
                Assert.Equal(wf.BlinkColon, wpf.BlinkColon);
                Assert.Equal(wf.Blink, wpf.Blink);
                Assert.Equal(wf.Unit, wpf.Unit);
            });
        }

        [Fact]
        public void WpfSevenSegment_CanonicalProperties_RoundTripCleanly()
        {
            StaTestRunner.Run(() =>
            {
                var wpf = new WpfSevenSegment();

                wpf.Value = "8888";
                Assert.Equal("8888", wpf.Value);

                wpf.Unit = "RPM";
                Assert.Equal("RPM", wpf.Unit);

                var cyan = System.Windows.Media.Color.FromRgb(56, 189, 248);
                wpf.SegmentColor = cyan;
                Assert.Equal(cyan, wpf.SegmentColor);
            });
        }

        [Fact]
        public void CoreSevenSegmentState_DecodesAlphanumericPatternsCorrectly()
        {
            // Digits
            Assert.Equal(0x3F, SevenSegmentState.GetPattern('0'));
            Assert.Equal(0x06, SevenSegmentState.GetPattern('1'));
            Assert.Equal(0x7F, SevenSegmentState.GetPattern('8'));

            // Letters for SCADA telemetry
            Assert.Equal(0x79, SevenSegmentState.GetPattern('E')); // E
            Assert.Equal(0x50, SevenSegmentState.GetPattern('r')); // r
            Assert.Equal(0x40, SevenSegmentState.GetPattern('-')); // Dash
            Assert.Equal(0x00, SevenSegmentState.GetPattern(' ')); // Space

            // Value parsing with colons and decimals
            var parsed = SevenSegmentState.ParseValue("12:45.8", 6, LeadingZeroDisplayMode.Blank);
            Assert.True(parsed.Any(p => p.IsColon), "Colon item must be recognized.");
            Assert.True(parsed.Any(p => p.HasDecimal), "Decimal item must be recognized.");
        }
    }
}
