using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Xunit;
using ZeroUI.Core.Common;
using ZeroUI.Core.Data;
using ZeroUI.Wpf.Base;
using ZeroUI.Wpf.DataGrid;
using ZeroUI.Wpf.Docking;
using ZeroUI.Wpf.Editors;
using ZeroUI.Wpf.Rendering.Optimizer;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Desktop.Tests
{
    /// <summary>
    /// Wave 1 (slice 1C) regression tests for WPF grid rendering/data optimizations, the idle frame gate
    /// and the ZButton / ZTextBox / ZDockManager template and theme lifecycle fixes.
    /// </summary>
    public class WpfWave1PerfVisualTests
    {
        public class Row
        {
            public int Id { get; set; }
            public string Name { get; set; } = string.Empty;
            public double Price { get; set; }
            public bool Active { get; set; }
        }

        private const BindingFlags InstanceNonPublic = BindingFlags.Instance | BindingFlags.NonPublic;
        private const BindingFlags StaticNonPublic = BindingFlags.Static | BindingFlags.NonPublic;

        private static List<Row> CreateRows(int count)
        {
            var list = new List<Row>(count);
            for (int i = 1; i <= count; i++)
            {
                list.Add(new Row
                {
                    Id = i,
                    Name = "Item_" + i.ToString("D4"),
                    Price = (i % 10) * 15.5 + 5.0,
                    Active = i % 2 == 0
                });
            }
            return list;
        }

        private static ZGrid CreateGrid(int rowCount, bool withSummary = false, bool withBoolean = false)
        {
            var grid = new ZGrid();
            grid.Columns.Add(new ZeroColumn("Id", "ID", 60));
            grid.Columns.Add(new ZeroColumn("Price", "Price", 100) { Summary = withSummary ? SummaryType.Sum : SummaryType.None });
            grid.Columns.Add(new ZeroColumn("Name", "Name", 140));
            if (withBoolean)
            {
                grid.Columns.Add(new ZeroColumn("Active", "Active", 70) { ColumnType = GridColumnType.Boolean });
            }
            grid.DataSource = new ListSource<Row>(CreateRows(rowCount), grid.Columns);
            return grid;
        }

        private static object? GetGridField(ZGrid grid, string name)
        {
            var field = typeof(ZGrid).GetField(name, InstanceNonPublic);
            Assert.NotNull(field);
            return field!.GetValue(grid);
        }

        private static object? InvokeGrid(ZGrid grid, string name, Type[] signature, params object?[] args)
        {
            var method = typeof(ZGrid).GetMethod(name, InstanceNonPublic, null, signature, null);
            Assert.NotNull(method);
            return method!.Invoke(grid, args);
        }

        private static T GetCacheProperty<T>(object cache, string name)
        {
            var prop = cache.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public);
            Assert.NotNull(prop);
            return (T)prop!.GetValue(cache)!;
        }

        private static readonly Type[] FormattedTextSignature =
        {
            typeof(string), typeof(Typeface), typeof(double), typeof(Brush), typeof(double), typeof(double)
        };

        private static FormattedText CreateText(ZGrid grid, string text, Brush brush, double maxWidth = 0.0)
        {
            return (FormattedText)InvokeGrid(grid, "CreateFormattedText", FormattedTextSignature,
                text, ZeroWpfTheme.RegularTypeface, 12.0, brush, 1.0, maxWidth)!;
        }

        private static void RenderOffscreen(FrameworkElement element, int width, int height)
        {
            element.Measure(new Size(width, height));
            element.Arrange(new Rect(0, 0, width, height));
            element.UpdateLayout();
            var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(element);
        }

        // ---------------------------------------------------------------------------------------------
        // 1. Data operations: summary dirty flag and sort re-entrancy guard
        // ---------------------------------------------------------------------------------------------

        [Fact]
        public void Summaries_SmallDataset_ClearsDirtyFlagAndServesCachedText()
        {
            StaTestRunner.Run(() =>
            {
                var grid = CreateGrid(20, withSummary: true);
                grid.InvalidateSummaries();
                Assert.True((bool)GetGridField(grid, "_summariesDirty")!);

                string first = grid.GetColumnSummaryText(1);
                Assert.False(string.IsNullOrEmpty(first));
                Assert.NotEqual("-", first);
                Assert.False((bool)GetGridField(grid, "_summariesDirty")!);

                // Clean generation: the exact cached instance is returned without recomputation.
                string second = grid.GetColumnSummaryText(1);
                Assert.Same(first, second);

                // Invalidation starts a new generation that is recomputed once and cleaned again.
                grid.InvalidateSummaries();
                Assert.True((bool)GetGridField(grid, "_summariesDirty")!);
                string third = grid.GetColumnSummaryText(1);
                Assert.Equal(first, third);
                Assert.False((bool)GetGridField(grid, "_summariesDirty")!);
            });
        }

        [Fact]
        public void Summaries_NewGeneration_DropsStaleTextsOfOtherColumns()
        {
            StaTestRunner.Run(() =>
            {
                var grid = CreateGrid(10, withSummary: true);
                grid.GetColumnSummaryText(1);

                var cache = (Dictionary<int, string>)GetGridField(grid, "_cachedSummaryTexts")!;
                cache[99] = "stale";

                grid.InvalidateSummaries();
                grid.GetColumnSummaryText(1);

                Assert.False(cache.ContainsKey(99));
            });
        }

        [Fact]
        public void Sorting_ReentrantRequestFromSortingStarted_IsRejected()
        {
            StaTestRunner.Run(() =>
            {
                var grid = CreateGrid(30);
                int startedCount = 0;
                Task? nestedSortTask = null;
                Task? nestedToggleTask = null;

                grid.SortingStarted += (s, e) =>
                {
                    startedCount++;
                    Assert.True(grid.IsSorting);
                    nestedSortTask = grid.SortColumnAsync(0, SortDirection.Descending);
                    nestedToggleTask = grid.SortByColumnAsync(2);
                };

                grid.SortColumnAsync(1, SortDirection.Ascending).GetAwaiter().GetResult();

                Assert.Equal(1, startedCount);
                Assert.NotNull(nestedSortTask);
                Assert.True(nestedSortTask!.IsCompleted);
                Assert.True(nestedToggleTask!.IsCompleted);

                // Nested requests must not have mutated sort state.
                Assert.Equal(SortDirection.None, grid.Columns[0].SortOrder);
                Assert.Equal(SortDirection.None, grid.Columns[2].SortOrder);
                Assert.Equal(SortDirection.Ascending, grid.Columns[1].SortOrder);

                Assert.False(grid.IsSorting);
                Assert.False((bool)GetGridField(grid, "_isSorting")!);
                Assert.Null(GetGridField(grid, "_sortCts"));
            });
        }

        [Fact]
        public void Sorting_CompletedEvent_RaisedAfterGuardReleased()
        {
            StaTestRunner.Run(() =>
            {
                var grid = CreateGrid(25);
                bool? sortingDuringCompleted = null;
                grid.SortingCompleted += (s, elapsed) => sortingDuringCompleted = grid.IsSorting;

                grid.SortColumnAsync(1, SortDirection.Descending).GetAwaiter().GetResult();

                Assert.True(sortingDuringCompleted.HasValue);
                Assert.False(sortingDuringCompleted!.Value);
            });
        }

        // ---------------------------------------------------------------------------------------------
        // 2. Rendering: LRU FormattedText cache, value-based brush keys, pooled frozen resources
        // ---------------------------------------------------------------------------------------------

        [Fact]
        public void FormattedTextCache_IsBoundedLruWithSingleEntryEviction()
        {
            StaTestRunner.Run(() =>
            {
                var grid = CreateGrid(1);
                var cache = GetGridField(grid, "_formattedTextCache")!;
                int capacity = GetCacheProperty<int>(cache, "Capacity");
                Assert.Equal(4096, capacity);

                Brush brush = ZeroWpfTheme.TextPrimary;
                var keep = CreateText(grid, "lru_keep", brush);
                var victim = CreateText(grid, "lru_victim", brush);

                for (int i = 0; i < capacity - 2; i++)
                {
                    CreateText(grid, "lru_fill_" + i, brush);
                }
                Assert.Equal(capacity, GetCacheProperty<int>(cache, "Count"));

                // Touch "keep" so it becomes most recently used; "victim" is now the eldest entry.
                Assert.Same(keep, CreateText(grid, "lru_keep", brush));

                CreateText(grid, "lru_overflow", brush);

                Assert.Equal(capacity, GetCacheProperty<int>(cache, "Count"));
                Assert.Equal(1L, GetCacheProperty<long>(cache, "Evictions"));
                Assert.Same(keep, CreateText(grid, "lru_keep", brush));
                Assert.NotSame(victim, CreateText(grid, "lru_victim", brush));
            });
        }

        [Fact]
        public void FormattedTextCache_EqualColorsFromDistinctBrushes_ShareEntry()
        {
            StaTestRunner.Run(() =>
            {
                var grid = CreateGrid(1);
                var color = ZeroWpfTheme.PrimaryAccent.Color;
                var brushA = new SolidColorBrush(color);
                var brushB = new SolidColorBrush(color);
                Assert.NotSame(brushA, brushB);

                var first = CreateText(grid, "custom-color-cell", brushA);
                var second = CreateText(grid, "custom-color-cell", brushB);
                Assert.Same(first, second);

                var cache = GetGridField(grid, "_formattedTextCache")!;
                Assert.True(GetCacheProperty<long>(cache, "Hits") >= 1);
            });
        }

        [Fact]
        public void FormattedTextCache_MaxTextWidth_ClipsAndIsPartOfKey()
        {
            StaTestRunner.Run(() =>
            {
                var grid = CreateGrid(1);
                var unclipped = CreateText(grid, "A fairly long cell value that must be trimmed", ZeroWpfTheme.TextPrimary);
                var clipped = CreateText(grid, "A fairly long cell value that must be trimmed", ZeroWpfTheme.TextPrimary, 40.0);

                Assert.NotSame(unclipped, clipped);
                Assert.Equal(40.0, clipped.MaxTextWidth);
                Assert.Equal(1, clipped.MaxLineCount);
                Assert.Equal(TextTrimming.CharacterEllipsis, clipped.Trimming);
                Assert.True(clipped.Width <= 40.0 + 0.5);
                Assert.Same(clipped, CreateText(grid, "A fairly long cell value that must be trimmed", ZeroWpfTheme.TextPrimary, 40.0));
            });
        }

        [Fact]
        public void ResourcePools_ReturnFrozenReusedBrushPenAndGeometry()
        {
            StaTestRunner.Run(() =>
            {
                var grid = CreateGrid(1);
                var color = ZeroWpfTheme.SuccessAccent.Color;

                var brushSig = new[] { typeof(Color), typeof(double) };
                var b1 = (SolidColorBrush)InvokeGrid(grid, "GetPooledBrush", brushSig, color, 1.0)!;
                var b2 = (SolidColorBrush)InvokeGrid(grid, "GetPooledBrush", brushSig, color, 1.0)!;
                Assert.Same(b1, b2);
                Assert.True(b1.IsFrozen);

                var translucent = (SolidColorBrush)InvokeGrid(grid, "GetPooledBrush", brushSig, color, 0.25)!;
                Assert.NotSame(b1, translucent);
                Assert.True(translucent.IsFrozen);

                var penSig = new[] { typeof(Brush), typeof(double) };
                var p1 = (Pen)InvokeGrid(grid, "GetPooledPen", penSig, ZeroWpfTheme.PrimaryAccent, 1.5)!;
                var p2 = (Pen)InvokeGrid(grid, "GetPooledPen", penSig, new SolidColorBrush(ZeroWpfTheme.PrimaryAccent.Color), 1.5)!;
                Assert.Same(p1, p2);
                Assert.True(p1.IsFrozen);
                Assert.NotSame(p1, InvokeGrid(grid, "GetPooledPen", penSig, ZeroWpfTheme.PrimaryAccent, 2.0));

                var geometryField = typeof(ZGrid).GetField("CheckmarkGeometry", StaticNonPublic);
                Assert.NotNull(geometryField);
                var geometry = (StreamGeometry)geometryField!.GetValue(null)!;
                Assert.True(geometry.IsFrozen);
                Assert.Same(geometry, geometryField.GetValue(null));
            });
        }

        [Fact]
        public void OnRender_SecondPass_ReusesCachedTextAndPooledResources()
        {
            StaTestRunner.Run(() =>
            {
                var grid = CreateGrid(12, withSummary: true, withBoolean: true);
                RenderOffscreen(grid, 520, 300);

                var cache = GetGridField(grid, "_formattedTextCache")!;
                long missesAfterFirst = GetCacheProperty<long>(cache, "Misses");
                int brushPoolAfterFirst = ((System.Collections.ICollection)GetGridField(grid, "_solidBrushPool")!).Count;
                int penPoolAfterFirst = ((System.Collections.ICollection)GetGridField(grid, "_penPool")!).Count;
                Assert.True(missesAfterFirst > 0);

                RenderOffscreen(grid, 520, 300);

                Assert.Equal(missesAfterFirst, GetCacheProperty<long>(cache, "Misses"));
                Assert.Equal(brushPoolAfterFirst, ((System.Collections.ICollection)GetGridField(grid, "_solidBrushPool")!).Count);
                Assert.Equal(penPoolAfterFirst, ((System.Collections.ICollection)GetGridField(grid, "_penPool")!).Count);
            });
        }

        [Fact]
        public void VisibleColumnWidths_BufferIsReusedButNeverStale()
        {
            StaTestRunner.Run(() =>
            {
                var grid = CreateGrid(3);
                var noArgs = Type.EmptyTypes;

                var first = (int[])InvokeGrid(grid, "GetVisibleColumnWidths", noArgs)!;
                Assert.Equal(new[] { 60, 100, 140 }, first);

                grid.Columns[1].Width = 175;
                grid.Columns[2].IsVisible = false;
                var second = (int[])InvokeGrid(grid, "GetVisibleColumnWidths", noArgs)!;
                Assert.Same(first, second);
                Assert.Equal(new[] { 60, 175, 0 }, second);

                grid.Columns.Add(new ZeroColumn("Active", "Active", 50));
                var third = (int[])InvokeGrid(grid, "GetVisibleColumnWidths", noArgs)!;
                Assert.NotSame(second, third);
                Assert.Equal(new[] { 60, 175, 0, 50 }, third);

                grid.Columns.RemoveAt(0);
                var fourth = (int[])InvokeGrid(grid, "GetVisibleColumnWidths", noArgs)!;
                Assert.Equal(new[] { 175, 0, 50 }, fourth);
            });
        }

        // ---------------------------------------------------------------------------------------------
        // 3. Idle frame gate
        // ---------------------------------------------------------------------------------------------

        [Fact]
        public void RenderMonitor_HooksOnlyWhileActivityLeasesAreHeld()
        {
            StaTestRunner.Run(() =>
            {
                var monitor = ZeroWpfRenderMonitor.Instance;
                int baseline = monitor.ActiveLeaseCount;

                var lease = monitor.AcquireFrameActivity();
                Assert.Equal(baseline + 1, monitor.ActiveLeaseCount);
                Assert.True(monitor.IsHooked);

                lease.Dispose();
                lease.Dispose(); // idempotent
                Assert.Equal(baseline, monitor.ActiveLeaseCount);
                if (baseline == 0)
                {
                    Assert.False(monitor.IsHooked);
                }
            });
        }

        private sealed class ProbeVisual : WpfVisualBase
        {
            protected override bool AutoAnimate => true;
            public bool Subscribed => IsAnimationSubscribed;
        }

        [Fact]
        public void WpfVisualBase_DetachedOrHiddenVisual_DoesNotSubscribeAnimationClock()
        {
            StaTestRunner.Run(() =>
            {
                var visual = new ProbeVisual();
                visual.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent));
                Assert.False(visual.IsVisible);
                Assert.False(visual.Subscribed);

                visual.RaiseEvent(new RoutedEventArgs(FrameworkElement.UnloadedEvent));
                Assert.False(visual.Subscribed);
            });
        }

        // ---------------------------------------------------------------------------------------------
        // 4. ZButton hover/pressed template
        // ---------------------------------------------------------------------------------------------

        private static Trigger FindTrigger(ControlTemplate template, DependencyProperty property)
        {
            var trigger = template.Triggers.OfType<Trigger>().FirstOrDefault(t => t.Property == property);
            Assert.NotNull(trigger);
            return trigger!;
        }

        [Fact]
        public void ZButton_UsesDedicatedTemplate_HoverAndPressedPreserveVariantBackground()
        {
            StaTestRunner.Run(() =>
            {
                var button = new ZButton { Variant = ButtonVariant.Primary, Content = "Save" };
                Assert.Same(ZeroWpfStyles.ZButtonStyle, button.Style);
                Assert.True(button.ApplyTemplate());

                var template = button.Template;
                var border = (Border)template.FindName("btnBorder", button);
                var overlay = (Border)template.FindName("stateOverlay", button);
                Assert.NotNull(border);
                Assert.NotNull(overlay);
                Assert.Equal(0.0, overlay.Opacity);
                Assert.Same(ZeroWpfTheme.PrimaryAccent, border.Background);
                Assert.Equal(button.CornerRadius, border.CornerRadius);

                foreach (var property in new[] { UIElement.IsMouseOverProperty, ButtonBase.IsPressedProperty })
                {
                    var trigger = FindTrigger(template, property);
                    var setters = trigger.Setters.OfType<Setter>().ToList();

                    // Regression guard: hover/pressed must never replace the variant background surface.
                    Assert.DoesNotContain(setters, s => s.TargetName == "btnBorder" && s.Property == Border.BackgroundProperty);
                    Assert.Contains(setters, s => s.TargetName == "stateOverlay" && s.Property == UIElement.OpacityProperty);
                }

                button.Variant = ButtonVariant.Danger;
                Assert.Same(ZeroWpfTheme.DangerAccent, border.Background);
            });
        }

        // ---------------------------------------------------------------------------------------------
        // 5. ZTextBox template parts
        // ---------------------------------------------------------------------------------------------

        [Fact]
        public void ZTextBox_Template_ProvidesPlaceholderLeadingClearAndCornerRadius()
        {
            StaTestRunner.Run(() =>
            {
                var textBox = new ZTextBox { Placeholder = "Search...", CornerRadius = new CornerRadius(9) };
                Assert.NotNull(textBox.Style);
                Assert.Same(ZeroWpfStyles.ZTextBoxStyle, textBox.Style);
                Assert.True(textBox.ApplyTemplate());

                var template = textBox.Template;
                var border = (Border)template.FindName("txtBorder", textBox);
                var placeholder = (TextBlock)template.FindName(ZTextBox.PartPlaceholder, textBox);
                var leading = (TextBlock)template.FindName(ZTextBox.PartLeading, textBox);
                var clear = (ButtonBase)template.FindName(ZTextBox.PartClearButton, textBox);
                Assert.NotNull(border);
                Assert.NotNull(placeholder);
                Assert.NotNull(leading);
                Assert.NotNull(clear);

                Assert.Equal(new CornerRadius(9), border.CornerRadius);
                Assert.Equal("Search...", placeholder.Text);

                // Empty: placeholder shown, clear hidden, leading hidden.
                Assert.Equal(Visibility.Visible, placeholder.Visibility);
                Assert.Equal(Visibility.Collapsed, clear.Visibility);
                Assert.Equal(Visibility.Collapsed, leading.Visibility);

                textBox.LeadingText = "Qty";
                Assert.Equal(Visibility.Visible, leading.Visibility);

                textBox.Text = "abc";
                Assert.Equal(Visibility.Collapsed, placeholder.Visibility);
                Assert.Equal(Visibility.Visible, clear.Visibility);

                textBox.ShowClearButton = false;
                Assert.Equal(Visibility.Collapsed, clear.Visibility);
                textBox.ShowClearButton = true;
                textBox.IsReadOnly = true;
                Assert.Equal(Visibility.Collapsed, clear.Visibility);
                textBox.IsReadOnly = false;

                clear.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                Assert.Equal(string.Empty, textBox.Text);
                Assert.Equal(Visibility.Visible, placeholder.Visibility);
                Assert.Equal(Visibility.Collapsed, clear.Visibility);
            });
        }

        [Fact]
        public void ZTextBox_Multiline_ForwardsScrollBarVisibilityAndStretchesHost()
        {
            StaTestRunner.Run(() =>
            {
                var textBox = new ZTextBox
                {
                    AcceptsReturn = true,
                    TextWrapping = TextWrapping.Wrap,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                    Height = 120
                };
                Assert.True(textBox.ApplyTemplate());

                var host = (ScrollViewer)textBox.Template.FindName("PART_ContentHost", textBox);
                var placeholder = (TextBlock)textBox.Template.FindName(ZTextBox.PartPlaceholder, textBox);
                Assert.NotNull(host);
                Assert.Equal(ScrollBarVisibility.Auto, host.VerticalScrollBarVisibility);
                Assert.Equal(VerticalAlignment.Stretch, host.VerticalAlignment);
                Assert.Equal(VerticalAlignment.Top, placeholder.VerticalAlignment);

                textBox.HorizontalScrollBarVisibility = ScrollBarVisibility.Visible;
                // WPF coerces HorizontalScrollBarVisibility to Disabled while TextWrapping is Wrap.
                Assert.Equal(ScrollBarVisibility.Disabled, host.HorizontalScrollBarVisibility);

                textBox.TextWrapping = TextWrapping.NoWrap;
                Assert.Equal(ScrollBarVisibility.Visible, host.HorizontalScrollBarVisibility);
            });
        }

        // ---------------------------------------------------------------------------------------------
        // 6. ZDockManager ThemeChanged lifecycle
        // ---------------------------------------------------------------------------------------------

        private static bool IsSubscribedToThemeChanged(object target)
        {
            var field = typeof(ZeroWpfTheme).GetField("ThemeChanged", StaticNonPublic);
            Assert.NotNull(field);
            var handler = field!.GetValue(null) as Delegate;
            return handler != null && handler.GetInvocationList().Any(d => ReferenceEquals(d.Target, target));
        }

        [Fact]
        public void ZDockManager_ThemeChanged_SubscribesOnLoadRefreshesTokensAndUnsubscribesOnUnload()
        {
            StaTestRunner.Run(() =>
            {
                bool originalDark = ZeroWpfTheme.IsDark;
                var manager = new ZDockManager();
                var panel = new ZDockPanelControl { Title = "Explorer", DockPosition = DockPosition.Left, Content = new TextBlock { Text = "content" } };
                manager.AddPanel(panel);

                try
                {
                    Assert.False(manager.IsThemeSubscribed);
                    Assert.False(IsSubscribedToThemeChanged(manager));

                    manager.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent));
                    manager.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent)); // repeated Loaded must not double-subscribe
                    Assert.True(manager.IsThemeSubscribed);
                    Assert.True(IsSubscribedToThemeChanged(manager));
                    var field = typeof(ZeroWpfTheme).GetField("ThemeChanged", StaticNonPublic)!;
                    var handlers = ((Delegate)field.GetValue(null)!).GetInvocationList();
                    Assert.Equal(1, handlers.Count(d => ReferenceEquals(d.Target, manager)));

                    ZeroWpfTheme.SetTheme(!originalDark);
                    Assert.Same(ZeroWpfTheme.BgPrimary, manager.Background);
                    Assert.Same(ZeroWpfTheme.BgCard, panel.Background);
                    Assert.Same(ZeroWpfTheme.BorderDefault, panel.BorderBrush);

                    manager.RaiseEvent(new RoutedEventArgs(FrameworkElement.UnloadedEvent));
                    Assert.False(manager.IsThemeSubscribed);
                    Assert.False(IsSubscribedToThemeChanged(manager));

                    var backgroundWhileDetached = manager.Background;
                    ZeroWpfTheme.SetTheme(originalDark);
                    Assert.Same(backgroundWhileDetached, manager.Background);
                    Assert.NotSame(ZeroWpfTheme.BgPrimary, manager.Background);
                }
                finally
                {
                    manager.RaiseEvent(new RoutedEventArgs(FrameworkElement.UnloadedEvent));
                    if (ZeroWpfTheme.IsDark != originalDark)
                    {
                        ZeroWpfTheme.SetTheme(originalDark);
                    }
                }
            });
        }

        [Fact]
        public void ZeroWpfStyles_Dictionary_ParsesAndResolvesCanonicalStyles()
        {
            StaTestRunner.Run(() =>
            {
                var dict = ZeroWpfStyles.Dictionary;
                Assert.NotNull(dict);
                Assert.NotNull(ZeroWpfStyles.ZButtonStyle);
                Assert.NotNull(ZeroWpfStyles.ZTextBoxStyle);
                Assert.NotNull(ZeroWpfStyles.ZTitleBarStyle);
                Assert.NotNull(ZeroWpfStyles.ZWindowStyle);
                Assert.NotNull(ZeroWpfStyles.ZInfoBarStyle);
                Assert.NotNull(ZeroWpfStyles.ZBadgeStyle);
                Assert.NotNull(ZeroWpfStyles.ZFlyoutStyle);
                Assert.NotNull(ZeroWpfStyles.ButtonEditStyle);
                Assert.NotNull(ZeroWpfStyles.PictureEditStyle);
                Assert.NotNull(ZeroWpfStyles.IPAddressEditStyle);
                Assert.NotNull(ZeroWpfStyles.RangeSliderStyle);
                Assert.NotNull(ZeroWpfStyles.TokenEditStyle);
            });
        }
    }
}
