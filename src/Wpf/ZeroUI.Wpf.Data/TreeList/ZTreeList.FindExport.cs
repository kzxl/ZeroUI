using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Windows;
using ZeroUI.Core.Data;

namespace ZeroUI.Wpf.TreeList
{
    public partial class ZTreeList
    {
        private int _updateDepth;

        public bool IsUpdating => _updateDepth > 0;

        public void BeginUpdate() => _updateDepth++;

        public void EndUpdate()
        {
            if (_updateDepth > 0) _updateDepth--;
            if (_updateDepth == 0)
            {
                if (_showFooter) RecalculateSummaries();
                InvalidateVisual();
            }
        }

        public TreeNode? FindNode(string query)
        {
            if (string.IsNullOrWhiteSpace(query)) return null;
            for (int r = 0; r < _model.VisibleNodeCount; r++)
            {
                var node = _model.GetVisibleNode(r);
                for (int c = 0; c < Math.Max(1, _columns.Count); c++)
                {
                    if (node.GetValue(c).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                        return node;
                }
            }
            return null;
        }

        public IReadOnlyList<TreeNode> FindAllNodes(string query)
        {
            var results = new List<TreeNode>();
            if (string.IsNullOrWhiteSpace(query)) return results;
            foreach (var root in _model.Roots)
            {
                SearchRecursive(root, query, results);
            }
            return results;
        }

        private void SearchRecursive(TreeNode node, string query, List<TreeNode> results)
        {
            int cols = Math.Max(1, _columns.Count);
            for (int c = 0; c < cols; c++)
            {
                if (node.GetValue(c).IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    results.Add(node);
                    break;
                }
            }
            foreach (var child in node.Children)
                SearchRecursive(child, query, results);
        }

        public void CopySelectionToClipboard()
        {
            if (_selectedNode == null) return;
            var sb = new StringBuilder();
            int cols = Math.Max(1, _columns.Count);
            for (int c = 0; c < cols; c++)
            {
                if (c > 0) sb.Append('\t');
                sb.Append(_selectedNode.GetValue(c));
            }
            Clipboard.SetText(sb.ToString());
        }

        public string ExportToCsv()
        {
            var sb = new StringBuilder();
            for (int c = 0; c < _columns.Count; c++)
            {
                if (c > 0) sb.Append(',');
                sb.Append(EscapeCsv(_columns[c].HeaderText));
            }
            sb.AppendLine();

            for (int r = 0; r < _model.VisibleNodeCount; r++)
            {
                var node = _model.GetVisibleNode(r);
                for (int c = 0; c < Math.Max(1, _columns.Count); c++)
                {
                    if (c > 0) sb.Append(',');
                    sb.Append(EscapeCsv(node.GetValue(c)));
                }
                sb.AppendLine();
            }
            return sb.ToString();
        }

        public string SaveLayoutToJson()
        {
            var sb = new StringBuilder();
            sb.Append("{\"showFooter\":").Append(_showFooter ? "true" : "false").Append(',');
            sb.Append("\"columns\":[");
            for (int c = 0; c < _columns.Count; c++)
            {
                if (c > 0) sb.Append(',');
                var col = _columns[c];
                sb.Append("{\"fieldName\":\"").Append((col.FieldName ?? string.Empty).Replace("\"", "\\\"")).Append("\",");
                sb.Append("\"width\":").Append(col.Width).Append(',');
                sb.Append("\"visible\":").Append(col.IsVisible ? "true" : "false").Append('}');
            }
            sb.Append("]}");
            return sb.ToString();
        }

        public void RestoreLayoutFromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return;
            int fIdx = json.IndexOf("\"showFooter\":", StringComparison.Ordinal);
            if (fIdx >= 0)
            {
                ShowFooter = json.IndexOf("true", fIdx, Math.Min(20, json.Length - fIdx), StringComparison.Ordinal) >= 0;
            }
            foreach (var col in _columns)
            {
                string token = "\"fieldName\":\"" + (col.FieldName ?? string.Empty).Replace("\"", "\\\"") + "\"";
                int idx = json.IndexOf(token, StringComparison.Ordinal);
                if (idx < 0) continue;
                int wIdx = json.IndexOf("\"width\":", idx, StringComparison.Ordinal);
                if (wIdx >= 0)
                {
                    int start = wIdx + 8;
                    int end = start;
                    while (end < json.Length && char.IsDigit(json[end])) end++;
                    if (end > start && int.TryParse(json.Substring(start, end - start), NumberStyles.Integer, CultureInfo.InvariantCulture, out int w))
                        col.Width = Math.Max(30, w);
                }
            }
            InvalidateVisual();
        }

        private static string EscapeCsv(string s)
        {
            if (s.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0)
                return "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }
    }
}
