using System;
using System.Windows.Media;
using Xunit;
using ZeroUI.Core.Icons;
using ZeroUI.Wpf.Icons;

namespace ZeroUI.Desktop.Tests
{
    public class Wave2VectorIconsDesktopTests
    {
        [Fact]
        public void ZeroWpfVectorIcons_GetGeometry_ReturnsFrozenNonEmptyGeometry_ForAllIconKeys()
        {
            StaTestRunner.Run(() =>
            {
                foreach (IconKey key in Enum.GetValues(typeof(IconKey)))
                {
                    Geometry geo = ZeroWpfVectorIcons.GetGeometry(key);
                    Assert.NotNull(geo);
                    Assert.True(geo.IsFrozen, $"Geometry for IconKey.{key} should be frozen.");
                    Assert.False(geo.Bounds.IsEmpty, $"Geometry bounds for IconKey.{key} should be non-empty.");
                }
            });
        }

        [Fact]
        public void ZeroWpfVectorIcons_CreateIcon_Returns16pxPathWithDynamicStroke()
        {
            StaTestRunner.Run(() =>
            {
                var path = ZeroWpfVectorIcons.CreateIcon(IconKey.Settings);
                Assert.Equal(16.0, path.Width);
                Assert.Equal(16.0, path.Height);
                Assert.NotNull(path.Data);
                Assert.False(path.IsHitTestVisible);
            });
        }

        [Fact]
        public void FlagshipControls_DefaultChrome_AvoidsEmojiLiterals()
        {
            StaTestRunner.Run(() =>
            {
                using var wfNav = new ZeroUI.WinForms.Navigation.ZSideNav();
                Assert.DoesNotContain("\u26A1", wfNav.BrandLogo);

                using var wfEmpty = new ZeroUI.WinForms.Feedback.ZEmptyState();
                Assert.False(wfEmpty.Glyph.Contains("\U0001F4ED"));

                var wpfNav = new ZeroUI.Wpf.Navigation.ZSideNav();
                Assert.DoesNotContain("\u26A1", wpfNav.BrandLogo);

                var wpfEmpty = new ZeroUI.Wpf.Feedback.ZEmptyState();
                Assert.False(wpfEmpty.Glyph.Contains("\U0001F4ED"));
            });
        }
    }
}
