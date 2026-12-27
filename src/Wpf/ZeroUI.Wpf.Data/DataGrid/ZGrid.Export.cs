using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ZeroUI.Core.Data;
using ZeroUI.Core.Pdf;

namespace ZeroUI.Wpf.DataGrid
{
    public partial class ZGrid
    {
        /// <summary>
        /// Exports currently visible columns and rows to a RFC-4180 CSV string.
        /// </summary>
        public string ExportToCsvString()
        {
            var sb = new StringBuilder(1024);
            var visibleCols = GetVisibleColumnIndicesForExport();
            if (visibleCols.Count == 0) return string.Empty;

            for (int i = 0; i < visibleCols.Count; i++)
            {
                if (i > 0) sb.Append(',');
                var col = _columns[visibleCols[i]];
                sb.Append(EscapeCsv(string.IsNullOrWhiteSpace(col.HeaderText) ? col.FieldName : col.HeaderText));
            }
            sb.AppendLine();

            if (_dataSource != null)
            {
                int rowCount = VisualRowCount;
                CellValueBuffer buf = new CellValueBuffer();
                for (int r = 0; r < rowCount; r++)
                {
                    int modelRow = GetModelRowIndex(r);
                    if (modelRow < 0) continue;
                    for (int i = 0; i < visibleCols.Count; i++)
                    {
                        if (i > 0) sb.Append(',');
                        buf.Reset();
                        GetCellValueResolved(modelRow, visibleCols[i], ref buf);
                        sb.Append(EscapeCsv(buf.Text.ToString()));
                    }
                    sb.AppendLine();
                }
            }

            return sb.ToString();
        }

        /// <summary>
        /// Writes currently visible columns and rows to a UTF-8 CSV file.
        /// </summary>
        public void ExportToCsv(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath)) throw new ArgumentException("File path is required.", nameof(filePath));
            File.WriteAllText(filePath, ExportToCsvString(), Encoding.UTF8);
        }

        /// <summary>
        /// Exports currently visible columns and rows to a multipage PDF document using Core <see cref="PdfSimpleWriter"/>.
        /// </summary>
        public Task<int> ExportToPdfAsync(string filePath, string? title = null, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(filePath)) throw new ArgumentException("File path is required.", nameof(filePath));
            cancellationToken.ThrowIfCancellationRequested();

            var lines = BuildExportTextLines();
            string docTitle = string.IsNullOrWhiteSpace(title) ? "ZGrid Export" : title!;
            return Task.Run(() =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                return PdfSimpleWriter.WriteTextDocument(filePath, docTitle, lines, "ZeroUI WPF ZGrid");
            }, cancellationToken);
        }

        private List<int> GetVisibleColumnIndicesForExport()
        {
            var list = new List<int>(_columns.Count);
            for (int c = 0; c < _columns.Count; c++)
            {
                if (_columns[c].IsVisible) list.Add(c);
            }
            return list;
        }

        private List<string> BuildExportTextLines()
        {
            var lines = new List<string>();
            var visibleCols = GetVisibleColumnIndicesForExport();
            if (visibleCols.Count == 0) return lines;

            var headerParts = new string[visibleCols.Count];
            for (int i = 0; i < visibleCols.Count; i++)
            {
                var col = _columns[visibleCols[i]];
                headerParts[i] = string.IsNullOrWhiteSpace(col.HeaderText) ? col.FieldName : col.HeaderText;
            }
            lines.Add(string.Join(" | ", headerParts));

            if (_dataSource != null)
            {
                int rowCount = VisualRowCount;
                CellValueBuffer buf = new CellValueBuffer();
                var rowParts = new string[visibleCols.Count];
                for (int r = 0; r < rowCount; r++)
                {
                    int modelRow = GetModelRowIndex(r);
                    if (modelRow < 0) continue;
                    for (int i = 0; i < visibleCols.Count; i++)
                    {
                        buf.Reset();
                        GetCellValueResolved(modelRow, visibleCols[i], ref buf);
                        rowParts[i] = buf.Text.ToString();
                    }
                    lines.Add(string.Join(" | ", rowParts));
                }
            }

            return lines;
        }

        private static string EscapeCsv(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            if (value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0)
            {
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            }
            return value;
        }
    }
}
