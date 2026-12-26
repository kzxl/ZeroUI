using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using Xunit;
using ZeroUI.Core.Common;
using ZeroUI.Core.Data;
using ZeroUI.WinForms.Base;
using ZeroUI.WinForms.DataGrid;
using ZeroUI.WinForms.Editors;
using ZeroUI.WinForms.Navigation;
using ZeroUI.WinForms.Rendering;
using ZeroUI.WinForms.Theme;

namespace ZeroUI.Desktop.Tests
{
    /// <summary>
    /// Deterministic regression tests for the Wave 1 WinForms performance and visual-consistency work:
    /// summary caching, DIB backing-store rounding, the bounded font cache, theme synchronization,
    /// button interaction states, side navigation font scaling, Master-Detail row lookup and cell merging.
    /// </summary>
    public class WinFormsWave1PerfVisualTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;

        /// <summary>Single-column-per-array virtual source that counts every cell read.</summary>
        private sealed class CountingSource : IZeroVirtualSource
        {
            private readonly string[][] _columns;

            public CountingSource(params string[][] columns)
            {
                _columns = columns;
            }

            public int Reads { get; private set; }
            public Dictionary<int, int> ReadsByColumn { get; } = new Dictionary<int, int>();

            public int TotalRowCount => _columns.Length == 0 ? 0 : _columns[0].Length;
            public int TotalColumnCount => _columns.Length;

            public void GetCellValue(int rowIndex, int columnIndex, ref CellValueBuffer buffer)
            {
                Reads++;
                ReadsByColumn.TryGetValue(columnIndex, out int count);
                ReadsByColumn[columnIndex] = count + 1;
                buffer.Text = _columns[columnIndex][rowIndex].AsSpan();
            }

            public void ResetCounters()
            {
                Reads = 0;
                ReadsByColumn.Clear();
            }
        }

        private sealed class ProbeButton : ZButton
        {
            public void Enter() => OnMouseEnter(EventArgs.Empty);
            public void Leave() => OnMouseLeave(EventArgs.Empty);
            public void Down() => OnMouseDown(new MouseEventArgs(MouseButtons.Left, 1, 4, 4, 0));
            public void Up() => OnMouseUp(new MouseEventArgs(MouseButtons.Left, 1, 4, 4, 0));

            public (Color Back, Color Fore, Color Border) Colors()
            {
                MethodInfo method = typeof(ZButton).GetMethod("GetColors", PrivateInstance)!;
                return ((Color, Color, Color))method.Invoke(this, null)!;
            }
        }

        private static T GetPrivateField<T>(object target, string name, Type? declaringType = null)
        {
            FieldInfo field = (declaringType ?? target.GetType()).GetField(name, PrivateInstance)
                ?? throw new InvalidOperationException("Field not found: " + name);
            return (T)field.GetValue(target)!;
        }

        private static void WithThemeMode(ZeroThemeMode mode, Action action)
        {
            ZeroThemeMode original = ZeroTheme.CurrentMode;
            try
            {
                ZeroTheme.CurrentMode = mode == ZeroThemeMode.Dark ? ZeroThemeMode.Light : ZeroThemeMode.Dark;
                ZeroTheme.CurrentMode = mode;
                action();
            }
            finally
            {
                ZeroTheme.CurrentMode = original;
            }
        }

        // ------------------------------------------------------------------
        // Summary footer cache
        // ------------------------------------------------------------------

        [Fact]
        public void Summary_SyncPath_ShouldClearDirtyFlagAndServeCachedValue()
        {
            StaTestRunner.Run(() =>
            {
                var source = new CountingSource(new[] { "1,000", "2", "3.5", "n/a" });
                using var grid = new ZGrid();
                grid.Columns.Add(new ZeroColumn("Amount", "Amount") { Summary = SummaryType.Sum, SummaryFormat = "{0}" });
                grid.DataSource = source;

                Assert.True(GetPrivateField<bool>(grid, "_summariesDirty"));

                source.ResetCounters();
                string first = grid.GetColumnSummaryText(0);
                Assert.Equal("1005.5", first);
                Assert.False(GetPrivateField<bool>(grid, "_summariesDirty"));
                Assert.Equal(4, source.Reads);

                source.ResetCounters();
                string second = grid.GetColumnSummaryText(0);
                Assert.Equal(first, second);
                Assert.Equal(0, source.Reads);

                grid.InvalidateSummaries();
                Assert.True(GetPrivateField<bool>(grid, "_summariesDirty"));
                Assert.Equal("1005.5", grid.GetColumnSummaryText(0));
                Assert.False(GetPrivateField<bool>(grid, "_summariesDirty"));
            });
        }

        [Fact]
        public void Summary_CleanFlag_ShouldStillComputeUncachedColumns()
        {
            StaTestRunner.Run(() =>
            {
                var source = new CountingSource(new[] { "1", "2", "3" }, new[] { "10", "20", "30" });
                using var grid = new ZGrid();
                grid.Columns.Add(new ZeroColumn("A", "A") { Summary = SummaryType.Sum, SummaryFormat = "{0}" });
                grid.Columns.Add(new ZeroColumn("B", "B") { Summary = SummaryType.Max, SummaryFormat = "{0}" });
                grid.DataSource = source;

                Assert.Equal("6", grid.GetColumnSummaryText(0));
                Assert.False(GetPrivateField<bool>(grid, "_summariesDirty"));
                Assert.Equal("30", grid.GetColumnSummaryText(1));
            });
        }

        [Fact]
        public void AutoFilter_PreParsedCriteria_ShouldMatchNumericAndTextQueries()
        {
            StaTestRunner.Run(() =>
            {
                var source = new CountingSource(new[] { "1,000", "2", "3.5", "$5", "abc", "1" });
                using var grid = new ZGrid();
                grid.Columns.Add(new ZeroColumn("Value", "Value"));
                grid.DataSource = source;

                grid.SetColumnFilter(0, ">= 2");
                Assert.Equal(4, grid.VisualRowCount);

                grid.SetColumnFilter(0, "<2");
                Assert.Equal(1, grid.VisualRowCount);

                grid.SetColumnFilter(0, "AB");
                Assert.Equal(1, grid.VisualRowCount);

                grid.ClearAllColumnFilters();
                Assert.Equal(6, grid.VisualRowCount);
            });
        }

        // ------------------------------------------------------------------
        // DIB backing store
        // ------------------------------------------------------------------

        [Fact]
        public void MemoryDib_ShouldRoundTo256AndShrinkOversizedBackingStore()
        {
            StaTestRunner.Run(() =>
            {
                using var dib = new MemoryDIBSection();

                dib.EnsureSize(1000, 600, IntPtr.Zero);
                Assert.NotEqual(IntPtr.Zero, dib.Handle);
                Assert.Equal(1024, dib.Width);
                Assert.Equal(768, dib.Height);

                // Slightly smaller request reuses the existing surface.
                dib.EnsureSize(900, 500, IntPtr.Zero);
                Assert.Equal(1024, dib.Width);
                Assert.Equal(768, dib.Height);

                // A much smaller request releases the oversized surface.
                dib.EnsureSize(100, 100, IntPtr.Zero);
                Assert.Equal(256, dib.Width);
                Assert.Equal(256, dib.Height);

                dib.EnsureSize(257, 1, IntPtr.Zero);
                Assert.Equal(512, dib.Width);
                Assert.Equal(256, dib.Height);

                Assert.Equal(IntPtr.Zero, dib.SelectedFont);
                dib.DeselectFont();
                Assert.Equal(IntPtr.Zero, dib.SelectedFont);
            });
        }

        [Fact]
        public void MemoryDib_DeselectFont_ShouldReleaseSelection()
        {
            StaTestRunner.Run(() =>
            {
                using var dib = new MemoryDIBSection();
                using var font = new Font("Segoe UI", 9f);
                dib.EnsureSize(64, 64, IntPtr.Zero);

                IntPtr hFont = font.ToHfont();
                try
                {
                    dib.SelectFont(hFont);
                    Assert.Equal(hFont, dib.SelectedFont);

                    dib.DeselectFont();
                    Assert.Equal(IntPtr.Zero, dib.SelectedFont);

                    // Re-selecting after a deselect must work again.
                    dib.SelectFont(hFont);
                    Assert.Equal(hFont, dib.SelectedFont);
                    dib.DeselectFont();
                }
                finally
                {
                    DeleteObject(hFont);
                }
            });
        }

        [System.Runtime.InteropServices.DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr hObject);

        // ------------------------------------------------------------------
        // Font cache
        // ------------------------------------------------------------------

        [Fact]
        public void FontCache_ShouldResolveFamilyNamesCaseInsensitively()
        {
            StaTestRunner.Run(() =>
            {
                Font lower = ZeroFontCache.Get("segoe ui", 10.25f, FontStyle.Italic);
                Font upper = ZeroFontCache.Get("SEGOE UI", 10.25f, FontStyle.Italic);
                Assert.Same(lower, upper);
            });
        }

        [Fact]
        public void FontCache_ShouldBoundEntriesWithLeastRecentlyUsedEviction()
        {
            StaTestRunner.Run(() =>
            {
                int originalCapacity = ZeroFontCache.Capacity;
                try
                {
                    ZeroFontCache.Capacity = 3;
                    Font a = ZeroFontCache.Get("Segoe UI", 21.5f);
                    Font b = ZeroFontCache.Get("Segoe UI", 22.5f);
                    Font c = ZeroFontCache.Get("Segoe UI", 23.5f);

                    // Touch "a" so "b" becomes the least recently used entry.
                    Assert.Same(a, ZeroFontCache.Get("Segoe UI", 21.5f));

                    Font d = ZeroFontCache.Get("Segoe UI", 24.5f);
                    Assert.True(ZeroFontCache.Count <= 3);

                    Assert.Same(a, ZeroFontCache.Get("Segoe UI", 21.5f));
                    Assert.Same(d, ZeroFontCache.Get("Segoe UI", 24.5f));
                    Assert.NotSame(b, ZeroFontCache.Get("Segoe UI", 22.5f));

                    // Evicted fonts are detached, not disposed, because consumers may still hold them.
                    Assert.True(b.Height > 0);
                    Assert.True(c.Height > 0);
                }
                finally
                {
                    ZeroFontCache.Capacity = originalCapacity;
                }
            });
        }

        [Fact]
        public void FontCache_ShouldCacheHeightAndRecoverFromConsumerDisposal()
        {
            StaTestRunner.Run(() =>
            {
                Font font = ZeroFontCache.Get("Segoe UI", 13.75f, FontStyle.Bold);
                int expected = font.Height;
                Assert.Equal(expected, ZeroFontCache.GetHeight("segoe ui", 13.75f, FontStyle.Bold));

                // A consumer disposing a shared instance must not poison the cache.
                font.Dispose();
                Font rebuilt = ZeroFontCache.Get("Segoe UI", 13.75f, FontStyle.Bold);
                Assert.NotSame(font, rebuilt);
                Assert.Equal(expected, rebuilt.Height);
                Assert.Equal(expected, ZeroFontCache.GetHeight("Segoe UI", 13.75f, FontStyle.Bold));
            });
        }

        // ------------------------------------------------------------------
        // BaseForm theme synchronization
        // ------------------------------------------------------------------

        [Fact]
        public void BaseForm_ShouldSyncBackColorWithDarkAndLightPalettes()
        {
            StaTestRunner.Run(() =>
            {
                ZeroThemeMode original = ZeroTheme.CurrentMode;
                try
                {
                    ZeroTheme.CurrentMode = ZeroThemeMode.Light;
                    using var form = new BaseForm();
                    var handle = form.Handle;
                    GC.KeepAlive(handle);

                    Assert.Equal(ZeroTheme.Light.Surface.ToArgb(), form.BackColor.ToArgb());

                    ZeroTheme.CurrentMode = ZeroThemeMode.Dark;
                    Assert.Equal(ZeroTheme.Dark.Surface.ToArgb(), form.BackColor.ToArgb());
                    Assert.Equal(ZeroTheme.Dark.TextPrimary.ToArgb(), form.ForeColor.ToArgb());

                    ZeroTheme.CurrentMode = ZeroThemeMode.Light;
                    Assert.Equal(ZeroTheme.Light.Surface.ToArgb(), form.BackColor.ToArgb());
                    Assert.Equal(ZeroTheme.Light.TextPrimary.ToArgb(), form.ForeColor.ToArgb());
                }
                finally
                {
                    ZeroTheme.CurrentMode = original;
                }
            });
        }

        // ------------------------------------------------------------------
        // ZButton interaction states & disposal
        // ------------------------------------------------------------------

        [Theory]
        [InlineData(ZeroButtonStyle.Primary, ZeroThemeMode.Light)]
        [InlineData(ZeroButtonStyle.Primary, ZeroThemeMode.Dark)]
        [InlineData(ZeroButtonStyle.Secondary, ZeroThemeMode.Light)]
        [InlineData(ZeroButtonStyle.Success, ZeroThemeMode.Light)]
        [InlineData(ZeroButtonStyle.Success, ZeroThemeMode.Dark)]
        [InlineData(ZeroButtonStyle.Danger, ZeroThemeMode.Light)]
        [InlineData(ZeroButtonStyle.Danger, ZeroThemeMode.Dark)]
        [InlineData(ZeroButtonStyle.Ghost, ZeroThemeMode.Dark)]
        public void ZButton_NormalHoverPressed_ShouldBeVisuallyDistinct(ZeroButtonStyle style, ZeroThemeMode mode)
        {
            StaTestRunner.Run(() =>
            {
                WithThemeMode(mode, () =>
                {
                    using var button = new ProbeButton { ButtonStyle = style };

                    Assert.False(button.IsHovered);
                    Assert.False(button.IsPressed);
                    Color normal = button.Colors().Back;

                    button.Enter();
                    Assert.True(button.IsHovered);
                    Color hover = button.Colors().Back;

                    button.Down();
                    Assert.True(button.IsPressed);
                    Color pressed = button.Colors().Back;

                    Assert.NotEqual(normal.ToArgb(), hover.ToArgb());
                    Assert.NotEqual(hover.ToArgb(), pressed.ToArgb());
                    Assert.NotEqual(normal.ToArgb(), pressed.ToArgb());

                    button.Up();
                    Assert.False(button.IsPressed);
                    Assert.Equal(hover.ToArgb(), button.Colors().Back.ToArgb());

                    button.Leave();
                    Assert.False(button.IsHovered);
                    Assert.Equal(normal.ToArgb(), button.Colors().Back.ToArgb());
                });
            });
        }

        [Fact]
        public void ZButton_Colors_ShouldFollowActivePaletteTokens()
        {
            StaTestRunner.Run(() =>
            {
                WithThemeMode(ZeroThemeMode.Dark, () =>
                {
                    using var button = new ProbeButton { ButtonStyle = ZeroButtonStyle.Primary };
                    Assert.Equal(ZeroTheme.Colors.Primary.ToArgb(), button.Colors().Back.ToArgb());
                    button.Enter();
                    Assert.Equal(ZeroTheme.Colors.PrimaryHover.ToArgb(), button.Colors().Back.ToArgb());
                });
            });
        }

        [Fact]
        public void ZButton_Dispose_ShouldReleaseRegionFontAndGlobalSubscriptions()
        {
            StaTestRunner.Run(() =>
            {
                var button = new ProbeButton { BorderRadius = 8, Size = new Size(120, 34) };
                Font ownedFont = button.Font;

                Assert.Contains(button, GetGlobalSubscribers("FontChanged"));
                Assert.Contains(button, GetGlobalSubscribers("CornerStyleChanged"));

                button.Dispose();

                Assert.Null(GetPrivateField<Region?>(button, "_ownedRegion", typeof(ZButton)));
                Assert.Null(GetPrivateField<Font?>(button, "_ownedFont", typeof(ZButton)));
                Assert.DoesNotContain(button, GetGlobalSubscribers("FontChanged"));
                Assert.DoesNotContain(button, GetGlobalSubscribers("CornerStyleChanged"));
                Assert.ThrowsAny<Exception>(() => ownedFont.Height);

                // Disposing twice must be safe.
                button.Dispose();
            });
        }

        [Fact]
        public void ZButton_ExternalFont_ShouldNotBeDisposed()
        {
            StaTestRunner.Run(() =>
            {
                using var external = new Font("Segoe UI", 11f);
                var button = new ProbeButton();
                button.Font = external;
                button.Dispose();
                Assert.True(external.Height > 0);
            });
        }

        private static List<object?> GetGlobalSubscribers(string eventName)
        {
            FieldInfo field = typeof(ZeroUIConfig).GetField(eventName, BindingFlags.Static | BindingFlags.NonPublic)
                ?? throw new InvalidOperationException("Event field not found: " + eventName);
            var targets = new List<object?>();
            if (field.GetValue(null) is Delegate handler)
            {
                foreach (Delegate d in handler.GetInvocationList()) targets.Add(d.Target);
            }
            return targets;
        }

        // ------------------------------------------------------------------
        // ZSideNav font scaling & ownership
        // ------------------------------------------------------------------

        [Fact]
        public void ZSideNav_ApplyDpiScaling_ShouldScaleFontOnceAndPreserveFamily()
        {
            StaTestRunner.Run(() =>
            {
                using var nav = new ZSideNav();
                Assert.Equal(9.5f, nav.Font.Size, 3);
                Assert.Equal(ZeroUIConfig.DefaultFont.FontFamily.Name, nav.Font.FontFamily.Name);

                using var external = new Font("Consolas", 12f, FontStyle.Italic);
                nav.Font = external;

                nav.ApplyDpiScaling(2.0f);
                Assert.Equal(9.5f, nav.Font.Size, 3);
                Assert.Equal("Consolas", nav.Font.FontFamily.Name);
                Assert.Equal(FontStyle.Italic, nav.Font.Style);
                Assert.Equal(2.0f, nav.DpiScale, 3);

                // Pixel geometry still scales.
                Assert.Equal(460, nav.ExpandedWidth);

                // Ambient / externally assigned fonts are never disposed by the control.
                Assert.True(external.Height > 0);

                // Re-applying the same scale keeps the owned instance (no churn).
                Font ownedAfterFirst = nav.Font;
                nav.ApplyDpiScaling(2.0f);
                Assert.Same(ownedAfterFirst, nav.Font);

                // Replacing the owned font disposes the previously owned DPI font.
                using var external2 = new Font("Segoe UI", 14f);
                nav.Font = external2;
                nav.ApplyDpiScaling(1.5f);
                Assert.NotSame(ownedAfterFirst, nav.Font);
                Assert.Equal(9.5f, nav.Font.Size, 3);
                Assert.ThrowsAny<Exception>(() => ownedAfterFirst.Height);
                Assert.True(external2.Height > 0);
            });
        }

        // ------------------------------------------------------------------
        // Master-Detail row lookup
        // ------------------------------------------------------------------

        [Fact]
        public void MasterDetail_BinarySearchLookup_ShouldMatchLinearReference()
        {
            StaTestRunner.Run(() =>
            {
                const int rowCount = 600;
                var values = new string[rowCount];
                for (int i = 0; i < rowCount; i++) values[i] = "R" + i;

                using var grid = new ZGrid { EnableMasterDetail = true };
                grid.Columns.Add(new ZeroColumn("Name", "Name"));
                grid.DataSource = new CountingSource(values);

                int[] expanded = { 0, 3, 4, 10, 250, 599 };
                foreach (int r in expanded) grid.ExpandMasterRow(r);

                // Same-count mutation (collapse one, expand another) must invalidate the sorted snapshot.
                grid.CollapseMasterRow(10);
                grid.ExpandMasterRow(11);
                expanded = new[] { 0, 3, 4, 11, 250, 599 };

                AssertLookupMatchesReference(grid, rowCount, new HashSet<int>(expanded));

                grid.CollapseMasterRow(0);
                grid.CollapseMasterRow(599);
                AssertLookupMatchesReference(grid, rowCount, new HashSet<int> { 3, 4, 11, 250 });
            });
        }

        private static void AssertLookupMatchesReference(ZGrid grid, int rowCount, HashSet<int> expanded)
        {
            MethodInfo find = typeof(ZGrid).GetMethod("FindVisualRowAtContentY", PrivateInstance)!;
            int recordH = grid.GetRecordHeight();
            int detailH = grid.DetailRowHeight;

            int y = 0;
            for (int r = 0; r < rowCount; r++)
            {
                int expectedBefore = 0;
                foreach (int e in expanded) if (e < r) expectedBefore++;

                Assert.Equal(expectedBefore, grid.GetExpandedCountBefore(r));
                Assert.Equal(y, grid.GetRowY(r));

                int bandH = recordH + (expanded.Contains(r) ? detailH : 0);
                Assert.Equal(r, (int)find.Invoke(grid, new object[] { y, rowCount })!);
                Assert.Equal(r, (int)find.Invoke(grid, new object[] { y + bandH - 1, rowCount })!);
                if (expanded.Contains(r))
                {
                    Assert.Equal(r, (int)find.Invoke(grid, new object[] { y + recordH, rowCount })!);
                }

                y += bandH;
            }

            Assert.Equal(y, grid.CalculateTotalContentHeight());
            Assert.Equal(-1, (int)find.Invoke(grid, new object[] { y, rowCount })!);
            Assert.Equal(-1, (int)find.Invoke(grid, new object[] { -1, rowCount })!);
        }

        // ------------------------------------------------------------------
        // Cell merge
        // ------------------------------------------------------------------

        [Fact]
        public void AllowCellMerge_ShouldSuppressGridlinesBetweenEqualCellsAndReuseRowBuffer()
        {
            StaTestRunner.Run(() =>
            {
                WithThemeMode(ZeroThemeMode.Light, () =>
                {
                    var source = new CountingSource(new[] { "A", "A", "A", "B", "B", "C" });
                    using var grid = new ZGrid { Size = new Size(260, 320) };
                    grid.Columns.Add(new ZeroColumn("Group", "Group", 120) { AllowCellMerge = true });
                    grid.DataSource = source;
                    grid.ShowAlternatingRowColors = false;
                    var handle = grid.Handle;
                    GC.KeepAlive(handle);
                    grid.UpdateTheme();

                    source.ResetCounters();
                    using var bitmap = new Bitmap(grid.Width, grid.Height);
                    grid.DrawToBitmap(bitmap, new Rectangle(0, 0, grid.Width, grid.Height));

                    int rows = grid.VisualRowCount;
                    Assert.Equal(6, rows);

                    // One read for the painted cell plus at most one cached neighbor read per row
                    // (the legacy path performed up to four reads per merged cell and frame).
                    int budget = rows * 2 + 2;
                    Assert.True(source.Reads <= budget, $"Expected at most {budget} reads, observed {source.Reads}.");

                    Color line = ZeroTheme.Colors.Border;
                    int x = Math.Max(2, grid.Columns[0].Width - 12);
                    int top = grid.EffectiveHeaderHeight;
                    int recordH = grid.GetRecordHeight();

                    bool HasGridlineBelow(int row)
                    {
                        int yLine = top + grid.GetRowY(row) + recordH - 1;
                        Color pixel = bitmap.GetPixel(x, yLine);
                        return pixel.R == line.R && pixel.G == line.G && pixel.B == line.B;
                    }

                    Assert.False(HasGridlineBelow(0)); // A | A merged
                    Assert.False(HasGridlineBelow(1)); // A | A merged
                    Assert.True(HasGridlineBelow(2));  // A | B boundary
                    Assert.False(HasGridlineBelow(3)); // B | B merged
                    Assert.True(HasGridlineBelow(4));  // B | C boundary
                });
            });
        }
    }
}
