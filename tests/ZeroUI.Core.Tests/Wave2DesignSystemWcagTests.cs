using System.Linq;
using Xunit;
using ZeroUI.Core.Theme;

namespace ZeroUI.Core.Tests
{
    public class Wave2DesignSystemWcagTests
    {
        [Fact]
        public void AllBuiltInSkins_SatisfyWcag21AA_TextOnAllSurfaces()
        {
            var skins = ZeroSkinDefaults.GetAllDefaults().ToList();
            Assert.Equal(9, skins.Count);

            foreach (var skin in skins)
            {
                var t = skin.Tokens;
                foreach (var (fgName, fg) in new[] { ("TextPrimary", t.TextPrimary), ("TextSecondary", t.TextSecondary), ("TextMuted", t.TextMuted) })
                {
                    foreach (var (bgName, bg) in new[] { ("BgPrimary", t.BgPrimary), ("BgCard", t.BgCard), ("BgInput", t.BgInput) })
                    {
                        double ratio = ZeroColorUtils.GetContrastRatio(fg, bg);
                        Assert.True(ratio >= 4.5, $"{skin.Name}: {fgName} ({fg}) on {bgName} ({bg}) = {ratio:F2}:1 (< 4.5:1)");
                    }
                }

                double selRatio = ZeroColorUtils.GetContrastRatio(t.SelectionForeground, t.SelectionBackground);
                Assert.True(selRatio >= 4.5, $"{skin.Name}: SelectionForeground on SelectionBackground = {selRatio:F2}:1 (< 4.5:1)");
            }
        }

        [Fact]
        public void AllBuiltInSkins_SatisfyWcag21AA_OnAccentAndFocusRingTokens()
        {
            foreach (var skin in ZeroSkinDefaults.GetAllDefaults())
            {
                var t = skin.Tokens;
                Assert.False(string.IsNullOrEmpty(t.SurfaceElevated), $"{skin.Name}: SurfaceElevated missing");
                Assert.False(string.IsNullOrEmpty(t.Divider), $"{skin.Name}: Divider missing");
                Assert.False(string.IsNullOrEmpty(t.OverlayBackdrop), $"{skin.Name}: OverlayBackdrop missing");
                Assert.False(string.IsNullOrEmpty(t.FocusRing), $"{skin.Name}: FocusRing missing");

                foreach (var (name, fg, bg) in new[]
                {
                    ("OnPrimary", t.OnPrimary, t.PrimaryAccent),
                    ("OnSuccess", t.OnSuccess, t.Success),
                    ("OnWarning", t.OnWarning, t.Warning),
                    ("OnDanger", t.OnDanger, t.Danger),
                    ("OnInfo", t.OnInfo, t.Info),
                })
                {
                    double ratio = ZeroColorUtils.GetContrastRatio(fg, bg);
                    Assert.True(ratio >= 4.5, $"{skin.Name}: {name} ({fg}) on fill ({bg}) = {ratio:F2}:1 (< 4.5:1)");
                }

                foreach (var (bgName, bg) in new[] { ("BgCard", t.BgCard), ("BgInput", t.BgInput) })
                {
                    double focusRatio = ZeroColorUtils.GetContrastRatio(t.FocusRing, bg);
                    Assert.True(focusRatio >= 3.0, $"{skin.Name}: FocusRing ({t.FocusRing}) on {bgName} ({bg}) = {focusRatio:F2}:1 (< 3.0:1)");
                }
            }
        }

        [Fact]
        public void ZeroColorUtils_GetBestContrastTextColor_ChoosesHighestRatio()
        {
            string[] trickyBackgrounds = { "#0284C7", "#8B5CF6", "#16A34A", "#D97706", "#DC2626", "#4F46E5", "#11131F", "#FFFFFF" };
            foreach (string bg in trickyBackgrounds)
            {
                string chosen = ZeroColorUtils.GetBestContrastTextColor(bg);
                double chosenRatio = ZeroColorUtils.GetContrastRatio(chosen, bg);
                double otherRatio = ZeroColorUtils.GetContrastRatio(chosen == "#FFFFFF" ? "#0F172A" : "#FFFFFF", bg);
                Assert.True(chosenRatio >= otherRatio, $"bg={bg}: chosen={chosen} ({chosenRatio:F2}) < other ({otherRatio:F2})");
            }
        }

        [Fact]
        public void ZeroSkinBuilder_PopulatesAllExtendedTokensWithWcagContrast()
        {
            foreach (bool isDark in new[] { false, true })
            {
                var skin = ZeroSkinBuilder.FromSeedColor($"seed_{isDark}", "Seed", isDark, "#0EA5E9");
                var t = skin.Tokens;
                Assert.True(ZeroColorUtils.GetContrastRatio(t.TextMuted, t.BgInput) >= 4.5);
                Assert.True(ZeroColorUtils.GetContrastRatio(t.OnPrimary, t.PrimaryAccent) >= 4.5);
                Assert.True(ZeroColorUtils.GetContrastRatio(t.FocusRing, t.BgCard) >= 3.0);
                Assert.False(string.IsNullOrEmpty(t.SurfaceElevated));
                Assert.False(string.IsNullOrEmpty(t.Divider));
                Assert.False(string.IsNullOrEmpty(t.OverlayBackdrop));
            }
        }

        [Fact]
        public void ZeroDesignMetrics_Follows4pxGrid()
        {
            Assert.Equal(4, ZeroDesignMetrics.SpaceXS);
            Assert.Equal(8, ZeroDesignMetrics.SpaceSM);
            Assert.Equal(16, ZeroDesignMetrics.SpaceLG);
            Assert.Equal(16, ZeroDesignMetrics.IconStandard);
            Assert.True(ZeroDesignMetrics.RowHeightCompact < ZeroDesignMetrics.RowHeightNormal);
            Assert.True(ZeroDesignMetrics.RowHeightNormal < ZeroDesignMetrics.RowHeightComfortable);
        }
    }
}
