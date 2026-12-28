using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ZeroUI.Wpf.Base;
using ZeroUI.Wpf.Theme;

namespace ZeroUI.Wpf.Layout
{
    public class LayoutControlItem
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string LabelText { get; set; } = string.Empty;
        public UIElement Control { get; set; }
        public bool IsRequired { get; set; }
        public int? CustomLabelWidth { get; set; }
        public int ColumnSpan { get; set; } = 1;
        public bool Visible { get; set; } = true;
        public string? ToolTipText { get; set; }

        public LayoutControlItem(string labelText, UIElement control, bool isRequired = false, int columnSpan = 1)
        {
            LabelText = labelText;
            Control = control ?? throw new ArgumentNullException(nameof(control));
            IsRequired = isRequired;
            ColumnSpan = Math.Max(1, columnSpan);
        }
    }

    public class LayoutControlGroup
    {
        private readonly List<LayoutControlItem> _items = new List<LayoutControlItem>();
        private bool _isExpanded = true;
        private int _activeTabIndex;

        public string Title { get; set; }
        public int ColumnsCount { get; set; } = 2;
        public bool IsCollapsible { get; set; } = true;
        public bool IsTabbedGroup { get; set; }
        public string TabKey { get; set; } = string.Empty;

        public bool IsExpanded
        {
            get => _isExpanded;
            set
            {
                if (_isExpanded != value)
                {
                    _isExpanded = value;
                    ExpandedChanged?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        public int ActiveTabIndex
        {
            get => _activeTabIndex;
            set
            {
                int next = Math.Max(0, value);
                if (_activeTabIndex != next)
                {
                    _activeTabIndex = next;
                    ExpandedChanged?.Invoke(this, EventArgs.Empty);
                }
            }
        }

        public IReadOnlyList<LayoutControlItem> Items => _items;
        internal List<LayoutControlItem> MutableItems => _items;

        internal event EventHandler? ItemsChanged;
        internal event EventHandler? ExpandedChanged;

        public LayoutControlGroup(string title, int columnsCount = 2, bool isCollapsible = true)
        {
            Title = title;
            ColumnsCount = Math.Max(1, columnsCount);
            IsCollapsible = isCollapsible;
        }

        public LayoutControlItem AddItem(string labelText, UIElement control, bool isRequired = false, int columnSpan = 1)
        {
            var item = new LayoutControlItem(labelText, control, isRequired, columnSpan);
            _items.Add(item);
            ItemsChanged?.Invoke(this, EventArgs.Empty);
            return item;
        }

        public void RemoveItem(LayoutControlItem item)
        {
            if (_items.Remove(item)) ItemsChanged?.Invoke(this, EventArgs.Empty);
        }

        public void Clear()
        {
            _items.Clear();
            ItemsChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Enterprise form layout builder mirroring WinForms <c>ZLayoutControl</c>.
    /// Supports responsive multi-column groups, collapsible/tabbed sections, runtime customization, and JSON persistence.
    /// </summary>
    public class ZLayoutControl : WpfControlBase
    {
        private readonly ScrollViewer _scroller;
        private readonly StackPanel _groupsPanel;
        private readonly List<LayoutControlGroup> _groups = new List<LayoutControlGroup>();
        private int _defaultLabelWidth = 130;
        private int _itemHeight = 32;
        private int _rowSpacing = 8;
        private int _columnSpacing = 16;
        private bool _isLayoutSuspended;
        private bool _isCustomizationMode;
        private string? _defaultSnapshotJson;

        public event EventHandler? CustomizationChanged;

        public ZLayoutControl()
        {
            _groupsPanel = new StackPanel { Margin = new Thickness(12) };
            _scroller = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = _groupsPanel
            };
            AddVisualChild(_scroller);
            AddLogicalChild(_scroller);
            OnThemeChanged();
        }

        protected override int VisualChildrenCount => 1;
        protected override Visual GetVisualChild(int index) => _scroller;

        protected override Size MeasureOverride(Size availableSize)
        {
            _scroller.Measure(availableSize);
            return _scroller.DesiredSize;
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            _scroller.Arrange(new Rect(finalSize));
            return finalSize;
        }

        public int DefaultLabelWidth
        {
            get => _defaultLabelWidth;
            set { _defaultLabelWidth = Math.Max(60, value); PerformSmartLayout(); }
        }

        public int ItemHeight
        {
            get => _itemHeight;
            set { _itemHeight = Math.Max(24, value); PerformSmartLayout(); }
        }

        public int RowSpacing
        {
            get => _rowSpacing;
            set { _rowSpacing = Math.Max(2, value); PerformSmartLayout(); }
        }

        public int ColumnSpacing
        {
            get => _columnSpacing;
            set { _columnSpacing = Math.Max(4, value); PerformSmartLayout(); }
        }

        public bool IsCustomizationMode
        {
            get => _isCustomizationMode;
            set
            {
                if (_isCustomizationMode != value)
                {
                    _isCustomizationMode = value;
                    if (value && string.IsNullOrEmpty(_defaultSnapshotJson))
                        _defaultSnapshotJson = ExportLayoutJson();
                    CustomizationChanged?.Invoke(this, EventArgs.Empty);
                    PerformSmartLayout();
                }
            }
        }

        public IReadOnlyList<LayoutControlGroup> Groups => _groups;

        public LayoutControlGroup AddGroup(string title, int columnsCount = 2, bool isCollapsible = true)
        {
            var group = new LayoutControlGroup(title, columnsCount, isCollapsible);
            group.ItemsChanged += (s, e) => PerformSmartLayout();
            group.ExpandedChanged += (s, e) => PerformSmartLayout();
            _groups.Add(group);
            PerformSmartLayout();
            return group;
        }

        public void RemoveGroup(LayoutControlGroup group)
        {
            if (_groups.Remove(group)) PerformSmartLayout();
        }

        public void ClearGroups()
        {
            _groups.Clear();
            _groupsPanel.Children.Clear();
        }

        public void BeginLayoutUpdate() => _isLayoutSuspended = true;

        public void EndLayoutUpdate()
        {
            _isLayoutSuspended = false;
            PerformSmartLayout();
        }

        public void ReorderGroup(int fromIndex, int toIndex)
        {
            if (fromIndex < 0 || fromIndex >= _groups.Count || toIndex < 0 || toIndex >= _groups.Count || fromIndex == toIndex)
                return;
            var grp = _groups[fromIndex];
            _groups.RemoveAt(fromIndex);
            _groups.Insert(toIndex, grp);
            PerformSmartLayout();
            CustomizationChanged?.Invoke(this, EventArgs.Empty);
        }

        public bool ReorderItem(LayoutControlGroup group, int fromIndex, int toIndex)
        {
            if (group == null) return false;
            var list = group.MutableItems;
            if (fromIndex < 0 || fromIndex >= list.Count || toIndex < 0 || toIndex >= list.Count || fromIndex == toIndex)
                return false;
            var item = list[fromIndex];
            list.RemoveAt(fromIndex);
            list.Insert(toIndex, item);
            PerformSmartLayout();
            CustomizationChanged?.Invoke(this, EventArgs.Empty);
            return true;
        }

        public void ResetLayoutToDefaults()
        {
            if (!string.IsNullOrEmpty(_defaultSnapshotJson))
                ImportLayoutJson(_defaultSnapshotJson!);
            else
            {
                foreach (var g in _groups)
                {
                    g.IsExpanded = true;
                    foreach (var it in g.Items) it.Visible = true;
                }
                PerformSmartLayout();
            }
            CustomizationChanged?.Invoke(this, EventArgs.Empty);
        }

        public void PerformSmartLayout()
        {
            if (_isLayoutSuspended) return;

            // Detach UIElements cleanly before rebuilding visual containers
            foreach (UIElement child in _groupsPanel.Children)
            {
                DetachControlsRecursive(child);
            }
            _groupsPanel.Children.Clear();

            foreach (var grp in _groups)
            {
                var cardStack = new StackPanel();
                var headerText = new TextBlock
                {
                    Text = (grp.IsCollapsible ? (grp.IsExpanded ? "▼ " : "► ") : "■ ") + grp.Title,
                    FontWeight = FontWeights.SemiBold,
                    FontSize = 13,
                    Foreground = ZeroWpfTheme.TextPrimary,
                    Margin = new Thickness(12, 8, 12, 8)
                };
                var header = new Border
                {
                    Background = ZeroWpfTheme.BgInput,
                    Child = headerText
                };
                if (grp.IsCollapsible)
                {
                    header.MouseLeftButtonDown += (s, e) => grp.IsExpanded = !grp.IsExpanded;
                }
                cardStack.Children.Add(header);

                if (grp.IsExpanded)
                {
                    var body = new Grid { Margin = new Thickness(12) };
                    int cols = Math.Max(1, grp.ColumnsCount);
                    for (int c = 0; c < cols; c++)
                    {
                        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    }

                    int row = 0;
                    int col = 0;
                    body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

                    foreach (var itm in grp.Items)
                    {
                        if (!itm.Visible) continue;
                        int span = Math.Min(Math.Max(1, itm.ColumnSpan), cols);
                        if (col + span > cols)
                        {
                            row++;
                            col = 0;
                            body.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                        }

                        var slot = new Grid
                        {
                            Margin = new Thickness(col == 0 ? 0 : _columnSpacing / 2.0, row == 0 ? 0 : _rowSpacing, col + span >= cols ? 0 : _columnSpacing / 2.0, 0),
                            MinHeight = _itemHeight
                        };
                        slot.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(itm.CustomLabelWidth ?? _defaultLabelWidth) });
                        slot.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                        var lbl = new TextBlock
                        {
                            Text = itm.LabelText + (itm.IsRequired ? " *" : string.Empty),
                            Foreground = itm.IsRequired ? ZeroWpfTheme.TextPrimary : ZeroWpfTheme.TextSecondary,
                            VerticalAlignment = VerticalAlignment.Center,
                            HorizontalAlignment = HorizontalAlignment.Right,
                            Margin = new Thickness(0, 0, 8, 0),
                            ToolTip = itm.ToolTipText
                        };
                        Grid.SetColumn(lbl, 0);
                        slot.Children.Add(lbl);

                        DetachFromParent(itm.Control);
                        Grid.SetColumn(itm.Control, 1);
                        slot.Children.Add(itm.Control);

                        Grid.SetRow(slot, row);
                        Grid.SetColumn(slot, col);
                        Grid.SetColumnSpan(slot, span);
                        body.Children.Add(slot);

                        col += span;
                    }

                    cardStack.Children.Add(body);
                }

                var card = new Border
                {
                    Background = ZeroWpfTheme.BgCard,
                    BorderBrush = ZeroWpfTheme.BorderDefault,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(6),
                    Margin = new Thickness(0, 0, 0, 12),
                    Child = cardStack
                };
                _groupsPanel.Children.Add(card);
            }
        }

        private static void DetachFromParent(UIElement element)
        {
            if (VisualTreeHelper.GetParent(element) is Panel p)
                p.Children.Remove(element);
            else if (element is FrameworkElement fe && fe.Parent is Panel fp)
                fp.Children.Remove(element);
        }

        private static void DetachControlsRecursive(UIElement element)
        {
            if (element is Panel p)
            {
                var copy = new UIElement[p.Children.Count];
                p.Children.CopyTo(copy, 0);
                foreach (var child in copy)
                    DetachControlsRecursive(child);
                p.Children.Clear();
            }
            else if (element is Decorator d && d.Child != null)
            {
                DetachControlsRecursive(d.Child);
                d.Child = null;
            }
        }

        public string ExportLayoutJson()
        {
            var sb = new StringBuilder();
            sb.Append("{\"groups\":[");
            for (int i = 0; i < _groups.Count; i++)
            {
                if (i > 0) sb.Append(',');
                var g = _groups[i];
                sb.Append("{\"title\":\"").Append(Escape(g.Title)).Append("\",");
                sb.Append("\"columns\":").Append(g.ColumnsCount).Append(',');
                sb.Append("\"expanded\":").Append(g.IsExpanded ? "true" : "false").Append(',');
                sb.Append("\"isTabbed\":").Append(g.IsTabbedGroup ? "true" : "false").Append(',');
                sb.Append("\"activeTabIndex\":").Append(g.ActiveTabIndex).Append(',');
                sb.Append("\"items\":[");
                for (int j = 0; j < g.Items.Count; j++)
                {
                    if (j > 0) sb.Append(',');
                    var it = g.Items[j];
                    sb.Append("{\"id\":\"").Append(Escape(it.Id ?? string.Empty)).Append("\",");
                    sb.Append("\"labelText\":\"").Append(Escape(it.LabelText ?? string.Empty)).Append("\",");
                    sb.Append("\"visible\":").Append(it.Visible ? "true" : "false").Append(',');
                    sb.Append("\"columnSpan\":").Append(it.ColumnSpan).Append('}');
                }
                sb.Append("]}");
            }
            sb.Append("]}");
            return sb.ToString();
        }

        public void ImportLayoutJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return;

            var reordered = new List<LayoutControlGroup>();
            foreach (var group in _groups)
            {
                string token = "\"title\":\"" + Escape(group.Title) + "\"";
                int idx = json.IndexOf(token, StringComparison.Ordinal);
                if (idx < 0) continue;
                int nextGroup = json.IndexOf("{\"title\":\"", idx + token.Length, StringComparison.Ordinal);
                string slice = json.Substring(idx, (nextGroup > idx ? nextGroup : json.Length) - idx);

                if (TryReadInt(slice, "\"columns\":", out int cols)) group.ColumnsCount = Math.Max(1, cols);
                if (TryReadBool(slice, "\"expanded\":", out bool expanded)) group.IsExpanded = expanded;
                if (TryReadBool(slice, "\"isTabbed\":", out bool isTabbed)) group.IsTabbedGroup = isTabbed;
                if (TryReadInt(slice, "\"activeTabIndex\":", out int tabIdx)) group.ActiveTabIndex = Math.Max(0, tabIdx);

                foreach (var it in group.Items)
                {
                    string itemToken = "\"id\":\"" + Escape(it.Id ?? string.Empty) + "\"";
                    int itemIdx = slice.IndexOf(itemToken, StringComparison.Ordinal);
                    if (itemIdx < 0 && !string.IsNullOrEmpty(it.LabelText))
                    {
                        itemToken = "\"labelText\":\"" + Escape(it.LabelText) + "\"";
                        itemIdx = slice.IndexOf(itemToken, StringComparison.Ordinal);
                    }
                    if (itemIdx < 0) continue;
                    int objEnd = slice.IndexOf('}', itemIdx);
                    if (objEnd <= itemIdx) continue;
                    string itemSlice = slice.Substring(itemIdx, objEnd - itemIdx + 1);
                    if (TryReadBool(itemSlice, "\"visible\":", out bool visible)) it.Visible = visible;
                    if (TryReadInt(itemSlice, "\"columnSpan\":", out int span)) it.ColumnSpan = Math.Max(1, span);
                }
                reordered.Add(group);
            }

            if (reordered.Count > 0)
            {
                reordered.Sort((a, b) =>
                    json.IndexOf("\"title\":\"" + Escape(a.Title) + "\"", StringComparison.Ordinal)
                        .CompareTo(json.IndexOf("\"title\":\"" + Escape(b.Title) + "\"", StringComparison.Ordinal)));
                foreach (var g in _groups)
                {
                    if (!reordered.Contains(g)) reordered.Add(g);
                }
                _groups.Clear();
                _groups.AddRange(reordered);
            }

            PerformSmartLayout();
        }

        private static bool TryReadBool(string text, string key, out bool value)
        {
            value = false;
            int idx = text.IndexOf(key, StringComparison.Ordinal);
            if (idx < 0) return false;
            int start = idx + key.Length;
            while (start < text.Length && char.IsWhiteSpace(text[start])) start++;
            if (start + 4 <= text.Length && string.Compare(text, start, "true", 0, 4, StringComparison.Ordinal) == 0) { value = true; return true; }
            if (start + 5 <= text.Length && string.Compare(text, start, "false", 0, 5, StringComparison.Ordinal) == 0) { value = false; return true; }
            return false;
        }

        private static bool TryReadInt(string text, string key, out int value)
        {
            value = 0;
            int idx = text.IndexOf(key, StringComparison.Ordinal);
            if (idx < 0) return false;
            int start = idx + key.Length;
            while (start < text.Length && char.IsWhiteSpace(text[start])) start++;
            int end = start;
            if (end < text.Length && text[end] == '-') end++;
            while (end < text.Length && char.IsDigit(text[end])) end++;
            if (end == start) return false;
            return int.TryParse(text.Substring(start, end - start), NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
        }

        private static string Escape(string value)
            => value.Replace("\\", "\\\\").Replace("\"", "\\\"");

        protected override void OnThemeChanged()
        {
            base.OnThemeChanged();
            if (_scroller == null) return;
            _scroller.Background = ZeroWpfTheme.BgPrimary;
            PerformSmartLayout();
        }
    }
}
