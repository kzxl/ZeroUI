using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;
using ZeroUI.Core.Common;
using ZeroUI.Core.Data;
using ZeroUI.Core.Rendering;
using ZeroUI.Core.Virtualization;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Wpf.DataGrid
{
    public partial class ZGrid
    {
        /// <summary>
        /// Maximum number of shaped text runs retained by the per-grid FormattedText cache.
        /// Least recently used entries are evicted one at a time instead of flushing the whole cache.
        /// </summary>
        private const int FormattedTextCacheCapacity = 4096;

        /// <summary>
        /// Upper bound for the pooled frozen brush and pen dictionaries. Custom cell colors are bounded in
        /// practice, so a pool is reset when this bound is exceeded.
        /// </summary>
        private const int ResourcePoolCapacity = 256;

        private readonly struct FormattedTextCacheKey : IEquatable<FormattedTextCacheKey>
        {
            public readonly string Text;
            public readonly Typeface Typeface;
            public readonly double FontSize;
            public readonly double Dpi;
            public readonly double MaxWidth;

            // Solid brushes are compared by value (ARGB + opacity) so that equal colors coming from distinct
            // brush instances share one cache entry. Non-solid brushes fall back to reference identity.
            public readonly bool IsSolid;
            public readonly uint Argb;
            public readonly double Opacity;
            public readonly Brush? NonSolidBrush;

            public FormattedTextCacheKey(string text, Typeface typeface, double fontSize, Brush brush, double dpi, double maxWidth)
            {
                Text = text;
                Typeface = typeface;
                FontSize = fontSize;
                Dpi = dpi;
                MaxWidth = maxWidth;

                if (brush is SolidColorBrush solid)
                {
                    IsSolid = true;
                    Argb = ToArgb(solid.Color);
                    Opacity = solid.Opacity;
                    NonSolidBrush = null;
                }
                else
                {
                    IsSolid = false;
                    Argb = 0;
                    Opacity = 0;
                    NonSolidBrush = brush;
                }
            }

            public bool Equals(FormattedTextCacheKey other)
            {
                if (IsSolid != other.IsSolid) return false;
                if (IsSolid)
                {
                    if (Argb != other.Argb || !Opacity.Equals(other.Opacity)) return false;
                }
                else if (!ReferenceEquals(NonSolidBrush, other.NonSolidBrush))
                {
                    return false;
                }

                return string.Equals(Text, other.Text, StringComparison.Ordinal) &&
                       FontSize.Equals(other.FontSize) &&
                       Dpi.Equals(other.Dpi) &&
                       MaxWidth.Equals(other.MaxWidth) &&
                       (ReferenceEquals(Typeface, other.Typeface) || (Typeface != null && Typeface.Equals(other.Typeface)));
            }

            public override bool Equals(object? obj) => obj is FormattedTextCacheKey other && Equals(other);

            public override int GetHashCode()
            {
                unchecked
                {
                    int hash = Text != null ? StringComparer.Ordinal.GetHashCode(Text) : 0;
                    hash = (hash * 397) ^ (Typeface != null ? Typeface.GetHashCode() : 0);
                    hash = (hash * 397) ^ FontSize.GetHashCode();
                    hash = (hash * 397) ^ Dpi.GetHashCode();
                    hash = (hash * 397) ^ MaxWidth.GetHashCode();
                    int brushHash = IsSolid
                        ? ((int)Argb ^ Opacity.GetHashCode())
                        : (NonSolidBrush != null ? RuntimeHelpers.GetHashCode(NonSolidBrush) : 0);
                    hash = (hash * 397) ^ brushHash;
                    return hash;
                }
            }
        }

        /// <summary>
        /// Bounded least-recently-used cache of shaped <see cref="FormattedText"/> instances.
        /// Lookups promote the entry to the head of the recency list; inserts beyond capacity evict the tail
        /// entry and recycle its list node, so steady-state scrolling performs no node allocations.
        /// </summary>
        private sealed class FormattedTextLruCache
        {
            private readonly int _capacity;
            private readonly Dictionary<FormattedTextCacheKey, LinkedListNode<KeyValuePair<FormattedTextCacheKey, FormattedText>>> _map;
            private readonly LinkedList<KeyValuePair<FormattedTextCacheKey, FormattedText>> _order = new LinkedList<KeyValuePair<FormattedTextCacheKey, FormattedText>>();

            public FormattedTextLruCache(int capacity)
            {
                _capacity = Math.Max(1, capacity);
                _map = new Dictionary<FormattedTextCacheKey, LinkedListNode<KeyValuePair<FormattedTextCacheKey, FormattedText>>>(Math.Min(_capacity, 1024));
            }

            public int Capacity => _capacity;
            public int Count => _map.Count;
            public long Hits { get; private set; }
            public long Misses { get; private set; }
            public long Evictions { get; private set; }

            public bool TryGet(in FormattedTextCacheKey key, out FormattedText value)
            {
                if (_map.TryGetValue(key, out var node))
                {
                    if (!ReferenceEquals(_order.First, node))
                    {
                        _order.Remove(node);
                        _order.AddFirst(node);
                    }
                    Hits++;
                    value = node.Value.Value;
                    return true;
                }

                Misses++;
                value = null!;
                return false;
            }

            public void Add(in FormattedTextCacheKey key, FormattedText value)
            {
                var entry = new KeyValuePair<FormattedTextCacheKey, FormattedText>(key, value);
                if (_map.TryGetValue(key, out var existing))
                {
                    existing.Value = entry;
                    if (!ReferenceEquals(_order.First, existing))
                    {
                        _order.Remove(existing);
                        _order.AddFirst(existing);
                    }
                    return;
                }

                LinkedListNode<KeyValuePair<FormattedTextCacheKey, FormattedText>>? node = null;
                if (_map.Count >= _capacity)
                {
                    node = _order.Last;
                    if (node != null)
                    {
                        _order.RemoveLast();
                        _map.Remove(node.Value.Key);
                        Evictions++;
                        node.Value = entry;
                    }
                }

                node ??= new LinkedListNode<KeyValuePair<FormattedTextCacheKey, FormattedText>>(entry);
                _order.AddFirst(node);
                _map[key] = node;
            }

            public void Clear()
            {
                _map.Clear();
                _order.Clear();
            }
        }

        private readonly FormattedTextLruCache _formattedTextCache = new FormattedTextLruCache(FormattedTextCacheCapacity);

        // Pooled frozen render resources (keyed by color value) so OnRender never allocates them per cell.
        private readonly Dictionary<ulong, SolidColorBrush> _solidBrushPool = new Dictionary<ulong, SolidColorBrush>(64);
        private readonly Dictionary<ulong, Pen> _penPool = new Dictionary<ulong, Pen>(16);

        // Checkmark glyph authored in the 16x16 checkbox coordinate space; positioned with a translate transform.
        private static readonly StreamGeometry CheckmarkGeometry = CreateCheckmarkGeometry();

        // Reusable visible column width buffer. Reallocated only when the column count changes and refilled
        // on every request so widths are never stale after resize, add, remove or visibility changes.
        private int[] _visibleColWidths = Array.Empty<int>();

        private static StreamGeometry CreateCheckmarkGeometry()
        {
            var geometry = new StreamGeometry();
            using (var ctx = geometry.Open())
            {
                ctx.BeginFigure(new Point(3.5, 8.0), false, false);
                ctx.LineTo(new Point(6.5, 11.5), true, false);
                ctx.LineTo(new Point(12.5, 4.5), true, false);
            }
            geometry.Freeze();
            return geometry;
        }

        private static uint ToArgb(Color c) => ((uint)c.A << 24) | ((uint)c.R << 16) | ((uint)c.G << 8) | c.B;

        /// <summary>
        /// Returns a frozen, pooled <see cref="SolidColorBrush"/> for the supplied color and opacity.
        /// </summary>
        private SolidColorBrush GetPooledBrush(Color color, double opacity = 1.0)
        {
            byte opacityByte = (byte)Math.Round(Math.Max(0.0, Math.Min(1.0, opacity)) * 255.0);
            ulong key = ((ulong)opacityByte << 32) | ToArgb(color);
            if (_solidBrushPool.TryGetValue(key, out var pooled)) return pooled;

            if (_solidBrushPool.Count >= ResourcePoolCapacity) _solidBrushPool.Clear();

            var brush = new SolidColorBrush(color);
            if (opacityByte != 255) brush.Opacity = opacityByte / 255.0;
            brush.Freeze();
            _solidBrushPool[key] = brush;
            return brush;
        }

        /// <summary>
        /// Returns a frozen, pooled <see cref="Pen"/> for the supplied brush color and thickness.
        /// Non-solid or translucent brushes produce a frozen pen that is not pooled.
        /// </summary>
        private Pen GetPooledPen(Brush brush, double thickness)
        {
            if (brush is SolidColorBrush solid && solid.Opacity >= 1.0)
            {
                ulong thicknessKey = (ulong)Math.Round(Math.Max(0.0, thickness) * 100.0) & 0xFFFFFFUL;
                ulong key = (thicknessKey << 32) | ToArgb(solid.Color);
                if (_penPool.TryGetValue(key, out var pooled)) return pooled;

                if (_penPool.Count >= ResourcePoolCapacity) _penPool.Clear();

                var pen = new Pen(GetPooledBrush(solid.Color), thickness);
                pen.Freeze();
                _penPool[key] = pen;
                return pen;
            }

            var fallback = new Pen(brush, thickness);
            if (fallback.CanFreeze) fallback.Freeze();
            return fallback;
        }

        /// <summary>
        /// Converts a packed cell color (0xAABBGGRR layout used by <see cref="CellValueBuffer"/>) to a pooled brush.
        /// </summary>
        private SolidColorBrush GetPooledCellBrush(uint packed, bool includeAlpha)
        {
            byte r = (byte)(packed & 0xFF);
            byte g = (byte)((packed >> 8) & 0xFF);
            byte b = (byte)((packed >> 16) & 0xFF);
            byte a = includeAlpha ? (byte)((packed >> 24) & 0xFF) : (byte)255;
            if (a == 0) a = 255;
            return GetPooledBrush(Color.FromArgb(a, r, g, b));
        }


        private int GetMaxBandDepth()
        {
            int maxDepth = 0;
            for (int i = 0; i < _bands.Count; i++)
            {
                int d = _bands[i].GetMaxDepth();
                if (d > maxDepth) maxDepth = d;
            }
            return maxDepth;
        }

        public int GetPinnedColumnsWidth()
        {
            int total = 0;
            for (int i = 0; i < _columns.Count; i++)
            {
                if (_columns[i].IsVisible && _columns[i].IsPinned) total += _columns[i].Width;
            }
            return total;
        }

        public int GetUnpinnedColumnsWidth()
        {
            int total = 0;
            for (int i = 0; i < _columns.Count; i++)
            {
                if (_columns[i].IsVisible && !_columns[i].IsPinned) total += _columns[i].Width;
            }
            return total;
        }

        public bool[] GetColumnPinnedFlags()
        {
            bool[] flags = new bool[_columns.Count];
            for (int i = 0; i < _columns.Count; i++)
            {
                flags[i] = _columns[i].IsVisible && _columns[i].IsPinned;
            }
            return flags;
        }

        public int GetTotalColumnsWidth()
        {
            int total = 0;
            for (int i = 0; i < _columns.Count; i++)
            {
                if (_columns[i].IsVisible) total += _columns[i].Width;
            }
            return total;
        }

        /// <summary>
        /// Returns the per-column visible widths for the current render pass. The backing buffer is reused
        /// across passes (reallocated only when the column count changes) and is refilled on every call, so
        /// column resize, add, remove and visibility changes are always reflected. Callers must not retain it.
        /// </summary>
        private int[] GetVisibleColumnWidths()
        {
            int count = _columns.Count;
            if (_visibleColWidths.Length != count)
            {
                _visibleColWidths = count == 0 ? Array.Empty<int>() : new int[count];
            }

            int[] widths = _visibleColWidths;
            for (int i = 0; i < count; i++)
            {
                var col = _columns[i];
                widths[i] = col.IsVisible ? col.Width : 0;
            }
            return widths;
        }

        private int GetMaxScrollY()
        {
            int footerH = ShowFooter ? _footerHeight : 0;
            int totalRows = VisualRowCount;
            int totalH = totalRows * _rowHeight;
            int clientH = (int)Math.Max(0, ActualHeight - TotalTopOffset - footerH);
            return Math.Max(0, totalH - clientH);
        }

        private int GetMaxScrollX()
        {
            int unpinnedW = GetUnpinnedColumnsWidth();
            int pinnedW = GetPinnedColumnsWidth();
            int scrollableW = (int)Math.Max(0, ActualWidth - pinnedW - ScrollBarThickness);
            return Math.Max(0, unpinnedW - scrollableW);
        }


        private static bool IsTruthy(ReadOnlySpan<char> span)
        {
            if (span.IsEmpty) return false;
            if (span.Length == 1)
            {
                char c = span[0];
                return c == '1' || c == 't' || c == 'T' || c == 'y' || c == 'Y';
            }
            if (span.Length == 4)
            {
                return (span[0] == 't' || span[0] == 'T') &&
                       (span[1] == 'r' || span[1] == 'R') &&
                       (span[2] == 'u' || span[2] == 'U') &&
                       (span[3] == 'e' || span[3] == 'E');
            }
            if (span.Length == 3)
            {
                return (span[0] == 'y' || span[0] == 'Y') &&
                       (span[1] == 'e' || span[1] == 'E') &&
                       (span[2] == 's' || span[2] == 'S');
            }
            return false;
        }

        private void DrawVectorCheckBox(DrawingContext dc, double x, double y, double width, double height, bool isChecked, bool isSelected)
        {
            double cbSize = 16.0;
            double cbX = x + (width - cbSize) / 2.0;
            double cbY = y + (height - cbSize) / 2.0;
            var rect = new Rect(cbX, cbY, cbSize, cbSize);

            if (isChecked)
            {
                dc.DrawRoundedRectangle(ZeroWpfTheme.PrimaryAccent, null, rect, 3.0, 3.0);

                // Reuse the shared frozen checkmark geometry; only a lightweight frozen offset is created per cell.
                var offset = new TranslateTransform(cbX, cbY);
                offset.Freeze();
                dc.PushTransform(offset);
                dc.DrawGeometry(null, WhiteCheckPen, CheckmarkGeometry);
                dc.Pop();
            }
            else
            {
                Brush bg = isSelected ? ZeroWpfTheme.SelectionBackground : ZeroWpfTheme.BgInput;
                dc.DrawRoundedRectangle(bg, ZeroWpfTheme.BorderPen, rect, 3.0, 3.0);
            }
        }

        private void DrawDataBar(DrawingContext dc, double x, double y, double width, double height, float percent, Brush? barBrush = null)
        {
            float clamped = Math.Max(0.0f, Math.Min(1.0f, percent));
            double barH = Math.Max(6.0, height - 10.0);
            double barMaxW = Math.Max(0.0, width - 16.0);
            double barFillW = barMaxW * clamped;
            double barX = x + 8.0;
            double barY = y + (height - barH) / 2.0;

            // Track
            dc.DrawRoundedRectangle(ZeroWpfTheme.BgInput, null, new Rect(barX, barY, barMaxW, barH), 2.0, 2.0);
            // Fill
            if (barFillW > 0)
            {
                Brush brush = barBrush ?? ZeroWpfTheme.PrimaryAccent;
                dc.DrawRoundedRectangle(brush, null, new Rect(barX, barY, barFillW, barH), 2.0, 2.0);
            }
        }

        private void DrawSparkline(DrawingContext dc, double x, double y, double width, double height, ReadOnlySpan<float> values, SparklineType type, Brush? strokeBrush = null)
        {
            if (values.Length < 2) return;

            double padX = 6.0;
            double padY = 4.0;
            double availW = Math.Max(0.0, width - (padX * 2.0));
            double availH = Math.Max(0.0, height - (padY * 2.0));
            if (availW <= 0 || availH <= 0) return;

            float min = values[0];
            float max = values[0];
            for (int i = 1; i < values.Length; i++)
            {
                if (values[i] < min) min = values[i];
                if (values[i] > max) max = values[i];
            }
            float range = (max - min <= 0.0001f) ? 1.0f : (max - min);

            Brush brush = strokeBrush ?? ZeroWpfTheme.PrimaryAccent;
            Pen pen = GetPooledPen(brush, 1.5);

            if (type == SparklineType.Bar)
            {
                double barSlotW = availW / values.Length;
                double barWidth = Math.Max(1.0, barSlotW - 2.0);
                for (int i = 0; i < values.Length; i++)
                {
                    float norm = (values[i] - min) / range;
                    double bh = Math.Max(2.0, norm * availH);
                    double bx = x + padX + (i * barSlotW) + 1.0;
                    double by = y + padY + availH - bh;
                    dc.DrawRectangle(brush, null, new Rect(bx, by, barWidth, bh));
                }
            }
            else
            {
                // Line or Area
                var geom = new StreamGeometry();
                using (var ctx = geom.Open())
                {
                    double stepX = availW / (values.Length - 1);
                    double firstY = y + padY + availH - (((values[0] - min) / range) * availH);
                    ctx.BeginFigure(new Point(x + padX, firstY), type == SparklineType.Area, type == SparklineType.Area);

                    for (int i = 1; i < values.Length; i++)
                    {
                        double px = x + padX + (i * stepX);
                        double py = y + padY + availH - (((values[i] - min) / range) * availH);
                        ctx.LineTo(new Point(px, py), true, false);
                    }

                    if (type == SparklineType.Area)
                    {
                        ctx.LineTo(new Point(x + padX + availW, y + padY + availH), true, false);
                        ctx.LineTo(new Point(x + padX, y + padY + availH), true, false);
                    }
                }
                geom.Freeze();

                if (type == SparklineType.Area)
                {
                    Brush areaBrush;
                    if (brush is SolidColorBrush solidStroke)
                    {
                        areaBrush = GetPooledBrush(solidStroke.Color, solidStroke.Opacity * 0.25);
                    }
                    else
                    {
                        var clone = brush.Clone();
                        clone.Opacity = 0.25;
                        clone.Freeze();
                        areaBrush = clone;
                    }
                    dc.DrawGeometry(areaBrush, pen, geom);
                }
                else
                {
                    dc.DrawGeometry(null, pen, geom);
                }
            }
        }

        private FormattedText CreateFormattedText(string text, Typeface typeface, double fontSize, Brush brush, double pixelsPerDip = 1.0)
        {
            return CreateFormattedText(text, typeface, fontSize, brush, pixelsPerDip, 0.0);
        }

        /// <summary>
        /// Returns a cached shaped text run. When <paramref name="maxTextWidth"/> is positive the text is clipped
        /// to a single line of that width with a trailing ellipsis; the width is part of the cache key so a
        /// cached instance is never mutated after it is handed out.
        /// </summary>
        private FormattedText CreateFormattedText(string text, Typeface typeface, double fontSize, Brush brush, double pixelsPerDip, double maxTextWidth)
        {
            text ??= string.Empty;
            double clipWidth = maxTextWidth >= 1.0 ? Math.Floor(maxTextWidth) : 0.0;

            var key = new FormattedTextCacheKey(text, typeface, fontSize, brush, pixelsPerDip, clipWidth);
            if (_formattedTextCache.TryGet(key, out var cached))
            {
                return cached;
            }

            #if NETFRAMEWORK
            var ft = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, fontSize, brush);
            #else
            var ft = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, fontSize, brush, pixelsPerDip);
            #endif

            if (clipWidth > 0.0)
            {
                ft.MaxTextWidth = clipWidth;
                ft.MaxLineCount = 1;
                ft.Trimming = TextTrimming.CharacterEllipsis;
            }

            _formattedTextCache.Add(key, ft);
            return ft;
        }

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);

            double width = ActualWidth;
            double height = ActualHeight;
            if (width <= 0 || height <= 0) return;

            #if NETFRAMEWORK
            double dpi = 1.0;
            #else
            double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
            #endif

            // 1. Render Background
            dc.DrawRectangle(ZeroWpfTheme.BgPrimary, null, new Rect(0, 0, width, height));

            int totalCols = _columns.Count;
            int totalRows = VisualRowCount;
            int[] colWidths = GetVisibleColumnWidths();
            int gutterW = GetLeadingGutterWidth();
            int pinnedW = GetPinnedColumnsWidth();
            int footerH = ShowFooter ? _footerHeight : 0;
            int effHeaderH = EffectiveHeaderHeight;
            int groupPanelH = ShowGroupPanel ? _groupPanelHeight : 0;
            int totalTopOffset = TotalTopOffset;
            int bandDepth = (_bands.Count > 0) ? GetMaxBandDepth() : 0;
            int bandH = bandDepth * _headerHeight;
            int clientDataH = (int)Math.Max(0, height - totalTopOffset - footerH);

            // 2. Render Virtual Cells (or Card/Tile View)
            if (_viewType != GridViewType.Table)
            {
                RenderCardView(dc, width, height, totalTopOffset, footerH, dpi);
            }
            else if (_dataSource != null && totalRows > 0 && totalCols > 0)
            {
                int startRow = Math.Max(0, _scrollY / _rowHeight);
                int visibleRowCount = (clientDataH / _rowHeight) + 2;
                int endRow = Math.Min(totalRows - 1, startRow + visibleRowCount);

                CellValueBuffer cellBuffer = new CellValueBuffer();
                double currentY = totalTopOffset + (startRow * _rowHeight) - _scrollY;

                for (int r = startRow; r <= endRow && r < totalRows; r++)
                {
                    if (currentY >= totalTopOffset + clientDataH) break;

                    if (_groupedMap.HasGrouping)
                    {
                        var rowEntry = _groupedMap[r];
                        if (rowEntry.IsGroup)
                        {
                            var groupInfo = _groupedMap.GetGroupInfo(rowEntry.GroupId);
                            dc.DrawRectangle(ZeroWpfTheme.BgCard, null, new Rect(0, currentY, width - ScrollBarThickness, _rowHeight));
                            double indent = rowEntry.Level * 18.0;
                            string expandIcon = rowEntry.IsExpanded ? "▼ " : "▶ ";
                            string colHeader = (groupInfo != null && groupInfo.ColumnIndex >= 0 && groupInfo.ColumnIndex < _columns.Count)
                                ? _columns[groupInfo.ColumnIndex].HeaderText
                                : "Group";
                            string groupText = $"{expandIcon}{colHeader}: {(groupInfo?.GroupKey ?? string.Empty)} ({groupInfo?.TotalDataRowCount ?? 0} items)";

                            var ftGroup = CreateFormattedText(groupText, ZeroWpfTheme.BoldTypeface, 12.0, ZeroWpfTheme.PrimaryAccent, dpi);
                            dc.DrawText(ftGroup, new Point(8 + indent, currentY + (_rowHeight - ftGroup.Height) / 2.0));

                            if (groupInfo != null && !string.IsNullOrEmpty(groupInfo.FormattedSummaryText))
                            {
                                var ftSummary = CreateFormattedText(groupInfo.FormattedSummaryText!, ZeroWpfTheme.BoldTypeface, 11.5, ZeroWpfTheme.TextSecondary, dpi);
                                double sX = 8 + indent + ftGroup.Width + 18.0;
                                if (sX + ftSummary.Width < width - ScrollBarThickness)
                                {
                                    dc.DrawText(ftSummary, new Point(sX, currentY + (_rowHeight - ftSummary.Height) / 2.0));
                                }
                            }

                            dc.DrawLine(ZeroWpfTheme.GridLinePen, new Point(0, currentY + _rowHeight - 0.5), new Point(width - ScrollBarThickness, currentY + _rowHeight - 0.5));
                            currentY += _rowHeight;
                            continue;
                        }
                    }

                    int modelRow = GetModelRowIndex(r);
                    if (modelRow < 0)
                    {
                        currentY += _rowHeight;
                        continue;
                    }

                    bool isSelected = IsVisualRowSelected(r);
                    bool isHovered = (r == _hoveredVisualRow && !isSelected);

                    Brush rowBrush = isSelected ? ZeroWpfTheme.SelectionBackground :
                                     isHovered ? ZeroWpfTheme.BgHover :
                                     ((r % 2 == 1) ? ZeroWpfTheme.BgInput : ZeroWpfTheme.BgCard);

                    if (RowStyle != null)
                    {
                        var styleArgs = RentStyleArgs(r, modelRow, -1, null, isSelected, false);
                        RowStyle.Invoke(this, styleArgs);
                        if (styleArgs.Background != null) rowBrush = styleArgs.Background;
                    }

                    // Row background
                    dc.DrawRectangle(rowBrush, null, new Rect(0, currentY, width - ScrollBarThickness, _rowHeight));

                    if (isSelected)
                    {
                        // Left active indicator strip
                        dc.DrawRectangle(ZeroWpfTheme.PrimaryAccent, null, new Rect(0, currentY, 3.5, _rowHeight));
                    }

                    // (A) Draw Unpinned Cells
                    double unpinnedX = gutterW + pinnedW - _scrollX;
                    for (int c = 0; c < totalCols; c++)
                    {
                        if (!_columns[c].IsVisible || _columns[c].IsPinned) continue;
                        int colW = colWidths[c];
                        if (colW <= 0) continue;

                        if (unpinnedX + colW > gutterW + pinnedW && unpinnedX < width - ScrollBarThickness)
                        {
                            cellBuffer.Reset();
                            cellBuffer.Alignment = _columns[c].Alignment;
                            if (_columns[c].IsUnbound)
                                GetCellValueResolved(modelRow, c, ref cellBuffer);
                            else
                                _dataSource.GetCellValue(modelRow, c, ref cellBuffer);
                            ApplyFormatRulesToBuffer(c, ref cellBuffer);

                            if (CellStyle != null)
                            {
                                var cellArgs = RentStyleArgs(r, modelRow, c, _columns[c], isSelected, false);
                                CellStyle.Invoke(this, cellArgs);
                                if (cellArgs.Background != null)
                                {
                                    dc.DrawRectangle(cellArgs.Background, null, new Rect(unpinnedX, currentY, colW, _rowHeight));
                                }
                            }

                            bool isBlockSelected = (_selectionMode == ZeroGridSelectionMode.Block && !_selectedBlock.IsEmpty && _selectedBlock.Contains(r, c));
                            if (isBlockSelected && !isSelected)
                            {
                                dc.DrawRectangle(ZeroWpfTheme.SelectionBackground, null, new Rect(unpinnedX, currentY, colW, _rowHeight));
                            }

                            bool isMerged = false;
                            if (_columns[c].AllowCellMerge && r > startRow)
                            {
                                int prevModel = GetModelRowIndex(r - 1);
                                if (prevModel >= 0)
                                {
                                    CellValueBuffer prevBuf = new CellValueBuffer();
                                    _dataSource.GetCellValue(prevModel, c, ref prevBuf);
                                    if (prevBuf.Text.SequenceEqual(cellBuffer.Text))
                                    {
                                        isMerged = true;
                                    }
                                }
                            }

                            if (cellBuffer.HasCustomBackground && !isSelected && !isBlockSelected)
                            {
                                var customBrush = GetPooledCellBrush(cellBuffer.BackColor, includeAlpha: true);
                                dc.DrawRectangle(customBrush, null, new Rect(unpinnedX, currentY, colW, _rowHeight));
                            }

                            if (_columns[c].ColumnType == GridColumnType.Boolean)
                            {
                                bool isChecked = IsTruthy(cellBuffer.Text);
                                DrawVectorCheckBox(dc, unpinnedX, currentY, colW, _rowHeight, isChecked, isSelected);
                            }
                            else if (cellBuffer.DataBarPercent >= 0.0f)
                            {
                                Brush? customBarBrush = cellBuffer.DataBarColor != 0
                                    ? GetPooledCellBrush(cellBuffer.DataBarColor, includeAlpha: false)
                                    : null;
                                DrawDataBar(dc, unpinnedX, currentY, colW, _rowHeight, cellBuffer.DataBarPercent, customBarBrush);
                                double iconPad = cellBuffer.HasIcon
                                    ? DrawFormatRuleIcon(dc, unpinnedX + 6, currentY, _rowHeight, cellBuffer.IconSetStyle, cellBuffer.IconIndex)
                                    : 0.0;
                                var textSpan = cellBuffer.Text;
                                if (!textSpan.IsEmpty)
                                {
                                    string text = cellBuffer.Text.ToString();
                                    Brush textBrush = (isSelected || isBlockSelected) ? ZeroWpfTheme.SelectionForeground : ZeroWpfTheme.TextPrimary;
                                    if (!isSelected && !isBlockSelected && cellBuffer.TextColor != 0)
                                        textBrush = GetPooledCellBrush(cellBuffer.TextColor, includeAlpha: false);
                                    Typeface tf = (isSelected || isBlockSelected || cellBuffer.IsBold) ? ZeroWpfTheme.BoldTypeface : ZeroWpfTheme.RegularTypeface;
                                    var ft = CreateFormattedText(text, tf, 12.0, textBrush, dpi, Math.Max(0, colW - 16 - iconPad));
                                    double textX = unpinnedX + 8 + iconPad;
                                    if (cellBuffer.Alignment == CellAlignment.Right) textX = unpinnedX + colW - ft.Width - 8;
                                    else if (cellBuffer.Alignment == CellAlignment.Center) textX = unpinnedX + iconPad + (colW - iconPad - ft.Width) / 2.0;
                                    double textY = currentY + (_rowHeight - ft.Height) / 2.0;
                                    dc.DrawText(ft, new Point(textX, textY));
                                }
                            }
                            else if (!cellBuffer.SparklineValues.IsEmpty || _columns[c].Sparkline != SparklineType.None)
                            {
                                SparklineType sType = _columns[c].Sparkline != SparklineType.None ? _columns[c].Sparkline : SparklineType.Line;
                                DrawSparkline(dc, unpinnedX, currentY, colW, _rowHeight, cellBuffer.SparklineValues, sType);
                            }
                            else if (!isMerged)
                            {
                                double iconPad = cellBuffer.HasIcon
                                    ? DrawFormatRuleIcon(dc, unpinnedX + 6, currentY, _rowHeight, cellBuffer.IconSetStyle, cellBuffer.IconIndex)
                                    : 0.0;
                                var textSpan = cellBuffer.Text;
                                if (!textSpan.IsEmpty)
                                {
                                    string text = cellBuffer.Text.ToString();
                                    Brush textBrush = (isSelected || isBlockSelected) ? ZeroWpfTheme.SelectionForeground : ZeroWpfTheme.TextPrimary;
                                    Typeface tf = (isSelected || isBlockSelected || cellBuffer.IsBold) ? ZeroWpfTheme.BoldTypeface : ZeroWpfTheme.RegularTypeface;

                                    if (!isSelected && !isBlockSelected && cellBuffer.TextColor != 0)
                                    {
                                        textBrush = GetPooledCellBrush(cellBuffer.TextColor, includeAlpha: false);
                                    }

                                    var ft = CreateFormattedText(text, tf, 12.0, textBrush, dpi, Math.Max(0, colW - 16 - iconPad));
                                    double textX = unpinnedX + 8 + iconPad;
                                    if (cellBuffer.Alignment == CellAlignment.Right) textX = unpinnedX + colW - ft.Width - 8;
                                    else if (cellBuffer.Alignment == CellAlignment.Center) textX = unpinnedX + iconPad + (colW - iconPad - ft.Width) / 2.0;

                                    double textY = currentY + (_rowHeight - ft.Height) / 2.0;
                                    dc.DrawText(ft, new Point(textX, textY));
                                }
                            }

                            if (isBlockSelected)
                            {
                                var blockPen = GetPooledPen(ZeroWpfTheme.PrimaryAccent, 1.5);
                                if (r == _selectedBlock.TopRow)
                                    dc.DrawLine(blockPen, new Point(unpinnedX, currentY), new Point(unpinnedX + colW, currentY));
                                if (r == _selectedBlock.BottomRow)
                                    dc.DrawLine(blockPen, new Point(unpinnedX, currentY + _rowHeight), new Point(unpinnedX + colW, currentY + _rowHeight));
                                if (c == _selectedBlock.LeftColumn)
                                    dc.DrawLine(blockPen, new Point(unpinnedX, currentY), new Point(unpinnedX, currentY + _rowHeight));
                                if (c == _selectedBlock.RightColumn)
                                    dc.DrawLine(blockPen, new Point(unpinnedX + colW, currentY), new Point(unpinnedX + colW, currentY + _rowHeight));
                            }

                            dc.DrawLine(ZeroWpfTheme.GridLinePen, new Point(unpinnedX + colW - 0.5, currentY), new Point(unpinnedX + colW - 0.5, currentY + _rowHeight));
                        }

                        unpinnedX += colW;
                    }

                    // (B) Draw Leading Gutter + Pinned Cells on top
                    double gutterX = 0;
                    if (_allowMasterDetail)
                    {
                        dc.DrawRectangle(rowBrush, null, new Rect(gutterX, currentY, _masterDetailColumnWidth, _rowHeight));
                        bool isExp = _expandedMasterRows.Contains(modelRow);
                        DrawMasterDetailGlyph(dc, gutterX + (_masterDetailColumnWidth - 14) / 2.0, currentY + (_rowHeight - 14) / 2.0, 14, isExp);
                        dc.DrawLine(ZeroWpfTheme.GridLinePen, new Point(gutterX + _masterDetailColumnWidth - 0.5, currentY), new Point(gutterX + _masterDetailColumnWidth - 0.5, currentY + _rowHeight));
                        gutterX += _masterDetailColumnWidth;
                    }
                    if (_showCheckBoxSelectorColumn)
                    {
                        dc.DrawRectangle(rowBrush, null, new Rect(gutterX, currentY, CheckBoxSelectorWidth, _rowHeight));
                        bool rowChecked = _selectionMode == ZeroGridSelectionMode.MultiRow && IsVisualRowSelected(r);
                        DrawVectorCheckBox(dc, gutterX, currentY, CheckBoxSelectorWidth, _rowHeight, rowChecked, isSelected);
                        dc.DrawLine(ZeroWpfTheme.GridLinePen, new Point(gutterX + CheckBoxSelectorWidth - 0.5, currentY), new Point(gutterX + CheckBoxSelectorWidth - 0.5, currentY + _rowHeight));
                        gutterX += CheckBoxSelectorWidth;
                    }

                    double pinnedX = gutterW;
                    for (int c = 0; c < totalCols; c++)
                    {
                        if (!_columns[c].IsVisible || !_columns[c].IsPinned) continue;
                        int colW = colWidths[c];
                        if (colW <= 0) continue;

                        cellBuffer.Reset();
                        cellBuffer.Alignment = _columns[c].Alignment;
                        if (_columns[c].IsUnbound)
                            GetCellValueResolved(modelRow, c, ref cellBuffer);
                        else
                            _dataSource.GetCellValue(modelRow, c, ref cellBuffer);
                        ApplyFormatRulesToBuffer(c, ref cellBuffer);

                        if (CellStyle != null)
                        {
                            var cellArgs = RentStyleArgs(r, modelRow, c, _columns[c], isSelected, false);
                            CellStyle.Invoke(this, cellArgs);
                            if (cellArgs.Background != null)
                            {
                                dc.DrawRectangle(cellArgs.Background, null, new Rect(pinnedX, currentY, colW, _rowHeight));
                            }
                        }

                        bool isBlockSelected = (_selectionMode == ZeroGridSelectionMode.Block && !_selectedBlock.IsEmpty && _selectedBlock.Contains(r, c));
                        if (isBlockSelected && !isSelected)
                        {
                            dc.DrawRectangle(ZeroWpfTheme.SelectionBackground, null, new Rect(pinnedX, currentY, colW, _rowHeight));
                        }

                        bool isMerged = false;
                        if (_columns[c].AllowCellMerge && r > startRow)
                        {
                            int prevModel = GetModelRowIndex(r - 1);
                            if (prevModel >= 0)
                            {
                                CellValueBuffer prevBuf = new CellValueBuffer();
                                _dataSource.GetCellValue(prevModel, c, ref prevBuf);
                                if (prevBuf.Text.SequenceEqual(cellBuffer.Text))
                                {
                                    isMerged = true;
                                }
                            }
                        }

                        if (cellBuffer.HasCustomBackground && !isSelected && !isBlockSelected)
                        {
                            var customBrush = GetPooledCellBrush(cellBuffer.BackColor, includeAlpha: true);
                            dc.DrawRectangle(customBrush, null, new Rect(pinnedX, currentY, colW, _rowHeight));
                        }

                        if (_columns[c].ColumnType == GridColumnType.Boolean)
                        {
                            bool isChecked = IsTruthy(cellBuffer.Text);
                            DrawVectorCheckBox(dc, pinnedX, currentY, colW, _rowHeight, isChecked, isSelected);
                        }
                        else if (cellBuffer.DataBarPercent >= 0.0f)
                        {
                            Brush? customBarBrush = cellBuffer.DataBarColor != 0
                                ? GetPooledCellBrush(cellBuffer.DataBarColor, includeAlpha: false)
                                : null;
                            DrawDataBar(dc, pinnedX, currentY, colW, _rowHeight, cellBuffer.DataBarPercent, customBarBrush);
                            double iconPad = cellBuffer.HasIcon
                                ? DrawFormatRuleIcon(dc, pinnedX + 6, currentY, _rowHeight, cellBuffer.IconSetStyle, cellBuffer.IconIndex)
                                : 0.0;
                            var textSpan = cellBuffer.Text;
                            if (!textSpan.IsEmpty)
                            {
                                string text = cellBuffer.Text.ToString();
                                Brush textBrush = (isSelected || isBlockSelected) ? ZeroWpfTheme.SelectionForeground : ZeroWpfTheme.TextPrimary;
                                if (!isSelected && !isBlockSelected && cellBuffer.TextColor != 0)
                                    textBrush = GetPooledCellBrush(cellBuffer.TextColor, includeAlpha: false);
                                Typeface tf = (isSelected || isBlockSelected || cellBuffer.IsBold) ? ZeroWpfTheme.BoldTypeface : ZeroWpfTheme.RegularTypeface;
                                var ft = CreateFormattedText(text, tf, 12.0, textBrush, dpi, Math.Max(0, colW - 16 - iconPad));
                                double textX = pinnedX + 8 + iconPad;
                                if (cellBuffer.Alignment == CellAlignment.Right) textX = pinnedX + colW - ft.Width - 8;
                                else if (cellBuffer.Alignment == CellAlignment.Center) textX = pinnedX + iconPad + (colW - iconPad - ft.Width) / 2.0;
                                double textY = currentY + (_rowHeight - ft.Height) / 2.0;
                                dc.DrawText(ft, new Point(textX, textY));
                            }
                        }
                        else if (!cellBuffer.SparklineValues.IsEmpty || _columns[c].Sparkline != SparklineType.None)
                        {
                            SparklineType sType = _columns[c].Sparkline != SparklineType.None ? _columns[c].Sparkline : SparklineType.Line;
                            DrawSparkline(dc, pinnedX, currentY, colW, _rowHeight, cellBuffer.SparklineValues, sType);
                        }
                        else if (!isMerged)
                        {
                            double iconPad = cellBuffer.HasIcon
                                ? DrawFormatRuleIcon(dc, pinnedX + 6, currentY, _rowHeight, cellBuffer.IconSetStyle, cellBuffer.IconIndex)
                                : 0.0;
                            var textSpan = cellBuffer.Text;
                            if (!textSpan.IsEmpty)
                            {
                                string text = cellBuffer.Text.ToString();
                                Brush textBrush = (isSelected || isBlockSelected) ? ZeroWpfTheme.SelectionForeground : ZeroWpfTheme.TextPrimary;
                                Typeface tf = (isSelected || isBlockSelected || cellBuffer.IsBold) ? ZeroWpfTheme.BoldTypeface : ZeroWpfTheme.RegularTypeface;

                                if (!isSelected && !isBlockSelected && cellBuffer.TextColor != 0)
                                {
                                    textBrush = GetPooledCellBrush(cellBuffer.TextColor, includeAlpha: false);
                                }

                                var ft = CreateFormattedText(text, tf, 12.0, textBrush, dpi, Math.Max(0, colW - 16 - iconPad));
                                double textX = pinnedX + 8 + iconPad;
                                if (cellBuffer.Alignment == CellAlignment.Right) textX = pinnedX + colW - ft.Width - 8;
                                else if (cellBuffer.Alignment == CellAlignment.Center) textX = pinnedX + iconPad + (colW - iconPad - ft.Width) / 2.0;

                                double textY = currentY + (_rowHeight - ft.Height) / 2.0;
                                dc.DrawText(ft, new Point(textX, textY));
                            }
                        }

                        if (isBlockSelected)
                        {
                            var blockPen = GetPooledPen(ZeroWpfTheme.PrimaryAccent, 1.5);
                            if (r == _selectedBlock.TopRow)
                                dc.DrawLine(blockPen, new Point(pinnedX, currentY), new Point(pinnedX + colW, currentY));
                            if (r == _selectedBlock.BottomRow)
                                dc.DrawLine(blockPen, new Point(pinnedX, currentY + _rowHeight), new Point(pinnedX + colW, currentY + _rowHeight));
                            if (c == _selectedBlock.LeftColumn)
                                dc.DrawLine(blockPen, new Point(pinnedX, currentY), new Point(pinnedX, currentY + _rowHeight));
                            if (c == _selectedBlock.RightColumn)
                                dc.DrawLine(blockPen, new Point(pinnedX + colW, currentY), new Point(pinnedX + colW, currentY + _rowHeight));
                        }

                        dc.DrawLine(ZeroWpfTheme.GridLinePen, new Point(pinnedX + colW - 0.5, currentY), new Point(pinnedX + colW - 0.5, currentY + _rowHeight));

                        pinnedX += colW;
                    }

                    // Row horizontal border
                    dc.DrawLine(ZeroWpfTheme.GridLinePen, new Point(0, currentY + _rowHeight - 0.5), new Point(width - ScrollBarThickness, currentY + _rowHeight - 0.5));
                    currentY += _rowHeight;

                    if (_allowMasterDetail && _expandedMasterRows.Contains(modelRow) && currentY < totalTopOffset + clientDataH)
                    {
                        currentY += DrawExpandedDetailRegion(dc, r, modelRow, currentY, width, dpi);
                    }
                }

                if (pinnedW > 0)
                {
                    dc.DrawLine(GetPooledPen(ZeroWpfTheme.PrimaryAccent, 2.0), new Point(gutterW + pinnedW - 1, totalTopOffset), new Point(gutterW + pinnedW - 1, height - footerH));
                }
            }
            else
            {
                // Empty state
                var emptyTitle = CreateFormattedText("No records to display", ZeroWpfTheme.BoldTypeface, 14.0, ZeroWpfTheme.TextSecondary, dpi);
                var emptySub = CreateFormattedText("Try adjusting your filters or loading sample data", ZeroWpfTheme.RegularTypeface, 12.0, ZeroWpfTheme.TextMuted, dpi);

                double midY = (totalTopOffset + height - footerH) / 2.0 - 20;
                dc.DrawText(emptyTitle, new Point((width - emptyTitle.Width) / 2.0, midY));
                dc.DrawText(emptySub, new Point((width - emptySub.Width) / 2.0, midY + 24));
            }

            // 3. Render Header Row (Always pinned on top)
            if (ShowGroupPanel && groupPanelH > 0)
            {
                dc.DrawRectangle(ZeroWpfTheme.BgInput, null, new Rect(0, 0, width, groupPanelH));
                dc.DrawLine(ZeroWpfTheme.BorderPen, new Point(0, groupPanelH - 0.5), new Point(width, groupPanelH - 0.5));

                _groupChipBounds.Clear();

                if (_groupColumnIndices.Length == 0)
                {
                    var phText = CreateFormattedText("Drag a column header here to group by that column", ZeroWpfTheme.RegularTypeface, 11.5, ZeroWpfTheme.TextMuted, dpi);
                    dc.DrawText(phText, new Point(14, (groupPanelH - phText.Height) / 2.0));
                }
                else
                {
                    double chipX = 12;
                    for (int i = 0; i < _groupColumnIndices.Length; i++)
                    {
                        int colIdx = _groupColumnIndices[i];
                        string colName = (colIdx >= 0 && colIdx < _columns.Count) ? _columns[colIdx].HeaderText : $"Col {colIdx}";
                        var cft = CreateFormattedText(colName, ZeroWpfTheme.BoldTypeface, 11.0, ZeroWpfTheme.TextPrimary, dpi);
                        double chipW = cft.Width + 32;
                        double chipY = 4;
                        double chipH = groupPanelH - 8;
                        Rect chipRect = new Rect(chipX, chipY, chipW, chipH);
                        Rect closeRect = new Rect(chipX + chipW - 18, chipY, 16, chipH);

                        dc.DrawRoundedRectangle(ZeroWpfTheme.BgCard, GetPooledPen(ZeroWpfTheme.PrimaryAccent, 1.2), chipRect, 4, 4);
                        dc.DrawText(cft, new Point(chipX + 8, chipY + (chipH - cft.Height) / 2.0));

                        var xft = CreateFormattedText("✕", ZeroWpfTheme.BoldTypeface, 10.5, ZeroWpfTheme.TextSecondary, dpi);
                        dc.DrawText(xft, new Point(closeRect.X + (closeRect.Width - xft.Width) / 2.0, chipY + (chipH - xft.Height) / 2.0));

                        _groupChipBounds.Add(new GroupChipInfo { ColumnIndex = colIdx, ChipRect = chipRect, CloseRect = closeRect });
                        chipX += chipW + 8;
                    }
                }
            }

            dc.DrawRectangle(ZeroWpfTheme.BgCard, null, new Rect(0, groupPanelH, width, effHeaderH));
            dc.DrawLine(ZeroWpfTheme.BorderPen, new Point(0, groupPanelH + effHeaderH - 0.5), new Point(width, groupPanelH + effHeaderH - 0.5));

            if (_bands.Count > 0)
            {
                var bandEntries = GridBand.ComputeLayout(_bands, (int)(pinnedW - _scrollX), groupPanelH, _headerHeight, bandDepth);
                for (int b = 0; b < bandEntries.Count; b++)
                {
                    var entry = bandEntries[b];
                    if (entry.X + entry.Width > 0 && entry.X < width)
                    {
                        Rect bRect = new Rect(entry.X, entry.Y, entry.Width, entry.Height);
                        dc.DrawRectangle(ZeroWpfTheme.BgInput, null, bRect);
                        var bft = CreateFormattedText(entry.Band.Title, ZeroWpfTheme.BoldTypeface, 12.0, ZeroWpfTheme.TextPrimary, dpi);
                        dc.DrawText(bft, new Point(entry.X + (entry.Width - bft.Width) / 2.0, entry.Y + (entry.Height - bft.Height) / 2.0));
                        dc.DrawLine(ZeroWpfTheme.GridLinePen, new Point(entry.X + entry.Width - 0.5, entry.Y), new Point(entry.X + entry.Width - 0.5, entry.Y + entry.Height));
                        dc.DrawLine(ZeroWpfTheme.GridLinePen, new Point(entry.X, entry.Y + entry.Height - 0.5), new Point(entry.X + entry.Width, entry.Y + entry.Height - 0.5));
                    }
                }
            }

            _columnFilterButtonBounds.Clear();

            // (A) Draw Unpinned Headers
            double unpinnedHdrX = gutterW + pinnedW - _scrollX;
            for (int c = 0; c < totalCols; c++)
            {
                if (!_columns[c].IsVisible || _columns[c].IsPinned) continue;
                int colW = colWidths[c];
                if (colW <= 0) continue;

                if (unpinnedHdrX + colW > gutterW + pinnedW && unpinnedHdrX < width - ScrollBarThickness)
                {
                    string headerText = _columns[c].HeaderText;
                    if (_isSorting && _sortingColumnIndex == c) headerText += " ⏳";
                    else if (_columns[c].SortOrder == SortDirection.Ascending) headerText += " ▲";
                    else if (_columns[c].SortOrder == SortDirection.Descending) headerText += " ▼";

                    var hft = CreateFormattedText(headerText, ZeroWpfTheme.BoldTypeface, 12.0, ZeroWpfTheme.TextPrimary, dpi);
                    double hTextX = unpinnedHdrX + 8;
                    if (_columns[c].Alignment == CellAlignment.Right) hTextX = unpinnedHdrX + colW - hft.Width - 24;
                    else if (_columns[c].Alignment == CellAlignment.Center) hTextX = unpinnedHdrX + (colW - hft.Width) / 2.0;

                    double hTextY = groupPanelH + bandH + (_headerHeight - hft.Height) / 2.0;
                    dc.DrawText(hft, new Point(hTextX, hTextY));

                    if (_columns[c].AllowFiltering)
                    {
                        Rect filterBtnRect = new Rect(unpinnedHdrX + colW - 20, groupPanelH + bandH + (_headerHeight - 14) / 2.0, 16, 14);
                        _columnFilterButtonBounds[c] = filterBtnRect;

                        bool isFiltered = IsColumnFiltered(c);
                        Brush fBrush = isFiltered ? ZeroWpfTheme.PrimaryAccent : ZeroWpfTheme.TextMuted;
                        var ftFilter = CreateFormattedText("▼", ZeroWpfTheme.BoldTypeface, 8.5, fBrush, dpi);
                        dc.DrawText(ftFilter, new Point(filterBtnRect.X + (filterBtnRect.Width - ftFilter.Width) / 2.0, filterBtnRect.Y + (filterBtnRect.Height - ftFilter.Height) / 2.0));
                    }

                    dc.DrawLine(ZeroWpfTheme.GridLinePen, new Point(unpinnedHdrX + colW - 0.5, groupPanelH + bandH + 4), new Point(unpinnedHdrX + colW - 0.5, groupPanelH + bandH + _headerHeight - 4));
                }

                unpinnedHdrX += colW;
            }

            // (B) Draw Leading Gutter + Pinned Headers
            if (_showCheckBoxSelectorColumn)
            {
                double cbLeft = _allowMasterDetail ? _masterDetailColumnWidth : 0;
                bool allChecked = VisualRowCount > 0 && SelectedRowCount == VisualRowCount;
                DrawVectorCheckBox(dc, cbLeft, groupPanelH + bandH, CheckBoxSelectorWidth, _headerHeight, allChecked, false);
                dc.DrawLine(ZeroWpfTheme.GridLinePen, new Point(cbLeft + CheckBoxSelectorWidth - 0.5, groupPanelH + bandH + 4), new Point(cbLeft + CheckBoxSelectorWidth - 0.5, groupPanelH + bandH + _headerHeight - 4));
            }

            double pinnedHdrX = gutterW;
            for (int c = 0; c < totalCols; c++)
            {
                if (!_columns[c].IsVisible || !_columns[c].IsPinned) continue;
                int colW = colWidths[c];
                if (colW <= 0) continue;

                string headerText = _columns[c].HeaderText;
                if (_isSorting && _sortingColumnIndex == c) headerText += " ⏳";
                else if (_columns[c].SortOrder == SortDirection.Ascending) headerText += " ▲";
                else if (_columns[c].SortOrder == SortDirection.Descending) headerText += " ▼";

                var hft = CreateFormattedText(headerText, ZeroWpfTheme.BoldTypeface, 12.0, ZeroWpfTheme.TextPrimary, dpi);
                double hTextX = pinnedHdrX + 8;
                if (_columns[c].Alignment == CellAlignment.Right) hTextX = pinnedHdrX + colW - hft.Width - 24;
                else if (_columns[c].Alignment == CellAlignment.Center) hTextX = pinnedHdrX + (colW - hft.Width) / 2.0;

                double hTextY = groupPanelH + bandH + (_headerHeight - hft.Height) / 2.0;
                dc.DrawText(hft, new Point(hTextX, hTextY));

                if (_columns[c].AllowFiltering)
                {
                    Rect filterBtnRect = new Rect(pinnedHdrX + colW - 20, groupPanelH + bandH + (_headerHeight - 14) / 2.0, 16, 14);
                    _columnFilterButtonBounds[c] = filterBtnRect;

                    bool isFiltered = IsColumnFiltered(c);
                    Brush fBrush = isFiltered ? ZeroWpfTheme.PrimaryAccent : ZeroWpfTheme.TextMuted;
                    var ftFilter = CreateFormattedText("▼", ZeroWpfTheme.BoldTypeface, 8.5, fBrush, dpi);
                    dc.DrawText(ftFilter, new Point(filterBtnRect.X + (filterBtnRect.Width - ftFilter.Width) / 2.0, filterBtnRect.Y + (filterBtnRect.Height - ftFilter.Height) / 2.0));
                }

                dc.DrawLine(ZeroWpfTheme.GridLinePen, new Point(pinnedHdrX + colW - 0.5, groupPanelH + bandH + 4), new Point(pinnedHdrX + colW - 0.5, groupPanelH + bandH + _headerHeight - 4));

                pinnedHdrX += colW;
            }

            if (pinnedW > 0)
            {
                dc.DrawLine(GetPooledPen(ZeroWpfTheme.PrimaryAccent, 2.0), new Point(gutterW + pinnedW - 1, groupPanelH), new Point(gutterW + pinnedW - 1, groupPanelH + effHeaderH));
            }

            RenderAutoFilterRow(dc, width, colWidths, pinnedW, gutterW, dpi);

            if (_isDraggingHeader && _dragSourceColumn != null)
            {
                if (_dragAdorner == null || !_dragAdorner.IsVisible)
                {
                    string dragText = _dragSourceColumn.HeaderText;
                    Brush badgeBg = _dragAction == GridColumnDragAction.Hide ? ZeroWpfTheme.DangerAccent : ZeroWpfTheme.PrimaryAccent;
                    var dft = CreateFormattedText(dragText, ZeroWpfTheme.BoldTypeface, 11.5, Brushes.White, dpi);
                    double badgeW = dft.Width + 24;
                    double badgeH = 26;
                    Rect badgeRect = new Rect(_currentMousePos.X - badgeW / 2.0, _currentMousePos.Y - badgeH / 2.0, badgeW, badgeH);
                    dc.DrawRoundedRectangle(badgeBg, GetPooledPen(Brushes.White, 1.0), badgeRect, 4, 4);
                    dc.DrawText(dft, new Point(badgeRect.X + 12, badgeRect.Y + (badgeH - dft.Height) / 2.0));
                }

                if ((_dragAction == GridColumnDragAction.Reorder || _dragAction == GridColumnDragAction.Restore) &&
                    _reorderDropTargetIndex >= 0)
                {
                    double indicatorX = GetColumnHeaderScreenX(_reorderDropTargetIndex, _dragTargetIsPinnedZone);
                    indicatorX = Math.Max(2, Math.Min(width - ScrollBarThickness - 2, indicatorX));
                    double indicatorY = groupPanelH + bandH;
                    double indicatorH = _headerHeight;
                    Pen indicatorPen = GetPooledPen(ZeroWpfTheme.PrimaryAccent, 2.5);
                    dc.DrawLine(indicatorPen, new Point(indicatorX, indicatorY), new Point(indicatorX, indicatorY + indicatorH));

                    StreamGeometry markerGeo = new StreamGeometry();
                    using (var ctx = markerGeo.Open())
                    {
                        ctx.BeginFigure(new Point(indicatorX - 5, indicatorY), true, true);
                        ctx.LineTo(new Point(indicatorX + 5, indicatorY), true, false);
                        ctx.LineTo(new Point(indicatorX, indicatorY + 6), true, false);

                        ctx.BeginFigure(new Point(indicatorX - 5, indicatorY + indicatorH), true, true);
                        ctx.LineTo(new Point(indicatorX + 5, indicatorY + indicatorH), true, false);
                        ctx.LineTo(new Point(indicatorX, indicatorY + indicatorH - 6), true, false);
                    }
                    markerGeo.Freeze();
                    dc.DrawGeometry(ZeroWpfTheme.PrimaryAccent, null, markerGeo);
                }
            }

            // 4. Render Footer Summary Bar (if enabled)
            if (ShowFooter && footerH > 0)
            {
                double footerY = height - footerH;
                dc.DrawRectangle(ZeroWpfTheme.BgCard, null, new Rect(0, footerY, width, footerH));
                dc.DrawLine(ZeroWpfTheme.BorderPen, new Point(0, footerY), new Point(width, footerY));

                // (A) Unpinned Footers
                double unpinnedFootX = pinnedW - _scrollX;
                for (int c = 0; c < totalCols; c++)
                {
                    if (!_columns[c].IsVisible || _columns[c].IsPinned) continue;
                    int colW = colWidths[c];
                    if (colW <= 0) continue;

                    if (unpinnedFootX + colW > pinnedW && unpinnedFootX < width - ScrollBarThickness)
                    {
                        string sText = GetColumnSummaryText(c);
                        if (!string.IsNullOrEmpty(sText))
                        {
                            var sft = CreateFormattedText(sText, ZeroWpfTheme.BoldTypeface, 12.0, ZeroWpfTheme.TextPrimary, dpi);
                            double sX = unpinnedFootX + 8;
                            if (_columns[c].Alignment == CellAlignment.Right) sX = unpinnedFootX + colW - sft.Width - 8;
                            else if (_columns[c].Alignment == CellAlignment.Center) sX = unpinnedFootX + (colW - sft.Width) / 2.0;

                            double sY = footerY + (footerH - sft.Height) / 2.0;
                            dc.DrawText(sft, new Point(sX, sY));
                        }
                        dc.DrawLine(ZeroWpfTheme.GridLinePen, new Point(unpinnedFootX + colW - 0.5, footerY + 4), new Point(unpinnedFootX + colW - 0.5, footerY + footerH - 4));
                    }
                    unpinnedFootX += colW;
                }

                // (B) Pinned Footers
                double pinnedFootX = 0;
                for (int c = 0; c < totalCols; c++)
                {
                    if (!_columns[c].IsVisible || !_columns[c].IsPinned) continue;
                    int colW = colWidths[c];
                    if (colW <= 0) continue;

                    string sText = GetColumnSummaryText(c);
                    if (!string.IsNullOrEmpty(sText))
                    {
                        var sft = CreateFormattedText(sText, ZeroWpfTheme.BoldTypeface, 12.0, ZeroWpfTheme.TextPrimary, dpi);
                        double sX = pinnedFootX + 8;
                        if (_columns[c].Alignment == CellAlignment.Right) sX = pinnedFootX + colW - sft.Width - 8;
                        else if (_columns[c].Alignment == CellAlignment.Center) sX = pinnedFootX + (colW - sft.Width) / 2.0;

                        double sY = footerY + (footerH - sft.Height) / 2.0;
                        dc.DrawText(sft, new Point(sX, sY));
                    }
                    dc.DrawLine(ZeroWpfTheme.GridLinePen, new Point(pinnedFootX + colW - 0.5, footerY + 4), new Point(pinnedFootX + colW - 0.5, footerY + footerH - 4));

                    pinnedFootX += colW;
                }

                if (pinnedW > 0)
                {
                    dc.DrawLine(GetPooledPen(ZeroWpfTheme.PrimaryAccent, 2.0), new Point(pinnedW - 1, footerY), new Point(pinnedW - 1, height));
                }
            }

            // 5. Render Slim Modern ScrollBar
            RenderSlimScrollBar(dc, width, height);
        }


        private void RenderSlimScrollBar(DrawingContext dc, double width, double height)
        {
            int footerH = ShowFooter ? _footerHeight : 0;
            int totalRows = VisualRowCount;
            int totalH = totalRows * _rowHeight;
            int topOffset = TotalTopOffset;
            double clientH = Math.Max(0, height - topOffset - footerH);

            if (totalH <= clientH || clientH <= 0) return;

            double trackX = width - ScrollBarThickness;
            double trackY = topOffset;
            double trackH = clientH;

            // Track background
            dc.DrawRectangle(ZeroWpfTheme.BgInput, null, new Rect(trackX, trackY, ScrollBarThickness, trackH));

            // Thumb
            double thumbH = Math.Max(20, (clientH / totalH) * trackH);
            double maxScroll = totalH - clientH;
            double thumbRatio = Math.Min(1.0, Math.Max(0.0, (double)_scrollY / maxScroll));
            double thumbY = trackY + thumbRatio * (trackH - thumbH);

            Brush thumbBrush = (_isDraggingVThumb || _isVThumbHovered) ? ZeroWpfTheme.PrimaryAccent : ZeroWpfTheme.TextMuted;
            dc.DrawRoundedRectangle(thumbBrush, null, new Rect(trackX + 1, thumbY, ScrollBarThickness - 2, thumbH), 3, 3);
        }
    }
}
