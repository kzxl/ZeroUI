using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Xml;
using ZeroUI.Core.Common;
using ZeroUI.Core.Data;

namespace ZeroUI.Core.DataGrid
{
    /// <summary>
    /// Platform-neutral JSON and XML layout persistence for <see cref="ZeroColumn"/> collections.
    /// Preserves column ordering, clamped widths, visibility, pin state, and sort direction.
    /// </summary>
    public static class GridLayoutSerializer
    {
        public static string SerializeToJson(IReadOnlyList<ZeroColumn> columns)
        {
            if (columns == null) throw new ArgumentNullException(nameof(columns));

            var sb = new StringBuilder(Math.Max(128, columns.Count * 96));
            sb.Append("{\"Columns\":[");
            for (int i = 0; i < columns.Count; i++)
            {
                if (i > 0) sb.Append(',');
                var col = columns[i];
                sb.Append('{');
                sb.AppendFormat("\"FieldName\":\"{0}\",", EscapeJson(col.FieldName));
                sb.AppendFormat("\"HeaderText\":\"{0}\",", EscapeJson(col.HeaderText));
                sb.AppendFormat("\"Width\":{0},", col.Width);
                sb.AppendFormat("\"IsVisible\":{0},", col.IsVisible ? "true" : "false");
                sb.AppendFormat("\"IsPinned\":{0},", col.IsPinned ? "true" : "false");
                sb.AppendFormat("\"SortOrder\":{0}", (int)col.SortOrder);
                sb.Append('}');
            }
            sb.Append("]}");
            return sb.ToString();
        }

        public static bool ApplyFromJson(string json, List<ZeroColumn> columns)
        {
            if (string.IsNullOrEmpty(json) || columns == null) return false;

            try
            {
                var entries = ExtractJsonObjects(json);
                if (entries.Count == 0) return false;

                var reordered = new List<ZeroColumn>(columns.Count);
                var remaining = new List<ZeroColumn>(columns);

                foreach (var dict in entries)
                {
                    dict.TryGetValue("FieldName", out string? fieldName);
                    dict.TryGetValue("HeaderText", out string? headerText);

                    var matched = FindColumn(remaining, fieldName, headerText);
                    if (matched == null) continue;

                    if (dict.TryGetValue("Width", out string? wStr) && int.TryParse(wStr, out int w))
                    {
                        matched.Width = Math.Max(matched.MinWidth, Math.Min(matched.MaxWidth, w));
                    }
                    if (dict.TryGetValue("IsVisible", out string? visStr) && bool.TryParse(visStr, out bool vis))
                    {
                        matched.IsVisible = vis;
                    }
                    if (dict.TryGetValue("IsPinned", out string? pinStr) && bool.TryParse(pinStr, out bool pin))
                    {
                        matched.IsPinned = pin;
                    }
                    if (dict.TryGetValue("SortOrder", out string? sortStr) && int.TryParse(sortStr, out int sortVal))
                    {
                        matched.SortOrder = (SortDirection)sortVal;
                    }

                    remaining.Remove(matched);
                    reordered.Add(matched);
                }

                reordered.AddRange(remaining);
                columns.Clear();
                columns.AddRange(reordered);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static void SerializeToXml(Stream stream, IReadOnlyList<ZeroColumn> columns)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));
            if (columns == null) throw new ArgumentNullException(nameof(columns));

            using (var writer = XmlWriter.Create(stream, new XmlWriterSettings { Indent = true, Encoding = Encoding.UTF8 }))
            {
                writer.WriteStartDocument();
                writer.WriteStartElement("GridLayout");
                writer.WriteAttributeString("Version", "1");
                writer.WriteStartElement("Columns");
                for (int i = 0; i < columns.Count; i++)
                {
                    var col = columns[i];
                    writer.WriteStartElement("Column");
                    writer.WriteAttributeString("FieldName", col.FieldName);
                    writer.WriteAttributeString("HeaderText", col.HeaderText);
                    writer.WriteAttributeString("Width", col.Width.ToString());
                    writer.WriteAttributeString("IsVisible", col.IsVisible.ToString());
                    writer.WriteAttributeString("IsPinned", col.IsPinned.ToString());
                    writer.WriteAttributeString("SortOrder", ((int)col.SortOrder).ToString());
                    writer.WriteEndElement();
                }
                writer.WriteEndElement();
                writer.WriteEndElement();
                writer.WriteEndDocument();
            }
        }

        public static bool ApplyFromXml(Stream stream, List<ZeroColumn> columns)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));
            if (columns == null) return false;

            try
            {
                var doc = new XmlDocument();
                doc.Load(stream);
                var colNodes = doc.SelectNodes("/GridLayout/Columns/Column");
                if (colNodes == null || colNodes.Count == 0) return false;

                var reordered = new List<ZeroColumn>(columns.Count);
                var remaining = new List<ZeroColumn>(columns);

                foreach (XmlNode node in colNodes)
                {
                    if (node.Attributes == null) continue;
                    string fieldName = node.Attributes["FieldName"]?.Value ?? string.Empty;
                    string headerText = node.Attributes["HeaderText"]?.Value ?? string.Empty;

                    var matched = FindColumn(remaining, fieldName, headerText);
                    if (matched == null) continue;

                    if (int.TryParse(node.Attributes["Width"]?.Value, out int w))
                    {
                        matched.Width = Math.Max(matched.MinWidth, Math.Min(matched.MaxWidth, w));
                    }
                    if (bool.TryParse(node.Attributes["IsVisible"]?.Value, out bool vis))
                    {
                        matched.IsVisible = vis;
                    }
                    if (bool.TryParse(node.Attributes["IsPinned"]?.Value, out bool pin))
                    {
                        matched.IsPinned = pin;
                    }
                    if (int.TryParse(node.Attributes["SortOrder"]?.Value, out int sortVal))
                    {
                        matched.SortOrder = (SortDirection)sortVal;
                    }

                    remaining.Remove(matched);
                    reordered.Add(matched);
                }

                reordered.AddRange(remaining);
                columns.Clear();
                columns.AddRange(reordered);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static ZeroColumn? FindColumn(List<ZeroColumn> remaining, string? fieldName, string? headerText)
        {
            ZeroColumn? matched = null;
            if (!string.IsNullOrEmpty(fieldName))
            {
                matched = remaining.Find(c => string.Equals(c.FieldName, fieldName, StringComparison.OrdinalIgnoreCase));
            }
            if (matched == null && !string.IsNullOrEmpty(headerText))
            {
                matched = remaining.Find(c => string.Equals(c.HeaderText, headerText, StringComparison.OrdinalIgnoreCase));
            }
            return matched;
        }

        private static List<Dictionary<string, string>> ExtractJsonObjects(string json)
        {
            var list = new List<Dictionary<string, string>>();
            int idx = 0;
            while ((idx = json.IndexOf('{', idx)) >= 0)
            {
                int end = json.IndexOf('}', idx);
                if (end < 0) break;
                string block = json.Substring(idx + 1, end - idx - 1);
                var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                var pairs = block.Split(',');
                foreach (var p in pairs)
                {
                    var kv = p.Split(new[] { ':' }, 2);
                    if (kv.Length == 2)
                    {
                        string key = kv[0].Trim().Trim('"', ' ');
                        string val = kv[1].Trim().Trim('"', ' ');
                        dict[key] = val;
                    }
                }
                if (dict.Count > 0 && (dict.ContainsKey("FieldName") || dict.ContainsKey("HeaderText")))
                {
                    list.Add(dict);
                }
                idx = end + 1;
            }
            return list;
        }

        private static string EscapeJson(string str)
        {
            if (string.IsNullOrEmpty(str)) return string.Empty;
            return str.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", string.Empty).Replace("\n", "\\n");
        }
    }
}
