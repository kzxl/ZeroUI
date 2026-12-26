using System;
using Xunit;
using ZeroUI.Core.Icons;

namespace ZeroUI.Core.Tests
{
    public class Wave2SvgPathsTests
    {
        [Fact]
        public void ZeroSvgPaths_HasNonEmptyNormalizedPath_ForEveryIconKey()
        {
            foreach (IconKey key in Enum.GetValues(typeof(IconKey)))
            {
                Assert.True(ZeroSvgPaths.TryGetPath(key, out string path), $"Missing SVG path for IconKey.{key}");
                Assert.False(string.IsNullOrWhiteSpace(path), $"Empty SVG path for IconKey.{key}");
                Assert.StartsWith("M", path.Trim());
            }
        }

        [Fact]
        public void MenuIcons_TryGetIconKey_ResolvesCoreActions()
        {
            Assert.True(MenuIcons.TryGetIconKey(MenuIcons.Add, out var addKey));
            Assert.Equal(IconKey.Add, addKey);

            Assert.True(MenuIcons.TryGetIconKey(MenuIcons.Search, out var searchKey));
            Assert.Equal(IconKey.Search, searchKey);

            Assert.True(MenuIcons.TryGetIconKey(MenuIcons.Warning, out var warnKey));
            Assert.Equal(IconKey.Warning, warnKey);

            Assert.True(MenuIcons.TryGetIconKey(MenuIcons.Close, out var closeKey));
            Assert.Equal(IconKey.Close, closeKey);

            Assert.False(MenuIcons.TryGetIconKey("plain text", out _));
        }
    }
}
