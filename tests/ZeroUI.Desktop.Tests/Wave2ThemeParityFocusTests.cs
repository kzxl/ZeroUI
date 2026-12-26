using System.Drawing;
using System.Windows.Media;
using Xunit;
using ZeroUI.Core.Theme;
using ZeroUI.WinForms.Base;
using ZeroUI.WinForms.Theme;
using ZeroUI.Wpf.Editors;
using ZeroUI.Wpf.Theme;
using Color = System.Drawing.Color;

namespace ZeroUI.Desktop.Tests
{
    public class Wave2ThemeParityFocusTests
    {
        private sealed class CountingControl : ControlBase
        {
            public int ThemeChangedCalls { get; private set; }
            protected override void OnThemeChanged(ZeroSkin skin)
            {
                base.OnThemeChanged(skin);
                ThemeChangedCalls++;
            }
        }

        [Fact]
        public void WinFormsAndWpf_ExposeFullParityTokens_MatchingCoreSkin()
        {
            StaTestRunner.Run(() =>
            {
                var original = ZeroSkinManager.CurrentSkin;
                try
                {
                    foreach (var skin in ZeroSkinDefaults.GetAllDefaults())
                    {
                        ZeroSkinManager.ApplySkin(skin);
                        var wf = ZeroTheme.Palette;
                        var t = skin.Tokens;

                        AssertColorMatches(t.BgPrimary, wf.BgPrimary);
                        AssertColorMatches(t.BgCard, wf.BgCard);
                        AssertColorMatches(t.BgInput, wf.BgInput);
                        AssertColorMatches(t.BgActive, wf.BgActive);
                        AssertColorMatches(t.BgDisabled, wf.BgDisabled);
                        AssertColorMatches(t.BorderSubtle, wf.BorderSubtle);
                        AssertColorMatches(t.BorderFocus, wf.BorderFocus);
                        AssertColorMatches(t.FocusRing, wf.FocusRing);
                        AssertColorMatches(t.TextMuted, wf.TextMuted);
                        AssertColorMatches(t.SecondaryAccent, wf.SecondaryAccent);
                        AssertColorMatches(t.SelectionBackground, wf.SelectionBackground);
                        AssertColorMatches(t.SelectionForeground, wf.SelectionForeground);
                        AssertColorMatches(t.SurfaceElevated, wf.SurfaceElevated);
                        AssertColorMatches(t.Divider, wf.Divider);
                        AssertColorMatches(t.OnPrimary, wf.OnPrimary);
                        AssertColorMatches(t.OnSuccess, wf.OnSuccess);
                        AssertColorMatches(t.OnWarning, wf.OnWarning);
                        AssertColorMatches(t.OnDanger, wf.OnDanger);
                        AssertColorMatches(t.OnInfo, wf.OnInfo);

                        var wp = ZeroWpfTheme.PrimaryAccent.Color;
                        string wpHex = $"#{wp.R:X2}{wp.G:X2}{wp.B:X2}";
                        AssertBrushMatches(ZeroColorUtils.GetBestContrastTextColor(wpHex), ZeroWpfTheme.OnPrimary);
                        AssertBrushMatches(t.OnSuccess, ZeroWpfTheme.OnSuccess);
                        AssertBrushMatches(t.OnWarning, ZeroWpfTheme.OnWarning);
                        AssertBrushMatches(t.OnDanger, ZeroWpfTheme.OnDanger);
                        AssertBrushMatches(t.OnInfo, ZeroWpfTheme.OnInfo);
                        AssertBrushMatches(t.SurfaceElevated, ZeroWpfTheme.SurfaceElevated);
                        AssertBrushMatches(t.FocusRing, ZeroWpfTheme.FocusRing);
                        AssertBrushMatches(t.Divider, ZeroWpfTheme.Divider);
                        Assert.NotNull(ZeroWpfTheme.OverlayBackdrop);
                    }
                }
                finally
                {
                    ZeroSkinManager.ApplySkin(original);
                }
            });
        }

        [Fact]
        public void ControlBase_FiresOnThemeChanged_ExactlyOncePerSkinSwitch()
        {
            StaTestRunner.Run(() =>
            {
                var original = ZeroSkinManager.CurrentSkin;
                using var ctrl = new CountingControl();
                try
                {
                    ZeroSkinManager.ApplySkin(ZeroSkinDefaults.CleanLight);
                    int baseline = ctrl.ThemeChangedCalls;

                    ZeroSkinManager.ApplySkin(ZeroSkinDefaults.ObsidianDark);
                    Assert.Equal(baseline + 1, ctrl.ThemeChangedCalls);

                    ZeroSkinManager.ApplySkin(ZeroSkinDefaults.NordicFrost);
                    Assert.Equal(baseline + 2, ctrl.ThemeChangedCalls);
                }
                finally
                {
                    ZeroSkinManager.ApplySkin(original);
                }
            });
        }

        [Fact]
        public void WpfZButton_UsesHighContrastOnAccentForeground_AcrossAll9Skins()
        {
            StaTestRunner.Run(() =>
            {
                var original = ZeroSkinManager.CurrentSkin;
                try
                {
                    var btn = new ZeroUI.Wpf.Editors.ZButton();
                    foreach (var skin in ZeroSkinDefaults.GetAllDefaults())
                    {
                        ZeroSkinManager.ApplySkin(skin);
                        foreach (var variant in new[] { ButtonVariant.Primary, ButtonVariant.Success, ButtonVariant.Danger })
                        {
                            btn.Variant = variant;
                            var bg = ((SolidColorBrush)btn.Background).Color;
                            var fg = ((SolidColorBrush)btn.Foreground).Color;
                            string bgHex = $"#{bg.R:X2}{bg.G:X2}{bg.B:X2}";
                            string fgHex = $"#{fg.R:X2}{fg.G:X2}{fg.B:X2}";
                            double ratio = ZeroColorUtils.GetContrastRatio(fgHex, bgHex);
                            Assert.True(ratio >= 4.5, $"{skin.Name} {variant}: fg={fgHex} on bg={bgHex} = {ratio:F2}:1 (< 4.5:1)");
                        }
                    }
                }
                finally
                {
                    ZeroSkinManager.ApplySkin(original);
                }
            });
        }

        private static void AssertColorMatches(string hex, Color actual)
        {
            var expected = ZeroColorUtils.ParseHex(hex);
            Assert.Equal(expected.R, actual.R);
            Assert.Equal(expected.G, actual.G);
            Assert.Equal(expected.B, actual.B);
        }

        private static void AssertBrushMatches(string hex, SolidColorBrush actual)
        {
            var expected = ZeroColorUtils.ParseHex(hex);
            Assert.Equal(expected.R, actual.Color.R);
            Assert.Equal(expected.G, actual.Color.G);
            Assert.Equal(expected.B, actual.Color.B);
        }
    }
}
