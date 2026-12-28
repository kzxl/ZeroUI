using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ZeroUI.WinForms.Layout
{
    public partial class ZLayoutControl
    {
        /// <summary>
        /// Exports group order, column counts, expanded/tabbed state, and item metadata as JSON.
        /// </summary>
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
                sb.Append("\"tabKey\":\"").Append(Escape(g.TabKey ?? string.Empty)).Append("\",");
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

        /// <summary>
        /// Restores group flags, column counts, order, and item visibility/span metadata from <see cref="ExportLayoutJson"/>.
        /// </summary>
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
                int sliceEnd = nextGroup > idx ? nextGroup : json.Length;
                string slice = json.Substring(idx, sliceEnd - idx);

                if (TryReadInt(slice, "\"columns\":", out int cols))
                    group.ColumnsCount = Math.Max(1, cols);
                if (TryReadBool(slice, "\"expanded\":", out bool expanded))
                    group.IsExpanded = expanded;
                if (TryReadBool(slice, "\"isTabbed\":", out bool isTabbed))
                    group.IsTabbedGroup = isTabbed;
                if (TryReadInt(slice, "\"activeTabIndex\":", out int tabIdx))
                    group.ActiveTabIndex = Math.Max(0, tabIdx);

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
                    if (TryReadBool(itemSlice, "\"visible\":", out bool visible))
                        it.Visible = visible;
                    if (TryReadInt(itemSlice, "\"columnSpan\":", out int span))
                        it.ColumnSpan = Math.Max(1, span);
                }

                reordered.Add(group);
            }

            // Preserve any groups absent from JSON at the end
            if (reordered.Count > 0)
            {
                reordered.Sort((a, b) =>
                {
                    int ia = json.IndexOf("\"title\":\"" + Escape(a.Title) + "\"", StringComparison.Ordinal);
                    int ib = json.IndexOf("\"title\":\"" + Escape(b.Title) + "\"", StringComparison.Ordinal);
                    return ia.CompareTo(ib);
                });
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
            if (start + 4 <= text.Length && string.Compare(text, start, "true", 0, 4, StringComparison.Ordinal) == 0)
            {
                value = true;
                return true;
            }
            if (start + 5 <= text.Length && string.Compare(text, start, "false", 0, 5, StringComparison.Ordinal) == 0)
            {
                value = false;
                return true;
            }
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
    }
}
